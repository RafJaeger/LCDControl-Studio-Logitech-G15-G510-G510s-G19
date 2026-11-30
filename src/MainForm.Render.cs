using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace LCDControlStudio
{
    /// <summary>Definicao de um tipo de item da caixa de ferramentas.</summary>
    internal sealed class WidgetDef
    {
        public string Id;
        public string Label;
        public string Category;
        public int W;
        public int H;
        public WidgetDef(string id, string label, string category, int w, int h)
        {
            Id = id; Label = label; Category = category; W = w; H = h;
        }
        public override string ToString() { return Lang.T(Label); }
    }

    public sealed partial class MainForm
    {
        // ------------------------------------------------------------------
        // Catalogo de itens (os Ids antigos continuam iguais para os perfis salvos)
        // ------------------------------------------------------------------
        internal static readonly string[] Categories = { "Texto e hora", "Sistema", "PC", "Rede", "Audio", "Formas", "Icones e imagens" };

        internal static readonly WidgetDef[] Catalog =
        {
            new WidgetDef("Texto", "Texto", "Texto e hora", 60, 7),
            new WidgetDef("Hora", "Hora com segundos", "Texto e hora", 46, 7),
            new WidgetDef("Hora:min", "Hora", "Texto e hora", 30, 7),
            new WidgetDef("Hora grande", "Relógio grande", "Texto e hora", 64, 22),
            new WidgetDef("Relogio analogico", "Relógio de ponteiros", "Texto e hora", 30, 30),
            new WidgetDef("Data", "Data (29-11-2026)", "Texto e hora", 60, 7),
            new WidgetDef("Data extenso", "Data curta (dom 29 nov)", "Texto e hora", 64, 7),
            new WidgetDef("Dia da semana", "Dia da semana", "Texto e hora", 50, 7),
            new WidgetDef("Uptime", "Tempo ligado do PC", "Texto e hora", 64, 7),
            new WidgetDef("Musica tocando", "Música tocando (Spotify, YouTube...)", "Texto e hora", 150, 7),

            new WidgetDef("CPU texto", "CPU em texto (CPU 23%)", "Sistema", 40, 7),
            new WidgetDef("CPU %", "CPU só o número", "Sistema", 24, 7),
            new WidgetDef("CPU barra", "CPU barra", "Sistema", 60, 5),
            new WidgetDef("CPU cores", "CPU por núcleo", "Sistema", 60, 6),
            new WidgetDef("CPU grafico", "CPU gráfico", "Sistema", 70, 16),
            new WidgetDef("CPU gauge", "CPU medidor redondo", "Sistema", 30, 30),
            new WidgetDef("CPU temp", "CPU temperatura", "Sistema", 46, 7),
            new WidgetDef("GPU texto", "GPU em texto", "Sistema", 40, 7),
            new WidgetDef("GPU %", "GPU só o número", "Sistema", 24, 7),
            new WidgetDef("GPU barra", "GPU barra", "Sistema", 60, 5),
            new WidgetDef("GPU grafico", "GPU gráfico", "Sistema", 70, 16),
            new WidgetDef("GPU gauge", "GPU medidor redondo", "Sistema", 30, 30),
            new WidgetDef("GPU temp", "GPU temperatura", "Sistema", 46, 7),
            new WidgetDef("RAM texto", "RAM em texto", "Sistema", 40, 7),
            new WidgetDef("RAM %", "RAM só o número", "Sistema", 24, 7),
            new WidgetDef("RAM barra", "RAM barra", "Sistema", 60, 5),
            new WidgetDef("RAM grafico", "RAM gráfico", "Sistema", 70, 16),
            new WidgetDef("RAM gauge", "RAM medidor redondo", "Sistema", 30, 30),
            new WidgetDef("CPU temp barra", "CPU temperatura (barra)", "Sistema", 60, 5),
            new WidgetDef("GPU temp barra", "GPU temperatura (barra)", "Sistema", 60, 5),
            new WidgetDef("FPS texto", "FPS (MSI Afterburner)", "Sistema", 40, 7),
            new WidgetDef("FPS numero", "FPS só o número", "Sistema", 30, 14),
            new WidgetDef("Disco texto", "Disco C: em texto", "Sistema", 50, 7),
            new WidgetDef("Disco barra", "Disco C: barra", "Sistema", 60, 5),

            new WidgetDef("CPU nome", "Nome da CPU", "PC", 110, 7),
            new WidgetDef("GPU nome", "Nome da GPU", "PC", 110, 7),
            new WidgetDef("CPU clock", "Clock da CPU", "PC", 70, 7),
            new WidgetDef("GPU clock", "Clock da GPU (Afterburner)", "PC", 70, 7),
            new WidgetDef("GPU memoria clock", "Clock da memória da GPU (Afterburner)", "PC", 80, 7),
            new WidgetDef("VRAM texto", "VRAM usada (Afterburner)", "PC", 80, 7),
            new WidgetDef("VRAM barra", "VRAM usada - barra (Afterburner)", "PC", 60, 5),
            new WidgetDef("GPU ventoinha", "Ventoinha da GPU (Afterburner)", "PC", 70, 7),
            new WidgetDef("GPU ventoinha barra", "Ventoinha da GPU - barra (Afterburner)", "PC", 60, 5),
            new WidgetDef("GPU energia", "Consumo da GPU em W (Afterburner)", "PC", 60, 7),
            new WidgetDef("CPU energia", "Consumo da CPU em W (Afterburner)", "PC", 60, 7),
            new WidgetDef("Frametime", "Frametime em ms (Afterburner)", "PC", 60, 7),
            new WidgetDef("RAM GB", "RAM em GB (8.1/16 GB)", "PC", 80, 7),
            new WidgetDef("Disco atividade", "Atividade do disco %", "PC", 60, 7),
            new WidgetDef("Disco atividade barra", "Atividade do disco - barra", "PC", 60, 5),
            new WidgetDef("Disco velocidade", "Disco: leitura e escrita", "PC", 100, 7),
            new WidgetDef("Processos", "Processos abertos", "PC", 60, 7),
            new WidgetDef("Bateria", "Bateria (notebook / controle)", "PC", 60, 7),
            new WidgetDef("Bateria barra", "Bateria - barra", "PC", 40, 7),
            new WidgetDef("IP local", "IP local", "PC", 90, 7),
            new WidgetDef("Sensor MSI", "Qualquer sensor do Afterburner (texto)", "PC", 80, 7),
            new WidgetDef("Sensor MSI barra", "Qualquer sensor do Afterburner (barra)", "PC", 60, 5),
            new WidgetDef("Rede estado", "Rede ligada/parada", "Rede", 60, 7),
            new WidgetDef("Rede download", "Download", "Rede", 60, 7),
            new WidgetDef("Rede upload", "Upload", "Rede", 60, 7),
            new WidgetDef("Net in barra", "Download animado", "Rede", 48, 9),
            new WidgetDef("Rede grafico", "Rede gráfico", "Rede", 70, 16),
            new WidgetDef("Bluetooth estado", "Bluetooth", "Rede", 40, 7),

            new WidgetDef("Musica tocando", "Música tocando (Spotify, YouTube...)", "Audio", 150, 7),
            new WidgetDef("Espectro", "Espectro (barras)", "Audio", 150, 16),
            new WidgetDef("Fogo do som", "Fogo do som", "Audio", 160, 24),
            new WidgetDef("Oceano", "Oceano (ondas sobem com o grave)", "Audio", 160, 43),
            new WidgetDef("Plasma", "Plasma (líquido que acende com a música)", "Audio", 160, 43),
            new WidgetDef("Chuva digital", "Chuva digital (estilo Matrix)", "Audio", 160, 43),
            new WidgetDef("Montanhas", "Montanhas do som", "Audio", 160, 43),
            new WidgetDef("Fogos de artificio", "Fogos de artifício (explodem no grave)", "Audio", 160, 43),
            new WidgetDef("Matriz de pontos", "Matriz de pontos (equalizador)", "Audio", 120, 24),
            new WidgetDef("Estrelas", "Estrelas (acelera com o grave)", "Audio", 160, 43),
            new WidgetDef("Ondas de choque", "Ondas de choque (grave)", "Audio", 80, 36),
            new WidgetDef("Particulas", "Partículas pulando", "Audio", 150, 24),
            new WidgetDef("Graves barra", "Graves (barra)", "Audio", 60, 5),
            new WidgetDef("VU esquerdo", "VU esquerdo (barra)", "Audio", 70, 5),
            new WidgetDef("VU direito", "VU direito (barra)", "Audio", 70, 5),
            new WidgetDef("Espectro espelhado", "Espectro espelhado", "Audio", 150, 20),
            new WidgetDef("Espectro linha", "Espectro montanha", "Audio", 150, 16),
            new WidgetDef("Espectro radial", "Espectro redondo", "Audio", 40, 40),
            new WidgetDef("XP oscilloscope", "Onda do som (osciloscópio)", "Audio", 150, 14),
            new WidgetDef("Graves medios agudos", "Graves / médios / agudos", "Audio", 40, 20),
            new WidgetDef("Audio barras", "Barras clássicas", "Audio", 70, 10),
            new WidgetDef("Speaker visualizer", "Alto-falante + barras", "Audio", 70, 10),
            new WidgetDef("XP visualizer", "Visualizer XP", "Audio", 70, 10),
            new WidgetDef("XP stereo bars", "Barras estéreo XP", "Audio", 70, 9),
            new WidgetDef("VU digital", "VU digital L/R", "Audio", 150, 7),
            new WidgetDef("VU duplo", "VU duplo", "Audio", 150, 7),
            new WidgetDef("VU analogico duplo", "VU de ponteiro", "Audio", 120, 22),
            new WidgetDef("Volume barra", "Nível do som (barra)", "Audio", 60, 5),
            new WidgetDef("Volume Windows", "Volume do Windows", "Audio", 50, 7),
            new WidgetDef("Volume Windows barra", "Volume do Windows (barra)", "Audio", 60, 5),

            new WidgetDef("Moldura com titulo", "Moldura com título", "Formas", 76, 30),
            new WidgetDef("Rectangle", "Retângulo / moldura", "Formas", 40, 18),
            new WidgetDef("Retangulo arredondado", "Retângulo arredondado", "Formas", 40, 18),
            new WidgetDef("Square", "Quadrado", "Formas", 20, 20),
            new WidgetDef("Circle", "Círculo", "Formas", 20, 20),
            new WidgetDef("Triangulo", "Triângulo", "Formas", 20, 18),
            new WidgetDef("Losango", "Losango", "Formas", 20, 20),
            new WidgetDef("Estrela", "Estrela", "Formas", 21, 21),
            new WidgetDef("Coracao", "Coração", "Formas", 20, 18),
            new WidgetDef("Hexagono", "Hexágono", "Formas", 22, 20),
            new WidgetDef("Seta", "Seta", "Formas", 20, 11),
            new WidgetDef("Grade de pontos", "Grade de pontos", "Formas", 40, 20),
            new WidgetDef("Linha horizontal", "Linha horizontal", "Formas", 60, 1),
            new WidgetDef("Linha vertical", "Linha vertical", "Formas", 1, 30),
            new WidgetDef("Linha diagonal", "Linha diagonal", "Formas", 30, 20),
            new WidgetDef("Moldura dupla", "Moldura dupla", "Formas", 60, 20),
            new WidgetDef("Divisor pontilhado", "Divisor pontilhado", "Formas", 80, 1),
            new WidgetDef("Padrao xadrez", "Área pontilhada", "Formas", 30, 14),
            new WidgetDef("Barra de progresso", "Barra com moldura (CPU)", "Formas", 60, 7),

            new WidgetDef("Icone", "Ícone (nota, sino, coração...)", "Icones e imagens", 8, 8),
            new WidgetDef("Imagem/GIF", "Imagem ou GIF", "Icones e imagens", 70, 22)
        };

        internal static readonly string[] IconNames =
        {
            "CPU", "Memória", "Monitor", "Termômetro", "Alto-falante", "Nota musical", "Sino", "Wi-Fi", "Bluetooth",
            "Relógio", "Coração", "Estrela", "Raio", "Fone", "Controle", "Disco", "Casa", "Bateria", "Seta direita", "Seta esquerda",
            "Download", "Upload", "Play", "Pausa", "Fogo", "Caveira"
        };

        private static readonly string[][] IconBitmaps =
        {
            new[] { "..#..#..", ".######.", "##....##", ".#.##.#.", ".#.##.#.", "##....##", ".######.", "..#..#.." },
            new[] { "........", "########", "#.#.#.##", "#.#.#.##", "########", "#.#.#.#.", "........", "........" },
            new[] { "########", "#......#", "#......#", "#......#", "########", "...##...", "..####..", "........" },
            new[] { "...##...", "..#..#..", "..#.##..", "..#..#..", "..#.##..", ".#.##.#.", ".#.##.#.", "..####.." },
            new[] { "...#....", "..##..#.", "####.#..", "####.#.#", "####.#.#", "####.#..", "..##..#.", "...#...." },
            new[] { "....###.", "....#.##", "....#...", "....#...", "....#...", "..###...", ".####...", "..##...." },
            new[] { "...##...", "..####..", ".######.", ".######.", ".######.", "########", "........", "...##..." },
            new[] { ".######.", "#......#", "..####..", ".#....#.", "...##...", "..#..#..", "...##...", "........" },
            new[] { "...#....", "...##...", ".#.#.#..", "..###...", "..###...", ".#.#.#..", "...##...", "...#...." },
            new[] { "..####..", ".#....#.", "#..#...#", "#..#...#", "#..###.#", "#......#", ".#....#.", "..####.." },
            new[] { "........", ".##..##.", "########", "########", ".######.", "..####..", "...##...", "........" },
            new[] { "...##...", "...##...", "########", ".######.", "..####..", ".##..##.", ".#....#.", "........" },
            new[] { "....##..", "...##...", "..##....", ".######.", "....##..", "...##...", "..##....", ".#......" },
            new[] { "..####..", ".#....#.", "#......#", "#......#", "##....##", "###..###", "###..###", "........" },
            new[] { "........", ".######.", "#.####.#", "###..#.#", "#.###.##", "########", "##....##", "........" },
            new[] { "########", "#......#", "#..##..#", "#.#..#.#", "#..##..#", "#......#", "#.....##", "########" },
            new[] { "...##...", "..####..", ".######.", "########", ".#....#.", ".#.##.#.", ".#.##.#.", ".######." },
            new[] { "........", "#######.", "#.....##", "#.###.##", "#.###.##", "#.....##", "#######.", "........" },
            new[] { "....#...", "....##..", "#######.", "########", "#######.", "....##..", "....#...", "........" },
            new[] { "...#....", "..##....", ".#######", "########", ".#######", "..##....", "...#....", "........" },
            new[] { "...##...", "...##...", "...##...", "...##...", "########", ".######.", "..####..", "...##..." },
            new[] { "...##...", "..####..", ".######.", "########", "...##...", "...##...", "...##...", "...##..." },
            new[] { ".#......", ".##.....", ".###....", ".####...", ".####...", ".###....", ".##.....", ".#......" },
            new[] { "........", ".##..##.", ".##..##.", ".##..##.", ".##..##.", ".##..##.", ".##..##.", "........" },
            new[] { "...#....", "...##...", "..###...", ".####.#.", ".######.", "########", "#######.", ".#####.." },
            new[] { "..####..", ".######.", "##.##.##", "##.##.##", "########", ".######.", "..#..#..", "..####.." }
        };

        internal static readonly string[] BarStyleItems = { "Padrão", "Fina (LCDSirReal)", "Sólida", "Separada", "Pontos", "Centro", "XP fina", "XP com picos", "XP onda", "Densa", "Fio", "Linha dupla", "Pulsos", "Agulha", "Blocos", "Espelho denso" };
        internal static readonly string[] ImageModeItems = { "Original", "Preto e branco", "Pontilhado (bom para fotos)", "Invertido", "Pontilhado invertido", "Cores reais no G19" };
        internal static readonly string[] GraphStyleItems = { "Linha", "Área cheia", "Barras", "Pontos" };
        internal static readonly string[] GaugeStyleItems = { "Arco", "Meia-lua", "Anel" };
        internal static readonly string[] AlignItems = { "Esquerda", "Centro", "Direita" };
        internal static readonly string[] AnimItems = { "Nenhuma", "Rolar se não couber", "Rolar sempre", "Piscar", "Máquina de escrever", "Pulsar (G19)" };
        internal static readonly string[] InkItems = { "Normal", "Mais fraca", "Apagada (recorta)", "Destaque (G19)" };
        internal static readonly string[] FontItems =
        {
            "Pixel (padrão)", "Tiny console", "Consolas", "Dígitos de relógio", "Segoe UI", "Tahoma", "Arial", "Small Fonts", "Courier New",
            "Microsoft Sans Serif", "Verdana", "Trebuchet MS", "Calibri", "Cambria", "Georgia", "Lucida Sans Unicode", "Franklin Gothic Medium",
            "Bahnschrift", "Segoe UI Semibold", "Impact", "OCR A Extended", "Cascadia Mono", "Segoe UI Light",
            "Pixel mini 3x5", "Pixel negrito", "Pixel largo", "Pixel alto", "Pixel itálico", "Pixel vazado (tamanho 2+)", "Pixel em grade (tamanho 2+)"
        };

        internal static WidgetDef FindDef(string id)
        {
            foreach (WidgetDef def in Catalog)
            {
                if (string.Equals(def.Id, id, StringComparison.OrdinalIgnoreCase)) return def;
            }
            return null;
        }

        internal static string WidgetLabel(string id)
        {
            WidgetDef def = FindDef(id);
            return def == null ? id : def.Label;
        }

        private static bool IsTextWidget(string type)
        {
            switch (type)
            {
                case "Texto": case "Hora": case "Hora:min": case "Data": case "Data extenso": case "Dia da semana": case "Uptime":
                case "Musica tocando": case "CPU texto": case "CPU %": case "CPU temp": case "GPU texto": case "GPU %": case "GPU temp":
                case "RAM texto": case "RAM %": case "FPS texto": case "Disco texto": case "Rede estado": case "Rede download":
                case "FPS numero": case "CPU nome": case "GPU nome": case "CPU clock": case "GPU clock": case "GPU memoria clock": case "VRAM texto":
                case "GPU ventoinha": case "GPU energia": case "CPU energia": case "Frametime": case "RAM GB": case "Disco atividade":
                case "Disco velocidade": case "Processos": case "Bateria": case "IP local": case "Sensor MSI":
                case "Rede upload": case "Bluetooth estado": case "Volume Windows":
                    return true;
            }
            return false;
        }

        private static bool IsShapeWidget(string type)
        {
            WidgetDef def = FindDef(type);
            return def != null && def.Category == "Formas";
        }

        private static bool IsBarWidget(string type)
        {
            return type.Contains("barra") || type == "CPU cores" || type.StartsWith("VU") || type == "Audio barras" || type == "Speaker visualizer" || type == "VU esquerdo" || type == "VU direito"
                || type == "XP visualizer" || type == "XP stereo bars" || type == "Espectro" || type == "Espectro espelhado" || type == "Barra de progresso";
        }

        private static bool WidgetIsAudioVisual(string type)
        {
            WidgetDef def = FindDef(type);
            return def != null && def.Category == "Audio" && type != "Volume Windows";
        }

        private bool PageHasAudioVisuals(LcdPage lcdPage)
        {
            foreach (LayoutWidget widget in customWidgets)
            {
                if (widget.Page == lcdPage && WidgetIsAudioVisual(widget.Type)) return true;
            }
            return false;
        }

        private bool PageHasAnimatedImage(LcdPage lcdPage)
        {
            foreach (LayoutWidget widget in customWidgets)
            {
                if (widget.Page == lcdPage && widget.Type == "Imagem/GIF") return true;
            }
            return false;
        }

        // Paginas com texto rolando, relogio com segundos, piscar ou rede animada precisam de mais quadros.
        private bool PageHasMotion(LcdPage lcdPage)
        {
            foreach (LayoutWidget widget in customWidgets)
            {
                if (widget.Page != lcdPage) continue;
                if (widget.Anim > 0 || widget.Type == "Oceano" || widget.Type == "Plasma" || widget.Type == "Chuva digital" || widget.Type == "Fogos de artificio" || widget.Type == "Net in barra" || widget.Type == "Relogio analogico" || widget.Type == "Musica tocando") return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Estado extra
        // ------------------------------------------------------------------
        private DateTime profileDirtyAt = DateTime.MinValue;
        private int autoRotateSeconds;
        private DateTime lastAutoRotate = DateTime.UtcNow;
        private bool previewG19;
        private bool invertMono;
        private int g19Mode;
        private float visualizerGain = 1.0f;
        private float visualizerFall = 1.6f;
        private bool showPeaks = true;
        private readonly DateTime[] peakHoldUntil = new DateTime[AudioMeter.SpectrumBands];
        private int lastButtonMask;
        private DateTime pageChangedAt = DateTime.UtcNow;
        private DateTime notificationShownAt = DateTime.MinValue;
        private int notificationSeconds = 6;
        private bool notificationsEnabled = true;
        private DateTime notificationTestUntil = DateTime.MinValue;
        private bool notificationTestArrived;
        private readonly HistoryBuffer cpuHistory = new HistoryBuffer(320);
        private readonly HistoryBuffer ramHistory = new HistoryBuffer(320);
        private readonly HistoryBuffer gpuHistory = new HistoryBuffer(320);
        private readonly HistoryBuffer netHistory = new HistoryBuffer(320);
        private Rectangle g19LayoutRect = new Rectangle(0, 76, 320, 86);
        private bool renderingForG19;

        private void SampleHistories()
        {
            cpuHistory.Push(system.Cpu / 100f);
            ramHistory.Push(system.Memory / 100f);
            gpuHistory.Push(system.Gpu / 100f);
            netHistory.Push((float)system.NetworkInKbps);
        }

        // ------------------------------------------------------------------
        // Desenho da pagina
        // ------------------------------------------------------------------
        private void DrawCustomLayout(Graphics g, Brush fg, Brush dim, Pen pen, Pen dimPen, Font tiny)
        {
            Palette palette = Palette.For(theme);
            for (int i = 0; i < customWidgets.Count; i++)
            {
                LayoutWidget widget = customWidgets[i];
                if (widget.Page != page)
                {
                    continue;
                }
                if (widget.G19 != renderingG19Full)
                {
                    continue; // itens do G19 só aparecem na tela inteira do G19, e vice-versa
                }

                Color ink = InkColor(widget, palette);
                if (widget.Anim == 3 && (DateTime.UtcNow.Millisecond / 500) == 1)
                {
                    continue; // piscar
                }
                if (widget.Anim == 5 && renderingForG19)
                {
                    double pulse = 0.55 + 0.45 * Math.Sin(DateTime.UtcNow.TimeOfDay.TotalSeconds * 4);
                    ink = Blend(palette.Background, ink, (float)pulse);
                }

                Rectangle bounds = WidgetBounds(widget);
                GraphicsState state = g.Save();
                try
                {
                    if (NormalizeRotation(widget.Rotation) != 0)
                    {
                        g.TranslateTransform(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
                        g.RotateTransform(NormalizeRotation(widget.Rotation));
                        g.TranslateTransform(-(bounds.X + bounds.Width / 2f), -(bounds.Y + bounds.Height / 2f));
                    }

                    using (SolidBrush inkBrush = new SolidBrush(ink))
                    using (Pen inkPen = new Pen(ink))
                    using (Pen inkDim = new Pen(widget.Ink == 0 ? palette.Dim : ink))
                    {
                        DrawWidget(g, widget, bounds, inkBrush, inkPen, inkDim, palette);
                    }
                }
                catch
                {
                }
                finally
                {
                    g.Restore(state);
                }
            }
        }

        private Color InkColor(LayoutWidget widget, Palette palette)
        {
            switch (widget.Ink)
            {
                case 1: return palette.Dim;
                case 2: return palette.Background;
                case 3: return palette.Accent;
                default: return palette.Foreground;
            }
        }

        private static Color Blend(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        private void DrawWidget(Graphics g, LayoutWidget widget, Rectangle b, SolidBrush fg, Pen pen, Pen dimPen, Palette palette)
        {
            string text = WidgetDisplayText(widget);
            if (text != null)
            {
                DrawWidgetText(g, text, fg, widget);
                return;
            }

            switch (widget.Type)
            {
                case "CPU barra":
                    DrawAnyBar(g, pen, fg, palette.Background, b, system.Cpu / 100f, widget);
                    break;
                case "CPU cores":
                    {
                        float[] cores = system.CoreLoads;
                        int n = Math.Max(1, Math.Min(4, cores.Length));
                        bool stacked = b.Height >= n * 3 + (n - 1) && b.Width >= b.Height * 2;
                        for (int i = 0; i < n; i++)
                        {
                            Rectangle cell = stacked
                                ? new Rectangle(b.X, b.Y + i * (b.Height + 1) / n, b.Width, Math.Max(1, (b.Height + 1) / n - 1))
                                : new Rectangle(b.X + i * (b.Width + 2) / n, b.Y, Math.Max(2, (b.Width + 2) / n - 2), b.Height);
                            LayoutWidget core = widget.Clone();
                            DrawAnyBar(g, pen, fg, palette.Background, cell, Math.Max(0, Math.Min(100, cores[i])) / 100f, core);
                        }
                        break;
                    }
                case "GPU barra": DrawAnyBar(g, pen, fg, palette.Background, b, system.Gpu / 100f, widget); break;
                case "RAM barra": DrawAnyBar(g, pen, fg, palette.Background, b, system.Memory / 100f, widget); break;
                case "Disco barra":
                    {
                        string label;
                        float disk = SystemExtras.DiskPercent(out label);
                        DrawAnyBar(g, pen, fg, palette.Background, b, Math.Max(0, disk) / 100f, widget);
                        break;
                    }
                case "Volume barra": DrawAnyBar(g, pen, fg, palette.Background, b, Math.Min(1, audio.Peak * visualizerGain), widget); break;
                case "Volume Windows barra": DrawAnyBar(g, pen, fg, palette.Background, b, SystemExtras.Muted ? 0 : Math.Max(0, SystemExtras.Volume), widget); break;
                case "Barra de progresso": DrawFramedProgress(g, pen, fg, b, system.Cpu / 100f, widget); break;
                case "CPU temp barra": DrawAnyBar(g, pen, fg, palette.Background, b, Math.Max(0, system.CpuTemperature - 25) / 75f, widget); break;
                case "GPU temp barra": DrawAnyBar(g, pen, fg, palette.Background, b, Math.Max(0, system.GpuTemperature - 25) / 70f, widget); break;
                case "Graves barra": DrawAnyBar(g, pen, fg, palette.Background, b, Math.Min(1, audio.Bass * visualizerGain), widget); break;
                case "VU esquerdo": DrawAnyBar(g, pen, fg, palette.Background, b, Math.Min(1, audio.LeftPeak * visualizerGain), widget); break;
                case "VU direito": DrawAnyBar(g, pen, fg, palette.Background, b, Math.Min(1, audio.RightPeak * visualizerGain), widget); break;
                case "VRAM barra": DrawAnyBar(g, pen, fg, palette.Background, b, MsiBarValue("Memory usage", "GPU memory usage"), widget); break;
                case "GPU ventoinha barra": DrawAnyBar(g, pen, fg, palette.Background, b, MsiBarValue("Fan speed"), widget); break;
                case "Disco atividade barra": DrawAnyBar(g, pen, fg, palette.Background, b, PcInfo.DiskPercent / 100f, widget); break;
                case "Bateria barra": { bool c, h; DrawAnyBar(g, pen, fg, palette.Background, b, PcInfo.BatteryPercent(out c, out h) / 100f, widget); break; }
                case "Sensor MSI barra":
                    {
                        SensorReading s;
                        float v = 0;
                        if (PcInfo.TryGet(widget.Text, out s)) { float max = s.Max > s.Min ? s.Max : 100; v = (s.Value - s.Min) / Math.Max(1e-3f, max - s.Min); }
                        DrawAnyBar(g, pen, fg, palette.Background, b, v, widget);
                        break;
                    }
                case "Fogo do som": DrawFire(g, fg, b, widget.Style); break;
                case "Oceano": DrawOcean(g, fg, b); break;
                case "Plasma": DrawPlasma(g, fg, b); break;
                case "Chuva digital": DrawRain(g, fg, b); break;
                case "Montanhas": DrawMountains(g, fg, b); break;
                case "Fogos de artificio": DrawFireworks(g, fg, b); break;
                case "Estrelas": DrawStarfield(g, fg, b); break;
                case "Matriz de pontos": DrawDotMatrix(g, fg, b, widget.Style); break;
                case "Ondas de choque": DrawShockwaves(g, fg, b); break;
                case "Particulas": DrawParticles(g, fg, b); break;
                case "Moldura com titulo": DrawTitleFrame(g, fg, palette.Background, b, widget); break;
                case "CPU grafico": DrawHistoryGraph(g, pen, fg, b, cpuHistory, widget.Style, 1f); break;
                case "RAM grafico": DrawHistoryGraph(g, pen, fg, b, ramHistory, widget.Style, 1f); break;
                case "GPU grafico": DrawHistoryGraph(g, pen, fg, b, gpuHistory, widget.Style, 1f); break;
                case "Rede grafico": DrawHistoryGraph(g, pen, fg, b, netHistory, widget.Style, 0f); break;
                case "CPU gauge": DrawGauge(g, pen, fg, b, system.Cpu / 100f, ((int)system.Cpu).ToString(), widget.Style, widget.Thickness); break;
                case "RAM gauge": DrawGauge(g, pen, fg, b, system.Memory / 100f, ((int)system.Memory).ToString(), widget.Style, widget.Thickness); break;
                case "GPU gauge": DrawGauge(g, pen, fg, b, system.Gpu / 100f, ((int)system.Gpu).ToString(), widget.Style, widget.Thickness); break;
                case "Net in barra":
                    if (widget.Style >= 100) DrawAnyBar(g, pen, fg, palette.Background, b, system.NetworkInLevel, StyleOffset(widget));
                    else DrawNetInBar(g, pen, dimPen, b.X, b.Y, b.Width, b.Height);
                    break;
                case "Espectro": DrawSpectrumStyled(g, fg, palette.Background, b, widget.Style, false); break;
                case "Espectro espelhado": DrawSpectrumStyled(g, fg, palette.Background, b, widget.Style, true); break;
                case "Espectro linha": DrawSpectrumLine(g, pen, fg, b, widget.Fill); break;
                case "Espectro radial": DrawSpectrumRadial(g, pen, fg, b); break;
                case "XP oscilloscope": DrawWaveStyled(g, fg, b, widget.Style); break;
                case "Graves medios agudos": DrawBandMeters(g, pen, fg, b); break;
                case "Audio barras": DrawMiniVisualizer(g, pen, b.X, b.Y, b.Width, b.Height, widget.Style); break;
                case "Speaker visualizer":
                    if (widget.Style >= 100)
                    {
                        int icon = Math.Min(10, b.Width / 5);
                        DrawPixelIcon(g, fg, b.X, b.Y + (b.Height - 8) / 2, 4, 1);
                        DrawSpectrumStyled(g, fg, palette.Background, new Rectangle(b.X + icon, b.Y, Math.Max(4, b.Width - icon), b.Height), widget.Style - 100, false);
                    }
                    else DrawSpeakerVisualizer(g, pen, b.X, b.Y, b.Width, b.Height, widget.Style);
                    break;
                case "XP visualizer":
                    if (widget.Style >= 100) DrawSpectrumStyled(g, fg, palette.Background, b, widget.Style - 100, false);
                    else DrawXpVisualizer(g, pen, b.X, b.Y, b.Width, b.Height, widget.Style);
                    break;
                case "XP stereo bars":
                    if (widget.Style >= 100)
                    {
                        int halfH = Math.Max(1, (b.Height - 1) / 2);
                        DrawAnyBar(g, pen, fg, palette.Background, new Rectangle(b.X, b.Y, b.Width, halfH), Math.Min(1, audio.LeftPeak * visualizerGain), StyleOffset(widget));
                        LayoutWidget r = StyleOffset(widget);
                        DrawAnyBar(g, pen, fg, palette.Background, new Rectangle(b.X, b.Y + halfH + 1, b.Width, halfH), Math.Min(1, audio.RightPeak * visualizerGain), r);
                    }
                    else DrawXpStereoBars(g, pen, b.X, b.Y, b.Width, b.Height, widget.Style);
                    break;
                case "VU digital":
                case "VU duplo":
                    {
                        int halfW = (b.Width - 3) / 2;
                        bool vertical = b.Height > b.Width;
                        Rectangle left = vertical ? new Rectangle(b.X, b.Y, (b.Width - 2) / 2, b.Height) : new Rectangle(b.X, b.Y, halfW, b.Height);
                        Rectangle right = vertical ? new Rectangle(b.X + (b.Width + 2) / 2, b.Y, (b.Width - 2) / 2, b.Height) : new Rectangle(b.X + halfW + 3, b.Y, halfW, b.Height);
                        LayoutWidget l = widget.Clone(), r = widget.Clone();
                        DrawAnyBar(g, pen, fg, palette.Background, left, Math.Min(1, audio.LeftPeak * visualizerGain), l);
                        DrawAnyBar(g, pen, fg, palette.Background, right, Math.Min(1, audio.RightPeak * visualizerGain), r);
                    }
                    break;
                case "VU analogico duplo": DrawNeedleVuPair(g, fg, palette.Background, b, widget.Style); break;
                case "Hora grande": DrawBigClock(g, fg, b, widget); break;
                case "Relogio analogico": DrawAnalogClock(g, pen, fg, b, widget.Thickness); break;
                case "Imagem/GIF": DrawImageWidget(g, widget, b, palette); break;
                case "Icone": DrawPixelIcon(g, fg, b.X, b.Y, widget.Style, Math.Max(1, widget.Scale)); break;
                default:
                    DrawShape(g, widget, b, fg, palette);
                    break;
            }
        }

        // Texto mostrado por widgets de texto (null = nao e texto).
        private string WidgetDisplayText(LayoutWidget widget)
        {
            CultureInfo pt = Lang.Culture;
            switch (widget.Type)
            {
                case "Texto": return Lang.T(widget.Text ?? "");
                case "Data": return DateTime.Now.ToString("dd-MM-yyyy");
                case "Hora": return DateTime.Now.ToString("HH:mm:ss");
                case "Hora:min": return DateTime.Now.ToString("HH:mm");
                case "Data extenso": return RemoveAccents(DateTime.Now.ToString("ddd dd MMM", pt)).Replace(".", "");
                case "Dia da semana": return RemoveAccents(Capitalize(DateTime.Now.ToString("dddd", pt)));
                case "Uptime":
                    {
                        TimeSpan up = SystemExtras.Uptime;
                        return up.TotalDays >= 1 ? string.Format("UP {0}d {1:00}h{2:00}", (int)up.TotalDays, up.Hours, up.Minutes) : string.Format("UP {0:00}:{1:00}:{2:00}", up.Hours, up.Minutes, up.Seconds);
                    }
                case "Musica tocando":
                    {
                        string song = SystemExtras.NowPlaying;
                        return RemoveAccents(string.IsNullOrEmpty(song) ? Lang.T(string.IsNullOrWhiteSpace(widget.Text) || widget.Text == widget.Type ? "Nada tocando" : widget.Text) : song);
                    }
                case "FPS texto": return system.DisplayFps > 0 ? "FPS " + system.DisplayFps.ToString("0") : "FPS N/A";
                case "CPU texto": return "CPU " + system.Cpu.ToString("0") + "%";
                case "CPU %": return system.Cpu.ToString("0") + "%";
                case "CPU temp":
                case "CPU temp (MSI)": return system.CpuTemperature > 0 ? "CPU " + system.CpuTemperature.ToString("0") + "C" : "CPU N/A";
                case "GPU texto": return "GPU " + system.Gpu.ToString("0") + "%";
                case "GPU %": return system.Gpu.ToString("0") + "%";
                case "GPU temp":
                case "GPU temp (MSI)": return system.GpuTemperature > 0 ? "GPU " + system.GpuTemperature.ToString("0") + "C" : "GPU N/A";
                case "RAM texto": return "RAM " + system.Memory.ToString("0") + "%";
                case "RAM %": return system.Memory.ToString("0") + "%";
                case "Disco texto":
                    {
                        string label;
                        float disk = SystemExtras.DiskPercent(out label);
                        return disk < 0 ? label + " N/A" : label + " " + disk.ToString("0") + "%";
                    }
                case "Rede estado": return "NET " + (system.NetworkKbps > 1 ? "ON " : "IDLE ") + system.NetworkKbps.ToString("0") + "K";
                case "Rede download": return "DL " + FormatRate(system.NetworkInKbps);
                case "Rede upload": return "UP " + FormatRate(system.NetworkOutKbps);
                case "Bluetooth estado": return BluetoothLabel();
                case "FPS numero": return system.DisplayFps > 0 ? system.DisplayFps.ToString("0") : "--";
                case "CPU nome": return RemoveAccents(PcInfo.CpuName);
                case "GPU nome": return RemoveAccents(PcInfo.GpuName);
                case "CPU clock": { float mhz = PcInfo.CpuMhz; return mhz > 0 ? "CPU " + (mhz >= 1000 ? (mhz / 1000).ToString("0.00") + "GHz" : mhz.ToString("0") + "MHz") : "CPU --"; }
                case "GPU clock": return MsiText("GPU", "MHz", "0", "Core clock", "GPU clock");
                case "GPU memoria clock": return MsiText("MEM", "MHz", "0", "Memory clock");
                case "VRAM texto": return MsiText("VRAM", "MB", "0", "Memory usage", "GPU memory usage", "Video memory usage");
                case "GPU ventoinha":
                    {
                        SensorReading s;
                        if (PcInfo.Find(out s, "Fan speed")) return "FAN " + s.Value.ToString("0") + "%";
                        if (PcInfo.Find(out s, "Fan tachometer")) return "FAN " + s.Value.ToString("0") + "RPM";
                        return "FAN --";
                    }
                case "GPU energia": return MsiText("GPU", "W", "0", "Power", "GPU power");
                case "CPU energia": return MsiText("CPU", "W", "0", "CPU power");
                case "Frametime": return MsiText("FT", "ms", "0.0", "Frametime", "Frame time");
                case "RAM GB": { float used, total; PcInfo.RamGb(out used, out total); return total > 0 ? used.ToString("0.0") + "/" + total.ToString("0") + "GB" : "RAM --"; }
                case "Disco atividade": return "DISCO " + PcInfo.DiskPercent.ToString("0") + "%";
                case "Disco velocidade": return "L " + PcInfo.DiskReadMb.ToString("0.0") + " E " + PcInfo.DiskWriteMb.ToString("0.0") + "MB/s";
                case "Processos": return "PROC " + PcInfo.ProcessCount;
                case "Bateria":
                    {
                        bool charging, has;
                        float pct = PcInfo.BatteryPercent(out charging, out has);
                        return has ? "BAT " + pct.ToString("0") + "%" + (charging ? "+" : "") : "BAT --";
                    }
                case "IP local": return string.IsNullOrEmpty(PcInfo.LocalIp) ? "IP --" : PcInfo.LocalIp;
                case "Sensor MSI":
                    {
                        SensorReading s;
                        string name = widget.Text ?? "";
                        if (!PcInfo.TryGet(name, out s)) return Lang.T(PcInfo.AfterburnerRunning ? "Escolha o sensor" : "Abra o Afterburner");
                        string label = RemoveAccents(ShortSensorName(name));
                        return label + " " + s.Value.ToString(Math.Abs(s.Value) >= 100 ? "0" : "0.#") + s.Units.Trim();
                    }
                case "Volume Windows":
                    {
                        float vol = SystemExtras.Volume;
                        if (vol < 0) return "VOL --";
                        return SystemExtras.Muted ? "VOL MUDO" : "VOL " + (vol * 100).ToString("0") + "%";
                    }
            }
            return null;
        }

        private static string MsiText(string label, string unit, string format, params string[] names)
        {
            SensorReading s;
            string prefix = string.IsNullOrEmpty(label) ? "" : label + " ";
            if (PcInfo.Find(out s, names)) return prefix + s.Value.ToString(format) + unit;
            return prefix + "--" + (string.IsNullOrEmpty(label) ? unit : "");
        }

        private static string ShortSensorName(string name)
        {
            string n = (name ?? "").Replace("usage", "").Replace("temperature", "temp").Replace("GPU1 ", "").Trim();
            return n.Length > 10 ? n.Substring(0, 10) : n;
        }

        private float MsiBarValue(params string[] names)
        {
            SensorReading s;
            if (!PcInfo.Find(out s, names)) return 0;
            float max = s.Max > s.Min ? s.Max : 100;
            return Math.Max(0, Math.Min(1, (s.Value - Math.Min(0, s.Min)) / Math.Max(1e-3f, max - Math.Min(0, s.Min))));
        }

        private static string FormatRate(double kbps)
        {
            double kBps = kbps / 8.0;
            if (kBps >= 1024) return (kBps / 1024).ToString("0.0") + "MB/s";
            return kBps.ToString("0") + "KB/s";
        }

        private static string Capitalize(string value)
        {
            return string.IsNullOrEmpty(value) ? value : char.ToUpper(value[0]) + value.Substring(1);
        }

        private static string RemoveAccents(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            string normalized = value.Normalize(System.Text.NormalizationForm.FormD);
            System.Text.StringBuilder builder = new System.Text.StringBuilder(normalized.Length);
            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(c);
            }
            return builder.ToString().Normalize(System.Text.NormalizationForm.FormC);
        }

        // ------------------------------------------------------------------
        // Texto: fontes pixel, fontes do Windows, alinhamento e animacoes
        // ------------------------------------------------------------------
        private const int FontPixel = 0;
        private const int FontSeven = 3;
        private const int FontMini = 23;
        private const int FontBold = 24;
        private const int FontWide = 25;

        private const int FontTall = 26;
        private const int FontItalic = 27;
        private const int FontOutline = 28;
        private const int FontDotted = 29;

        private static bool IsPixelFont(int face)
        {
            return face == FontPixel || face == FontSeven || (face >= FontMini && face <= FontDotted);
        }

        private void DrawWidgetText(Graphics g, string text, Brush brush, LayoutWidget widget)
        {
            text = text ?? "";
            int face = Math.Max(0, widget.FontFace);
            int scale = Math.Max(1, widget.Scale);
            bool pixel = IsPixelFont(face) && !(face == FontPixel && widget.FontSize > 0 && widget.FontSize != 7);

            // Maquina de escrever: revela o texto aos poucos depois de trocar de pagina.
            if (widget.Anim == 4)
            {
                double secs = (DateTime.UtcNow - pageChangedAt).TotalSeconds % Math.Max(4, text.Length * 0.08 + 4);
                int count = Math.Min(text.Length, (int)(secs / 0.08));
                text = text.Substring(0, count) + (count < text.Length && (DateTime.UtcNow.Millisecond / 250) % 2 == 0 ? "_" : "");
            }

            int boxW = Math.Max(1, widget.Width);
            int textW;
            Font font = null;
            try
            {
                if (pixel)
                {
                    textW = face == FontSeven ? MeasureSevenSegment(text, scale) : MeasureBitmapText(text, scale, face);
                }
                else
                {
                    float size = widget.FontSize > 0 ? widget.FontSize : (face == 2 ? 7.0f * scale : 6.0f * scale);
                    font = new Font(FontName(face), size, FontStyle.Regular, GraphicsUnit.Pixel);
                    textW = (int)Math.Ceiling(g.MeasureString(text, font, 2000, StringFormat.GenericTypographic).Width);
                }

                bool scroll = widget.Anim == 2 || (widget.Anim == 1 && textW > boxW);
                int x = widget.X;
                if (!scroll)
                {
                    if (widget.Align == 1) x = widget.X + (boxW - textW) / 2;
                    else if (widget.Align == 2) x = widget.X + boxW - textW;
                    DrawTextAt(g, text, brush, face, scale, font, x, widget.Y, scroll ? textW + 8 : Math.Max(boxW, textW) + Math.Abs(x - widget.X) + 2, widget);
                    return;
                }

                int gap = Math.Max(24, boxW / 3);
                int travel = textW + gap;
                int offset = ScrollOffset(widget, text, travel);
                GraphicsState state = g.Save();
                g.IntersectClip(new Rectangle(widget.X, widget.Y - 1, boxW, Math.Max(widget.Height, 8) + 3));
                DrawTextAt(g, text, brush, face, scale, font, widget.X - offset, widget.Y, textW + 8, widget);
                DrawTextAt(g, text, brush, face, scale, font, widget.X - offset + travel, widget.Y, textW + 8, widget);
                g.Restore(state);
            }
            finally
            {
                if (font != null) font.Dispose();
            }
        }

        // Rolagem pensada para LCD lento: anda pixel a pixel, devagar, e para no começo de cada volta.
        private readonly Dictionary<LayoutWidget, KeyValuePair<string, DateTime>> scrollStarts = new Dictionary<LayoutWidget, KeyValuePair<string, DateTime>>();
        private float scrollSpeed = 6f;
        private const double ScrollPause = 3.0;

        private int ScrollOffset(LayoutWidget widget, string text, int travel)
        {
            DateTime now = DateTime.UtcNow;
            KeyValuePair<string, DateTime> start;
            string key = widget.Type == "Musica tocando" ? text : widget.Type;
            if (!scrollStarts.TryGetValue(widget, out start) || start.Key != key || start.Value < pageChangedAt)
            {
                start = new KeyValuePair<string, DateTime>(key, now);
                scrollStarts[widget] = start;
                if (scrollStarts.Count > 200) scrollStarts.Clear();
            }
            double cycle = ScrollPause + travel / Math.Max(1f, scrollSpeed);
            double t = (now - start.Value).TotalSeconds % cycle;
            if (t < ScrollPause) return 0;
            return Math.Min(travel, (int)Math.Floor((t - ScrollPause) * scrollSpeed));
        }

        private void DrawTextAt(Graphics g, string text, Brush brush, int face, int scale, Font font, int x, int y, int maxWidth, LayoutWidget widget)
        {
            if (font == null)
            {
                if (face == FontSeven) DrawSevenSegmentText(g, text, brush, x, y, scale, maxWidth);
                else DrawBitmapText(g, text, brush, x, y, scale, maxWidth, face);
                return;
            }
            g.TextRenderingHint = renderingForG19 ? System.Drawing.Text.TextRenderingHint.AntiAliasGridFit : System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
            g.DrawString(text, font, brush, new RectangleF(x, y - 1, Math.Max(1, maxWidth), Math.Max(1, widget.Height + 6)), StringFormat.GenericTypographic);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
        }

        private string FontName(int fontFace)
        {
            if (fontFace > 0 && fontFace < FontItems.Length && fontFace != FontSeven && fontFace < FontMini)
            {
                if (fontFace == 1) return "Lucida Console";
                return FontItems[fontFace];
            }
            return "Small Fonts";
        }

        private int MeasureBitmapText(string text, int scale)
        {
            return MeasureBitmapText(text, scale, FontPixel);
        }

        private int MeasureBitmapText(string text, int scale, int face)
        {
            int n = (text ?? "").Length;
            if (n == 0) return 0;
            int s = Math.Max(1, scale);
            if (face == FontMini) return n * 4 * s - s;
            if (face == FontBold) return n * 7 * s - s;
            if (face == FontWide) return n * 12 * s - 2 * s;
            if (face == FontItalic) return n * 6 * s + 2 * s;
            if (face == FontOutline) return n * 7 * s + s;
            return n * 6 * s - s;
        }

        private int MeasureSevenSegment(string text, int scale)
        {
            int s = Math.Max(1, scale);
            int w = 0;
            foreach (char c in text ?? "")
            {
                w += (c >= '0' && c <= '9') ? 5 * s : (c == ':' || c == '.') ? 3 * s : 6 * s;
            }
            return w;
        }

        private void DrawBitmapText(Graphics g, string text, Brush brush, int x, int y)
        {
            DrawBitmapText(g, text, brush, x, y, 1, 4000, FontPixel);
        }

        private void DrawBitmapText(Graphics g, string text, Brush brush, int x, int y, int scale, int maxWidth)
        {
            DrawBitmapText(g, text, brush, x, y, scale, maxWidth, FontPixel);
        }

        private void DrawBitmapText(Graphics g, string text, Brush brush, int x, int y, int scale, int maxWidth, bool unused)
        {
            DrawBitmapText(g, text, brush, x, y, scale, maxWidth, FontPixel);
        }

        private void DrawBitmapText(Graphics g, string text, Brush brush, int x, int y, int scale, int maxWidth, int face)
        {
            int cursor = x;
            string value = text ?? "";
            int s = Math.Max(1, Math.Min(6, scale));
            int right = x + Math.Max(0, maxWidth);
            bool mini = face == FontMini;
            int glyphW = mini ? 3 : 5;
            int sx = face == FontWide ? 2 * s : s;
            int advance = mini ? 4 * s : face == FontBold ? 7 * s : face == FontWide ? 12 * s : face == FontOutline ? 7 * s : 6 * s;
            int sy = face == FontTall ? 2 * s : s;
            if (face == FontOutline)
            {
                DrawOutlineText(g, value, brush, x, y, s, maxWidth);
                return;
            }
            for (int i = 0; i < value.Length; i++)
            {
                if (cursor > 400 || cursor + glyphW * sx > right + 1)
                {
                    break;
                }
                if (cursor + advance < -2)
                {
                    cursor += advance;
                    continue;
                }

                char c = NormalizeGlyphChar(value[i]);
                string[] glyph = mini ? MiniGlyph(c) : Glyph(c);
                for (int row = 0; row < glyph.Length; row++)
                {
                    string line = glyph[row];
                    int runStart = -1;
                    for (int col = 0; col <= glyphW; col++)
                    {
                        bool on = col < glyphW && line[col] == '1';
                        if (on && runStart < 0) runStart = col;
                        if (!on && runStart >= 0)
                        {
                            int px = cursor + runStart * sx + (face == FontItalic ? ((glyph.Length - 1 - row) / 3) * s : 0);
                            int width = (col - runStart) * sx + (face == FontBold ? s : 0);
                            if (face == FontDotted && s > 1)
                            {
                                // cada pixel da letra vira um quadradinho com vão, como um LCD de matriz
                                for (int k = 0; k < width; k += s) g.FillRectangle(brush, px + k, y + row * sy, s - 1, sy - 1);
                            }
                            else g.FillRectangle(brush, px, y + row * sy, width, sy);
                            runStart = -1;
                        }
                    }
                }
                cursor += advance;
            }
        }

        // Letra vazada: desenha a borda de cada pixel da letra (fica bonito em tamanhos 2 e 3).
        private void DrawOutlineText(Graphics g, string text, Brush brush, int x, int y, int s, int maxWidth)
        {
            int cursor = x + s;
            foreach (char raw in text ?? "")
            {
                if (cursor > x + maxWidth) break;
                string[] glyph = Glyph(NormalizeGlyphChar(raw));
                Func<int, int, bool> on = (c, r) => r >= 0 && r < 7 && c >= 0 && c < 5 && glyph[r][c] == '1';
                for (int r = -1; r <= 7; r++)
                {
                    for (int c = -1; c <= 5; c++)
                    {
                        if (on(c, r)) continue;
                        bool edge = on(c - 1, r) || on(c + 1, r) || on(c, r - 1) || on(c, r + 1);
                        if (edge) g.FillRectangle(brush, cursor + c * s, y + 1 + r * s, s, s);
                    }
                }
                cursor += 7 * s;
            }
        }

        private static string[] MiniGlyph(char c)
        {
            c = char.ToUpperInvariant(c);
            switch (c)
            {
                case 'A': return new[] { "010", "101", "111", "101", "101" };
                case 'B': return new[] { "110", "101", "110", "101", "110" };
                case 'C': return new[] { "011", "100", "100", "100", "011" };
                case 'D': return new[] { "110", "101", "101", "101", "110" };
                case 'E': return new[] { "111", "100", "110", "100", "111" };
                case 'F': return new[] { "111", "100", "110", "100", "100" };
                case 'G': return new[] { "011", "100", "101", "101", "011" };
                case 'H': return new[] { "101", "101", "111", "101", "101" };
                case 'I': return new[] { "111", "010", "010", "010", "111" };
                case 'J': return new[] { "001", "001", "001", "101", "010" };
                case 'K': return new[] { "101", "101", "110", "101", "101" };
                case 'L': return new[] { "100", "100", "100", "100", "111" };
                case 'M': return new[] { "101", "111", "111", "101", "101" };
                case 'N': return new[] { "110", "101", "101", "101", "101" };
                case 'O': return new[] { "010", "101", "101", "101", "010" };
                case 'P': return new[] { "110", "101", "110", "100", "100" };
                case 'Q': return new[] { "010", "101", "101", "110", "011" };
                case 'R': return new[] { "110", "101", "110", "101", "101" };
                case 'S': return new[] { "011", "100", "010", "001", "110" };
                case 'T': return new[] { "111", "010", "010", "010", "010" };
                case 'U': return new[] { "101", "101", "101", "101", "111" };
                case 'V': return new[] { "101", "101", "101", "101", "010" };
                case 'W': return new[] { "101", "101", "111", "111", "101" };
                case 'X': return new[] { "101", "101", "010", "101", "101" };
                case 'Y': return new[] { "101", "101", "010", "010", "010" };
                case 'Z': return new[] { "111", "001", "010", "100", "111" };
                case '0': return new[] { "111", "101", "101", "101", "111" };
                case '1': return new[] { "010", "110", "010", "010", "111" };
                case '2': return new[] { "110", "001", "010", "100", "111" };
                case '3': return new[] { "110", "001", "010", "001", "110" };
                case '4': return new[] { "101", "101", "111", "001", "001" };
                case '5': return new[] { "111", "100", "110", "001", "110" };
                case '6': return new[] { "011", "100", "111", "101", "111" };
                case '7': return new[] { "111", "001", "010", "010", "010" };
                case '8': return new[] { "111", "101", "111", "101", "111" };
                case '9': return new[] { "111", "101", "111", "001", "110" };
                case ':': return new[] { "000", "010", "000", "010", "000" };
                case '.': return new[] { "000", "000", "000", "000", "010" };
                case ',': return new[] { "000", "000", "000", "010", "100" };
                case '-': return new[] { "000", "000", "111", "000", "000" };
                case '+': return new[] { "000", "010", "111", "010", "000" };
                case '/': return new[] { "001", "001", "010", "100", "100" };
                case '%': return new[] { "101", "001", "010", "100", "101" };
                case '!': return new[] { "010", "010", "010", "000", "010" };
                case '?': return new[] { "110", "001", "010", "000", "010" };
                case '(': return new[] { "010", "100", "100", "100", "010" };
                case ')': return new[] { "010", "001", "001", "001", "010" };
                case '\'': return new[] { "010", "010", "000", "000", "000" };
                case '_': return new[] { "000", "000", "000", "000", "111" };
                case '=': return new[] { "000", "111", "000", "111", "000" };
                case '>': return new[] { "100", "010", "001", "010", "100" };
                case '<': return new[] { "001", "010", "100", "010", "001" };
                case ' ': return new[] { "000", "000", "000", "000", "000" };
                default: return new[] { "111", "101", "101", "101", "111" };
            }
        }

        // ------------------------------------------------------------------
        // Relogios
        // ------------------------------------------------------------------
        private void DrawBigClock(Graphics g, Brush brush, Rectangle b, LayoutWidget widget)
        {
            DateTime now = DateTime.Now;
            bool colon = now.Millisecond < 500;
            string hh = now.ToString("HH"), mm = now.ToString("mm");
            // Escala automatica pela altura da caixa: o digito tem 7*s de altura.
            int s = Math.Max(1, Math.Min(6, b.Height / 7));
            int w = 4 * 5 * s + 3 * s + (widget.Style == 1 ? 3 * s + 2 * 5 * s : 0);
            int x = b.X + (widget.Align == 1 ? (b.Width - w) / 2 : widget.Align == 2 ? b.Width - w : 0);
            int y = b.Y + (b.Height - 7 * s) / 2;
            DrawSevenSegmentText(g, hh, brush, x, y, s, 400);
            x += 10 * s;
            if (colon)
            {
                g.FillRectangle(brush, x + s / 2, y + 2 * s, s, s);
                g.FillRectangle(brush, x + s / 2, y + 5 * s, s, s);
            }
            x += 3 * s;
            DrawSevenSegmentText(g, mm, brush, x, y, s, 400);
            if (widget.Style == 1)
            {
                x += 10 * s + s;
                DrawSevenSegmentText(g, now.ToString("ss"), brush, x, y + 3 * s, Math.Max(1, s / 2 + (s > 2 ? 1 : 0)), 400);
            }
        }

        private void DrawAnalogClock(Graphics g, Pen pen, Brush brush, Rectangle b, int thickness)
        {
            int size = Math.Min(b.Width, b.Height);
            Rectangle r = new Rectangle(b.X + (b.Width - size) / 2, b.Y + (b.Height - size) / 2, size - 1, size - 1);
            SmoothingMode old = g.SmoothingMode;
            if (renderingForG19) g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawEllipse(pen, r);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, radius = r.Width / 2f;
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6;
                float len = i % 3 == 0 ? 2.5f : 1.2f;
                g.DrawLine(pen, cx + (float)Math.Sin(a) * (radius - len), cy - (float)Math.Cos(a) * (radius - len), cx + (float)Math.Sin(a) * (radius - 0.5f), cy - (float)Math.Cos(a) * (radius - 0.5f));
            }
            DateTime now = DateTime.Now;
            double hour = (now.Hour % 12 + now.Minute / 60.0) * Math.PI / 6;
            double minute = (now.Minute + now.Second / 60.0) * Math.PI / 30;
            double second = (now.Second + now.Millisecond / 1000.0) * Math.PI / 30;
            using (Pen thick = new Pen(pen.Color, Math.Max(1, thickness + (size > 24 ? 1 : 0))))
            {
                g.DrawLine(thick, cx, cy, cx + (float)Math.Sin(hour) * radius * 0.5f, cy - (float)Math.Cos(hour) * radius * 0.5f);
                g.DrawLine(thick, cx, cy, cx + (float)Math.Sin(minute) * radius * 0.78f, cy - (float)Math.Cos(minute) * radius * 0.78f);
            }
            if (size >= 20) g.DrawLine(pen, cx, cy, cx + (float)Math.Sin(second) * radius * 0.85f, cy - (float)Math.Cos(second) * radius * 0.85f);
            g.SmoothingMode = old;
        }

        // ------------------------------------------------------------------
        // Graficos e medidores
        // ------------------------------------------------------------------
        private void DrawHistoryGraph(Graphics g, Pen pen, Brush brush, Rectangle b, HistoryBuffer history, int style, float fixedMax)
        {
            int count = Math.Max(2, b.Width);
            float[] values = history.Last(count);
            float max = fixedMax > 0 ? fixedMax : Math.Max(1e-3f, values.Max() * 1.1f);
            int baseY = b.Bottom - 1;
            int lastY = -1;
            for (int i = 0; i < values.Length; i++)
            {
                int x = b.X + i;
                int h = (int)Math.Round(Math.Max(0, Math.Min(1, values[i] / max)) * (b.Height - 1));
                int y = baseY - h;
                switch (style)
                {
                    case 1: g.FillRectangle(brush, x, y, 1, h + 1); break;
                    case 2: if (i % 2 == 0) g.FillRectangle(brush, x, y, 1, h + 1); break;
                    case 3: g.FillRectangle(brush, x, y, 1, 1); break;
                    default:
                        if (lastY >= 0) g.DrawLine(pen, x - 1, lastY, x, y);
                        else g.FillRectangle(brush, x, y, 1, 1);
                        break;
                }
                lastY = y;
            }
        }

        private void DrawGauge(Graphics g, Pen pen, Brush brush, Rectangle b, float value, string label, int style, int thickness)
        {
            value = Math.Max(0, Math.Min(1, value));
            int size = Math.Min(b.Width, style == 1 ? b.Height * 2 : b.Height);
            Rectangle r = new Rectangle(b.X + (b.Width - size) / 2, b.Y, size - 1, size - 1);
            int t = Math.Max(1, thickness);
            Rectangle inner = Rectangle.Inflate(r, -t / 2 - 1, -t / 2 - 1);
            SmoothingMode old = g.SmoothingMode;
            if (renderingForG19) g.SmoothingMode = SmoothingMode.AntiAlias;
            float start = style == 1 ? 180 : style == 2 ? -90 : 135;
            float sweep = style == 1 ? 180 : style == 2 ? 360 : 270;
            using (Pen track = new Pen(pen.Color, 1) { DashStyle = DashStyle.Dot })
            using (Pen fill = new Pen(pen.Color, t + 1))
            {
                if (inner.Width > 2 && inner.Height > 2)
                {
                    g.DrawArc(track, inner, start, sweep);
                    if (value > 0.01f) g.DrawArc(fill, inner, start, sweep * value);
                }
            }
            g.SmoothingMode = old;
            int textW = MeasureBitmapText(label, 1, FontMini);
            int ty = style == 1 ? r.Y + r.Height / 2 - 6 : r.Y + r.Height / 2 - 2;
            DrawBitmapText(g, label, brush, r.X + (r.Width - textW) / 2 + 1, ty, 1, 40, FontMini);
        }

        private void DrawFramedProgress(Graphics g, Pen pen, Brush brush, Rectangle b, float value, LayoutWidget widget)
        {
            value = Math.Max(0, Math.Min(1, value));
            g.DrawRectangle(pen, b.X, b.Y, Math.Max(1, b.Width - 1), Math.Max(1, b.Height - 1));
            int inner = Math.Max(0, b.Width - 4);
            int fill = (int)Math.Round(inner * value);
            if (fill > 0 && b.Height > 4) g.FillRectangle(brush, b.X + 2, b.Y + 2, fill, b.Height - 4);
        }

        // ------------------------------------------------------------------
        // Visualizers de audio reais
        // ------------------------------------------------------------------
        private float SpectrumAt(int index, int count)
        {
            float pos = (index + 0.5f) * spectrum.Length / Math.Max(1, count) - 0.5f;
            int i0 = Math.Max(0, Math.Min(spectrum.Length - 1, (int)Math.Floor(pos)));
            int i1 = Math.Min(spectrum.Length - 1, i0 + 1);
            float t = Math.Max(0, Math.Min(1, pos - i0));
            return spectrum[i0] * (1 - t) + spectrum[i1] * t;
        }

        private float PeakAt(int index, int count)
        {
            int i = Math.Max(0, Math.Min(spectrumPeaks.Length - 1, (index * spectrumPeaks.Length) / Math.Max(1, count)));
            return spectrumPeaks[i];
        }

        private void DrawSpectrumBars(Graphics g, Pen pen, Brush brush, Rectangle b, int style, bool mirror)
        {
            // Estilo: 0 padrao (2px + 1 vao), 1 fino, 2 solido, 3 segmentado, 4 pontos, 9 denso
            int barW = style == 1 || style == 10 ? 1 : style == 9 || style == 15 ? 1 : 2;
            int gap = style == 2 || style == 9 ? 0 : 1;
            if (style == 3 || style == 14) { barW = 3; gap = 1; }
            int count = Math.Max(4, (b.Width + gap) / (barW + gap));
            int usedW = count * (barW + gap) - gap;
            int x0 = b.X + (b.Width - usedW) / 2;
            int mid = b.Y + b.Height / 2;
            for (int i = 0; i < count; i++)
            {
                float v = SpectrumAt(i, count);
                int x = x0 + i * (barW + gap);
                if (mirror)
                {
                    int h = Math.Max(1, (int)Math.Round(v * b.Height / 2f));
                    g.FillRectangle(brush, x, mid - h, barW, h * 2);
                    continue;
                }

                int bh = (int)Math.Round(v * b.Height);
                int top = b.Bottom - bh;
                if (style == 3 || style == 14)
                {
                    for (int y = b.Bottom - 2; y >= top; y -= 3) g.FillRectangle(brush, x, y, barW, 2);
                }
                else if (style == 4)
                {
                    if (bh > 0) g.FillRectangle(brush, x, top, barW, 1);
                }
                else if (bh > 0)
                {
                    g.FillRectangle(brush, x, top, barW, bh);
                }

                if (showPeaks || style == 7)
                {
                    float p = PeakAt(i, count);
                    int py = b.Bottom - 1 - (int)Math.Round(p * (b.Height - 1));
                    if (p > 0.02f && py < top - 1) g.FillRectangle(brush, x, py, barW, 1);
                }
            }
        }

        private void DrawSpectrumLine(Graphics g, Pen pen, Brush brush, Rectangle b, bool fill)
        {
            int count = Math.Max(4, b.Width / 2);
            Point[] points = new Point[count + 2];
            for (int i = 0; i < count; i++)
            {
                int x = b.X + (i * (b.Width - 1)) / Math.Max(1, count - 1);
                int y = b.Bottom - 1 - (int)Math.Round(SpectrumAt(i, count) * (b.Height - 1));
                points[i] = new Point(x, y);
            }
            points[count] = new Point(b.Right - 1, b.Bottom - 1);
            points[count + 1] = new Point(b.X, b.Bottom - 1);
            SmoothingMode old = g.SmoothingMode;
            if (renderingForG19) g.SmoothingMode = SmoothingMode.AntiAlias;
            if (fill) g.FillPolygon(brush, points);
            else g.DrawLines(pen, points.Take(count).ToArray());
            g.SmoothingMode = old;
        }

        private void DrawSpectrumRadial(Graphics g, Pen pen, Brush brush, Rectangle b)
        {
            int size = Math.Min(b.Width, b.Height);
            float cx = b.X + b.Width / 2f, cy = b.Y + b.Height / 2f;
            float inner = size * 0.22f, outer = size / 2f - 0.5f;
            int count = Math.Max(12, Math.Min(64, size));
            SmoothingMode old = g.SmoothingMode;
            if (renderingForG19) g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < count; i++)
            {
                double a = i * 2 * Math.PI / count - Math.PI / 2;
                float v = SpectrumAt(i < count / 2 ? i * 2 : (count - 1 - i) * 2, count);
                float r = inner + (outer - inner) * v;
                g.DrawLine(pen, cx + (float)Math.Cos(a) * inner, cy + (float)Math.Sin(a) * inner, cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
            }
            float pulse = inner * (0.6f + audio.Bass * 0.4f);
            g.DrawEllipse(pen, cx - pulse, cy - pulse, pulse * 2, pulse * 2);
            g.SmoothingMode = old;
        }

        private void DrawOscilloscope(Graphics g, Pen pen, Rectangle b, int style)
        {
            if (b.Width <= 1 || b.Height <= 1) return;
            int mid = b.Y + b.Height / 2;
            float amplitude = (b.Height / 2f - 0.5f) * Math.Min(4f, visualizerGain * 1.6f);
            int lastX = b.X, lastY = mid;
            if (style == 8 || style == 0) g.DrawLine(pen, b.X, mid, b.Right - 1, mid); // linha central (estilo XP)
            for (int i = 0; i < b.Width; i++)
            {
                float s = waveSamples[(i * waveSamples.Length) / Math.Max(1, b.Width)];
                int y = mid - (int)Math.Round(Math.Max(-1, Math.Min(1, s * amplitude / Math.Max(1, b.Height / 2f))) * (b.Height / 2f - 0.5f));
                y = Math.Max(b.Y, Math.Min(b.Bottom - 1, y));
                int x = b.X + i;
                if (style == 4) g.FillRectangle(pen.Brush, x, y, 1, 1);
                else if (style == 2) g.DrawLine(pen, x, mid, x, y);
                else if (i > 0) g.DrawLine(pen, lastX, lastY, x, y);
                lastX = x;
                lastY = y;
            }
        }

        private void DrawBandMeters(Graphics g, Pen pen, Brush brush, Rectangle b)
        {
            float[] values = { audio.Bass, audio.Mid, audio.Treble };
            string[] labels = { "G", "M", "A" };
            if (b.Width >= b.Height)
            {
                int colW = b.Width / 3;
                for (int i = 0; i < 3; i++)
                {
                    int x = b.X + i * colW;
                    DrawBitmapText(g, labels[i], brush, x, b.Bottom - 5, 1, 4, FontMini);
                    int barH = b.Height - 7;
                    int h = (int)Math.Round(Math.Min(1, values[i] * visualizerGain) * barH);
                    g.DrawRectangle(pen, x + 4, b.Y, colW - 6, barH);
                    if (h > 0) g.FillRectangle(brush, x + 5, b.Y + barH - h + 1, colW - 7, h);
                }
            }
            else
            {
                int rowH = b.Height / 3;
                for (int i = 0; i < 3; i++)
                {
                    int y = b.Y + i * rowH;
                    DrawBitmapText(g, labels[i], brush, b.X, y, 1, 4, FontMini);
                    int w = (int)Math.Round(Math.Min(1, values[i] * visualizerGain) * (b.Width - 5));
                    if (w > 0) g.FillRectangle(brush, b.X + 5, y, w, Math.Max(1, rowH - 2));
                }
            }
        }

        // ------------------------------------------------------------------
        // Formas e icones
        // ------------------------------------------------------------------
        private void DrawShape(Graphics g, LayoutWidget widget, Rectangle b, SolidBrush brush, Palette palette)
        {
            int t = Math.Max(1, Math.Min(8, widget.Thickness));
            Rectangle r = new Rectangle(b.X, b.Y, Math.Max(1, b.Width - 1), Math.Max(1, b.Height - 1));
            SmoothingMode old = g.SmoothingMode;
            bool smooth = renderingForG19 && (widget.Type == "Hexagono" || widget.Type == "Seta" || widget.Type == "Estrela" || widget.Type == "Coracao" || widget.Type == "Triangulo" || widget.Type == "Losango" || widget.Type == "Linha diagonal" || widget.Type == "Retangulo arredondado");
            if (smooth) g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(brush.Color, t) { Alignment = PenAlignment.Inset })
            {
                switch (widget.Type)
                {
                    case "Rectangle":
                        DrawStyledFrame(g, brush, b, widget.Style, t, widget.Fill, palette.Background);
                        break;
                    case "Square":
                        {
                            int s = Math.Min(b.Width, b.Height);
                            DrawStyledFrame(g, brush, new Rectangle(b.X, b.Y, s, s), widget.Style, t, widget.Fill, palette.Background);
                            break;
                        }
                    case "Circle":
                        DrawStyledCircle(g, brush, r, widget.Style, widget.Fill, t);
                        break;
                    case "Hexagono": DrawHexagon(g, brush, r, widget.Fill, t); break;
                    case "Seta": DrawArrow(g, brush, r, widget.Fill, t, widget.Style); break;
                    case "Grade de pontos": DrawDotGrid(g, brush, b, widget.Style); break;
                    case "Retangulo arredondado":
                        using (GraphicsPath path = RoundedRect(r, Math.Max(2, Math.Min(r.Width, r.Height) / 3)))
                        {
                            if (widget.Fill) g.FillPath(brush, path); else g.DrawPath(pen, path);
                        }
                        break;
                    case "Triangulo":
                        DrawPolygon(g, brush, pen, widget.Fill, new[] { new PointF(r.X + r.Width / 2f, r.Y), new PointF(r.Right, r.Bottom), new PointF(r.X, r.Bottom) });
                        break;
                    case "Losango":
                        DrawPolygon(g, brush, pen, widget.Fill, new[] { new PointF(r.X + r.Width / 2f, r.Y), new PointF(r.Right, r.Y + r.Height / 2f), new PointF(r.X + r.Width / 2f, r.Bottom), new PointF(r.X, r.Y + r.Height / 2f) });
                        break;
                    case "Estrela":
                        {
                            PointF[] pts = new PointF[10];
                            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
                            for (int i = 0; i < 10; i++)
                            {
                                double a = -Math.PI / 2 + i * Math.PI / 5;
                                float rr = i % 2 == 0 ? 1f : 0.42f;
                                pts[i] = new PointF(cx + (float)Math.Cos(a) * r.Width / 2f * rr, cy + (float)Math.Sin(a) * r.Height / 2f * rr);
                            }
                            DrawPolygon(g, brush, pen, widget.Fill, pts);
                            break;
                        }
                    case "Coracao":
                        using (GraphicsPath heart = HeartPath(r))
                        {
                            if (widget.Fill) g.FillPath(brush, heart); else g.DrawPath(pen, heart);
                        }
                        break;
                    case "Linha horizontal": DrawStyledLine(g, brush, b, false, widget.Style, t); break;
                    case "Linha vertical": DrawStyledLine(g, brush, b, true, widget.Style, t); break;
                    case "Linha diagonal":
                        using (Pen line = new Pen(brush.Color, t))
                        {
                            if (widget.Fill) g.DrawLine(line, r.X, r.Bottom, r.Right, r.Y); else g.DrawLine(line, r.X, r.Y, r.Right, r.Bottom);
                        }
                        break;
                    case "Moldura dupla":
                        DrawThickRect(g, brush, b, 1);
                        if (b.Width > 6 && b.Height > 6) DrawThickRect(g, brush, Rectangle.Inflate(b, -2, -2), 1);
                        break;
                    case "Divisor pontilhado":
                        DrawStyledLine(g, brush, b, false, widget.Style == 0 ? 1 : widget.Style, t);
                        break;
                    case "Padrao xadrez":
                        for (int y = 0; y < b.Height; y++)
                        {
                            for (int x = (y % 2); x < b.Width; x += 2) g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
                        }
                        if (widget.Fill) DrawThickRect(g, brush, b, 1);
                        break;
                }
            }
            g.SmoothingMode = old;
        }

        private static void DrawThickRect(Graphics g, Brush brush, Rectangle b, int t)
        {
            t = Math.Max(1, Math.Min(t, Math.Min(b.Width, b.Height) / 2 + 1));
            g.FillRectangle(brush, b.X, b.Y, b.Width, t);
            g.FillRectangle(brush, b.X, b.Bottom - t, b.Width, t);
            g.FillRectangle(brush, b.X, b.Y, t, b.Height);
            g.FillRectangle(brush, b.Right - t, b.Y, t, b.Height);
        }

        private static void DrawPolygon(Graphics g, Brush brush, Pen pen, bool fill, PointF[] points)
        {
            if (fill) g.FillPolygon(brush, points);
            else g.DrawPolygon(pen, points);
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath HeartPath(Rectangle r)
        {
            GraphicsPath path = new GraphicsPath();
            float w = r.Width, h = r.Height, x = r.X, y = r.Y;
            path.AddBezier(x + w / 2, y + h * 0.3f, x + w / 2, y, x, y, x, y + h * 0.3f);
            path.AddBezier(x, y + h * 0.3f, x, y + h * 0.6f, x + w / 2, y + h * 0.8f, x + w / 2, y + h);
            path.AddBezier(x + w / 2, y + h, x + w / 2, y + h * 0.8f, x + w, y + h * 0.6f, x + w, y + h * 0.3f);
            path.AddBezier(x + w, y + h * 0.3f, x + w, y, x + w / 2, y, x + w / 2, y + h * 0.3f);
            path.CloseFigure();
            return path;
        }

        private void DrawPixelIcon(Graphics g, Brush brush, int x, int y, int icon, int scale)
        {
            string[] rows = IconBitmaps[Math.Max(0, Math.Min(IconBitmaps.Length - 1, icon))];
            int s = Math.Max(1, scale);
            for (int row = 0; row < rows.Length; row++)
            {
                for (int col = 0; col < rows[row].Length; col++)
                {
                    if (rows[row][col] == '#') g.FillRectangle(brush, x + col * s, y + row * s, s, s);
                }
            }
        }

        // ------------------------------------------------------------------
        // Imagens e GIFs: quadros pre-escalados, tempo real de cada quadro, dither
        // ------------------------------------------------------------------
        private sealed class ImageFrames
        {
            public Bitmap[] Frames;
            public int[] Delays;
            public int Total;
            public DateTime LastUsed;
        }

        private readonly Dictionary<string, ImageFrames> frameCache = new Dictionary<string, ImageFrames>(StringComparer.OrdinalIgnoreCase);
        private readonly DateTime animationEpoch = DateTime.UtcNow;

        private void DrawImageWidget(Graphics g, LayoutWidget widget, Rectangle bounds, Palette palette)
        {
            string imagePath = ResolveAssetPath(widget.Text);
            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            {
                using (Brush brush = new SolidBrush(palette.Dim))
                {
                    g.DrawRectangle(new Pen(palette.Dim), bounds.X, bounds.Y, Math.Max(1, bounds.Width - 1), Math.Max(1, bounds.Height - 1));
                    DrawBitmapText(g, "IMG?", brush, bounds.X + 2, bounds.Y + 2, 1, bounds.Width, FontMini);
                }
                return;
            }

            // Estilos >= 5 em GIFs antigos (6, 8...) vinham de quando o app ignorava o estilo da imagem:
            // no G510 eles voltam a ser "Original", igual ao app antigo (senão o GIF some no LCD).
            int mode = widget.Style >= 5 ? (renderingForG19 && widget.Style == 5 ? 5 : 0) : Math.Max(0, widget.Style);
            bool colorMode = mode == 0 || (mode == 5 && renderingForG19);
            int fgArgb = palette.Foreground.ToArgb(), bgArgb = palette.Background.ToArgb();
            string key = imagePath + "|" + bounds.Width + "x" + bounds.Height + "|" + (colorMode ? (mode == 5 ? 0 : mode) : mode) + "|" + (widget.Fill ? 1 : 0) + "|" + (colorMode ? 0 : fgArgb ^ bgArgb);
            ImageFrames frames;
            if (!frameCache.TryGetValue(key, out frames))
            {
                frames = LoadImageFrames(imagePath, bounds.Size, colorMode ? 0 : (mode == 5 ? 1 : mode), widget.Fill, palette);
                if (frames == null) return;
                if (frameCache.Count > 40) PruneFrameCache();
                frameCache[key] = frames;
            }
            frames.LastUsed = DateTime.UtcNow;

            int index = 0;
            if (frames.Frames.Length > 1 && frames.Total > 0)
            {
                int t = (int)((DateTime.UtcNow - animationEpoch).TotalMilliseconds % frames.Total);
                for (int i = 0; i < frames.Delays.Length; i++)
                {
                    if (t < frames.Delays[i]) { index = i; break; }
                    t -= frames.Delays[i];
                }
            }

            InterpolationMode oldMode = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(frames.Frames[index], bounds.X, bounds.Y, bounds.Width, bounds.Height);
            g.InterpolationMode = oldMode;
        }

        private void PruneFrameCache()
        {
            foreach (string key in frameCache.OrderBy(p => p.Value.LastUsed).Take(frameCache.Count / 2).Select(p => p.Key).ToList())
            {
                foreach (Bitmap frame in frameCache[key].Frames) frame.Dispose();
                frameCache.Remove(key);
            }
        }

        private void ClearImageCaches()
        {
            foreach (ImageFrames frames in frameCache.Values)
            {
                foreach (Bitmap frame in frames.Frames) frame.Dispose();
            }
            frameCache.Clear();
        }

        private static ImageFrames LoadImageFrames(string path, Size size, int mode, bool keepAspect, Palette palette)
        {
            if (size.Width <= 0 || size.Height <= 0) return null;
            try
            {
                using (Image image = Image.FromFile(path))
                {
                    int count = 1;
                    FrameDimension dimension = null;
                    try
                    {
                        dimension = new FrameDimension(image.FrameDimensionsList[0]);
                        count = Math.Max(1, image.GetFrameCount(dimension));
                    }
                    catch
                    {
                    }
                    count = Math.Min(count, 300);

                    int[] delays = new int[count];
                    try
                    {
                        PropertyItem item = image.GetPropertyItem(0x5100);
                        for (int i = 0; i < count; i++)
                        {
                            int d = BitConverter.ToInt32(item.Value, (i * 4) % item.Value.Length) * 10;
                            delays[i] = d < 20 ? 100 : d;
                        }
                    }
                    catch
                    {
                        for (int i = 0; i < count; i++) delays[i] = 100;
                    }

                    Bitmap[] frames = new Bitmap[count];
                    Rectangle target = new Rectangle(0, 0, size.Width, size.Height);
                    if (keepAspect)
                    {
                        float ratio = Math.Min(size.Width / (float)image.Width, size.Height / (float)image.Height);
                        int w = Math.Max(1, (int)(image.Width * ratio)), h = Math.Max(1, (int)(image.Height * ratio));
                        target = new Rectangle((size.Width - w) / 2, (size.Height - h) / 2, w, h);
                    }

                    for (int i = 0; i < count; i++)
                    {
                        if (dimension != null && count > 1) image.SelectActiveFrame(dimension, i);
                        Bitmap frame = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
                        using (Graphics fg = Graphics.FromImage(frame))
                        {
                            fg.Clear(mode == 0 ? Color.Transparent : Color.Black);
                            fg.InterpolationMode = mode == 0 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                            fg.PixelOffsetMode = PixelOffsetMode.Half;
                            fg.DrawImage(image, target);
                        }
                        if (mode != 0) ToOneBit(frame, mode, palette);
                        frames[i] = frame;
                    }

                    return new ImageFrames { Frames = frames, Delays = delays, Total = delays.Sum() };
                }
            }
            catch
            {
                return null;
            }
        }

        // Converte para 2 cores do tema: 1=limiar, 2=dither, 3=invertido, 4=dither invertido.
        private static void ToOneBit(Bitmap bitmap, int mode, Palette palette)
        {
            int w = bitmap.Width, h = bitmap.Height;
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int[] px = new int[w * h];
                for (int y = 0; y < h; y++) Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), px, y * w, w);
                float[] lum = new float[w * h];
                for (int i = 0; i < px.Length; i++)
                {
                    int c = px[i];
                    int a = (c >> 24) & 255, r = (c >> 16) & 255, gg = (c >> 8) & 255, b = c & 255;
                    lum[i] = (r * 0.299f + gg * 0.587f + b * 0.114f) * a / 255f;
                }
                bool invert = mode == 3 || mode == 4;
                bool dither = mode == 2 || mode == 4;
                int on = palette.Foreground.ToArgb(), off = palette.Background.ToArgb();
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        float v = lum[i];
                        // mesmo corte do LCD (60) para não apagar GIFs escuros; o pontilhado usa o meio-termo
                        bool lit = v >= (dither ? 110 : 60);
                        if (dither)
                        {
                            float err = v - (lit ? 255 : 0);
                            if (x + 1 < w) lum[i + 1] += err * 7 / 16f;
                            if (y + 1 < h)
                            {
                                if (x > 0) lum[i + w - 1] += err * 3 / 16f;
                                lum[i + w] += err * 5 / 16f;
                                if (x + 1 < w) lum[i + w + 1] += err * 1 / 16f;
                            }
                        }
                        if (invert) lit = !lit;
                        px[i] = lit ? on : off;
                    }
                }
                for (int y = 0; y < h; y++) Marshal.Copy(px, y * w, IntPtr.Add(data.Scan0, y * data.Stride), w);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }

        private string AssetsPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
        }

        private string ImportAssetFile(string sourcePath)
        {
            try
            {
                Directory.CreateDirectory(AssetsPath());
                string safeName = Path.GetFileName(sourcePath);
                string dest = Path.Combine(AssetsPath(), safeName);
                if (!string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(sourcePath, dest, true);
                }
                return Path.Combine("Assets", safeName);
            }
            catch
            {
                return sourcePath;
            }
        }

        private string ResolveAssetPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return path;
            try
            {
                if (File.Exists(path)) return path;
                string appRelative = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
                if (File.Exists(appRelative)) return appRelative;
                string assetByName = Path.Combine(AssetsPath(), Path.GetFileName(path));
                if (File.Exists(assetByName)) return assetByName;
            }
            catch
            {
            }
            return path;
        }

        // ------------------------------------------------------------------
        // G19 (320x240 colorido)
        // ------------------------------------------------------------------
        internal static readonly string[] G19ModeItems = { "Painel completo (relógio + página + espectro)", "Só a página, ampliada no centro", "Só a página, esticada na tela toda", "Tela inteira (editável, itens próprios do G19)" };
        internal const int G19FullMode = 3;
        internal const int G19LogicalHeight = 120;   // 160 x 120 lógicos = 320 x 240 no G19
        private bool renderingG19Full;

        private Bitmap RenderColorFrame()
        {
            const int W = LcdWorkerShared.ColorWidth, H = LcdWorkerShared.ColorHeight;
            Bitmap bitmap = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            Palette palette = Palette.For(theme);
            renderingForG19 = true;
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.Clear(palette.Background);
                    if (g19Mode == G19FullMode)
                    {
                        // tela inteira: espaço lógico 160x120 ampliado 2x. Sem itens do G19 nesta página,
                        // mostra os itens do G510 no meio (assim nada fica vazio).
                        g19LayoutRect = new Rectangle(0, 0, W, H);
                        bool own = PageHasG19Widgets(page);
                        GraphicsState fs = g.Save();
                        g.ScaleTransform(W / 160f, H / (float)G19LogicalHeight);
                        g.SetClip(new Rectangle(0, 0, 160, G19LogicalHeight), CombineMode.Replace);
                        if (!own) g.TranslateTransform(0, (G19LogicalHeight - 43) / 2f);
                        renderingG19Full = own;
                        try { RenderLayoutInto(g, palette, false); }
                        finally { renderingG19Full = false; }
                        g.Restore(fs);
                        return bitmap;
                    }
                    Rectangle layoutRect;
                    if (g19Mode == 2) layoutRect = new Rectangle(0, 0, W, H);
                    else if (g19Mode == 1) layoutRect = new Rectangle(0, (H - 86) / 2, W, 86);
                    else layoutRect = new Rectangle(0, 62, W, 86);
                    g19LayoutRect = layoutRect;

                    if (g19Mode == 0) DrawG19Panel(g, palette, layoutRect);

                    GraphicsState state = g.Save();
                    g.SetClip(layoutRect);
                    g.TranslateTransform(layoutRect.X, layoutRect.Y);
                    g.ScaleTransform(layoutRect.Width / 160f, layoutRect.Height / 43f);
                    g.SetClip(new Rectangle(0, 0, 160, 43), CombineMode.Intersect);
                    RenderLayoutInto(g, palette, g19Mode != 0);
                    g.Restore(state);

                    
                }
            }
            finally
            {
                renderingForG19 = false;
            }
            return bitmap;
        }

        private void RenderLayoutInto(Graphics g, Palette palette, bool clearBackground)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
            if (clearBackground)
            {
                using (Brush bg = new SolidBrush(palette.Background)) g.FillRectangle(bg, 0, 0, 160, 43);
            }
            using (Pen dimPen = new Pen(palette.Dim))
            using (Pen brightPen = new Pen(palette.Foreground))
            using (Brush fg = new SolidBrush(palette.Foreground))
            using (Brush dim = new SolidBrush(palette.Dim))
            using (Font tiny = new Font("Lucida Console", 6.0f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                if (page != LcdPage.Notification) DrawCustomLayout(g, fg, dim, brightPen, dimPen, tiny);
                else DrawLcdNotification(g, fg, dim, brightPen, dimPen);
            }
        }

        private void DrawG19Panel(Graphics g, Palette palette, Rectangle layoutRect)
        {
            const int W = LcdWorkerShared.ColorWidth, H = LcdWorkerShared.ColorHeight;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using (LinearGradientBrush back = new LinearGradientBrush(new Rectangle(0, 0, W, H), Blend(palette.Background, palette.Accent, 0.10f), palette.Background, 90f))
            {
                g.FillRectangle(back, 0, 0, W, H);
            }

            DateTime now = DateTime.Now;
            CultureInfo pt = Lang.Culture;
            using (Font big = new Font("Segoe UI Light", 34f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font small = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font tiny = new Font("Segoe UI Semibold", 10f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush fg = new SolidBrush(palette.Foreground))
            using (Brush dim = new SolidBrush(palette.Dim))
            using (Brush accent = new SolidBrush(palette.Accent))
            using (Pen line = new Pen(Color.FromArgb(120, palette.Dim)))
            {
                g.DrawString(now.ToString("HH:mm"), big, fg, 6, 4);
                SizeF clock = g.MeasureString(now.ToString("HH:mm"), big);
                g.DrawString(now.ToString("ss"), small, accent, 6 + clock.Width - 6, 28);
                string date = Capitalize(now.ToString("dddd", pt));
                string day = Lang.English ? now.ToString("MMMM d", pt) : now.ToString("dd 'de' MMMM", pt);
                StringFormat right = new StringFormat { Alignment = StringAlignment.Far };
                g.DrawString(date, small, fg, new RectangleF(120, 10, W - 128, 18), right);
                g.DrawString(day, small, dim, new RectangleF(120, 27, W - 128, 18), right);
                g.DrawLine(line, 8, layoutRect.Y - 6, W - 8, layoutRect.Y - 6);
                g.DrawLine(line, 8, layoutRect.Bottom + 5, W - 8, layoutRect.Bottom + 5);
                g.DrawString(PageName(page).ToUpperInvariant(), tiny, dim, new RectangleF(0, layoutRect.Y - 19, W - 8, 14), right);

                // espectro colorido
                Rectangle spec = new Rectangle(8, layoutRect.Bottom + 12, W - 16, H - layoutRect.Bottom - 34);
                int count = 48;
                float barW = spec.Width / (float)count;
                using (LinearGradientBrush bars = new LinearGradientBrush(new Rectangle(spec.X, spec.Y - 1, spec.Width, spec.Height + 2), palette.Accent2, palette.Accent, 90f))
                {
                    for (int i = 0; i < count; i++)
                    {
                        float v = SpectrumAt(i, count);
                        float h = Math.Max(1, v * spec.Height);
                        g.FillRectangle(bars, spec.X + i * barW + 1, spec.Bottom - h, barW - 2, h);
                        float p = PeakAt(i, count);
                        if (p > 0.03f) g.FillRectangle(fg, spec.X + i * barW + 1, spec.Bottom - p * spec.Height - 2, barW - 2, 2);
                    }
                }

                // linha de status
                string[] labels = { "CPU", "RAM", "GPU", system.CpuTemperature > 0 ? "TEMP" : "NET" };
                string[] values =
                {
                    system.Cpu.ToString("0") + "%", system.Memory.ToString("0") + "%", system.Gpu.ToString("0") + "%",
                    system.CpuTemperature > 0 ? system.CpuTemperature.ToString("0") + "°C" : FormatRate(system.NetworkInKbps)
                };
                float colW = (W - 16) / 4f;
                for (int i = 0; i < 4; i++)
                {
                    float x = 8 + i * colW;
                    g.DrawString(labels[i], tiny, dim, x, H - 17);
                    g.DrawString(values[i], tiny, fg, x + 30, H - 17);
                }
            }
            g.SmoothingMode = SmoothingMode.None;
        }
    }

    /// <summary>Historico circular para os graficos.</summary>
    internal sealed class HistoryBuffer
    {
        private readonly float[] values;
        private int pos;
        private int count;

        public HistoryBuffer(int size)
        {
            values = new float[size];
        }

        public void Push(float value)
        {
            values[pos] = value;
            pos = (pos + 1) % values.Length;
            count = Math.Min(values.Length, count + 1);
        }

        public float[] Last(int n)
        {
            n = Math.Max(1, Math.Min(values.Length, n));
            float[] result = new float[n];
            for (int i = 0; i < n; i++)
            {
                int back = n - i;
                result[i] = back > count ? 0 : values[(pos - back + values.Length) % values.Length];
            }
            return result;
        }
    }
}
