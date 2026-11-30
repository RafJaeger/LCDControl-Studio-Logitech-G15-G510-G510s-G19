using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace LCDControlStudio
{
    /// <summary>Um item (cartão) numa página. Posição e tamanho em células da grade da página.</summary>
    public sealed class ArxTile
    {
        public int id;
        public string type = "clock";
        public int x, y, w = 1, h = 1;
        public string title = "";
        public string color = "";     // vazio = cor de destaque do tema
        public string style = "";     // visual do item (depende do tipo)
        public string src = "";       // métrica / sensor do Afterburner
        public string action = "";    // ação do atalho
        public string text = "";      // texto livre / segundo valor
        public int size = 100;        // tamanho do texto em %

        public ArxTile Clone()
        {
            return (ArxTile)MemberwiseClone();
        }
    }

    public sealed class ArxPage
    {
        public string name = "Página";
        public string theme = "";       // vazio = tema geral
        public int cols = 4, rows = 3;
        public List<ArxTile> tiles = new List<ArxTile>();
    }

    public sealed class ArxGroup
    {
        public string name = "";
        public List<ArxPage> pages = new List<ArxPage>();
    }

    public sealed class ArxSettings
    {
        public string accent = "#4f8cff";
        public string background = "#07090d";
        public string tileColor = "#121722";
        public int dataMs = 500;          // sensores
        public int spectrumFps = 15;      // visualizador de áudio
        public bool startMinimized;
        public bool clock24 = true;
        public bool showSeconds = true;
        public string language = "pt";
        public string theme = "crt";
        public bool enabled = true;
        public bool followKeyboard = true;
        public string device = "auto";      // "auto", "tablet" ou "phone": como a página se adapta ao aparelho   // cores do Arx acompanham a cor do teclado
    }

    public sealed class ArxProfile
    {
        public int version = 1;
        public int nextId = 1;
        public List<ArxGroup> groups = new List<ArxGroup>();
        public ArxSettings settings = new ArxSettings();

        public static string PathOnDisk
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "arx-perfil.json"); }
        }

        public static ArxProfile Load()
        {
            try
            {
                if (File.Exists(PathOnDisk))
                {
                    ArxProfile p = Json().Deserialize<ArxProfile>(File.ReadAllText(PathOnDisk, Encoding.UTF8));
                    if (p != null && p.groups != null && p.groups.Count > 0)
                    {
                        p.Fix();
                        return p;
                    }
                }
            }
            catch
            {
                try { File.Copy(PathOnDisk, PathOnDisk + ".com-erro", true); } catch { }
            }
            return LoadDefault();
        }

        /// <summary>Arquivo com as telas padrão do Arx (vai junto com o programa).</summary>
        public static string DefaultPathOnDisk
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ArxDefaultProfile.json"); }
        }

        /// <summary>Telas padrão: as do ArxDefaultProfile.json; se o arquivo não existir, as que vêm no código.</summary>
        public static ArxProfile LoadDefault()
        {
            try
            {
                if (File.Exists(DefaultPathOnDisk))
                {
                    ArxProfile p = Json().Deserialize<ArxProfile>(File.ReadAllText(DefaultPathOnDisk, Encoding.UTF8));
                    if (p != null && p.groups != null && p.groups.Count > 0)
                    {
                        p.Fix();
                        p.settings.language = Lang.English ? "en" : "pt";   // idioma de quem está usando
                        return p;
                    }
                }
            }
            catch
            {
            }
            return ArxDefaults.Create();
        }

        public void Save()
        {
            string tmp = PathOnDisk + ".tmp";
            File.WriteAllText(tmp, Json().Serialize(this), new UTF8Encoding(false));
            if (File.Exists(PathOnDisk)) File.Replace(tmp, PathOnDisk, null);
            else File.Move(tmp, PathOnDisk);
        }

        public static JavaScriptSerializer Json()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        }

        public void Fix()
        {
            if (settings == null) settings = new ArxSettings();
            while (groups.Count < 4) groups.Add(new ArxGroup { name = "Botão " + (groups.Count + 1) });
            int max = 0;
            foreach (ArxTile t in AllTiles()) max = Math.Max(max, t.id);
            nextId = Math.Max(nextId, max + 1);
            foreach (ArxGroup g in groups)
            {
                if (g.pages == null) g.pages = new List<ArxPage>();
                foreach (ArxPage p in g.pages)
                {
                    if (p.tiles == null) p.tiles = new List<ArxTile>();
                    p.cols = Math.Max(1, Math.Min(12, p.cols));
                    p.rows = Math.Max(1, Math.Min(12, p.rows));
                    foreach (ArxTile t in p.tiles)
                    {
                        if (t.id <= 0) t.id = nextId++;
                        // visualizadores que saíram: fogo -> areia, estrelas/fogos de artifício -> túnel
                        if (t.type == "spectrum" && (t.style == "fire" || t.style == "sand")) t.style = "xpbars";
                        if (t.type == "spectrum" && t.style == "rain") t.style = "swirl";
                        if (t.type == "spectrum" && (t.style == "stars" || t.style == "fireworks")) t.style = "tunnel";
                        ClampTile(p, t);
                    }
                }
            }
        }

        public static void ClampTile(ArxPage p, ArxTile t)
        {
            t.w = Math.Max(1, Math.Min(p.cols, t.w));
            t.h = Math.Max(1, Math.Min(p.rows, t.h));
            t.x = Math.Max(0, Math.Min(p.cols - t.w, t.x));
            t.y = Math.Max(0, Math.Min(p.rows - t.h, t.y));
            t.size = Math.Max(40, Math.Min(300, t.size <= 0 ? 100 : t.size));
        }

        public IEnumerable<ArxTile> AllTiles()
        {
            return groups.Where(g => g != null && g.pages != null).SelectMany(g => g.pages).Where(p => p != null && p.tiles != null).SelectMany(p => p.tiles);
        }

        public ArxTile FindTile(int id)
        {
            return AllTiles().FirstOrDefault(t => t.id == id);
        }

        /// <summary>Procura um espaço livre na página para um item w x h. Retorna false se não couber.</summary>
        public static bool FindFreeSpot(ArxPage p, int w, int h, out int fx, out int fy, ArxTile ignore = null)
        {
            for (int y = 0; y + h <= p.rows; y++)
            {
                for (int x = 0; x + w <= p.cols; x++)
                {
                    bool free = true;
                    foreach (ArxTile t in p.tiles)
                    {
                        if (t == ignore) continue;
                        if (x < t.x + t.w && x + w > t.x && y < t.y + t.h && y + h > t.y) { free = false; break; }
                    }
                    if (free) { fx = x; fy = y; return true; }
                }
            }
            fx = 0; fy = 0;
            return false;
        }
    }
}
