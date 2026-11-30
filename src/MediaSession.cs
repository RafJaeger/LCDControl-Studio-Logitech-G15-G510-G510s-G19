using System;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;

namespace LCDControlStudio
{
    /// <summary>
    /// Lê o que está tocando pelos controles de mídia do Windows (os mesmos do painel de volume).
    /// Funciona com YouTube Music, Spotify, YouTube, players do navegador em qualquer aba, etc.
    /// </summary>
    internal static class MediaSessionReader
    {
        private static GlobalSystemMediaTransportControlsSessionManager manager;

        // Espera a operação do Windows sem precisar do SDK (lê o status direto, até 1,5 s).
        private static T Wait<T>(IAsyncOperation<T> operation)
        {
            DateTime limit = DateTime.UtcNow.AddMilliseconds(1500);
            while (operation.Status == AsyncStatus.Started)
            {
                if (DateTime.UtcNow > limit) { operation.Cancel(); return default(T); }
                Thread.Sleep(5);
            }
            return operation.Status == AsyncStatus.Completed ? operation.GetResults() : default(T);
        }

        /// <summary>Capa do álbum do que está tocando (bytes da imagem) e uma chave "título|artista".</summary>
        public static byte[] TryReadThumbnail(out string key)
        {
            return TryReadThumbnail(null, out key);
        }

        /// <summary>Igual ao de cima, mas não lê a imagem de novo se a música (título|artista) for a mesma de lastKey.</summary>
        public static byte[] TryReadThumbnail(string lastKey, out string key)
        {
            key = null;
            try
            {
                if (manager == null) manager = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                if (manager == null) return null;
                GlobalSystemMediaTransportControlsSession best = null;
                foreach (GlobalSystemMediaTransportControlsSession session in manager.GetSessions())
                {
                    GlobalSystemMediaTransportControlsSessionPlaybackInfo info = session.GetPlaybackInfo();
                    if (info != null && info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) { best = session; break; }
                }
                if (best == null) best = manager.GetCurrentSession();
                if (best == null) return null;
                GlobalSystemMediaTransportControlsSessionMediaProperties props = Wait(best.TryGetMediaPropertiesAsync());
                if (props == null) return null;
                key = (props.Title ?? "") + "|" + (props.Artist ?? "");
                if (lastKey != null && key == lastKey) return null;
                if (props.Thumbnail == null) return null;
                Windows.Storage.Streams.IRandomAccessStreamWithContentType stream = Wait(props.Thumbnail.OpenReadAsync());
                if (stream == null) return null;
                try
                {
                    ulong size = stream.Size;
                    if (size == 0 || size > 8000000) return null;
                    using (Windows.Storage.Streams.DataReader reader = new Windows.Storage.Streams.DataReader(stream.GetInputStreamAt(0)))
                    {
                        uint loaded = Wait((IAsyncOperation<uint>)reader.LoadAsync((uint)size));
                        if (loaded == 0) return null;
                        byte[] bytes = new byte[loaded];
                        reader.ReadBytes(bytes);
                        return bytes;
                    }
                }
                finally
                {
                    try { stream.Dispose(); } catch { }
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Retorna "Artista - Música" (ou null se o Windows não informar nada).</summary>
        public static string TryRead(out bool playing)
        {
            playing = false;
            try
            {
                if (manager == null)
                {
                    manager = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                }

                GlobalSystemMediaTransportControlsSession best = null;
                foreach (GlobalSystemMediaTransportControlsSession session in manager.GetSessions())
                {
                    GlobalSystemMediaTransportControlsSessionPlaybackInfo info = session.GetPlaybackInfo();
                    if (info != null && info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                    {
                        best = session;
                        playing = true;
                        break;
                    }
                }
                if (best == null) best = manager.GetCurrentSession();
                if (best == null) return null;

                GlobalSystemMediaTransportControlsSessionMediaProperties props = Wait(best.TryGetMediaPropertiesAsync());
                if (props == null) return null;
                string title = (props.Title ?? "").Trim();
                string artist = (props.Artist ?? "").Trim();
                if (title.Length == 0) return null;
                // o YouTube Music às vezes manda "Artista - Tópico"
                if (artist.EndsWith(" - Topic")) artist = artist.Substring(0, artist.Length - 8);
                return artist.Length > 0 ? artist + " - " + title : title;
            }
            catch
            {
                manager = null;
                return null;
            }
        }
    }
}
