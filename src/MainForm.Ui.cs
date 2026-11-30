using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace LCDControlStudio
{
    /// <summary>Superfície de desenho da prévia (sem piscar, aceita foco para os atalhos).</summary>
    internal sealed class LcdCanvas : Control
    {
        public LcdCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down) return true;
            return base.IsInputKey(keyData);
        }
    }

    internal static class Ui
    {
        public static readonly Color Back = Color.FromArgb(16, 19, 23);
        public static readonly Color Panel = Color.FromArgb(23, 27, 33);
        public static readonly Color Panel2 = Color.FromArgb(29, 34, 41);
        public static readonly Color Input = Color.FromArgb(38, 45, 54);
        public static readonly Color Border = Color.FromArgb(55, 64, 75);
        public static readonly Color Text = Color.FromArgb(232, 238, 242);
        public static readonly Color Muted = Color.FromArgb(150, 162, 172);
        public static readonly Color Accent = Color.FromArgb(94, 214, 132);
        public static readonly Color AccentDark = Color.FromArgb(36, 100, 62);
        public static readonly Color Warn = Color.FromArgb(255, 177, 97);
    }

    public sealed partial class MainForm
    {
        private readonly LcdCanvas canvas = new LcdCanvas();
        private readonly ComboBox categoryBox = new ComboBox();
        private readonly CheckBox widgetFill = new CheckBox();
        private readonly NumericUpDown widgetThickness = new NumericUpDown();
        private readonly ComboBox widgetAlign = new ComboBox();
        private readonly ComboBox widgetAnim = new ComboBox();
        private readonly ComboBox widgetInk = new ComboBox();
        private readonly ComboBox g19ModeBox = new ComboBox();
        private readonly CheckBox invertBox = new CheckBox();
        private readonly ComboBox autoRotateBox = new ComboBox();
        private readonly CheckBox notifyEnabledBox = new CheckBox();
        private readonly ComboBox notifySecondsBox = new ComboBox();
        private readonly TrackBar visGainBar = new TrackBar();
        private readonly TrackBar visFallBar = new TrackBar();
        private readonly CheckBox showPeaksBox = new CheckBox();
        private readonly CheckBox gridBox = new CheckBox { Checked = true };
        private readonly Label deviceBadge = new Label();
        private readonly Label selectedTitle = new Label();
        private readonly Label flashLabel = new Label();
        private readonly ListBox templateList = new ListBox();
        private readonly Label templateInfo = new Label();
        private readonly Button previewMonoButton = new Button();
        private readonly Button previewG19Button = new Button();
        private readonly FlowLayoutPanel pageChips = new FlowLayoutPanel();
        private readonly Dictionary<string, Control> sections = new Dictionary<string, Control>();
        private readonly List<Button> navButtons = new List<Button>();
        private readonly List<Button> categoryButtons = new List<Button>();
        private FlowLayoutPanel addPanel;
        private FlowLayoutPanel editPanel;
        private Control advancedPanel;
        private Button advancedToggle;
        private Control fieldText, fieldImageButton, fieldStyle, rowFont, rowAlignAnim, rowInkThickness, fieldFill, groupSelected;
        private Label fieldStyleLabel;
        private readonly ComboBox sensorBox = new ComboBox();
        private readonly ComboBox scrollSpeedBox = new ComboBox();
        private readonly TrackBar ledIdleBrightness = new TrackBar();
        private readonly ComboBox languageBox = new ComboBox();
        private string languageChoice;

        private void RestartApp()
        {
            SaveSettingsNow();
            try
            {
                System.Diagnostics.Process.Start(Application.ExecutablePath, "--wait " + System.Diagnostics.Process.GetCurrentProcess().Id);
            }
            catch
            {
                return;
            }
            reallyExit = true;
            Close();
        }
        private Control fieldSensor;
        private string currentCategory = "Texto e hora";
        private Bitmap previewFrame;
        private DateTime flashUntil = DateTime.MinValue;

        private static readonly string[] ActionItems =
        {
            "Dashboard", "System", "Meters", "Custom", "Player", "Visual", "Rede", "Info", "Proxima pagina", "Pagina anterior",
            "Play/Pause", "Proxima musica", "Musica anterior", "Volume +", "Volume -", "Mudo",
            "LED Toggle", "LED Next Mode", "LED Next Color", "Inverter LCD", "Nenhuma"
        };

        private static readonly Dictionary<string, string> ActionLabels = new Dictionary<string, string>
        {
            { "Dashboard", "Abrir Dashboards (1, 2, 3...)" }, { "System", "Abrir páginas System" }, { "Meters", "Abrir páginas de áudio (Meters)" },
            { "Custom", "Abrir páginas Custom" }, { "Player", "Abrir páginas Player (1, 2, 3)" }, { "Visual", "Abrir páginas Visual (1, 2, 3)" }, { "Rede", "Abrir páginas Rede (1, 2, 3)" }, { "Info", "Abrir páginas Info (1, 2, 3)" }, { "Proxima pagina", "Próxima página" }, { "Pagina anterior", "Página anterior" },
            { "Play/Pause", "Música: tocar / pausar" }, { "Proxima musica", "Música: próxima" }, { "Musica anterior", "Música: anterior" },
            { "Volume +", "Volume +" }, { "Volume -", "Volume −" }, { "Mudo", "Mudo" }, { "LED Toggle", "LED: ligar / desligar" },
            { "LED Next Mode", "LED: próximo efeito" }, { "LED Next Color", "LED: próxima cor" }, { "Inverter LCD", "Inverter cores do LCD" }, { "Nenhuma", "Nada" }
        };

        private void BuildUi()
        {
            KeyPreview = true;
            BackColor = Ui.Back;
            ForeColor = Ui.Text;
            Text = "LCDControl Studio";

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Ui.Back, Margin = Padding.Empty, Padding = Padding.Empty };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // ---------- cabeçalho ----------
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Ui.Panel, Margin = Padding.Empty, ColumnCount = 3, RowCount = 1, Padding = new Padding(16, 0, 16, 0) };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            root.Controls.Add(header, 0, 0);
            root.SetColumnSpan(header, 3);
            var title = new Label { Text = "LCDControl Studio", Font = new Font("Segoe UI Semibold", 15F), ForeColor = Ui.Text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 0, 0) };
            header.Controls.Add(title, 0, 0);
            deviceBadge.AutoSize = false;
            deviceBadge.Size = new Size(250, 30);
            deviceBadge.TextAlign = ContentAlignment.MiddleCenter;
            deviceBadge.Font = new Font("Segoe UI Semibold", 9F);
            deviceBadge.Anchor = AnchorStyles.Right;
            deviceBadge.Margin = new Padding(0, 0, 12, 0);
            header.Controls.Add(deviceBadge, 1, 0);
            var sendButton = MakeButton("Salvar e enviar ao teclado", true);
            sendButton.Size = new Size(200, 36);
            sendButton.Anchor = AnchorStyles.Right;
            sendButton.Margin = Padding.Empty;
            sendButton.Click += delegate { UpdateLcdNow(); };
            header.Controls.Add(sendButton, 2, 0);

            // ---------- menu lateral ----------
            var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Ui.Panel, Padding = new Padding(10, 14, 10, 8), Margin = Padding.Empty };
            root.Controls.Add(nav, 0, 1);

            var host = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Panel2, Margin = Padding.Empty };
            root.Controls.Add(host, 1, 1);

            string[] names = { "Editor", "Modelos", "Config", "LED" };
            string[] labels = { "Editar tela", "Modelos prontos", "Configurações", "LED do teclado" };
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                var navButton = new Button
                {
                    Text = labels[i],
                    Width = 150,
                    Height = 42,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(10, 0, 0, 0),
                    ForeColor = Ui.Muted,
                    BackColor = Ui.Panel,
                    Font = new Font("Segoe UI", 10.5F),
                    Margin = new Padding(0, 0, 0, 4),
                    Tag = name,
                    Cursor = Cursors.Hand
                };
                navButton.FlatAppearance.BorderSize = 0;
                navButton.FlatAppearance.MouseOverBackColor = Ui.Panel2;
                navButton.Click += delegate { ShowSection(name); };
                nav.Controls.Add(navButton);
                navButtons.Add(navButton);
            }

            // seção Editor: dois painéis que se alternam (adicionar / editar item)
            var editorHost = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Panel2, Visible = false };
            addPanel = MakeStack();
            editPanel = MakeStack();
            editorHost.Controls.Add(addPanel);
            editorHost.Controls.Add(editPanel);
            host.Controls.Add(editorHost);
            sections["Editor"] = editorHost;
            BuildAddPanel(addPanel);
            BuildEditPanel(editPanel);

            foreach (string name in new[] { "Modelos", "Config", "LED" })
            {
                var stack = MakeStack();
                stack.Visible = false;
                host.Controls.Add(stack);
                sections[name] = stack;
            }
            BuildTemplatesSection((FlowLayoutPanel)sections["Modelos"]);
            BuildConfigSection((FlowLayoutPanel)sections["Config"]);
            BuildLedSection((FlowLayoutPanel)sections["LED"]);

            // ---------- prévia ----------
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Ui.Back, Padding = new Padding(16, 10, 16, 6), Margin = Padding.Empty };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            root.Controls.Add(right, 2, 1);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Ui.Back, WrapContents = false, Margin = Padding.Empty };
            previewMonoButton.Text = "G510 / G15";
            previewG19Button.Text = "G19 (colorido)";
            foreach (Button b in new[] { previewMonoButton, previewG19Button })
            {
                StyleButton(b, false);
                b.Width = 130;
                b.Height = 32;
                b.Margin = new Padding(0, 2, 6, 0);
                toolbar.Controls.Add(b);
            }
            previewMonoButton.Click += delegate { previewG19 = false; SyncPreviewButtons(); ForcePreview(); MarkProfileDirty(); };
            previewG19Button.Click += delegate
            {
                // no G19 a tela inteira é editável: entra direto no modo "tela inteira"
                previewG19 = true;
                if (g19Mode != G19FullMode) { g19Mode = G19FullMode; SyncOptionControls(); }
                EnsureG19Items(EditorPage());
                SyncPreviewButtons(); RefreshWidgetList(); ForcePreview(); MarkProfileDirty();
            };

            sendToLcd.Text = "Mostrar no teclado";
            sendToLcd.Checked = true;
            StyleCheck(sendToLcd);
            sendToLcd.Margin = new Padding(14, 9, 0, 0);
            sendToLcd.CheckedChanged += delegate { MarkProfileDirty(); if (sendToLcd.Checked && !lcd.IsInitialized) ConnectLcd(); };
            toolbar.Controls.Add(sendToLcd);

            // Arx Control: telas próprias para o iPad / Android, editadas numa janela separada
            var arxButton = MakeButton(Lang.T("Arx Control (iPad / celular)"), false);
            arxButton.Width = 210;
            arxButton.Margin = new Padding(12, 0, 0, 0);
            arxButton.Click += delegate { if (arxForm != null) arxForm.ShowEditor(); };
            toolbar.Controls.Add(arxButton);

            // Alternar sozinho entre as páginas do botão atual
            var rotateLabel = new Label { Text = "Alternar páginas:", ForeColor = Ui.Muted, AutoSize = true, Margin = new Padding(16, 9, 4, 0) };
            toolbar.Controls.Add(rotateLabel);
            Combo(autoRotateBox);
            autoRotateBox.Width = 76;
            autoRotateBox.Margin = new Padding(0, 5, 0, 0);
            toolbar.Controls.Add(autoRotateBox);

            flashLabel.AutoSize = true;
            flashLabel.ForeColor = Ui.Accent;
            flashLabel.Margin = new Padding(14, 10, 0, 0);
            toolbar.Controls.Add(flashLabel);
            right.Controls.Add(toolbar, 0, 0);

            canvas.Dock = DockStyle.Fill;
            canvas.BackColor = Color.FromArgb(11, 13, 16);
            canvas.AllowDrop = true;
            canvas.Margin = new Padding(0, 4, 0, 6);
            canvas.Paint += CanvasPaint;
            canvas.MouseDown += CanvasMouseDown;
            canvas.MouseMove += CanvasMouseMove;
            canvas.MouseUp += delegate { EndCanvasDrag(); };
            canvas.MouseDoubleClick += delegate { if (fieldText.Visible) widgetText.Focus(); };
            canvas.DragEnter += delegate(object sender, DragEventArgs e) { e.Effect = e.Data.GetDataPresent(DataFormats.Text) ? DragDropEffects.Copy : DragDropEffects.None; };
            canvas.DragDrop += CanvasDragDrop;
            right.Controls.Add(canvas, 0, 1);

            var pagesPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Ui.Back, Margin = Padding.Empty };
            var tabs = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Ui.Back, Margin = Padding.Empty, WrapContents = true };
            pageChips.AutoSize = true;
            pageChips.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pageChips.BackColor = Ui.Back;
            pageChips.Margin = Padding.Empty;
            pageChips.WrapContents = true;
            pagesPanel.Controls.Add(tabs);
            pagesPanel.Controls.Add(pageChips);
            right.Controls.Add(pagesPanel, 0, 2);
            pagesPanel.SizeChanged += delegate { };
            right.SizeChanged += delegate
            {
                int w = Math.Max(300, right.ClientSize.Width - right.Padding.Horizontal);
                tabs.MaximumSize = new Size(w, 0);
                pageChips.MaximumSize = new Size(w, 0);
            };
            BuildGroupTabs(tabs);

            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Ui.Back, Margin = Padding.Empty };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.ForeColor = Ui.Muted;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            lcdStatus.Dock = DockStyle.Fill;
            lcdStatus.ForeColor = Ui.Muted;
            lcdStatus.TextAlign = ContentAlignment.MiddleRight;
            footer.Controls.Add(statusLabel, 0, 0);
            footer.Controls.Add(lcdStatus, 1, 0);
            right.Controls.Add(footer, 0, 3);

            host.Resize += delegate { FitAll(); };
            ShowSection("Editor");
            SyncPreviewButtons();
            UpdateDeviceBadge();
        }

        // ------------------------------------------------------------------
        // Editor: modo "adicionar"
        // ------------------------------------------------------------------
        private void BuildAddPanel(FlowLayoutPanel s)
        {
            Title(s, "Adicionar à tela");
            Hint(s, "Clique num item para colocar na tela, ou arraste até a prévia. Para editar, clique no item na prévia.");

            string[] cats = Categories;
            string[] catLabels = { "Hora", "Sistema", "PC", "Rede", "Áudio", "Formas", "Ícones/GIF" };
            var grid = new TableLayoutPanel { ColumnCount = 4, RowCount = 2, Height = 76, Margin = new Padding(0, 4, 0, 8), BackColor = Color.Transparent };
            for (int c = 0; c < 4; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            for (int i = 0; i < cats.Length; i++)
            {
                string cat = cats[i];
                var b = new Button { Text = catLabels[i], Dock = DockStyle.Fill, Margin = new Padding(0, 0, 4, 4), Tag = cat };
                StyleButton(b, false);
                b.Click += delegate { currentCategory = cat; FillPalette(); };
                grid.Controls.Add(b, i % 4, i / 4);
                categoryButtons.Add(b);
            }
            s.Controls.Add(grid);

            widgetPalette.Height = 380;
            StyleList(widgetPalette);
            widgetPalette.DrawMode = DrawMode.OwnerDrawFixed;
            widgetPalette.ItemHeight = 44;
            widgetPalette.DrawItem += DrawPaletteItemWithThumb;
            widgetPalette.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                int index = widgetPalette.IndexFromPoint(e.Location);
                if (index != hoverPaletteIndex) { hoverPaletteIndex = index; widgetPalette.Invalidate(); }
                if (e.Button == MouseButtons.Left && paletteDragIndex >= 0 && Math.Abs(e.Y - paletteDragStart.Y) + Math.Abs(e.X - paletteDragStart.X) > 6)
                {
                    WidgetDef def = widgetPalette.Items[paletteDragIndex] as WidgetDef;
                    paletteDragIndex = -1;
                    if (def != null) widgetPalette.DoDragDrop(def.Id, DragDropEffects.Copy);
                }
            };
            widgetPalette.MouseLeave += delegate { hoverPaletteIndex = -1; widgetPalette.Invalidate(); };
            widgetPalette.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                paletteDragIndex = widgetPalette.IndexFromPoint(e.Location);
                paletteDragStart = e.Location;
            };
            widgetPalette.MouseUp += delegate(object sender, MouseEventArgs e)
            {
                int index = widgetPalette.IndexFromPoint(e.Location);
                if (index >= 0 && index == paletteDragIndex)
                {
                    widgetPalette.SelectedIndex = index;
                    AddPaletteSelection();
                }
                paletteDragIndex = -1;
            };
            Add(s, widgetPalette);

            var importButton = MakeButton("Colocar imagem ou GIF do computador...", false);
            importButton.Click += delegate { ImportImageWidget(); };
            Add(s, importButton);

            Title(s, "Página");
            var copyPage = MakeButton("Copiar página...", false);
            copyPage.Click += delegate { ShowCopyPageMenu(copyPage); };
            var clearPage = MakeButton("Apagar página", false);
            clearPage.Click += delegate
            {
                if (MessageBox.Show(this, "Apagar todos os itens da página " + PageName(EditorPage()) + "?\n(Ctrl+Z desfaz)", "LCDControl Studio", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    ClearCurrentPage();
                }
            };
            Row(s, copyPage, clearPage);
            Hint(s, "Em Modelos prontos há layouts completos.");

            // controles que continuam existindo mas ficam escondidos (usados internamente)
            editorPageSelector.Items.AddRange(PageItems);
            editorPageSelector.SelectedIndexChanged += delegate
            {
                if (updatingEditorPageSelector || editorPageSelector.SelectedItem == null) return;
                OpenPage(PageFromName(editorPageSelector.SelectedItem.ToString()));
            };
            widgetList.SelectedIndexChanged += delegate { if (!updatingEditor) LoadSelectedWidgetIntoEditor(); };
            FillPalette();
        }

        private int hoverPaletteIndex = -1;
        private int paletteDragIndex = -1;
        private Point paletteDragStart;

        private void DrawPaletteItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool hover = e.Index == hoverPaletteIndex;
            using (Brush back = new SolidBrush(hover ? Ui.Border : Ui.Input))
            {
                e.Graphics.FillRectangle(back, e.Bounds);
            }
            string text = widgetPalette.Items[e.Index].ToString();
            TextRenderer.DrawText(e.Graphics, "+  " + text, widgetPalette.Font, new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), hover ? Ui.Accent : Ui.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        // ------------------------------------------------------------------
        // Editor: modo "editar item"
        // ------------------------------------------------------------------
        private void BuildEditPanel(FlowLayoutPanel s)
        {
            groupSelected = s;
            var back = MakeButton("←  Voltar (adicionar itens)", false);
            back.Click += delegate { selectedWidgetIndex = -1; LoadSelectedWidgetIntoEditor(); };
            Add(s, back);

            selectedTitle.AutoSize = false;
            selectedTitle.Height = 34;
            selectedTitle.ForeColor = Ui.Text;
            selectedTitle.Font = new Font("Segoe UI Semibold", 13F);
            selectedTitle.TextAlign = ContentAlignment.BottomLeft;
            Add(s, selectedTitle);
            Hint(s, "Arraste na prévia para mover. Puxe o quadradinho verde do canto para mudar o tamanho.");
            BuildGallery(s);

            widgetText.BackColor = Ui.Input;
            widgetText.ForeColor = Ui.Text;
            widgetText.BorderStyle = BorderStyle.FixedSingle;
            widgetText.Font = new Font("Segoe UI", 10.5F);
            widgetText.TextChanged += delegate { EditSelected(w => w.Text = widgetText.Text, true); };
            fieldText = Field(s, "Texto", widgetText);
            sensorBox.SelectedIndexChanged += delegate { if (sensorBox.SelectedItem != null && !sensorBox.SelectedItem.ToString().StartsWith("(")) EditSelected(w => w.Text = sensorBox.SelectedItem.ToString(), false); };
            fieldSensor = Field(s, "Sensor do MSI Afterburner", Combo(sensorBox));
            var pickImage = MakeButton("Trocar imagem...", false);
            pickImage.Click += delegate { PickImageForSelected(); };
            fieldImageButton = pickImage;
            Add(s, pickImage);

            widgetStyle.SelectedIndexChanged += delegate { if (widgetStyle.SelectedIndex >= 0) EditSelected(w => w.Style = widgetStyle.SelectedIndex, false); };
            fieldStyle = Field(s, "Estilo", Combo(widgetStyle));
            fieldStyleLabel = (Label)fieldStyle.Controls[0];

            widgetFont.Items.AddRange(FontItems);
            widgetFont.SelectedIndexChanged += delegate { EditSelected(w => w.FontFace = widgetFont.SelectedIndex, false); };
            Combo(widgetFont);
            ConfigureNumber(widgetScale, 1, 6, 1);
            widgetScale.ValueChanged += delegate { EditSelected(w => w.Scale = (int)widgetScale.Value, false); };
            rowFont = Field(s, "Tamanho do texto (1 = normal, 2 = dobro...)", widgetScale);

            widgetAlign.Items.AddRange(AlignItems);
            widgetAlign.SelectedIndexChanged += delegate { EditSelected(w => w.Align = widgetAlign.SelectedIndex, false); };
            widgetAnim.Items.AddRange(AnimItems);
            widgetAnim.SelectedIndexChanged += delegate { EditSelected(w => w.Anim = widgetAnim.SelectedIndex, false); };
            rowAlignAnim = LabeledRow(s, new[] { "Alinhamento", "Animação" }, Combo(widgetAlign), Combo(widgetAnim));

            widgetInk.Items.AddRange(InkItems);
            widgetInk.SelectedIndexChanged += delegate { EditSelected(w => w.Ink = widgetInk.SelectedIndex, false); };
            ConfigureNumber(widgetThickness, 1, 8, 1);
            widgetThickness.ValueChanged += delegate { EditSelected(w => w.Thickness = (int)widgetThickness.Value, false); };
            rowInkThickness = LabeledRow(s, new[] { "Cor", "Espessura" }, Combo(widgetInk), widgetThickness);
            ((TableLayoutPanel)rowInkThickness).ColumnStyles[0].Width = 72;
            ((TableLayoutPanel)rowInkThickness).ColumnStyles[1].Width = 28;

            widgetFill.Text = "Preenchido";
            StyleCheck(widgetFill);
            widgetFill.CheckedChanged += delegate { EditSelected(w => w.Fill = widgetFill.Checked, false); };
            fieldFill = widgetFill;
            Add(s, widgetFill);

            var dup = MakeButton("Duplicar", false); dup.Click += delegate { DuplicateSelected(); };
            var del = MakeButton("Excluir", false); del.Click += delegate { RemoveSelectedWidget(); };
            del.ForeColor = Color.FromArgb(255, 140, 130);
            Row(s, dup, del);

            advancedToggle = MakeButton("Mais opções  ▾", false);
            advancedToggle.FlatAppearance.BorderSize = 0;
            advancedToggle.BackColor = Ui.Panel2;
            advancedToggle.ForeColor = Ui.Muted;
            advancedToggle.TextAlign = ContentAlignment.MiddleLeft;
            Add(s, advancedToggle);

            var adv = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Ui.Panel2, Margin = Padding.Empty, Visible = false };
            advancedPanel = adv;
            s.Controls.Add(adv);
            advancedToggle.Click += delegate
            {
                adv.Visible = !adv.Visible;
                advancedToggle.Text = adv.Visible ? "Menos opções  ▴" : "Mais opções  ▾";
                FitAll();
            };

            ConfigureNumber(widgetX, -320, 319, 5);
            ConfigureNumber(widgetY, -240, 239, 14);
            ConfigureNumber(widgetWidth, 1, 320, 80);
            ConfigureNumber(widgetHeight, 1, 240, 7);
            widgetX.ValueChanged += delegate { EditSelected(w => w.X = (int)widgetX.Value, false); };
            widgetY.ValueChanged += delegate { EditSelected(w => w.Y = (int)widgetY.Value, false); };
            widgetWidth.ValueChanged += delegate { EditSelected(w => w.Width = (int)widgetWidth.Value, false); };
            widgetHeight.ValueChanged += delegate { EditSelected(w => w.Height = (int)widgetHeight.Value, false); };
            LabeledRow(adv, new[] { "X", "Y", "Largura", "Altura" }, widgetX, widgetY, widgetWidth, widgetHeight);

            widgetRotation.Items.AddRange(new object[] { "0", "90", "180", "270" });
            widgetRotation.SelectedIndexChanged += delegate { EditSelected(w => w.Rotation = RotationValue(), false); };
            widgetSize.Items.AddRange(new object[] { "—", "Pequeno", "Médio", "Grande", "Largura toda", "Alto", "Tela inteira" });
            widgetSize.SelectedIndex = 0;
            widgetSize.SelectedIndexChanged += delegate { ApplySizePresetToSelected(); };
            LabeledRow(adv, new[] { "Girar (graus)", "Tamanho rápido" }, Combo(widgetRotation), Combo(widgetSize));

            widgetFontSize.Minimum = 0;
            widgetFontSize.Maximum = 64;
            widgetFontSize.DecimalPlaces = 1;
            widgetFontSize.Increment = 0.5M;
            StyleNumber(widgetFontSize);
            widgetFontSize.ValueChanged += delegate { EditSelected(w => w.FontSize = (float)widgetFontSize.Value, false); };
            Field(adv, "Tamanho fino da fonte do Windows (0 = automático)", widgetFontSize);

            var front = MakeButton("Trazer para frente", false); front.Click += delegate { MoveSelectedLayer(999); };
            var backLayer = MakeButton("Enviar para trás", false); backLayer.Click += delegate { MoveSelectedLayer(-999); };
            Row(adv, front, backLayer);

            snapToGrid.Text = "Encaixar de 2 em 2 pixels ao arrastar";
            snapToGrid.Checked = false;
            StyleCheck(snapToGrid);
            Add(adv, snapToGrid);
            Hint(adv, "Atalhos (clique na prévia antes): setas movem, Shift+setas 5px, Ctrl+setas mudam o tamanho, Delete exclui, Ctrl+D duplica, Ctrl+C/Ctrl+V copiam, Ctrl+Z desfaz, PageUp/PageDown trocam de página.");
        }

        private void ShowEditorMode(bool editing)
        {
            if (addPanel == null) return;
            if (editPanel.Visible == editing && addPanel.Visible == !editing) return;
            addPanel.Visible = !editing;
            editPanel.Visible = editing;
            FitAll();
        }

        // ------------------------------------------------------------------
        // Modelos
        // ------------------------------------------------------------------
        private void BuildTemplatesSection(FlowLayoutPanel s)
        {
            Title(s, "Modelos prontos");
            Hint(s, "O modelo substitui a página aberta na prévia. Ctrl+Z desfaz.");
            templateList.Height = 330;
            StyleList(templateList);
            templateList.ItemHeight = 26;
            templateList.DrawMode = DrawMode.OwnerDrawFixed;
            templateList.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (Brush b = new SolidBrush(sel ? Ui.AccentDark : Ui.Input)) e.Graphics.FillRectangle(b, e.Bounds);
                TextRenderer.DrawText(e.Graphics, templateList.Items[e.Index].ToString(), templateList.Font, new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height), sel ? Color.White : Ui.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            };
            foreach (LayoutTemplate template in Templates) templateList.Items.Add(template);
            templateList.SelectedIndexChanged += delegate
            {
                LayoutTemplate t = templateList.SelectedItem as LayoutTemplate;
                templateInfo.Text = t == null ? "" : Lang.T(t.Description);
            };
            templateList.DoubleClick += delegate { ApplySelectedTemplate(); };
            Add(s, templateList);
            templateInfo.AutoSize = false;
            templateInfo.Height = 40;
            templateInfo.ForeColor = Ui.Muted;
            Add(s, templateInfo);
            var apply = MakeButton("Aplicar na página aberta", true);
            apply.Height = 38;
            apply.Click += delegate { ApplySelectedTemplate(); };
            Add(s, apply);
            if (templateList.Items.Count > 0) templateList.SelectedIndex = 0;

            Title(s, "Compartilhar");
            var export = MakeButton("Exportar página...", false);
            export.Click += delegate { ExportPage(); };
            var import = MakeButton("Importar página...", false);
            import.Click += delegate { ImportPage(); };
            Row(s, export, import);

            var reset = MakeButton("Restaurar páginas originais do app", false);
            reset.Click += delegate
            {
                if (MessageBox.Show(this, "Recriar as páginas originais (Dashboard, System, Meters e Player)?\nAs páginas Custom não são alteradas.", "LCDControl Studio", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    RestoreDefaultPresetPages();
                }
            };
            Add(s, reset);
        }

        // ------------------------------------------------------------------
        // Configurações (tela, G19, áudio, notificações, botões)
        // ------------------------------------------------------------------
        private void BuildConfigSection(FlowLayoutPanel s)
        {
            languageBox.Items.AddRange(new object[] { "Português (Brasil)", "English" });
            languageBox.SelectedIndex = Lang.English ? 1 : 0;
            languageBox.SelectedIndexChanged += delegate
            {
                bool wantEnglish = languageBox.SelectedIndex == 1;
                if (wantEnglish == Lang.English) return;
                languageChoice = wantEnglish ? "en" : "pt";
                SaveSettingsNow();
                string question = wantEnglish ? "The language changes after restarting the app. Restart now?" : "O idioma muda depois de reiniciar o app. Reiniciar agora?";
                if (MessageBox.Show(this, question, "LCDControl Studio", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    RestartApp();
                }
            };
            Field(s, "Idioma / Language", Combo(languageBox));

            Title(s, "Aparência");
            themeBox.Items.AddRange(Palette.Names);
            themeBox.SelectedIndex = 0;
            themeBox.SelectedIndexChanged += delegate { theme = (Theme)Math.Max(0, themeBox.SelectedIndex); ClearImageCaches(); ForcePreview(); MarkProfileDirty(); };
            Field(s, "Tema de cores", Combo(themeBox));
            invertBox.Text = "Inverter o LCD do G510 (fundo aceso)";
            StyleCheck(invertBox);
            invertBox.CheckedChanged += delegate { invertMono = invertBox.Checked; lastLcdSend = DateTime.MinValue; MarkProfileDirty(); ForcePreview(); };
            Add(s, invertBox);
            g19ModeBox.Items.AddRange(G19ModeItems);
            g19ModeBox.SelectedIndex = 0;
            g19ModeBox.SelectedIndexChanged += delegate { g19Mode = Math.Max(0, g19ModeBox.SelectedIndex); ForcePreview(); MarkProfileDirty(); };
            Field(s, "Tela do G19", Combo(g19ModeBox));
            var copyG19 = MakeButton(Lang.T("Copiar esta página do G510 para a tela do G19"), false);
            copyG19.Width = 300;
            copyG19.Click += delegate { CopyPageToG19(); };
            Add(s, copyG19);
            Hint(s, "No modo \"Tela inteira\", ligue a prévia do G19 e edite os 320x240 inteiros. Os itens do G19 não aparecem no G510.");
            autoRotateBox.Items.AddRange(new object[] { "Não", "10 s", "20 s", "30 s", "1 min", "2 min" });
            autoRotateBox.SelectedIndex = 0;
            autoRotateBox.SelectedIndexChanged += delegate
            {
                int[] secs = { 0, 10, 20, 30, 60, 120 };
                autoRotateSeconds = secs[Math.Max(0, autoRotateBox.SelectedIndex)];
                lastAutoRotate = DateTime.UtcNow;
                MarkProfileDirty();
            };

            scrollSpeedBox.Items.AddRange(new object[] { "Bem devagar", "Devagar", "Normal", "Rápido" });
            scrollSpeedBox.SelectedIndex = 1;
            scrollSpeedBox.SelectedIndexChanged += delegate
            {
                float[] speeds = { 4f, 6f, 10f, 16f };
                scrollSpeed = speeds[Math.Max(0, scrollSpeedBox.SelectedIndex)];
                MarkProfileDirty();
            };
            Field(s, "Velocidade do texto rolando", Combo(scrollSpeedBox));

            Title(s, "Visualizer de áudio");
            AddSlider(s, "Sensibilidade", visGainBar, 25, 400, 100, delegate { visualizerGain = visGainBar.Value / 100f; });
            AddSlider(s, "Velocidade de queda", visFallBar, 20, 500, 160, delegate { visualizerFall = visFallBar.Value / 100f; });
            showPeaksBox.Text = "Mostrar picos";
            showPeaksBox.Checked = true;
            StyleCheck(showPeaksBox);
            showPeaksBox.CheckedChanged += delegate { showPeaks = showPeaksBox.Checked; MarkProfileDirty(); };
            Add(s, showPeaksBox);

            Title(s, "Notificações do Windows");
            notifyEnabledBox.Text = "Mostrar notificações no LCD";
            notifyEnabledBox.Checked = true;
            StyleCheck(notifyEnabledBox);
            notifyEnabledBox.CheckedChanged += delegate { notificationsEnabled = notifyEnabledBox.Checked; MarkProfileDirty(); };
            Add(s, notifyEnabledBox);
            notifySecondsBox.Items.AddRange(new object[] { "4 segundos", "6 segundos", "8 segundos", "10 segundos", "15 segundos" });
            notifySecondsBox.SelectedIndex = 1;
            notifySecondsBox.SelectedIndexChanged += delegate
            {
                int[] secs = { 4, 6, 8, 10, 15 };
                notificationSeconds = secs[Math.Max(0, notifySecondsBox.SelectedIndex)];
                MarkProfileDirty();
            };
            Field(s, "Tempo na tela", Combo(notifySecondsBox));
            var test = MakeButton("Testar notificação", false);
            test.Click += delegate { TestNotifications(); };
            Add(s, test);
            Hint(s, "Com o \"Não incomodar\" do Windows ligado, as notificações não aparecem.");

            Title(s, "Botões do teclado");
            Hint(s, "G510/G15: os 4 botões embaixo do LCD. G19: setas ◄ ► trocam de página e ▲ ▼ OK Cancelar fazem as ações 1 a 4.");
            string[] defaults = { "Dashboard", "System", "Meters", "Custom" };
            string[] labels = { "Botão 1  (G19: ▲)", "Botão 2  (G19: ▼)", "Botão 3  (G19: OK)", "Botão 4  (G19: Cancelar)" };
            for (int i = 0; i < buttonActions.Length; i++)
            {
                buttonActions[i] = new ComboBox();
                buttonActions[i].Items.AddRange(ActionItems);
                buttonActions[i].FormattingEnabled = true;
                buttonActions[i].Format += delegate(object sender, ListControlConvertEventArgs e)
                {
                    string label;
                    if (e.ListItem != null && ActionLabels.TryGetValue(e.ListItem.ToString(), out label)) e.Value = Lang.T(label);
                };
                buttonActions[i].SelectedItem = defaults[i];
                buttonActions[i].SelectedIndexChanged += delegate { MarkProfileDirty(); };
                Field(s, labels[i], Combo(buttonActions[i]));
            }

            Title(s, "Sistema");
            startWithWindows.Text = "Abrir junto com o Windows";
            StyleCheck(startWithWindows);
            startWithWindows.Checked = IsStartupEnabled();
            startWithWindows.CheckedChanged += delegate { if (!updatingStartup) SetStartupEnabled(startWithWindows.Checked); };
            Add(s, startWithWindows);
            lcdFps.Items.AddRange(new object[] { "60", "50", "40", "30", "20", "15" });
            lcdFps.SelectedIndex = 0;
            lcdFps.SelectedIndexChanged += delegate { MarkProfileDirty(); };
            previewFps.Items.AddRange(new object[] { "60", "30", "20" });
            previewFps.SelectedIndex = 0;
            previewFps.SelectedIndexChanged += delegate { MarkProfileDirty(); };
            LabeledRow(s, new[] { "Quadros/s no teclado", "Quadros/s na prévia" }, Combo(lcdFps), Combo(previewFps));
            var connect = MakeButton("Reconectar LCD", false);
            connect.Click += delegate { sendToLcd.Checked = true; ConnectLcd(); };
            var disconnect = MakeButton("Desconectar", false);
            disconnect.Click += delegate { DisconnectLcd(); };
            Row(s, connect, disconnect);
            Hint(s, "O LCD precisa do Logitech Gaming Software aberto.");

            // estilos antigos das barras (ainda usados pelos itens com estilo "Padrão")
            visualStyle.Items.AddRange(BarStyleItems.Skip(1).ToArray());
            visualStyle.SelectedIndex = 0;
            barMode.Items.AddRange(new object[] { "4", "3", "5", "1" });
            barMode.SelectedIndex = 0;
            pageSelector.Items.AddRange(PageItems);
        }

        private void BuildLedSection(FlowLayoutPanel s)
        {
            Title(s, "LED do teclado");
            Hint(s, "A luz do teclado acompanha a música.");
            ledEnabled.Text = "Ligar";
            ledEnabled.Checked = true;
            StyleCheck(ledEnabled);
            ledEnabled.CheckedChanged += delegate { MarkProfileDirty(); UpdateLedPreview(); if (!ledEnabled.Checked) keyboardLed.Off(); };
            Add(s, ledEnabled);
            ledMode.Items.AddRange(LedEffectEngine.ModeItems);
            ledMode.SelectedIndex = 0;
            ledMode.SelectedIndexChanged += delegate { ledEffects.Reset(); MarkProfileDirty(); };
            Field(s, "Efeito", Combo(ledMode));
            ledColorPreset.Items.AddRange(new object[] { "Blue", "Cyan", "Purple", "White", "Red", "Green", "Orange" });
            ledColorPreset.FormattingEnabled = true;
            ledColorPreset.Format += delegate(object sender, ListControlConvertEventArgs e)
            {
                string[] en = { "Blue", "Cyan", "Purple", "White", "Red", "Green", "Orange" };
                string[] pt = { "Azul", "Ciano", "Roxo", "Branco", "Vermelho", "Verde", "Laranja" };
                int i = Array.IndexOf(en, e.ListItem as string);
                if (i >= 0 && !Lang.English) e.Value = pt[i];
            };
            ledColorPreset.SelectedIndex = 0;
            ledColorPreset.SelectedIndexChanged += delegate { ApplyLedPresetColor(); MarkProfileDirty(); };
            StyleButton(ledColorButton, false);
            ledColorButton.Text = "Outra cor...";
            ledColorButton.Click += delegate { PickLedColor(); };
            LabeledRow(s, new[] { "Cor", "" }, Combo(ledColorPreset), ledColorButton);
            ledPreview.Height = 26;
            ledPreview.BackColor = ledBaseColor;
            Add(s, ledPreview);
            AddSlider(s, "Sensibilidade", ledSensitivity, 20, 500, 150, null);
            AddSlider(s, "Suavidade", ledSmooth, 5, 95, 35, null);
            AddSlider(s, "Graves", ledBassGain, 50, 500, 280, null);
            AddSlider(s, "Médios", ledMidGain, 50, 500, 140, null);
            AddSlider(s, "Agudos", ledTrebleGain, 50, 500, 170, null);
            AddSlider(s, "Tempo sem som até parar (décimos de s)", ledIdleTime, 0, 100, 20, null);
            AddSlider(s, "Brilho parado (%)", ledIdleBrightness, 0, 100, 100, null);
            foreach (TrackBar bar in new[] { ledSensitivity, ledSmooth, ledBassGain, ledMidGain, ledTrebleGain, ledIdleTime })
            {
                bar.Scroll += delegate { ledEffects.Reset(); };
            }
            ledBandsLabel.ForeColor = Ui.Muted;
            ledBandsLabel.Height = 22;
            Add(s, ledBandsLabel);
            var connectLed = MakeButton("Reconectar LED", false);
            connectLed.Click += delegate { ConnectLed(); };
            var off = MakeButton("Apagar LEDs", false);
            off.Click += delegate { ledEnabled.Checked = false; keyboardLed.Off(); UpdateLedPreview(); };
            Row(s, connectLed, off);
            ledStatus.ForeColor = Ui.Muted;
            ledStatus.Height = 34;
            Add(s, ledStatus);
        }

        // ------------------------------------------------------------------
        // Helpers visuais
        // ------------------------------------------------------------------
        private FlowLayoutPanel MakeStack()
        {
            var stack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Ui.Panel2,
                Padding = new Padding(18, 10, 12, 18)
            };
            return stack;
        }

        private void FitAll()
        {
            foreach (Control section in sections.Values)
            {
                FlowLayoutPanel stack = section as FlowLayoutPanel;
                if (stack != null) FitStack(stack);
                foreach (Control child in section.Controls)
                {
                    FlowLayoutPanel inner = child as FlowLayoutPanel;
                    if (inner != null) FitStack(inner);
                }
            }
        }

        private void FitStack(FlowLayoutPanel stack)
        {
            int width = Math.Max(200, stack.ClientSize.Width - stack.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2);
            stack.SuspendLayout();
            foreach (Control c in stack.Controls)
            {
                if (c == gallery) { gallery.MaximumSize = new Size(width + 6, 0); continue; }
                c.Width = width;
                FlowLayoutPanel inner = c as FlowLayoutPanel;
                if (inner != null && inner != gallery)
                {
                    foreach (Control ic in inner.Controls) ic.Width = width;
                }
            }
            stack.ResumeLayout();
        }

        private void Title(Control s, string text)
        {
            var label = new Label { Text = Lang.T(text), ForeColor = Ui.Text, Font = new Font("Segoe UI Semibold", 12F), AutoSize = false, Height = 36, TextAlign = ContentAlignment.BottomLeft, Margin = new Padding(0, 6, 0, 4) };
            s.Controls.Add(label);
        }

        private void Hint(Control s, string text)
        {
            text = Lang.T(text);
            var label = new Label { Text = text, ForeColor = Ui.Muted, AutoSize = false, Margin = new Padding(0, 0, 0, 10), Width = 300 };
            s.Controls.Add(label);
            Action fit = delegate
            {
                int h = TextRenderer.MeasureText(text, label.Font, new Size(Math.Max(100, label.Width), 1000), TextFormatFlags.WordBreak).Height + 2;
                if (label.Height != h) label.Height = h;
            };
            fit();
            label.SizeChanged += delegate { fit(); };
        }

        private void Add(Control s, Control control)
        {
            control.Margin = new Padding(0, 0, 0, 8);
            if (control.Height < 24) control.Height = 26;
            s.Controls.Add(control);
        }

        private Control Field(Control s, string label, Control control)
        {
            var panel = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, Height = 54, Margin = new Padding(0, 0, 0, 6), BackColor = Color.Transparent };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 21));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var l = new Label { Text = Lang.T(label), ForeColor = Ui.Muted, Dock = DockStyle.Fill, AutoEllipsis = true, Margin = Padding.Empty };
            control.Dock = DockStyle.Fill;
            control.Margin = Padding.Empty;
            panel.Controls.Add(l, 0, 0);
            panel.Controls.Add(control, 0, 1);
            s.Controls.Add(panel);
            return panel;
        }

        private Control Row(Control s, params Control[] controls)
        {
            var row = new TableLayoutPanel { ColumnCount = controls.Length, RowCount = 1, Height = 38, Margin = new Padding(0, 0, 0, 6), BackColor = Color.Transparent };
            for (int i = 0; i < controls.Length; i++)
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / controls.Length));
                controls[i].Dock = DockStyle.Fill;
                controls[i].Margin = new Padding(0, 0, i == controls.Length - 1 ? 0 : 6, 0);
                row.Controls.Add(controls[i], i, 0);
            }
            s.Controls.Add(row);
            return row;
        }

        private Control LabeledRow(Control s, string[] labels, params Control[] controls)
        {
            var row = new TableLayoutPanel { ColumnCount = controls.Length, RowCount = 2, Height = 54, Margin = new Padding(0, 0, 0, 6), BackColor = Color.Transparent };
            row.RowStyles.Add(new RowStyle(SizeType.Absolute, 21));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int i = 0; i < controls.Length; i++)
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / controls.Length));
                var l = new Label { Text = Lang.T(labels[i]), ForeColor = Ui.Muted, Dock = DockStyle.Fill, AutoEllipsis = true, Margin = Padding.Empty };
                controls[i].Dock = DockStyle.Fill;
                controls[i].Margin = new Padding(0, 0, i == controls.Length - 1 ? 0 : 6, 0);
                row.Controls.Add(l, i, 0);
                row.Controls.Add(controls[i], i, 1);
            }
            s.Controls.Add(row);
            return row;
        }

        private void AddSlider(Control s, string label, TrackBar slider, int min, int max, int value, Action onChange)
        {
            slider.Minimum = min;
            slider.Maximum = max;
            slider.Value = Math.Max(min, Math.Min(max, value));
            slider.TickStyle = TickStyle.None;
            slider.BackColor = Ui.Panel2;
            slider.SmallChange = Math.Max(1, (max - min) / 50);
            slider.LargeChange = Math.Max(1, (max - min) / 10);
            Control field = Field(s, label, slider);
            field.Height = 58;
            slider.ValueChanged += delegate
            {
                if (onChange != null) onChange();
                MarkProfileDirty();
            };
        }

        private ComboBox Combo(ComboBox combo)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;
            combo.BackColor = Ui.Input;
            combo.ForeColor = Ui.Text;
            combo.IntegralHeight = false;
            combo.MaxDropDownItems = 18;
            combo.Font = new Font("Segoe UI", 9.75F);
            // a caixa "Flat" deixa um resto da seta antiga ao mudar de largura: redesenha tudo
            combo.SizeChanged += delegate { combo.Invalidate(); if (combo.Parent != null) combo.Parent.Invalidate(true); };
            return combo;
        }

        private void StyleList(ListBox list)
        {
            list.BackColor = Ui.Input;
            list.ForeColor = Ui.Text;
            list.BorderStyle = BorderStyle.None;
            list.IntegralHeight = false;
            list.Font = new Font("Segoe UI", 10F);
        }

        private void StyleNumber(NumericUpDown number)
        {
            number.BackColor = Ui.Input;
            number.ForeColor = Ui.Text;
            number.BorderStyle = BorderStyle.FixedSingle;
        }

        private void StyleCheck(CheckBox check)
        {
            check.ForeColor = Ui.Text;
            check.AutoSize = true;
            check.FlatStyle = FlatStyle.Flat;
            check.Cursor = Cursors.Hand;
        }

        private Button MakeButton(string text, bool primary)
        {
            var b = new Button { Text = text, Height = 34 };
            StyleButton(b, primary);
            return b;
        }

        private void StyleButton(Button b, bool primary)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.BackColor = primary ? Ui.AccentDark : Ui.Input;
            b.ForeColor = primary ? Color.White : Ui.Text;
            b.FlatAppearance.BorderColor = primary ? Ui.Accent : Ui.Border;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(46, 124, 76) : Ui.Border;
            if (b.Height < 28) b.Height = 32;
        }

        private void ConfigureNumber(NumericUpDown input, int min, int max, int value)
        {
            input.Minimum = min;
            input.Maximum = max;
            input.Value = Math.Max(min, Math.Min(max, value));
            input.Height = 26;
            StyleNumber(input);
        }

        private void ShowSection(string name)
        {
            foreach (KeyValuePair<string, Control> pair in sections)
            {
                pair.Value.Visible = pair.Key == name;
            }
            FitAll();
            foreach (Button b in navButtons)
            {
                bool active = (string)b.Tag == name;
                b.BackColor = active ? Ui.Panel2 : Ui.Panel;
                b.ForeColor = active ? Ui.Accent : Ui.Muted;
                b.Font = new Font("Segoe UI", 10.5F, active ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        private void SyncPreviewButtons()
        {
            StyleButton(previewMonoButton, !previewG19);
            StyleButton(previewG19Button, previewG19);
            canvas.Invalidate();
        }

        private void SyncCategoryButtons()
        {
            foreach (Button b in categoryButtons) StyleButton(b, (string)b.Tag == currentCategory);
        }

        private void UpdateDeviceBadge()
        {
            if (deviceBadge == null) return;
            string text;
            Color color;
            if (Program.PreviewOnly) { text = "Modo de teste (sem teclado)"; color = Ui.Warn; }
            else if (connectedMono && connectedColor) { text = "●  G510 + G19 conectados"; color = Ui.Accent; }
            else if (connectedMono) { text = "●  Teclado G510 / G15 conectado"; color = Ui.Accent; }
            else if (connectedColor) { text = "●  Teclado G19 conectado"; color = Ui.Accent; }
            else if (lcd.IsInitialized) { text = "●  Procurando o teclado..."; color = Ui.Warn; }
            else { text = "●  Teclado desconectado"; color = Ui.Muted; }
            deviceBadge.Text = Lang.T(text);
            deviceBadge.ForeColor = color;
            deviceBadge.BackColor = Blend(Ui.Panel, color, 0.12f);
        }

        private void Flash(string message)
        {
            flashLabel.Text = "✓ " + Lang.T(message);
            flashUntil = DateTime.UtcNow.AddSeconds(3);
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 3100 };
            t.Tick += delegate
            {
                t.Stop();
                t.Dispose();
                if (DateTime.UtcNow >= flashUntil) flashLabel.Text = "";
            };
            t.Start();
        }

        private void ForcePreview()
        {
            lastPreviewUpdate = DateTime.MinValue;
            lastLcdSend = DateTime.MinValue;
        }

        private void TestNotifications()
        {
            if (!notificationsEnabled)
            {
                notifyEnabledBox.Checked = true;
            }
            notificationTestUntil = DateTime.UtcNow.AddSeconds(10);
            notificationTestArrived = false;
            lastAcceptedNotification = "";
            toastWatcher.Reset();
            ShowNotification("Teste do LCD", "Se esta mensagem aparecer no teclado, as notificações do Windows estão funcionando.");
            Flash("Notificação enviada... olhe o teclado");
            System.Windows.Forms.Timer check = new System.Windows.Forms.Timer { Interval = 4500 };
            check.Tick += delegate
            {
                check.Stop();
                check.Dispose();
                if (notificationTestArrived)
                {
                    Flash("Funcionou! As notificações do Windows chegam ao teclado");
                }
                else
                {
                    Flash("O Windows não entregou a notificação (veja o modo Não incomodar). Mostrando um teste direto no LCD.");
                    lastAcceptedNotification = "";
                    notificationTestUntil = DateTime.UtcNow.AddSeconds(5);
                    ShowLcdNotification("Teste do LCD", "Teste direto: o LCD mostra as notificações assim, com o texto comprido rolando.");
                }
            };
            check.Start();
        }


        private void SyncPageChips()
        {
            if (page != LcdPage.Notification && page != lastChipPage) RebuildPageChips();
        }

        // ------------------------------------------------------------------
        // Prévia: desenho, seleção, arrastar, redimensionar
        // ------------------------------------------------------------------
        private bool canvasDragging;
        private bool canvasResizing;
        private Point canvasDragOffset;
        private Rectangle lastFrameDest;
        private DateTime lastChipSync = DateTime.MinValue;
        private LcdPage lastChipPage = (LcdPage)(-1);

        private void SetPreviewFrame(Bitmap frame)
        {
            Bitmap old = previewFrame;
            previewFrame = frame;
            if (old != null) old.Dispose();
            canvas.Invalidate();
            if (page != lastChipPage)
            {
                SyncPageChips();
                SyncCategoryButtons();
            }
        }

        private void CanvasPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(canvas.BackColor);
            if (previewFrame == null) return;

            Size src = previewFrame.Size;
            int availW = canvas.Width - 60, availH = canvas.Height - 70;
            float scale = Math.Min(availW / (float)src.Width, availH / (float)src.Height);
            if (scale >= 2) scale = (float)Math.Floor(scale);
            scale = Math.Max(0.5f, scale);
            int w = (int)(src.Width * scale), h = (int)(src.Height * scale);
            Rectangle dest = new Rectangle((canvas.Width - w) / 2, (canvas.Height - h) / 2 - 10, w, h);
            lastFrameDest = dest;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bezel = Rectangle.Inflate(dest, 16, 16);
            using (GraphicsPath path = RoundedRect(bezel, 14))
            using (LinearGradientBrush brush = new LinearGradientBrush(bezel, Color.FromArgb(46, 52, 60), Color.FromArgb(22, 26, 31), 90f))
            using (Pen border = new Pen(Color.FromArgb(72, 82, 94)))
            {
                g.FillPath(brush, path);
                g.DrawPath(border, path);
            }
            g.SmoothingMode = SmoothingMode.None;

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(previewFrame, dest);

            float px = dest.Width / (float)src.Width;
            if (gridBox.Checked && !previewG19 && px >= 5)
            {
                using (Pen grid = new Pen(Color.FromArgb(30, 0, 0, 0)))
                {
                    for (int x = 1; x < src.Width; x++) g.DrawLine(grid, dest.X + x * px, dest.Y, dest.X + x * px, dest.Bottom);
                    for (int y = 1; y < src.Height; y++) g.DrawLine(grid, dest.X, dest.Y + y * px, dest.Right, dest.Y + y * px);
                }
            }

            LayoutWidget selected = SelectedWidget();
            if (selected != null && selected.Page == page && selected.G19 == EditingG19Full())
            {
                RectangleF r = LogicalToScreen(WidgetBounds(selected));
                using (Pen dash = new Pen(Ui.Accent, 1) { DashStyle = DashStyle.Dash })
                {
                    g.DrawRectangle(dash, r.X - 1, r.Y - 1, r.Width + 1, r.Height + 1);
                }
                using (Brush hb = new SolidBrush(Ui.Accent))
                {
                    g.FillRectangle(hb, HandleRect(r));
                }
            }

            string caption;
            if (!HasPageWidgets(page) && page != LcdPage.Notification) caption = "Página vazia: adicione itens à esquerda ou escolha um Modelo pronto";
            else if (selected == null) caption = "Clique em um item para editar  •  botão direito para mais opções";
            else caption = "";
            if (!previewG19 && invertMono) caption += (caption.Length > 0 ? "   •   " : "") + "LCD invertido no teclado";
            if (caption.Length > 0)
            {
                TextRenderer.DrawText(g, string.Join("   •   ", caption.Split(new[] { "   •   " }, StringSplitOptions.None).Select(Lang.T).ToArray()), Font, new Rectangle(0, bezel.Bottom + 10, canvas.Width, 20), Ui.Muted, TextFormatFlags.HorizontalCenter);
            }
        }

        private static RectangleF HandleRect(RectangleF r)
        {
            return new RectangleF(r.Right - 4, r.Bottom - 4, 9, 9);
        }

        private RectangleF LogicalToScreen(Rectangle logical)
        {
            if (previewFrame == null || lastFrameDest.Width <= 0) return RectangleF.Empty;
            float sx = lastFrameDest.Width / (float)previewFrame.Width;
            float sy = lastFrameDest.Height / (float)previewFrame.Height;
            float lx = 1, ly = 1, ox = 0, oy = 0;
            if (previewG19)
            {
                lx = g19LayoutRect.Width / 160f;
                ly = g19LayoutRect.Height / (float)(g19Mode == G19FullMode ? G19LogicalHeight : 43);
                ox = g19LayoutRect.X;
                oy = g19LayoutRect.Y;
            }
            return new RectangleF(
                lastFrameDest.X + (ox + logical.X * lx) * sx,
                lastFrameDest.Y + (oy + logical.Y * ly) * sy,
                logical.Width * lx * sx,
                logical.Height * ly * sy);
        }

        private bool ScreenToLogical(Point point, out Point logical)
        {
            logical = Point.Empty;
            if (previewFrame == null || lastFrameDest.Width <= 0) return false;
            float sx = lastFrameDest.Width / (float)previewFrame.Width;
            float sy = lastFrameDest.Height / (float)previewFrame.Height;
            float ix = (point.X - lastFrameDest.X) / sx;
            float iy = (point.Y - lastFrameDest.Y) / sy;
            if (previewG19)
            {
                ix = (ix - g19LayoutRect.X) / (g19LayoutRect.Width / 160f);
                iy = (iy - g19LayoutRect.Y) / (g19LayoutRect.Height / (float)(g19Mode == G19FullMode ? G19LogicalHeight : 43));
            }
            logical = new Point((int)Math.Floor(ix), (int)Math.Floor(iy));
            return true;
        }

        private void CanvasMouseDown(object sender, MouseEventArgs e)
        {
            canvas.Focus();
            Point p;
            if (!ScreenToLogical(e.Location, out p)) return;

            LayoutWidget current = SelectedWidget();
            if (e.Button == MouseButtons.Left && current != null && current.Page == page && HandleRect(LogicalToScreen(WidgetBounds(current))).Contains(e.Location))
            {
                PushUndo();
                canvasResizing = true;
                return;
            }

            int hit = HitTestWidget(p);
            selectedWidgetIndex = hit;
            SyncEditorPageToCurrent();
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            if (hit >= 0 && sections["Editor"].Visible == false) ShowSection("Editor");

            if (e.Button == MouseButtons.Right)
            {
                ShowCanvasMenu(e.Location, hit >= 0);
                return;
            }
            if (hit >= 0 && e.Button == MouseButtons.Left)
            {
                PushUndo();
                Rectangle b = WidgetBounds(customWidgets[hit]);
                canvasDragOffset = new Point(p.X - b.X, p.Y - b.Y);
                canvasDragging = true;
            }
            canvas.Invalidate();
        }

        private void ShowCanvasMenu(Point location, bool onItem)
        {
            ContextMenuStrip menu = new ContextMenuStrip { ShowImageMargin = false, Font = new Font("Segoe UI", 10F) };
            if (onItem)
            {
                menu.Items.Add(Lang.T("Duplicar   (Ctrl+D)"), null, delegate { DuplicateSelected(); });
                menu.Items.Add(Lang.T("Copiar   (Ctrl+C)"), null, delegate { LayoutWidget w = SelectedWidget(); if (w != null) { clipboardWidget = w.Clone(); Flash("Item copiado"); } });
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(Lang.T("Trazer para frente"), null, delegate { MoveSelectedLayer(999); });
                menu.Items.Add(Lang.T("Enviar para trás"), null, delegate { MoveSelectedLayer(-999); });
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(Lang.T("Excluir   (Delete)"), null, delegate { RemoveSelectedWidget(); });
            }
            ToolStripItem paste = menu.Items.Add(Lang.T("Colar   (Ctrl+V)"), null, delegate { PasteWidget(); });
            paste.Enabled = clipboardWidget != null;
            menu.Items.Add(Lang.T("Desfazer   (Ctrl+Z)"), null, delegate { Undo(); });
            menu.Show(canvas, location);
        }

        private void CanvasMouseMove(object sender, MouseEventArgs e)
        {
            LayoutWidget widget = SelectedWidget();
            Point p;
            bool inside = ScreenToLogical(e.Location, out p);
            if (!canvasDragging && !canvasResizing)
            {
                if (widget != null && widget.Page == page && HandleRect(LogicalToScreen(WidgetBounds(widget))).Contains(e.Location)) canvas.Cursor = Cursors.SizeNWSE;
                else if (inside && HitTestWidget(p) >= 0) canvas.Cursor = Cursors.SizeAll;
                else canvas.Cursor = Cursors.Default;
                return;
            }
            if (widget == null || !inside) return;

            if (canvasResizing)
            {
                widget.Width = Math.Max(1, Math.Min(320, p.X - widget.X + 1));
                widget.Height = Math.Max(1, Math.Min(240, p.Y - widget.Y + 1));
                if (widget.Type == "Square" || widget.Type == "Relogio analogico" || widget.Type.EndsWith("gauge") || widget.Type == "Espectro radial")
                {
                    int s = Math.Max(widget.Width, widget.Height);
                    widget.Width = s;
                    widget.Height = s;
                }
            }
            else
            {
                widget.X = p.X - canvasDragOffset.X;
                widget.Y = p.Y - canvasDragOffset.Y;
                if (snapToGrid.Checked)
                {
                    widget.X = (int)Math.Round(widget.X / 2.0) * 2;
                    widget.Y = (int)Math.Round(widget.Y / 2.0) * 2;
                }
                widget.X = Math.Max(-widget.Width + 2, Math.Min(158, widget.X));
                widget.Y = Math.Max(-widget.Height + 2, Math.Min(EditorLogicalHeight() - 2, widget.Y));
            }
            LoadGeometryIntoEditor(widget);
            MarkProfileDirty();
            ForcePreview();
        }

        private void EndCanvasDrag()
        {
            if (canvasDragging || canvasResizing) RefreshWidgetList();
            canvasDragging = false;
            canvasResizing = false;
        }

        private void CanvasDragDrop(object sender, DragEventArgs e)
        {
            string type = e.Data.GetData(DataFormats.Text) as string;
            if (string.IsNullOrEmpty(type) || FindDef(type) == null) return;
            Point local = canvas.PointToClient(new Point(e.X, e.Y));
            Point p;
            if (!ScreenToLogical(local, out p)) p = new Point(40, 14);
            if (type == "Imagem/GIF")
            {
                ImportImageWidget(p);
                return;
            }
            AddWidgetAt(type, Math.Max(0, Math.Min(150, p.X)), Math.Max(0, Math.Min(EditorLogicalHeight() - 3, p.Y)));
        }

        private int HitTestWidget(Point point)
        {
            for (int i = customWidgets.Count - 1; i >= 0; i--)
            {
                if (customWidgets[i].Page != page || customWidgets[i].G19 != EditingG19Full()) continue;
                Rectangle b = WidgetBounds(customWidgets[i]);
                b.Inflate(b.Width < 4 ? 2 : 0, b.Height < 4 ? 2 : 0);
                if (b.Contains(point)) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------------
        // Atalhos de teclado
        // ------------------------------------------------------------------
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Control focused = ActiveControl;
            while (focused is ContainerControl && ((ContainerControl)focused).ActiveControl != null) focused = ((ContainerControl)focused).ActiveControl;
            bool typing = focused is TextBoxBase || focused is NumericUpDown || (focused != null && focused.Parent is NumericUpDown) || focused is ComboBox || focused is ListBox || focused is TrackBar;
            Keys key = keyData & Keys.KeyCode;
            bool ctrl = (keyData & Keys.Control) != 0;
            bool shift = (keyData & Keys.Shift) != 0;

            if (ctrl && key == Keys.S) { UpdateLcdNow(); return true; }
            if (ctrl && key == Keys.Z && !(focused is TextBoxBase)) { Undo(); return true; }
            if (ctrl && key == Keys.Y && !(focused is TextBoxBase)) { Redo(); return true; }
            if (!typing)
            {
                if (key == Keys.Escape && SelectedWidget() != null) { selectedWidgetIndex = -1; LoadSelectedWidgetIntoEditor(); return true; }
                if (key == Keys.PageDown) { StepPage(1); return true; }
                if (key == Keys.PageUp) { StepPage(-1); return true; }
                LayoutWidget widget = SelectedWidget();
                if (widget != null)
                {
                    int step = shift ? 5 : 1;
                    int dx = key == Keys.Left ? -step : key == Keys.Right ? step : 0;
                    int dy = key == Keys.Up ? -step : key == Keys.Down ? step : 0;
                    if (dx != 0 || dy != 0)
                    {
                        PushUndoThrottled();
                        if (ctrl)
                        {
                            widget.Width = Math.Max(1, widget.Width + dx);
                            widget.Height = Math.Max(1, widget.Height + dy);
                        }
                        else
                        {
                            widget.X += dx;
                            widget.Y += dy;
                        }
                        LoadGeometryIntoEditor(widget);
                        MarkProfileDirty();
                        ForcePreview();
                        return true;
                    }
                    if (key == Keys.Delete) { RemoveSelectedWidget(); return true; }
                    if (ctrl && key == Keys.D) { DuplicateSelected(); return true; }
                    if (ctrl && key == Keys.C) { clipboardWidget = widget.Clone(); Flash("Item copiado"); return true; }
                }
                if (ctrl && key == Keys.V && clipboardWidget != null) { PasteWidget(); return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
