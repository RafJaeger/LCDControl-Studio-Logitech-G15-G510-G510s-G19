using System;
using System.Collections.Generic;
using System.Linq;

namespace LCDControlStudio
{
    /// <summary>Tipos de item que dá para colocar numa página.</summary>
    internal sealed class ArxTileKind
    {
        public string Type;
        public string Name;
        public string Category;
        public string Description;
        public int W = 1, H = 1;
        public string[] Styles = new string[0];      // pares: id, nome
        public bool UsesSource;
        public bool UsesAction;
        public bool UsesText;
        public string DefaultSource = "";
        public string DefaultTitle = "";
        public string TextHint = "";
    }

    internal static class ArxCatalog
    {
        /// <summary>Temas da página do Arx: id, nome.</summary>
        public static readonly string[] Themes =
        {
            "hud", "HUD gamer (ciano e laranja)",
            "hifi", "Hi-Fi (metal escovado, VFD, ponteiros)",
            "crt", "CRT verde (monitor antigo)",
            "lcdamber", "LCD âmbar",
            "lcdgreen", "LCD verde (estilo G15)",
            "lcdblue", "LCD azul (estilo G510)",
            "neon", "Neon anos 80 (synthwave)",
            "glass", "Vidro moderno"
        };

        /// <summary>Métricas disponíveis: id, nome, unidade.</summary>
        public static readonly string[][] Metrics =
        {
            new[] { "cpu", "CPU uso", "%" },
            new[] { "cpuT", "CPU temperatura", "°C" },
            new[] { "cpuMhz", "CPU clock", "MHz" },
            new[] { "cpuW", "CPU consumo", "W" },
            new[] { "gpu", "GPU uso", "%" },
            new[] { "gpuT", "GPU temperatura", "°C" },
            new[] { "gpuMhz", "GPU clock", "MHz" },
            new[] { "memMhz", "GPU memória clock", "MHz" },
            new[] { "vram", "VRAM usada", "MB" },
            new[] { "gpuW", "GPU consumo", "W" },
            new[] { "fan", "GPU ventoinha", "%" },
            new[] { "fps", "FPS", "" },
            new[] { "ft", "Frametime", "ms" },
            new[] { "ram", "RAM uso", "%" },
            new[] { "ramUsed", "RAM usada", "GB" },
            new[] { "disk", "Disco atividade", "%" },
            new[] { "diskR", "Disco leitura", "MB/s" },
            new[] { "diskW", "Disco escrita", "MB/s" },
            new[] { "netIn", "Rede download", "KB/s" },
            new[] { "netOut", "Rede upload", "KB/s" },
            new[] { "vol", "Volume do Windows", "%" },
            new[] { "procs", "Processos", "" },
            new[] { "batt", "Bateria", "%" }
        };

        public static readonly string[] ArxActions =
        {
            "media:play", "Música: tocar / pausar",
            "media:next", "Música: próxima",
            "media:prev", "Música: anterior",
            "vol:up", "Volume +",
            "vol:down", "Volume -",
            "vol:mute", "Mudo",
            "run:", "Abrir programa, arquivo ou site...",
            "keys:", "Atalho de teclado (ex.: ctrl+shift+esc)...",
            "type:", "Digitar um texto...",
            "page:", "Ir para a página (ex.: 2.1 = botão 2, página 1)...",
            "", "Nenhuma"
        };

        public static readonly List<ArxTileKind> Kinds = new List<ArxTileKind>
        {
            new ArxTileKind { Type = "clock", Name = "Relógio", Category = "Hora", W = 2, H = 1, Description = "Hora grande com a data.",
                Styles = new[] { "digital", "Digital com data", "big", "Só a hora, bem grande", "analog", "Ponteiros", "date", "Data e dia da semana" } },
            new ArxTileKind { Type = "gauge", Name = "Medidor", Category = "Sistema e PC", UsesSource = true, UsesText = true, TextHint = "Opcional: um segundo valor embaixo do número (ex.: cpuT, gpuT, ramUsed)", DefaultSource = "cpu", Description = "Um valor do PC: CPU, GPU, RAM, temperatura...",
                Styles = new[] { "ring", "Anel", "semi", "Meio arco (velocímetro)", "needle", "Ponteiro (mostrador antigo)", "bar", "Barra", "led", "Barra de LED", "number", "Só o número" } },
            new ArxTileKind { Type = "graph", Name = "Gráfico", Category = "Sistema e PC", W = 2, UsesSource = true, DefaultSource = "cpu", Description = "Histórico de um valor nos últimos minutos.",
                Styles = new[] { "area", "Área", "line", "Linha", "bars", "Barras" } },
            new ArxTileKind { Type = "sensors", Name = "Lista de sensores", Category = "Sistema e PC", H = 2, UsesText = true, DefaultTitle = "SENSORES",
                TextHint = "Métricas separadas por vírgula. Ex.: cpu,cpuT,gpu,gpuT,ram,fps", Description = "Vários valores em lista, estilo painel do AIDA64.",
                Styles = new[] { "bars", "Com barras", "plain", "Só texto" } },
            new ArxTileKind { Type = "cores", Name = "Núcleos da CPU", Category = "Sistema e PC", W = 2, DefaultTitle = "NÚCLEOS", Description = "Uso de cada núcleo.",
                Styles = new[] { "bars", "Barras", "grid", "Quadradinhos" } },
            new ArxTileKind { Type = "net", Name = "Rede", Category = "Sistema e PC", W = 2, DefaultTitle = "REDE", Description = "Download e upload com gráfico." },
            new ArxTileKind { Type = "fps", Name = "FPS", Category = "Sistema e PC", DefaultTitle = "FPS", Description = "FPS e frametime (precisa do MSI Afterburner aberto)." },
            new ArxTileKind { Type = "info", Name = "Informações do PC", Category = "Sistema e PC", W = 2, DefaultTitle = "MEU PC", Description = "CPU, GPU, IP, tempo ligado, processos." },
            new ArxTileKind { Type = "media", Name = "Música tocando", Category = "Áudio", W = 2, Description = "Nome da música e do artista, com botões.",
                Styles = new[] { "full", "Com botões", "vinyl", "Toca-discos (vinil girando)", "compact", "Só o nome" } },
            new ArxTileKind { Type = "spectrum", Name = "Visualizador de áudio", Category = "Áudio", W = 4, H = 1, Description = "Espectro do som que está tocando no PC.",
                Styles = new[] { "bars", "Barras", "peaks", "Barras com picos", "led", "LED segmentado", "mirror", "Espelhado", "wave", "Onda", "radial", "Círculo", "dots", "Pontos", "city", "Cidade do som", "xpbars", "Barras XP", "tunnel", "Túnel (estilo Windows Media Player)", "swirl", "Redemoinho", "ocean", "Oceano", "plasma", "Plasma", "mountains", "Montanhas", "particles", "Partículas" } },
            new ArxTileKind { Type = "vu", Name = "VU estéreo", Category = "Áudio", DefaultTitle = "VU", Description = "Nível esquerdo e direito.",
                Styles = new[] { "bars", "Barras", "led", "LED", "needle", "Ponteiros (VU analógico)", "bmt", "Graves / médios / agudos" } },
            new ArxTileKind { Type = "volume", Name = "Volume", Category = "Áudio", W = 2, DefaultTitle = "VOLUME", Description = "Volume do Windows com botões - / mudo / +." },
            new ArxTileKind { Type = "button", Name = "Atalho", Category = "Atalhos", UsesAction = true, UsesText = true, TextHint = "Programa, site, teclas ou texto (depende da ação)",
                DefaultTitle = "Atalho", Description = "Botão que faz alguma coisa no PC." ,
                Styles = new[] { "solid", "Cheio", "outline", "Contorno", "glass", "Vidro" } },
            new ArxTileKind { Type = "text", Name = "Texto", Category = "Formas e texto", UsesText = true, TextHint = "O texto que aparece", Description = "Um texto livre.",
                Styles = new[] { "center", "Centralizado", "left", "À esquerda", "title", "Título" } }
        };

        public static ArxTileKind Kind(string type)
        {
            return Kinds.FirstOrDefault(k => k.Type == type) ?? Kinds[0];
        }

        public static string MetricName(string id)
        {
            if (!string.IsNullOrEmpty(id) && id.StartsWith("s:")) return id.Substring(2) + " (Afterburner)";
            string[] m = Metrics.FirstOrDefault(x => x[0] == id);
            return m == null ? id : m[1];
        }

        public static string TileLabel(ArxTile t)
        {
            ArxTileKind k = Kind(t.type);
            string extra = "";
            if (k.UsesSource) extra = " - " + MetricName(t.src);
            else if (!string.IsNullOrEmpty(t.title)) extra = " - " + t.title;
            return k.Name + extra;
        }
    }

    internal static class ArxDefaults
    {
        private static int id;

        private static ArxTile T(string type, int x, int y, int w, int h, string style = "", string src = "", string title = "", string action = "", string text = "", string color = "")
        {
            return new ArxTile { id = ++id, type = type, x = x, y = y, w = w, h = h, style = style, src = src, title = title, action = action, text = text, color = color };
        }

        public static ArxProfile Create()
        {
            id = 0;
            ArxProfile p = new ArxProfile();
            p.settings.theme = "crt";
            p.settings.language = Lang.English ? "en" : "pt";

            ArxGroup sys = new ArxGroup { name = "Sistema" };
            sys.pages.Add(new ArxPage
            {
                name = "Painel HUD", theme = "hud", cols = 4, rows = 4,
                tiles =
                {
                    T("clock", 0, 0, 2, 1, "digital"),
                    T("gauge", 2, 0, 1, 1, "ring", "cpu", "CPU", text: "cpuT"),
                    T("gauge", 3, 0, 1, 1, "ring", "gpu", "GPU", text: "gpuT"),
                    T("media", 0, 1, 2, 1, "full"),
                    T("gauge", 2, 1, 1, 1, "ring", "ram", "RAM", text: "ramUsed"),
                    T("fps", 3, 1, 1, 1),
                    T("graph", 0, 2, 2, 1, "area", "cpu", "CPU"),
                    T("net", 2, 2, 2, 1),
                    T("spectrum", 0, 3, 4, 1, "mirror")
                }
            });
            sys.pages.Add(new ArxPage
            {
                name = "LCD G510", theme = "lcdblue", cols = 4, rows = 3,
                tiles =
                {
                    T("clock", 0, 0, 2, 1, "digital"),
                    T("clock", 2, 0, 2, 1, "date"),
                    T("gauge", 0, 1, 1, 1, "number", "cpu", "CPU"),
                    T("gauge", 1, 1, 1, 1, "number", "gpu", "GPU"),
                    T("gauge", 2, 1, 1, 1, "number", "ram", "RAM"),
                    T("gauge", 3, 1, 1, 1, "number", "cpuT", "TEMP"),
                    T("spectrum", 0, 2, 4, 1, "led")
                }
            });
            sys.pages.Add(new ArxPage
            {
                name = "Info", theme = "glass", cols = 4, rows = 3,
                tiles =
                {
                    T("clock", 0, 0, 2, 2, "analog"),
                    T("info", 2, 0, 2, 2),
                    T("gauge", 0, 2, 1, 1, "number", "procs", "PROCESSOS"),
                    T("gauge", 1, 2, 1, 1, "bar", "disk", "DISCO"),
                    T("graph", 2, 2, 2, 1, "area", "netIn", "DOWNLOAD")
                }
            });
            p.groups.Add(sys);

            ArxGroup hw = new ArxGroup { name = "Hardware" };
            hw.pages.Add(new ArxPage
            {
                name = "Jogo (CRT)", theme = "crt", cols = 4, rows = 3,
                tiles =
                {
                    T("fps", 0, 0, 1, 1),
                    T("gauge", 1, 0, 1, 1, "ring", "gpu", "GPU"),
                    T("gauge", 2, 0, 1, 1, "semi", "gpuT", "GPU TEMP"),
                    T("gauge", 3, 0, 1, 1, "number", "vram", "VRAM"),
                    T("graph", 0, 1, 2, 1, "line", "fps", "FPS"),
                    T("graph", 2, 1, 2, 1, "area", "gpu", "GPU"),
                    T("sensors", 0, 2, 4, 1, "bars", title: "SENSORES", text: "cpu,cpuT,gpuMhz,memMhz,gpuW,fan")
                }
            });
            hw.pages.Add(new ArxPage
            {
                name = "CPU (LCD âmbar)", theme = "lcdamber", cols = 4, rows = 3,
                tiles =
                {
                    T("cores", 0, 0, 4, 1, "grid"),
                    T("gauge", 0, 1, 1, 1, "ring", "cpu", "CPU"),
                    T("gauge", 1, 1, 1, 1, "number", "cpuT", "TEMP"),
                    T("gauge", 2, 1, 1, 1, "number", "cpuMhz", "CLOCK"),
                    T("gauge", 3, 1, 1, 1, "led", "ram", "RAM"),
                    T("graph", 0, 2, 4, 1, "bars", "cpu", "HISTORICO")
                }
            });
            hw.pages.Add(new ArxPage
            {
                name = "Painel antigo (Hi-Fi)", theme = "hifi", cols = 4, rows = 3,
                tiles =
                {
                    T("gauge", 0, 0, 2, 2, "needle", "cpu", "CPU LOAD"),
                    T("gauge", 2, 0, 2, 2, "needle", "gpu", "GPU LOAD"),
                    T("gauge", 0, 2, 1, 1, "number", "cpuT", "CPU °C"),
                    T("gauge", 1, 2, 1, 1, "number", "gpuT", "GPU °C"),
                    T("net", 2, 2, 2, 1)
                }
            });
            p.groups.Add(hw);

            ArxGroup som = new ArxGroup { name = "Som" };
            // Baseadas nas páginas do botão 3 do teclado (Meters, Player, Visual), no tema verde
            som.pages.Add(new ArxPage { name = "Toca-discos", theme = "crt", cols = 4, rows = 3, tiles = {
                T("media", 0, 0, 4, 3, "vinyl") } });
            som.pages.Add(new ArxPage { name = "Player", theme = "crt", cols = 4, rows = 3, tiles = {
                T("media", 0, 0, 4, 1, "full"),
                T("spectrum", 0, 1, 4, 1, "wave"),
                T("vu", 0, 2, 4, 1, "needle") } });
            som.pages.Add(new ArxPage { name = "Meters", theme = "crt", cols = 4, rows = 3, tiles = {
                T("vu", 0, 0, 4, 1, "led", title: "L / R"),
                T("spectrum", 0, 1, 4, 1, "xpbars"),
                T("media", 0, 2, 4, 1, "compact") } });
            som.pages.Add(new ArxPage { name = "Meters 2", theme = "crt", cols = 4, rows = 3, tiles = {
                T("gauge", 0, 0, 2, 2, "needle", "cpu", "CPU"),
                T("gauge", 2, 0, 2, 2, "needle", "gpu", "GPU"),
                T("clock", 0, 2, 2, 1, "big"),
                T("spectrum", 2, 2, 2, 1, "ocean") } });
            som.pages.Add(new ArxPage { name = "Meters XP", theme = "crt", cols = 4, rows = 3, tiles = {
                T("media", 0, 0, 4, 1, "compact"),
                T("spectrum", 0, 1, 4, 1, "xpbars"),
                T("gauge", 0, 2, 1, 1, "number", "netIn", "DOWNLOAD"),
                T("graph", 1, 2, 2, 1, "line", "netIn", "REDE"),
                T("gauge", 3, 2, 1, 1, "number", "netOut", "UPLOAD") } });
            som.pages.Add(new ArxPage { name = "Player 2", theme = "crt", cols = 4, rows = 3, tiles = {
                T("spectrum", 0, 0, 4, 2, "mirror"),
                T("media", 0, 2, 4, 1, "full") } });
            som.pages.Add(new ArxPage { name = "Player 3", theme = "crt", cols = 4, rows = 3, tiles = {
                T("media", 0, 0, 4, 1, "full"),
                T("vu", 0, 1, 4, 1, "needle"),
                T("vu", 0, 2, 2, 1, "bmt", title: "GRAVES MÉDIOS AGUDOS"),
                T("spectrum", 2, 2, 2, 1, "peaks") } });
            som.pages.Add(new ArxPage { name = "Círculo", theme = "crt", cols = 4, rows = 3, tiles = {
                T("spectrum", 0, 0, 4, 3, "radial"),
                T("media", 0, 2, 4, 1, "compact") } });
            som.pages.Add(new ArxPage { name = "Oceano", theme = "crt", cols = 4, rows = 3, tiles = {
                T("spectrum", 0, 0, 4, 3, "ocean"),
                T("clock", 1, 0, 2, 1, "big") } });
            som.pages.Add(new ArxPage { name = "Espectro", theme = "crt", cols = 4, rows = 3, tiles = {
                T("spectrum", 0, 0, 4, 2, "bars"),
                T("media", 0, 2, 4, 1, "compact") } });
            som.pages.Add(new ArxPage { name = "Plasma", theme = "crt", cols = 4, rows = 3, tiles = {
                T("spectrum", 0, 0, 4, 3, "plasma"),
                T("clock", 1, 1, 2, 1, "digital") } });
            som.pages.Add(new ArxPage { name = "Montanhas", theme = "crt", cols = 4, rows = 3, tiles = {
                T("spectrum", 0, 0, 4, 3, "mountains"),
                T("clock", 0, 0, 2, 1, "big") } });
            som.pages.Add(new ArxPage { name = "Túnel", theme = "crt", cols = 4, rows = 3, tiles = {
                T("spectrum", 0, 0, 4, 3, "tunnel"),
                T("media", 0, 2, 4, 1, "compact") } });
            p.groups.Add(som);

            ArxGroup sc = new ArxGroup { name = "Atalhos" };
            sc.pages.Add(new ArxPage
            {
                name = "Atalhos (Hi-Fi)", theme = "hifi", cols = 4, rows = 3,
                tiles =
                {
                    T("button", 0, 0, 1, 1, "glass", title: "◀◀", action: "media:prev"),
                    T("button", 1, 0, 2, 1, "solid", title: "PLAY / PAUSE", action: "media:play"),
                    T("button", 3, 0, 1, 1, "glass", title: "▶▶", action: "media:next"),
                    T("button", 0, 1, 1, 1, "outline", title: "VOL -", action: "vol:down"),
                    T("button", 1, 1, 1, 1, "outline", title: "MUDO", action: "vol:mute"),
                    T("button", 2, 1, 1, 1, "outline", title: "VOL +", action: "vol:up"),
                    T("button", 3, 1, 1, 1, "glass", title: "GERENCIADOR", action: "keys:", text: "ctrl+shift+esc"),
                    T("button", 0, 2, 1, 1, "glass", title: "CALCULADORA", action: "run:", text: "calc.exe"),
                    T("button", 1, 2, 1, 1, "glass", title: "PRINT", action: "keys:", text: "win+shift+s"),
                    T("button", 2, 2, 1, 1, "glass", title: "YOUTUBE", action: "run:", text: "https://www.youtube.com"),
                    T("button", 3, 2, 1, 1, "glass", title: "EXPLORER", action: "keys:", text: "win+e")
                }
            });
            sc.pages.Add(new ArxPage
            {
                name = "Atalhos (Neon)", theme = "neon", cols = 3, rows = 2,
                tiles =
                {
                    T("button", 0, 0, 1, 1, "solid", title: "DISCORD", action: "run:", text: "discord:"),
                    T("button", 1, 0, 1, 1, "outline", title: "STEAM", action: "run:", text: "steam:"),
                    T("button", 2, 0, 1, 1, "glass", title: "OBS", action: "keys:", text: "ctrl+f9"),
                    T("button", 0, 1, 1, 1, "outline", title: "MUDO", action: "vol:mute"),
                    T("button", 1, 1, 1, 1, "solid", title: "PLAY / PAUSE", action: "media:play"),
                    T("button", 2, 1, 1, 1, "glass", title: "BLOQUEAR PC", action: "keys:", text: "win+l")
                }
            });
            p.groups.Add(sc);

            p.nextId = id + 1;
            p.Fix();
            return p;
        }
    }
}
