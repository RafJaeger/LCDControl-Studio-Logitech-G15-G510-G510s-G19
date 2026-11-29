using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace LCDControlStudio
{
    /// <summary>
    /// Variações visuais pensadas para o LCD 160x43 do G510: barras, espectros, ondas,
    /// linhas, molduras e efeitos de áudio. Os estilos antigos (0-15) continuam iguais.
    /// </summary>
    public sealed partial class MainForm
    {
        // ------------------------------------------------------------------
        // Listas de estilos (o índice é salvo no perfil)
        // ------------------------------------------------------------------
        internal static readonly string[] BarStyleItemsV2 =
        {
            // 0-15: redesenhados (substituem os antigos nos mesmos índices)
            "Moldura arredondada", "Fina (LCDSirReal)", "Sólida com trilho", "Listras", "Bolinhas", "Neon", "Ponta brilhante", "Duas metades",
            "Chanfrada", "Dentes", "Fio com ponto", "Trilho duplo", "Tracinhos", "Medidor de carro", "Pontilhada", "Espelhada",
            // 16+: novos
            "Moldura + cheia", "Moldura + blocos", "Blocos LED", "LED com apagados", "Cápsula", "Régua", "Degradê pontilhado",
            "Listras diagonais", "Termômetro", "Bateria", "Controle deslizante", "Escada", "Onda animada", "Com marcador de pico",
            "Do centro", "Pontilhada fina", "Setas", "Crescente", "Dupla", "Valor dentro"
        };

        internal static readonly string[] SpectrumStyleItems =
        {
            "Padrão", "Fino", "Sólido", "LED segmentado", "Só o topo", "Picos flutuantes", "Contorno", "Com picos",
            "Pontilhado + topo", "Denso", "Degraus", "Com reflexo", "Colunas largas", "Linhas", "Blocos", "Arranha-céus"
        };

        internal static readonly string[] WaveStyleItems =
        {
            "Linha com eixo", "Linha", "Preenchida", "Espelhada", "Pontos", "Barras", "Eco duplo", "Grossa", "XP clássico"
        };

        internal static readonly string[] LineStyleItems =
        {
            "Sólida", "Pontilhada", "Tracejada", "Traço e ponto", "Ondulada", "Zigue-zague", "Dupla", "Esmaecendo nas pontas", "Tracejado andando"
        };

        internal static readonly string[] FrameStyleItems =
        {
            "Linha", "Pontilhada", "Cantoneiras", "Tracejada", "Com sombra", "Cantos cortados", "Dupla", "Tracejado andando"
        };

        internal static readonly string[] CircleStyleItems =
        {
            "Linha", "Pontilhado", "Anel duplo", "Alvo", "Radar girando", "Pulsando com o grave"
        };

        internal static readonly string[] TitleStyleItems =
        {
            "Moldura com título", "Cantoneiras com título", "Faixa de título cheia", "Título com linha", "Aba"
        };

        // ------------------------------------------------------------------
        // Barras
        // ------------------------------------------------------------------
        private readonly Dictionary<LayoutWidget, float> barPeaks = new Dictionary<LayoutWidget, float>();
        private readonly Dictionary<LayoutWidget, DateTime> barPeakTimes = new Dictionary<LayoutWidget, DateTime>();

        private void DrawAnyBar(Graphics g, Pen pen, SolidBrush brush, Color background, Rectangle b, float value, LayoutWidget widget)
        {
            value = Math.Max(0, Math.Min(1, value));
            float peak = TrackPeak(widget, value);
            if (b.Height > b.Width + 2)
            {
                // Barra vertical: desenha deitada e gira 90 graus (enche de baixo para cima).
                GraphicsState state = g.Save();
                g.TranslateTransform(b.X, b.Bottom);
                g.RotateTransform(-90);
                DrawFancyBar(g, pen, brush, background, new Rectangle(0, 0, b.Height, b.Width), value, peak, widget.Style, widget);
                g.Restore(state);
                return;
            }
            DrawFancyBar(g, pen, brush, background, b, value, peak, widget.Style, widget);
        }

        private float TrackPeak(LayoutWidget widget, float value)
        {
            float peak;
            DateTime time;
            barPeaks.TryGetValue(widget, out peak);
            barPeakTimes.TryGetValue(widget, out time);
            DateTime now = DateTime.UtcNow;
            if (value >= peak)
            {
                peak = value;
                barPeakTimes[widget] = now;
            }
            else if ((now - time).TotalSeconds > 1.2)
            {
                peak = Math.Max(value, peak - 0.012f);
            }
            barPeaks[widget] = peak;
            if (barPeaks.Count > 400) { barPeaks.Clear(); barPeakTimes.Clear(); }
            return peak;
        }

        private void DrawFancyBar(Graphics g, Pen pen, SolidBrush brush, Color background, Rectangle b, float value, float peak, int style, LayoutWidget widget)
        {
            int w = Math.Max(2, b.Width), h = Math.Max(1, b.Height);
            int x = b.X, y = b.Y;
            using (SolidBrush bg = new SolidBrush(background))
            {
                int fillW = (int)Math.Round(w * value);
                switch (style)
                {
                    case 0: // moldura arredondada: cantos sem pixel, folga de 1px e preenchimento
                        {
                            if (h < 4) { g.FillRectangle(brush, x, y, fillW, h); break; }
                            g.FillRectangle(brush, x + 1, y, w - 2, 1);
                            g.FillRectangle(brush, x + 1, y + h - 1, w - 2, 1);
                            g.FillRectangle(brush, x, y + 1, 1, h - 2);
                            g.FillRectangle(brush, x + w - 1, y + 1, 1, h - 2);
                            int f = (int)Math.Round((w - 4) * value);
                            if (f > 0) g.FillRectangle(brush, x + 2, y + 2, f, Math.Max(1, h - 4));
                            break;
                        }
                    case 1: // fina estilo LCDSirReal: barra de 3px sobre trilho pontilhado
                        {
                            int bh = Math.Min(3, h), by = y + (h - bh) / 2;
                            for (int px = 0; px < w; px += 2) g.FillRectangle(brush, x + px, y + h / 2, 1, 1);
                            if (fillW > 0) g.FillRectangle(brush, x, by, fillW, bh);
                            break;
                        }
                    case 2: // sólida com trilho de pontinhos
                        {
                            if (fillW > 0) g.FillRectangle(brush, x, y, fillW, h);
                            for (int px = fillW + 1; px < w; px += 2)
                                for (int py = (px / 2) % 2; py < h; py += 2) g.FillRectangle(brush, x + px, y + py, 1, 1);
                            break;
                        }
                    case 3: // listras verticais dentro de moldura
                        {
                            DrawThickRect(g, brush, b, 1);
                            int f = (int)Math.Round((w - 4) * value);
                            for (int px = 0; px < f; px += 2) g.FillRectangle(brush, x + 2 + px, y + 2, 1, Math.Max(1, h - 4));
                            break;
                        }
                    case 4: // bolinhas
                        {
                            int d = Math.Max(3, Math.Min(5, h)), step = d + 1, n = Math.Max(1, (w + 1) / step), on = (int)Math.Round(n * value);
                            int oy = y + (h - d) / 2;
                            for (int i = 0; i < n; i++)
                            {
                                int ox = x + i * step;
                                if (i < on)
                                {
                                    g.FillRectangle(brush, ox + 1, oy, d - 2, d);
                                    g.FillRectangle(brush, ox, oy + 1, d, d - 2);
                                }
                                else g.FillRectangle(brush, ox + d / 2, oy + d / 2, 1, 1);
                            }
                            break;
                        }
                    case 5: // neon: barra cheia com contorno "brilhando" afastado 1px
                        {
                            if (h < 5) { g.FillRectangle(brush, x, y, fillW, h); break; }
                            int f = (int)Math.Round((w - 4) * value);
                            if (f > 0)
                            {
                                g.FillRectangle(brush, x + 2, y + 2, f, h - 4);
                                DrawThickRect(g, brush, new Rectangle(x, y, f + 4, h), 1);
                            }
                            for (int px = f + 5; px < w; px += 3) g.FillRectangle(brush, x + px, y + h / 2, 1, 1);
                            break;
                        }
                    case 6: // ponta brilhante: trilho fino e "cabeça" alta no final
                        {
                            int mid = y + h / 2;
                            for (int px = 0; px < w; px += 2) g.FillRectangle(brush, x + px, mid, 1, 1);
                            if (fillW > 0) g.FillRectangle(brush, x, mid - (h > 4 ? 1 : 0), fillW, h > 4 ? 3 : 1);
                            int hx = x + Math.Max(0, Math.Min(w - 2, fillW - 2));
                            g.FillRectangle(brush, hx, y, 2, h);
                            break;
                        }
                    case 7: // duas metades: cheia em cima, pontilhada embaixo
                        {
                            int top = Math.Max(1, (h + 1) / 2);
                            if (fillW > 0) g.FillRectangle(brush, x, y, fillW, top);
                            for (int px = 0; px < fillW; px += 2) for (int py = top + 1; py < h; py += 2) g.FillRectangle(brush, x + px, y + py, 1, 1);
                            if (fillW < w) g.FillRectangle(brush, x + w - 1, y, 1, h);
                            break;
                        }
                    case 8: // chanfrada: ponta em diagonal
                        {
                            for (int py = 0; py < h; py++)
                            {
                                int len = Math.Max(0, fillW - (h - 1 - py));
                                if (len > 0) g.FillRectangle(brush, x, y + py, len, 1);
                            }
                            g.FillRectangle(brush, x, y + h - 1, w, 1);
                            break;
                        }
                    case 9: // dentes (triângulos)
                        {
                            int tooth = Math.Max(3, h);
                            for (int px = 0; px < fillW; px++)
                            {
                                int th = Math.Max(1, (int)Math.Round(h * ((px % tooth) + 1) / (float)tooth));
                                g.FillRectangle(brush, x + px, y + h - th, 1, th);
                            }
                            for (int px = fillW; px < w; px += 2) g.FillRectangle(brush, x + px, y + h - 1, 1, 1);
                            break;
                        }
                    case 10: // fio com ponto
                        {
                            int mid = y + h / 2;
                            g.FillRectangle(brush, x, mid, Math.Max(1, fillW), 1);
                            for (int px = fillW + 2; px < w; px += 4) g.FillRectangle(brush, x + px, mid, 1, 1);
                            int r = Math.Min(3, h);
                            g.FillRectangle(brush, x + Math.Max(0, Math.Min(w - r, fillW - r / 2)), y + (h - r) / 2, r, r);
                            break;
                        }
                    case 11: // trilho duplo com recheio
                        {
                            g.FillRectangle(brush, x, y, w, 1);
                            g.FillRectangle(brush, x, y + h - 1, w, 1);
                            if (h > 4 && fillW > 0) g.FillRectangle(brush, x, y + 2, fillW, h - 4);
                            else if (fillW > 0) g.FillRectangle(brush, x, y, fillW, h);
                            break;
                        }
                    case 12: // tracinhos
                        {
                            for (int px = 0; px < w; px += 5)
                            {
                                if (px < fillW) g.FillRectangle(brush, x + px, y, Math.Min(3, w - px), h);
                                else g.FillRectangle(brush, x + px + 1, y + h - 1, 1, 1);
                            }
                            break;
                        }
                    case 13: // medidor de carro: blocos cada vez mais altos
                        {
                            int n = Math.Max(4, w / 4), on = (int)Math.Round(n * value), bw = Math.Max(2, w / n);
                            for (int i = 0; i < n; i++)
                            {
                                int bh = Math.Max(2, (int)Math.Round(h * (0.35 + 0.65 * (i + 1) / n)));
                                Rectangle r = new Rectangle(x + i * bw, y + h - bh, bw - 1, bh);
                                if (i < on) g.FillRectangle(brush, r);
                                else g.FillRectangle(brush, r.X, y + h - 1, r.Width, 1);
                            }
                            break;
                        }
                    case 14: // pontilhada densa (meio-tom) com borda
                        {
                            DrawThickRect(g, brush, b, 1);
                            int f = (int)Math.Round((w - 2) * value);
                            for (int px = 0; px < f; px++) for (int py = 1; py < h - 1; py++) if ((px + py) % 2 == 0) g.FillRectangle(brush, x + 1 + px, y + py, 1, 1);
                            if (f > 0) g.FillRectangle(brush, x + f, y + 1, 1, Math.Max(1, h - 2));
                            break;
                        }
                    case 15: // espelhada: cresce do centro para os dois lados
                        {
                            int half = w / 2, f = (int)Math.Round(half * value);
                            for (int px = 0; px < w; px += 2) g.FillRectangle(brush, x + px, y + h / 2, 1, 1);
                            if (f > 0) g.FillRectangle(brush, x + half - f, y, f * 2, h);
                            g.FillRectangle(bg, x + half, y, 1, h);
                            break;
                        }
                    case 16: // moldura + cheia
                        {
                            DrawThickRect(g, brush, b, 1);
                            int fill = (int)Math.Round((w - 4) * value);
                            if (fill > 0 && h > 4) g.FillRectangle(brush, x + 2, y + 2, fill, h - 4);
                            else if (fill > 0) g.FillRectangle(brush, x + 1, y + 1, fill, Math.Max(1, h - 2));
                            break;
                        }
                    case 17: // moldura + blocos
                        {
                            DrawThickRect(g, brush, b, 1);
                            int inner = w - 4, blocks = Math.Max(1, (inner + 1) / 3), on = (int)Math.Round(blocks * value);
                            for (int i = 0; i < on; i++) g.FillRectangle(brush, x + 2 + i * 3, y + 2, 2, Math.Max(1, h - 4));
                            break;
                        }
                    case 18: // blocos LED
                    case 19: // LED com apagados
                        {
                            int bw = Math.Max(2, Math.Min(5, h)), gap = 1;
                            int blocks = Math.Max(1, (w + gap) / (bw + gap)), on = (int)Math.Round(blocks * value);
                            for (int i = 0; i < blocks; i++)
                            {
                                Rectangle r = new Rectangle(x + i * (bw + gap), y, bw, h);
                                if (i < on) g.FillRectangle(brush, r);
                                else if (style == 19)
                                {
                                    if (bw >= 3 && h >= 3) DrawThickRect(g, brush, r, 1);
                                    else g.FillRectangle(brush, r.X + r.Width / 2, r.Y + r.Height / 2, 1, 1);
                                }
                            }
                            break;
                        }
                    case 20: // cápsula
                        {
                            using (GraphicsPath track = RoundedRect(new Rectangle(x, y, w - 1, h - 1), Math.Max(1, h / 2)))
                            using (Pen p = new Pen(brush.Color))
                            {
                                g.DrawPath(p, track);
                            }
                            int fill = (int)Math.Round((w - 4) * value);
                            if (fill > 0 && h > 4)
                            {
                                using (GraphicsPath inner = RoundedRect(new Rectangle(x + 2, y + 2, Math.Max(2, fill), h - 5), Math.Max(1, (h - 4) / 2)))
                                {
                                    g.FillPath(brush, inner);
                                }
                            }
                            break;
                        }
                    case 21: // régua
                        {
                            int barH = Math.Max(1, h - 3);
                            int fill = (int)Math.Round(w * value);
                            g.FillRectangle(brush, x, y, fill, barH);
                            for (int i = 0; i <= 10; i++)
                            {
                                int tx = x + (int)Math.Round((w - 1) * i / 10.0);
                                g.FillRectangle(brush, tx, y + h - (i % 5 == 0 ? 3 : 2), 1, i % 5 == 0 ? 3 : 2);
                            }
                            break;
                        }
                    case 22: // degradê pontilhado: mais denso para a direita
                        {
                            int fill = (int)Math.Round(w * value);
                            for (int px = 0; px < fill; px++)
                            {
                                float t = px / (float)Math.Max(1, w);
                                for (int py = 0; py < h; py++)
                                {
                                    bool on = t > 0.66f || (t > 0.33f ? (px + py) % 2 == 0 : (px % 2 == 0 && py % 2 == 0));
                                    if (on) g.FillRectangle(brush, x + px, y + py, 1, 1);
                                }
                            }
                            if (fill > 0) g.FillRectangle(brush, x + fill - 1, y, 1, h);
                            break;
                        }
                    case 23: // listras diagonais
                        {
                            DrawThickRect(g, brush, b, 1);
                            int fill = (int)Math.Round((w - 2) * value);
                            int shift = (animationTick / 3) % 4;
                            for (int px = 0; px < fill; px++)
                            {
                                for (int py = 1; py < h - 1; py++)
                                {
                                    if ((px + py + shift) % 4 < 2) g.FillRectangle(brush, x + 1 + px, y + py, 1, 1);
                                }
                            }
                            break;
                        }
                    case 24: // termômetro
                        {
                            int bulb = Math.Min(h, 9);
                            int tubeH = Math.Max(1, bulb / 2);
                            int ty = y + (h - tubeH) / 2;
                            g.FillEllipse(brush, x, y + (h - bulb) / 2, bulb, bulb);
                            Rectangle tube = new Rectangle(x + bulb - 1, ty - 1, w - bulb + 1, tubeH + 2);
                            DrawThickRect(g, brush, tube, 1);
                            int fill = (int)Math.Round((tube.Width - 2) * value);
                            if (fill > 0) g.FillRectangle(brush, tube.X + 1, ty, fill, tubeH);
                            break;
                        }
                    case 25: // bateria
                        {
                            int nub = Math.Max(2, h / 3);
                            Rectangle body = new Rectangle(x, y, w - 2, h);
                            DrawThickRect(g, brush, body, 1);
                            g.FillRectangle(brush, x + w - 2, y + (h - nub) / 2, 2, nub);
                            int inner = body.Width - 4, cells = Math.Max(1, inner / 4), on = (int)Math.Ceiling(cells * value - 0.05);
                            int cellW = Math.Max(1, (inner - (cells - 1)) / cells);
                            for (int i = 0; i < on; i++) g.FillRectangle(brush, x + 2 + i * (cellW + 1), y + 2, cellW, Math.Max(1, h - 4));
                            break;
                        }
                    case 26: // controle deslizante
                        {
                            int mid = y + h / 2;
                            g.FillRectangle(brush, x, mid, w, 1);
                            for (int px = 0; px < w; px += 2) if (px > (w - 1) * value) g.FillRectangle(bg, x + px, mid, 1, 1);
                            g.FillRectangle(brush, x, mid - 1, (int)((w - 1) * value), 3 > h ? 1 : 3);
                            int knobW = Math.Max(3, Math.Min(5, h));
                            int kx = x + (int)Math.Round((w - knobW) * value);
                            g.FillRectangle(bg, kx - 1, y, knobW + 2, h);
                            DrawThickRect(g, brush, new Rectangle(kx, y, knobW, h), 1);
                            break;
                        }
                    case 27: // escada
                        {
                            int steps = Math.Max(3, w / 4), on = (int)Math.Round(steps * value);
                            int stepW = Math.Max(2, w / steps);
                            for (int i = 0; i < on; i++)
                            {
                                int sh = Math.Max(1, (int)Math.Round(h * (i + 1) / (float)steps));
                                g.FillRectangle(brush, x + i * stepW, y + h - sh, stepW - 1, sh);
                            }
                            break;
                        }
                    case 28: // onda animada no topo
                        {
                            int fill = (int)Math.Round(w * value);
                            double phase = animationTick * 0.25;
                            for (int px = 0; px < fill; px++)
                            {
                                int crest = (int)Math.Round((Math.Sin(phase + px * 0.5) + 1) * 0.5 * Math.Min(2, h - 1));
                                g.FillRectangle(brush, x + px, y + crest, 1, h - crest);
                            }
                            break;
                        }
                    case 29: // com marcador de pico
                        {
                            int barH = Math.Max(1, h);
                            int fill = (int)Math.Round(w * value);
                            for (int px = 0; px < w; px += 2) g.FillRectangle(brush, x + px, y + barH / 2, 1, 1);
                            g.FillRectangle(brush, x, y, fill, barH);
                            int pk = x + Math.Min(w - 2, (int)Math.Round((w - 2) * peak));
                            if (pk > x + fill) g.FillRectangle(brush, pk, y, 2, barH);
                            break;
                        }
                    case 30: // do centro
                        {
                            int half = w / 2, fill = (int)Math.Round(half * value);
                            g.FillRectangle(brush, x + half, y, 1, h);
                            g.FillRectangle(brush, x + half - fill, y + (h > 4 ? 1 : 0), fill * 2 + 1, Math.Max(1, h - (h > 4 ? 2 : 0)));
                            break;
                        }
                    case 31: // pontilhada fina
                        {
                            int fill = (int)Math.Round(w * value);
                            int mid = y + h / 2;
                            for (int px = 0; px < w; px += 2) g.FillRectangle(brush, x + px, mid, 1, 1);
                            g.FillRectangle(brush, x, mid - (h > 2 ? 1 : 0), fill, h > 2 ? 3 : 1);
                            break;
                        }
                    case 32: // setas >>>
                        {
                            // chevrons ">": a ponta fica no meio da altura
                            int half = (h - 1) / 2;
                            int aw = half + 2, count = Math.Max(1, w / (aw + 1)), on = (int)Math.Round(count * value);
                            for (int i = 0; i < count; i++)
                            {
                                int ax = x + i * (aw + 1);
                                if (i < on)
                                {
                                    for (int py = 0; py < h; py++)
                                    {
                                        int d = Math.Abs(py - half);
                                        g.FillRectangle(brush, ax + (half - d), y + py, 2, 1);
                                    }
                                }
                                else
                                {
                                    g.FillRectangle(brush, ax + half, y + half, 1, 1);
                                }
                            }
                            break;
                        }
                    case 33: // crescente (cunha)
                        {
                            int fill = (int)Math.Round(w * value);
                            for (int px = 0; px < w; px++)
                            {
                                int ch = Math.Max(1, (int)Math.Round(h * (px + 1) / (float)w));
                                if (px < fill) g.FillRectangle(brush, x + px, y + h - ch, 1, ch);
                                else if (px % 3 == 0) g.FillRectangle(brush, x + px, y + h - 1, 1, 1);
                            }
                            break;
                        }
                    case 34: // dupla: linha cheia em cima, contorno embaixo
                        {
                            int fill = (int)Math.Round(w * value);
                            int top = Math.Max(1, h / 2 - 1);
                            g.FillRectangle(brush, x, y, fill, top);
                            DrawThickRect(g, brush, new Rectangle(x, y + top + 1, w, Math.Max(2, h - top - 1)), 1);
                            int pk = (int)Math.Round((w - 1) * peak);
                            g.FillRectangle(brush, x + pk, y + top + 1, 1, Math.Max(2, h - top - 1));
                            break;
                        }
                    case 35: // valor dentro (texto recortado)
                        {
                            DrawThickRect(g, brush, b, 1);
                            int fill = (int)Math.Round((w - 2) * value);
                            if (fill > 0) g.FillRectangle(brush, x + 1, y + 1, fill, Math.Max(1, h - 2));
                            string text = ((int)Math.Round(value * 100)) + "%";
                            int font = h >= 9 ? FontPixel : FontMini;
                            int tw = MeasureBitmapText(text, 1, font);
                            int th = font == FontMini ? 5 : 7;
                            int tx = x + (w - tw) / 2, tyy = y + (h - th) / 2;
                            if (h >= 7)
                            {
                                // texto apagado sobre a parte cheia e aceso sobre a vazia
                                GraphicsState st = g.Save();
                                g.SetClip(new Rectangle(x + 1, y, fill, h), CombineMode.Intersect);
                                DrawBitmapText(g, text, bg, tx, tyy, 1, 80, font);
                                g.Restore(st);
                                st = g.Save();
                                g.SetClip(new Rectangle(x + 1 + fill, y, w, h), CombineMode.Intersect);
                                DrawBitmapText(g, text, brush, tx, tyy, 1, 80, font);
                                g.Restore(st);
                            }
                            break;
                        }
                    default:
                        DrawBar(g, pen, x, y, w, h, value);
                        break;
                }
            }
        }

        /// <summary>Itens que mantêm o desenho original nos estilos &lt; 100 e usam o estilo (n - 100) acima disso.</summary>
        internal static bool UsesOffsetStyles(string type)
        {
            return type == "Net in barra" || type == "XP stereo bars" || type == "XP visualizer" || type == "Speaker visualizer";
        }

        private static LayoutWidget StyleOffset(LayoutWidget widget)
        {
            LayoutWidget c = widget.Clone();
            c.Style = Math.Max(0, widget.Style - 100);
            return c;
        }

        internal static readonly string[] NeedleStyleItems = { "Clássico sólido", "Com escala e zona de pico", "Arco que enche", "Barras em leque", "Arco duplo" };
        private readonly float[] needlePeaks = new float[2];
        private readonly float[] needleValues = new float[2];

        // VU de ponteiro sólido (dois mostradores), com a bolinha de pico
        private void DrawNeedleVuPair(Graphics g, SolidBrush brush, Color background, Rectangle b, int style)
        {
            int gap = Math.Max(4, b.Width / 24);
            int w = Math.Max(16, (b.Width - gap) / 2);
            float[] targets = { Math.Min(1, audio.LeftPeak * visualizerGain), Math.Min(1, audio.RightPeak * visualizerGain) };
            for (int i = 0; i < 2; i++)
            {
                // ponteiro com "peso": sobe rápido e desce suave, como um VU de verdade
                float v = needleValues[i] = targets[i] > needleValues[i] ? needleValues[i] + (targets[i] - needleValues[i]) * 0.55f : needleValues[i] + (targets[i] - needleValues[i]) * 0.18f;
                if (v >= needlePeaks[i]) needlePeaks[i] = v; else needlePeaks[i] = Math.Max(v, needlePeaks[i] - 0.006f);

                Rectangle r = new Rectangle(b.X + i * (w + gap), b.Y, w, b.Height);
                float cx = r.X + (r.Width - 1) / 2f, cy = r.Bottom - 1;
                float rx = (r.Width - 1) / 2f, ry = Math.Max(4, r.Height - 2);
                Func<float, float, PointF> pt = (t, k) =>
                {
                    double a = Math.PI + Math.PI * (0.08 + 0.84 * t);
                    return new PointF(cx + (float)Math.Cos(a) * rx * k, cy + (float)Math.Sin(a) * ry * k);
                };
                Action<float, float, float> arc = (from, to, k) =>
                {
                    PointF last = pt(from, k);
                    int steps = Math.Max(8, (int)(rx * 2.2f * (to - from)));
                    using (Pen p = new Pen(brush.Color))
                    {
                        for (int s = 1; s <= steps; s++)
                        {
                            PointF next = pt(from + (to - from) * s / steps, k);
                            g.DrawLine(p, last, next);
                            last = next;
                        }
                    }
                };

                if (style == 2)
                {
                    arc(0, 1, 1);
                    for (float k = 0.80f; k <= 0.94f; k += 0.035f) arc(0, v, k);
                }
                else if (style == 3)
                {
                    arc(0, 1, 1);
                    int rays = 13, on = (int)Math.Round(rays * v);
                    using (Pen p = new Pen(brush.Color))
                    {
                        for (int k = 0; k < rays; k++)
                        {
                            float t = (k + 0.5f) / rays;
                            g.DrawLine(p, pt(t, 0.45f), pt(t, k < on ? 0.88f : 0.52f));
                        }
                    }
                }
                else
                {
                    arc(0, 1, 1);
                    if (style == 4) arc(0, 1, 0.62f);
                    if (style == 1)
                    {
                        arc(0.78f, 1, 0.94f); // zona de pico mais grossa
                        arc(0.78f, 1, 0.90f);
                        using (Pen p = new Pen(brush.Color))
                        {
                            for (int k = 0; k <= 10; k++)
                            {
                                float t = k / 10f;
                                g.DrawLine(p, pt(t, k % 5 == 0 ? 0.74f : 0.84f), pt(t, 0.97f));
                            }
                        }
                    }
                    // ponteiro grosso (2px)
                    using (Pen needle = new Pen(brush.Color, 2f))
                    {
                        PointF tip = pt(v, 0.92f);
                        g.DrawLine(needle, cx, cy, tip.X, tip.Y);
                    }
                }

                // bolinha de pico
                PointF ball = pt(needlePeaks[i], style == 4 ? 0.78f : 0.80f);
                if (needlePeaks[i] > 0.02f || style == 2)
                {
                    g.FillRectangle(brush, ball.X - 1, ball.Y - 2, 3, 5);
                    g.FillRectangle(brush, ball.X - 2, ball.Y - 1, 5, 3);
                }

                // pivô sólido
                if (style != 2)
                {
                    g.FillRectangle(brush, cx - 3, cy - 1, 7, 2);
                    g.FillRectangle(brush, cx - 2, cy - 2, 5, 1);
                }
                g.FillRectangle(brush, r.X, cy, r.Width, 1);
            }
        }

        // ------------------------------------------------------------------
        // Espectro com 16 estilos
        // ------------------------------------------------------------------
        private void DrawSpectrumStyled(Graphics g, SolidBrush brush, Color background, Rectangle b, int style, bool mirror)
        {
            int barW, gap;
            switch (style)
            {
                case 1: barW = 1; gap = 1; break;
                case 2: barW = 3; gap = 0; break;
                case 3: case 14: barW = 3; gap = 1; break;
                case 9: barW = 1; gap = 0; break;
                case 12: barW = 4; gap = 2; break;
                case 15: barW = 5; gap = 1; break;
                default: barW = 2; gap = 1; break;
            }
            int count = Math.Max(4, (b.Width + gap) / (barW + gap));
            int usedW = count * (barW + gap) - gap;
            int x0 = b.X + (b.Width - usedW) / 2;
            int areaH = style == 11 ? Math.Max(2, (b.Height * 2) / 3) : b.Height;
            int baseY = b.Y + areaH;
            int mid = b.Y + b.Height / 2;
            using (SolidBrush bg = new SolidBrush(background))
            {
                for (int i = 0; i < count; i++)
                {
                    float v = SpectrumAt(i, count);
                    int x = x0 + i * (barW + gap);
                    if (mirror)
                    {
                        int hh = Math.Max(style == 4 ? 0 : 1, (int)Math.Round(v * b.Height / 2f));
                        if (style == 4 || style == 5) { g.FillRectangle(brush, x, mid - hh, barW, 1); g.FillRectangle(brush, x, mid + hh, barW, 1); }
                        else if (style == 3 || style == 14) { for (int k = 0; k < hh; k += 3) { g.FillRectangle(brush, x, mid - k - 2, barW, 2); g.FillRectangle(brush, x, mid + k + 1, barW, 2); } }
                        else if (style == 13) { for (int k = -hh; k <= hh; k += 2) g.FillRectangle(brush, x, mid + k, barW, 1); }
                        else g.FillRectangle(brush, x, mid - hh, barW, hh * 2 + 1);
                        continue;
                    }

                    int bh = (int)Math.Round(v * areaH);
                    if (style == 10) bh = (bh / 4) * 4;
                    int top = baseY - bh;
                    float p = PeakAt(i, count);
                    int py = baseY - 1 - (int)Math.Round(p * (areaH - 1));
                    switch (style)
                    {
                        case 3: // LED segmentado
                        case 14: // blocos
                            for (int yy = baseY - 2; yy >= top; yy -= 3) g.FillRectangle(brush, x, yy, barW, 2);
                            break;
                        case 4: // só o topo
                            if (bh > 0) g.FillRectangle(brush, x, top, barW, 1);
                            break;
                        case 5: // picos flutuantes (sem barra)
                            if (p > 0.02f) g.FillRectangle(brush, x, py, barW, 1);
                            if (bh > 0) g.FillRectangle(brush, x, baseY - 1, barW, 1);
                            break;
                        case 6: // contorno
                            if (bh > 1) { g.FillRectangle(brush, x, top, barW, 1); g.FillRectangle(brush, x, top, 1, bh); g.FillRectangle(brush, x + barW - 1, top, 1, bh); }
                            else if (bh > 0) g.FillRectangle(brush, x, top, barW, 1);
                            break;
                        case 8: // pontilhado + topo
                            for (int yy = top; yy < baseY; yy++) for (int xx = 0; xx < barW; xx++) if ((xx + yy) % 2 == 0) g.FillRectangle(brush, x + xx, yy, 1, 1);
                            if (bh > 0) g.FillRectangle(brush, x, top, barW, 1);
                            break;
                        case 11: // com reflexo pontilhado embaixo
                            if (bh > 0) g.FillRectangle(brush, x, top, barW, bh);
                            int refl = Math.Min(b.Bottom - baseY - 1, bh / 2);
                            for (int k = 1; k <= refl; k += 2) g.FillRectangle(brush, x + (k / 2) % barW, baseY + k, 1, 1);
                            break;
                        case 13: // linhas
                            for (int yy = baseY - 1; yy >= top; yy -= 2) g.FillRectangle(brush, x, yy, barW, 1);
                            break;
                        case 15: // arranha-céus com janelas
                            if (bh > 0)
                            {
                                g.FillRectangle(brush, x, top, barW, bh);
                                for (int yy = top + 2; yy < baseY - 1; yy += 3)
                                    for (int xx = 1; xx < barW - 1; xx += 2)
                                        if (((i * 7 + yy * 3 + xx) % 5) != 0) g.FillRectangle(bg, x + xx, yy, 1, 1);
                            }
                            break;
                        default:
                            if (bh > 0) g.FillRectangle(brush, x, top, barW, bh);
                            break;
                    }
                    bool drawPeak = style == 7 || (showPeaks && style != 4 && style != 5);
                    if (drawPeak && p > 0.02f && py < top - 1) g.FillRectangle(brush, x, py, barW, 1);
                }
            }
        }

        // ------------------------------------------------------------------
        // Onda (osciloscópio) com 9 estilos
        // ------------------------------------------------------------------
        private void DrawWaveStyled(Graphics g, SolidBrush brush, Rectangle b, int style)
        {
            if (b.Width <= 1 || b.Height <= 1) return;
            int mid = b.Y + b.Height / 2;
            float half = b.Height / 2f - 0.5f;
            float gain = Math.Min(6f, visualizerGain * 2.2f);
            Func<int, int> sampleY = delegate(int i)
            {
                float s = waveSamples[(i * waveSamples.Length) / Math.Max(1, b.Width)] * gain;
                s = Math.Max(-1, Math.Min(1, s));
                return mid - (int)Math.Round(s * half);
            };
            if (style == 0 || style == 8)
            {
                for (int x = 0; x < b.Width; x += style == 8 ? 1 : 3) g.FillRectangle(brush, b.X + x, mid, 1, 1);
            }
            int lastY = sampleY(0);
            for (int i = 0; i < b.Width; i++)
            {
                int x = b.X + i, y = sampleY(i);
                switch (style)
                {
                    case 2: // preenchida
                        g.FillRectangle(brush, x, Math.Min(mid, y), 1, Math.Abs(y - mid) + 1);
                        break;
                    case 3: // espelhada
                        {
                            int d = Math.Abs(y - mid);
                            g.FillRectangle(brush, x, mid - d, 1, 1);
                            g.FillRectangle(brush, x, mid + d, 1, 1);
                            break;
                        }
                    case 4: // pontos
                        if (i % 2 == 0) g.FillRectangle(brush, x, y, 1, 1);
                        break;
                    case 5: // barras
                        if (i % 3 == 0) g.FillRectangle(brush, x, Math.Min(mid, y), 2, Math.Abs(y - mid) + 1);
                        break;
                    case 6: // eco duplo
                        {
                            int ey = sampleY(Math.Max(0, i - 6));
                            int echo = mid + (ey - mid) / 2;
                            if (i % 2 == 0) g.FillRectangle(brush, x, echo, 1, 1);
                            DrawVLine(g, brush, x, lastY, y);
                            break;
                        }
                    case 7: // grossa
                        DrawVLine(g, brush, x, lastY, y);
                        DrawVLine(g, brush, x, lastY + 1, y + 1);
                        break;
                    default:
                        DrawVLine(g, brush, x, lastY, y);
                        break;
                }
                lastY = y;
            }
        }

        private static void DrawVLine(Graphics g, Brush brush, int x, int y0, int y1)
        {
            int a = Math.Min(y0, y1), c = Math.Max(y0, y1);
            g.FillRectangle(brush, x, a, 1, c - a + 1);
        }

        // ------------------------------------------------------------------
        // Efeitos novos de áudio
        // ------------------------------------------------------------------
        private byte[] fireCells;
        private Size fireSize;
        private readonly Random fx = new Random(7);

        private void DrawFire(Graphics g, SolidBrush brush, Rectangle b, int style)
        {
            int w = Math.Max(4, b.Width), h = Math.Max(4, b.Height);
            if (fireCells == null || fireSize.Width != w || fireSize.Height != h)
            {
                fireCells = new byte[w * h];
                fireSize = new Size(w, h);
            }
            // base alimentada pelo espectro
            for (int x = 0; x < w; x++)
            {
                float v = SpectrumAt(x * 32 / w, 32);
                fireCells[(h - 1) * w + x] = (byte)Math.Min(255, v * 330 + (fx.Next(60)));
            }
            for (int y = 0; y < h - 1; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int sx = Math.Max(0, Math.Min(w - 1, x + fx.Next(3) - 1));
                    int below = fireCells[(y + 1) * w + sx];
                    int decay = fx.Next(3) * (style == 1 ? 14 : 22);
                    fireCells[y * w + x] = (byte)Math.Max(0, below - decay);
                }
            }
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int v = fireCells[y * w + x];
                    // dither ordenado 2x2 para simular brilho no LCD monocromático
                    int threshold = ((x & 1) * 2 + (y & 1)) * 50 + 40;
                    if (v > threshold) g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
                }
            }
        }

        private PointF[] stars;
        private float[] starZ;

        private void DrawStarfield(Graphics g, SolidBrush brush, Rectangle b)
        {
            int n = Math.Max(20, b.Width * b.Height / 60);
            if (stars == null || stars.Length != n)
            {
                stars = new PointF[n];
                starZ = new float[n];
                for (int i = 0; i < n; i++) { stars[i] = new PointF((float)fx.NextDouble() * 2 - 1, (float)fx.NextDouble() * 2 - 1); starZ[i] = (float)fx.NextDouble(); }
            }
            float speed = 0.008f + audio.Bass * 0.06f * visualizerGain + audio.Peak * 0.02f;
            float cx = b.X + b.Width / 2f, cy = b.Y + b.Height / 2f;
            for (int i = 0; i < n; i++)
            {
                starZ[i] -= speed;
                if (starZ[i] <= 0.02f) { starZ[i] = 1; stars[i] = new PointF((float)fx.NextDouble() * 2 - 1, (float)fx.NextDouble() * 2 - 1); }
                float z = starZ[i];
                int x = (int)(cx + stars[i].X / z * b.Width * 0.25f);
                int y = (int)(cy + stars[i].Y / z * b.Height * 0.25f);
                if (x < b.X || y < b.Y || x >= b.Right || y >= b.Bottom) { starZ[i] = 1; continue; }
                g.FillRectangle(brush, x, y, z < 0.3f ? 2 : 1, z < 0.3f ? 2 : 1);
                if (speed > 0.03f && z < 0.5f)
                {
                    int tx = (int)(cx + stars[i].X / (z + speed * 2) * b.Width * 0.25f);
                    int ty = (int)(cy + stars[i].Y / (z + speed * 2) * b.Height * 0.25f);
                    using (Pen p = new Pen(brush.Color)) g.DrawLine(p, tx, ty, x, y);
                }
            }
        }

        private void DrawDotMatrix(Graphics g, SolidBrush brush, Rectangle b, int style)
        {
            int cell = style == 1 ? 3 : 4;
            int cols = Math.Max(1, b.Width / cell), rows = Math.Max(1, b.Height / cell);
            for (int c = 0; c < cols; c++)
            {
                float v = SpectrumAt(c, cols);
                int lit = (int)Math.Round(v * rows);
                for (int r = 0; r < rows; r++)
                {
                    int x = b.X + c * cell, y = b.Bottom - (r + 1) * cell;
                    if (r < lit) g.FillRectangle(brush, x, y, cell - 1, cell - 1);
                    else g.FillRectangle(brush, x + (cell - 1) / 2, y + (cell - 1) / 2, 1, 1);
                }
            }
        }

        private readonly List<float> shockRings = new List<float>();
        private DateTime lastShock = DateTime.MinValue;
        private float lastBass;

        private void DrawShockwaves(Graphics g, SolidBrush brush, Rectangle b)
        {
            DateTime now = DateTime.UtcNow;
            float bass = audio.Bass * visualizerGain;
            if (bass > 0.35f && bass > lastBass + 0.08f && (now - lastShock).TotalMilliseconds > 140)
            {
                shockRings.Add(0);
                lastShock = now;
            }
            lastBass = bass * 0.9f + lastBass * 0.1f;
            float max = (float)Math.Sqrt(b.Width * b.Width + b.Height * b.Height) / 2;
            float cx = b.X + b.Width / 2f, cy = b.Y + b.Height / 2f;
            using (Pen p = new Pen(brush.Color))
            {
                for (int i = shockRings.Count - 1; i >= 0; i--)
                {
                    shockRings[i] += 1.6f;
                    float r = shockRings[i];
                    if (r > max) { shockRings.RemoveAt(i); continue; }
                    if (r > max * 0.6f) p.DashStyle = DashStyle.Dot; else p.DashStyle = DashStyle.Solid;
                    g.DrawEllipse(p, cx - r * 1.8f, cy - r, r * 3.6f, r * 2);
                }
            }
            float core = 1.5f + bass * 5;
            g.FillEllipse(brush, cx - core, cy - core, core * 2, core * 2);
        }

        private PointF[] particles;
        private PointF[] particleVel;

        private void DrawParticles(Graphics g, SolidBrush brush, Rectangle b)
        {
            int n = Math.Max(16, b.Width / 3);
            if (particles == null || particles.Length != n)
            {
                particles = new PointF[n];
                particleVel = new PointF[n];
                for (int i = 0; i < n; i++) particles[i] = new PointF(b.X + (float)fx.NextDouble() * b.Width, b.Bottom - 1);
            }
            for (int i = 0; i < n; i++)
            {
                float v = SpectrumAt(i * 32 / n, 32) * visualizerGain;
                PointF p = particles[i], vel = particleVel[i];
                if (p.Y >= b.Bottom - 1 && v > 0.25f) vel.Y = -(0.6f + v * 2.4f) * b.Height / 22f;
                vel.Y += 0.18f;
                p.Y = Math.Min(b.Bottom - 1, p.Y + vel.Y);
                if (p.Y < b.Y) { p.Y = b.Y; vel.Y = 0; }
                if (p.Y >= b.Bottom - 1) vel.Y = 0;
                p.X = b.X + (i + 0.5f) * b.Width / n;
                particles[i] = p;
                particleVel[i] = vel;
                g.FillRectangle(brush, (int)p.X, (int)p.Y, 2, 2);
            }
            for (int x = b.X; x < b.Right; x += 2) g.FillRectangle(brush, x, b.Bottom - 1, 1, 1);
        }

        // ------------------------------------------------------------------
        // Linhas, molduras, círculos, títulos
        // ------------------------------------------------------------------
        private void DrawStyledLine(Graphics g, SolidBrush brush, Rectangle b, bool vertical, int style, int thickness)
        {
            int len = vertical ? b.Height : b.Width;
            int t = Math.Max(1, thickness);
            Action<int, int> dot = delegate(int along, int across)
            {
                if (vertical) g.FillRectangle(brush, b.X + across, b.Y + along, t, 1);
                else g.FillRectangle(brush, b.X + along, b.Y + across, 1, t);
            };
            int cross = vertical ? b.Width : b.Height;
            int march = (animationTick / 2) % 6;
            for (int i = 0; i < len; i++)
            {
                switch (style)
                {
                    case 1: if (i % 2 == 0) dot(i, 0); break;
                    case 2: if (i % 6 < 4) dot(i, 0); break;
                    case 3: { int m = i % 8; if (m < 4 || m == 6) dot(i, 0); break; }
                    case 4: dot(i, (int)Math.Round((Math.Sin(i * 0.45) + 1) * 0.5 * Math.Max(0, Math.Min(4, cross - t)))); break;
                    case 5: { int amp = Math.Max(1, Math.Min(4, cross - t)); int p = i % (amp * 2); dot(i, p < amp ? p : amp * 2 - p); break; }
                    case 6: dot(i, 0); dot(i, Math.Max(2, Math.Min(3, cross - 1))); break;
                    case 7:
                        {
                            float edge = Math.Min(i, len - 1 - i) / (float)Math.Max(1, len / 4);
                            if (edge >= 1 || (edge > 0.5f ? i % 2 == 0 : i % 4 == 0)) dot(i, 0);
                            break;
                        }
                    case 8: if ((i + march) % 6 < 3) dot(i, 0); break;
                    default: dot(i, 0); break;
                }
            }
        }

        private void DrawStyledFrame(Graphics g, SolidBrush brush, Rectangle b, int style, int thickness, bool fill, Color background)
        {
            int t = Math.Max(1, thickness);
            if (fill) g.FillRectangle(brush, b);
            using (SolidBrush ink = new SolidBrush(fill ? background : brush.Color))
            {
                SolidBrush use = fill ? ink : brush;
                if (fill && style == 0) return;
                switch (style)
                {
                    case 1: // pontilhada
                    case 3: // tracejada
                    case 7: // tracejado andando
                        {
                            int march = style == 7 ? (animationTick / 2) % 6 : 0;
                            Func<int, bool> on = i => style == 1 ? i % 2 == 0 : (i + march) % 6 < 3;
                            int per = 2 * (b.Width + b.Height);
                            for (int i = 0; i < per; i++)
                            {
                                if (!on(i)) continue;
                                Point p = PerimeterPoint(b, i);
                                g.FillRectangle(use, p.X, p.Y, 1, 1);
                            }
                            break;
                        }
                    case 2: // cantoneiras
                        {
                            int c = Math.Max(3, Math.Min(b.Width, b.Height) / 3);
                            g.FillRectangle(use, b.X, b.Y, c, t); g.FillRectangle(use, b.X, b.Y, t, c);
                            g.FillRectangle(use, b.Right - c, b.Y, c, t); g.FillRectangle(use, b.Right - t, b.Y, t, c);
                            g.FillRectangle(use, b.X, b.Bottom - t, c, t); g.FillRectangle(use, b.X, b.Bottom - c, t, c);
                            g.FillRectangle(use, b.Right - c, b.Bottom - t, c, t); g.FillRectangle(use, b.Right - t, b.Bottom - c, t, c);
                            break;
                        }
                    case 4: // com sombra
                        DrawThickRect(g, use, new Rectangle(b.X, b.Y, b.Width - 1, b.Height - 1), t);
                        g.FillRectangle(use, b.X + 2, b.Bottom - 1, b.Width - 2, 1);
                        g.FillRectangle(use, b.Right - 1, b.Y + 2, 1, b.Height - 2);
                        break;
                    case 5: // cantos cortados
                        {
                            int c = Math.Max(2, Math.Min(4, Math.Min(b.Width, b.Height) / 4));
                            Point[] pts =
                            {
                                new Point(b.X + c, b.Y), new Point(b.Right - 1 - c, b.Y), new Point(b.Right - 1, b.Y + c), new Point(b.Right - 1, b.Bottom - 1 - c),
                                new Point(b.Right - 1 - c, b.Bottom - 1), new Point(b.X + c, b.Bottom - 1), new Point(b.X, b.Bottom - 1 - c), new Point(b.X, b.Y + c)
                            };
                            using (Pen p = new Pen(use.Color, t)) g.DrawPolygon(p, pts);
                            break;
                        }
                    case 6:
                        DrawThickRect(g, use, b, 1);
                        if (b.Width > 6 && b.Height > 6) DrawThickRect(g, use, Rectangle.Inflate(b, -2, -2), 1);
                        break;
                    default:
                        DrawThickRect(g, use, b, t);
                        break;
                }
            }
        }

        private static Point PerimeterPoint(Rectangle b, int i)
        {
            int w = b.Width, h = b.Height;
            if (i < w) return new Point(b.X + i, b.Y);
            i -= w;
            if (i < h) return new Point(b.Right - 1, b.Y + i);
            i -= h;
            if (i < w) return new Point(b.Right - 1 - i, b.Bottom - 1);
            i -= w;
            return new Point(b.X, b.Bottom - 1 - Math.Min(h - 1, i));
        }

        private void DrawStyledCircle(Graphics g, SolidBrush brush, Rectangle r, int style, bool fill, int thickness)
        {
            using (Pen pen = new Pen(brush.Color, Math.Max(1, thickness)) { Alignment = PenAlignment.Inset })
            {
                switch (style)
                {
                    case 1:
                        pen.DashStyle = DashStyle.Dot;
                        g.DrawEllipse(pen, r);
                        break;
                    case 2:
                        g.DrawEllipse(pen, r);
                        if (r.Width > 6) g.DrawEllipse(pen, Rectangle.Inflate(r, -2, -2));
                        break;
                    case 3:
                        for (int k = 0; k < Math.Min(r.Width, r.Height) / 2; k += 3) g.DrawEllipse(pen, Rectangle.Inflate(r, -k, -k));
                        break;
                    case 4: // radar
                        {
                            g.DrawEllipse(pen, r);
                            if (r.Width > 8) { pen.DashStyle = DashStyle.Dot; g.DrawEllipse(pen, Rectangle.Inflate(r, -r.Width / 4, -r.Height / 4)); pen.DashStyle = DashStyle.Solid; }
                            double a = (DateTime.UtcNow.TimeOfDay.TotalSeconds * 2.4) % (Math.PI * 2);
                            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
                            g.DrawLine(pen, cx, cy, cx + (float)Math.Cos(a) * r.Width / 2f, cy + (float)Math.Sin(a) * r.Height / 2f);
                            for (int k = 1; k <= 3; k++)
                            {
                                double ta = a - k * 0.12;
                                if (k < 3) g.FillRectangle(brush, cx + (float)Math.Cos(ta) * r.Width / 3f, cy + (float)Math.Sin(ta) * r.Height / 3f, 1, 1);
                            }
                            break;
                        }
                    case 5: // pulsando com o grave
                        {
                            float k = 0.45f + Math.Min(1f, audio.Bass * visualizerGain) * 0.55f;
                            RectangleF pr = new RectangleF(r.X + r.Width * (1 - k) / 2, r.Y + r.Height * (1 - k) / 2, r.Width * k, r.Height * k);
                            if (fill) g.FillEllipse(brush, pr); else g.DrawEllipse(pen, pr);
                            break;
                        }
                    default:
                        if (fill) g.FillEllipse(brush, r); else g.DrawEllipse(pen, r);
                        break;
                }
            }
        }

        private void DrawTitleFrame(Graphics g, SolidBrush brush, Color background, Rectangle b, LayoutWidget widget)
        {
            string title = string.IsNullOrEmpty(widget.Text) || widget.Text == widget.Type ? "TITULO" : RemoveAccents(Lang.T(widget.Text)).ToUpperInvariant();
            int font = FontMini;
            int tw = MeasureBitmapText(title, 1, font);
            using (SolidBrush bg = new SolidBrush(background))
            {
                switch (widget.Style)
                {
                    case 1: // cantoneiras com título
                        DrawStyledFrame(g, brush, new Rectangle(b.X, b.Y + 2, b.Width, Math.Max(4, b.Height - 2)), 2, 1, false, background);
                        DrawBitmapText(g, title, brush, b.X + (b.Width - tw) / 2, b.Y, 1, b.Width, font);
                        break;
                    case 2: // faixa de título cheia
                        g.FillRectangle(brush, b.X, b.Y, b.Width, 7);
                        DrawBitmapText(g, title, bg, b.X + (widget.Align == 1 ? (b.Width - tw) / 2 : 2), b.Y + 1, 1, b.Width, font);
                        if (b.Height > 8) DrawThickRect(g, brush, new Rectangle(b.X, b.Y, b.Width, b.Height), 1);
                        break;
                    case 3: // título com linha
                        DrawBitmapText(g, title, brush, b.X, b.Y, 1, b.Width, font);
                        for (int x = b.X + tw + 2; x < b.Right; x++) g.FillRectangle(brush, x, b.Y + 2, 1, 1);
                        break;
                    case 4: // aba
                        {
                            int tabW = tw + 6;
                            g.FillRectangle(brush, b.X, b.Y, tabW, 7);
                            DrawBitmapText(g, title, bg, b.X + 3, b.Y + 1, 1, b.Width, font);
                            DrawThickRect(g, brush, new Rectangle(b.X, b.Y + 6, b.Width, Math.Max(3, b.Height - 6)), 1);
                            break;
                        }
                    default: // moldura com título
                        {
                            Rectangle frame = new Rectangle(b.X, b.Y + 2, b.Width, Math.Max(4, b.Height - 2));
                            DrawThickRect(g, brush, frame, 1);
                            int tx = b.X + (widget.Align == 1 ? (b.Width - tw) / 2 : widget.Align == 2 ? b.Width - tw - 4 : 4);
                            g.FillRectangle(bg, tx - 2, b.Y, tw + 4, 5);
                            DrawBitmapText(g, title, brush, tx, b.Y, 1, b.Width, font);
                            break;
                        }
                }
            }
        }

        private void DrawHexagon(Graphics g, SolidBrush brush, Rectangle r, bool fill, int thickness)
        {
            float q = r.Width / 4f;
            PointF[] pts =
            {
                new PointF(r.X + q, r.Y), new PointF(r.Right - q, r.Y), new PointF(r.Right, r.Y + r.Height / 2f),
                new PointF(r.Right - q, r.Bottom), new PointF(r.X + q, r.Bottom), new PointF(r.X, r.Y + r.Height / 2f)
            };
            using (Pen p = new Pen(brush.Color, Math.Max(1, thickness))) DrawPolygon(g, brush, p, fill, pts);
        }

        private void DrawArrow(Graphics g, SolidBrush brush, Rectangle r, bool fill, int thickness, int direction)
        {
            float shaft = Math.Max(1, r.Height / 3f);
            float head = Math.Min(r.Width / 2f, r.Height);
            PointF[] pts =
            {
                new PointF(r.X, r.Y + r.Height / 2f - shaft / 2), new PointF(r.Right - head, r.Y + r.Height / 2f - shaft / 2), new PointF(r.Right - head, r.Y),
                new PointF(r.Right, r.Y + r.Height / 2f), new PointF(r.Right - head, r.Bottom), new PointF(r.Right - head, r.Y + r.Height / 2f + shaft / 2),
                new PointF(r.X, r.Y + r.Height / 2f + shaft / 2)
            };
            if (direction == 1)
            {
                for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(r.X + r.Right - pts[i].X, pts[i].Y);
            }
            using (Pen p = new Pen(brush.Color, Math.Max(1, thickness))) DrawPolygon(g, brush, p, fill, pts);
        }

        private void DrawDotGrid(Graphics g, SolidBrush brush, Rectangle b, int style)
        {
            int step = style == 1 ? 3 : style == 2 ? 4 : 2;
            for (int y = 0; y < b.Height; y += step)
                for (int x = (style == 0 ? (y / step) % 2 : 0); x < b.Width; x += step)
                    g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
        }
    }
}
