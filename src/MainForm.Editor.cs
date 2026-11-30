using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LCDControlStudio
{
    internal sealed class LayoutTemplate
    {
        public string Name;
        public string Description;
        public Action<List<LayoutWidget>> Build;
        public override string ToString() { return Lang.T(Name); }
    }

    public sealed partial class MainForm
    {
        private LayoutWidget clipboardWidget;
        private readonly List<string> undoStack = new List<string>();
        private readonly List<string> redoStack = new List<string>();
        private DateTime lastUndoPush = DateTime.MinValue;
        private bool updatingStartup;

        // ------------------------------------------------------------------
        // Selecao e lista de itens
        // ------------------------------------------------------------------
        private LayoutWidget SelectedWidget()
        {
            return selectedWidgetIndex >= 0 && selectedWidgetIndex < customWidgets.Count ? customWidgets[selectedWidgetIndex] : null;
        }

        private void SyncEditorPageToCurrent()
        {
            if (editorPageSelector.Items.Count == 0 || page == LcdPage.Notification) return;
            updatingEditorPageSelector = true;
            editorPageSelector.SelectedItem = PageName(page);
            updatingEditorPageSelector = false;
        }

        private int SelectedWidgetGlobalIndex()
        {
            int listIndex = widgetList.SelectedIndex;
            if (listIndex >= 0 && listIndex < widgetListIndexes.Count) return widgetListIndexes[listIndex];
            return selectedWidgetIndex;
        }

        private void RefreshWidgetList()
        {
            if (EditingG19Full()) EnsureG19Items(EditorPage());
            bool was = updatingEditor;
            updatingEditor = true;
            widgetList.BeginUpdate();
            widgetList.Items.Clear();
            widgetListIndexes.Clear();
            LcdPage target = EditorPage();
            for (int i = customWidgets.Count - 1; i >= 0; i--)
            {
                LayoutWidget widget = customWidgets[i];
                if (widget.Page != target || widget.G19 != EditingG19Full()) continue;
                widgetListIndexes.Add(i);
                string extra = widget.Type == "Texto" ? "  \"" + Short(widget.Text, 18) + "\"" : widget.Type == "Imagem/GIF" ? "  " + Short(Path.GetFileName(widget.Text ?? ""), 18) : "";
                widgetList.Items.Add(WidgetLabel(widget.Type) + extra + "   (" + widget.X + ", " + widget.Y + ")");
            }
            int listIndex = widgetListIndexes.IndexOf(selectedWidgetIndex);
            widgetList.SelectedIndex = listIndex >= 0 && listIndex < widgetList.Items.Count ? listIndex : -1;
            widgetList.EndUpdate();
            updatingEditor = was;
        }

        private void LoadSelectedWidgetIntoEditor()
        {
            if (updatingEditor) return;
            selectedWidgetIndex = SelectedWidgetGlobalIndex();
            LayoutWidget widget = SelectedWidget();
            ShowEditorMode(widget != null);
            canvas.Invalidate();
            if (widget == null) { RebuildGallery(null); return; }

            updatingEditor = true;
            try
            {
                selectedTitle.Text = Lang.T(WidgetLabel(widget.Type));
                widgetText.Text = widget.Text ?? "";
                LoadGeometryIntoEditor(widget);
                widgetRotation.SelectedItem = NormalizeRotation(widget.Rotation).ToString();

                string[] styles = StyleItemsFor(widget.Type);
                widgetStyle.Items.Clear();
                if (styles != null) widgetStyle.Items.AddRange(styles);
                widgetStyle.SelectedIndex = styles != null && widget.Style >= 0 && widget.Style < styles.Length ? widget.Style : -1;
                fieldStyleLabel.Text = Lang.T(StyleLabelFor(widget.Type));

                widgetFont.SelectedIndex = Math.Max(0, Math.Min(widgetFont.Items.Count - 1, widget.FontFace));
                widgetFontSize.Value = (decimal)Math.Max(0, Math.Min(64, widget.FontSize));
                widgetScale.Value = Math.Max(widgetScale.Minimum, Math.Min(widgetScale.Maximum, Math.Max(1, widget.Scale)));
                widgetAlign.SelectedIndex = Math.Max(0, Math.Min(AlignItems.Length - 1, widget.Align));
                widgetAnim.SelectedIndex = Math.Max(0, Math.Min(AnimItems.Length - 1, widget.Anim));
                widgetInk.SelectedIndex = Math.Max(0, Math.Min(InkItems.Length - 1, widget.Ink));
                widgetThickness.Value = Math.Max(1, Math.Min(8, widget.Thickness));
                widgetFill.Checked = widget.Fill;
            }
            finally
            {
                updatingEditor = false;
            }
            UpdateEditorControlVisibility(widget);
            RebuildGallery(widget);
        }

        private void LoadGeometryIntoEditor(LayoutWidget widget)
        {
            bool was = updatingEditor;
            updatingEditor = true;
            widgetX.Value = Math.Max(widgetX.Minimum, Math.Min(widgetX.Maximum, widget.X));
            widgetY.Value = Math.Max(widgetY.Minimum, Math.Min(widgetY.Maximum, widget.Y));
            widgetWidth.Value = Math.Max(widgetWidth.Minimum, Math.Min(widgetWidth.Maximum, widget.Width));
            widgetHeight.Value = Math.Max(widgetHeight.Minimum, Math.Min(widgetHeight.Maximum, widget.Height));
            updatingEditor = was;
            canvas.Invalidate();
        }

        private static string[] StyleItemsFor(string type)
        {
            if (type == "Imagem/GIF") return ImageModeItems;
            if (type == "Icone") return IconNames;
            if (type.EndsWith("grafico")) return GraphStyleItems;
            if (type.EndsWith("gauge")) return GaugeStyleItems;
            if (type == "Hora grande") return new[] { "HH:MM", "HH:MM com segundos" };
            if (type == "XP oscilloscope") return WaveStyleItems;
            if (type == "Espectro" || type == "Espectro espelhado") return SpectrumStyleItems;
            if (type == "Fogo do som") return new[] { "Chamas baixas", "Chamas altas" };
            if (type == "Matriz de pontos") return new[] { "Pontos de 4px", "Pontos de 3px" };
            if (type == "Linha horizontal" || type == "Linha vertical" || type == "Divisor pontilhado") return LineStyleItems;
            if (type == "Rectangle" || type == "Square") return FrameStyleItems;
            if (type == "Circle") return CircleStyleItems;
            if (type == "Moldura com titulo") return TitleStyleItems;
            if (type == "Seta") return new[] { "Para a direita", "Para a esquerda" };
            if (type == "VU analogico duplo") return NeedleStyleItems;
            if (type == "Net in barra") return new[] { "Ondas animadas (original)" }.Concat(BarStyleItemsV2).ToArray();
            if (type == "XP stereo bars") return new[] { "XP original" }.Concat(BarStyleItemsV2).ToArray();
            if (type == "XP visualizer" || type == "Speaker visualizer") return new[] { "Original" }.Concat(SpectrumStyleItems).ToArray();
            if (type == "Grade de pontos") return new[] { "Xadrez", "Espaçada", "Bem espaçada", "Fina" };
            if (IsBarWidget(type)) return BarStyleItemsV2;
            return null;
        }

        private static string StyleLabelFor(string type)
        {
            if (type == "Imagem/GIF") return "Modo da imagem";
            if (type == "Icone") return "Icone";
            if (type.EndsWith("grafico")) return "Tipo de grafico";
            if (type.EndsWith("gauge")) return "Formato do medidor";
            return "Estilo";
        }

        private void UpdateEditorControlVisibility(LayoutWidget widget)
        {
            bool text = IsTextWidget(widget.Type);
            bool shape = IsShapeWidget(widget.Type);
            bool image = widget.Type == "Imagem/GIF";
            fieldText.Visible = widget.Type == "Texto" || widget.Type == "Musica tocando";
            ((Label)fieldText.Controls[0]).Text = Lang.T(widget.Type == "Musica tocando" ? "Texto quando nada estiver tocando" : "Texto");
            fieldImageButton.Visible = image;
            bool sensor = widget.Type == "Sensor MSI" || widget.Type == "Sensor MSI barra";
            fieldSensor.Visible = sensor;
            if (sensor)
            {
                bool was = updatingEditor;
                updatingEditor = true;
                sensorBox.Items.Clear();
                string[] names = PcInfo.SensorNames();
                if (names.Length == 0) sensorBox.Items.Add(Lang.T("(abra o MSI Afterburner para ver os sensores)"));
                sensorBox.Items.AddRange(names);
                int found = Array.IndexOf(names, widget.Text);
                sensorBox.SelectedIndex = found >= 0 ? found + (names.Length == 0 ? 1 : 0) : (names.Length == 0 ? 0 : -1);
                updatingEditor = was;
            }
            fieldStyle.Visible = false; // a galeria mostra os estilos
            rowFont.Visible = text;
            rowAlignAnim.Visible = text || widget.Type == "Hora grande" || shape || image || widget.Type == "Icone";
            rowInkThickness.Visible = true;
            bool fillable = shape || image || widget.Type == "Espectro linha";
            fieldFill.Visible = fillable;
            widgetFill.Text = Lang.T(image ? "Manter proporcao da imagem" : widget.Type == "Linha diagonal" ? "Inverter direcao" : widget.Type == "Padrao xadrez" ? "Com moldura" : widget.Type == "Espectro linha" ? "Preencher embaixo da linha" : "Preenchido");
            widgetScale.Enabled = text || widget.Type == "Icone";
        }

        private void EditSelected(Action<LayoutWidget> change, bool isText)
        {
            if (updatingEditor) return;
            LayoutWidget widget = SelectedWidget();
            if (widget == null) return;
            PushUndoThrottled();
            change(widget);
            if (widget.Type == "Imagem/GIF") ClearImageCaches();
            MarkProfileDirty();
            ForcePreview();
            RefreshWidgetList();
            if (!isText) UpdateEditorControlVisibility(widget);
        }

        private int RotationValue()
        {
            if (widgetRotation.SelectedItem == null) return 0;
            int value;
            return int.TryParse(widgetRotation.SelectedItem.ToString(), out value) ? NormalizeRotation(value) : 0;
        }

        private void ApplySizePresetToSelected()
        {
            if (updatingEditor || widgetSize.SelectedIndex <= 0) return;
            LayoutWidget widget = SelectedWidget();
            if (widget != null)
            {
                PushUndo();
                switch (widgetSize.SelectedIndex)
                {
                    case 1: widget.Width = 32; widget.Height = 7; break;
                    case 2: widget.Width = 70; widget.Height = 12; break;
                    case 3: widget.Width = 110; widget.Height = 20; break;
                    case 4: widget.X = 0; widget.Width = 160; break;
                    case 5: widget.Width = 48; widget.Height = 30; break;
                    case 6: widget.X = 0; widget.Y = 0; widget.Width = 160; widget.Height = EditorLogicalHeight(); break;
                }
                LoadGeometryIntoEditor(widget);
                MarkProfileDirty();
                ForcePreview();
                RefreshWidgetList();
            }
            updatingEditor = true;
            widgetSize.SelectedIndex = 0;
            updatingEditor = false;
        }

        // ------------------------------------------------------------------
        // Adicionar / remover / camadas
        // ------------------------------------------------------------------
        private void FillPalette()
        {
            string category = currentCategory;
            SyncCategoryButtons();
            widgetPalette.BeginUpdate();
            widgetPalette.Items.Clear();
            foreach (WidgetDef def in Catalog)
            {
                if (def.Category == category) widgetPalette.Items.Add(def);
            }
            widgetPalette.DisplayMember = "Label";
            widgetPalette.EndUpdate();
        }

        private void AddPaletteSelection()
        {
            WidgetDef def = widgetPalette.SelectedItem as WidgetDef;
            if (def == null) return;
            if (def.Id == "Imagem/GIF")
            {
                ImportImageWidget();
                return;
            }
            AddWidgetAt(def.Id, Math.Max(0, (160 - def.W) / 2), Math.Max(0, (EditorLogicalHeight() - def.H) / 2));
        }

        private void AddWidgetAt(string type, int x, int y)
        {
            PushUndo();
            LayoutWidget widget = CreateWidget(type, x, y);
            customWidgets.Add(widget);
            selectedWidgetIndex = customWidgets.Count - 1;
            if (page != widget.Page) OpenPage(widget.Page);
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
            canvas.Focus();
        }

        private LayoutWidget CreateWidget(string type, int x, int y)
        {
            WidgetDef def = FindDef(type);
            LayoutWidget widget = new LayoutWidget
            {
                Type = type,
                Page = EditorPage(),
                G19 = EditingG19Full(),
                X = x,
                Y = y,
                Width = def == null ? 60 : def.W,
                Height = def == null ? 7 : def.H,
                Scale = 1,
                Style = 0,
                FontFace = 0,
                FontSize = 0,
                Rotation = 0,
                Thickness = 1,
                Text = type == "Texto" ? "Seu texto" : type
            };
            if (type == "Hora grande") { widget.Align = 1; }
            if (type == "Musica tocando") { widget.Anim = 1; widget.Text = "Nada tocando"; }
            if (type == "Sensor MSI" || type == "Sensor MSI barra") { string[] names = PcInfo.SensorNames(); widget.Text = names.Length > 0 ? names[0] : ""; }
            if (type == "Icone") { widget.Style = 5; }
            if (type == "XP oscilloscope") { widget.Style = 0; }
            widget.X = Math.Min(widget.X, Math.Max(0, 160 - widget.Width));
            widget.Y = Math.Min(widget.Y, Math.Max(0, EditorLogicalHeight() - widget.Height));
            return widget;
        }

        // ---------------- G19: tela inteira editável ----------------
        /// <summary>Editando a tela inteira do G19 (prévia do G19 + modo "tela inteira").</summary>
        private bool EditingG19Full()
        {
            return previewG19 && g19Mode == G19FullMode;
        }

        private int EditorLogicalHeight()
        {
            return EditingG19Full() ? G19LogicalHeight : 43;
        }

        private bool PageHasG19Widgets(LcdPage target)
        {
            for (int i = 0; i < customWidgets.Count; i++) if (customWidgets[i].Page == target && customWidgets[i].G19) return true;
            return false;
        }

        /// <summary>Se a página ainda não tem itens próprios do G19, copia os do G510 (centralizados) para poder editar a tela toda.</summary>
        private void EnsureG19Items(LcdPage target)
        {
            if (PageHasG19Widgets(target) && !IsPlainG19Copy(target)) return;
            List<LayoutWidget> built = BuildG19Layout(target);
            if (built.Count == 0) return;
            customWidgets.RemoveAll(w => w.Page == target && w.G19);
            customWidgets.AddRange(built);
            MarkProfileDirty();
        }

        /// <summary>Monta a tela completa do G19 para todas as páginas que ainda não têm (ou só têm a cópia simples antiga).</summary>
        private void EnsureAllG19Layouts()
        {
            foreach (object item in PageItems)
            {
                LcdPage p = PageFromName(item.ToString());
                EnsureG19Items(p);
            }
        }

        /// <summary>Cópia simples antiga (itens do G510 só descidos para o meio, sem edição): pode ser trocada pela tela completa.</summary>
        private bool IsPlainG19Copy(LcdPage target)
        {
            List<LayoutWidget> g19 = customWidgets.Where(w => w.Page == target && w.G19).ToList();
            List<LayoutWidget> g510 = customWidgets.Where(w => w.Page == target && !w.G19).ToList();
            if (g19.Count == 0 || g19.Count != g510.Count) return false;
            int offset = (G19LogicalHeight - 43) / 2;
            for (int i = 0; i < g19.Count; i++)
            {
                LayoutWidget a = g19[i], b = g510[i];
                if (a.Type != b.Type || a.X != b.X || a.Y != b.Y + offset || a.Width != b.Width || a.Height != b.Height || a.Text != b.Text) return false;
            }
            return true;
        }

        private static LayoutWidget G19W(LcdPage page, string type, string text, int x, int y, int w, int h, int style = 0, int align = 0)
        {
            return new LayoutWidget { Page = page, G19 = true, Type = type, Text = text, X = x, Y = y, Width = w, Height = h, Scale = 1, Style = style, Align = align, Thickness = 1 };
        }

        /// <summary>
        /// Tela completa do G19 (160x120 lógicos = 320x240) a partir da página do G510:
        /// - página de visual de fundo (fogo, oceano...): o visual ocupa a tela toda e o resto mantém a posição relativa;
        /// - outras: barra de topo (hora, nome, data) + a página do G510 no meio + painel embaixo conforme o grupo.
        /// </summary>
        private List<LayoutWidget> BuildG19Layout(LcdPage target)
        {
            List<LayoutWidget> src = customWidgets.Where(w => w.Page == target && !w.G19).ToList();
            List<LayoutWidget> list = new List<LayoutWidget>();
            if (src.Count == 0) return list;
            bool fullBleed = src.Any(w => w.X <= 2 && w.Width >= 150 && w.Height >= 40);
            if (fullBleed)
            {
                float k = G19LogicalHeight / 43f;
                foreach (LayoutWidget w in src)
                {
                    LayoutWidget c = w.Clone();
                    c.G19 = true;
                    if (w.Height >= 40) { c.Y = 0; c.Height = G19LogicalHeight; }
                    else if (w.Height <= 9) { int cy = (int)Math.Round((w.Y + w.Height / 2f) * k); c.Y = Math.Max(0, cy - w.Height / 2); }
                    else { c.Y = (int)Math.Round(w.Y * k); c.Height = Math.Max(1, (int)Math.Round(w.Height * k)); }
                    list.Add(c);
                }
                return list;
            }

            // barra de topo
            list.Add(G19W(target, "Retangulo arredondado", "", 0, 0, 160, 15));
            list.Add(G19W(target, "Hora", "", 4, 4, 46, 7));
            list.Add(G19W(target, "Data", "", 100, 4, 56, 7, 0, 2));
            // a página do G510, no meio
            foreach (LayoutWidget w in src)
            {
                LayoutWidget c = w.Clone();
                c.G19 = true;
                c.Y += 19;
                list.Add(c);
            }
            list.Add(G19W(target, "Divisor pontilhado", "", 0, 65, 160, 1));
            // painel de baixo
            switch (GroupOf(target))
            {
                case 0: // Sistema: CPU, GPU e RAM
                    string[] titles = { "CPU", "GPU", "RAM" };
                    string[] gauges = { "CPU gauge", "GPU gauge", "RAM gauge" };
                    string[] subs = { "CPU temp", "GPU temp", "RAM %" };
                    for (int i = 0; i < 3; i++)
                    {
                        int x = i * 54;
                        list.Add(G19W(target, "Moldura com titulo", titles[i], x, 68, 52, 52));
                        list.Add(G19W(target, gauges[i], "", x + 11, 78, 30, 30));
                        list.Add(G19W(target, subs[i], "", x + 3, 110, 46, 7, 0, 1));
                    }
                    break;
                case 1: // Hardware e rede
                    list.Add(G19W(target, "Rede grafico", "", 2, 68, 156, 26));
                    list.Add(G19W(target, "Rede download", "", 4, 97, 74, 7));
                    list.Add(G19W(target, "Rede upload", "", 82, 97, 74, 7));
                    list.Add(G19W(target, "CPU grafico", "", 2, 106, 76, 13));
                    list.Add(G19W(target, "GPU grafico", "", 82, 106, 76, 13));
                    break;
                case 2: // Som
                    list.Add(G19W(target, "Espectro", "", 0, 68, 160, 40));
                    list.Add(G19W(target, "VU duplo", "", 5, 111, 150, 7));
                    break;
                default: // Custom
                    list.Add(G19W(target, "Espectro espelhado", "", 0, 68, 160, 40));
                    list.Add(G19W(target, "Musica tocando", "Nada tocando", 4, 111, 152, 7));
                    break;
            }
            return list;
        }

        /// <summary>Começa a tela do G19 com uma cópia dos itens do G510 desta página (centralizados).</summary>
        private void CopyPageToG19()
        {
            LcdPage target = EditorPage();
            List<LayoutWidget> source = customWidgets.Where(w => w.Page == target && !w.G19).ToList();
            if (source.Count == 0) { ShowNotification("G19", Lang.T("Esta página não tem itens para copiar.")); return; }
            if (PageHasG19Widgets(target) &&
                MessageBox.Show(this, Lang.T("Esta página já tem itens na tela do G19. Trocar pelos itens do G510?"), "G19", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            PushUndo();
            customWidgets.RemoveAll(w => w.Page == target && w.G19);
            customWidgets.AddRange(BuildG19Layout(target));
            previewG19 = true;
            g19Mode = G19FullMode;
            SyncOptionControls();
            SyncPreviewButtons();
            selectedWidgetIndex = -1;
            RefreshWidgetList();
            MarkProfileDirty();
            ForcePreview();
        }

        private void ImportImageWidget()
        {
            ImportImageWidget(new Point(45, 10));
        }

        private void ImportImageWidget(Point at)
        {
            string file = AskImageFile();
            if (file == null) return;
            PushUndo();
            LayoutWidget widget = CreateWidget("Imagem/GIF", at.X, at.Y);
            widget.Text = ImportAssetFile(file);
            widget.Width = 70;
            widget.Height = 22;
            try
            {
                using (Image image = Image.FromFile(file))
                {
                    float ratio = Math.Min(160f / image.Width, 43f / image.Height);
                    if (image.Width <= 160 && image.Height <= 43) ratio = 1;
                    widget.Width = Math.Max(4, (int)(image.Width * ratio));
                    widget.Height = Math.Max(4, (int)(image.Height * ratio));
                    widget.X = Math.Max(0, Math.Min(160 - widget.Width, at.X));
                    widget.Y = Math.Max(0, Math.Min(EditorLogicalHeight() - widget.Height, at.Y));
                    widget.Style = image.Width > 160 || image.Height > 43 ? 2 : 0; // fotos grandes ficam melhores pontilhadas
                }
            }
            catch
            {
            }
            customWidgets.Add(widget);
            selectedWidgetIndex = customWidgets.Count - 1;
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
        }

        private void PickImageForSelected()
        {
            LayoutWidget widget = SelectedWidget();
            if (widget == null) return;
            string file = AskImageFile();
            if (file == null) return;
            PushUndo();
            widget.Text = ImportAssetFile(file);
            ClearImageCaches();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
        }

        private string AskImageFile()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = Lang.T("Escolher imagem ou GIF");
                dialog.Filter = Lang.T("Imagens e GIFs|*.png;*.gif;*.bmp;*.jpg;*.jpeg|Todos os arquivos|*.*");
                string assets = AssetsPath();
                if (Directory.Exists(assets)) dialog.InitialDirectory = assets;
                if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName)) return null;
                return dialog.FileName;
            }
        }

        private void RemoveSelectedWidget()
        {
            int index = selectedWidgetIndex;
            if (index < 0 || index >= customWidgets.Count) return;
            PushUndo();
            customWidgets.RemoveAt(index);
            selectedWidgetIndex = -1;
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
        }

        private void DuplicateSelected()
        {
            LayoutWidget widget = SelectedWidget();
            if (widget == null) return;
            PushUndo();
            LayoutWidget copy = widget.Clone();
            copy.X += 4;
            copy.Y += 4;
            customWidgets.Add(copy);
            selectedWidgetIndex = customWidgets.Count - 1;
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
        }

        private void PasteWidget()
        {
            if (clipboardWidget == null) return;
            PushUndo();
            LayoutWidget copy = clipboardWidget.Clone();
            copy.Page = EditorPage();
            copy.G19 = EditingG19Full();
            if (!copy.G19 && copy.Y + copy.Height > 43) copy.Y = Math.Max(0, 43 - copy.Height);
            customWidgets.Add(copy);
            selectedWidgetIndex = customWidgets.Count - 1;
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
            Flash("Item colado em " + PageName(copy.Page));
        }

        private void MoveSelectedLayer(int direction)
        {
            int index = selectedWidgetIndex;
            if (index < 0 || index >= customWidgets.Count) return;
            LayoutWidget widget = customWidgets[index];
            // Move entre itens da mesma pagina.
            List<int> same = Enumerable.Range(0, customWidgets.Count).Where(i => customWidgets[i].Page == widget.Page).ToList();
            int pos = same.IndexOf(index);
            int targetPos = direction > 100 ? same.Count - 1 : direction < -100 ? 0 : Math.Max(0, Math.Min(same.Count - 1, pos + direction));
            if (targetPos == pos) return;
            PushUndo();
            int target = same[targetPos];
            customWidgets.RemoveAt(index);
            customWidgets.Insert(target, widget);
            selectedWidgetIndex = target;
            RefreshWidgetList();
            MarkProfileDirty();
            ForcePreview();
        }

        private void ClearCurrentPage()
        {
            PushUndo();
            LcdPage target = EditorPage();
            customWidgets.RemoveAll(w => w.Page == target);
            selectedWidgetIndex = -1;
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
        }

        private void ShowCopyPageMenu(Control anchor)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            LcdPage source = EditorPage();
            foreach (object item in PageItems)
            {
                LcdPage target = PageFromName(item.ToString());
                if (target == source) continue;
                ToolStripItem entry = menu.Items.Add(item + (HasPageWidgets(target) ? "  (substitui)" : ""));
                entry.Click += delegate
                {
                    PushUndo();
                    customWidgets.RemoveAll(w => w.Page == target);
                    foreach (LayoutWidget w in customWidgets.Where(w => w.Page == source).ToList())
                    {
                        LayoutWidget copy = w.Clone();
                        copy.Page = target;
                        customWidgets.Add(copy);
                    }
                    MarkProfileDirty();
                    Flash("Página copiada para " + PageName(target));
                };
            }
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        // ------------------------------------------------------------------
        // Desfazer / refazer
        // ------------------------------------------------------------------
        private string Snapshot()
        {
            return selectedWidgetIndex + "\n" + string.Join("\n", customWidgets.Select(SerializeWidget).ToArray());
        }

        private void RestoreSnapshot(string snapshot)
        {
            string[] lines = snapshot.Split('\n');
            customWidgets.Clear();
            for (int i = 1; i < lines.Length; i++)
            {
                LayoutWidget w = ParseWidget(lines[i]);
                if (w != null) customWidgets.Add(w);
            }
            selectedWidgetIndex = Math.Min(customWidgets.Count - 1, ParseInt(lines[0], -1));
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
        }

        private void PushUndo()
        {
            undoStack.Add(Snapshot());
            if (undoStack.Count > 80) undoStack.RemoveAt(0);
            redoStack.Clear();
            lastUndoPush = DateTime.UtcNow;
        }

        // Agrupa edicoes seguidas (digitar, setas) em um unico passo de desfazer.
        private void PushUndoThrottled()
        {
            if ((DateTime.UtcNow - lastUndoPush).TotalMilliseconds > 900) PushUndo();
            lastUndoPush = DateTime.UtcNow;
        }

        private void Undo()
        {
            if (undoStack.Count == 0) { Flash("Nada para desfazer"); return; }
            redoStack.Add(Snapshot());
            string s = undoStack[undoStack.Count - 1];
            undoStack.RemoveAt(undoStack.Count - 1);
            RestoreSnapshot(s);
            Flash("Desfeito");
        }

        private void Redo()
        {
            if (redoStack.Count == 0) return;
            undoStack.Add(Snapshot());
            string s = redoStack[redoStack.Count - 1];
            redoStack.RemoveAt(redoStack.Count - 1);
            RestoreSnapshot(s);
            Flash("Refeito");
        }

        // ------------------------------------------------------------------
        // Modelos
        // ------------------------------------------------------------------
        private static LayoutWidget T(string type, string text, int x, int y, int w, int h, int style = 0, int font = 0, int scale = 1, int align = 0, int anim = 0, int ink = 0, bool fill = false, int thickness = 1)
        {
            return new LayoutWidget { Type = type, Text = text, X = x, Y = y, Width = w, Height = h, Style = style, FontFace = font, Scale = scale, Align = align, Anim = anim, Ink = ink, Fill = fill, Thickness = thickness };
        }

        private static readonly LayoutTemplate[] Templates =
        {
            new LayoutTemplate { Name = "Relógio gigante", Description = "Hora enorme, com segundos e a data embaixo.", Build = l =>
            {
                l.Add(T("Hora grande", "", 0, 1, 160, 29, 1, 0, 1, 1));
                l.Add(T("Data extenso", "", 0, 35, 160, 7, 0, FontMini, 1, 1));
            } },
            new LayoutTemplate { Name = "Relógio de ponteiros + data", Description = "Relógio de ponteiros, hora digital, dia da semana e data.", Build = l =>
            {
                l.Add(T("Relogio analogico", "", 3, 1, 41, 41));
                l.Add(T("Hora:min", "", 52, 4, 100, 14, 0, 0, 2));
                l.Add(T("Dia da semana", "", 52, 23, 100, 7));
                l.Add(T("Data", "", 52, 33, 100, 7, 0, 0, 1, 0, 0, 1));
            } },
            new LayoutTemplate { Name = "Monitor gamer (FPS + medidores)", Description = "FPS grande, temperaturas e medidores circulares de CPU e GPU.", Build = l =>
            {
                l.Add(T("FPS texto", "", 2, 2, 80, 14, 0, 0, 2));
                l.Add(T("CPU temp", "", 2, 22, 70, 7));
                l.Add(T("GPU temp", "", 2, 32, 70, 7));
                l.Add(T("Texto", "CPU", 88, 0, 30, 5, 0, FontMini, 1, 1));
                l.Add(T("CPU gauge", "", 86, 7, 34, 34, 0, 0, 1, 0, 0, 0, false, 2));
                l.Add(T("Texto", "GPU", 124, 0, 34, 5, 0, FontMini, 1, 1));
                l.Add(T("GPU gauge", "", 124, 7, 34, 34, 0, 0, 1, 0, 0, 0, false, 2));
            } },
            new LayoutTemplate { Name = "Gráficos de CPU e RAM", Description = "Histórico dos últimos minutos de CPU e RAM, com rede e hora embaixo.", Build = l =>
            {
                l.Add(T("CPU texto", "", 0, 0, 60, 5, 0, FontMini));
                l.Add(T("RAM texto", "", 82, 0, 60, 5, 0, FontMini));
                l.Add(T("CPU grafico", "", 0, 7, 78, 27, 1));
                l.Add(T("RAM grafico", "", 82, 7, 78, 27, 0));
                l.Add(T("Rede download", "", 0, 37, 80, 5, 0, FontMini));
                l.Add(T("Hora", "", 100, 37, 60, 5, 0, FontMini, 1, 2));
            } },
            new LayoutTemplate { Name = "Espectro tela cheia", Description = "Espectro do som ocupando a tela inteira, com picos.", Build = l =>
            {
                l.Add(T("Espectro", "", 0, 0, 160, 43, 0));
            } },
            new LayoutTemplate { Name = "Espectro + relógio", Description = "Hora e data no topo e espectro grande embaixo.", Build = l =>
            {
                l.Add(T("Hora", "", 2, 1, 50, 7));
                l.Add(T("Data extenso", "", 90, 1, 68, 7, 0, 0, 1, 2));
                l.Add(T("Divisor pontilhado", "", 0, 10, 160, 1));
                l.Add(T("Espectro", "", 0, 12, 160, 31, 3));
            } },
            new LayoutTemplate { Name = "Espectro espelhado com hora", Description = "Espectro espelhado com a hora num quadrinho no meio.", Build = l =>
            {
                l.Add(T("Espectro espelhado", "", 0, 0, 160, 43, 9));
                l.Add(T("Rectangle", "", 54, 14, 52, 15, 0, 0, 1, 0, 0, 2, true));
                l.Add(T("Rectangle", "", 55, 15, 50, 13, 0, 0, 1, 0, 0, 0, false));
                l.Add(T("Hora:min", "", 55, 18, 50, 7, 0, 0, 1, 1));
            } },
            new LayoutTemplate { Name = "Onda do som + VU", Description = "Forma de onda do som e VU estéreo embaixo.", Build = l =>
            {
                l.Add(T("XP oscilloscope", "", 0, 0, 160, 31, 0));
                l.Add(T("VU digital", "", 0, 35, 160, 7, 1));
            } },
            new LayoutTemplate { Name = "Player de música", Description = "Música tocando (Spotify, YouTube...), espectro e volume do Windows.", Build = l =>
            {
                l.Add(T("Icone", "", 1, 0, 8, 8, 5));
                l.Add(T("Musica tocando", "Nada tocando", 12, 1, 147, 7, 0, 0, 1, 0, 1));
                l.Add(T("Espectro", "", 0, 10, 160, 23, 3));
                l.Add(T("Icone", "", 0, 35, 8, 8, 4));
                l.Add(T("Volume Windows", "", 11, 36, 50, 5, 0, FontMini));
                l.Add(T("Volume Windows barra", "", 62, 36, 97, 5, 2));
            } },
            new LayoutTemplate { Name = "Rede", Description = "Download e upload em tempo real com gráfico.", Build = l =>
            {
                l.Add(T("Icone", "", 0, 0, 8, 8, 7));
                l.Add(T("Rede download", "", 12, 1, 70, 7));
                l.Add(T("Rede upload", "", 90, 1, 70, 7, 0, 0, 1, 0, 0, 1));
                l.Add(T("Rede grafico", "", 0, 11, 160, 32, 1));
            } },
            new LayoutTemplate { Name = "Minimalista", Description = "Só a hora grande e o dia da semana. Limpo.", Build = l =>
            {
                l.Add(T("Hora:min", "", 0, 3, 160, 21, 0, 0, 3, 1));
                l.Add(T("Linha horizontal", "", 60, 28, 40, 1));
                l.Add(T("Dia da semana", "", 0, 33, 160, 7, 0, 0, 1, 1, 0, 1));
            } },
            new LayoutTemplate { Name = "Retrô XP (estilo LCDSirReal)", Description = "Data, hora, visualizer XP com picos e barras estéreo.", Build = l =>
            {
                l.Add(T("Data", "", 3, 1, 62, 7));
                l.Add(T("Hora", "", 111, 1, 46, 7));
                l.Add(T("Divisor pontilhado", "", 2, 10, 156, 1));
                l.Add(T("XP visualizer", "", 3, 12, 154, 19, 6));
                l.Add(T("XP stereo bars", "", 3, 33, 154, 9, 6));
            } },
            new LayoutTemplate { Name = "Graves, médios e agudos", Description = "Medidores das 3 faixas, espectro redondo e espectro montanha.", Build = l =>
            {
                l.Add(T("Graves medios agudos", "", 0, 2, 46, 40));
                l.Add(T("Espectro radial", "", 52, 1, 41, 41));
                l.Add(T("Texto", "AUDIO", 100, 0, 58, 5, 0, FontMini, 1, 1));
                l.Add(T("Espectro linha", "", 100, 8, 60, 34, 0, 0, 1, 0, 0, 0, true));
            } },
            new LayoutTemplate { Name = "Painel do sistema", Description = "CPU, RAM, GPU e disco com barras e ícones.", Build = l =>
            {
                l.Add(T("Icone", "", 0, 0, 8, 8, 0));
                l.Add(T("CPU texto", "", 10, 1, 50, 7));
                l.Add(T("CPU barra", "", 62, 2, 96, 5, 2));
                l.Add(T("Icone", "", 0, 11, 8, 8, 1));
                l.Add(T("RAM texto", "", 10, 12, 50, 7));
                l.Add(T("RAM barra", "", 62, 13, 96, 5, 2));
                l.Add(T("Icone", "", 0, 22, 8, 8, 2));
                l.Add(T("GPU texto", "", 10, 23, 50, 7));
                l.Add(T("GPU barra", "", 62, 24, 96, 5, 2));
                l.Add(T("Icone", "", 0, 33, 8, 8, 15));
                l.Add(T("Disco texto", "", 10, 34, 50, 7));
                l.Add(T("Disco barra", "", 62, 35, 96, 5, 2));
            } },
            new LayoutTemplate { Name = "Mensagem com moldura", Description = "Moldura, corações e uma mensagem rolando (clique no texto para editar).", Build = l =>
            {
                l.Add(T("Moldura dupla", "", 0, 0, 160, 43));
                l.Add(T("Icone", "", 6, 17, 8, 8, 10));
                l.Add(T("Icone", "", 146, 17, 8, 8, 10));
                l.Add(T("Texto", "Sua mensagem aqui - edite no Editor", 18, 13, 124, 14, 0, 0, 2, 1, 1));
                l.Add(T("Hora:min", "", 0, 32, 160, 5, 0, FontMini, 1, 1, 0, 1));
            } },
            new LayoutTemplate { Name = "LCDSirReal clássico", Description = "Data e hora no topo, CPU/RAM/GPU com barras emolduradas e a música tocando embaixo.", Build = l =>
            {
                l.Add(T("Data", "", 2, 1, 62, 7));
                l.Add(T("Hora", "", 112, 1, 46, 7, 0, 0, 1, 2));
                l.Add(T("Linha horizontal", "", 0, 9, 160, 1, 1));
                l.Add(T("Texto", "CPU", 2, 12, 16, 5, 0, FontMini));
                l.Add(T("CPU barra", "", 20, 12, 104, 5, 16));
                l.Add(T("CPU %", "", 128, 11, 30, 7, 0, 0, 1, 2));
                l.Add(T("Texto", "RAM", 2, 20, 16, 5, 0, FontMini));
                l.Add(T("RAM barra", "", 20, 20, 104, 5, 16));
                l.Add(T("RAM %", "", 128, 19, 30, 7, 0, 0, 1, 2));
                l.Add(T("Texto", "GPU", 2, 28, 16, 5, 0, FontMini));
                l.Add(T("GPU barra", "", 20, 28, 104, 5, 16));
                l.Add(T("GPU %", "", 128, 27, 30, 7, 0, 0, 1, 2));
                l.Add(T("Linha horizontal", "", 0, 35, 160, 1, 1));
                l.Add(T("Musica tocando", "Nada tocando", 2, 37, 156, 5, 0, FontMini, 1, 1, 1));
            } },
            new LayoutTemplate { Name = "Três medidores com molduras", Description = "CPU, RAM e GPU em medidores redondos, cada um numa moldura com título.", Build = l =>
            {
                l.Add(T("Moldura com titulo", "CPU", 0, 0, 52, 43, 0, 0, 1, 1));
                l.Add(T("CPU gauge", "", 9, 8, 34, 34, 0, 0, 1, 0, 0, 0, false, 2));
                l.Add(T("Moldura com titulo", "RAM", 54, 0, 52, 43, 0, 0, 1, 1));
                l.Add(T("RAM gauge", "", 63, 8, 34, 34, 0, 0, 1, 0, 0, 0, false, 2));
                l.Add(T("Moldura com titulo", "GPU", 108, 0, 52, 43, 0, 0, 1, 1));
                l.Add(T("GPU gauge", "", 117, 8, 34, 34, 0, 0, 1, 0, 0, 0, false, 2));
            } },
            new LayoutTemplate { Name = "Blocos LED", Description = "Barras de LED com os blocos apagados visíveis, faixa de título e hora.", Build = l =>
            {
                l.Add(T("Moldura com titulo", "SISTEMA", 0, 0, 104, 8, 2));
                l.Add(T("Hora", "", 108, 0, 52, 7, 0, 0, 1, 2));
                l.Add(T("Texto", "CPU", 0, 12, 16, 5, 0, FontMini));
                l.Add(T("CPU barra", "", 18, 11, 142, 7, 19));
                l.Add(T("Texto", "RAM", 0, 21, 16, 5, 0, FontMini));
                l.Add(T("RAM barra", "", 18, 20, 142, 7, 19));
                l.Add(T("Texto", "GPU", 0, 30, 16, 5, 0, FontMini));
                l.Add(T("GPU barra", "", 18, 29, 142, 7, 19));
                l.Add(T("Graves barra", "", 0, 39, 160, 4, 18));
            } },
            new LayoutTemplate { Name = "Bateria e termômetros", Description = "RAM como bateria e as temperaturas de CPU e GPU em termômetros.", Build = l =>
            {
                l.Add(T("Texto", "RAM", 2, 2, 20, 5, 0, FontMini));
                l.Add(T("RAM barra", "", 24, 0, 60, 10, 25));
                l.Add(T("RAM %", "", 88, 2, 30, 7));
                l.Add(T("Hora:min", "", 124, 2, 34, 7, 0, 0, 1, 2));
                l.Add(T("CPU temp", "", 2, 15, 60, 7));
                l.Add(T("CPU temp barra", "", 66, 14, 94, 9, 24));
                l.Add(T("GPU temp", "", 2, 29, 60, 7));
                l.Add(T("GPU temp barra", "", 66, 28, 94, 9, 24));
            } },
            new LayoutTemplate { Name = "Fogo + relógio", Description = "Chamas que sobem com a música e a hora num quadro de cantos cortados.", Build = l =>
            {
                l.Add(T("Fogo do som", "", 0, 0, 160, 43, 1));
                l.Add(T("Rectangle", "", 46, 10, 68, 21, 0, 0, 1, 0, 0, 2, true));
                l.Add(T("Rectangle", "", 46, 10, 68, 21, 5));
                l.Add(T("Hora:min", "", 46, 14, 68, 14, 0, 0, 2, 1));
            } },
            new LayoutTemplate { Name = "Viagem nas estrelas", Description = "Campo de estrelas que acelera com o grave, com a hora no centro.", Build = l =>
            {
                l.Add(T("Estrelas", "", 0, 0, 160, 43));
                l.Add(T("Rectangle", "", 48, 13, 64, 17, 0, 0, 1, 0, 0, 2, true));
                l.Add(T("Rectangle", "", 48, 13, 64, 17, 2));
                l.Add(T("Hora", "", 48, 18, 64, 7, 0, 0, 1, 1));
            } },
            new LayoutTemplate { Name = "Matriz de pontos + VU", Description = "Equalizador em matriz de pontos e VU estéreo de blocos LED.", Build = l =>
            {
                l.Add(T("Matriz de pontos", "", 0, 0, 160, 32));
                l.Add(T("Texto", "L", 0, 35, 4, 5, 0, FontMini));
                l.Add(T("VU esquerdo", "", 6, 35, 72, 5, 18));
                l.Add(T("Texto", "R", 82, 35, 4, 5, 0, FontMini));
                l.Add(T("VU direito", "", 88, 35, 72, 5, 18));
            } },
            new LayoutTemplate { Name = "Graves explodindo", Description = "Ondas de choque a cada batida e partículas pulando com as frequências.", Build = l =>
            {
                l.Add(T("Ondas de choque", "", 0, 0, 80, 43));
                l.Add(T("Linha vertical", "", 81, 0, 1, 43, 1));
                l.Add(T("Texto", "BEAT", 84, 0, 76, 5, 0, FontMini, 1, 1));
                l.Add(T("Particulas", "", 84, 8, 76, 35));
            } },
            new LayoutTemplate { Name = "Cidade do som", Description = "Espectro de arranha-céus com janelas e a hora no canto.", Build = l =>
            {
                l.Add(T("Espectro", "", 0, 6, 160, 37, 15));
                l.Add(T("Hora:min", "", 0, 0, 160, 5, 0, FontMini, 1, 2));
                l.Add(T("Data extenso", "", 0, 0, 80, 5, 0, FontMini));
            } },
            new LayoutTemplate { Name = "Página em branco", Description = "Apaga tudo da página para começar do zero.", Build = l => { } }
        };

        private void ApplySelectedTemplate()
        {
            LayoutTemplate template = templateList.SelectedItem as LayoutTemplate;
            if (template == null) return;
            PushUndo();
            LcdPage target = EditorPage();
            customWidgets.RemoveAll(w => w.Page == target);
            List<LayoutWidget> built = new List<LayoutWidget>();
            template.Build(built);
            foreach (LayoutWidget w in built)
            {
                w.Page = target;
                if (w.Scale <= 0) w.Scale = 1;
                if (w.Thickness <= 0) w.Thickness = 1;
                customWidgets.Add(w);
            }
            selectedWidgetIndex = -1;
            OpenPage(target);
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
            Flash("Modelo aplicado em " + PageName(target));
        }

        private void RestoreDefaultPresetPages()
        {
            PushUndo();
            List<LayoutWidget> current = customWidgets.Select(w => w.Clone()).ToList();
            LoadDefaultDashboardLayout();
            List<LayoutWidget> defaults = customWidgets.Select(w => w.Clone()).ToList();
            customWidgets.Clear();
            customWidgets.AddRange(current.Where(w => !IsPresetPage(w.Page)));
            customWidgets.AddRange(defaults.Where(w => IsPresetPage(w.Page)));
            EnsureBuiltinPages();
            RefreshPageLists();
            selectedWidgetIndex = -1;
            RefreshWidgetList();
            LoadSelectedWidgetIntoEditor();
            MarkProfileDirty();
            ForcePreview();
            Flash("Páginas originais restauradas");
        }

        private void ExportPage()
        {
            LcdPage source = EditorPage();
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Exportar página";
                dialog.Filter = "Página do LCDControl Studio|*.lcdpage";
                dialog.FileName = PageName(source).Replace(" ", "_") + ".lcdpage";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                List<string> lines = new List<string> { "lcdpage=1" };
                lines.AddRange(customWidgets.Where(w => w.Page == source).Select(SerializeWidget));
                File.WriteAllLines(dialog.FileName, lines.ToArray(), Encoding.UTF8);
                Flash("Página exportada");
            }
        }

        private void ImportPage()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Importar página";
                dialog.Filter = "Página do LCDControl Studio|*.lcdpage|Todos os arquivos|*.*";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                List<LayoutWidget> loaded = File.ReadAllLines(dialog.FileName, Encoding.UTF8).Select(ParseWidget).Where(w => w != null).ToList();
                if (loaded.Count == 0)
                {
                    MessageBox.Show(this, "Nenhum item encontrado nesse arquivo.", "LCDControl Studio");
                    return;
                }
                PushUndo();
                LcdPage target = EditorPage();
                customWidgets.RemoveAll(w => w.Page == target);
                foreach (LayoutWidget w in loaded)
                {
                    w.Page = target;
                    customWidgets.Add(w);
                }
                RefreshWidgetList();
                MarkProfileDirty();
                ForcePreview();
                Flash("Página importada em " + PageName(target));
            }
        }

        // ------------------------------------------------------------------
        // Perfil (settings_v3.txt) - compativel com o formato antigo
        // ------------------------------------------------------------------
        private string SerializeWidget(LayoutWidget widget)
        {
            return string.Join("|", new[]
            {
                PageName(widget.Page),
                EncodeSetting(widget.Type ?? ""),
                widget.X.ToString(),
                widget.Y.ToString(),
                widget.Width.ToString(),
                widget.Height.ToString(),
                widget.Scale.ToString(),
                EncodeSetting(widget.Text ?? ""),
                widget.Style.ToString(),
                widget.FontFace.ToString(),
                widget.FontSize.ToString(CultureInfo.InvariantCulture),
                widget.Rotation.ToString(),
                widget.Fill ? "1" : "0",
                widget.Thickness.ToString(),
                widget.Align.ToString(),
                widget.Anim.ToString(),
                widget.Ink.ToString(),
                widget.G19 ? "1" : "0"
            });
        }

        private LayoutWidget ParseWidget(string line)
        {
            if (string.IsNullOrEmpty(line) || !line.Contains("|")) return null;
            string[] parts = line.Split('|');
            if (parts.Length < 7) return null;
            int o = parts.Length >= 8 ? 1 : 0;
            LayoutWidget widget = new LayoutWidget
            {
                Page = o == 1 ? PageFromName(parts[0]) : LcdPage.Dashboard,
                Type = DecodeSetting(parts[0 + o]),
                X = ParseInt(parts[1 + o], 5),
                Y = ParseInt(parts[2 + o], 12),
                Width = ParseInt(parts[3 + o], 60),
                Height = ParseInt(parts[4 + o], 7),
                Scale = ParseInt(parts[5 + o], 1),
                Text = DecodeSetting(parts[6 + o]),
                Style = parts.Length > 7 + o ? ParseInt(parts[7 + o], 0) : 0,
                FontFace = parts.Length > 8 + o ? ParseInt(parts[8 + o], 0) : 0,
                FontSize = parts.Length > 9 + o ? ParseFloat(parts[9 + o], 0) : 0,
                Rotation = parts.Length > 10 + o ? ParseInt(parts[10 + o], 0) : 0,
                Fill = parts.Length > 11 + o && parts[11 + o] == "1",
                Thickness = parts.Length > 12 + o ? Math.Max(1, ParseInt(parts[12 + o], 1)) : 1,
                Align = parts.Length > 13 + o ? ParseInt(parts[13 + o], 0) : 0,
                Anim = parts.Length > 14 + o ? ParseInt(parts[14 + o], 0) : 0,
                Ink = parts.Length > 15 + o ? ParseInt(parts[15 + o], 0) : 0,
                G19 = parts.Length > 16 + o && parts[16 + o] == "1"
            };
            if (widget.Type == "CPU temp (MSI)") widget.Type = "CPU temp";
            if (widget.Type == "GPU temp (MSI)") widget.Type = "GPU temp";
            if (FindDef(widget.Type) == null) return null;
            // Fonte "Pixel default" com tamanho fino antigo: o app antigo ignorava o tamanho quando era 7.
            return widget;
        }

        private LayoutWidget CloneWidget(LayoutWidget widget)
        {
            return widget.Clone();
        }

        private void SaveSettingsNow()
        {
            allowProfileSave = true;
            try { SaveSettings(); }
            finally { allowProfileSave = false; }
        }

        private void SaveSettings()
        {
            if (loadingSettings || !allowProfileSave) return;
            try
            {
                string path = SettingsPath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                using (StreamWriter writer = new StreamWriter(temp, false, new UTF8Encoding(true)))
                {
                    writer.WriteLine("version=17");
                    writer.WriteLine("language=" + (languageChoice ?? (Lang.English ? "en" : "pt")));
                    writer.WriteLine("page=" + PageName(page == LcdPage.Notification ? EditorPage() : page));
                    writer.WriteLine("sendToLcd=" + sendToLcd.Checked);
                    writer.WriteLine("visualStyle=" + visualStyle.SelectedIndex);
                    writer.WriteLine("barMode=" + barMode.SelectedIndex);
                    writer.WriteLine("lcdFpsValue=" + (lcdFps.SelectedItem ?? "60"));
                    writer.WriteLine("previewFpsValue=" + (previewFps.SelectedItem ?? "60"));
                    writer.WriteLine("ledEnabled=" + ledEnabled.Checked);
                    writer.WriteLine("ledMode=" + ledMode.SelectedIndex);
                    writer.WriteLine("ledColorPreset=" + ledColorPreset.SelectedIndex);
                    writer.WriteLine("ledColor=" + ledBaseColor.R + "," + ledBaseColor.G + "," + ledBaseColor.B);
                    writer.WriteLine("ledSensitivity=" + ledSensitivity.Value);
                    writer.WriteLine("ledSmooth=" + ledSmooth.Value);
                    writer.WriteLine("ledBassGain=" + ledBassGain.Value);
                    writer.WriteLine("ledMidGain=" + ledMidGain.Value);
                    writer.WriteLine("ledTrebleGain=" + ledTrebleGain.Value);
                    writer.WriteLine("ledIdleTime=" + ledIdleTime.Value);
                    writer.WriteLine("ledIdleBrightness=" + ledIdleBrightness.Value);
                    writer.WriteLine("theme=" + (int)theme);
                    writer.WriteLine("invertMono=" + invertMono);
                    writer.WriteLine("g19Mode=" + g19Mode);
                    writer.WriteLine("previewG19=" + previewG19);
                    writer.WriteLine("autoRotate=" + autoRotateBox.SelectedIndex);
                    writer.WriteLine("notifications=" + notificationsEnabled);
                    writer.WriteLine("notificationSeconds=" + notifySecondsBox.SelectedIndex);
                    writer.WriteLine("visGain=" + visGainBar.Value);
                    writer.WriteLine("visFall=" + visFallBar.Value);
                    writer.WriteLine("visPeaks=" + showPeaks);
                    writer.WriteLine("snapToGrid=" + snapToGrid.Checked);
                    writer.WriteLine("scrollSpeed=" + scrollSpeedBox.SelectedIndex);
                    for (int i = 0; i < buttonActions.Length; i++)
                    {
                        writer.WriteLine("button" + i + "=" + EncodeSetting(ButtonActionName(i)));
                    }
                    foreach (string line in SerializeRegistry()) writer.WriteLine(line);
                    foreach (LayoutWidget widget in customWidgets)
                    {
                        writer.WriteLine(SerializeWidget(widget));
                    }
                }
                if (File.Exists(path))
                {
                    try { File.Copy(path, path + ".bak", true); } catch { }
                    File.Delete(path);
                }
                File.Move(temp, path);
            }
            catch
            {
            }
        }

        private void LoadSettings()
        {
            string path = SettingsPath();
            if (!File.Exists(path))
            {
                string defaultPath = DefaultProfilePath();
                if (File.Exists(defaultPath)) path = defaultPath;
                else
                {
                    SyncPageSelector();
                    SyncOptionControls();
                    return;
                }
            }

            loadingSettings = true;
            registryLoadedFromFile = false;
            int profileVersion = 0;
            try
            {
                List<LayoutWidget> loadedWidgets = new List<LayoutWidget>();
                bool sawWidgetLine = false;
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = (raw ?? "").Trim('﻿');
                    int eq = line.IndexOf('=');
                    if (line.Contains("|"))
                    {
                        sawWidgetLine = true;
                        LayoutWidget w = ParseWidget(line);
                        if (w != null) loadedWidgets.Add(w);
                        continue;
                    }
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq);
                    string value = line.Substring(eq + 1);
                    bool b;
                    switch (key)
                    {
                        case "version": profileVersion = ParseInt(value, 0); break;
                        case "page": page = PageFromName(value); break;
                        case "sendToLcd": if (bool.TryParse(value, out b)) sendToLcd.Checked = b; break;
                        case "visualStyle": SetComboIndex(visualStyle, value); break;
                        case "barMode": SetComboIndex(barMode, value); break;
                        case "lcdFpsValue": if (profileVersion >= 11) SetComboText(lcdFps, value); break;
                        case "previewFpsValue": SetComboText(previewFps, value); break;
                        case "ledEnabled": if (bool.TryParse(value, out b)) ledEnabled.Checked = b; break;
                        case "ledMode": SetComboIndex(ledMode, value); break;
                        case "ledColorPreset": SetComboIndex(ledColorPreset, value); break;
                        case "ledColor": ledBaseColor = ParseColor(value, ledBaseColor); UpdateLedPreview(); break;
                        case "ledSensitivity": SetTrackBarValue(ledSensitivity, value); break;
                        case "ledSmooth": SetTrackBarValue(ledSmooth, value); break;
                        case "ledBassGain": SetTrackBarValue(ledBassGain, value); break;
                        case "ledMidGain": SetTrackBarValue(ledMidGain, value); break;
                        case "ledTrebleGain": SetTrackBarValue(ledTrebleGain, value); break;
                        case "ledIdleTime": SetTrackBarValue(ledIdleTime, value); break;
                        case "ledIdleBrightness": SetTrackBarValue(ledIdleBrightness, value); break;
                        case "theme": theme = (Theme)Math.Max(0, Math.Min(Palette.Names.Length - 1, ParseInt(value, 0))); break;
                        case "invertMono": if (bool.TryParse(value, out b)) invertMono = b; break;
                        case "g19Mode": g19Mode = Math.Max(0, Math.Min(G19ModeItems.Length - 1, ParseInt(value, 0))); break;
                        case "previewG19": if (bool.TryParse(value, out b)) previewG19 = b; break;
                        case "autoRotate": SetComboIndex(autoRotateBox, value); break;
                        case "notifications": if (bool.TryParse(value, out b)) notificationsEnabled = b; break;
                        case "notificationSeconds": SetComboIndex(notifySecondsBox, value); break;
                        case "visGain": SetTrackBarValue(visGainBar, value); break;
                        case "visFall": SetTrackBarValue(visFallBar, value); break;
                        case "visPeaks": if (bool.TryParse(value, out b)) showPeaks = b; break;
                        case "snapToGrid": if (bool.TryParse(value, out b)) snapToGrid.Checked = b; break;
                        case "scrollSpeed": SetComboIndex(scrollSpeedBox, value); break;
                        case "pagedef": LoadRegistryLine(value); break;
                        default:
                            if (key.StartsWith("button"))
                            {
                                int index = ParseInt(key.Substring(6), -1);
                                if (index >= 0 && index < buttonActions.Length) SetComboText(buttonActions[index], DecodeSetting(value));
                            }
                            break;
                    }
                }

                if (sawWidgetLine)
                {
                    List<LayoutWidget> defaultWidgets = new List<LayoutWidget>(customWidgets);
                    customWidgets.Clear();
                    customWidgets.AddRange(loadedWidgets);
                    if (profileVersion < 15)
                    {
                        // v12: páginas prontas redesenhadas. Guarda o perfil antigo e troca só as páginas prontas.
                        try { File.Copy(path, Path.Combine(Path.GetDirectoryName(path), "settings_v3.antes-v15.txt"), true); } catch { }
                        ApplyDefaultPresetPages(defaultWidgets);
                        RedesignCustomPages();
                    }
                    if (profileVersion >= 15 && profileVersion < 17)
                    {
                        // v17: o Túnel saiu; Visual 7 vira Fogos de artifício
                        customWidgets.RemoveAll(w => w.Page == LcdPage.Visual7);
                        customWidgets.AddRange(defaultWidgets.Where(w => w.Page == LcdPage.Visual7).Select(w => w.Clone()));
                    }
                    if (profileVersion >= 15 && profileVersion < 16)
                    {
                        try { File.Copy(path, Path.Combine(Path.GetDirectoryName(path), "settings_v3.antes-v16.txt"), true); } catch { }
                        LcdPage[] fresh = { LcdPage.Visual2, LcdPage.Visual4, LcdPage.Visual5, LcdPage.Visual6, LcdPage.Visual7 };
                        customWidgets.RemoveAll(w => Array.IndexOf(fresh, w.Page) >= 0);
                        customWidgets.AddRange(defaultWidgets.Where(w => Array.IndexOf(fresh, w.Page) >= 0).Select(w => w.Clone()));
                    }
                    selectedWidgetIndex = -1;
                }
            }
            catch
            {
            }
            finally
            {
                loadingSettings = false;
                if (profileVersion < 3) sendToLcd.Checked = true;
                if (!registryLoadedFromFile || profileVersion < 17) EnsureBuiltinPages();
                RefreshPageLists();
                if (page == LcdPage.Notification) page = LcdPage.Dashboard;
                SyncOptionControls();
                RefreshWidgetList();
                LoadSelectedWidgetIntoEditor();
                SyncPageSelector();
                SyncEditorPageToCurrent();
            }
        }

        // Atualiza os controles de opcao a partir dos campos (depois de carregar o perfil).
        private void SyncOptionControls()
        {
            bool was = loadingSettings;
            loadingSettings = true;
            try
            {
                themeBox.SelectedIndex = Math.Max(0, Math.Min(themeBox.Items.Count - 1, (int)theme));
                invertBox.Checked = invertMono;
                g19ModeBox.SelectedIndex = Math.Max(0, Math.Min(g19ModeBox.Items.Count - 1, g19Mode));
                notifyEnabledBox.Checked = notificationsEnabled;
                showPeaksBox.Checked = showPeaks;
                visualizerGain = visGainBar.Value / 100f;
                visualizerFall = visFallBar.Value / 100f;
                int[] secs = { 4, 6, 8, 10, 15 };
                notificationSeconds = secs[Math.Max(0, notifySecondsBox.SelectedIndex)];
                float[] speeds = { 4f, 6f, 10f, 16f };
                scrollSpeed = speeds[Math.Max(0, scrollSpeedBox.SelectedIndex)];
                int[] rot = { 0, 10, 20, 30, 60, 120 };
                autoRotateSeconds = rot[Math.Max(0, autoRotateBox.SelectedIndex)];
                SyncPreviewButtons();
            }
            finally
            {
                loadingSettings = was;
            }
        }

        // ------------------------------------------------------------------
        // Iniciar com o Windows
        // ------------------------------------------------------------------
        private void SetStartupEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enabled) key.SetValue("LCDControlStudio", "\"" + Application.ExecutablePath + "\"");
                    else key.DeleteValue("LCDControlStudio", false);
                }
            }
            catch (Exception ex)
            {
                updatingStartup = true;
                startWithWindows.Checked = IsStartupEnabled();
                updatingStartup = false;
                ShowNotification("LCDControl Studio", "Nao consegui alterar o inicio com o Windows: " + ex.Message);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SaveSettingsNow();
            timer.Stop();
            toastWatcher.Dispose();
            lcd.Dispose();
            audio.Dispose();
            keyboardLed.Dispose();
            if (arxForm != null) { try { arxForm.Shutdown(); } catch { } }
            notifyIcon.Dispose();
            ClearImageCaches();
            if (previewFrame != null) previewFrame.Dispose();
            base.OnFormClosed(e);
        }
    }
}
