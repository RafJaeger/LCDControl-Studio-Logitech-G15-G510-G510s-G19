using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace LCDControlStudio
{
    /// <summary>
    /// Junta tudo que a página precisa num JSON pequeno. Lê os sensores numa thread própria
    /// para a janela nunca travar (o Windows às vezes demora para responder).
    /// </summary>
    internal sealed class ArxMetrics : IDisposable
    {
        private readonly SystemSampler system;
        private readonly AudioMeter audio;
        private readonly float[] spectrum = new float[AudioMeter.SpectrumBands];
        private readonly float[] smooth = new float[32];
        private readonly float[] wave = new float[96];
        private Thread thread;
        private volatile bool running;
        private volatile string json = "{}";
        private string mediaArtist = "", mediaTitle = "";
        private bool mediaPlaying;
        private DateTime lastMedia = DateTime.MinValue;
        private int mediaPending;

        public int IntervalMs = 500;

        /// <summary>Cor base do LED do teclado ("#rrggbb"), atualizada pelo LCDControl Studio.</summary>
        public static volatile string KeyboardHex = "";
        /// <summary>Cor atual do LED ("rrggbb"), que muda com a música. Vazio = LED desligado.</summary>
        public static volatile string LiveHex = "";

        // capa do álbum (data URI em JPEG pequeno) e um número que muda quando ela muda
        private volatile string artUri = "";
        private volatile int artVersion;
        private string artKey = "";
        public string ArtUri { get { return artUri; } }
        public int ArtVersion { get { return artVersion; } }

        public ArxMetrics(SystemSampler system, AudioMeter audio)
        {
            this.system = system;
            this.audio = audio;
        }
        public string Json { get { return json; } }

        public void Start()
        {
            if (running) return;
            running = true;
            PcInfo.Start();
            thread = new Thread(Loop) { IsBackground = true, Name = "Sensores", Priority = ThreadPriority.BelowNormal };
            thread.Start();
        }

        private void Loop()
        {
            while (running)
            {
                DateTime start = DateTime.UtcNow;
                try
                {
                    // o LCDControl Studio já atualiza os sensores; aqui só junta tudo
                    RefreshMedia();
                    json = Build();
                }
                catch
                {
                }
                int wait = Math.Max(100, IntervalMs - (int)(DateTime.UtcNow - start).TotalMilliseconds);
                Thread.Sleep(wait);
            }
        }

        private void RefreshMedia()
        {
            if ((DateTime.UtcNow - lastMedia).TotalMilliseconds < 1500) return;
            if (Interlocked.CompareExchange(ref mediaPending, 1, 0) != 0) return;
            lastMedia = DateTime.UtcNow;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    bool playing;
                    string song = MediaSessionReader.TryRead(out playing);
                    if (string.IsNullOrEmpty(song))
                    {
                        string fallback = SystemExtras.NowPlaying;
                        song = fallback ?? "";
                        playing = song.Length > 0 && !song.StartsWith("II ");
                        if (song.StartsWith("II ")) song = song.Substring(3);
                    }
                    int dash = song.IndexOf(" - ", StringComparison.Ordinal);
                    mediaArtist = dash > 0 ? song.Substring(0, dash) : "";
                    mediaTitle = dash > 0 ? song.Substring(dash + 3) : song;
                    mediaPlaying = playing;
                    RefreshArt();
                }
                catch { }
                finally { Interlocked.Exchange(ref mediaPending, 0); }
            });
        }

        private void RefreshArt()
        {
            string key;
            byte[] raw = MediaSessionReader.TryReadThumbnail(artKey, out key);
            if (key == null) key = "";
            if (key == artKey) return;
            artKey = key;
            string uri = "";
            if (raw != null && raw.Length > 0)
            {
                try
                {
                    using (System.IO.MemoryStream input = new System.IO.MemoryStream(raw))
                    using (System.Drawing.Image img = System.Drawing.Image.FromStream(input))
                    using (System.Drawing.Bitmap small = new System.Drawing.Bitmap(240, 240))
                    {
                        using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(small))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            // recorta no centro para ficar quadrada
                            int side = Math.Min(img.Width, img.Height);
                            g.DrawImage(img, new System.Drawing.Rectangle(0, 0, 240, 240), new System.Drawing.Rectangle((img.Width - side) / 2, (img.Height - side) / 2, side, side), System.Drawing.GraphicsUnit.Pixel);
                        }
                        using (System.IO.MemoryStream output = new System.IO.MemoryStream())
                        {
                            System.Drawing.Imaging.ImageCodecInfo jpeg = null;
                            foreach (System.Drawing.Imaging.ImageCodecInfo c in System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders()) if (c.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid) jpeg = c;
                            System.Drawing.Imaging.EncoderParameters p = new System.Drawing.Imaging.EncoderParameters(1);
                            p.Param[0] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 82L);
                            small.Save(output, jpeg, p);
                            uri = "data:image/jpeg;base64," + Convert.ToBase64String(output.ToArray());
                        }
                    }
                }
                catch { uri = ""; }
            }
            artUri = uri;
            artVersion++;
        }

        private static float Afterburner(params string[] names)
        {
            SensorReading s;
            return PcInfo.Find(out s, names) ? s.Value : float.NaN;
        }

        private string Build()
        {
            StringBuilder sb = new StringBuilder(1024);
            sb.Append('{');
            Num(sb, "cpu", system.Cpu);
            Num(sb, "cpuT", Pick(Afterburner("CPU temperature"), system.CpuTemperature));
            Num(sb, "cpuMhz", PcInfo.CpuMhz);
            Num(sb, "cpuW", Afterburner("CPU power"));
            Num(sb, "gpu", Pick(Afterburner("GPU usage", "GPU1 usage"), system.Gpu));
            Num(sb, "gpuT", Pick(Afterburner("GPU temperature", "GPU1 temperature"), system.GpuTemperature));
            Num(sb, "gpuMhz", Afterburner("Core clock", "GPU clock"));
            Num(sb, "memMhz", Afterburner("Memory clock"));
            Num(sb, "vram", Afterburner("Memory usage", "GPU memory usage", "Video memory usage"));
            Num(sb, "gpuW", Afterburner("Power", "GPU power"));
            Num(sb, "fan", Afterburner("Fan speed"));
            float fps = Afterburner("Framerate");
            if (float.IsNaN(fps) && system.DisplayFps > 0) fps = system.DisplayFps;
            Num(sb, "fps", fps);
            Num(sb, "ft", Afterburner("Frametime", "Frame time"));
            Num(sb, "ram", system.Memory);
            float used, total;
            PcInfo.RamGb(out used, out total);
            Num(sb, "ramUsed", used);
            Num(sb, "ramTotal", total);
            Num(sb, "disk", PcInfo.DiskPercent);
            Num(sb, "diskR", PcInfo.DiskReadMb);
            Num(sb, "diskW", PcInfo.DiskWriteMb);
            Num(sb, "netIn", (float)system.NetworkInKbps / 8f);
            Num(sb, "netOut", (float)system.NetworkOutKbps / 8f);
            float vol = SystemExtras.Volume;
            Num(sb, "vol", vol < 0 ? float.NaN : vol * 100f);
            Num(sb, "procs", PcInfo.ProcessCount);
            bool charging, hasBattery;
            float batt = PcInfo.BatteryPercent(out charging, out hasBattery);
            Num(sb, "batt", hasBattery ? batt : float.NaN);
            Str(sb, "mute", SystemExtras.Muted ? "1" : "");
            Str(sb, "artist", mediaArtist);
            Str(sb, "title", mediaTitle);
            Str(sb, "playing", mediaPlaying ? "1" : "");
            Str(sb, "cpuName", PcInfo.CpuName);
            Str(sb, "gpuName", PcInfo.GpuName);
            Str(sb, "ip", PcInfo.LocalIp);
            Num(sb, "up", (float)(GetTickCount64() / 1000.0));
            Str(sb, "ab", PcInfo.AfterburnerRunning ? "1" : "");
            Str(sb, "kb", KeyboardHex);

            float[] cores = system.CoreLoads;
            sb.Append("\"cores\":[");
            if (cores != null)
            {
                for (int i = 0; i < cores.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(((int)Math.Round(cores[i])).ToString(CultureInfo.InvariantCulture));
                }
            }
            sb.Append("],");

            // todos os sensores do Afterburner, para os itens que escolhem um sensor específico
            sb.Append("\"s\":{");
            bool first = true;
            foreach (string name in PcInfo.SensorNames())
            {
                SensorReading r;
                if (!PcInfo.TryGet(name, out r)) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append('"').Append(Escape(name)).Append("\":[");
                sb.Append(Fmt(r.Value)).Append(",\"").Append(Escape(r.Units)).Append("\",");
                sb.Append(Fmt(r.Min)).Append(',').Append(Fmt(r.Max)).Append(']');
            }
            sb.Append("}}");
            return sb.ToString();
        }

        private static float Pick(float a, float b)
        {
            return float.IsNaN(a) || a <= 0 ? b : a;
        }

        /// <summary>32 bandas do espectro + nível esquerdo/direito, em hexadecimal (só caracteres seguros).</summary>
        public string SpectrumHex()
        {
            if (!audio.IsCapturing) return "";
            audio.CopySpectrum(spectrum);
            StringBuilder sb = new StringBuilder(70);
            int bands = smooth.Length;
            int per = spectrum.Length / bands;
            for (int i = 0; i < bands; i++)
            {
                float v = 0;
                for (int j = 0; j < per; j++) v = Math.Max(v, spectrum[i * per + j]);
                v = Math.Max(0, Math.Min(1, v));
                smooth[i] = v > smooth[i] ? v : smooth[i] * 0.72f + v * 0.28f;
                sb.Append(((int)(smooth[i] * 255)).ToString("x2"));
            }
            sb.Append(((int)(Math.Min(1, audio.LeftPeak) * 255)).ToString("x2"));
            sb.Append(((int)(Math.Min(1, audio.RightPeak) * 255)).ToString("x2"));
            // forma de onda real (96 amostras, -1..1 -> 0..255)
            audio.CopyWaveform(wave);
            for (int i = 0; i < wave.Length; i++)
            {
                int v = (int)Math.Round((Math.Max(-1f, Math.Min(1f, wave[i])) * 0.5f + 0.5f) * 255f);
                sb.Append(v.ToString("x2"));
            }
            string live = LiveHex;
            sb.Append(string.IsNullOrEmpty(live) || live.Length != 6 ? "------" : live);
            return sb.ToString();
        }

        private static string Fmt(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return "null";
            return Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
        }

        private static void Num(StringBuilder sb, string key, float v)
        {
            sb.Append('"').Append(key).Append("\":").Append(Fmt(v)).Append(',');
        }

        private static void Str(StringBuilder sb, string key, string v)
        {
            sb.Append('"').Append(key).Append("\":\"").Append(Escape(v)).Append("\",");
        }

        public static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 32 || c == '<' || c == '>' || c == '&' || c == '\'') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        public void Dispose()
        {
            running = false;
        }
    }

    /// <summary>Ações dos atalhos.</summary>
    internal static class ArxActions
    {
        public static void Run(string action, string text)
        {
            action = action ?? "";
            text = (text ?? "").Trim();
            try
            {
                switch (action)
                {
                    case "media:play": SystemExtras.SendMediaKey(SystemExtras.VK_MEDIA_PLAY_PAUSE); return;
                    case "media:next": SystemExtras.SendMediaKey(SystemExtras.VK_MEDIA_NEXT_TRACK); return;
                    case "media:prev": SystemExtras.SendMediaKey(SystemExtras.VK_MEDIA_PREV_TRACK); return;
                    case "vol:up": SystemExtras.ChangeVolume(0.05f); return;
                    case "vol:down": SystemExtras.ChangeVolume(-0.05f); return;
                    case "vol:mute": SystemExtras.ToggleMute(); return;
                    case "run:":
                        if (text.Length > 0) Process.Start(new ProcessStartInfo(text) { UseShellExecute = true });
                        return;
                    case "keys:": SendCombo(text); return;
                    case "type:": TypeText(text); return;
                }
            }
            catch
            {
            }
        }

        private static readonly Dictionary<string, byte> Keys = new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase)
        {
            { "ctrl", 0x11 }, { "control", 0x11 }, { "shift", 0x10 }, { "alt", 0x12 }, { "win", 0x5B },
            { "esc", 0x1B }, { "enter", 0x0D }, { "tab", 0x09 }, { "space", 0x20 }, { "backspace", 0x08 }, { "del", 0x2E }, { "delete", 0x2E },
            { "up", 0x26 }, { "down", 0x28 }, { "left", 0x25 }, { "right", 0x27 }, { "home", 0x24 }, { "end", 0x23 },
            { "pgup", 0x21 }, { "pgdn", 0x22 }, { "insert", 0x2D }, { "print", 0x2C }, { "printscreen", 0x2C }, { "pause", 0x13 },
            { "f1", 0x70 }, { "f2", 0x71 }, { "f3", 0x72 }, { "f4", 0x73 }, { "f5", 0x74 }, { "f6", 0x75 }, { "f7", 0x76 }, { "f8", 0x77 },
            { "f9", 0x78 }, { "f10", 0x79 }, { "f11", 0x7A }, { "f12", 0x7B }, { "f13", 0x7C }, { "f14", 0x7D }, { "f15", 0x7E }, { "f16", 0x7F },
            { "f17", 0x80 }, { "f18", 0x81 }, { "f19", 0x82 }, { "f20", 0x83 }, { "f21", 0x84 }, { "f22", 0x85 }, { "f23", 0x86 }, { "f24", 0x87 },
            { "playpause", 0xB3 }, { "next", 0xB0 }, { "prev", 0xB1 }, { "volup", 0xAF }, { "voldown", 0xAE }, { "mute", 0xAD }
        };

        /// <summary>Ex.: "ctrl+shift+esc", "win+e", "alt+f4", "f13".</summary>
        public static void SendCombo(string combo)
        {
            List<byte> keys = new List<byte>();
            foreach (string part in combo.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string k = part.Trim();
                byte vk;
                if (Keys.TryGetValue(k, out vk)) keys.Add(vk);
                else if (k.Length == 1)
                {
                    short scan = VkKeyScan(k[0]);
                    if (scan != -1) keys.Add((byte)(scan & 0xFF));
                }
            }
            if (keys.Count == 0) return;
            foreach (byte k in keys) keybd_event(k, 0, Extended(k), UIntPtr.Zero);
            for (int i = keys.Count - 1; i >= 0; i--) keybd_event(keys[i], 0, Extended(keys[i]) | 2, UIntPtr.Zero);
        }

        private static uint Extended(byte vk)
        {
            return (vk >= 0x21 && vk <= 0x2E) || vk == 0x5B ? 1u : 0u;
        }

        private static void TypeText(string text)
        {
            foreach (char c in text)
            {
                INPUT[] inputs = new INPUT[2];
                inputs[0].type = 1; inputs[0].u.ki.wScan = c; inputs[0].u.ki.dwFlags = 4;       // KEYEVENTF_UNICODE
                inputs[1].type = 1; inputs[1].u.ki.wScan = c; inputs[1].u.ki.dwFlags = 4 | 2;   // + KEYUP
                SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT { public uint type; public InputUnion u; }

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern short VkKeyScan(char ch);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint count, INPUT[] inputs, int size);
    }
}
