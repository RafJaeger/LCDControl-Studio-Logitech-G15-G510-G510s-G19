using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Automation;
using Microsoft.Win32;
using System.Management;

namespace LCDControlStudio
{
    internal static class Program
    {
        /// <summary>Modo de teste: LCDCS_PREVIEW_ONLY=1 abre so a previa, sem tocar no LCD nem nos LEDs.</summary>
        public static readonly bool PreviewOnly = Environment.GetEnvironmentVariable("LCDCS_PREVIEW_ONLY") == "1";

        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length > 0 && args[0].Equals("--temp-probe", StringComparison.OrdinalIgnoreCase))
            {
                TemperatureProbeProcess.Run(args.Length > 1 ? args[1] : "");
                return;
            }

            if (args.Length > 1 && args[0].Equals("--now-playing", StringComparison.OrdinalIgnoreCase))
            {
                // Diagnóstico: grava no arquivo o que o Windows informa estar tocando.
                bool playing;
                string song = MediaSessionReader.TryRead(out playing);
                File.WriteAllText(args[1], (song ?? "(nada)") + " | tocando=" + playing);
                return;
            }

            if (args.Length > 0 && args[0].Equals("--lcd-worker", StringComparison.OrdinalIgnoreCase))
            {
                LcdWorkerProcess.Run();
                return;
            }

            if (args.Length > 0 && args[0].Equals("--probe", StringComparison.OrdinalIgnoreCase))
            {
                LogitechLcdDriver.PrepareDllPath();
                using (LogitechLcdDriver probe = new LogitechLcdDriver())
                {
                    string probeStatus;
                    Console.WriteLine(probe.Initialize("LCD Control Studio", out probeStatus) ? "OK: " + probeStatus : "FAIL: " + probeStatus);
                }
                return;
            }

            if (args.Length > 1 && args[0].Equals("--wait", StringComparison.OrdinalIgnoreCase))
            {
                // Reinício (troca de idioma): espera a cópia anterior fechar antes de abrir.
                try { Process.GetProcessById(int.Parse(args[1])).WaitForExit(8000); }
                catch { }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Números com ponto decimal (15.7GB): a fonte pixel do LCD não tem vírgula.
            System.Globalization.CultureInfo culture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.CurrentCulture.Clone();
            culture.NumberFormat = System.Globalization.CultureInfo.InvariantCulture.NumberFormat;
            System.Threading.Thread.CurrentThread.CurrentCulture = culture;
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
            string dumpPages = Environment.GetEnvironmentVariable("LCDCS_DUMP_PAGES");
            if (PreviewOnly && !string.IsNullOrEmpty(dumpPages))
            {
                using (MainForm form = new MainForm())
                {
                    System.Threading.Thread.Sleep(1500);
                    form.DumpPages(dumpPages);
                }
                return;
            }
            string dump = Environment.GetEnvironmentVariable("LCDCS_DUMP_STYLES");
            if (PreviewOnly && !string.IsNullOrEmpty(dump))
            {
                using (MainForm form = new MainForm())
                {
                    form.DumpStyleSheet(dump);
                }
                return;
            }
            bool created;
            using (Mutex singleInstance = new Mutex(true, PreviewOnly ? @"Local\LCDControlStudio_PreviewOnly" : @"Local\LCDControlStudio_G510_G19_SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show("LCDControl Studio ja esta aberto. Feche a outra copia antes de iniciar outra.", "LCDControl Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.Run(new MainForm());
            }
        }
    }

    public sealed partial class MainForm : Form
    {
        private readonly ResilientLogitechLcdDriver lcd = new ResilientLogitechLcdDriver();
        private readonly AudioMeter audio = new AudioMeter();
        private readonly LogitechLedDriver keyboardLed = new LogitechLedDriver();
        private readonly LedEffectEngine ledEffects = new LedEffectEngine();
        private readonly SystemSampler system = new SystemSampler();
        private ArxStudioForm arxForm; // Arx Control (iPad / Android), janela própria
        private readonly NotifyIcon notifyIcon = new NotifyIcon();
        private readonly PictureBox preview = new PictureBox();
        private readonly ComboBox pageSelector = new ComboBox();
        private readonly ComboBox editorPageSelector = new ComboBox();
        private readonly ComboBox visualStyle = new ComboBox();
        private readonly ComboBox themeBox = new ComboBox();
        private readonly ComboBox barMode = new ComboBox();
        private readonly ComboBox lcdFps = new ComboBox();
        private readonly ComboBox previewFps = new ComboBox();
        private readonly CheckBox ledEnabled = new CheckBox();
        private readonly ComboBox ledMode = new ComboBox();
        private readonly ComboBox ledColorPreset = new ComboBox();
        private readonly Button ledColorButton = new Button();
        private readonly Panel ledPreview = new Panel();
        private readonly Label ledStatus = new Label();
        private readonly TrackBar ledSensitivity = new TrackBar();
        private readonly TrackBar ledSmooth = new TrackBar();
        private readonly TrackBar ledBassGain = new TrackBar();
        private readonly TrackBar ledMidGain = new TrackBar();
        private readonly TrackBar ledTrebleGain = new TrackBar();
        private readonly TrackBar ledIdleTime = new TrackBar();
        private readonly Label ledBandsLabel = new Label();
        private readonly ComboBox[] buttonActions = new ComboBox[4];
        private readonly CheckBox sendToLcd = new CheckBox();
        private readonly TextBox weatherText = new TextBox();
        private readonly ListBox widgetPalette = new ListBox();
        private readonly ListBox widgetList = new ListBox();
        private readonly ComboBox widgetType = new ComboBox();
        private readonly NumericUpDown widgetX = new NumericUpDown();
        private readonly NumericUpDown widgetY = new NumericUpDown();
        private readonly NumericUpDown widgetWidth = new NumericUpDown();
        private readonly NumericUpDown widgetHeight = new NumericUpDown();
        private readonly NumericUpDown widgetScale = new NumericUpDown();
        private readonly NumericUpDown widgetFontSize = new NumericUpDown();
        private readonly ComboBox widgetSize = new ComboBox();
        private readonly ComboBox widgetStyle = new ComboBox();
        private readonly ComboBox widgetRotation = new ComboBox();
        private readonly ComboBox widgetFont = new ComboBox();
        private readonly TextBox widgetText = new TextBox();
        private readonly CheckBox snapToGrid = new CheckBox();
        private readonly Label statusLabel = new Label();
        private readonly Label lcdStatus = new Label();
        private readonly CheckBox startWithWindows = new CheckBox();
        private readonly ToastWatcher toastWatcher;
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly List<LcdPage> pageStack = new List<LcdPage>();
        private readonly List<LayoutWidget> customWidgets = new List<LayoutWidget>();
        private readonly List<int> widgetListIndexes = new List<int>();
        private readonly Dictionary<string, Image> imageCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Bitmap> scaledImageCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> imageFrameIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Random random = new Random();
        private static readonly LcdPage[] DashboardPages = { LcdPage.Dashboard, LcdPage.DashboardAlt, LcdPage.DashboardCompact };
        private static readonly LcdPage[] SystemPages = { LcdPage.SystemDetail, LcdPage.SystemAlt, LcdPage.SystemCompact };
        private static readonly LcdPage[] MeterPages = { LcdPage.AudioDetail, LcdPage.AudioAlt, LcdPage.AudioXp };
        private static readonly LcdPage[] PlayerPages = { LcdPage.Player, LcdPage.Player2, LcdPage.Player3 };
        private static readonly LcdPage[] VisualPages = { LcdPage.Visual1, LcdPage.Visual2, LcdPage.Visual3 };
        private static readonly LcdPage[] NetPages = { LcdPage.Net1, LcdPage.Net2, LcdPage.Net3 };
        private static readonly LcdPage[] InfoPages = { LcdPage.Info1, LcdPage.Info2, LcdPage.Info3 };
        private static readonly LcdPage[] CustomPages = { LcdPage.Custom1, LcdPage.Custom2, LcdPage.Custom3, LcdPage.Custom4, LcdPage.Custom5 };

        private LcdPage page = LcdPage.Dashboard;
        private Theme theme = Theme.XpGreen;
        private string lastButtonState = "";
        private bool connectedMono;
        private bool connectedColor;
        private float[] spectrum = new float[AudioMeter.SpectrumBands];
        private readonly float[] spectrumRaw = new float[AudioMeter.SpectrumBands];
        private readonly float[] spectrumPeaks = new float[AudioMeter.SpectrumBands];
        private readonly float[] waveSamples = new float[320];
        private int animationTick;
        private int systemPage;
        private int playerPage;
        private int selectedWidgetIndex = -1;
        private bool draggingWidget;
        private Point dragOffset;
        private bool updatingEditor;
        private bool updatingPageSelector;
        private bool updatingEditorPageSelector;
        private bool loadingSettings;
        private bool allowProfileSave;
        private bool reallyExit;
        private bool bluetoothOn;
        private bool bluetoothConnected;
        private DateTime lastBluetoothCheck = DateTime.MinValue;
        private string lcdNotificationTitle = "";
        private string lcdNotificationBody = "";
        private DateTime lcdNotificationUntil = DateTime.MinValue;
        private string lastAcceptedNotification = "";
        private DateTime lastAcceptedNotificationAt = DateTime.MinValue;
        private DateTime lastSystemUpdate = DateTime.MinValue;
        private DateTime lastLcdSend = DateTime.MinValue;
        private DateTime lastPreviewUpdate = DateTime.MinValue;
        private DateTime lastStatusUpdate = DateTime.MinValue;
        private DateTime lastButtonPoll = DateTime.MinValue;
        private DateTime lastImageFrameUpdate = DateTime.MinValue;
        private DateTime lastLcdForegroundClaim = DateTime.MinValue;
        private DateTime lcdSendStarted = DateTime.MinValue;
        private DateTime lastAudioSpectrumUpdate = DateTime.MinValue;
        private DateTime lastLedUpdate = DateTime.MinValue;
        private DateTime lastLedSound = DateTime.UtcNow;
        private Color ledBaseColor = Color.FromArgb(0, 128, 255);
        private int systemUpdatePending;
        private int lcdSendPending;
        private int lcdSendStuckCount;

        public MainForm()
        {
            Text = "LCDControl Studio - g510/g510s/g19/g15";
            ApplyApplicationIcon();
            toastWatcher = new ToastWatcher(ShowLcdNotification);
            Width = 1180;
            Height = 760;
            MinimumSize = new Size(1040, 680);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(18, 22, 25);
            ForeColor = Color.WhiteSmoke;
            systemPage = 0;

            Lang.LoadFromSettings(SettingsPath());
            InitDefaultRegistry();
            BuildUi();
            Lang.TranslateTree(this);
            LoadDefaultDashboardLayout();
            LoadSettings();
            EnsureAllG19Layouts();   // toda página tem a sua tela completa do G19
            InitializeServices();

            SystemExtras.HighResolutionTimer(true);
            timer.Interval = 5;
            timer.Tick += delegate { Tick(); };
            timer.Start();

            // Teste: LCDCS_TEST_SELECT=Tipo seleciona o primeiro item desse tipo ao abrir (só no modo prévia).
            string testSelect = Environment.GetEnvironmentVariable("LCDCS_TEST_SELECT");
            if (Program.PreviewOnly && !string.IsNullOrEmpty(testSelect))
            {
                Shown += delegate
                {
                    int index = customWidgets.FindIndex(w => w.Type == testSelect);
                    if (index < 0) { AddWidgetAt(testSelect, 10, 10); index = customWidgets.Count - 1; }
                    OpenPage(customWidgets[index].Page);
                    selectedWidgetIndex = index;
                    RefreshWidgetList();
                    LoadSelectedWidgetIntoEditor();
                };
            }
        }


        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!reallyExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                ShowInTaskbar = false;
                return;
            }

            base.OnFormClosing(e);
        }

        private void InitializeServices()
        {
            notifyIcon.Icon = Icon ?? LoadPortableIcon() ?? SystemIcons.Application;
            notifyIcon.Visible = true;
            notifyIcon.Text = "LCDControl Studio";
            notifyIcon.DoubleClick += delegate
            {
                Show();
                WindowState = FormWindowState.Normal;
                ShowInTaskbar = true;
                Activate();
            };
            ContextMenuStrip trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add(Lang.T("Abrir"), null, delegate
            {
                Show();
                WindowState = FormWindowState.Normal;
                ShowInTaskbar = true;
                Activate();
            });
            trayMenu.Items.Add(Lang.T("Atualizar LCD"), null, delegate { UpdateLcdNow(); });
            trayMenu.Items.Add(Lang.T("Sair"), null, delegate
            {
                reallyExit = true;
                Close();
            });
            notifyIcon.ContextMenuStrip = trayMenu;

            connectedMono = false;
            connectedColor = false;
            lcdStatus.Text = "Conectando LCD...";
            ConnectLcd();
            if (Environment.GetEnvironmentVariable("LCDCS_DISABLE_AUDIO") != "1")
            {
                audio.Initialize();
            }
            if (!Program.PreviewOnly)
            {
                try { arxForm = new ArxStudioForm(system, audio); }
                catch (Exception ex) { arxForm = null; try { File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "arx-log.txt"), "ERRO ao abrir o Arx: " + ex + Environment.NewLine); } catch { } ShowNotification("Arx Control", ex.Message); }
            }
        }

        private void ApplyApplicationIcon()
        {
            try
            {
                Icon icon = LoadPortableIcon();
                if (icon != null)
                {
                    Icon = icon;
                }
            }
            catch
            {
            }
        }

        private Icon LoadPortableIcon()
        {
            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lcd.ico");
            if (File.Exists(iconPath))
            {
                return new Icon(iconPath);
            }

            try
            {
                return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                return SystemIcons.Application;
            }
        }

        private void ConnectLcd()
        {
            if (Program.PreviewOnly)
            {
                lcdStatus.Text = Lang.T("Modo so previa (teste): LCD nao e usado");
                return;
            }
            string status;
            lcd.Initialize("LCD Control Studio", out status);
            lastLcdSend = DateTime.MinValue;
            RefreshLcdStatus(true);
        }

        private void RefreshLcdStatus(bool force)
        {
            bool mono = lcd.IsInitialized && lcd.MonoConnected;
            bool color = lcd.IsInitialized && lcd.ColorConnected;
            if (!force && mono == connectedMono && color == connectedColor)
            {
                return;
            }

            bool wasNone = !connectedMono && !connectedColor;
            connectedMono = mono;
            connectedColor = color;
            if (!lcd.IsInitialized) lcdStatus.Text = Lang.T("LCD desconectado");
            else if (mono && color) lcdStatus.Text = Lang.T("G510/G15 + G19 conectados");
            else if (mono) lcdStatus.Text = Lang.T("G510 / G510s / G15 conectado");
            else if (color) lcdStatus.Text = Lang.T("G19 conectado (tela colorida)");
            else lcdStatus.Text = Lang.T("Procurando teclado... abra o Logitech Gaming Software");
            if (wasNone && (mono || color)) lastLcdSend = DateTime.MinValue;
            UpdateDeviceBadge();
        }

        private void DisconnectLcd()
        {
            lcd.Disconnect();
            sendToLcd.Checked = false;
            RefreshLcdStatus(true);
        }

        private void UpdateLcdNow()
        {
            SaveSettingsNow();
            if (!sendToLcd.Checked)
            {
                sendToLcd.Checked = true;
            }
            if (!lcd.IsInitialized)
            {
                ConnectLcd();
            }
            lastLcdSend = DateTime.MinValue;
            Flash(connectedMono || connectedColor ? "Layout salvo e enviado para o teclado" : "Layout salvo (nenhum LCD conectado agora)");
        }

        private static string SettingsPath()
        {
            string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings_v3.txt");
            if (File.Exists(localPath))
            {
                return localPath;
            }

            // configuração antiga do AppData (versões de julho) só entra se não houver as páginas padrão;
            // senão uma cópia nova do app abria com as páginas velhas no lugar das do DefaultProfile
            string roamingPath = RoamingSettingsPath();
            if (File.Exists(roamingPath) && !File.Exists(DefaultProfilePath()))
            {
                try
                {
                    File.Copy(roamingPath, localPath, true);
                    return localPath;
                }
                catch
                {
                    return roamingPath;
                }
            }

            return localPath;
        }

        private static string RoamingSettingsPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "LCDControlStudio",
                "settings_v3.txt");
        }

        private void Tick()
        {
            animationTick++;
            DateTime now = DateTime.UtcNow;
            if ((now - lastSystemUpdate).TotalMilliseconds >= 500)
            {
                lastSystemUpdate = now;
                QueueSystemUpdate(60);
                SampleHistories();
                PcInfo.Poll();
            }
            if ((now - lastButtonPoll).TotalMilliseconds >= 50)
            {
                lastButtonPoll = now;
                HandleButtons();
            }
            if (sendToLcd.Checked && !lcd.IsInitialized && (now - lastLcdForegroundClaim).TotalMilliseconds >= 1000)
            {
                lastLcdForegroundClaim = now;
                ConnectLcd();
            }
            if ((now - lastStatusUpdate).TotalMilliseconds >= 250)
            {
                RefreshLcdStatus(false);
            }
            if (page == LcdPage.Notification && now > lcdNotificationUntil)
            {
                lcdNotificationTitle = "";
                lcdNotificationBody = "";
                GoBackOrSettings();
            }
            if (profileDirtyAt != DateTime.MinValue && (now - profileDirtyAt).TotalMilliseconds >= 1500)
            {
                profileDirtyAt = DateTime.MinValue;
                SaveSettingsNow();
            }
            // Alternar páginas: passa pelas páginas do botão atual. Pausa só enquanto um item está sendo editado.
            bool editing = (ContainsFocus && SelectedWidget() != null) || canvasDragging || canvasResizing;
            if (autoRotateSeconds > 0 && page != LcdPage.Notification && !editing && (now - lastAutoRotate).TotalSeconds >= autoRotateSeconds)
            {
                lastAutoRotate = now;
                CycleGroup(GroupOf(page));
            }
            else if (editing)
            {
                lastAutoRotate = now;
            }

            bool lcdActive = sendToLcd.Checked && lcd.IsInitialized && (connectedMono || connectedColor);
            bool lcdDue = lcdActive && Interlocked.CompareExchange(ref lcdSendPending, 0, 0) == 0 && (now - lastLcdSend).TotalMilliseconds >= LcdFrameIntervalMs();
            bool windowVisible = Visible && WindowState != FormWindowState.Minimized;
            int previewInterval = ContainsFocus ? PreviewFrameIntervalMs() : 250;
            bool previewDue = windowVisible && (previewFrame == null || (now - lastPreviewUpdate).TotalMilliseconds >= previewInterval);
            if (lcdDue || previewDue)
            {
                UpdateAudioSpectrum(now);
                bool needMono = (lcdDue && connectedMono) || (previewDue && !previewG19);
                bool needColor = (lcdDue && connectedColor) || (previewDue && previewG19);
                Bitmap mono = needMono ? RenderMonoFrame() : null;
                Bitmap color = needColor ? RenderColorFrame() : null;

                if (lcdDue)
                {
                    byte[] monoBytes = connectedMono && mono != null ? LogitechLcdDriver.BitmapToMonoBytes(mono, invertMono) : null;
                    byte[] colorBytes = connectedColor && color != null ? LogitechLcdDriver.BitmapToColorBytes(color) : null;
                    QueueLcdSend(monoBytes, colorBytes, now);
                }

                if (previewDue)
                {
                    lastPreviewUpdate = now;
                    SetPreviewFrame(previewG19 ? color : mono);
                    if (previewG19) { if (mono != null) mono.Dispose(); }
                    else if (color != null) color.Dispose();
                }
                else
                {
                    if (mono != null) mono.Dispose();
                    if (color != null) color.Dispose();
                }
            }

            UpdateKeyboardLed(now);

            if ((now - lastStatusUpdate).TotalMilliseconds >= 250)
            {
                statusLabel.Text = string.Format(
                    "{0}   CPU {1:0}%   RAM {2:0}%   GPU {3:0}%   Audio {4:0}%   LED {5}",
                    PageName(page),
                    system.Cpu,
                    system.Memory,
                    system.Gpu,
                    audio.Peak * 100,
                    Lang.T(ledEnabled.Checked ? (keyboardLed.IsConnected ? "ligado" : "sem SDK") : "desligado"));
                lastStatusUpdate = now;
            }
        }

        private void ConnectLed()
        {
            if (Program.PreviewOnly) return;
            string status;
            bool ok = keyboardLed.Initialize(out status);
            ledStatus.Text = ok ? "LED: " + status : "LED: " + status;
            ledStatus.ForeColor = ok ? Color.FromArgb(105, 211, 136) : Color.FromArgb(255, 177, 97);
        }

        private void UpdateKeyboardLed(DateTime now)
        {
            if ((now - lastLedUpdate).TotalMilliseconds < 33)
            {
                return;
            }

            lastLedUpdate = now;
            if (!ledEnabled.Checked)
            {
                ArxMetrics.LiveHex = "";
                return;
            }

            if (!keyboardLed.IsConnected)
            {
                ConnectLed();
            }

            float sensitivity = ledSensitivity.Value / 100f;
            float bass = Clamp01(audio.Bass * (ledBassGain.Value / 100f) * sensitivity);
            float mid = Clamp01(audio.Mid * (ledMidGain.Value / 100f) * sensitivity);
            float treble = Clamp01(audio.Treble * (ledTrebleGain.Value / 100f) * sensitivity);
            float volume = Clamp01(audio.Peak * sensitivity);

            if (volume > 0.012f || bass > 0.025f || mid > 0.025f || treble > 0.025f)
            {
                lastLedSound = now;
            }

            bool idle = (now - lastLedSound).TotalMilliseconds >= ledIdleTime.Value * 100.0;
            ledEffects.IdleBrightness = ledIdleBrightness.Value / 100f;
            float smooth = ledSmooth.Value / 100f;
            Color color = ledEffects.GetColor(
                ledMode.SelectedItem == null ? "Visualizer" : ledMode.SelectedItem.ToString(),
                bass,
                mid,
                treble,
                volume,
                ledBaseColor,
                smooth,
                idle);

            keyboardLed.SetColor(color);
            ledPreview.BackColor = color;
            // o Arx usa a cor escolhida para o teclado (a base, não a que pisca com a música)
            ArxMetrics.KeyboardHex = "#" + ledBaseColor.R.ToString("x2") + ledBaseColor.G.ToString("x2") + ledBaseColor.B.ToString("x2");
            ArxMetrics.LiveHex = color.R.ToString("x2") + color.G.ToString("x2") + color.B.ToString("x2");
            ledBandsLabel.Text = string.Format("Graves {0:0}% | Medios {1:0}% | Agudos {2:0}%", bass * 100, mid * 100, treble * 100);
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }

        private void ToggleLed()
        {
            ledEnabled.Checked = !ledEnabled.Checked;
            if (ledEnabled.Checked)
            {
                ConnectLed();
            }
            else
            {
                keyboardLed.Off();
            }
            UpdateLedPreview();
            SaveSettingsNow();
        }

        private void NextLedMode()
        {
            if (ledMode.Items.Count == 0) return;
            ledMode.SelectedIndex = (ledMode.SelectedIndex + 1) % ledMode.Items.Count;
            ledEffects.Reset();
            SaveSettingsNow();
        }

        private void NextLedColor()
        {
            if (ledColorPreset.Items.Count == 0) return;
            ledColorPreset.SelectedIndex = (ledColorPreset.SelectedIndex + 1) % ledColorPreset.Items.Count;
            ApplyLedPresetColor();
            SaveSettingsNow();
        }

        private void PickLedColor()
        {
            using (ColorDialog dialog = new ColorDialog())
            {
                dialog.Color = ledBaseColor;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                ledBaseColor = dialog.Color;
                UpdateLedPreview();
                SaveSettingsNow();
            }
        }

        private void ApplyLedPresetColor()
        {
            string preset = ledColorPreset.SelectedItem == null ? "Blue" : ledColorPreset.SelectedItem.ToString();
            if (preset == "Cyan") ledBaseColor = Color.FromArgb(0, 210, 255);
            else if (preset == "Purple") ledBaseColor = Color.FromArgb(165, 88, 255);
            else if (preset == "White") ledBaseColor = Color.White;
            else if (preset == "Red") ledBaseColor = Color.FromArgb(255, 45, 35);
            else if (preset == "Green") ledBaseColor = Color.FromArgb(40, 230, 110);
            else if (preset == "Orange") ledBaseColor = Color.FromArgb(255, 140, 20);
            else ledBaseColor = Color.FromArgb(0, 128, 255);
            UpdateLedPreview();
        }

        private void UpdateLedPreview()
        {
            ledPreview.BackColor = ledEnabled.Checked ? ledBaseColor : Color.Black;
        }

        private static Color ParseColor(string value, Color fallback)
        {
            string[] parts = (value ?? "").Split(',');
            if (parts.Length != 3) return fallback;
            int r, g, b;
            if (!int.TryParse(parts[0], out r) || !int.TryParse(parts[1], out g) || !int.TryParse(parts[2], out b)) return fallback;
            return Color.FromArgb(Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, b)));
        }
        private void QueueSystemUpdate(int fallbackDisplayFps)
        {
            if (Interlocked.CompareExchange(ref systemUpdatePending, 1, 0) != 0)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    system.Update(fallbackDisplayFps);
                }
                finally
                {
                    Interlocked.Exchange(ref systemUpdatePending, 0);
                }
            });
        }

        private void QueueLcdSend(byte[] monoFrame, byte[] colorFrame, DateTime queuedAt)
        {
            if (monoFrame == null && colorFrame == null)
            {
                return;
            }
            if (Interlocked.CompareExchange(ref lcdSendPending, 1, 0) != 0)
            {
                return;
            }

            lastLcdSend = queuedAt;
            lcdSendStarted = queuedAt;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (monoFrame != null) lcd.SendMonoBytes(monoFrame);
                    if (colorFrame != null) lcd.SendColorBytes(colorFrame);
                    lcdSendStuckCount = 0;
                }
                catch
                {
                }
                finally
                {
                    Interlocked.Exchange(ref lcdSendPending, 0);
                }
            });
        }

        private int LcdFrameIntervalMs()
        {
            int fps = ComboInt(lcdFps, 60);
            return 1000 / Math.Max(1, Math.Min(60, fps));
        }

        private int PreviewFrameIntervalMs()
        {
            int fps = ComboInt(previewFps, 30);
            return Math.Max(16, 1000 / Math.Max(1, fps));
        }

        private int ComboInt(ComboBox combo, int fallback)
        {
            if (combo.SelectedItem == null) return fallback;
            int value;
            return int.TryParse(combo.SelectedItem.ToString(), out value) ? value : fallback;
        }

        private void UpdateAudioSpectrum(DateTime now)
        {
            double elapsed = (now - lastAudioSpectrumUpdate).TotalSeconds;
            if (elapsed < 0.010)
            {
                return;
            }

            float dt = (float)Math.Min(0.1, elapsed);
            lastAudioSpectrumUpdate = now;
            audio.CopySpectrum(spectrumRaw);
            audio.CopyWaveform(waveSamples);
            float gain = visualizerGain;
            float attack = 1f - (float)Math.Exp(-dt * 38.0);
            float fall = visualizerFall * dt;
            for (int i = 0; i < spectrum.Length; i++)
            {
                float target = Math.Min(1f, spectrumRaw[i] * gain);
                if (target > spectrum[i])
                {
                    spectrum[i] += (target - spectrum[i]) * attack;
                }
                else
                {
                    spectrum[i] = Math.Max(target, spectrum[i] - fall);
                }

                if (spectrum[i] >= spectrumPeaks[i])
                {
                    spectrumPeaks[i] = spectrum[i];
                    peakHoldUntil[i] = now.AddMilliseconds(350);
                }
                else if (now > peakHoldUntil[i])
                {
                    spectrumPeaks[i] = Math.Max(spectrum[i], spectrumPeaks[i] - dt * 0.9f);
                }
            }
        }




        private void HandleButtons()
        {
            if (!lcd.IsInitialized)
            {
                return;
            }

            int mask = lcd.ButtonMask();
            int pressed = mask & ~lastButtonMask;
            lastButtonMask = mask;
            if (pressed == 0)
            {
                return;
            }

            LogitechButton[] mono = { LogitechButton.MonoButton0, LogitechButton.MonoButton1, LogitechButton.MonoButton2, LogitechButton.MonoButton3 };
            for (int i = 0; i < mono.Length; i++)
            {
                if ((pressed & (int)mono[i]) != 0) RunAction(ButtonActionName(i));
            }

            // G19: setas trocam de pagina, cima/baixo/OK/cancelar usam as acoes dos botoes 1-4.
            if ((pressed & (int)LogitechButton.ColorLeft) != 0) RunAction("Pagina anterior");
            if ((pressed & (int)LogitechButton.ColorRight) != 0) RunAction("Proxima pagina");
            if ((pressed & (int)LogitechButton.ColorUp) != 0) RunAction(ButtonActionName(0));
            if ((pressed & (int)LogitechButton.ColorDown) != 0) RunAction(ButtonActionName(1));
            if ((pressed & (int)LogitechButton.ColorOk) != 0) RunAction(ButtonActionName(2));
            if ((pressed & (int)LogitechButton.ColorCancel) != 0) RunAction(ButtonActionName(3));
            if ((pressed & (int)LogitechButton.ColorMenu) != 0) RunAction("Dashboard");
        }

        private string ButtonActionName(int index)
        {
            if (index < 0 || index >= buttonActions.Length || buttonActions[index].SelectedItem == null) return "";
            return buttonActions[index].SelectedItem.ToString();
        }

        private void RunAction(string action)
        {
            lastAutoRotate = DateTime.UtcNow;
            if (action == "Dashboard") CycleGroup(0);
            else if (action == "System") CycleGroup(1);
            else if (action == "Meters") CycleGroup(2);
            else if (action == "Custom") CycleGroup(3);
            else if (action == "Player" || action == "Player/Volume") OpenOrCycleGroup(PlayerPages);
            else if (action == "Visual") OpenOrCycleGroup(VisualPages);
            else if (action == "Rede") OpenOrCycleGroup(NetPages);
            else if (action == "Info") OpenOrCycleGroup(InfoPages);
            else if (action.StartsWith("Custom ")) OpenPage(PageFromName(action));
            else if (action == "Proxima pagina") StepPage(1);
            else if (action == "Pagina anterior") StepPage(-1);
            else if (action == "Play/Pause") SystemExtras.SendMediaKey(SystemExtras.VK_MEDIA_PLAY_PAUSE);
            else if (action == "Proxima musica") SystemExtras.SendMediaKey(SystemExtras.VK_MEDIA_NEXT_TRACK);
            else if (action == "Musica anterior") SystemExtras.SendMediaKey(SystemExtras.VK_MEDIA_PREV_TRACK);
            else if (action == "Volume +") SystemExtras.ChangeVolume(0.05f);
            else if (action == "Volume -") SystemExtras.ChangeVolume(-0.05f);
            else if (action == "Mudo") SystemExtras.ToggleMute();
            else if (action == "LED Toggle") ToggleLed();
            else if (action == "LED Next Mode") NextLedMode();
            else if (action == "LED Next Color") NextLedColor();
            else if (action == "Inverter LCD") { invertMono = !invertMono; SyncOptionControls(); MarkProfileDirty(); }
            else if (action == "Nenhuma" || action == "") { }
            else OpenOrCycle(LcdPage.Dashboard);
        }

        private void StepPage(int direction)
        {
            List<LcdPage> pages = PageItems.Select(item => PageFromName(item.ToString())).Where(HasPageWidgets).ToList();
            if (pages.Count == 0) return;
            int index = pages.IndexOf(page);
            int next = index < 0 ? 0 : (index + direction + pages.Count) % pages.Count;
            OpenPage(pages[next]);
        }

        private void OpenOrCycleGroup(LcdPage[] pages)
        {
            if (pages == null || pages.Length == 0)
            {
                return;
            }

            int index = Array.IndexOf(pages, page);
            OpenPage(index < 0 ? pages[0] : pages[(index + 1) % pages.Length]);
        }

        private void OpenOrCycle(LcdPage next)
        {
            if (page == next)
            {
                CyclePage(next);
                return;
            }

            OpenPage(next);
        }

        private void CyclePage(LcdPage current)
        {
            CycleGroup(GroupOf(current));
        }

        private void OpenPage(LcdPage next)
        {
            if (page != next)
            {
                if (page != LcdPage.Notification) pageStack.Add(page);
                if (pageStack.Count > 8) pageStack.RemoveAt(0);
                pageChangedAt = DateTime.UtcNow;
            }
            page = next;
            SyncPageSelector();
            if (next != LcdPage.Notification)
            {
                MarkProfileDirty();
                RefreshWidgetList();
            }
            lastLcdSend = DateTime.MinValue;
        }

        private void GoBackOrSettings()
        {
            if (pageStack.Count > 0)
            {
                page = pageStack[pageStack.Count - 1];
                pageStack.RemoveAt(pageStack.Count - 1);
            }
            else
            {
                page = page == LcdPage.Dashboard ? LcdPage.SystemDetail : LcdPage.Dashboard;
            }
            SyncPageSelector();
        }

        private void SyncPageSelector()
        {
            if (pageSelector.Items.Count == 0)
            {
                return;
            }

            updatingPageSelector = true;
            pageSelector.SelectedItem = PageName(page);
            updatingPageSelector = false;

            if (editorPageSelector.Items.Count > 0)
            {
                updatingEditorPageSelector = true;
                editorPageSelector.SelectedItem = PageName(page);
                updatingEditorPageSelector = false;
            }
        }

        private LcdPage PageFromName(string name)
        {
            PageInfo registered = FindPageByName(name);
            if (registered != null) return registered.Id;
            if (name == "Dashboard 2") return LcdPage.DashboardAlt;
            if (name == "Dashboard 3") return LcdPage.DashboardCompact;
            if (name == "System" || name == "Sistema") return LcdPage.SystemDetail;
            if (name == "System 2") return LcdPage.SystemAlt;
            if (name == "System 3") return LcdPage.SystemCompact;
            if (name == "Meters" || name == "Audio") return LcdPage.AudioDetail;
            if (name == "Meters 2") return LcdPage.AudioAlt;
            if (name == "Meters XP") return LcdPage.AudioXp;
            if (name == "Player") return LcdPage.Player;
            if (name == "Player 2") return LcdPage.Player2;
            if (name == "Player 3") return LcdPage.Player3;
            if (name == "Visual") return LcdPage.Visual1;
            if (name == "Visual 2") return LcdPage.Visual2;
            if (name == "Visual 3") return LcdPage.Visual3;
            if (name == "Rede") return LcdPage.Net1;
            if (name == "Rede 2") return LcdPage.Net2;
            if (name == "Rede 3") return LcdPage.Net3;
            if (name == "Info") return LcdPage.Info1;
            if (name == "Info 2") return LcdPage.Info2;
            if (name == "Info 3") return LcdPage.Info3;
            if (name == "Custom 1") return LcdPage.Custom1;
            if (name == "Custom 2") return LcdPage.Custom2;
            if (name == "Custom 3") return LcdPage.Custom3;
            if (name == "Custom 4") return LcdPage.Custom4;
            if (name == "Custom 5") return LcdPage.Custom5;
            return LcdPage.Dashboard;
        }

        private LcdPage EditorPage()
        {
            if (editorPageSelector.SelectedItem == null)
            {
                return page == LcdPage.Notification ? LcdPage.Dashboard : page;
            }
            return PageFromName(editorPageSelector.SelectedItem.ToString());
        }

        private Bitmap RenderMonoFrame()
        {
            Bitmap bitmap = new Bitmap(160, 43, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                RenderLayout(g);
            }
            return bitmap;
        }

        // Desenha a pagina atual em coordenadas logicas 160x43 (o G19 usa a mesma rotina com escala).
        private void RenderLayout(Graphics g)
        {
            RenderLayoutInto(g, Palette.For(theme), true);
        }

        private void LcdText(Graphics g, string text, Font font, Brush brush, int x, int y)
        {
            SolidBrush solid = brush as SolidBrush;
            Color color = solid == null ? Color.White : solid.Color;
            using (Brush pixel = new SolidBrush(color))
            {
                DrawBitmapText(g, text, pixel, x, y);
            }
        }





        private void DrawSevenSegmentText(Graphics g, string text, Brush brush, int x, int y, int scale, int maxWidth)
        {
            int cursor = x;
            int s = Math.Max(1, Math.Min(4, scale));
            int w = 4 * s;
            int h = 7 * s;
            int right = Math.Min(160, x + Math.Max(0, maxWidth));
            string value = text ?? "";
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (cursor + w > right) break;
                if (c >= '0' && c <= '9')
                {
                    DrawSevenDigit(g, brush, cursor, y, s, c - '0');
                    cursor += 5 * s;
                }
                else if (c == ':' || c == '.')
                {
                    g.FillRectangle(brush, cursor + s, y + 2 * s, s, s);
                    g.FillRectangle(brush, cursor + s, y + 5 * s, s, s);
                    cursor += 3 * s;
                }
                else
                {
                    DrawBitmapText(g, c.ToString(), brush, cursor, y, s, Math.Max(1, right - cursor));
                    cursor += 6 * s;
                }
            }
        }

        private void DrawSevenDigit(Graphics g, Brush brush, int x, int y, int s, int digit)
        {
            bool[,] segments =
            {
                { true, true, true, false, true, true, true },
                { false, false, true, false, false, true, false },
                { true, false, true, true, true, false, true },
                { true, false, true, true, false, true, true },
                { false, true, true, true, false, true, false },
                { true, true, false, true, false, true, true },
                { true, true, false, true, true, true, true },
                { true, false, true, false, false, true, false },
                { true, true, true, true, true, true, true },
                { true, true, true, true, false, true, true }
            };
            bool[] d = new bool[7];
            for (int i = 0; i < 7; i++) d[i] = segments[digit, i];
            if (d[0]) g.FillRectangle(brush, x + s, y, 3 * s, s);
            if (d[1]) g.FillRectangle(brush, x, y + s, s, 2 * s);
            if (d[2]) g.FillRectangle(brush, x + 4 * s, y + s, s, 2 * s);
            if (d[3]) g.FillRectangle(brush, x + s, y + 3 * s, 3 * s, s);
            if (d[4]) g.FillRectangle(brush, x, y + 4 * s, s, 2 * s);
            if (d[5]) g.FillRectangle(brush, x + 4 * s, y + 4 * s, s, 2 * s);
            if (d[6]) g.FillRectangle(brush, x + s, y + 6 * s, 3 * s, s);
        }

        private char NormalizeGlyphChar(char c)
        {
            if (c == 'á' || c == 'à' || c == 'â' || c == 'ã') return 'a';
            if (c == 'é' || c == 'ê') return 'e';
            if (c == 'í') return 'i';
            if (c == 'ó' || c == 'ô' || c == 'õ') return 'o';
            if (c == 'ú') return 'u';
            if (c == 'ç') return 'c';
            if (c == 'Á' || c == 'À' || c == 'Â' || c == 'Ã') return 'A';
            if (c == 'É' || c == 'Ê') return 'E';
            if (c == 'Í') return 'I';
            if (c == 'Ó' || c == 'Ô' || c == 'Õ') return 'O';
            if (c == 'Ú') return 'U';
            if (c == 'Ç') return 'C';
            return c;
        }

        private string[] Glyph(char c)
        {
            switch (c)
            {
                case 'A': return new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" };
                case 'B': return new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" };
                case 'C': return new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" };
                case 'D': return new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" };
                case 'E': return new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" };
                case 'F': return new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" };
                case 'G': return new[] { "01111", "10000", "10000", "10111", "10001", "10001", "01110" };
                case 'H': return new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" };
                case 'I': return new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" };
                case 'J': return new[] { "00111", "00010", "00010", "00010", "10010", "10010", "01100" };
                case 'K': return new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" };
                case 'L': return new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" };
                case 'M': return new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" };
                case 'N': return new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" };
                case 'O': return new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" };
                case 'P': return new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" };
                case 'Q': return new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" };
                case 'R': return new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" };
                case 'S': return new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" };
                case 'T': return new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" };
                case 'U': return new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" };
                case 'V': return new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" };
                case 'W': return new[] { "10001", "10001", "10001", "10101", "10101", "10101", "01010" };
                case 'X': return new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" };
                case 'Y': return new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" };
                case 'Z': return new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" };
                case 'a': return new[] { "00000", "00000", "01110", "00001", "01111", "10001", "01111" };
                case 'b': return new[] { "10000", "10000", "10110", "11001", "10001", "10001", "11110" };
                case 'c': return new[] { "00000", "00000", "01110", "10000", "10000", "10000", "01110" };
                case 'd': return new[] { "00001", "00001", "01101", "10011", "10001", "10001", "01111" };
                case 'e': return new[] { "00000", "00000", "01110", "10001", "11111", "10000", "01110" };
                case 'f': return new[] { "00110", "01001", "01000", "11100", "01000", "01000", "01000" };
                case 'g': return new[] { "00000", "01111", "10001", "10001", "01111", "00001", "01110" };
                case 'h': return new[] { "10000", "10000", "10110", "11001", "10001", "10001", "10001" };
                case 'i': return new[] { "00100", "00000", "01100", "00100", "00100", "00100", "01110" };
                case 'j': return new[] { "00010", "00000", "00110", "00010", "00010", "10010", "01100" };
                case 'k': return new[] { "10000", "10000", "10010", "10100", "11000", "10100", "10010" };
                case 'l': return new[] { "01100", "00100", "00100", "00100", "00100", "00100", "01110" };
                case 'm': return new[] { "00000", "00000", "11010", "10101", "10101", "10101", "10101" };
                case 'n': return new[] { "00000", "00000", "10110", "11001", "10001", "10001", "10001" };
                case 'o': return new[] { "00000", "00000", "01110", "10001", "10001", "10001", "01110" };
                case 'p': return new[] { "00000", "11110", "10001", "11110", "10000", "10000", "10000" };
                case 'q': return new[] { "00000", "01111", "10001", "01111", "00001", "00001", "00001" };
                case 'r': return new[] { "00000", "00000", "10110", "11001", "10000", "10000", "10000" };
                case 's': return new[] { "00000", "00000", "01111", "10000", "01110", "00001", "11110" };
                case 't': return new[] { "01000", "01000", "11100", "01000", "01000", "01001", "00110" };
                case 'u': return new[] { "00000", "00000", "10001", "10001", "10001", "10011", "01101" };
                case 'v': return new[] { "00000", "00000", "10001", "10001", "10001", "01010", "00100" };
                case 'w': return new[] { "00000", "00000", "10001", "10101", "10101", "10101", "01010" };
                case 'x': return new[] { "00000", "00000", "10001", "01010", "00100", "01010", "10001" };
                case 'y': return new[] { "00000", "10001", "10001", "01111", "00001", "10001", "01110" };
                case 'z': return new[] { "00000", "00000", "11111", "00010", "00100", "01000", "11111" };
                case '0': return new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" };
                case '1': return new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" };
                case '2': return new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" };
                case '3': return new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" };
                case '4': return new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" };
                case '5': return new[] { "11111", "10000", "10000", "11110", "00001", "00001", "11110" };
                case '6': return new[] { "01110", "10000", "10000", "11110", "10001", "10001", "01110" };
                case '7': return new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" };
                case '8': return new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" };
                case '9': return new[] { "01110", "10001", "10001", "01111", "00001", "00001", "01110" };
                case ':': return new[] { "00000", "00100", "00100", "00000", "00100", "00100", "00000" };
                case '-': return new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" };
                case '/': return new[] { "00001", "00010", "00010", "00100", "01000", "01000", "10000" };
                case '.': return new[] { "00000", "00000", "00000", "00000", "00000", "01100", "01100" };
                case '%': return new[] { "11001", "11010", "00010", "00100", "01000", "01011", "10011" };
                case '?': return new[] { "01110", "10001", "00001", "00010", "00100", "00000", "00100" };
                case '+': return new[] { "00000", "00100", "00100", "11111", "00100", "00100", "00000" };
                case ' ': return new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" };
                default: return new[] { "11111", "10001", "00010", "00100", "00000", "00100", "00100" };
            }
        }

        private void DrawDashboard(Graphics g, Brush fg, Brush dim, Pen pen, Pen dimPen, Font tiny, Font small)
        {
            DrawPanel(g, dimPen, 3, 11, 52, 18, "SYS");
            LcdText(g, "Cpu", tiny, dim, 7, 14);
            DrawSegmentBar(g, pen, dimPen, 23, 14, 27, 5, system.Cpu / 100f);
            LcdText(g, "Mem", tiny, dim, 7, 22);
            DrawSegmentBar(g, pen, dimPen, 23, 22, 27, 5, system.Memory / 100f);

            DrawPanel(g, dimPen, 58, 11, 39, 18, "IO");
            LcdText(g, "Net", tiny, dim, 61, 14);
            LcdText(g, Short(system.NetworkKbps.ToString("0") + "K", 5), tiny, fg, 79, 14);
            LcdText(g, "Vol", tiny, dim, 61, 22);
            DrawSegmentBar(g, pen, dimPen, 79, 22, 14, 5, audio.Peak);

            DrawPanel(g, dimPen, 100, 11, 57, 18, "LINK");
            LcdText(g, BluetoothLabel(), tiny, fg, 104, 14);
            LcdText(g, "NET " + (system.NetworkKbps > 1 ? "ON" : "IDLE"), tiny, dim, 104, 22);

            DrawPanel(g, dimPen, 3, 31, 154, 10, "VU");
            LcdText(g, "L", tiny, dim, 7, 33);
            DrawBar(g, pen, 17, 33, 58, 5, audio.LeftPeak);
            LcdText(g, "R", tiny, dim, 82, 33);
            DrawBar(g, pen, 92, 33, 58, 5, audio.RightPeak);

            DrawSoftButtons(g, fg, dim, pen, tiny);
        }

        private void DrawPanel(Graphics g, Pen pen, int x, int y, int width, int height, string title)
        {
            g.DrawRectangle(pen, x, y, width, height);
        }

        private void DrawSoftButtons(Graphics g, Brush fg, Brush dim, Pen pen, Font tiny)
        {
            string[] labels = { "D", "C", "A", "S" };
            for (int i = 0; i < labels.Length; i++)
            {
                int x = 102 + i * 14;
                g.DrawRectangle(pen, x, 33, 11, 7);
                LcdText(g, labels[i], tiny, i == 0 ? fg : dim, x + 3, 34);
            }
            LcdText(g, "LCD", tiny, dim, 135, 34);
        }

        private void DrawSegmentBar(Graphics g, Pen pen, Pen dimPen, int x, int y, int width, int height, float value)
        {
            int segments = 4;
            if (barMode.SelectedIndex == 1) segments = 3;
            else if (barMode.SelectedIndex == 2) segments = 5;
            else if (barMode.SelectedIndex == 3) segments = 1;

            value = Math.Max(0, Math.Min(1, value));
            int activePixels = (int)Math.Round(width * value);
            for (int i = 0; i < width; i++)
            {
                Pen usePen = i < activePixels ? pen : dimPen;
                if (segments > 1 && i % Math.Max(1, width / segments) == 0)
                {
                    g.DrawLine(dimPen, x + i, y - 1, x + i, y + height);
                }
                if (i < activePixels)
                {
                    g.DrawLine(usePen, x + i, y, x + i, y + height - 1);
                }
            }
            g.DrawRectangle(dimPen, x - 1, y - 1, width + 1, height + 1);
        }

        private void DrawMiniLoadBlocks(Graphics g, Pen pen, int x, int y, int width, int height, float value)
        {
            value = Math.Max(0, Math.Min(1, value));
            int blocks = Math.Max(1, width / 5);
            int active = (int)Math.Round(blocks * value);
            for (int i = 0; i < blocks; i++)
            {
                int bx = x + i * 5;
                if (i < active)
                {
                    g.FillRectangle(pen.Brush, bx, y, 3, height);
                }
                else
                {
                    g.DrawRectangle(pen, bx, y, 3, height);
                }
            }
        }

        private bool IsBluetoothLikelyActive()
        {
            UpdateBluetoothStatus();
            return bluetoothOn;
        }

        private bool IsBluetoothLikelyConnected()
        {
            UpdateBluetoothStatus();
            return bluetoothConnected;
        }

        private string BluetoothLabel()
        {
            UpdateBluetoothStatus();
            if (bluetoothConnected) return "BT CON";
            return bluetoothOn ? "BT ON" : "BT OFF";
        }

        private void UpdateBluetoothStatus()
        {
            if ((DateTime.UtcNow - lastBluetoothCheck).TotalSeconds < 5)
            {
                return;
            }

            lastBluetoothCheck = DateTime.UtcNow;
            bool isOn = false;
            bool isConnected = false;

            try
            {
                isConnected = NetworkInterface.GetAllNetworkInterfaces()
                    .Any(n => n.Name.ToUpperInvariant().Contains("BLUETOOTH")
                        && n.OperationalStatus == OperationalStatus.Up
                        && (n.GetIPv4Statistics().BytesReceived + n.GetIPv4Statistics().BytesSent) > 0);
                isOn = isConnected;
            }
            catch
            {
            }

            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name, Status, PNPClass FROM Win32_PnPEntity WHERE PNPClass='Bluetooth'"))
                {
                    foreach (ManagementObject device in searcher.Get())
                    {
                        string name = Convert.ToString(device["Name"] ?? "");
                        string status = Convert.ToString(device["Status"] ?? "");
                        if (status.Equals("OK", StringComparison.OrdinalIgnoreCase))
                        {
                            isOn = true;
                            string upper = name.ToUpperInvariant();
                            bool looksLikeRadio = upper.Contains("ADAPTER")
                                || upper.Contains("RADIO")
                                || upper.Contains("ENUMERATOR")
                                || upper.Contains("PROTOCOL")
                                || upper.Contains("RFCOMM")
                                || upper.Contains("TRANSPORT")
                                || upper.Contains("INTEL")
                                || upper.Contains("REALTEK")
                                || upper.Contains("MEDIATEK")
                                || upper.Contains("QUALCOMM");
                            bool looksConnectedDevice = upper.Contains("MOUSE")
                                || upper.Contains("KEYBOARD")
                                || upper.Contains("HEADPHONE")
                                || upper.Contains("HEADSET")
                                || upper.Contains("AUDIO")
                                || upper.Contains("CONTROLLER")
                                || upper.Contains("PHONE");
                            if (!looksLikeRadio && looksConnectedDevice)
                            {
                                isConnected = true;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            bluetoothOn = isOn;
            bluetoothConnected = isConnected;
        }

        private void DrawSystem(Graphics g, Brush fg, Brush dim, Pen pen, Font tiny, Font small, bool full)
        {
            if (!full || systemPage == 0)
            {
                LcdText(g, "Cpu", tiny, dim, 5, 14);
                DrawBar(g, pen, 31, 15, 78, 6, system.Cpu / 100f);
                LcdText(g, ((int)system.Cpu) + "%", tiny, fg, 116, 14);
                LcdText(g, "Ram", tiny, dim, 5, 23);
                DrawBar(g, pen, 31, 24, 78, 6, system.Memory / 100f);
                LcdText(g, ((int)system.Memory) + "%", tiny, fg, 116, 23);
                LcdText(g, "Net " + system.NetworkKbps.ToString("0") + "kb/s", tiny, fg, 5, 34);
                LcdText(g, "Vol " + (audio.Peak * 100).ToString("0") + "%", tiny, fg, 105, 34);
            }
            else if (systemPage == 1)
            {
                LcdText(g, "Connectivity", tiny, fg, 5, 13);
                LcdText(g, BluetoothLabel().Replace("BT CON", "BT CONNECTED"), tiny, fg, 5, 24);
                LcdText(g, "NET " + (system.NetworkKbps > 1 ? "ON" : "OFF"), tiny, fg, 5, 34);
            }
            else
            {
                LcdText(g, "System bars", tiny, fg, 5, 13);
                LcdText(g, "Cpu", tiny, dim, 5, 23);
                DrawMiniLoadBlocks(g, pen, 29, 23, 95, 6, system.Cpu / 100f);
                LcdText(g, "Ram", tiny, dim, 5, 33);
                DrawMiniLoadBlocks(g, pen, 29, 33, 95, 6, system.Memory / 100f);
            }
        }

        private void DrawAudioDetail(Graphics g, Brush fg, Brush dim, Pen pen, Font tiny, Font small)
        {
            LcdText(g, "Meters", small, fg, 5, 13);
            DrawMiniVisualizer(g, pen, 5, 24, 150, 10);
            LcdText(g, "L", tiny, dim, 5, 36);
            DrawBar(g, pen, 16, 36, 58, 5, audio.LeftPeak);
            LcdText(g, "R", tiny, dim, 83, 36);
            DrawBar(g, pen, 94, 36, 58, 5, audio.RightPeak);
        }

        private void DrawAnalogVu(Graphics g, Pen pen, int x, int y, int width, int height, float value)
        {
            value = Math.Max(0, Math.Min(1, value));
            g.DrawArc(pen, x, y, width, height * 2, 180, 180);
            int centerX = x + width / 2;
            int centerY = y + height;
            double angle = Math.PI + (Math.PI * value);
            int needleX = centerX + (int)(Math.Cos(angle) * (width / 2 - 4));
            int needleY = centerY + (int)(Math.Sin(angle) * (height - 2));
            g.DrawLine(pen, centerX, centerY, needleX, needleY);
            g.FillRectangle(pen.Brush, centerX - 1, centerY - 1, 3, 3);
            LcdText(g, "0", null, pen.Brush, x, y + height - 1);
            LcdText(g, "100", null, pen.Brush, x + width - 18, y + height - 1);
        }

        private void DrawStereoAnalogVu(Graphics g, Pen pen, int x, int y, int width, int height)
        {
            int gap = 6;
            int half = Math.Max(20, (width - gap) / 2);
            DrawAnalogVu(g, pen, x, y, half, height, audio.LeftPeak);
            DrawAnalogVu(g, pen, x + half + gap, y, half, height, audio.RightPeak);
        }

        private void DrawPlayer(Graphics g, Brush fg, Brush dim, Pen pen, Font tiny, Font medium)
        {
            if (playerPage == 0)
            {
                LcdText(g, "PLAYER / VOLUME", tiny, dim, 5, 13);
                LcdText(g, "SYSTEM", medium, fg, 5, 22);
                DrawBar(g, pen, 65, 25, 78, 7, audio.Peak);
                LcdText(g, (audio.Peak * 100).ToString("0") + "%", tiny, fg, 145, 25);
            }
            else
            {
                LcdText(g, "Stereo VU", tiny, dim, 5, 13);
                DrawStereoVu(g, pen, 8, 24, 140, 9);
                DrawMiniVisualizer(g, pen, 5, 36, 145, 5);
            }
        }

        private void DrawMetersPage(Graphics g, Brush fg, Brush dim, Pen pen, Font tiny, Font small)
        {
            LcdText(g, "Meters", small, fg, 5, 13);
            DrawMiniVisualizer(g, pen, 5, 23, 150, 10);
            DrawStereoVu(g, pen, 5, 36, 150, 5);
        }

        private void DrawLcdNotification(Graphics g, Brush fg, Brush dim, Pen pen, Pen dimPen)
        {
            // cabecalho invertido com sino
            g.FillRectangle(fg, 0, 0, 160, 10);
            Palette palette = Palette.For(theme);
            using (Brush bg = new SolidBrush(palette.Background))
            {
                DrawPixelIcon(g, bg, 2, 1, 6, 1); // sino
                DrawBitmapText(g, Short(lcdNotificationTitle, 22).ToUpperInvariant(), bg, 12, 1, 1, 116);
                DrawBitmapText(g, DateTime.Now.ToString("HH:mm"), bg, 129, 1, 1, 31);
            }

            string body = lcdNotificationBody ?? "";
            int textWidth = MeasureBitmapText(body, 1);
            int areaWidth = 156;
            if (textWidth <= areaWidth)
            {
                DrawBitmapText(g, body, fg, 2, 15, 1, areaWidth);
            }
            else
            {
                // rolagem suave do texto longo
                double seconds = (DateTime.UtcNow - notificationShownAt).TotalSeconds;
                int travel = textWidth + 30;
                double cycle = 3.0 + travel / Math.Max(1f, scrollSpeed);
                double t = seconds % cycle;
                int offset = t < 3.0 ? 0 : (int)Math.Floor((t - 3.0) * scrollSpeed);
                Region old = g.Clip;
                g.SetClip(new Rectangle(2, 14, areaWidth, 10));
                DrawBitmapText(g, body, fg, 2 - offset, 15, 1, textWidth + 4, true);
                DrawBitmapText(g, body, fg, 2 - offset + travel, 15, 1, textWidth + 4, true);
                g.Clip = old;
            }

            // barra de tempo restante
            double total = Math.Max(1, notificationSeconds);
            double left = Math.Max(0, (lcdNotificationUntil - DateTime.UtcNow).TotalSeconds);
            int bar = (int)(156 * (left / total));
            g.DrawRectangle(dimPen, 1, 38, 157, 3);
            if (bar > 0) g.FillRectangle(fg, 2, 39, bar, 2);
        }

        private void DrawMiniVisualizer(Graphics g, Pen pen, int x, int y, int width, int height)
        {
            DrawMiniVisualizer(g, pen, x, y, width, height, 0);
        }

        private void DrawMiniVisualizer(Graphics g, Pen pen, int x, int y, int width, int height, int style)
        {
            int useStyle = style <= 0 ? visualStyle.SelectedIndex + 1 : style;
            int count = Math.Min(spectrum.Length, Math.Max(6, width / 4));
            if (useStyle >= 9)
            {
                count = Math.Max(8, Math.Min(Math.Max(8, width), 64));
            }
            if (useStyle == 10 || useStyle == 15)
            {
                count = Math.Max(8, Math.Min(Math.Max(8, width), 96));
            }
            for (int i = 0; i < count; i++)
            {
                int bx = x + (i * Math.Max(1, width)) / Math.Max(1, count);
                int nextBx = x + ((i + 1) * Math.Max(1, width)) / Math.Max(1, count);
                int step = Math.Max(1, nextBx - bx);
                int barWidth = Math.Max(1, step - 1);
                int spectrumIndex = Math.Min(spectrum.Length - 1, (i * spectrum.Length) / Math.Max(1, count));
                float level = spectrum[spectrumIndex];
                int h = Math.Max(1, (int)(level * height));
                int by = y + height - h;

                if (useStyle == 1)
                {
                    g.DrawLine(pen, bx, by, bx, y + height);
                }
                else if (useStyle == 5)
                {
                    int center = y + height / 2;
                    g.DrawLine(pen, bx, center - h / 2, bx, center + h / 2);
                }
                else if (useStyle == 6)
                {
                    g.DrawLine(pen, bx, by, bx, y + height);
                    if (h > 2) g.FillRectangle(pen.Brush, bx, Math.Max(y, by - 2), 2, 1);
                }
                else if (useStyle == 7)
                {
                    int mid = y + height / 2;
                    g.DrawLine(pen, bx, mid - h / 2, bx, mid + h / 2);
                    if (barWidth > 1) g.DrawLine(pen, bx + 1, mid - h / 3, bx + 1, mid + h / 3);
                }
                else if (useStyle == 8)
                {
                    int yy = y + (int)((1.0 - level) * Math.Max(1, height - 1));
                    g.FillRectangle(pen.Brush, bx, yy, Math.Max(1, barWidth), 1);
                }
                else if (useStyle == 9)
                {
                    g.DrawLine(pen, bx, by, bx, y + height);
                    if (step > 2) g.DrawLine(pen, bx + 1, by + 1, bx + 1, y + height);
                }
                else if (useStyle == 10)
                {
                    int yy = y + (int)((1.0f - level) * Math.Max(1, height - 1));
                    g.FillRectangle(pen.Brush, bx, yy, 1, 1);
                }
                else if (useStyle == 11)
                {
                    int mid = y + height / 2;
                    g.DrawLine(pen, bx, mid - h / 2, bx, mid + h / 2);
                    if (bx + 1 < x + width) g.DrawLine(pen, bx + 1, mid - h / 3, bx + 1, mid + h / 3);
                }
                else if (useStyle == 12)
                {
                    int yy = y + height - Math.Max(1, h);
                    g.DrawLine(pen, bx, yy, Math.Min(x + width - 1, bx + Math.Max(1, step - 1)), yy);
                    if (h > height / 2) g.DrawLine(pen, bx, yy + 2, Math.Min(x + width - 1, bx + Math.Max(1, step - 2)), yy + 2);
                }
                else if (useStyle == 13)
                {
                    int mid = y + height / 2;
                    g.DrawLine(pen, bx, mid, bx, by);
                    if (h > 2) g.FillRectangle(pen.Brush, bx, by, 2, 1);
                }
                else if (useStyle == 14)
                {
                    for (int yy = y + height - 1; yy > by; yy -= 2)
                    {
                        g.FillRectangle(pen.Brush, bx, yy, Math.Max(1, Math.Min(2, barWidth)), 1);
                    }
                }
                else if (useStyle == 15)
                {
                    int mid = y + height / 2;
                    g.DrawLine(pen, bx, mid - h / 2, bx, mid + h / 2);
                }
                else if (useStyle == 2)
                {
                    g.FillRectangle(pen.Brush, bx, by, barWidth, h);
                }
                else if (useStyle == 3)
                {
                    for (int yy = y + height; yy > by; yy -= 3)
                    {
                        g.DrawLine(pen, bx, yy, bx + barWidth, yy);
                    }
                }
                else if (useStyle == 4)
                {
                    g.FillRectangle(pen.Brush, bx, by, 1, 1);
                }
                else
                {
                    g.FillRectangle(pen.Brush, bx, by, barWidth, h);
                }
            }
        }

        private void DrawBar(Graphics g, Pen pen, int x, int y, int width, int height, float value)
        {
            g.DrawRectangle(pen, x, y, width, height);
            int fill = Math.Max(0, Math.Min(width - 2, (int)((width - 2) * value)));
            if (fill > 0)
            {
                g.FillRectangle(pen.Brush, x + 1, y + 1, fill, height - 1);
            }
        }

        private void DrawStyledBar(Graphics g, Pen pen, int x, int y, int width, int height, float value, int style)
        {
            value = Math.Max(0, Math.Min(1, value));
            int useStyle = style <= 0 ? 1 : style;
            if (useStyle == 1)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                int yy = y + Math.Max(0, height / 2);
                g.DrawLine(pen, x, yy, x + fill, yy);
                if (height > 3) g.DrawLine(pen, x, yy + 1, x + fill, yy + 1);
            }
            else if (useStyle == 2)
            {
                DrawBar(g, pen, x, y, width, height, value);
            }
            else if (useStyle == 3)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                for (int bx = 0; bx < fill; bx += 3)
                {
                    g.FillRectangle(pen.Brush, x + bx, y, 1, Math.Max(1, height));
                }
            }
            else if (useStyle == 4)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                g.DrawLine(pen, x, y + height / 2, x + fill, y + height / 2);
            }
            else if (useStyle == 5)
            {
                int dots = Math.Max(1, width / 4);
                int active = (int)(dots * value);
                for (int i = 0; i < active; i++)
                {
                    g.FillRectangle(pen.Brush, x + i * 4, y + height / 2, 2, 2);
                }
            }
            else if (useStyle == 6)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                int mid = y + Math.Max(0, height / 2);
                if (fill > 0)
                {
                    g.DrawLine(pen, x, mid, x + fill, mid);
                    if (height > 4) g.DrawLine(pen, x, mid + 1, x + Math.Max(0, fill - 2), mid + 1);
                    if (height > 6) g.FillRectangle(pen.Brush, x + Math.Max(0, fill - 2), mid - 2, 2, 5);
                }
            }
            else if (useStyle == 7)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                for (int bx = 0; bx < fill; bx += 2)
                {
                    g.DrawLine(pen, x + bx, y, x + bx, y + Math.Max(0, height - 1));
                }
                int cap = x + Math.Max(0, fill - 1);
                if (fill > 0) g.FillRectangle(pen.Brush, cap, y, 2, Math.Max(1, height));
            }
            else if (useStyle == 8)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                int mid = y + Math.Max(0, height / 2);
                g.DrawLine(pen, x, mid, x + fill, mid);
                if (height > 4)
                {
                    g.DrawLine(pen, x, mid - 2, x + fill / 2, mid - 2);
                    g.DrawLine(pen, x, mid + 2, x + fill / 2, mid + 2);
                }
            }
            else if (useStyle == 9)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                for (int bx = 0; bx < fill; bx += 2)
                {
                    int h = 1 + ((bx / 2) % Math.Max(1, height));
                    g.DrawLine(pen, x + bx, y + height - h, x + bx, y + height - 1);
                }
            }
            else if (useStyle == 10)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                int yy = y + Math.Max(0, height / 2);
                if (fill > 0) g.FillRectangle(pen.Brush, x, yy, fill, 1);
            }
            else if (useStyle == 11)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                int top = y + Math.Max(0, height / 3);
                int bottom = y + Math.Max(0, (height * 2) / 3);
                g.DrawLine(pen, x, top, x + fill, top);
                g.DrawLine(pen, x, bottom, x + fill, bottom);
            }
            else if (useStyle == 12)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                int mid = y + Math.Max(0, height / 2);
                for (int bx = 0; bx < fill; bx += 5)
                {
                    int length = Math.Min(3, fill - bx);
                    g.DrawLine(pen, x + bx, mid, x + bx + length, mid);
                    if (height > 4) g.DrawLine(pen, x + bx, mid + 2, x + bx + Math.Max(1, length - 1), mid + 2);
                }
            }
            else if (useStyle == 13)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                int mid = y + Math.Max(0, height / 2);
                g.DrawLine(pen, x, mid, x + fill, mid);
                if (fill > 0) g.FillRectangle(pen.Brush, x + Math.Max(0, fill - 1), y, 1, Math.Max(1, height));
            }
            else if (useStyle == 14)
            {
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                for (int bx = 0; bx < fill; bx += 2)
                {
                    for (int by = y + height - 1; by >= y; by -= 2)
                    {
                        g.FillRectangle(pen.Brush, x + bx, by, 1, 1);
                    }
                }
            }
            else if (useStyle == 15)
            {
                int fill = Math.Max(0, Math.Min(width / 2, (int)((width / 2) * value)));
                int mid = x + width / 2;
                int yy = y + Math.Max(0, height / 2);
                g.DrawLine(pen, mid - fill, yy, mid + fill, yy);
                if (height > 4) g.DrawLine(pen, mid - fill, yy + 1, mid + fill, yy + 1);
            }
            else
            {
                DrawBar(g, pen, x, y, width, height, value);
            }
        }

        private void DrawSpeakerVisualizer(Graphics g, Pen pen, int x, int y, int width, int height, int style)
        {
            int iconW = Math.Min(14, Math.Max(9, width / 6));
            int mid = y + Math.Max(1, height / 2);
            int bodyH = Math.Max(4, Math.Min(7, height - 1));
            g.DrawRectangle(pen, x, mid - bodyH / 2, 3, bodyH);
            g.DrawLine(pen, x + 3, mid - bodyH / 2, x + iconW - 5, y + 1);
            g.DrawLine(pen, x + 3, mid + bodyH / 2, x + iconW - 5, y + height - 2);
            g.DrawLine(pen, x + iconW - 5, y + 1, x + iconW - 5, y + height - 2);
            if (audio.Peak > 0.08f)
            {
                g.DrawLine(pen, x + iconW - 3, mid - 3, x + iconW - 1, mid - 1);
                g.DrawLine(pen, x + iconW - 3, mid + 3, x + iconW - 1, mid + 1);
            }
            DrawMiniVisualizer(g, pen, x + iconW + 1, y, Math.Max(1, width - iconW - 1), height, style);
        }

        private void DrawXpVisualizer(Graphics g, Pen pen, int x, int y, int width, int height, int style)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            int count = Math.Max(8, Math.Min(width / 2, 54));
            int step = Math.Max(1, width / count);
            int useStyle = style <= 0 ? 6 : style;
            for (int i = 0; i < count; i++)
            {
                int spectrumIndex = Math.Min(spectrum.Length - 1, (i * spectrum.Length) / count);
                float value = spectrum[spectrumIndex];
                int h = Math.Max(1, (int)(value * height));
                int bx = x + i * step;
                int by = y + height - h;

                if (useStyle == 8)
                {
                    int mid = y + height / 2;
                    g.DrawLine(pen, bx, mid - h / 2, bx, mid + h / 2);
                    if (h > 3) g.FillRectangle(pen.Brush, bx, Math.Max(y, mid - h / 2 - 2), 2, 1);
                }
                else if (useStyle == 9)
                {
                    int yy = y + (int)((1f - value) * Math.Max(1, height - 1));
                    g.FillRectangle(pen.Brush, bx, yy, Math.Max(1, step - 1), 1);
                }
                else
                {
                    g.DrawLine(pen, bx, by, bx, y + height - 1);
                    if (h > 2) g.FillRectangle(pen.Brush, bx, Math.Max(y, by - 2), Math.Max(1, step - 1), 1);
                }
            }
        }

        private void DrawXpStereoBars(Graphics g, Pen pen, int x, int y, int width, int height, int style)
        {
            int gap = Math.Max(1, height / 4);
            int halfHeight = Math.Max(1, (height - gap) / 2);
            DrawXpLevelStrip(g, pen, x, y, width, halfHeight, audio.LeftPeak, style);
            DrawXpLevelStrip(g, pen, x, y + halfHeight + gap, width, halfHeight, audio.RightPeak, style);
        }

        private void DrawXpLevelStrip(Graphics g, Pen pen, int x, int y, int width, int height, float value, int style)
        {
            value = Math.Max(0, Math.Min(1, value));
            int active = Math.Max(0, Math.Min(width, (int)(width * value)));
            int useStyle = style <= 0 ? 6 : style;
            for (int bx = 0; bx < active; bx += useStyle == 7 ? 2 : 1)
            {
                int localHeight = Math.Max(1, height - ((bx / 7) % Math.Max(1, height / 2 + 1)));
                g.DrawLine(pen, x + bx, y + height - localHeight, x + bx, y + height - 1);
            }
            if (active > 0)
            {
                g.FillRectangle(pen.Brush, x + active - 1, y, 2, height);
            }
        }


        private void DrawCpuCoreWaveBar(Graphics g, Pen pen, int x, int y, int width, int height)
        {
            float[] cores = system.CoreLoads;
            int count = Math.Max(1, Math.Min(4, cores.Length));
            int rowGap = Math.Max(1, height >= 8 ? 2 : 1);
            int available = Math.Max(1, height - ((count - 1) * rowGap));
            int rowHeight = Math.Max(1, available / count);
            for (int i = 0; i < count; i++)
            {
                float value = Math.Max(0, Math.Min(100, cores[i])) / 100f;
                int fill = Math.Max(0, Math.Min(width, (int)(width * value)));
                int yy = y + i * (rowHeight + rowGap);
                if (fill > 0)
                {
                    g.DrawLine(pen, x, yy, x + fill, yy);
                    if (rowHeight > 1) g.DrawLine(pen, x, yy + 1, x + fill, yy + 1);
                }
                int cap = x + Math.Max(0, fill - 1);
                if (fill > 0 && rowHeight > 2) g.FillRectangle(pen.Brush, cap, yy, 2, rowHeight);
            }
        }

        private void DrawNetInBar(Graphics g, Pen pen, Pen dimPen, int x, int y, int width, int height)
        {
            float level = Math.Max(0, Math.Min(1, system.NetworkInLevel));
            int spacing = 4;
            int offset = (animationTick / 5) % spacing;
            int maxHeight = Math.Max(2, height - 1);
            g.DrawLine(dimPen, x, y + height - 1, x + width - 1, y + height - 1);
            for (int px = -offset; px < width; px += spacing)
            {
                int drawX = x + px;
                if (drawX < x || drawX >= x + width) continue;
                double wave = (Math.Sin((animationTick * 0.05) + px * 0.35) + 1.0) * 0.5;
                int lineHeight = 1 + (int)Math.Round((0.15 + level * 0.85) * maxHeight * (0.45 + wave * 0.55));
                lineHeight = Math.Max(1, Math.Min(maxHeight, lineHeight));
                g.DrawLine(pen, drawX, y + height - 1, drawX, y + height - 1 - lineHeight);
            }
        }









        private void DrawMic(Graphics g, Pen pen, int x, int y, bool active)
        {
            if (active)
            {
                g.FillRectangle(pen.Brush, x + 2, y, 4, 6);
            }
            else
            {
                g.DrawRectangle(pen, x + 2, y, 4, 6);
            }
            g.DrawLine(pen, x + 4, y + 6, x + 4, y + 9);
            g.DrawLine(pen, x + 1, y + 9, x + 7, y + 9);
        }


        private string Short(string value, int length)
        {
            value = value ?? "";
            return value.Length <= length ? value : value.Substring(0, length - 1) + ".";
        }












        private bool HasPageWidgets(LcdPage targetPage)
        {
            return customWidgets.Any(widget => widget.Page == targetPage);
        }

        private void LoadDefaultDashboardLayout()
        {
            customWidgets.Clear();
            BuildDefaultPages(customWidgets);
            selectedWidgetIndex = -1;
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
        }

        private void AddDefaultWidget(LcdPage pageValue, string type, string text, int x, int y, int width, int height, int scale, int style)
        {
            customWidgets.Add(new LayoutWidget { Page = pageValue, Type = type, Text = text, X = x, Y = y, Width = width, Height = height, Scale = scale, Style = style });
        }

        private void AddDefaultClockWidgets(LcdPage pageValue)
        {
            AddDefaultWidget(pageValue, "Data", "DATE", 3, 1, 62, 7, 1, 0);
            AddDefaultWidget(pageValue, "Hora", "TIME", 111, 1, 46, 7, 1, 0);
        }





        private int NormalizeRotation(int value)
        {
            value %= 360;
            if (value < 0) value += 360;
            if (value < 45) return 0;
            if (value < 135) return 90;
            if (value < 225) return 180;
            if (value < 315) return 270;
            return 0;
        }


        private decimal ClampDecimal(int value, decimal min, decimal max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private decimal ClampDecimalValue(decimal value, decimal min, decimal max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private Rectangle WidgetBounds(LayoutWidget widget)
        {
            int width = Math.Max(1, widget.Width);
            int height = Math.Max(1, widget.Height);
            return new Rectangle(widget.X, widget.Y, width, height);
        }







        private void MarkProfileDirty()
        {
            if (loadingSettings) return;
            profileDirtyAt = DateTime.UtcNow;
        }



        private void ApplyDefaultPresetPages(List<LayoutWidget> defaultWidgets)
        {
            for (int i = customWidgets.Count - 1; i >= 0; i--)
            {
                if (IsPresetPage(customWidgets[i].Page))
                {
                    customWidgets.RemoveAt(i);
                }
            }

            foreach (LayoutWidget defaultWidget in defaultWidgets)
            {
                if (IsPresetPage(defaultWidget.Page))
                {
                    customWidgets.Add(CloneWidget(defaultWidget));
                }
            }
        }

        private bool IsPresetPage(LcdPage value)
        {
            // páginas prontas do app: todas as originais menos Custom 1-5 e as criadas pelo usuário
            return (int)value < 1000 && value != LcdPage.Notification && Array.IndexOf(CustomPages, value) < 0;
        }

        private static string EncodeSetting(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? ""));
        }

        private static string DefaultProfilePath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DefaultProfile.txt");
        }

        private static string DecodeSetting(string value)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(value ?? "")); }
            catch { return ""; }
        }

        private static int ParseInt(string value, int fallback)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : fallback;
        }

        private static float ParseFloat(string value, float fallback)
        {
            float parsed;
            return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
        }

        private void SetTrackBarValue(TrackBar slider, string value)
        {
            int parsed;
            if (int.TryParse(value, out parsed))
            {
                slider.Value = Math.Max(slider.Minimum, Math.Min(slider.Maximum, parsed));
            }
        }
        private void SetComboIndex(ComboBox combo, string value)
        {
            int index;
            if (int.TryParse(value, out index) && index >= 0 && index < combo.Items.Count)
            {
                combo.SelectedIndex = index;
            }
        }

        private void SetComboText(ComboBox combo, string value)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (string.Equals(Convert.ToString(combo.Items[i]), value, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
        }




        private void DrawCpuCores(Graphics g, Pen pen, Pen dimPen, int x, int y, int width, int height)
        {
            float[] cores = system.CoreLoads;
            int count = Math.Max(1, Math.Min(4, cores.Length));
            int gap = 1;
            int barWidth = Math.Max(2, (width - ((count - 1) * gap)) / count);
            for (int i = 0; i < count; i++)
            {
                int bx = x + i * (barWidth + gap);
                g.DrawRectangle(dimPen, bx, y, barWidth, Math.Max(1, height));
                int fill = Math.Max(0, Math.Min(barWidth - 1, (int)((barWidth - 1) * (cores[i] / 100f))));
                if (fill > 0)
                {
                    g.FillRectangle(pen.Brush, bx + 1, y + 1, fill, Math.Max(1, height - 1));
                }
            }
        }

        private void DrawStereoVu(Graphics g, Pen pen, int x, int y, int width, int height)
        {
            DrawStereoVu(g, pen, x, y, width, height, 0);
        }

        private void DrawStereoVu(Graphics g, Pen pen, int x, int y, int width, int height, int style)
        {
            int half = Math.Max(8, (width - 4) / 2);
            DrawStyledBar(g, pen, x, y, half, height, audio.LeftPeak, style);
            DrawStyledBar(g, pen, x + half + 4, y, half, height, audio.RightPeak, style);
        }

        private string PageName(LcdPage lcdPage)
        {
            PageInfo registered = FindPage(lcdPage);
            if (registered != null) return registered.Name;
            if (lcdPage == LcdPage.Dashboard) return "Dashboard";
            if (lcdPage == LcdPage.DashboardAlt) return "Dashboard 2";
            if (lcdPage == LcdPage.DashboardCompact) return "Dashboard 3";
            if (lcdPage == LcdPage.AudioDetail) return "Meters";
            if (lcdPage == LcdPage.AudioAlt) return "Meters 2";
            if (lcdPage == LcdPage.AudioXp) return "Meters XP";
            if (lcdPage == LcdPage.SystemDetail) return "System";
            if (lcdPage == LcdPage.SystemAlt) return "System 2";
            if (lcdPage == LcdPage.SystemCompact) return "System 3";
            if (lcdPage == LcdPage.Player) return "Player";
            if (lcdPage == LcdPage.Player2) return "Player 2";
            if (lcdPage == LcdPage.Player3) return "Player 3";
            if (lcdPage == LcdPage.Visual1) return "Visual";
            if (lcdPage == LcdPage.Visual2) return "Visual 2";
            if (lcdPage == LcdPage.Visual3) return "Visual 3";
            if (lcdPage == LcdPage.Net1) return "Rede";
            if (lcdPage == LcdPage.Net2) return "Rede 2";
            if (lcdPage == LcdPage.Net3) return "Rede 3";
            if (lcdPage == LcdPage.Info1) return "Info";
            if (lcdPage == LcdPage.Info2) return "Info 2";
            if (lcdPage == LcdPage.Info3) return "Info 3";
            if (lcdPage == LcdPage.Custom1) return "Custom 1";
            if (lcdPage == LcdPage.Custom2) return "Custom 2";
            if (lcdPage == LcdPage.Custom3) return "Custom 3";
            if (lcdPage == LcdPage.Custom4) return "Custom 4";
            if (lcdPage == LcdPage.Custom5) return "Custom 5";
            return "Notification";
        }

        private void ShowNotification(string title, string message)
        {
            notifyIcon.BalloonTipTitle = title;
            notifyIcon.BalloonTipText = message;
            notifyIcon.ShowBalloonTip(2500);
        }

        private void ShowLcdNotification(string title, string body)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string, string>(ShowLcdNotification), title, body);
                return;
            }

            if (!notificationsEnabled)
            {
                return;
            }

            title = CleanNotificationPart(title);
            body = CleanNotificationPart(body);
            string combined = (title + " " + body).Trim();
            if (!LooksLikeRealNotification(combined))
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            if (string.Equals(combined, lastAcceptedNotification, StringComparison.OrdinalIgnoreCase)
                && (now - lastAcceptedNotificationAt).TotalSeconds < 10)
            {
                return;
            }

            if (combined.ToUpperInvariant().Contains("TESTE DO LCD")) notificationTestArrived = true;
            lastAcceptedNotification = combined;
            lastAcceptedNotificationAt = now;
            lcdNotificationTitle = Short(string.IsNullOrWhiteSpace(title) ? "Windows" : title, 40);
            lcdNotificationBody = Short(body, 160);
            notificationShownAt = now;
            lcdNotificationUntil = now.AddSeconds(notificationSeconds);
            OpenPage(LcdPage.Notification);
        }

        private string CleanNotificationPart(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "";
            }

            return value.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private bool LooksLikeRealNotification(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string upper = value.Trim().ToUpperInvariant();
            if (upper.Length < 4) return false;
            if (upper == "WINDOWS" || upper == "NOTIFICATION" || upper == "NEW NOTIFICATION" || upper == "NOVA NOTIFICAÇÃO") return false;
            bool isTest = upper.Contains("TESTE DO LCD") && DateTime.UtcNow < notificationTestUntil;
            if (!isTest && (upper.Contains("LCD CONTROL STUDIO") || upper.Contains("LCDCONTROL STUDIO"))) return false;
            if (upper.Contains("WINDOWS NOTIFICATION BRIDGE")) return false;
            if (upper.Contains("PREVIEW CHANGED") || upper.Contains("LCD UPDATED")) return false;
            if (upper.Contains("PROGRAM MANAGER") || upper.Contains("TASKBAR") || upper.Contains("SHELL_TRAYWND")) return false;
            if (IsOverlayText(upper)) return false;
            return true;
        }

        private bool IsOverlayText(string upper)
        {
            if (string.IsNullOrWhiteSpace(upper)) return false;
            return upper.Contains("DISCORD OVERLAY")
                || upper.Contains("OVERLAY")
                || upper.Contains("GAME OVERLAY")
                || upper.Contains("STEAM OVERLAY")
                || upper.Contains("NVIDIA OVERLAY")
                || upper.Contains("GEFORCE OVERLAY")
                || upper.Contains("RTSS")
                || upper.Contains("RIVATUNER")
                || upper.Contains("GAME BAR")
                || upper.Contains("XBOX GAME BAR");
        }

        private bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    string value = key == null ? null : key.GetValue("LCDControlStudio") as string;
                    return !string.IsNullOrEmpty(value);
                }
            }
            catch
            {
                return false;
            }
        }

    }

    internal enum LcdPage
    {
        Dashboard,
        DashboardAlt,
        DashboardCompact,
        AudioDetail,
        AudioAlt,
        AudioXp,
        SystemDetail,
        SystemAlt,
        SystemCompact,
        Player,
        Custom1,
        Custom2,
        Custom3,
        Custom4,
        Custom5,
        Player2,
        Player3,
        Visual1,
        Visual2,
        Visual3,
        Net1,
        Net2,
        Net3,
        Info1,
        Info2,
        Info3,
        Visual4,
        Visual5,
        Visual6,
        Visual7,
        Notification
    }

    internal sealed class LayoutWidget
    {
        public string Type;
        public LcdPage Page;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public int Scale;
        public int Style;
        public int FontFace;
        public float FontSize;
        public int Rotation;
        public string Text;
        // v2
        public bool Fill;
        public int Thickness = 1;
        public int Align;
        public int Anim;
        public int Ink;
        // v3: item que fica só na tela do G19 (modo "tela inteira", espaço lógico 160x120 = 320x240 no G19)
        public bool G19;

        public LayoutWidget Clone()
        {
            return (LayoutWidget)MemberwiseClone();
        }
    }

    internal sealed class ToastWatcher : IDisposable
    {
        private const uint EVENT_OBJECT_NAMECHANGE = 0x800C;
        private const uint EVENT_OBJECT_SHOW = 0x8002;
        private const uint WINEVENT_OUTOFCONTEXT = 0;
        private readonly Action<string, string> callback;
        private readonly WinEventDelegate handler;
        private readonly IntPtr showHook;
        private readonly IntPtr nameHook;
        private readonly Dictionary<IntPtr, DateTime> recentEvents = new Dictionary<IntPtr, DateTime>();
        private DateTime lastNotification = DateTime.MinValue;
        private string lastText = "";

        public ToastWatcher(Action<string, string> callback)
        {
            this.callback = callback;
            handler = OnWinEvent;
            showHook = SetWinEventHook(EVENT_OBJECT_SHOW, EVENT_OBJECT_SHOW, IntPtr.Zero, handler, 0, 0, WINEVENT_OUTOFCONTEXT);
            nameHook = SetWinEventHook(EVENT_OBJECT_NAMECHANGE, EVENT_OBJECT_NAMECHANGE, IntPtr.Zero, handler, 0, 0, WINEVENT_OUTOFCONTEXT);
        }

        private void OnWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            if (hwnd == IntPtr.Zero || idObject != 0)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            DateTime lastSeen;
            if (recentEvents.TryGetValue(hwnd, out lastSeen) && (now - lastSeen).TotalMilliseconds < 750)
            {
                return;
            }
            recentEvents[hwnd] = now;
            if (recentEvents.Count > 128)
            {
                recentEvents.Clear();
            }

            uint windowProcessId;
            GetWindowThreadProcessId(hwnd, out windowProcessId);
            if (windowProcessId == (uint)Process.GetCurrentProcess().Id)
            {
                return;
            }

            string className = GetClass(hwnd);
            string title = GetTitle(hwnd);
            if (IsIgnoredOverlayWindow(className, title))
            {
                return;
            }

            if (!LooksLikeNotificationWindow(className, title))
            {
                return;
            }

            string text = BuildNotificationText(hwnd, title);
            if (!LooksLikeUsefulNotificationText(text) || text == lastText && (now - lastNotification).TotalSeconds < 3)
            {
                return;
            }

            lastText = text;
            lastNotification = now;
            callback("Windows", text);
        }

        public void Reset()
        {
            lastText = "";
            lastNotification = DateTime.MinValue;
        }

        private bool LooksLikeNotificationWindow(string className, string text)
        {
            string value = ((className ?? "") + " " + (text ?? "")).ToUpperInvariant();
            return value.Contains("TOAST")
                || value.Contains("NOTIFICATION")
                || value.Contains("NOTIFICA")
                || value.Contains("ACTION CENTER")
                || value.Contains("WHATSAPP")
                || value.Contains("TEAMS")
                || value.Contains("TELEGRAM");
        }

        private bool IsIgnoredOverlayWindow(string className, string text)
        {
            string value = ((className ?? "") + " " + (text ?? "")).ToUpperInvariant();
            return value.Contains("DISCORD OVERLAY")
                || value.Contains("OVERLAY")
                || value.Contains("GAMEOVERLAY")
                || value.Contains("GAME OVERLAY")
                || value.Contains("STEAM OVERLAY")
                || value.Contains("NVIDIA OVERLAY")
                || value.Contains("GEFORCE OVERLAY")
                || value.Contains("RTSS")
                || value.Contains("RIVATUNER")
                || value.Contains("GAME BAR")
                || value.Contains("XBOX GAME BAR")
                || value.Contains("CEF-OSC-WIDGET")
                || value.Contains("CHROME_WIDGETWIN_")
                || value.Contains("DISCORD");
        }

        private bool LooksLikeUsefulNotificationText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string value = text.Trim();
            if (value.Length < 3) return false;
            string upper = value.ToUpperInvariant();
            if (upper == "WINDOWS" || upper == "NOTIFICATION" || upper == "NEW NOTIFICATION" || upper == "NOVA NOTIFICAÇÃO" || upper == "NOTIFICAÇÃO" || upper == "NOVA NOTIFICACAO") return false;
            if (upper == "LCDCONTROL STUDIO" || upper == "LCD CONTROL STUDIO") return false;
            if (upper == "FECHAR" || upper == "CLOSE" || upper == "DISMISS" || upper == "IGNORAR" || upper.StartsWith("CONFIGURA")) return false;
            if (upper.Contains("PROGRAM MANAGER")) return false;
            if (upper.Contains("SHELL_TRAYWND") || upper.Contains("TASKBAR") || upper.Contains("BARRA DE TAREFAS")) return false;
            if (upper.Contains("ACTION CENTER") && upper.Length < 24) return false;
            if (upper.Contains("WINDOWS NOTIFICATION BRIDGE")) return false;
            if (upper.Contains("PREVIEW CHANGED") || upper.Contains("LCD UPDATED")) return false;
            if (IsIgnoredOverlayWindow("", upper)) return false;
            return true;
        }

        private string BuildNotificationText(IntPtr hwnd, string title)
        {
            List<string> parts = new List<string>();
            AddUnique(parts, title);
            foreach (string childText in GetChildWindowTexts(hwnd))
            {
                AddUnique(parts, childText);
            }
            foreach (string automationText in GetAutomationTexts(hwnd))
            {
                AddUnique(parts, automationText);
            }
            return string.Join(" - ", parts.Where(LooksLikeUsefulNotificationText).Take(4).ToArray()).Trim();
        }

        private void AddUnique(List<string> parts, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            string clean = text.Trim();
            if (!parts.Any(value => string.Equals(value, clean, StringComparison.OrdinalIgnoreCase)))
            {
                parts.Add(clean);
            }
        }

        private IEnumerable<string> GetChildWindowTexts(IntPtr hwnd)
        {
            List<string> results = new List<string>();
            EnumChildWindows(hwnd, delegate(IntPtr child, IntPtr lParam)
            {
                if (results.Count >= 10)
                {
                    return false;
                }
                string text = GetTitle(child);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    results.Add(text);
                }
                return true;
            }, IntPtr.Zero);
            return results;
        }

        private IEnumerable<string> GetAutomationTexts(IntPtr hwnd)
        {
            List<string> results = new List<string>();
            try
            {
                AutomationElement root = AutomationElement.FromHandle(hwnd);
                if (root == null)
                {
                    return results;
                }

                AutomationElementCollection elements = root.FindAll(TreeScope.Subtree, Condition.TrueCondition);
                for (int i = 0; i < elements.Count && results.Count < 12; i++)
                {
                    AutomationElement element = elements[i];
                    string name = Convert.ToString(element.Current.Name);
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        results.Add(name);
                    }
                }
            }
            catch
            {
            }
            return results;
        }

        private string GetTitle(IntPtr hwnd)
        {
            StringBuilder builder = new StringBuilder(512);
            GetWindowText(hwnd, builder, builder.Capacity);
            return builder.ToString().Trim();
        }

        private string GetClass(IntPtr hwnd)
        {
            StringBuilder builder = new StringBuilder(256);
            GetClassName(hwnd, builder, builder.Capacity);
            return builder.ToString();
        }

        public void Dispose()
        {
            if (showHook != IntPtr.Zero)
            {
                UnhookWinEvent(showHook);
            }
            if (nameHook != IntPtr.Zero)
            {
                UnhookWinEvent(nameHook);
            }
        }

        private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        private delegate bool EnumChildProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr hwndParent, EnumChildProc lpEnumFunc, IntPtr lParam);
    }

    internal enum Theme
    {
        XpGreen,
        Amber,
        Ice,
        Contrast,
        NeonPurple,
        Red,
        Ocean,
        Pink,
        Sunset,
        Matrix
    }

    internal sealed class Palette
    {
        public static readonly string[] Names =
        {
            "Verde clássico", "Âmbar", "Gelo", "Branco", "Roxo neon",
            "Vermelho", "Oceano", "Rosa", "Pôr do sol", "Matrix"
        };

        public Color Background;
        public Color Foreground;
        public Color Dim;
        public Color Accent;
        public Color Accent2;

        // Todas as cores "acesas" ficam com luminancia > 60 para continuarem acesas no LCD monocromatico.
        public static Palette For(Theme theme)
        {
            switch (theme)
            {
                case Theme.Amber: return Make(10, 7, 3, 255, 212, 117, 164, 111, 43, 255, 150, 40, 255, 236, 180);
                case Theme.Ice: return Make(2, 9, 13, 190, 246, 255, 83, 151, 166, 90, 200, 255, 230, 255, 255);
                case Theme.Contrast: return Make(0, 0, 0, 255, 255, 255, 160, 160, 160, 200, 200, 200, 255, 255, 255);
                case Theme.NeonPurple: return Make(8, 2, 16, 214, 160, 255, 130, 80, 190, 255, 70, 220, 120, 200, 255);
                case Theme.Red: return Make(14, 2, 2, 255, 120, 110, 170, 60, 60, 255, 40, 40, 255, 200, 90);
                case Theme.Ocean: return Make(1, 6, 18, 120, 200, 255, 60, 120, 190, 0, 170, 255, 80, 255, 200);
                case Theme.Pink: return Make(16, 3, 10, 255, 160, 210, 180, 90, 140, 255, 80, 170, 255, 210, 120);
                case Theme.Sunset: return Make(14, 5, 10, 255, 190, 120, 190, 100, 110, 255, 90, 60, 255, 220, 90);
                case Theme.Matrix: return Make(0, 4, 0, 90, 255, 120, 30, 140, 60, 0, 255, 70, 200, 255, 200);
                default: return Make(3, 11, 5, 174, 255, 152, 68, 146, 82, 90, 255, 120, 255, 235, 110);
            }
        }

        private static Palette Make(int br, int bg, int bb, int fr, int fg, int fb, int dr, int dg, int db, int ar, int ag, int ab, int a2r, int a2g, int a2b)
        {
            return new Palette
            {
                Background = Color.FromArgb(br, bg, bb),
                Foreground = Color.FromArgb(fr, fg, fb),
                Dim = Color.FromArgb(dr, dg, db),
                Accent = Color.FromArgb(ar, ag, ab),
                Accent2 = Color.FromArgb(a2r, a2g, a2b)
            };
        }
    }

    internal enum LogitechLcdType
    {
        Mono = 0x1,
        Color = 0x2
    }

    [Flags]
    internal enum LogitechButton
    {
        MonoButton0 = 0x1,
        MonoButton1 = 0x2,
        MonoButton2 = 0x4,
        MonoButton3 = 0x8,
        ColorLeft = 0x100,
        ColorRight = 0x200,
        ColorOk = 0x400,
        ColorCancel = 0x800,
        ColorUp = 0x1000,
        ColorDown = 0x2000,
        ColorMenu = 0x4000
    }

    internal static class LcdWorkerShared
    {
        // v2: o mapa cresceu para caber o quadro colorido do G19 (320x240 BGRA).
        public const string MapName = @"Local\LCDControlStudio_FrameMap_v2";
        public const string FrameEventName = @"Local\LCDControlStudio_FrameEvent_v2";
        public const string StopEventName = @"Local\LCDControlStudio_StopEvent_v2";
        public const int Magic = 0x4C435344;
        public const int MagicOffset = 0;
        public const int CommandOffset = 4;
        public const int AckOffset = 8;
        public const int ButtonOffset = 12;
        public const int MonoOffset = 16;
        public const int ColorOffset = 20;
        public const int HeartbeatOffset = 24;
        public const int ColorCommandOffset = 32;
        public const int ColorAckOffset = 36;
        public const int FrameOffset = 64;
        public const int FrameSize = 160 * 43;
        public const int ColorWidth = 320;
        public const int ColorHeight = 240;
        public const int ColorFrameOffset = 8192;
        public const int ColorFrameSize = ColorWidth * ColorHeight * 4;
        public const int MapSize = ColorFrameOffset + ColorFrameSize;
    }

    internal sealed class ResilientLogitechLcdDriver : IDisposable
    {
        private MemoryMappedFile map;
        private MemoryMappedViewAccessor accessor;
        private EventWaitHandle frameEvent;
        private EventWaitHandle stopEvent;
        private Process worker;
        private int commandId;
        private DateTime workerStarted = DateTime.MinValue;
        private readonly object sync = new object();

        public bool MonoConnected { get; private set; }
        public bool ColorConnected { get; private set; }
        public bool IsInitialized { get { return worker != null && !worker.HasExited; } }

        public bool Initialize(string name, out string status)
        {
            EnsureWorker();
            RefreshStatus();
            status = IsInitialized ? "LCD worker ativo" : "LCD worker indisponivel";
            return IsInitialized;
        }

        public bool SendMonoFrame(Bitmap bitmap)
        {
            return SendMonoBytes(LogitechLcdDriver.BitmapToMonoBytes(bitmap));
        }

        public bool SendMonoBytes(byte[] frame)
        {
            EnsureWorker();
            if (accessor == null || frameEvent == null || !IsInitialized)
            {
                return false;
            }

            if (frame == null || frame.Length < LcdWorkerShared.FrameSize)
            {
                return false;
            }

            lock (sync)
            {
                commandId++;
                accessor.WriteArray(LcdWorkerShared.FrameOffset, frame, 0, frame.Length);
                accessor.Write(LcdWorkerShared.CommandOffset, commandId);
                frameEvent.Set();
            }
            RefreshStatus();
            return true;
        }

        private int colorCommandId;

        public bool SendColorBytes(byte[] frame)
        {
            EnsureWorker();
            if (accessor == null || frameEvent == null || !IsInitialized || frame == null || frame.Length < LcdWorkerShared.ColorFrameSize)
            {
                return false;
            }

            lock (sync)
            {
                colorCommandId++;
                accessor.WriteArray(LcdWorkerShared.ColorFrameOffset, frame, 0, LcdWorkerShared.ColorFrameSize);
                accessor.Write(LcdWorkerShared.ColorCommandOffset, colorCommandId);
                frameEvent.Set();
            }
            RefreshStatus();
            return true;
        }

        public int ButtonMask()
        {
            EnsureWorker();
            RefreshStatus();
            return accessor == null ? 0 : accessor.ReadInt32(LcdWorkerShared.ButtonOffset);
        }

        public bool IsPressed(LogitechButton button)
        {
            EnsureWorker();
            RefreshStatus();
            if (accessor == null)
            {
                return false;
            }

            int mask = accessor.ReadInt32(LcdWorkerShared.ButtonOffset);
            return (mask & (int)button) != 0;
        }

        public void KeepForeground()
        {
            EnsureWorker();
        }

        public void Disconnect()
        {
            StopWorker();
            MonoConnected = false;
            ColorConnected = false;
        }

        public void Dispose()
        {
            StopWorker();
        }

        private void EnsureWorker()
        {
            lock (sync)
            {
                EnsureSharedObjects();
                bool needsStart = worker == null || worker.HasExited;
                if (!needsStart && accessor != null && (DateTime.UtcNow - workerStarted).TotalSeconds > 2)
                {
                    long heartbeat = accessor.ReadInt64(LcdWorkerShared.HeartbeatOffset);
                    if (heartbeat > 0 && (DateTime.UtcNow - DateTime.FromBinary(heartbeat)).TotalSeconds > 2.5)
                    {
                        KillWorker();
                        needsStart = true;
                    }
                }

                if (!needsStart)
                {
                    return;
                }

                try { stopEvent.Reset(); }
                catch { }

                ProcessStartInfo start = new ProcessStartInfo(Application.ExecutablePath, "--lcd-worker");
                start.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
                start.UseShellExecute = false;
                start.CreateNoWindow = true;
                start.WindowStyle = ProcessWindowStyle.Hidden;
                worker = Process.Start(start);
                workerStarted = DateTime.UtcNow;
            }
        }

        private void EnsureSharedObjects()
        {
            if (map == null)
            {
                map = MemoryMappedFile.CreateOrOpen(LcdWorkerShared.MapName, LcdWorkerShared.MapSize);
            }
            if (accessor == null)
            {
                accessor = map.CreateViewAccessor(0, LcdWorkerShared.MapSize, MemoryMappedFileAccess.ReadWrite);
                accessor.Write(LcdWorkerShared.MagicOffset, LcdWorkerShared.Magic);
            }
            if (frameEvent == null)
            {
                frameEvent = new EventWaitHandle(false, EventResetMode.AutoReset, LcdWorkerShared.FrameEventName);
            }
            if (stopEvent == null)
            {
                stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, LcdWorkerShared.StopEventName);
            }
        }

        private void RefreshStatus()
        {
            if (accessor == null)
            {
                MonoConnected = false;
                ColorConnected = false;
                return;
            }

            MonoConnected = accessor.ReadInt32(LcdWorkerShared.MonoOffset) != 0;
            ColorConnected = accessor.ReadInt32(LcdWorkerShared.ColorOffset) != 0;
        }

        private void StopWorker()
        {
            lock (sync)
            {
                try { if (stopEvent != null) stopEvent.Set(); }
                catch { }
                KillWorker();
                if (accessor != null) { accessor.Dispose(); accessor = null; }
                if (map != null) { map.Dispose(); map = null; }
                if (frameEvent != null) { frameEvent.Dispose(); frameEvent = null; }
                if (stopEvent != null) { stopEvent.Dispose(); stopEvent = null; }
            }
        }

        private void KillWorker()
        {
            try
            {
                if (worker != null && !worker.HasExited)
                {
                    worker.Kill();
                    worker.WaitForExit(500);
                }
            }
            catch
            {
            }
            finally
            {
                if (worker != null)
                {
                    worker.Dispose();
                    worker = null;
                }
            }
        }
    }

    internal static class LcdWorkerProcess
    {
        public static void Run()
        {
            MemoryMappedFile map = null;
            MemoryMappedViewAccessor accessor = null;
            EventWaitHandle frameEvent = null;
            EventWaitHandle stopEvent = null;
            try
            {
                map = MemoryMappedFile.OpenExisting(LcdWorkerShared.MapName);
                accessor = map.CreateViewAccessor(0, LcdWorkerShared.MapSize, MemoryMappedFileAccess.ReadWrite);
                frameEvent = EventWaitHandle.OpenExisting(LcdWorkerShared.FrameEventName);
                stopEvent = EventWaitHandle.OpenExisting(LcdWorkerShared.StopEventName);
            }
            catch
            {
                return;
            }

            using (map)
            using (accessor)
            using (frameEvent)
            using (stopEvent)
            using (LogitechLcdDriver driver = new LogitechLcdDriver())
            {
                string status;
                driver.Initialize("LCDControl Studio", out status);
                int lastCommand = 0;
                int lastColorCommand = 0;
                DateTime lastStatusUpdate = DateTime.MinValue;
                DateTime lastReinit = DateTime.UtcNow;
                byte[] frame = new byte[LcdWorkerShared.FrameSize];
                byte[] colorFrame = new byte[LcdWorkerShared.ColorFrameSize];
                WaitHandle[] handles = new WaitHandle[] { frameEvent, stopEvent };
                while (true)
                {
                    DateTime now = DateTime.UtcNow;
                    if ((now - lastStatusUpdate).TotalMilliseconds >= 100)
                    {
                        UpdateWorkerStatus(accessor, driver);
                        lastStatusUpdate = now;
                    }

                    // Teclado plugado depois do app abrir: tenta inicializar o SDK de novo.
                    if (!driver.IsInitialized && (now - lastReinit).TotalSeconds >= 3)
                    {
                        lastReinit = now;
                        driver.Initialize("LCDControl Studio", out status);
                    }

                    int signal = WaitHandle.WaitAny(handles, 50);
                    if (signal == 1)
                    {
                        return;
                    }

                    bool changed = false;
                    int command = accessor.ReadInt32(LcdWorkerShared.CommandOffset);
                    if (command != lastCommand && driver.MonoConnected)
                    {
                        accessor.ReadArray(LcdWorkerShared.FrameOffset, frame, 0, frame.Length);
                        if (driver.SetMonoBytes(frame))
                        {
                            changed = true;
                        }
                    }
                    lastCommand = command;

                    int colorCommand = accessor.ReadInt32(LcdWorkerShared.ColorCommandOffset);
                    if (colorCommand != lastColorCommand && driver.ColorConnected)
                    {
                        accessor.ReadArray(LcdWorkerShared.ColorFrameOffset, colorFrame, 0, colorFrame.Length);
                        if (driver.SetColorBytes(colorFrame))
                        {
                            changed = true;
                        }
                    }
                    lastColorCommand = colorCommand;

                    if (changed && driver.Update())
                    {
                        accessor.Write(LcdWorkerShared.AckOffset, command);
                        accessor.Write(LcdWorkerShared.ColorAckOffset, colorCommand);
                    }
                }
            }
        }

        private static void UpdateWorkerStatus(MemoryMappedViewAccessor accessor, LogitechLcdDriver driver)
        {
            driver.RefreshConnections();
            accessor.Write(LcdWorkerShared.HeartbeatOffset, DateTime.UtcNow.ToBinary());
            accessor.Write(LcdWorkerShared.MonoOffset, driver.MonoConnected ? 1 : 0);
            accessor.Write(LcdWorkerShared.ColorOffset, driver.ColorConnected ? 1 : 0);
            int mask = 0;
            if (driver.MonoConnected)
            {
                if (driver.IsPressed(LogitechButton.MonoButton0)) mask |= (int)LogitechButton.MonoButton0;
                if (driver.IsPressed(LogitechButton.MonoButton1)) mask |= (int)LogitechButton.MonoButton1;
                if (driver.IsPressed(LogitechButton.MonoButton2)) mask |= (int)LogitechButton.MonoButton2;
                if (driver.IsPressed(LogitechButton.MonoButton3)) mask |= (int)LogitechButton.MonoButton3;
            }
            if (driver.ColorConnected)
            {
                LogitechButton[] colorButtons =
                {
                    LogitechButton.ColorLeft, LogitechButton.ColorRight, LogitechButton.ColorOk,
                    LogitechButton.ColorCancel, LogitechButton.ColorUp, LogitechButton.ColorDown, LogitechButton.ColorMenu
                };
                foreach (LogitechButton button in colorButtons)
                {
                    if (driver.IsPressed(button)) mask |= (int)button;
                }
            }
            accessor.Write(LcdWorkerShared.ButtonOffset, mask);
        }
    }

    internal sealed class LogitechLcdDriver : IDisposable
    {
        private readonly object nativeLock = new object();
        private bool initialized;
        public bool MonoConnected { get; private set; }
        public bool ColorConnected { get; private set; }
        public bool IsInitialized { get { return initialized; } }

        public bool Initialize(string name, out string status)
        {
            PrepareDllPath();
            try
            {
                lock (nativeLock)
                {
                    if (initialized)
                    {
                        MonoConnected = Native.IsConnected(LogitechLcdType.Mono);
                        ColorConnected = Native.IsConnected(LogitechLcdType.Color);
                        status = MonoConnected ? "G510/G510s conectado" : (ColorConnected ? "G19 conectado" : "SDK ativo, LCD nao detectado");
                        return MonoConnected || ColorConnected;
                    }

                    initialized = Native.Init(name, LogitechLcdType.Mono | LogitechLcdType.Color);
                    if (!initialized)
                    {
                        status = "SDK encontrado, mas inicializacao falhou";
                        return false;
                    }

                    MonoConnected = Native.IsConnected(LogitechLcdType.Mono);
                    ColorConnected = Native.IsConnected(LogitechLcdType.Color);
                    status = MonoConnected ? "G510/G510s conectado" : (ColorConnected ? "G19 conectado" : "SDK ativo, LCD nao detectado");
                    return MonoConnected || ColorConnected;
                }
            }
            catch (Exception ex)
            {
                status = "SDK LCD indisponivel: " + ex.Message;
                return false;
            }
        }

        public static void PrepareDllPath()
        {
            string arch = Environment.Is64BitProcess ? "x64" : "x86";
            List<string> candidates = new List<string>();
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            candidates.Add(appDir);
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Logitech-LCD"));

            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };

            foreach (string root in roots)
            {
                candidates.Add(Path.Combine(root, "Logitech Gaming Software", "SDK", "LCD", arch));
            }

            candidates.Add(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads",
                "Logitech-LCD-master",
                "Logitech-LCD-master"));

            foreach (string path in candidates)
            {
                if (Directory.Exists(path) && File.Exists(Path.Combine(path, "LogitechLcd.dll")))
                {
                    Native.SetDllDirectory(path);
                    return;
                }
            }

            try
            {
                string sourceRoot = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads",
                    "Logitech-LCD-master",
                    "Logitech-LCD-master");
                if (Directory.Exists(sourceRoot))
                {
                    string found = Directory.GetFiles(sourceRoot, "LogitechLcd.dll", SearchOption.AllDirectories).FirstOrDefault();
                    if (!string.IsNullOrEmpty(found))
                    {
                        Native.SetDllDirectory(Path.GetDirectoryName(found));
                        return;
                    }
                }
            }
            catch
            {
            }
        }

        public bool SendMonoFrame(Bitmap bitmap)
        {
            if (!initialized || !MonoConnected) return false;
            byte[] frame = BitmapToMonoBytes(bitmap);
            return SendMonoBytes(frame);
        }

        public bool SendMonoBytes(byte[] frame)
        {
            if (!initialized || !MonoConnected || frame == null || frame.Length < 160 * 43) return false;
            if (!Monitor.TryEnter(nativeLock))
            {
                return false;
            }

            try
            {
                if (!Native.MonoSetBackground(frame))
                {
                    return false;
                }
                Native.Update();
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                Monitor.Exit(nativeLock);
            }
        }

        public bool SetMonoBytes(byte[] frame)
        {
            if (!initialized || !MonoConnected || frame == null || frame.Length < 160 * 43) return false;
            if (!Monitor.TryEnter(nativeLock)) return false;
            try { return Native.MonoSetBackground(frame); }
            catch { return false; }
            finally { Monitor.Exit(nativeLock); }
        }

        public bool SetColorBytes(byte[] frame)
        {
            if (!initialized || !ColorConnected || frame == null || frame.Length < LcdWorkerShared.ColorFrameSize) return false;
            if (!Monitor.TryEnter(nativeLock)) return false;
            try { return Native.ColorSetBackground(frame); }
            catch { return false; }
            finally { Monitor.Exit(nativeLock); }
        }

        public bool Update()
        {
            if (!initialized) return false;
            if (!Monitor.TryEnter(nativeLock)) return false;
            try { Native.Update(); return true; }
            catch { return false; }
            finally { Monitor.Exit(nativeLock); }
        }

        public void KeepForeground()
        {
            RefreshConnections();
        }

        public void RefreshConnections()
        {
            if (!initialized) return;
            if (!Monitor.TryEnter(nativeLock))
            {
                return;
            }
            try
            {
                MonoConnected = Native.IsConnected(LogitechLcdType.Mono);
                ColorConnected = Native.IsConnected(LogitechLcdType.Color);
            }
            catch
            {
                MonoConnected = false;
                ColorConnected = false;
            }
            finally
            {
                Monitor.Exit(nativeLock);
            }
        }

        public bool IsPressed(LogitechButton button)
        {
            if (!initialized) return false;
            if (!Monitor.TryEnter(nativeLock))
            {
                return false;
            }
            try { return Native.IsButtonPressed(button); }
            catch { return false; }
            finally { Monitor.Exit(nativeLock); }
        }

        public static byte[] BitmapToColorBytes(Bitmap bitmap)
        {
            int w = LcdWorkerShared.ColorWidth;
            int h = LcdWorkerShared.ColorHeight;
            byte[] pixels = new byte[LcdWorkerShared.ColorFrameSize];
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), pixels, y * w * 4, w * 4);
                }
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
            for (int i = 3; i < pixels.Length; i += 4)
            {
                pixels[i] = 255;
            }
            return pixels;
        }

        public static byte[] BitmapToMonoBytes(Bitmap bitmap)
        {
            return BitmapToMonoBytes(bitmap, false);
        }

        public static byte[] BitmapToMonoBytes(Bitmap bitmap, bool invert)
        {
            byte[] result = BitmapToMonoBytesRaw(bitmap);
            if (invert)
            {
                for (int i = 0; i < result.Length; i++) result[i] = (byte)(255 - result[i]);
            }
            return result;
        }

        private static byte[] BitmapToMonoBytesRaw(Bitmap bitmap)
        {
            byte[] pixels = new byte[160 * 43];
            Rectangle rect = new Rectangle(0, 0, 160, 43);
            BitmapData data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                int length = Math.Abs(stride) * 43;
                byte[] source = new byte[length];
                Marshal.Copy(data.Scan0, source, 0, length);

                for (int y = 0; y < 43; y++)
                {
                    int row = y * stride;
                    for (int x = 0; x < 160; x++)
                    {
                        int offset = row + (x * 4);
                        byte b = source[offset];
                        byte g = source[offset + 1];
                        byte r = source[offset + 2];
                        int lum = (r * 299 + g * 587 + b * 114) / 1000;
                        pixels[y * 160 + x] = lum > 60 ? (byte)255 : (byte)0;
                    }
                }
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
            return pixels;
        }

        public void Dispose()
        {
            if (initialized && Monitor.TryEnter(nativeLock))
            {
                try { Native.Shutdown(); }
                catch { }
                finally { Monitor.Exit(nativeLock); }
            }
        }

        public void Disconnect()
        {
            if (initialized && Monitor.TryEnter(nativeLock))
            {
                try { Native.Shutdown(); }
                catch { }
                finally { Monitor.Exit(nativeLock); }
            }
            initialized = false;
            MonoConnected = false;
            ColorConnected = false;
        }

        private static class Native
        {
            [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            public static extern bool SetDllDirectory(string lpPathName);

            [DllImport("LogitechLcd.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLcdInit", CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.I1)]
            public static extern bool Init(string friendlyName, LogitechLcdType lcdType);

            [DllImport("LogitechLcd.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLcdIsConnected")]
            [return: MarshalAs(UnmanagedType.I1)]
            public static extern bool IsConnected(LogitechLcdType lcdType);

            [DllImport("LogitechLcd.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLcdIsButtonPressed")]
            [return: MarshalAs(UnmanagedType.I1)]
            public static extern bool IsButtonPressed(LogitechButton button);

            [DllImport("LogitechLcd.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLcdMonoSetBackground")]
            [return: MarshalAs(UnmanagedType.I1)]
            public static extern bool MonoSetBackground(byte[] monoBitmap);

            [DllImport("LogitechLcd.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLcdColorSetBackground")]
            [return: MarshalAs(UnmanagedType.I1)]
            public static extern bool ColorSetBackground(byte[] colorBitmap);

            [DllImport("LogitechLcd.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLcdSetAsLCDForegroundApp")]
            [return: MarshalAs(UnmanagedType.I1)]
            public static extern bool SetAsForeground([MarshalAs(UnmanagedType.I1)] bool foregroundYesNo);

            [DllImport("LogitechLcd.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLcdUpdate")]
            public static extern void Update();

            [DllImport("LogitechLcd.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLcdShutdown")]
            public static extern void Shutdown();
        }
    }

    internal sealed class MsiAfterburnerFpsReader
    {
        private const int HeaderSignature = 0x4D48414D;
        private const int AlternateHeaderSignature = 0x4D41484D;
        private const int SourceNameLength = 260;
        private const int SourceUnitsOffset = 260;
        private const int SourceUnitsLength = 16;
        private const int DataOffset = 1300;
        private const int RtssSignature = 0x52545353;
        private const int RtssAppNameOffset = 4;
        private const int RtssFrameCountOffset = 276;
        private const int RtssFrameTimeOffset = 280;
        private string availableMapName;

        public int ReadFps()
        {
            try
            {
                int rtssFps = ReadRtssFps();
                if (rtssFps > 0)
                {
                    return rtssFps;
                }

                int fps = ReadFpsFromMap(availableMapName);
                if (fps > 0)
                {
                    return fps;
                }

                fps = ReadFpsFromMap("MAHMSharedMemory");
                if (fps > 0)
                {
                    availableMapName = "MAHMSharedMemory";
                    return fps;
                }

                fps = ReadFpsFromMap(@"Global\MAHMSharedMemory");
                if (fps > 0)
                {
                    availableMapName = @"Global\MAHMSharedMemory";
                    return fps;
                }
            }
            catch
            {
            }

            return 0;
        }

        public float ReadGpuUsage()
        {
            return ReadSensorValue(LooksLikeGpuUsageEntry, 0.1f, 100);
        }

        public float ReadCpuTemperature()
        {
            float value = ReadKnownMahmSensor(8, 1, 150);
            if (value > 0)
            {
                return value;
            }

            value = ReadBestMahmTemperature(true);
            return value > 0 ? value : ReadSensorValue(LooksLikeCpuTemperatureEntry, 1, 150);
        }

        public float ReadGpuTemperature()
        {
            float value = ReadKnownMahmSensor(0, 1, 150);
            if (value > 0)
            {
                return value;
            }

            value = ReadBestMahmTemperature(false);
            return value > 0 ? value : ReadSensorValue(LooksLikeGpuTemperatureEntry, 1, 150);
        }

        private int ReadFpsFromMap(string mapName)
        {
            return (int)Math.Round(ReadSensorFromMap(mapName, LooksLikeFpsEntry, 1, 2000));
        }

        private int ReadRtssFps()
        {
            try
            {
                using (MemoryMappedFile memory = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2"))
                using (MemoryMappedViewAccessor accessor = memory.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read))
                {
                    if (accessor.ReadInt32(0) != RtssSignature)
                    {
                        return 0;
                    }

                    int entrySize = accessor.ReadInt32(8);
                    int appArrayOffset = accessor.ReadInt32(12);
                    int appArraySize = accessor.ReadInt32(16);
                    if (entrySize < 512 || appArrayOffset < 32 || appArraySize <= 0 || appArraySize > 1024)
                    {
                        return 0;
                    }

                    int bestFps = 0;
                    for (int i = 0; i < appArraySize; i++)
                    {
                        long entryOffset = appArrayOffset + ((long)i * entrySize);
                        string name = ReadAnsiString(accessor, entryOffset + RtssAppNameOffset, SourceNameLength);
                        if (string.IsNullOrWhiteSpace(name))
                        {
                            continue;
                        }

                        int frames = accessor.ReadInt32(entryOffset + RtssFrameCountOffset);
                        int frameTimeUs = accessor.ReadInt32(entryOffset + RtssFrameTimeOffset);
                        if (frames <= 0 || frameTimeUs <= 0)
                        {
                            continue;
                        }

                        int fps = (int)Math.Round(1000000.0 / frameTimeUs);
                        if (fps > bestFps && fps < 2000)
                        {
                            bestFps = fps;
                        }
                    }

                    return bestFps;
                }
            }
            catch
            {
                return 0;
            }
        }

        private float ReadSensorValue(Func<string, string, bool> matcher, float minValue, float maxValue)
        {
            try
            {
                float value = ReadSensorFromMap(availableMapName, matcher, minValue, maxValue);
                if (value > 0)
                {
                    return value;
                }

                value = ReadSensorFromMap("MAHMSharedMemory", matcher, minValue, maxValue);
                if (value > 0)
                {
                    availableMapName = "MAHMSharedMemory";
                    return value;
                }

                value = ReadSensorFromMap(@"Global\MAHMSharedMemory", matcher, minValue, maxValue);
                if (value > 0)
                {
                    availableMapName = @"Global\MAHMSharedMemory";
                    return value;
                }
            }
            catch
            {
            }

            return 0;
        }

        private float ReadSensorFromMap(string mapName, Func<string, string, bool> matcher, float minValue, float maxValue)
        {
            if (string.IsNullOrWhiteSpace(mapName))
            {
                return 0;
            }

            try
            {
                using (MemoryMappedFile memory = MemoryMappedFile.OpenExisting(mapName))
                {
                    int headerSize;
                    int entryCount;
                    int entrySize;
                    using (MemoryMappedViewAccessor header = memory.CreateViewAccessor(0, 4096, MemoryMappedFileAccess.Read))
                    {
                        int signature = header.ReadInt32(0);
                        if (signature != HeaderSignature && signature != AlternateHeaderSignature)
                        {
                            return 0;
                        }

                        headerSize = header.ReadInt32(8);
                        entryCount = header.ReadInt32(12);
                        entrySize = header.ReadInt32(16);
                        if (headerSize <= 0 || entryCount <= 0 || entrySize <= DataOffset || entryCount > 512)
                        {
                            return 0;
                        }
                    }

                    for (int i = 0; i < entryCount; i++)
                    {
                        long offset = headerSize + ((long)i * entrySize);
                        int viewOffset;
                        using (MemoryMappedViewAccessor entry = CreateEntryView(memory, offset, entrySize, out viewOffset))
                        {
                            string name = ReadAnsiString(entry, viewOffset, SourceNameLength);
                            string units = ReadAnsiString(entry, viewOffset + SourceUnitsOffset, SourceUnitsLength);
                            if (!matcher(name, units))
                            {
                                continue;
                            }

                            float value = entry.ReadSingle(viewOffset + DataOffset);
                            if (!float.IsNaN(value) && !float.IsInfinity(value) && value >= minValue && value <= maxValue)
                            {
                                return value;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return 0;
        }

        private float ReadKnownMahmSensor(int sensorIndex, float minValue, float maxValue)
        {
            float value = ReadKnownMahmSensorFromMap("MAHMSharedMemory", sensorIndex, minValue, maxValue);
            if (value > 0)
            {
                return value;
            }

            return ReadKnownMahmSensorFromMap(@"Global\MAHMSharedMemory", sensorIndex, minValue, maxValue);
        }

        private float ReadKnownMahmSensorFromMap(string mapName, int sensorIndex, float minValue, float maxValue)
        {
            try
            {
                using (MemoryMappedFile memory = MemoryMappedFile.OpenExisting(mapName))
                {
                    int headerSize;
                    int entryCount;
                    int entrySize;
                    using (MemoryMappedViewAccessor header = memory.CreateViewAccessor(0, 4096, MemoryMappedFileAccess.Read))
                    {
                        int signature = header.ReadInt32(0);
                        if (signature != HeaderSignature && signature != AlternateHeaderSignature)
                        {
                            return 0;
                        }

                        headerSize = header.ReadInt32(8);
                        entryCount = header.ReadInt32(12);
                        entrySize = header.ReadInt32(16);
                    }

                    if (sensorIndex < 0 || sensorIndex >= entryCount || entrySize <= DataOffset)
                    {
                        return 0;
                    }

                    long offset = headerSize + ((long)sensorIndex * entrySize);
                    int viewOffset;
                    using (MemoryMappedViewAccessor entry = CreateEntryView(memory, offset, entrySize, out viewOffset))
                    {
                        float value = entry.ReadSingle(viewOffset + DataOffset);
                        if (!float.IsNaN(value) && !float.IsInfinity(value) && value >= minValue && value <= maxValue)
                        {
                            return value;
                        }
                    }
                }
            }
            catch
            {
            }

            return 0;
        }

        private float ReadBestMahmTemperature(bool cpu)
        {
            float value = ReadBestMahmTemperatureFromMap("MAHMSharedMemory", cpu);
            if (value > 0)
            {
                availableMapName = "MAHMSharedMemory";
                return value;
            }

            value = ReadBestMahmTemperatureFromMap(@"Global\MAHMSharedMemory", cpu);
            if (value > 0)
            {
                availableMapName = @"Global\MAHMSharedMemory";
            }
            return value;
        }

        private float ReadBestMahmTemperatureFromMap(string mapName, bool cpu)
        {
            try
            {
                using (MemoryMappedFile memory = MemoryMappedFile.OpenExisting(mapName))
                {
                    int headerSize;
                    int entryCount;
                    int entrySize;
                    using (MemoryMappedViewAccessor header = memory.CreateViewAccessor(0, 4096, MemoryMappedFileAccess.Read))
                    {
                        int signature = header.ReadInt32(0);
                        if (signature != HeaderSignature && signature != AlternateHeaderSignature)
                        {
                            return 0;
                        }

                        headerSize = header.ReadInt32(8);
                        entryCount = header.ReadInt32(12);
                        entrySize = header.ReadInt32(16);
                        if (headerSize <= 0 || entryCount <= 0 || entrySize <= DataOffset || entryCount > 512)
                        {
                            return 0;
                        }
                    }

                    float bestValue = 0;
                    int bestScore = -1;
                    for (int i = 0; i < entryCount; i++)
                    {
                        long offset = headerSize + ((long)i * entrySize);
                        int viewOffset;
                        using (MemoryMappedViewAccessor entry = CreateEntryView(memory, offset, entrySize, out viewOffset))
                        {
                            string name = ReadAnsiString(entry, viewOffset, SourceNameLength);
                            string units = ReadAnsiString(entry, viewOffset + SourceUnitsOffset, SourceUnitsLength);
                            float value = entry.ReadSingle(viewOffset + DataOffset);
                            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0 || value >= 150)
                            {
                                continue;
                            }

                            int score = ScoreTemperatureSensor(name, units, cpu);
                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestValue = value;
                            }
                        }
                    }

                    return bestScore >= 30 ? bestValue : 0;
                }
            }
            catch
            {
                return 0;
            }
        }

        private int ScoreTemperatureSensor(string name, string units, bool cpu)
        {
            string sensor = (name ?? "").ToUpperInvariant();
            string unit = (units ?? "").ToUpperInvariant();
            string text = sensor + " " + unit;
            bool temperature = text.Contains("TEMPERATURE") || text.Contains("TEMP") || unit.Contains("C");
            if (!temperature)
            {
                return -1;
            }

            if (cpu)
            {
                if (sensor.Contains("GPU") || sensor.Contains("GRAPHICS") || sensor.Contains("VIDEOCARD"))
                {
                    return -1;
                }

                if (sensor.Contains("CPU TEMPERATURE"))
                {
                    return 100;
                }

                if (sensor.Contains("CPU") && sensor.Contains("PACKAGE"))
                {
                    return 90;
                }

                if (sensor.Contains("CPU"))
                {
                    return 80;
                }

                if (sensor.Contains("CORE"))
                {
                    return 60;
                }

                if (sensor.Contains("PROCESSOR"))
                {
                    return 50;
                }
            }
            else
            {
                if (sensor.Contains("CPU") || sensor.Contains("CORE") || sensor.Contains("PROCESSOR") || sensor.Contains("PACKAGE"))
                {
                    return -1;
                }

                if (sensor.Contains("GPU TEMPERATURE"))
                {
                    return 100;
                }

                if (sensor.Contains("GPU"))
                {
                    return 90;
                }

                if (sensor.Contains("GRAPHICS") || sensor.Contains("VIDEOCARD"))
                {
                    return 70;
                }
            }

            return -1;
        }

        private MemoryMappedViewAccessor CreateEntryView(MemoryMappedFile memory, long offset, int entrySize, out int viewOffset)
        {
            long viewStart = (offset / 4096) * 4096;
            viewOffset = (int)(offset - viewStart);
            return memory.CreateViewAccessor(viewStart, viewOffset + entrySize, MemoryMappedFileAccess.Read);
        }

        private bool LooksLikeFpsEntry(string name, string units)
        {
            string text = ((name ?? "") + " " + (units ?? "")).ToUpperInvariant();
            return text.Contains("FRAMERATE")
                || text.Contains("FRAME RATE")
                || text.Contains("FPS");
        }

        private bool LooksLikeCpuTemperatureEntry(string name, string units)
        {
            string sensor = (name ?? "").ToUpperInvariant();
            string unit = (units ?? "").ToUpperInvariant();
            string text = sensor + " " + unit;
            bool looksCpu = sensor.Contains("CPU")
                || sensor.Contains("CORE")
                || sensor.Contains("PACKAGE")
                || sensor.Contains("PROCESSOR");
            bool looksTemperature = text.Contains("TEMPERATURE")
                || text.Contains("TEMP")
                || unit.Contains("C");
            return looksCpu && looksTemperature;
        }

        private bool LooksLikeGpuTemperatureEntry(string name, string units)
        {
            string sensor = (name ?? "").ToUpperInvariant();
            string unit = (units ?? "").ToUpperInvariant();
            string text = sensor + " " + unit;
            bool looksGpu = sensor.Contains("GPU")
                || sensor.Contains("GRAPHICS")
                || sensor.Contains("VIDEOCARD");
            bool looksTemperature = text.Contains("TEMPERATURE")
                || text.Contains("TEMP")
                || unit.Contains("C");
            return looksGpu && looksTemperature;
        }

        private bool LooksLikeGpuUsageEntry(string name, string units)
        {
            string text = ((name ?? "") + " " + (units ?? "")).ToUpperInvariant();
            return text.Contains("GPU")
                && (text.Contains("USAGE") || text.Contains("UTILIZATION") || text.Contains("LOAD"))
                && (text.Contains("%") || string.IsNullOrWhiteSpace(units));
        }

        private string ReadAnsiString(MemoryMappedViewAccessor accessor, long offset, int maxLength)
        {
            byte[] buffer = new byte[maxLength];
            accessor.ReadArray(offset, buffer, 0, buffer.Length);
            int length = Array.IndexOf<byte>(buffer, 0);
            if (length < 0)
            {
                length = buffer.Length;
            }
            return Encoding.Default.GetString(buffer, 0, length).Trim();
        }
    }

    internal sealed class WindowsTemperatureReader
    {
        public float ReadCpuTemperature()
        {
            float value = ReadHardwareMonitorTemperature("CPU");
            if (value > 0)
            {
                return value;
            }

            return ReadAcpiTemperature(false);
        }

        public float ReadGpuTemperature()
        {
            float value = ReadHardwareMonitorTemperature("GPU");
            if (value > 0)
            {
                return value;
            }

            return ReadAcpiTemperature(true);
        }

        private float ReadHardwareMonitorTemperature(string hardwareName)
        {
            float openHardware = ReadHardwareMonitorNamespace(@"root\OpenHardwareMonitor", hardwareName);
            if (openHardware > 0)
            {
                return openHardware;
            }

            return ReadHardwareMonitorNamespace(@"root\LibreHardwareMonitor", hardwareName);
        }

        private float ReadHardwareMonitorNamespace(string scope, string hardwareName)
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(scope, "SELECT Name, SensorType, Value FROM Sensor"))
                {
                    float best = 0;
                    foreach (ManagementObject item in searcher.Get())
                    {
                        string sensorType = Convert.ToString(item["SensorType"] ?? "");
                        string name = Convert.ToString(item["Name"] ?? "");
                        if (!string.Equals(sensorType, "Temperature", StringComparison.OrdinalIgnoreCase)
                            || name.IndexOf(hardwareName, StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        object raw = item["Value"];
                        if (raw != null)
                        {
                            best = Math.Max(best, Convert.ToSingle(raw));
                        }
                    }
                    return best > 0 && best < 150 ? best : 0;
                }
            }
            catch
            {
                return 0;
            }
        }

        private float ReadAcpiTemperature(bool gpuOnly)
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT InstanceName, CurrentTemperature FROM MSAcpi_ThermalZoneTemperature"))
                {
                    float best = 0;
                    foreach (ManagementObject item in searcher.Get())
                    {
                        string name = Convert.ToString(item["InstanceName"] ?? "");
                        bool looksGpu = name.IndexOf("GPU", StringComparison.OrdinalIgnoreCase) >= 0
                            || name.IndexOf("GFX", StringComparison.OrdinalIgnoreCase) >= 0
                            || name.IndexOf("VGA", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (gpuOnly && !looksGpu)
                        {
                            continue;
                        }

                        object raw = item["CurrentTemperature"];
                        if (raw == null)
                        {
                            continue;
                        }

                        float celsius = (Convert.ToSingle(raw) / 10f) - 273.15f;
                        if (celsius > 0 && celsius < 150)
                        {
                            best = Math.Max(best, celsius);
                        }
                    }
                    return best;
                }
            }
            catch
            {
                return 0;
            }
        }
    }

    internal struct TemperatureSnapshot
    {
        public float Cpu;
        public float Gpu;
    }

    internal static class TemperatureProbeProcess
    {
        public static void Run(string outputPath)
        {
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                return;
            }

            try
            {
                MsiAfterburnerFpsReader msi = new MsiAfterburnerFpsReader();
                WindowsTemperatureReader windows = new WindowsTemperatureReader();
                float cpu = msi.ReadCpuTemperature();
                float gpu = msi.ReadGpuTemperature();
                if (cpu <= 0) cpu = windows.ReadCpuTemperature();
                if (gpu <= 0) gpu = windows.ReadGpuTemperature();
                File.WriteAllText(outputPath,
                    "cpu=" + cpu.ToString(System.Globalization.CultureInfo.InvariantCulture) + Environment.NewLine
                    + "gpu=" + gpu.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Encoding.UTF8);
            }
            catch
            {
                try { File.WriteAllText(outputPath, "cpu=0" + Environment.NewLine + "gpu=0", Encoding.UTF8); }
                catch { }
            }
        }
    }

    internal sealed class ExternalTemperatureProbe
    {
        public TemperatureSnapshot Read(int timeoutMs)
        {
            string path = Path.Combine(Path.GetTempPath(), "LCDControlStudio_temp_" + Process.GetCurrentProcess().Id + "_" + Environment.TickCount + ".txt");
            Process process = null;
            try
            {
                ProcessStartInfo start = new ProcessStartInfo(Application.ExecutablePath, "--temp-probe \"" + path + "\"");
                start.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
                start.UseShellExecute = false;
                start.CreateNoWindow = true;
                start.WindowStyle = ProcessWindowStyle.Hidden;
                process = Process.Start(start);
                if (process == null || !process.WaitForExit(Math.Max(500, timeoutMs)))
                {
                    try { if (process != null && !process.HasExited) process.Kill(); }
                    catch { }
                    return new TemperatureSnapshot();
                }

                if (!File.Exists(path))
                {
                    return new TemperatureSnapshot();
                }

                TemperatureSnapshot snapshot = new TemperatureSnapshot();
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (line.StartsWith("cpu=", StringComparison.OrdinalIgnoreCase))
                    {
                        snapshot.Cpu = ParseFloatInvariant(line.Substring(4));
                    }
                    else if (line.StartsWith("gpu=", StringComparison.OrdinalIgnoreCase))
                    {
                        snapshot.Gpu = ParseFloatInvariant(line.Substring(4));
                    }
                }
                return snapshot;
            }
            catch
            {
                return new TemperatureSnapshot();
            }
            finally
            {
                try { if (process != null) process.Dispose(); }
                catch { }
                try { if (File.Exists(path)) File.Delete(path); }
                catch { }
            }
        }

        private static float ParseFloatInvariant(string value)
        {
            float parsed;
            return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsed) ? parsed : 0;
        }
    }

    internal sealed class SystemSampler
    {
        private readonly PerformanceCounter cpu = new PerformanceCounter("Processor", "% Processor Time", "_Total");
        private readonly PerformanceCounter[] coreCounters = CreateCoreCounters();
        private readonly MsiAfterburnerFpsReader fpsReader = new MsiAfterburnerFpsReader();
        private readonly ExternalTemperatureProbe externalTemperatureProbe = new ExternalTemperatureProbe();
        private readonly Stopwatch networkWatch = Stopwatch.StartNew();
        private long lastBytes;
        private long lastReceivedBytes;
        private long lastSentBytes;
        private double networkInPeak = 64;
        private DateTime lastGpuCounterCheck = DateTime.MinValue;
        private DateTime lastFpsCheck = DateTime.MinValue;
        private DateTime lastTemperatureCheck = DateTime.MinValue;
        private int temperaturePending;
        private int afterburnerFps;

        public float Cpu { get; private set; }
        public float Gpu { get; private set; }
        public float CpuTemperature { get; private set; }
        public float GpuTemperature { get; private set; }
        public float Memory { get; private set; }
        public double NetworkKbps { get; private set; }
        public double NetworkInKbps { get; private set; }
        public double NetworkOutKbps { get; private set; }
        public float NetworkInLevel { get; private set; }
        public int DisplayFps { get; private set; }
        public float[] CoreLoads { get; private set; }

        public SystemSampler()
        {
            CoreLoads = new float[] { 0, 0, 0, 0 };
            DisplayFps = 0;
            CpuTemperature = 0;
            GpuTemperature = 0;
            PrimeNetworkCounters();
        }

        public void Update()
        {
            Update(60);
        }

        public void Update(int fallbackDisplayFps)
        {
            try { Cpu = Math.Max(0, Math.Min(100, cpu.NextValue())); }
            catch { Cpu = 0; }

            try
            {
                if (coreCounters.Length > 0)
                {
                    CoreLoads = coreCounters.Take(4).Select(c => Math.Max(0, Math.Min(100, c.NextValue()))).ToArray();
                }
                else
                {
                    CoreLoads = new float[] { Cpu, Cpu, Cpu, Cpu };
                }
            }
            catch
            {
                CoreLoads = new float[] { Cpu, Cpu, Cpu, Cpu };
            }

            DateTime now = DateTime.UtcNow;
            if ((now - lastGpuCounterCheck).TotalMilliseconds >= 1000)
            {
                lastGpuCounterCheck = now;
                Gpu = Math.Max(0, Math.Min(100, fpsReader.ReadGpuUsage()));
            }

            UpdateDisplayFps(fallbackDisplayFps);
            UpdateTemperatures();

            try
            {
                Microsoft.VisualBasic.Devices.ComputerInfo info = new Microsoft.VisualBasic.Devices.ComputerInfo();
                ulong total = info.TotalPhysicalMemory;
                ulong available = info.AvailablePhysicalMemory;
                Memory = total == 0 ? 0 : (float)((total - available) * 100.0 / total);
            }
            catch { Memory = 0; }

            try
            {
                var stats = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up)
                    .Select(n => n.GetIPv4Statistics())
                    .ToArray();
                long receivedBytes = stats.Sum(s => s.BytesReceived);
                long sentBytes = stats.Sum(s => s.BytesSent);
                long totalBytes = receivedBytes + sentBytes;

                double seconds = Math.Max(0.1, networkWatch.Elapsed.TotalSeconds);
                NetworkKbps = Math.Max(0, (totalBytes - lastBytes) * 8.0 / 1024.0 / seconds);
                NetworkInKbps = Math.Max(0, (receivedBytes - lastReceivedBytes) * 8.0 / 1024.0 / seconds);
                NetworkOutKbps = Math.Max(0, (sentBytes - lastSentBytes) * 8.0 / 1024.0 / seconds);
                networkInPeak = Math.Max(32, Math.Max(networkInPeak * 0.96, NetworkInKbps));
                NetworkInLevel = (float)Math.Max(0, Math.Min(1, NetworkInKbps / networkInPeak));
                lastBytes = totalBytes;
                lastReceivedBytes = receivedBytes;
                lastSentBytes = sentBytes;
                networkWatch.Restart();
            }
            catch
            {
                NetworkKbps = 0;
                NetworkInKbps = 0;
                NetworkOutKbps = 0;
                NetworkInLevel = 0;
            }
        }

        private void UpdateDisplayFps(int fallbackDisplayFps)
        {
            DateTime now = DateTime.UtcNow;
            if ((now - lastFpsCheck).TotalMilliseconds >= 500)
            {
                afterburnerFps = fpsReader.ReadFps();
                lastFpsCheck = now;
            }

            DisplayFps = afterburnerFps > 0 ? afterburnerFps : 0;
        }

        private void UpdateTemperatures()
        {
            DateTime now = DateTime.UtcNow;
            if ((now - lastTemperatureCheck).TotalMilliseconds < 1500
                || Interlocked.CompareExchange(ref temperaturePending, 1, 0) != 0)
            {
                return;
            }

            lastTemperatureCheck = now;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    float cpu = fpsReader.ReadCpuTemperature();
                    float gpu = fpsReader.ReadGpuTemperature();
                    if (cpu <= 0 || gpu <= 0)
                    {
                        TemperatureSnapshot snapshot = externalTemperatureProbe.Read(2500);
                        if (cpu <= 0) cpu = snapshot.Cpu;
                        if (gpu <= 0) gpu = snapshot.Gpu;
                    }
                    CpuTemperature = cpu;
                    GpuTemperature = gpu;
                }
                finally
                {
                    Interlocked.Exchange(ref temperaturePending, 0);
                }
            });
        }

        private static PerformanceCounter[] CreateCoreCounters()
        {
            try
            {
                return new PerformanceCounterCategory("Processor")
                    .GetInstanceNames()
                    .Where(name => name != "_Total")
                    .OrderBy(name =>
                    {
                        int value;
                        return int.TryParse(name, out value) ? value : int.MaxValue;
                    })
                    .Select(name => new PerformanceCounter("Processor", "% Processor Time", name))
                    .ToArray();
            }
            catch
            {
                return new PerformanceCounter[0];
            }
        }

        private void PrimeNetworkCounters()
        {
            try
            {
                var stats = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up)
                    .Select(n => n.GetIPv4Statistics())
                    .ToArray();
                lastReceivedBytes = stats.Sum(s => s.BytesReceived);
                lastSentBytes = stats.Sum(s => s.BytesSent);
                lastBytes = lastReceivedBytes + lastSentBytes;
                networkWatch.Restart();
            }
            catch
            {
            }
        }

        private static int DetectDisplayRefreshRate()
        {
            try
            {
                DevMode mode = new DevMode();
                mode.dmSize = (short)Marshal.SizeOf(typeof(DevMode));
                if (EnumDisplaySettings(null, -1, ref mode) && mode.dmDisplayFrequency > 1)
                {
                    return mode.dmDisplayFrequency;
                }
            }
            catch
            {
            }
            return 60;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DevMode
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
        }

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DevMode devMode);
    }

    internal sealed class LedEffectEngine
    {
        public static readonly object[] ModeItems = new object[]
        {
            "Visualizer", "Neon Flow", "Bass Fire", "Aurora", "Spectrum Wave", "Rainbow", "Static", "Breathing", "Pulse", "Cinema", "Turbo", "VU Meter", "Strobe", "Deep Blue", "Off"
        };

        private readonly Stopwatch clock = Stopwatch.StartNew();
        private Color lastColor = Color.Black;
        private Color lastFlash = Color.Black;
        private float lastKick;
        public float IdleBrightness = 1f;

        public void Reset()
        {
            clock.Restart();
            lastColor = Color.Black;
            lastFlash = Color.Black;
            lastKick = 0;
        }

        public Color GetColor(string mode, float bass, float mid, float treble, float volume, Color baseColor, float smooth, bool idle)
        {
            bass = Clamp01(bass);
            mid = Clamp01(mid);
            treble = Clamp01(treble);
            volume = Clamp01(volume);
            smooth = Clamp01(smooth);
            float energy = Math.Max(volume, Math.Min(1f, bass * 0.45f + mid * 0.30f + treble * 0.25f));
            double t = clock.Elapsed.TotalSeconds;
            double fade = 0.08 + (1.0 - smooth) * 0.52;

            if (idle)
            {
                // Sem som: a cor base fica acesa de verdade (antes ia para 4-11% e o branco parecia apagado).
                double breathe = 0.94 + 0.06 * Math.Sin(t * 0.9);
                return Fade(Scale(baseColor, IdleBrightness * breathe), 0.06f);
            }

            if (mode == "Off") return Fade(Color.Black, 0.45f);
            if (mode == "Static") return Fade(Scale(baseColor, 0.18 + energy * 0.82), (float)fade);
            if (mode == "Breathing")
            {
                double breath = (Math.Sin(t * Math.PI) + 1.0) / 2.0;
                return Fade(Scale(TintByBands(baseColor, bass, mid, treble), 0.10 + breath * 0.20 + energy * 0.70), (float)fade);
            }
            if (mode == "Pulse")
            {
                double pulse = (Math.Sin(t * Math.PI * 2.0) + 1.0) / 2.0;
                double level = Math.Max(volume, pulse * volume);
                return Fade(Scale(baseColor, level), (float)Math.Max(0.20, fade));
            }
            if (mode == "Visualizer")
            {
                Color bandColor = Blend(new[] { Warm(baseColor), Push(baseColor, Color.Lime, 0.55), Cool(baseColor) }, new[] { bass + 0.04f, mid + 0.04f, treble + 0.04f });
                return Fade(Scale(bandColor, 0.12 + energy * 0.88), (float)fade);
            }
            if (mode == "Neon Flow")
            {
                double hue = BaseHue(baseColor) + (bass * -0.08) + (mid * 0.05) + (treble * 0.16) + (energy * 0.04);
                return Fade(FromHsv(hue, 0.88 + treble * 0.12, 0.12 + energy * 0.88), (float)fade);
            }
            if (mode == "Bass Fire")
            {
                Color target = Blend(new[] { Color.FromArgb(255, 22, 0), Color.FromArgb(255, 116, 0), Push(baseColor, Color.Magenta, 0.55) }, new[] { bass * 1.55f + 0.04f, mid * 0.55f, treble * 0.35f });
                return Fade(Scale(target, 0.10 + Math.Max(energy, bass) * 0.90), (float)Math.Max(0.18, fade));
            }
            if (mode == "Aurora")
            {
                Color target = Blend(new[] { Color.FromArgb(0, 92, 255), Color.FromArgb(0, 255, 160), Color.FromArgb(190, 55, 255), Push(baseColor, Color.White, 0.18) }, new[] { bass + 0.04f, mid + 0.08f, treble + 0.06f, energy * 0.35f });
                return Fade(Scale(target, 0.16 + energy * 0.84), (float)Math.Min(0.30, fade));
            }
            if (mode == "Spectrum Wave")
            {
                double hue = 0.0;
                if (bass >= mid && bass >= treble) hue = 0.00 + mid * 0.04;
                else if (mid >= bass && mid >= treble) hue = 0.31 + treble * 0.05;
                else hue = 0.58 + bass * 0.06;
                return Fade(FromHsv(hue + (energy * 0.05), 0.90, 0.14 + energy * 0.86), (float)fade);
            }
            if (mode == "Rainbow")
            {
                double hue = BaseHue(baseColor) + bass * 0.08 + mid * 0.28 + treble * 0.48;
                return Fade(FromHsv(hue, 0.84, 0.12 + energy * 0.88), (float)fade);
            }
            if (mode == "Cinema")
            {
                Color target = Blend(new[] { Color.FromArgb(25, 55, 140), Color.FromArgb(130, 36, 18), Color.FromArgb(70, 28, 115) }, new[] { treble + 0.10f, bass + 0.14f, mid + 0.08f });
                return Fade(Scale(target, 0.10 + energy * 0.62), (float)Math.Min(0.18, fade));
            }
            if (mode == "Turbo")
            {
                Color target = Blend(new[] { Color.Red, Color.Lime, Color.DeepSkyBlue, Color.White }, new[] { bass * 1.25f, mid, treble, energy * 0.25f });
                return Fade(Scale(target, 0.16 + energy), (float)Math.Max(0.35, fade));
            }
            if (mode == "VU Meter")
            {
                Color target = energy < 0.45f ? Blend(new[] { Color.Lime, Color.Yellow }, new[] { 0.45f - energy, energy + mid * 0.25f }) : Blend(new[] { Color.Gold, Color.Red }, new[] { 1f - energy, energy + bass * 0.35f });
                return Fade(Scale(target, 0.10 + energy * 0.90), (float)fade);
            }
            if (mode == "Strobe")
            {
                float trigger = Math.Max(bass * 1.25f, treble * 1.05f);
                if (trigger > 0.62f && trigger > lastKick + 0.08f)
                {
                    lastFlash = Blend(new[] { Color.White, Warm(baseColor), Cool(baseColor) }, new[] { trigger * 0.45f, bass, treble });
                }
                lastKick = trigger;
                lastFlash = Scale(lastFlash, 0.62);
                return Fade(lastFlash, (float)Math.Max(0.40, fade));
            }
            if (mode == "Deep Blue")
            {
                Color target = Blend(new[] { Color.FromArgb(0, 34, 170), Color.FromArgb(0, 145, 255), Color.FromArgb(120, 0, 255) }, new[] { 0.35f + bass, mid * 0.80f + 0.05f, treble * 0.65f + 0.05f });
                return Fade(Scale(target, 0.12 + energy * 0.88), (float)fade);
            }

            return Fade(TintByBands(baseColor, bass, mid, treble), (float)fade);
        }

        private Color Fade(Color target, float amount)
        {
            amount = Clamp01(amount);
            lastColor = Color.FromArgb(
                ClampByte(lastColor.R + (target.R - lastColor.R) * amount),
                ClampByte(lastColor.G + (target.G - lastColor.G) * amount),
                ClampByte(lastColor.B + (target.B - lastColor.B) * amount));
            return lastColor;
        }

        private static Color TintByBands(Color baseColor, float bass, float mid, float treble)
        {
            return Blend(new[] { Warm(baseColor), Push(baseColor, Color.Lime, 0.42), Cool(baseColor), baseColor }, new[] { bass + 0.03f, mid + 0.03f, treble + 0.03f, 0.12f });
        }

        private static Color Warm(Color color)
        {
            return Push(color, Color.FromArgb(255, 40, 0), 0.70);
        }

        private static Color Cool(Color color)
        {
            return Push(color, Color.FromArgb(0, 170, 255), 0.70);
        }

        private static Color Push(Color color, Color target, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromArgb(
                ClampByte(color.R + (target.R - color.R) * amount),
                ClampByte(color.G + (target.G - color.G) * amount),
                ClampByte(color.B + (target.B - color.B) * amount));
        }

        private static double BaseHue(Color color)
        {
            return color.GetHue() / 360.0;
        }

        private static Color Blend(Color[] colors, float[] weights)
        {
            double r = 0, g = 0, b = 0, total = 0;
            for (int i = 0; i < colors.Length && i < weights.Length; i++)
            {
                double w = Math.Max(0, weights[i]);
                r += colors[i].R * w;
                g += colors[i].G * w;
                b += colors[i].B * w;
                total += w;
            }
            if (total <= 0) return Color.Black;
            return Color.FromArgb(ClampByte(r / total), ClampByte(g / total), ClampByte(b / total));
        }

        private static Color Scale(Color color, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromArgb(ClampByte(color.R * amount), ClampByte(color.G * amount), ClampByte(color.B * amount));
        }

        private static Color FromHsv(double hue, double saturation, double value)
        {
            hue = hue - Math.Floor(hue);
            saturation = Math.Max(0, Math.Min(1, saturation));
            value = Math.Max(0, Math.Min(1, value));
            double h = hue * 6.0;
            int sector = (int)Math.Floor(h);
            double f = h - sector;
            double p = value * (1.0 - saturation);
            double q = value * (1.0 - saturation * f);
            double v = value;
            double x = value * (1.0 - saturation * (1.0 - f));
            switch (sector % 6)
            {
                case 0: return Color.FromArgb(ClampByte(v * 255), ClampByte(x * 255), ClampByte(p * 255));
                case 1: return Color.FromArgb(ClampByte(q * 255), ClampByte(v * 255), ClampByte(p * 255));
                case 2: return Color.FromArgb(ClampByte(p * 255), ClampByte(v * 255), ClampByte(x * 255));
                case 3: return Color.FromArgb(ClampByte(p * 255), ClampByte(q * 255), ClampByte(v * 255));
                case 4: return Color.FromArgb(ClampByte(x * 255), ClampByte(p * 255), ClampByte(v * 255));
                default: return Color.FromArgb(ClampByte(v * 255), ClampByte(p * 255), ClampByte(q * 255));
            }
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }

        private static int ClampByte(double value)
        {
            return Math.Max(0, Math.Min(255, (int)Math.Round(value)));
        }
    }

    internal sealed class LogitechLedDriver : IDisposable
    {
        private readonly object sync = new object();
        private bool initialized;
        private Color lastColor = Color.Empty;
        public bool IsConnected { get { return initialized; } }

        public bool Initialize(out string status)
        {
            PrepareDllPath();
            try
            {
                lock (sync)
                {
                    if (initialized)
                    {
                        status = "connected";
                        return true;
                    }
                    initialized = Native.Init();
                    status = initialized ? "connected" : "SDK found, init failed";
                    return initialized;
                }
            }
            catch (Exception ex)
            {
                initialized = false;
                status = "SDK unavailable: " + ex.Message;
                return false;
            }
        }

        public bool SetColor(Color color)
        {
            if (!initialized) return false;
            if (color.ToArgb() == lastColor.ToArgb()) return true;
            try
            {
                lock (sync)
                {
                    bool ok = Native.SetLighting(color.R * 100 / 255, color.G * 100 / 255, color.B * 100 / 255);
                    if (ok) lastColor = color;
                    return ok;
                }
            }
            catch
            {
                initialized = false;
                return false;
            }
        }

        public void Off()
        {
            SetColor(Color.Black);
        }

        public void Dispose()
        {
            try
            {
                lock (sync)
                {
                    if (initialized)
                    {
                        Native.Shutdown();
                    }
                }
            }
            catch
            {
            }
            initialized = false;
        }

        private static void PrepareDllPath()
        {
            string arch = Environment.Is64BitProcess ? "x64" : "x86";
            List<string> candidates = new List<string>();
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            candidates.Add(appDir);
            candidates.Add(Path.Combine(appDir, "LED", arch));
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Logitech-LED"));
            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };
            foreach (string root in roots)
            {
                candidates.Add(Path.Combine(root, "Logitech Gaming Software", "SDK", "LED", arch));
                candidates.Add(Path.Combine(root, "LGHUB", "sdks", "led", arch));
            }
            foreach (string path in candidates)
            {
                if (Directory.Exists(path) && File.Exists(Path.Combine(path, "LogitechLed.dll")))
                {
                    Native.SetDllDirectory(path);
                    return;
                }
            }
        }

        private static class Native
        {
            [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            public static extern bool SetDllDirectory(string lpPathName);

            [DllImport("LogitechLed.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLedInit")]
            [return: MarshalAs(UnmanagedType.I1)]
            public static extern bool Init();

            [DllImport("LogitechLed.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLedSetLighting")]
            [return: MarshalAs(UnmanagedType.I1)]
            public static extern bool SetLighting(int redPercentage, int greenPercentage, int bluePercentage);

            [DllImport("LogitechLed.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiLedShutdown")]
            public static extern void Shutdown();
        }
    }
    internal sealed class AudioMeter : IDisposable
    {
        private volatile bool running;
        private Thread captureThread;
        private float peak;
        private float leftPeak;
        private float rightPeak;
        private float bass;
        private float mid;
        private float treble;
        private float[] floatBuffer = new float[0];
        private short[] shortBuffer = new short[0];
        private float[] monoBuffer = new float[0];

        public float Peak { get { return peak; } }
        public float LeftPeak { get { return leftPeak; } }
        public float RightPeak { get { return rightPeak; } }
        public float Bass { get { return bass; } }
        public float Mid { get { return mid; } }
        public float Treble { get { return treble; } }
        public bool IsCapturing { get { return capturing; } }

        // ---- Espectro real (FFT) e forma de onda ----
        public const int SpectrumBands = 64;
        private const int FftSize = 2048;
        private const int WaveSize = 512;
        private readonly object spectrumLock = new object();
        private readonly float[] ring = new float[FftSize];
        private int ringPos;
        private readonly float[] bandLevels = new float[SpectrumBands];
        private readonly float[] waveform = new float[WaveSize];
        private readonly double[] fftRe = new double[FftSize];
        private readonly double[] fftIm = new double[FftSize];
        private readonly double[] hann = BuildHann(FftSize);
        private double autoGainDb = -20;
        private int sampleRate = 48000;
        private DateTime lastFft = DateTime.MinValue;
        private volatile bool capturing;
        private volatile bool disposed;

        /// <summary>Copia os niveis das bandas (0..1, escala log de 40 Hz a 16 kHz).</summary>
        public void CopySpectrum(float[] target)
        {
            lock (spectrumLock)
            {
                int n = Math.Min(target.Length, bandLevels.Length);
                if (target.Length == bandLevels.Length)
                {
                    Array.Copy(bandLevels, target, n);
                    return;
                }
                for (int i = 0; i < target.Length; i++)
                {
                    target[i] = bandLevels[Math.Min(bandLevels.Length - 1, (i * bandLevels.Length) / Math.Max(1, target.Length))];
                }
            }
        }

        /// <summary>Copia as ultimas amostras (-1..1) para o osciloscopio.</summary>
        public void CopyWaveform(float[] target)
        {
            lock (spectrumLock)
            {
                for (int i = 0; i < target.Length; i++)
                {
                    target[i] = waveform[(i * WaveSize) / Math.Max(1, target.Length)];
                }
            }
        }

        public void Initialize()
        {
            if (running)
            {
                return;
            }

            running = true;
            captureThread = new Thread(CaptureSupervisor);
            captureThread.IsBackground = true;
            captureThread.Name = "LCD WASAPI Loopback";
            captureThread.SetApartmentState(ApartmentState.MTA);
            captureThread.Start();
        }

        // Reinicia a captura sozinho quando o dispositivo padrao muda ou o audio cai.
        private void CaptureSupervisor()
        {
            while (!disposed)
            {
                running = true;
                CaptureLoop();
                capturing = false;
                if (disposed) break;
                for (int i = 0; i < 20 && !disposed; i++) Thread.Sleep(100);
            }
        }

        private static string DefaultDeviceId(IMMDeviceEnumerator enumerator)
        {
            try
            {
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null) return "";
                string id;
                if (device.GetId(out id) != 0) return "";
                return id ?? "";
            }
            catch
            {
                return "";
            }
        }

        private void CaptureLoop()
        {
            IAudioClient audioClient = null;
            IAudioCaptureClient captureClient = null;
            IntPtr formatPtr = IntPtr.Zero;

            try
            {
                IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null)
                {
                    running = false;
                    return;
                }
                string deviceId = DefaultDeviceId(enumerator);
                DateTime lastDeviceCheck = DateTime.UtcNow;

                Guid audioClientId = typeof(IAudioClient).GUID;
                object audioClientObject;
                if (device.Activate(ref audioClientId, 23, IntPtr.Zero, out audioClientObject) != 0)
                {
                    running = false;
                    return;
                }

                audioClient = (IAudioClient)audioClientObject;
                if (audioClient.GetMixFormat(out formatPtr) != 0 || formatPtr == IntPtr.Zero)
                {
                    running = false;
                    return;
                }

                WaveFormat format = (WaveFormat)Marshal.PtrToStructure(formatPtr, typeof(WaveFormat));
                Guid empty = Guid.Empty;
                int hr = audioClient.Initialize(0, 0x00020000, 1000000, 0, formatPtr, ref empty);
                if (hr != 0)
                {
                    running = false;
                    return;
                }

                Guid captureClientId = typeof(IAudioCaptureClient).GUID;
                object captureObject;
                if (audioClient.GetService(ref captureClientId, out captureObject) != 0)
                {
                    running = false;
                    return;
                }

                captureClient = (IAudioCaptureClient)captureObject;
                sampleRate = (int)Math.Max(8000, format.SamplesPerSec);
                audioClient.Start();
                capturing = true;

                while (running && !disposed)
                {
                    if ((DateTime.UtcNow - lastDeviceCheck).TotalSeconds >= 2)
                    {
                        lastDeviceCheck = DateTime.UtcNow;
                        string currentId = DefaultDeviceId(enumerator);
                        if (currentId.Length > 0 && !string.Equals(currentId, deviceId, StringComparison.Ordinal))
                        {
                            break; // dispositivo padrao mudou: o supervisor reabre a captura
                        }
                    }

                    uint packetSize;
                    if (captureClient.GetNextPacketSize(out packetSize) != 0)
                    {
                        Thread.Sleep(10);
                        continue;
                    }

                    if (packetSize == 0)
                    {
                        DecayPeaks();
                        Thread.Sleep(15);
                        continue;
                    }

                    while (packetSize > 0 && running)
                    {
                        IntPtr data;
                        uint frames;
                        uint flags;
                        ulong devicePosition;
                        ulong qpcPosition;
                        if (captureClient.GetBuffer(out data, out frames, out flags, out devicePosition, out qpcPosition) == 0)
                        {
                            ReadAudioBuffer(data, frames, format);
                            captureClient.ReleaseBuffer(frames);
                        }

                        captureClient.GetNextPacketSize(out packetSize);
                    }
                    Thread.Sleep(10);
                }
            }
            catch
            {
                peak = 0;
                leftPeak = 0;
                rightPeak = 0;
                bass = 0;
                mid = 0;
                treble = 0;
            }
            finally
            {
                try { if (audioClient != null) audioClient.Stop(); }
                catch { }
                if (formatPtr != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(formatPtr);
                }
                running = false;
            }
        }

        private void ReadAudioBuffer(IntPtr data, uint frames, WaveFormat format)
        {
            if (data == IntPtr.Zero || frames == 0 || format.Channels <= 0)
            {
                DecayPeaks();
                return;
            }

            int channels = Math.Max(1, (int)format.Channels);
            int frameCount = (int)frames;
            int samples = frameCount * channels;
            int step = channels * Math.Max(1, (frameCount / 256));
            int bandCount = Math.Min(frameCount, 2048);
            float left = 0;
            float right = 0;

            if (monoBuffer.Length < bandCount)
            {
                monoBuffer = new float[bandCount];
            }

            if (format.BitsPerSample == 32)
            {
                if (floatBuffer.Length < samples)
                {
                    floatBuffer = new float[samples];
                }
                Marshal.Copy(data, floatBuffer, 0, samples);
                for (int i = 0; i < samples; i += step)
                {
                    left = Math.Max(left, Math.Abs(floatBuffer[i]));
                    right = Math.Max(right, Math.Abs(floatBuffer[Math.Min(i + 1, samples - 1)]));
                }
                for (int frame = 0; frame < bandCount; frame++)
                {
                    int offset = frame * channels;
                    float l = floatBuffer[offset];
                    float r = channels > 1 ? floatBuffer[Math.Min(offset + 1, samples - 1)] : l;
                    monoBuffer[frame] = (l + r) * 0.5f;
                }
            }
            else if (format.BitsPerSample == 16)
            {
                if (shortBuffer.Length < samples)
                {
                    shortBuffer = new short[samples];
                }
                Marshal.Copy(data, shortBuffer, 0, samples);
                for (int i = 0; i < samples; i += step)
                {
                    left = Math.Max(left, Math.Abs(shortBuffer[i] / 32768f));
                    right = Math.Max(right, Math.Abs(shortBuffer[Math.Min(i + 1, samples - 1)] / 32768f));
                }
                for (int frame = 0; frame < bandCount; frame++)
                {
                    int offset = frame * channels;
                    float l = shortBuffer[offset] / 32768f;
                    float r = channels > 1 ? shortBuffer[Math.Min(offset + 1, samples - 1)] / 32768f : l;
                    monoBuffer[frame] = (l + r) * 0.5f;
                }
            }
            else
            {
                DecayPeaks();
                return;
            }

            leftPeak = Smooth(leftPeak, Math.Min(1, left));
            rightPeak = Smooth(rightPeak, Math.Min(1, right));
            peak = Math.Max(leftPeak, rightPeak);
            UpdateBands(monoBuffer, bandCount, (int)format.SamplesPerSec);
            PushSamples(data, frameCount, channels, format.BitsPerSample == 32);
        }

        private void PushSamples(IntPtr data, int frameCount, int channels, bool isFloat)
        {
            lock (spectrumLock)
            {
                for (int frame = 0; frame < frameCount; frame++)
                {
                    int offset = frame * channels;
                    float l = isFloat ? floatBuffer[offset] : shortBuffer[offset] / 32768f;
                    float r = channels > 1 ? (isFloat ? floatBuffer[offset + 1] : shortBuffer[offset + 1] / 32768f) : l;
                    ring[ringPos] = (l + r) * 0.5f;
                    ringPos = (ringPos + 1) % FftSize;
                }
                for (int i = 0; i < WaveSize; i++)
                {
                    waveform[i] = ring[(ringPos - WaveSize + i + FftSize) % FftSize];
                }
            }

            DateTime now = DateTime.UtcNow;
            if ((now - lastFft).TotalMilliseconds >= 16)
            {
                lastFft = now;
                ComputeSpectrum();
            }
        }

        private static double[] BuildHann(int n)
        {
            double[] w = new double[n];
            for (int i = 0; i < n; i++) w[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (n - 1));
            return w;
        }

        private void ComputeSpectrum()
        {
            lock (spectrumLock)
            {
                for (int i = 0; i < FftSize; i++)
                {
                    fftRe[i] = ring[(ringPos + i) % FftSize] * hann[i];
                    fftIm[i] = 0;
                }
            }

            Fft(fftRe, fftIm);

            double binHz = sampleRate / (double)FftSize;
            double minHz = 40, maxHz = Math.Min(16000, sampleRate / 2.0 - binHz);
            float[] levels = new float[SpectrumBands];
            double loudest = -120;
            for (int b = 0; b < SpectrumBands; b++)
            {
                double f0 = minHz * Math.Pow(maxHz / minHz, b / (double)SpectrumBands);
                double f1 = minHz * Math.Pow(maxHz / minHz, (b + 1) / (double)SpectrumBands);
                int i0 = Math.Max(1, (int)Math.Floor(f0 / binHz));
                int i1 = Math.Max(i0, (int)Math.Ceiling(f1 / binHz));
                double power = 0;
                for (int k = i0; k <= i1 && k < FftSize / 2; k++)
                {
                    double p = fftRe[k] * fftRe[k] + fftIm[k] * fftIm[k];
                    if (p > power) power = p;
                }
                // compensa a queda natural das altas frequencias (+3 dB/oitava)
                double tilt = 3.0 * Math.Log(Math.Max(1, (f0 + f1) * 0.5) / 100.0, 2);
                double db = 10 * Math.Log10(power + 1e-12) + tilt;
                if (db > loudest) loudest = db;
                levels[b] = (float)db;
            }

            // ganho automatico: o pico recente vira o topo da tela
            autoGainDb = loudest > autoGainDb ? autoGainDb * 0.6 + loudest * 0.4 : autoGainDb * 0.995 + loudest * 0.005;
            double top = Math.Max(autoGainDb, 0);
            const double range = 54;
            bool silent = peak < 0.003f;
            lock (spectrumLock)
            {
                for (int b = 0; b < SpectrumBands; b++)
                {
                    float v = silent ? 0 : (float)Math.Max(0, Math.Min(1, (levels[b] - (top - range)) / range));
                    bandLevels[b] = v;
                }
            }
        }

        private static void Fft(double[] re, double[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    double t = re[i]; re[i] = re[j]; re[j] = t;
                    t = im[i]; im[i] = im[j]; im[j] = t;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = -2 * Math.PI / len;
                double wr = Math.Cos(ang), wi = Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = i + k + len / 2;
                        double xr = re[b] * cr - im[b] * ci;
                        double xi = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - xr; im[b] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                        double ncr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = ncr;
                    }
                }
            }
        }

        private void UpdateBands(float[] samples, int count, int sampleRate)
        {
            if (samples == null || count < 32 || sampleRate <= 0)
            {
                return;
            }

            float bassTarget = MeasureBand(samples, count, sampleRate, new double[] { 55, 90, 140, 210 }) * 3.4f;
            float midTarget = MeasureBand(samples, count, sampleRate, new double[] { 360, 700, 1200, 2400 }) * 4.6f;
            float trebleTarget = MeasureBand(samples, count, sampleRate, new double[] { 4200, 6500, 9500, 12500 }) * 7.0f;

            bass = SmoothBand(bass, bassTarget);
            mid = SmoothBand(mid, midTarget);
            treble = SmoothBand(treble, trebleTarget);
        }

        private static float MeasureBand(float[] samples, int count, int sampleRate, double[] frequencies)
        {
            double total = 0;
            int used = 0;
            for (int i = 0; i < frequencies.Length; i++)
            {
                double frequency = frequencies[i];
                if (frequency >= sampleRate / 2.0)
                {
                    continue;
                }
                total += Goertzel(samples, count, sampleRate, frequency);
                used++;
            }
            if (used == 0)
            {
                return 0;
            }
            return (float)Math.Max(0, Math.Min(1, total / used));
        }

        private static double Goertzel(float[] samples, int count, int sampleRate, double frequency)
        {
            double omega = 2.0 * Math.PI * frequency / sampleRate;
            double coeff = 2.0 * Math.Cos(omega);
            double q0 = 0;
            double q1 = 0;
            double q2 = 0;
            for (int i = 0; i < count; i++)
            {
                double window = 0.5 - (0.5 * Math.Cos((2.0 * Math.PI * i) / Math.Max(1, count - 1)));
                q0 = coeff * q1 - q2 + samples[i] * window;
                q2 = q1;
                q1 = q0;
            }
            double power = q1 * q1 + q2 * q2 - coeff * q1 * q2;
            return Math.Sqrt(Math.Max(0, power)) / Math.Max(1, count) * 8.0;
        }

        private static float Smooth(float current, float target)
        {
            return target > current ? current * 0.25f + target * 0.75f : current * 0.82f;
        }

        private static float SmoothBand(float current, float target)
        {
            target = Math.Max(0f, Math.Min(1f, target));
            return target > current ? current * 0.35f + target * 0.65f : current * 0.88f;
        }

        private void DecayPeaks()
        {
            leftPeak *= 0.90f;
            rightPeak *= 0.90f;
            peak = Math.Max(leftPeak, rightPeak);
            bass *= 0.90f;
            mid *= 0.90f;
            treble *= 0.90f;
            lock (spectrumLock)
            {
                for (int i = 0; i < bandLevels.Length; i++) bandLevels[i] *= 0.85f;
                for (int i = 0; i < waveform.Length; i++) waveform[i] *= 0.85f;
            }
        }

        public void Dispose()
        {
            disposed = true;
            running = false;
            if (captureThread != null && captureThread.IsAlive)
            {
                captureThread.Join(250);
            }
        }
    }

    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumerator
    {
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        int NotImpl1();
        [PreserveSig]
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig]
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        [PreserveSig]
        int OpenPropertyStore(int stgmAccess, out IntPtr properties);
        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct WaveFormat
    {
        public ushort FormatTag;
        public ushort Channels;
        public uint SamplesPerSec;
        public uint AvgBytesPerSec;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort ExtraSize;
    }

    [ComImport]
    [Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioClient
    {
        [PreserveSig]
        int Initialize(int shareMode, int streamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, ref Guid audioSessionGuid);
        [PreserveSig]
        int GetBufferSize(out uint bufferSize);
        [PreserveSig]
        int GetStreamLatency(out long latency);
        [PreserveSig]
        int GetCurrentPadding(out uint currentPadding);
        [PreserveSig]
        int IsFormatSupported(int shareMode, IntPtr pFormat, out IntPtr closestMatch);
        [PreserveSig]
        int GetMixFormat(out IntPtr deviceFormat);
        [PreserveSig]
        int GetDevicePeriod(out long defaultDevicePeriod, out long minimumDevicePeriod);
        [PreserveSig]
        int Start();
        [PreserveSig]
        int Stop();
        [PreserveSig]
        int Reset();
        [PreserveSig]
        int SetEventHandle(IntPtr eventHandle);
        [PreserveSig]
        int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport]
    [Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioCaptureClient
    {
        [PreserveSig]
        int GetBuffer(out IntPtr data, out uint numFramesToRead, out uint flags, out ulong devicePosition, out ulong qpcPosition);
        [PreserveSig]
        int ReleaseBuffer(uint numFramesRead);
        [PreserveSig]
        int GetNextPacketSize(out uint numFramesInNextPacket);
    }
}



