using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace LCDControlStudio
{
    /// <summary>
    /// Coisas do Windows usadas pelos widgets e botoes: volume mestre, teclas de midia,
    /// musica tocando, uso do disco e tempo ligado. Tudo com cache para nao pesar o timer.
    /// </summary>
    internal static class SystemExtras
    {
        public const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        public const byte VK_MEDIA_PREV_TRACK = 0xB1;
        public const byte VK_MEDIA_PLAY_PAUSE = 0xB3;

        private static readonly object sync = new object();
        private static float cachedVolume = -1;
        private static bool cachedMute;
        private static DateTime lastVolumeRead = DateTime.MinValue;
        private static int volumePending;

        private static string nowPlaying = "";
        private static DateTime lastNowPlaying = DateTime.MinValue;
        private static int nowPlayingPending;

        private static float diskPercent = -1;
        private static string diskLabel = "C:";
        private static DateTime lastDisk = DateTime.MinValue;

        public static void SendMediaKey(byte key)
        {
            try
            {
                keybd_event(key, 0, 0, UIntPtr.Zero);
                keybd_event(key, 0, 2, UIntPtr.Zero);
            }
            catch
            {
            }
        }

        /// <summary>Volume mestre 0..1 (ou -1 se indisponivel). Atualiza em segundo plano.</summary>
        public static float Volume
        {
            get
            {
                RefreshVolumeAsync();
                return cachedVolume;
            }
        }

        public static bool Muted
        {
            get
            {
                RefreshVolumeAsync();
                return cachedMute;
            }
        }

        private static void RefreshVolumeAsync()
        {
            if ((DateTime.UtcNow - lastVolumeRead).TotalMilliseconds < 200) return;
            if (Interlocked.CompareExchange(ref volumePending, 1, 0) != 0) return;
            lastVolumeRead = DateTime.UtcNow;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    WithEndpoint(delegate(IAudioEndpointVolume endpoint)
                    {
                        float level;
                        bool mute;
                        if (endpoint.GetMasterVolumeLevelScalar(out level) == 0) cachedVolume = level;
                        if (endpoint.GetMute(out mute) == 0) cachedMute = mute;
                    });
                }
                finally
                {
                    Interlocked.Exchange(ref volumePending, 0);
                }
            });
        }

        public static void ChangeVolume(float delta)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                WithEndpoint(delegate(IAudioEndpointVolume endpoint)
                {
                    float level;
                    if (endpoint.GetMasterVolumeLevelScalar(out level) != 0) return;
                    level = Math.Max(0f, Math.Min(1f, level + delta));
                    Guid empty = Guid.Empty;
                    endpoint.SetMasterVolumeLevelScalar(level, ref empty);
                    cachedVolume = level;
                    if (delta > 0)
                    {
                        endpoint.SetMute(false, ref empty);
                        cachedMute = false;
                    }
                });
            });
        }

        public static void ToggleMute()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                WithEndpoint(delegate(IAudioEndpointVolume endpoint)
                {
                    bool mute;
                    if (endpoint.GetMute(out mute) != 0) return;
                    Guid empty = Guid.Empty;
                    endpoint.SetMute(!mute, ref empty);
                    cachedMute = !mute;
                });
            });
        }

        private static void WithEndpoint(Action<IAudioEndpointVolume> action)
        {
            lock (sync)
            {
                try
                {
                    IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                    IMMDevice device;
                    if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null) return;
                    Guid iid = typeof(IAudioEndpointVolume).GUID;
                    object result;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out result) != 0 || result == null) return;
                    action((IAudioEndpointVolume)result);
                }
                catch
                {
                }
            }
        }

        /// <summary>"Artista - Musica" do Spotify, foobar2000, AIMP, Winamp, VLC, MusicBee ou YouTube.</summary>
        public static string NowPlaying
        {
            get
            {
                if ((DateTime.UtcNow - lastNowPlaying).TotalSeconds >= 2 && Interlocked.CompareExchange(ref nowPlayingPending, 1, 0) == 0)
                {
                    lastNowPlaying = DateTime.UtcNow;
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try { nowPlaying = ReadNowPlaying(); }
                        catch { }
                        finally { Interlocked.Exchange(ref nowPlayingPending, 0); }
                    });
                }
                return nowPlaying;
            }
        }

        private static string ReadNowPlaying()
        {
            // 1) Controles de mídia do Windows: pega YouTube Music, Spotify etc. mesmo em aba de fundo.
            bool playing;
            string session = MediaSessionReader.TryRead(out playing);
            if (!string.IsNullOrEmpty(session) && playing) return session;

            // 2) Título das janelas dos players e navegadores (método antigo).
            string[] players = { "Spotify", "foobar2000", "AIMP", "winamp", "vlc", "MusicBee", "Deezer", "TIDAL", "AppleMusic" };
            foreach (string name in players)
            {
                foreach (Process process in SafeProcesses(name))
                {
                    string title = SafeTitle(process);
                    string clean = CleanPlayerTitle(name, title);
                    if (!string.IsNullOrEmpty(clean)) return clean;
                }
            }

            foreach (string browser in new[] { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi" })
            {
                foreach (Process process in SafeProcesses(browser))
                {
                    string title = SafeTitle(process);
                    int yt = title.IndexOf(" - YouTube Music", StringComparison.OrdinalIgnoreCase);
                    if (yt < 0) yt = title.IndexOf(" - YouTube", StringComparison.OrdinalIgnoreCase);
                    if (yt > 0)
                    {
                        string song = title.Substring(0, yt).Trim();
                        if (song.StartsWith("(")) song = song.Substring(song.IndexOf(')') + 1).Trim();
                        return song;
                    }
                }
            }
            // 3) Sessão pausada: mostra com um sinal de pausa.
            if (!string.IsNullOrEmpty(session)) return "II " + session;
            return "";
        }

        private static string CleanPlayerTitle(string player, string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return "";
            string t = title.Trim();
            string lower = t.ToLowerInvariant();
            if (lower == "spotify" || lower == "spotify premium" || lower == "spotify free" || lower.StartsWith("aimp") || lower == "musicbee" || lower == "deezer") return "";
            if (player == "foobar2000")
            {
                int i = t.IndexOf("[foobar2000", StringComparison.OrdinalIgnoreCase);
                if (i < 0) i = t.IndexOf("foobar2000", StringComparison.OrdinalIgnoreCase);
                if (i == 0) return "";
                if (i > 0) t = t.Substring(0, i).Trim();
            }
            if (player == "vlc")
            {
                int i = t.IndexOf(" - VLC", StringComparison.OrdinalIgnoreCase);
                if (i < 0) return "";
                t = Path.GetFileNameWithoutExtension(t.Substring(0, i).Trim());
            }
            if (player == "winamp")
            {
                int i = t.IndexOf(" - Winamp", StringComparison.OrdinalIgnoreCase);
                if (i > 0) t = t.Substring(0, i).Trim();
                int dot = t.IndexOf(". ");
                if (dot > 0 && dot < 5) t = t.Substring(dot + 2);
            }
            return t;
        }

        private static Process[] SafeProcesses(string name)
        {
            try { return Process.GetProcessesByName(name); }
            catch { return new Process[0]; }
        }

        private static string SafeTitle(Process process)
        {
            try { return process.MainWindowTitle ?? ""; }
            catch { return ""; }
        }

        public static float DiskPercent(out string label)
        {
            if ((DateTime.UtcNow - lastDisk).TotalSeconds >= 10)
            {
                lastDisk = DateTime.UtcNow;
                try
                {
                    string root = Path.GetPathRoot(Environment.SystemDirectory);
                    DriveInfo drive = new DriveInfo(root);
                    diskLabel = root.TrimEnd('\\');
                    diskPercent = drive.TotalSize <= 0 ? -1 : (float)((drive.TotalSize - drive.TotalFreeSpace) * 100.0 / drive.TotalSize);
                }
                catch
                {
                    diskPercent = -1;
                }
            }
            label = diskLabel;
            return diskPercent;
        }

        public static TimeSpan Uptime
        {
            get
            {
                try { return TimeSpan.FromMilliseconds(GetTickCount64()); }
                catch { return TimeSpan.FromMilliseconds(Environment.TickCount & int.MaxValue); }
            }
        }

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint period);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint period);

        /// <summary>Deixa os timers do Windows com precisão de 1 ms (necessário para 60 quadros por segundo).</summary>
        public static void HighResolutionTimer(bool enable)
        {
            try { if (enable) timeBeginPeriod(1); else timeEndPeriod(1); }
            catch { }
        }
    }

    [ComImport]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint channelCount);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid eventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid eventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }
}
