using System;
using System.Drawing;
using System.Linq;

namespace LCDControlStudio
{
    /// <summary>
    /// Efeitos de tela cheia no estilo do "Fogo do som": desenhados com pontilhado ordenado (Bayer 4x4)
    /// para simular tons de cinza no LCD monocromático, e reagindo ao áudio em tempo real.
    /// </summary>
    public sealed partial class MainForm
    {
        private static readonly int[,] Bayer4 =
        {
            { 0, 8, 2, 10 },
            { 12, 4, 14, 6 },
            { 3, 11, 1, 9 },
            { 15, 7, 13, 5 }
        };

        // true quando o pixel deve acender para o nível de brilho (0..1)
        private static bool Lit(int x, int y, double level)
        {
            if (level <= 0) return false;
            if (level >= 1) return true;
            return (Bayer4[y & 3, x & 3] + 0.5) / 16.0 < level;
        }

        private double EffectTime { get { return (DateTime.UtcNow - animationEpoch).TotalSeconds; } }
        private double effectPhase;
        private DateTime lastEffectTick = DateTime.UtcNow;

        // Fase que anda mais rápido quando a música está forte.
        private double AudioPhase()
        {
            DateTime now = DateTime.UtcNow;
            double dt = Math.Min(0.1, (now - lastEffectTick).TotalSeconds);
            lastEffectTick = now;
            effectPhase += dt * (0.6 + Math.Min(1.5, audio.Peak * visualizerGain * 2.2));
            return effectPhase;
        }

        // ---------------- Oceano: ondas em camadas que sobem com o grave ----------------
        private void DrawOcean(Graphics g, SolidBrush brush, Rectangle b)
        {
            double t = AudioPhase();
            float bass = Math.Min(1f, audio.Bass * visualizerGain), mid = Math.Min(1f, audio.Mid * visualizerGain), treble = Math.Min(1f, audio.Treble * visualizerGain);
            double level = 0.42 + bass * 0.30;
            for (int x = 0; x < b.Width; x++)
            {
                double wave = Math.Sin(x * 0.09 + t * 2.1) * (2 + bass * 6) + Math.Sin(x * 0.23 - t * 3.3) * (1 + mid * 3) + Math.Sin(x * 0.51 + t * 5.0) * treble * 1.5;
                int crest = (int)Math.Round(b.Height * (1 - level) + wave);
                crest = Math.Max(1, Math.Min(b.Height - 1, crest));
                for (int y = crest; y < b.Height; y++)
                {
                    double depth = (y - crest) / (double)Math.Max(1, b.Height - crest);
                    double shade = y == crest ? 1 : 0.30 + depth * 0.75;
                    if (Lit(x, y, shade)) g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
                }
                // espuma: respingos acima da crista quando os agudos batem
                if (treble > 0.35 && ((x * 7 + (int)(t * 20)) % 11) == 0) g.FillRectangle(brush, b.X + x, b.Y + Math.Max(0, crest - 2 - (int)(treble * 3)), 1, 1);
            }
            // onda de fundo, mais clara e mais lenta
            for (int x = 0; x < b.Width; x += 2)
            {
                int far = (int)Math.Round(b.Height * (1 - level - 0.16) + Math.Sin(x * 0.05 - t * 1.2) * (2 + bass * 3));
                if (far > 0 && far < b.Height) g.FillRectangle(brush, b.X + x, b.Y + far, 1, 1);
            }
        }

        // ---------------- Plasma: padrão líquido que acelera e acende com a música ----------------
        private void DrawPlasma(Graphics g, SolidBrush brush, Rectangle b)
        {
            double t = AudioPhase() * 1.6;
            double energy = Math.Min(1, audio.Peak * visualizerGain * 1.4);
            double cx = b.Width / 2.0 + Math.Sin(t * 0.7) * b.Width * 0.3, cy = b.Height / 2.0 + Math.Cos(t * 0.5) * b.Height * 0.3;
            for (int y = 0; y < b.Height; y++)
            {
                for (int x = 0; x < b.Width; x++)
                {
                    double dx = x - cx, dy = (y - cy) * 2;
                    double v = Math.Sin(x * 0.08 + t) + Math.Sin(y * 0.17 - t * 1.3) + Math.Sin((x + y) * 0.06 + t * 0.7) + Math.Sin(Math.Sqrt(dx * dx + dy * dy) * 0.12 - t * 2);
                    double n = (v + 4) / 8.0; // 0..1
                    // faixas de tom (posterizado): contornos limpos em vez de chuvisco
                    double shade = Math.Floor(Math.Pow(n, 1.5 - energy * 0.8) * 5) / 5.0;
                    if (shade >= 0.8) shade = 1;
                    if (Lit(x, y, shade)) g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
                }
            }
        }

        // ---------------- Chuva digital: colunas que caem mais rápido com o volume ----------------
        private float[] rainHeads;
        private float[] rainSpeeds;
        private int[] rainLengths;

        private void DrawRain(Graphics g, SolidBrush brush, Rectangle b)
        {
            int cols = Math.Max(4, b.Width / 4);
            if (rainHeads == null || rainHeads.Length != cols)
            {
                rainHeads = new float[cols];
                rainSpeeds = new float[cols];
                rainLengths = new int[cols];
                for (int i = 0; i < cols; i++) { rainHeads[i] = (float)fx.NextDouble() * b.Height * 2 - b.Height; rainSpeeds[i] = 0.3f + (float)fx.NextDouble() * 0.6f; rainLengths[i] = 6 + fx.Next(12); }
            }
            float boost = 0.5f + Math.Min(2.5f, audio.Peak * visualizerGain * 3f);
            for (int i = 0; i < cols; i++)
            {
                float band = SpectrumAt(i, cols) * visualizerGain;
                rainHeads[i] += rainSpeeds[i] * boost * (0.8f + band);
                if (rainHeads[i] - rainLengths[i] > b.Height)
                {
                    rainHeads[i] = -fx.Next(b.Height);
                    rainSpeeds[i] = 0.3f + (float)fx.NextDouble() * 0.6f;
                    rainLengths[i] = 6 + fx.Next(14);
                }
                int x = b.X + i * 4 + 1;
                int head = (int)rainHeads[i];
                for (int k = 0; k < rainLengths[i]; k++)
                {
                    int y = head - k;
                    if (y < 0 || y >= b.Height) continue;
                    double shade = 1 - k / (double)rainLengths[i];
                    if (k == 0) g.FillRectangle(brush, x - 1, b.Y + y, 3, 1);
                    else if (Lit(x, y, shade) || (k % 3 == 0 && shade > 0.4)) g.FillRectangle(brush, x, b.Y + y, ((k + i) % 4 == 0) ? 2 : 1, 1);
                }
            }
        }

        // ---------------- Montanhas: o espectro vira uma serra com neblina pontilhada ----------------
        private void DrawMountains(Graphics g, SolidBrush brush, Rectangle b)
        {
            int n = b.Width;
            double t = AudioPhase();
            // serra do fundo: andando devagar, só o contorno pontilhado
            for (int x = 0; x < n; x++)
            {
                double far = 0.55 + 0.18 * Math.Sin((x + t * 6) * 0.045) + 0.08 * Math.Sin((x + t * 6) * 0.13);
                int fy = (int)(b.Height * (1 - far * 0.75));
                if (x % 2 == 0) g.FillRectangle(brush, b.X + x, b.Y + fy, 1, 1);
            }
            // serra da frente: o próprio espectro, suavizado
            for (int x = 0; x < n; x++)
            {
                float v = 0;
                for (int k = -2; k <= 2; k++) v += SpectrumAt(Math.Max(0, Math.Min(n - 1, x + k * 2)), n);
                v = Math.Min(1f, v / 5f * 1.1f + 0.08f);
                int top = (int)Math.Round(b.Height * (1 - v * 0.92));
                for (int y = top; y < b.Height; y++)
                {
                    double depth = (y - top) / (double)Math.Max(1, b.Height - top);
                    if (y == top || Lit(x, y, 0.25 + depth * 0.85)) g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
                }
            }
        }

        // ---------------- Fogos de artifício: foguetes sobem nas batidas e explodem em faíscas ----------------
        private sealed class Spark
        {
            public float X, Y, VX, VY;
            public int Life, MaxLife;
            public bool Rocket;
        }

        private readonly System.Collections.Generic.List<Spark> sparks = new System.Collections.Generic.List<Spark>();
        private DateTime lastFireworkStep = DateTime.UtcNow;
        private DateTime lastLaunch = DateTime.MinValue;
        private float lastFireworkBass;

        private void DrawFireworks(Graphics g, SolidBrush brush, Rectangle b)
        {
            DateTime now = DateTime.UtcNow;
            int steps = Math.Max(1, Math.Min(4, (int)Math.Round((now - lastFireworkStep).TotalMilliseconds / 16.0)));
            lastFireworkStep = now;
            float bass = Math.Min(1f, audio.Bass * visualizerGain);
            float peak = Math.Min(1f, audio.Peak * visualizerGain);

            // lança na batida do grave (ou de vez em quando, para nunca ficar vazio)
            bool beat = bass > 0.30f && bass > lastFireworkBass + 0.06f && (now - lastLaunch).TotalMilliseconds > 180;
            bool idle = (now - lastLaunch).TotalMilliseconds > (peak > 0.05f ? 520 : 700);
            lastFireworkBass = bass * 0.8f + lastFireworkBass * 0.2f;
            if ((beat || idle) && sparks.Count(s => s.Rocket) < 5)
            {
                lastLaunch = now;
                float x = 6 + (float)fx.NextDouble() * (b.Width - 12);
                sparks.Add(new Spark { X = x, Y = b.Height - 1, VX = (float)(fx.NextDouble() - 0.5) * 0.3f, VY = -(0.88f + (float)fx.NextDouble() * 0.24f + bass * 0.08f) * (float)Math.Sqrt(b.Height / 43f), Rocket = true, MaxLife = 200, Life = 200 });
            }

            for (int step = 0; step < steps; step++)
            {
                for (int i = sparks.Count - 1; i >= 0; i--)
                {
                    Spark s = sparks[i];
                    s.X += s.VX;
                    s.Y += s.VY;
                    s.VY += s.Rocket ? 0.018f : 0.022f;
                    s.Life--;
                    if (s.Rocket && (s.VY > -0.15f || s.Y < b.Height * 0.12f))
                    {
                        // explosão
                        int count = 30 + fx.Next(20) + (int)(peak * 16);
                        float power = 0.95f + (float)fx.NextDouble() * 0.7f + peak * 0.5f;
                        for (int k = 0; k < count; k++)
                        {
                            double a = k * Math.PI * 2 / count + fx.NextDouble() * 0.2;
                            float sp = power * (0.45f + (float)fx.NextDouble() * 0.55f);
                            int life = 34 + fx.Next(30);
                            sparks.Add(new Spark { X = s.X, Y = s.Y, VX = (float)Math.Cos(a) * sp * 1.6f, VY = (float)Math.Sin(a) * sp, Life = life, MaxLife = life });
                        }
                        sparks.RemoveAt(i);
                        continue;
                    }
                    if (s.Life <= 0 || s.Y >= b.Height || s.X < -2 || s.X > b.Width + 2) sparks.RemoveAt(i);
                }
            }
            if (sparks.Count > 600) sparks.RemoveRange(0, sparks.Count - 600);

            foreach (Spark s in sparks)
            {
                int x = (int)s.X, y = (int)s.Y;
                if (x < 0 || y < 0 || x >= b.Width || y >= b.Height) continue;
                if (s.Rocket)
                {
                    g.FillRectangle(brush, b.X + x, b.Y + y, 1, 2);
                    if (Lit(x, y + 3, 0.5)) g.FillRectangle(brush, b.X + x, b.Y + y + 3, 1, 1);
                    continue;
                }
                double fade = s.Life / (double)s.MaxLife;
                // rastro curto atrás de cada faísca e brilho piscando no fim
                if (fade > 0.55)
                {
                    g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
                    int tx = (int)(s.X - s.VX * 2), ty = (int)(s.Y - s.VY * 2);
                    if (tx >= 0 && ty >= 0 && tx < b.Width && ty < b.Height && Lit(tx, ty, 0.5)) g.FillRectangle(brush, b.X + tx, b.Y + ty, 1, 1);
                }
                else if (fade > 0.2 ? Lit(x, y, fade * 1.6) : ((s.Life + x) % 4 == 0)) g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
            }
        }

        // ---------------- Túnel: anéis saindo do centro, mais rápidos no grave ----------------
        private void DrawTunnel(Graphics g, SolidBrush brush, Rectangle b)
        {
            double t = AudioPhase() * 1.8;
            double cx = b.Width / 2.0 + Math.Sin(t * 0.4) * 6, cy = b.Height / 2.0 + Math.Cos(t * 0.3) * 3;
            float treble = Math.Min(1f, audio.Treble * visualizerGain);
            for (int y = 0; y < b.Height; y++)
            {
                for (int x = 0; x < b.Width; x++)
                {
                    double dx = (x - cx) / (b.Width / 2.0), dy = (y - cy) / (b.Height / 2.0);
                    double dist = Math.Sqrt(dx * dx + dy * dy) + 0.02;
                    double angle = Math.Atan2(dy, dx);
                    double depth = 1.0 / dist;
                    double ring = (depth * 1.5 - t) % 1.0;
                    if (ring < 0) ring += 1;
                    double stripes = Math.Sin(angle * 8 + t * 0.5);
                    bool band = ring < 0.35 + treble * 0.2;
                    double shade = band ? Math.Min(0.85, dist * 1.1) : (stripes > 0.75 ? dist * 0.35 : 0);
                    if (Lit(x, y, shade)) g.FillRectangle(brush, b.X + x, b.Y + y, 1, 1);
                }
            }
        }
    }
}
