using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace LCDControlStudio
{
    /// <summary>
    /// Conversa com o app Logitech Arx Control (celular / tablet) pelo SDK do
    /// Logitech Gaming Software (LogitechGArxControl.dll). O G HUB não tem Arx.
    ///
    /// O PC manda a página (index.html) uma vez. Depois só troca o conteúdo de alguns
    /// elementos escondidos (canais): o JavaScript da página lê esses elementos e desenha tudo.
    /// Toques em elementos com id voltam como eventos (testado no iPad: o id do elemento e dos pais).
    /// </summary>
    internal sealed class ArxDriver : IDisposable
    {
        private const int EventFocusActive = 0x01;
        private const int EventFocusInactive = 0x02;
        private const int EventTapOnTag = 0x04;
        private const int EventDeviceArrival = 0x08;
        private const int EventDeviceRemoval = 0x10;

        private const string AppId = "com.lcdcontrolstudio.arx";
        private const string AppName = "LCDControl Studio";

        private readonly object nativeLock = new object();
        private readonly object channelLock = new object();
        private readonly ConcurrentQueue<string> taps = new ConcurrentQueue<string>();
        private readonly Dictionary<string, string> pending = new Dictionary<string, string>();
        private readonly Dictionary<string, string> sent = new Dictionary<string, string>();
        private readonly AutoResetEvent wake = new AutoResetEvent(false);

        private Native.ArxCallback callback;
        private IntPtr callbackContext = IntPtr.Zero;
        private Thread worker;
        private volatile bool running;
        private volatile bool initialized;
        private volatile bool pageSent;
        private volatile int deviceType;
        private volatile bool focused;
        private volatile bool resyncRequested;

        public Action<string> Log;
        public string PageHtml = "";

        public bool IsInitialized { get { return initialized; } }
        public bool DeviceConnected { get { return deviceType != 0; } }
        public bool Focused { get { return focused; } }

        /// <summary>Chamado (em outra thread) quando o aparelho conecta e a página precisa dos dados de novo.</summary>
        public event Action Resync;

        public string DeviceName
        {
            get
            {
                switch (deviceType)
                {
                    case 0: return "";
                    case 1: return "iPhone";
                    case 2: return "iPad";
                    default: return "Android";
                }
            }
        }

        public bool Initialize(out string status)
        {
            if (initialized) { status = "ligado"; return true; }
            try
            {
                if (!LocateDll())
                {
                    status = "SDK do Arx não encontrado. Instale o Logitech Gaming Software (o G HUB não tem Arx).";
                    return false;
                }

                if (callbackContext == IntPtr.Zero)
                {
                    callback = OnArxEvent;
                    callbackContext = Marshal.AllocHGlobal(IntPtr.Size * 2);
                    Marshal.WriteIntPtr(callbackContext, 0, Marshal.GetFunctionPointerForDelegate(callback));
                    Marshal.WriteIntPtr(callbackContext, IntPtr.Size, IntPtr.Zero);
                }

                bool ok;
                byte[] icon = BuildIcon();
                lock (nativeLock)
                {
                    ok = icon != null ? Native.InitWithIcon(AppId, AppName, callbackContext, icon) : Native.Init(AppId, AppName, callbackContext);
                    if (!ok && icon != null) ok = Native.Init(AppId, AppName, callbackContext);
                }
                if (!ok)
                {
                    status = "o Arx não iniciou (erro " + SafeLastError() + "). O Logitech Gaming Software está aberto?";
                    return false;
                }

                initialized = true;
                running = true;
                pageSent = false;
                worker = new Thread(WorkerLoop) { IsBackground = true, Name = "Arx" };
                worker.Start();
                wake.Set();
                status = "ligado";
                return true;
            }
            catch (DllNotFoundException) { status = "LogitechGArxControl.dll não encontrada"; }
            catch (EntryPointNotFoundException) { status = "versão do SDK do Arx incompatível"; }
            catch (BadImageFormatException) { status = "DLL do Arx com arquitetura diferente (32/64 bits)"; }
            catch (Exception ex) { status = ex.Message; }
            return false;
        }

        /// <summary>Próximo toque recebido do aparelho (id do elemento), ou null.</summary>
        public string NextTap()
        {
            string id;
            return taps.TryDequeue(out id) ? id : null;
        }

        /// <summary>Troca o conteúdo de um elemento da página. Só manda se mudou.</summary>
        public void Send(string id, string content)
        {
            if (!initialized) return;
            lock (channelLock) pending[id] = content ?? "";
            wake.Set();
        }

        /// <summary>Esquece que um canal já foi enviado, para o próximo Send mandar de novo mesmo sem mudança.</summary>
        public void Forget(string id)
        {
            lock (channelLock) sent.Remove(id);
        }

        /// <summary>Manda a página de novo (ex.: depois de mudar o layout do HTML).</summary>
        public void ResendPage()
        {
            pageSent = false;
            wake.Set();
        }

        private void WorkerLoop()
        {
            while (running)
            {
                wake.WaitOne(250);
                if (!running) break;
                try
                {
                    if (!pageSent)
                    {
                        bool ok;
                        lock (nativeLock) ok = Native.AddUTF8StringAs(PageHtml, "index.html", "text/html") && Native.SetIndex("index.html");
                        if (!ok)
                        {
                            Trace("erro ao mandar a página (" + SafeLastError() + ")");
                            Thread.Sleep(1000);
                            continue;
                        }
                        pageSent = true;
                        lock (channelLock) sent.Clear();
                        Trace("página enviada");
                        Thread.Sleep(400); // tempo para o aparelho carregar a página
                        resyncRequested = true;
                    }

                    if (resyncRequested)
                    {
                        resyncRequested = false;
                        lock (channelLock) sent.Clear();
                        Action r = Resync;
                        if (r != null) { try { r(); } catch { } }
                    }

                    List<KeyValuePair<string, string>> batch = new List<KeyValuePair<string, string>>();
                    lock (channelLock)
                    {
                        foreach (KeyValuePair<string, string> item in pending)
                        {
                            string old;
                            if (sent.TryGetValue(item.Key, out old) && string.Equals(old, item.Value, StringComparison.Ordinal)) continue;
                            batch.Add(item);
                        }
                        pending.Clear();
                    }
                    foreach (KeyValuePair<string, string> item in batch)
                    {
                        bool ok;
                        lock (nativeLock) ok = Native.SetTagContentById(item.Key, item.Value);
                        if (!ok) Trace("enviado " + item.Key + " (" + item.Value.Length + " caracteres): " + (ok ? "ok" : "FALHOU"));
                        if (ok) { lock (channelLock) sent[item.Key] = item.Value; }
                        else Trace("falha ao atualizar " + item.Key + " (" + SafeLastError() + ")");
                    }
                }
                catch (Exception ex)
                {
                    Trace(ex.Message);
                    Thread.Sleep(500);
                }
            }
        }

        private void OnArxEvent(int eventType, int eventValue, IntPtr eventArg, IntPtr context)
        {
            try
            {
                Trace("evento " + eventType + " valor " + eventValue);
                switch (eventType)
                {
                    case EventDeviceArrival:
                        deviceType = eventValue == 0 ? 99 : eventValue;
                        Trace("aparelho conectado: " + DeviceName);
                        pageSent = false;
                        wake.Set();
                        break;
                    case EventDeviceRemoval:
                        deviceType = 0;
                        focused = false;
                        Trace("aparelho desconectado");
                        break;
                    case EventFocusActive:
                        focused = true;
                        if (deviceType == 0) deviceType = 99;
                        resyncRequested = true;
                        wake.Set();
                        break;
                    case EventFocusInactive:
                        focused = false;
                        break;
                    case EventTapOnTag:
                        string id = eventArg == IntPtr.Zero ? null : Marshal.PtrToStringUni(eventArg);
                        if (!string.IsNullOrEmpty(id)) taps.Enqueue(id);
                        break;
                }
            }
            catch
            {
                // nunca deixar exceção voltar para dentro da DLL
            }
        }

        private void Trace(string line)
        {
            Action<string> l = Log;
            if (l != null) { try { l(line); } catch { } }
        }

        // Ícone do applet na lista do Arx. A DLL copia 82944 bytes = 144 x 144 pixels em RGBA (conferido na própria DLL).
        // Precisa ser opaco: o Arx ignora a transparência.
        private const int IconSize = 144;

        private static byte[] BuildIcon()
        {
            try
            {
                const int N = IconSize;
                float k = N / 128f;
                using (Bitmap bmp = new Bitmap(N, N, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                        g.ScaleTransform(k, k);
                        using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, 128, 128), Color.FromArgb(6, 40, 16), Color.FromArgb(1, 8, 3), 90f))
                            g.FillRectangle(bg, 0, 0, 128, 128);
                        Color green = Color.FromArgb(51, 255, 102);
                        using (Pen frame = new Pen(green, 6f))
                            g.DrawRectangle(frame, 18, 20, 92, 62);
                        using (SolidBrush b = new SolidBrush(green))
                        {
                            g.FillRectangle(b, 52, 86, 24, 8);
                            g.FillRectangle(b, 38, 94, 52, 6);
                            int[] hs = { 18, 34, 26, 44, 30, 40, 22 };
                            for (int i = 0; i < hs.Length; i++) g.FillRectangle(b, 28 + i * 11, 76 - hs[i], 7, hs[i]);
                        }
                        using (SolidBrush scan = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                            for (int y = 0; y < 128; y += 3) g.FillRectangle(scan, 0, y, 128, 1);
                        using (Font f = new Font("Consolas", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (SolidBrush t = new SolidBrush(green))
                            g.DrawString("LCD STUDIO", f, t, new RectangleF(0, 105, 128, 18), new StringFormat { Alignment = StringAlignment.Center });
                    }
                    BitmapData data = bmp.LockBits(new Rectangle(0, 0, N, N), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    try
                    {
                        byte[] bytes = new byte[N * N * 4];
                        for (int y = 0; y < N; y++) Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), bytes, y * N * 4, N * 4);
                        // o Windows guarda BGRA; o Arx quer RGBA
                        for (int i = 0; i < bytes.Length; i += 4)
                        {
                            byte blue = bytes[i];
                            bytes[i] = bytes[i + 2];
                            bytes[i + 2] = blue;
                            bytes[i + 3] = 255;
                        }
                        return bytes;
                    }
                    finally { bmp.UnlockBits(data); }
                }
            }
            catch { return null; }
        }

        private static bool loaded;

        private static bool LocateDll()
        {
            if (loaded) return true;
            string arch = IntPtr.Size == 8 ? "x64" : "x86";
            string[] roots =
            {
                AppDomain.CurrentDomain.BaseDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root)) continue;
                foreach (string dir in new[] { Path.Combine(root, "Logitech Gaming Software", "SDK", "Arx Control", arch), Path.Combine(root, "SDK", "Arx Control", arch) })
                {
                    string file = Path.Combine(dir, "LogitechGArxControl.dll");
                    if (File.Exists(file) && Native.LoadLibrary(file) != IntPtr.Zero)
                    {
                        loaded = true;
                        return true;
                    }
                }
            }
            return false;
        }

        private static int SafeLastError()
        {
            try { return Native.GetLastError(); } catch { return -1; }
        }

        public void Shutdown()
        {
            running = false;
            wake.Set();
            if (worker != null) { try { worker.Join(1500); } catch { } worker = null; }
            if (initialized)
            {
                initialized = false;
                lock (nativeLock) { try { Native.Shutdown(); } catch { } }
            }
            // o callbackContext continua alocado de propósito: a DLL pode chamar o callback logo depois.
            deviceType = 0;
            focused = false;
            pageSent = false;
        }

        public void Dispose() { Shutdown(); }

        private static class Native
        {
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            public delegate void ArxCallback(int eventType, int eventValue, IntPtr eventArg, IntPtr context);

            [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            public static extern IntPtr LoadLibrary(string path);

            [DllImport("LogitechGArxControl.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiArxInit", CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.U1)]
            public static extern bool Init(string identifier, string friendlyName, IntPtr callback);

            [DllImport("LogitechGArxControl.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiArxInitWithIcon", CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.U1)]
            public static extern bool InitWithIcon(string identifier, string friendlyName, IntPtr callback, byte[] iconBitmap);

            [DllImport("LogitechGArxControl.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiArxAddUTF8StringAs", CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.U1)]
            public static extern bool AddUTF8StringAs(string content, string fileName, string mimeType);

            [DllImport("LogitechGArxControl.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiArxSetIndex", CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.U1)]
            public static extern bool SetIndex(string fileName);

            [DllImport("LogitechGArxControl.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiArxSetTagContentById", CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.U1)]
            public static extern bool SetTagContentById(string tagId, string newContent);

            [DllImport("LogitechGArxControl.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiArxGetLastError")]
            public static extern int GetLastError();

            [DllImport("LogitechGArxControl.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "LogiArxShutdown")]
            public static extern void Shutdown();
        }
    }
}
