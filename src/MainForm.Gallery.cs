using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace LCDControlStudio
{
    /// <summary>Um quadradinho da galeria: mostra a miniatura ao vivo de um estilo/fonte.</summary>
    internal sealed class GalleryTile : Control
    {
        public Bitmap Thumb;
        public string Caption;
        public bool Selected;
        public int Value;
        public float Zoom = 2;

        public GalleryTile()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 0, 6, 6);
        }

        private bool hover;
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Selected ? Color.FromArgb(30, 70, 46) : hover ? Ui.Border : Ui.Input);
            if (Thumb != null)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                int w = (int)(Thumb.Width * Zoom), h = (int)(Thumb.Height * Zoom);
                g.DrawImage(Thumb, new Rectangle((Width - w) / 2, 4, w, h));
            }
            TextRenderer.DrawText(g, Caption, Font, new Rectangle(2, Height - 18, Width - 4, 16), Selected ? Ui.Accent : Ui.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            if (Selected)
            {
                using (Pen p = new Pen(Ui.Accent, 2)) g.DrawRectangle(p, 1, 1, Width - 2, Height - 2);
            }
        }
    }

    public sealed partial class MainForm
    {
        private FlowLayoutPanel gallery;
        private Label galleryTitle;
        private readonly List<GalleryTile> galleryTiles = new List<GalleryTile>();
        private string galleryKind = "";
        private string galleryType = "";
        private readonly System.Windows.Forms.Timer galleryTimer = new System.Windows.Forms.Timer { Interval = 120 };
        private readonly Dictionary<string, Bitmap> paletteThumbs = new Dictionary<string, Bitmap>();
        private DateTime lastPaletteThumbs = DateTime.MinValue;

        // Ordem das fontes na galeria: as pixel (que ficam nítidas no G510) primeiro.
        private static readonly int[] FontGalleryOrder = { 0, 23, 24, 25, 26, 27, 28, 29, 3, 1, 7, 2, 21, 20, 8, 6, 5, 9, 10, 4, 18, 22, 17, 11, 12, 13, 14, 15, 16, 19 };

        private void BuildGallery(Control parent)
        {
            galleryTitle = new Label { Text = "Escolha o visual", ForeColor = Ui.Text, Font = new Font("Segoe UI Semibold", 10F), AutoSize = false, Height = 26, TextAlign = ContentAlignment.BottomLeft };
            parent.Controls.Add(galleryTitle);
            gallery = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, BackColor = Ui.Panel2, Margin = new Padding(0, 0, 0, 8), Padding = Padding.Empty, MaximumSize = new Size(330, 0) };
            parent.Controls.Add(gallery);
            galleryTimer.Tick += delegate { RefreshGalleryThumbs(); };
            galleryTimer.Start();
        }

        /// <summary>Monta as miniaturas para o item selecionado (estilos, fontes, ícones...).</summary>
        private void RebuildGallery(LayoutWidget widget)
        {
            if (gallery == null) return;
            string kind;
            int[] values;
            string[] captions;
            if (widget == null)
            {
                kind = "";
                values = new int[0];
                captions = new string[0];
            }
            else if (IsTextWidget(widget.Type))
            {
                kind = "font";
                values = FontGalleryOrder;
                captions = values.Select(v => Lang.T(FontItems[v])).ToArray();
            }
            else
            {
                string[] styles = StyleItemsFor(widget.Type);
                kind = styles == null ? "" : "style";
                values = styles == null ? new int[0] : Enumerable.Range(0, styles.Length).ToArray();
                if (styles != null && UsesOffsetStyles(widget.Type))
                {
                    // 0 = desenho original; os outros viram 100, 101, 102...
                    values = Enumerable.Range(0, styles.Length).Select(v => v == 0 ? 0 : 99 + v).ToArray();
                }
                captions = (styles ?? new string[0]).Select(Lang.T).ToArray();
            }

            if (kind == galleryKind && widget != null && widget.Type == galleryType && galleryTiles.Count == values.Length)
            {
                RefreshGallerySelection();
                RefreshGalleryThumbs();
                return;
            }

            galleryKind = kind;
            galleryType = widget == null ? "" : widget.Type;
            gallery.SuspendLayout();
            foreach (GalleryTile tile in galleryTiles)
            {
                if (tile.Thumb != null) tile.Thumb.Dispose();
                tile.Dispose();
            }
            galleryTiles.Clear();
            gallery.Controls.Clear();
            galleryTitle.Visible = values.Length > 0;
            galleryTitle.Text = Lang.T(kind == "font" ? "Escolha a fonte" : widget != null && widget.Type == "Icone" ? "Escolha o ícone" : "Escolha o visual");
            gallery.Visible = values.Length > 0;

            int maxW = Math.Max(120, gallery.MaximumSize.Width > 0 ? gallery.MaximumSize.Width : 320);
            for (int i = 0; i < values.Length; i++)
            {
                var tile = new GalleryTile { Value = values[i], Caption = captions[i], Font = new Font("Segoe UI", 8F) };
                int value = values[i];
                tile.Click += delegate
                {
                    if (galleryKind == "font") EditSelected(w => w.FontFace = value, false);
                    else EditSelected(w => w.Style = value, false);
                    RefreshGallerySelection();
                    LoadSelectedWidgetIntoEditorQuiet();
                };
                galleryTiles.Add(tile);
                gallery.Controls.Add(tile);
            }
            gallery.ResumeLayout();
            RefreshGalleryThumbs();
            RefreshGallerySelection();
        }

        private void LoadSelectedWidgetIntoEditorQuiet()
        {
            LayoutWidget w = SelectedWidget();
            if (w == null) return;
            bool was = updatingEditor;
            updatingEditor = true;
            if (widgetStyle.Items.Count > w.Style && w.Style >= 0) widgetStyle.SelectedIndex = w.Style;
            if (w.FontFace >= 0 && w.FontFace < widgetFont.Items.Count) widgetFont.SelectedIndex = w.FontFace;
            updatingEditor = was;
        }

        private void RefreshGallerySelection()
        {
            LayoutWidget w = SelectedWidget();
            foreach (GalleryTile tile in galleryTiles)
            {
                bool sel = w != null && (galleryKind == "font" ? w.FontFace == tile.Value
                    : UsesOffsetStyles(w.Type) && tile.Value == 0 ? w.Style < 100 : w.Style == tile.Value);
                if (tile.Selected != sel) { tile.Selected = sel; tile.Invalidate(); }
            }
        }

        private void RefreshGalleryThumbs()
        {
            if (galleryTiles.Count > 0 && editPanel != null && editPanel.Visible && sections["Editor"].Visible && WindowState != FormWindowState.Minimized)
            {
                LayoutWidget w = SelectedWidget();
                if (w == null) return;
                int width = Math.Max(150, (editPanel.ClientSize.Width - editPanel.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4));
                gallery.MaximumSize = new Size(width + 6, 0);
                foreach (GalleryTile tile in galleryTiles)
                {
                    LayoutWidget c = w.Clone();
                    if (galleryKind == "font")
                    {
                        c.FontFace = tile.Value;
                        if (c.Type == "Texto" && string.IsNullOrWhiteSpace(c.Text)) c.Text = "Texto";
                    }
                    else c.Style = tile.Value;
                    if (c.Anim == 3) c.Anim = 0;
                    Bitmap thumb = RenderWidgetThumb(c);
                    float zoom = Math.Min(3, Math.Max(1, (float)Math.Floor((width - 8) / (float)thumb.Width)));
                    if (thumb.Width * zoom > width - 8) zoom = (width - 8) / (float)thumb.Width;
                    if (c.Type == "Icone") zoom = 3;
                    int tileW = c.Type == "Icone" ? 64 : (int)Math.Ceiling(thumb.Width * zoom) + 10;
                    if (tileW < 96 && c.Type != "Icone") tileW = 96;
                    tileW = Math.Min(width, tileW);
                    int tileH = (int)Math.Ceiling(thumb.Height * zoom) + 26;
                    if (tile.Width != tileW || tile.Height != tileH) tile.Size = new Size(tileW, tileH);
                    Bitmap old = tile.Thumb;
                    tile.Thumb = thumb;
                    tile.Zoom = zoom;
                    if (old != null) old.Dispose();
                    tile.Invalidate();
                }
            }

            // miniaturas da lista "Adicionar"
            if (addPanel != null && addPanel.Visible && sections["Editor"].Visible && (DateTime.UtcNow - lastPaletteThumbs).TotalMilliseconds > 250)
            {
                lastPaletteThumbs = DateTime.UtcNow;
                foreach (object item in widgetPalette.Items)
                {
                    WidgetDef def = item as WidgetDef;
                    if (def == null) continue;
                    LayoutWidget sample = CreateWidget(def.Id, 0, 0);
                    if (def.Id == "Imagem/GIF") continue;
                    if (def.Id == "Texto") sample.Text = "Ola";
                    if (def.Id == "Moldura com titulo") sample.Text = "CPU";
                    if (def.Id == "Icone") sample.Scale = 2;
                    Bitmap thumb = RenderWidgetThumb(sample);
                    Bitmap old;
                    if (paletteThumbs.TryGetValue(def.Id, out old)) old.Dispose();
                    paletteThumbs[def.Id] = thumb;
                }
                widgetPalette.Invalidate();
            }
        }

        /// <summary>Desenha um item sozinho num bitmap (para miniaturas).</summary>
        private Bitmap RenderWidgetThumb(LayoutWidget widget)
        {
            LayoutWidget c = widget.Clone();
            c.Width = Math.Max(1, Math.Min(160, c.Width));
            c.Height = Math.Max(1, Math.Min(43, c.Height));
            c.X = 2;
            c.Y = 2;
            c.Rotation = 0;
            Bitmap bmp = new Bitmap(c.Width + 4, c.Height + 4, PixelFormat.Format32bppArgb);
            Palette palette = Palette.For(theme);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                g.Clear(palette.Background);
                Color ink = InkColor(c, palette);
                if (c.Ink == 2) ink = palette.Foreground;
                try
                {
                    using (SolidBrush inkBrush = new SolidBrush(ink))
                    using (Pen inkPen = new Pen(ink))
                    using (Pen inkDim = new Pen(c.Ink == 0 ? palette.Dim : ink))
                    {
                        DrawWidget(g, c, WidgetBounds(c), inkBrush, inkPen, inkDim, palette);
                    }
                }
                catch
                {
                }
            }
            return bmp;
        }

        /// <summary>Teste visual: desenha todos os estilos numa folha PNG (LCDCS_DUMP_STYLES=caminho.png).</summary>
        internal void DumpStyleSheet(string path)
        {
            Random rnd = new Random(3);
            for (int i = 0; i < spectrum.Length; i++)
            {
                spectrum[i] = (float)Math.Max(0.05, Math.Min(1, 0.85 - i / (double)spectrum.Length * 0.6 + rnd.NextDouble() * 0.25));
                spectrumPeaks[i] = Math.Min(1, spectrum[i] + 0.12f);
            }
            for (int i = 0; i < waveSamples.Length; i++) waveSamples[i] = (float)(Math.Sin(i * 0.18) * 0.3 + Math.Sin(i * 0.05) * 0.15);

            List<KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>> cells = new List<KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>>();
            Palette palette = Palette.For(theme);
            for (int s = 0; s < BarStyleItemsV2.Length; s++)
            {
                int style = s;
                LayoutWidget w = new LayoutWidget { Type = "RAM barra", Style = style, Width = 70, Height = 7, Thickness = 1 };
                cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("barra " + s + " " + BarStyleItemsV2[s], (g, br, r) =>
                {
                    using (Pen p = new Pen(br.Color)) DrawAnyBar(g, p, br, palette.Background, new Rectangle(r.X, r.Y, 70, 7), 0.62f, w);
                    LayoutWidget v = w.Clone();
                    using (Pen p = new Pen(br.Color)) DrawAnyBar(g, p, br, palette.Background, new Rectangle(r.X + 76, r.Y - 6, 7, 22), 0.62f, v);
                }));
            }
            for (int s = 0; s < SpectrumStyleItems.Length; s++)
            {
                int style = s;
                cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("espectro " + s + " " + SpectrumStyleItems[s], (g, br, r) => DrawSpectrumStyled(g, br, palette.Background, new Rectangle(r.X, r.Y - 6, 90, 20), style, false)));
            }
            for (int s = 0; s < WaveStyleItems.Length; s++)
            {
                int style = s;
                cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("onda " + s + " " + WaveStyleItems[s], (g, br, r) => DrawWaveStyled(g, br, new Rectangle(r.X, r.Y - 6, 90, 20), style)));
            }
            for (int s = 0; s < LineStyleItems.Length; s++)
            {
                int style = s;
                cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("linha " + s + " " + LineStyleItems[s], (g, br, r) => DrawStyledLine(g, br, new Rectangle(r.X, r.Y, 90, 5), false, style, 1)));
            }
            for (int s = 0; s < FrameStyleItems.Length; s++)
            {
                int style = s;
                cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("moldura " + s + " " + FrameStyleItems[s], (g, br, r) => DrawStyledFrame(g, br, new Rectangle(r.X, r.Y - 6, 60, 20), style, 1, false, palette.Background)));
            }
            for (int s = 0; s < TitleStyleItems.Length; s++)
            {
                LayoutWidget w = new LayoutWidget { Type = "Moldura com titulo", Style = s, Text = "CPU", Width = 70, Height = 20 };
                cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("titulo " + s, (g, br, r) => DrawTitleFrame(g, br, palette.Background, new Rectangle(r.X, r.Y - 6, 70, 20), w)));
            }
            foreach (int face in FontGalleryOrder.Take(9))
            {
                LayoutWidget w = new LayoutWidget { Type = "Texto", Text = "Hora 12:34", FontFace = face, Scale = 1, Width = 100, Height = 9 };
                cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("fonte " + FontItems[face], (g, br, r) => { w.X = r.X; w.Y = r.Y - 2; DrawWidgetText(g, "Hora 12:34", br, w); }));
            }
            cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("fogo", (g, br, r) => { for (int k = 0; k < 30; k++) DrawFire(g, new SolidBrush(palette.Background), new Rectangle(r.X, r.Y - 6, 90, 20), 1); DrawFire(g, br, new Rectangle(r.X, r.Y - 6, 90, 20), 1); }));
            for (int s = 0; s < NeedleStyleItems.Length; s++)
            {
                int style = s;
                cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("vu " + s + " " + NeedleStyleItems[s], (g, br, r) => DrawNeedleVuPair(g, br, palette.Background, new Rectangle(r.X, r.Y - 8, 100, 22), style)));
            }
            cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("matriz", (g, br, r) => DrawDotMatrix(g, br, new Rectangle(r.X, r.Y - 6, 90, 20), 0)));
            cells.Add(new KeyValuePair<string, Action<Graphics, SolidBrush, Rectangle>>("icones", (g, br, r) => { for (int k = 0; k < IconBitmaps.Length && k < 10; k++) DrawPixelIcon(g, br, r.X + k * 10, r.Y - 4, k, 1); }));

            int cellW = 110, cellH = 26, cols = 4, scale = 3;
            int rows = (cells.Count + cols - 1) / cols;
            using (Bitmap sheet = new Bitmap(cols * cellW * scale, rows * (cellH * scale + 14)))
            using (Graphics sg = Graphics.FromImage(sheet))
            using (SolidBrush fg = new SolidBrush(palette.Foreground))
            using (Font label = new Font("Segoe UI", 9f))
            {
                sg.Clear(Color.FromArgb(30, 30, 30));
                for (int i = 0; i < cells.Count; i++)
                {
                    using (Bitmap cell = new Bitmap(cellW, cellH))
                    using (Graphics g = Graphics.FromImage(cell))
                    {
                        g.Clear(palette.Background);
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        try { cells[i].Value(g, fg, new Rectangle(4, 10, cellW - 8, cellH - 12)); } catch (Exception ex) { sg.DrawString(ex.Message, label, Brushes.Red, 0, 0); }
                        int cx = (i % cols) * cellW * scale, cy = (i / cols) * (cellH * scale + 14);
                        sg.InterpolationMode = InterpolationMode.NearestNeighbor;
                        sg.PixelOffsetMode = PixelOffsetMode.Half;
                        sg.DrawImage(cell, new Rectangle(cx, cy + 14, cellW * scale - 6, cellH * scale - 2));
                        sg.DrawString(cells[i].Key, label, Brushes.White, cx, cy);
                    }
                }
                sheet.Save(path, ImageFormat.Png);
            }
        }

        private void DrawPaletteItemWithThumb(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool hover = e.Index == hoverPaletteIndex;
            Graphics g = e.Graphics;
            using (Brush back = new SolidBrush(hover ? Ui.Border : Ui.Input)) g.FillRectangle(back, e.Bounds);
            using (Pen sep = new Pen(Ui.Panel2)) g.DrawLine(sep, e.Bounds.X, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            WidgetDef def = widgetPalette.Items[e.Index] as WidgetDef;
            if (def == null) return;

            Rectangle thumbArea = new Rectangle(e.Bounds.X + 6, e.Bounds.Y + 4, 118, e.Bounds.Height - 8);
            Bitmap thumb;
            if (paletteThumbs.TryGetValue(def.Id, out thumb))
            {
                float zoom = Math.Min(thumbArea.Width / (float)thumb.Width, thumbArea.Height / (float)thumb.Height);
                if (zoom >= 1) zoom = (float)Math.Floor(Math.Min(zoom, 3));
                int w = (int)(thumb.Width * zoom), h = (int)(thumb.Height * zoom);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(thumb, new Rectangle(thumbArea.X + (thumbArea.Width - w) / 2, thumbArea.Y + (thumbArea.Height - h) / 2, w, h));
            }
            else
            {
                TextRenderer.DrawText(g, "IMG", widgetPalette.Font, thumbArea, Ui.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            Rectangle textArea = new Rectangle(thumbArea.Right + 8, e.Bounds.Y, e.Bounds.Right - thumbArea.Right - 10, e.Bounds.Height);
            TextRenderer.DrawText(g, def.ToString(), widgetPalette.Font, textArea, hover ? Ui.Accent : Ui.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.WordBreak);
        }
    }
}
