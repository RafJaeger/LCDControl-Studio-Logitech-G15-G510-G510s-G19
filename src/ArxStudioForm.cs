using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LCDControlStudio
{
    internal static class ArxUi
    {
        public static readonly Color Back = Color.FromArgb(16, 19, 24);
        public static readonly Color Panel = Color.FromArgb(23, 27, 34);
        public static readonly Color Field = Color.FromArgb(31, 37, 46);
        public static readonly Color Border = Color.FromArgb(44, 52, 64);
        public static readonly Color Text = Color.FromArgb(226, 232, 240);
        public static readonly Color Muted = Color.FromArgb(130, 142, 158);
        public static readonly Color Accent = Color.FromArgb(58, 141, 255);
        public static readonly Color Good = Color.FromArgb(74, 222, 128);
        public static readonly Color Warn = Color.FromArgb(251, 191, 36);
        public static readonly Font Normal = new Font("Segoe UI", 9.5f);
        public static readonly Font Bold = new Font("Segoe UI Semibold", 9.5f);
        public static readonly Font Title = new Font("Segoe UI Semibold", 11f);
    }

    [ComVisible(true)]
    public sealed class ArxPreviewBridge
    {
        private readonly ArxStudioForm form;
        internal ArxPreviewBridge(ArxStudioForm form) { this.form = form; }
        public bool IsPreview() { return true; }
        public void Tap(string id) { form.BeginInvoke(new Action(() => form.HandleTap(id, true))); }
        public void Select(int id) { form.BeginInvoke(new Action(() => form.SelectTileFromPreview(id))); }
        public void Move(int id, int x, int y, int w, int h) { form.BeginInvoke(new Action(() => form.MoveTileFromPreview(id, x, y, w, h))); }
        public void PageChanged(int g, int p) { form.BeginInvoke(new Action(() => form.PageFromPreview(g, p))); }
    }

    internal sealed class ArxStudioForm : Form
    {
        private ArxProfile profile;
        private readonly ArxDriver arx = new ArxDriver();
        private readonly ArxMetrics metrics;
        private readonly Timer timer = new Timer { Interval = 33 };
        private readonly string appletHtml;

        // estado
        private int curGroup, curPage;
        private ArxTile selected;
        private volatile bool layoutDirty = true;
        private bool saveDirty;
        private DateTime saveAt = DateTime.MaxValue, lastData = DateTime.MinValue, lastSpectrum = DateTime.MinValue, lastArxTry = DateTime.MinValue, lastStatus = DateTime.MinValue;
        private volatile bool resync;
        private bool previewReady, loading, reallyExit;
        private string lastPreviewData = "";
        private int sentArtVersion = -1;
        private bool resyncArt;

        // controles
        private readonly Label arxStatus = new Label();
        private readonly CheckBox enabledBox = new CheckBox();
        private readonly ComboBox themeBox = new ComboBox(), pageThemeBox = new ComboBox();
        private readonly TreeView pages = new TreeView();
        private readonly NumericUpDown colsBox = new NumericUpDown(), rowsBox = new NumericUpDown();
        private readonly WebBrowser preview = new WebBrowser();
        private readonly Panel previewHost = new Panel();
        private readonly ComboBox previewSize = new ComboBox();
        private readonly CheckBox editMode = new CheckBox();
        private readonly ComboBox addKind = new ComboBox();
        private readonly Label addDesc = new Label();
        private readonly ListBox tileList = new ListBox();
        private readonly Panel props = new Panel();
        private readonly TextBox titleBox = new TextBox(), textBox = new TextBox();
        private readonly ComboBox styleBox = new ComboBox(), srcBox = new ComboBox(), actionBox = new ComboBox();
        private readonly Label textHint = new Label(), kindLabel = new Label();
        private readonly Button colorButton = new Button();
        private readonly NumericUpDown sizeBox = new NumericUpDown(), xBox = new NumericUpDown(), yBox = new NumericUpDown(), wBox = new NumericUpDown(), hBox = new NumericUpDown();
        private readonly List<Control> srcRow = new List<Control>(), actionRow = new List<Control>(), textRow = new List<Control>(), styleRow = new List<Control>();

        private static readonly Size[] PreviewSizes = { new Size(1024, 768), new Size(768, 1024), new Size(800, 450), new Size(400, 720) };
        private static readonly string[] PreviewNames = { "iPad deitado", "iPad em pé", "Celular deitado", "Celular em pé" };

        internal ArxStudioForm(SystemSampler system, AudioMeter audio)
        {
            metrics = new ArxMetrics(system, audio);
            appletHtml = LoadApplet();
            profile = ArxProfile.Load();
            if (!File.Exists(ArxProfile.PathOnDisk)) { try { profile.Save(); } catch { } }
            Text = "Arx Control - LCDControl Studio";
            BackColor = ArxUi.Back;
            ForeColor = ArxUi.Text;
            Font = ArxUi.Normal;
            MinimumSize = new Size(1180, 720);
            Size = new Size(1500, 900);
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUi();

            arx.PageHtml = appletHtml;
            // diagnóstico: só grava o log se existir "arx-debug.txt" ao lado do programa
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "arx-log.txt");
            if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "arx-debug.txt")))
            {
            try { File.WriteAllText(logPath, ""); } catch { }
            arx.Log = delegate (string line) { try { lock (logLock) File.AppendAllText(logPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + line + Environment.NewLine); } catch { } };
            }
            arx.Resync += delegate { resync = true; };
            metrics.IntervalMs = profile.settings.dataMs;
            metrics.Start();

            RefreshTree();
            timer.Tick += OnTick;
            timer.Start();
            Shown += delegate { if (!previewLoaded) { previewLoaded = true; preview.DocumentText = appletHtml; } };
        }

        private bool previewLoaded;
        private static readonly object logLock = new object();

        /// <summary>Abre (ou traz para frente) a janela do Arx.</summary>
        public void ShowEditor()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        /// <summary>Chamado pelo LCDControl Studio ao sair do programa.</summary>
        public void Shutdown()
        {
            reallyExit = true;
            timer.Stop();
            if (saveDirty) { try { profile.Save(); saveDirty = false; } catch { } }
            try { arx.Dispose(); } catch { }
            try { metrics.Dispose(); } catch { }
            if (IsHandleCreated) Close(); else Dispose();
        }

        private static string LoadApplet()
        {
            string local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "arx-applet.html");
            if (File.Exists(local)) return File.ReadAllText(local, Encoding.UTF8);  // permite testar mudanças sem recompilar
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("arx-applet.html"))
            using (StreamReader r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
        }

        // ------------------------------------------------------------------ interface
        private void BuildUi()
        {
            // barra de cima
            Panel top = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = ArxUi.Panel, Padding = new Padding(14, 0, 10, 0) };
            Label title = new Label { Text = "Arx Control", Font = new Font("Segoe UI Semibold", 13f), ForeColor = ArxUi.Text, AutoSize = true, Location = new Point(14, 13) };
            top.Controls.Add(title);
            arxStatus.AutoSize = true; arxStatus.Location = new Point(220, 17); arxStatus.ForeColor = ArxUi.Muted; arxStatus.Text = "Arx: iniciando...";
            top.Controls.Add(arxStatus);
            FlowLayoutPanel right = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 640, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0), BackColor = ArxUi.Panel };
            Button settings = MakeButton("Configurações", false); settings.Click += delegate { ShowSettings(); };
            enabledBox.Text = "Ligado"; enabledBox.Checked = profile.settings.enabled; enabledBox.AutoSize = true; enabledBox.ForeColor = ArxUi.Text; enabledBox.Margin = new Padding(10, 6, 6, 0);
            enabledBox.CheckedChanged += delegate { profile.settings.enabled = enabledBox.Checked; if (!enabledBox.Checked) arx.Shutdown(); lastArxTry = DateTime.MinValue; Changed(); };
            themeBox.DropDownStyle = ComboBoxStyle.DropDownList; StyleCombo(themeBox); themeBox.Width = 230; themeBox.Margin = new Padding(4, 1, 4, 0);
            for (int i = 0; i + 1 < ArxCatalog.Themes.Length; i += 2) themeBox.Items.Add(ArxCatalog.Themes[i + 1]);
            themeBox.SelectedIndex = Math.Max(0, Array.IndexOf(ArxCatalog.Themes, profile.settings.theme) / 2);
            themeBox.SelectedIndexChanged += delegate { if (themeBox.SelectedIndex >= 0) { profile.settings.theme = ArxCatalog.Themes[themeBox.SelectedIndex * 2]; Changed(); } };
            Label tl = new Label { Text = "Tema geral:", AutoSize = true, ForeColor = ArxUi.Muted, Margin = new Padding(14, 6, 0, 0) };
            Button reconnect = MakeButton("Reconectar Arx", false); reconnect.Click += delegate { arx.Shutdown(); lastArxTry = DateTime.MinValue; };
            Button templates = MakeButton("Páginas prontas", false); templates.Click += delegate { ResetToDefaults(); };
            right.Width = 900;
            right.Controls.Add(settings); right.Controls.Add(reconnect); right.Controls.Add(templates); right.Controls.Add(themeBox); right.Controls.Add(tl); right.Controls.Add(enabledBox);
            top.Controls.Add(right);

            // esquerda: páginas
            Panel left = new Panel { Dock = DockStyle.Left, Width = 250, BackColor = ArxUi.Panel, Padding = new Padding(10) };
            Label lp = Header("PÁGINAS");
            lp.Dock = DockStyle.Top;
            Label hintTree = new Label { Text = "Os 4 botões de cima do Arx. Tocar de novo no mesmo botão passa para a próxima página do grupo. Duplo clique renomeia.", Dock = DockStyle.Top, Height = 58, ForeColor = ArxUi.Muted, Font = new Font("Segoe UI", 8.5f) };
            pages.Dock = DockStyle.Fill; pages.BackColor = ArxUi.Field; pages.ForeColor = ArxUi.Text; pages.BorderStyle = BorderStyle.None; pages.HideSelection = false;
            pages.Font = new Font("Segoe UI", 10f); pages.ItemHeight = 26; pages.FullRowSelect = true; pages.ShowLines = false; pages.LabelEdit = true;
            pages.AfterSelect += delegate { OnTreeSelect(); };
            pages.BeforeLabelEdit += delegate (object s, NodeLabelEditEventArgs e) { if (e.Node == null) e.CancelEdit = true; };
            pages.AfterLabelEdit += OnRename;
            pages.NodeMouseDoubleClick += delegate (object s, TreeNodeMouseClickEventArgs e) { e.Node.BeginEdit(); };

            TableLayoutPanel pageButtons = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 150, ColumnCount = 2, RowCount = 4, BackColor = ArxUi.Panel, Padding = new Padding(0, 8, 0, 0) };
            pageButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); pageButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            Button addPage = MakeButton("+ Nova página", true); addPage.Click += delegate { AddPage(); };
            Button dupPage = MakeButton("Duplicar", false); dupPage.Click += delegate { DuplicatePage(); };
            Button delPage = MakeButton("Excluir", false); delPage.Click += delegate { DeletePage(); };
            Button upPage = MakeButton("Subir", false); upPage.Click += delegate { MovePage(-1); };
            Button downPage = MakeButton("Descer", false); downPage.Click += delegate { MovePage(1); };
            Button renPage = MakeButton("Renomear", false); renPage.Click += delegate { if (pages.SelectedNode != null) pages.SelectedNode.BeginEdit(); };
            foreach (Button b in new[] { addPage, dupPage, renPage, delPage, upPage, downPage }) { b.Dock = DockStyle.Fill; b.Margin = new Padding(2); pageButtons.Controls.Add(b); }

            Panel gridRow = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = ArxUi.Panel };
            Label gl = new Label { Text = "Grade:", AutoSize = true, Location = new Point(0, 9), ForeColor = ArxUi.Muted };
            Num(colsBox, 1, 12); colsBox.Location = new Point(52, 6); colsBox.Width = 52;
            Label gx = new Label { Text = "colunas  x", AutoSize = true, Location = new Point(106, 9), ForeColor = ArxUi.Muted };
            Num(rowsBox, 1, 12); rowsBox.Location = new Point(170, 6); rowsBox.Width = 52;
            colsBox.ValueChanged += delegate { OnGridChanged(); }; rowsBox.ValueChanged += delegate { OnGridChanged(); };
            gridRow.Controls.AddRange(new Control[] { gl, colsBox, gx, rowsBox });

            Panel themeRow = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = ArxUi.Panel };
            themeRow.Controls.Add(new Label { Text = "Tema desta página:", AutoSize = true, Location = new Point(0, 6), ForeColor = ArxUi.Muted });
            pageThemeBox.DropDownStyle = ComboBoxStyle.DropDownList; StyleCombo(pageThemeBox); pageThemeBox.Location = new Point(0, 26); pageThemeBox.Width = 228;
            pageThemeBox.Items.Add("Usar o tema geral");
            for (int i = 0; i + 1 < ArxCatalog.Themes.Length; i += 2) pageThemeBox.Items.Add(ArxCatalog.Themes[i + 1]);
            pageThemeBox.SelectedIndexChanged += delegate
            {
                if (loading) return;
                ArxPage p = CurrentPage(); if (p == null) return;
                p.theme = pageThemeBox.SelectedIndex <= 0 ? "" : ArxCatalog.Themes[(pageThemeBox.SelectedIndex - 1) * 2];
                Changed();
            };
            themeRow.Controls.Add(pageThemeBox);
            left.Controls.Add(pages); left.Controls.Add(hintTree); left.Controls.Add(lp); left.Controls.Add(themeRow); left.Controls.Add(gridRow); left.Controls.Add(pageButtons);

            // direita: itens
            Panel rightPanel = new Panel { Dock = DockStyle.Right, Width = 360, BackColor = ArxUi.Panel, Padding = new Padding(12) };
            BuildItemsPanel(rightPanel);

            // centro: prévia
            Panel center = new Panel { Dock = DockStyle.Fill, BackColor = ArxUi.Back, Padding = new Padding(12) };
            Panel previewBar = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = ArxUi.Back };
            Label pv = Header("PRÉVIA (igual ao aparelho)"); pv.Location = new Point(0, 10);
            previewSize.DropDownStyle = ComboBoxStyle.DropDownList; previewSize.Items.AddRange(PreviewNames); previewSize.SelectedIndex = 0;
            StyleCombo(previewSize); previewSize.Width = 150; previewSize.Location = new Point(230, 6);
            previewSize.SelectedIndexChanged += delegate { LayoutPreview(); };
            editMode.Text = "Editar (arrastar e redimensionar)"; editMode.Checked = true; editMode.AutoSize = true; editMode.ForeColor = ArxUi.Text; editMode.Location = new Point(395, 9);
            editMode.CheckedChanged += delegate { PushEditState(); };
            previewBar.Controls.AddRange(new Control[] { pv, previewSize, editMode });
            previewHost.Dock = DockStyle.Fill; previewHost.BackColor = ArxUi.Back;
            previewHost.Resize += delegate { LayoutPreview(); };
            preview.ScrollBarsEnabled = false; preview.ScriptErrorsSuppressed = true; preview.IsWebBrowserContextMenuEnabled = false; preview.AllowWebBrowserDrop = false;
            preview.ObjectForScripting = new ArxPreviewBridge(this);
            preview.DocumentCompleted += delegate { previewReady = true; layoutDirty = true; lastPreviewData = ""; resyncArt = true; };
            previewHost.Controls.Add(preview);
            Label tip = new Label { Dock = DockStyle.Bottom, Height = 40, ForeColor = ArxUi.Muted, Font = new Font("Segoe UI", 8.5f), TextAlign = ContentAlignment.MiddleCenter,
                Text = "Arraste um item para mudar de lugar. Puxe o quadradinho amarelo para mudar o tamanho. Com \"Editar\" desligado, os botões da prévia funcionam de verdade." };
            center.Controls.Add(previewHost); center.Controls.Add(tip); center.Controls.Add(previewBar);

            Controls.Add(center); Controls.Add(rightPanel); Controls.Add(left); Controls.Add(top);

        }

        private void BuildItemsPanel(Panel host)
        {
            FlowLayoutPanel f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = ArxUi.Panel };
            int w = 326;
            f.Controls.Add(Header("ADICIONAR ITEM"));
            addKind.DropDownStyle = ComboBoxStyle.DropDownList; StyleCombo(addKind); addKind.Width = w; addKind.MaxDropDownItems = 20;
            foreach (ArxTileKind k in ArxCatalog.Kinds) addKind.Items.Add(k.Category + "  ›  " + k.Name);
            addKind.SelectedIndex = 0;
            addKind.SelectedIndexChanged += delegate { addDesc.Text = ArxCatalog.Kinds[addKind.SelectedIndex].Description; };
            f.Controls.Add(addKind);
            addDesc.Width = w; addDesc.Height = 34; addDesc.ForeColor = ArxUi.Muted; addDesc.Font = new Font("Segoe UI", 8.5f); addDesc.Text = ArxCatalog.Kinds[0].Description;
            f.Controls.Add(addDesc);
            Button add = MakeButton("+ Adicionar na página", true); add.Width = w; add.Click += delegate { AddTile(); };
            f.Controls.Add(add);

            Label li = Header("ITENS DESTA PÁGINA"); li.Margin = new Padding(0, 14, 0, 4); f.Controls.Add(li);
            tileList.Width = w; tileList.Height = 170; tileList.BackColor = ArxUi.Field; tileList.ForeColor = ArxUi.Text; tileList.BorderStyle = BorderStyle.None; tileList.IntegralHeight = false;
            tileList.Font = new Font("Segoe UI", 9.5f); tileList.ItemHeight = 22;
            tileList.SelectedIndexChanged += delegate { if (!loading) { ArxPage p = CurrentPage(); selected = p != null && tileList.SelectedIndex >= 0 && tileList.SelectedIndex < p.tiles.Count ? p.tiles[tileList.SelectedIndex] : null; LoadProps(); PushEditState(); } };
            f.Controls.Add(tileList);
            FlowLayoutPanel tb = new FlowLayoutPanel { Width = w, Height = 38, BackColor = ArxUi.Panel, Margin = new Padding(0, 4, 0, 0) };
            Button dup = MakeButton("Duplicar", false); dup.Width = 104; dup.Click += delegate { DuplicateTile(); };
            Button del = MakeButton("Excluir", false); del.Width = 104; del.Click += delegate { DeleteTile(); };
            Button moveTo = MakeButton("Mover p/ página", false); moveTo.Width = 110; moveTo.Click += delegate { MoveTileToPage(moveTo); };
            tb.Controls.AddRange(new Control[] { dup, del, moveTo });
            f.Controls.Add(tb);

            props.Width = w; props.AutoSize = true; props.BackColor = ArxUi.Panel;
            FlowLayoutPanel pf = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BackColor = ArxUi.Panel };
            Label pe = Header("EDITAR ITEM"); pe.Margin = new Padding(0, 12, 0, 2); pf.Controls.Add(pe);
            kindLabel.AutoSize = true; kindLabel.ForeColor = ArxUi.Accent; kindLabel.Margin = new Padding(0, 0, 0, 6); pf.Controls.Add(kindLabel);

            FieldRow(pf, "Título", titleBox, w, null);
            titleBox.TextChanged += delegate { Edit(t => t.title = titleBox.Text); };
            FieldRow(pf, "Visual", styleBox, w, styleRow);
            styleBox.SelectedIndexChanged += delegate { Edit(t => { ArxTileKind k = ArxCatalog.Kind(t.type); if (styleBox.SelectedIndex >= 0 && k.Styles.Length > 0) t.style = k.Styles[styleBox.SelectedIndex * 2]; }); };
            FieldRow(pf, "Valor mostrado", srcBox, w, srcRow);
            srcBox.DropDown += delegate { FillSources(); };
            srcBox.SelectedIndexChanged += delegate { Edit(t => { SourceItem s = srcBox.SelectedItem as SourceItem; if (s != null) t.src = s.Id; }); };
            FieldRow(pf, "Ação", actionBox, w, actionRow);
            for (int i = 0; i + 1 < ArxCatalog.ArxActions.Length; i += 2) actionBox.Items.Add(ArxCatalog.ArxActions[i + 1]);
            actionBox.SelectedIndexChanged += delegate { Edit(t => { if (actionBox.SelectedIndex >= 0) t.action = ArxCatalog.ArxActions[actionBox.SelectedIndex * 2]; }); UpdateTextHint(); };
            FieldRow(pf, "Texto", textBox, w, textRow);
            textHint.Width = w; textHint.Height = 30; textHint.ForeColor = ArxUi.Muted; textHint.Font = new Font("Segoe UI", 8.25f); pf.Controls.Add(textHint); textRow.Add(textHint);
            textBox.TextChanged += delegate { Edit(t => t.text = textBox.Text); };

            Panel colorRow = new Panel { Width = w, Height = 34, BackColor = ArxUi.Panel };
            Label cl = new Label { Text = "Cor", AutoSize = true, Location = new Point(0, 8), ForeColor = ArxUi.Muted };
            colorButton.Location = new Point(110, 3); colorButton.Size = new Size(110, 28); colorButton.FlatStyle = FlatStyle.Flat; colorButton.Text = "Padrão";
            colorButton.Click += delegate { PickColor(); };
            Button colorReset = MakeButton("Usar o tema", false); colorReset.Location = new Point(226, 3); colorReset.Size = new Size(100, 28);
            colorReset.Click += delegate { Edit(t => t.color = ""); LoadProps(); };
            colorRow.Controls.AddRange(new Control[] { cl, colorButton, colorReset });
            pf.Controls.Add(colorRow);

            Num(sizeBox, 40, 300); sizeBox.Increment = 10;
            FieldRow(pf, "Tamanho do texto %", sizeBox, w, null);
            sizeBox.ValueChanged += delegate { Edit(t => t.size = (int)sizeBox.Value); };

            Panel pos = new Panel { Width = w, Height = 60, BackColor = ArxUi.Panel };
            string[] pn = { "Coluna", "Linha", "Largura", "Altura" };
            NumericUpDown[] pb = { xBox, yBox, wBox, hBox };
            for (int i = 0; i < 4; i++)
            {
                pos.Controls.Add(new Label { Text = pn[i], AutoSize = true, Location = new Point(i * 82, 4), ForeColor = ArxUi.Muted });
                Num(pb[i], 0, 12); pb[i].Location = new Point(i * 82, 24); pb[i].Width = 74;
                pos.Controls.Add(pb[i]);
                pb[i].ValueChanged += delegate { OnPositionBoxes(); };
            }
            pf.Controls.Add(pos);
            props.Controls.Add(pf);
            f.Controls.Add(props);
            host.Controls.Add(f);
        }

        private void FieldRow(FlowLayoutPanel parent, string label, Control box, int w, List<Control> group)
        {
            Panel row = new Panel { Width = w, Height = 34, BackColor = ArxUi.Panel };
            Label l = new Label { Text = label, AutoSize = false, Width = 108, Height = 30, Location = new Point(0, 8), ForeColor = ArxUi.Muted };
            box.Location = new Point(110, 4); box.Width = w - 110;
            if (box is ComboBox) { ((ComboBox)box).DropDownStyle = ComboBoxStyle.DropDownList; StyleCombo((ComboBox)box); }
            if (box is TextBox) { box.BackColor = ArxUi.Field; box.ForeColor = ArxUi.Text; ((TextBox)box).BorderStyle = BorderStyle.FixedSingle; }
            row.Controls.Add(l); row.Controls.Add(box);
            parent.Controls.Add(row);
            if (group != null) group.Add(row);
        }

        private static Label Header(string text)
        {
            return new Label { Text = text, AutoSize = true, ForeColor = ArxUi.Muted, Font = new Font("Segoe UI Semibold", 8.5f), Margin = new Padding(0, 0, 0, 4) };
        }

        private static Button MakeButton(string text, bool primary)
        {
            Button b = new Button { Text = text, FlatStyle = FlatStyle.Flat, Height = 30, AutoSize = false, Width = Math.Max(90, TextRenderer.MeasureText(text, ArxUi.Normal).Width + 26), Cursor = Cursors.Hand };
            b.BackColor = primary ? ArxUi.Accent : ArxUi.Field;
            b.ForeColor = primary ? Color.White : ArxUi.Text;
            b.FlatAppearance.BorderColor = primary ? ArxUi.Accent : ArxUi.Border;
            b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(86, 160, 255) : Color.FromArgb(42, 50, 62);
            b.Margin = new Padding(4, 0, 4, 0);
            return b;
        }

        private static void StyleCombo(ComboBox c)
        {
            c.FlatStyle = FlatStyle.Flat; c.BackColor = ArxUi.Field; c.ForeColor = ArxUi.Text;
        }

        private static void Num(NumericUpDown n, int min, int max)
        {
            n.Minimum = min; n.Maximum = max; n.BackColor = ArxUi.Field; n.ForeColor = ArxUi.Text; n.BorderStyle = BorderStyle.FixedSingle;
        }

        private void LayoutPreview()
        {
            Size want = PreviewSizes[Math.Max(0, previewSize.SelectedIndex)];
            Size avail = previewHost.ClientSize;
            float scale = Math.Min(1f, Math.Min(avail.Width / (float)want.Width, avail.Height / (float)want.Height));
            int w = Math.Max(200, (int)(want.Width * scale)), h = Math.Max(150, (int)(want.Height * scale));
            preview.Bounds = new Rectangle((avail.Width - w) / 2, (avail.Height - h) / 2, w, h);
        }

        // ------------------------------------------------------------------ páginas
        private void RefreshTree()
        {
            loading = true;
            pages.BeginUpdate();
            pages.Nodes.Clear();
            for (int g = 0; g < profile.groups.Count; g++)
            {
                ArxGroup gr = profile.groups[g];
                TreeNode gn = new TreeNode("Botão " + (g + 1) + " - " + gr.name) { Tag = new int[] { g, -1 }, NodeFont = new Font("Segoe UI Semibold", 10f), ForeColor = ArxUi.Text };
                for (int p = 0; p < gr.pages.Count; p++)
                {
                    TreeNode pn = new TreeNode(gr.pages[p].name) { Tag = new int[] { g, p }, ForeColor = Color.FromArgb(190, 200, 214) };
                    gn.Nodes.Add(pn);
                    if (g == curGroup && p == curPage) pages.SelectedNode = pn;
                }
                pages.Nodes.Add(gn);
            }
            pages.ExpandAll();
            pages.EndUpdate();
            loading = false;
            if (pages.SelectedNode == null && pages.Nodes.Count > 0 && pages.Nodes[0].Nodes.Count > 0) pages.SelectedNode = pages.Nodes[0].Nodes[0];
            RefreshPageUi();
        }

        private void OnTreeSelect()
        {
            if (loading || pages.SelectedNode == null) return;
            int[] tag = (int[])pages.SelectedNode.Tag;
            curGroup = tag[0];
            if (tag[1] >= 0) curPage = tag[1];
            else if (profile.groups[curGroup].pages.Count > 0) curPage = Math.Min(curPage, profile.groups[curGroup].pages.Count - 1);
            selected = null;
            RefreshPageUi();
            ShowPreviewPage();
        }

        private void OnRename(object sender, NodeLabelEditEventArgs e)
        {
            if (e.Label == null) return;
            string name = e.Label.Trim();
            if (name.Length == 0) { e.CancelEdit = true; return; }
            int[] tag = (int[])e.Node.Tag;
            if (tag[1] < 0)
            {
                e.CancelEdit = true;
                string clean = name.StartsWith("Botão ") && name.Contains(" - ") ? name.Substring(name.IndexOf(" - ") + 3) : name;
                profile.groups[tag[0]].name = clean;
                BeginInvoke(new Action(RefreshTree));
            }
            else profile.groups[tag[0]].pages[tag[1]].name = name;
            Changed();
        }

        private ArxPage CurrentPage()
        {
            if (curGroup < 0 || curGroup >= profile.groups.Count) return null;
            ArxGroup g = profile.groups[curGroup];
            return curPage >= 0 && curPage < g.pages.Count ? g.pages[curPage] : null;
        }

        private void RefreshPageUi()
        {
            loading = true;
            ArxPage p = CurrentPage();
            colsBox.Enabled = rowsBox.Enabled = p != null;
            if (p != null) { colsBox.Value = p.cols; rowsBox.Value = p.rows; }
            pageThemeBox.Enabled = p != null;
            if (p != null) pageThemeBox.SelectedIndex = string.IsNullOrEmpty(p.theme) ? 0 : Math.Max(0, Array.IndexOf(ArxCatalog.Themes, p.theme) / 2 + 1);
            tileList.BeginUpdate();
            tileList.Items.Clear();
            if (p != null) foreach (ArxTile t in p.tiles) tileList.Items.Add(ArxCatalog.TileLabel(t));
            if (selected != null && p != null && p.tiles.Contains(selected)) tileList.SelectedIndex = p.tiles.IndexOf(selected);
            else selected = null;
            tileList.EndUpdate();
            loading = false;
            LoadProps();
        }

        private void AddPage()
        {
            ArxGroup g = profile.groups[Math.Max(0, curGroup)];
            ArxPage p = new ArxPage { name = "Página " + (g.pages.Count + 1) };
            g.pages.Add(p);
            curPage = g.pages.Count - 1;
            selected = null;
            Changed(); RefreshTree(); ShowPreviewPage();
        }

        private void DuplicatePage()
        {
            ArxPage src = CurrentPage(); if (src == null) return;
            ArxPage copy = new ArxPage { name = src.name + " (cópia)", cols = src.cols, rows = src.rows };
            foreach (ArxTile t in src.tiles) { ArxTile c = t.Clone(); c.id = profile.nextId++; copy.tiles.Add(c); }
            profile.groups[curGroup].pages.Insert(curPage + 1, copy);
            curPage++;
            Changed(); RefreshTree(); ShowPreviewPage();
        }

        private void DeletePage()
        {
            ArxPage p = CurrentPage(); if (p == null) return;
            if (p.tiles.Count > 0 && MessageBox.Show(this, "Excluir a página \"" + p.name + "\" com " + p.tiles.Count + " itens?", "Excluir página", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            profile.groups[curGroup].pages.RemoveAt(curPage);
            curPage = Math.Max(0, curPage - 1);
            selected = null;
            Changed(); RefreshTree(); ShowPreviewPage();
        }

        private void MovePage(int dir)
        {
            ArxPage p = CurrentPage(); if (p == null) return;
            List<ArxPage> list = profile.groups[curGroup].pages;
            int to = curPage + dir;
            if (to < 0 || to >= list.Count)
            {
                // passa para o grupo vizinho
                int g2 = curGroup + dir;
                if (g2 < 0 || g2 >= profile.groups.Count) return;
                list.RemoveAt(curPage);
                List<ArxPage> other = profile.groups[g2].pages;
                if (dir > 0) { other.Insert(0, p); curPage = 0; } else { other.Add(p); curPage = other.Count - 1; }
                curGroup = g2;
            }
            else
            {
                list.RemoveAt(curPage); list.Insert(to, p); curPage = to;
            }
            Changed(); RefreshTree(); ShowPreviewPage();
        }

        private void OnGridChanged()
        {
            if (loading) return;
            ArxPage p = CurrentPage(); if (p == null) return;
            p.cols = (int)colsBox.Value; p.rows = (int)rowsBox.Value;
            foreach (ArxTile t in p.tiles) ArxProfile.ClampTile(p, t);
            Changed(); LoadProps();
        }

        // ------------------------------------------------------------------ itens
        private void AddTile()
        {
            ArxPage p = CurrentPage();
            if (p == null) { AddPage(); p = CurrentPage(); }
            ArxTileKind k = ArxCatalog.Kinds[addKind.SelectedIndex];
            int w = Math.Min(k.W, p.cols), h = Math.Min(k.H, p.rows), x, y;
            if (!ArxProfile.FindFreeSpot(p, w, h, out x, out y) && !ArxProfile.FindFreeSpot(p, w = 1, h = 1, out x, out y))
            {
                MessageBox.Show(this, "Não sobrou espaço livre nesta página. Aumente a grade (colunas x linhas) ou crie outra página.", "Página cheia", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ArxTile t = new ArxTile { id = profile.nextId++, type = k.Type, x = x, y = y, w = w, h = h, title = k.DefaultTitle, src = k.DefaultSource, style = k.Styles.Length > 0 ? k.Styles[0] : "" };
            if (k.UsesAction) { t.action = "media:play"; t.title = "PLAY / PAUSE"; }
            if (k.Type == "sensors") t.text = "cpu,cpuT,gpu,gpuT,ram,fps";
            if (k.Type == "text") t.text = "Meu texto";
            p.tiles.Add(t);
            selected = t;
            Changed(); RefreshPageUi(); PushEditState();
        }

        private void DuplicateTile()
        {
            ArxPage p = CurrentPage(); if (p == null || selected == null) return;
            ArxTile c = selected.Clone(); c.id = profile.nextId++;
            int x, y;
            if (!ArxProfile.FindFreeSpot(p, c.w, c.h, out x, out y)) { MessageBox.Show(this, "Não há espaço livre do mesmo tamanho nesta página.", "Duplicar", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            c.x = x; c.y = y;
            p.tiles.Add(c); selected = c;
            Changed(); RefreshPageUi(); PushEditState();
        }

        private void DeleteTile()
        {
            ArxPage p = CurrentPage(); if (p == null || selected == null) return;
            int i = p.tiles.IndexOf(selected);
            p.tiles.Remove(selected);
            selected = p.tiles.Count == 0 ? null : p.tiles[Math.Min(i, p.tiles.Count - 1)];
            Changed(); RefreshPageUi(); PushEditState();
        }

        private void MoveTileToPage(Control anchor)
        {
            if (selected == null) return;
            ContextMenuStrip menu = new ContextMenuStrip();
            for (int g = 0; g < profile.groups.Count; g++)
            {
                for (int p = 0; p < profile.groups[g].pages.Count; p++)
                {
                    if (g == curGroup && p == curPage) continue;
                    int gg = g, pp = p;
                    menu.Items.Add("Botão " + (g + 1) + " › " + profile.groups[g].pages[p].name, null, delegate
                    {
                        ArxPage from = CurrentPage(), to = profile.groups[gg].pages[pp];
                        int x, y;
                        ArxTile t = selected;
                        if (!ArxProfile.FindFreeSpot(to, t.w, t.h, out x, out y)) { MessageBox.Show(this, "Não cabe nessa página.", "Mover", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                        from.tiles.Remove(t); t.x = x; t.y = y; to.tiles.Add(t);
                        selected = null;
                        Changed(); RefreshPageUi(); PushEditState();
                    });
                }
            }
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        private void LoadProps()
        {
            loading = true;
            ArxTile t = selected;
            props.Visible = t != null;
            if (t != null)
            {
                ArxTileKind k = ArxCatalog.Kind(t.type);
                kindLabel.Text = k.Name + "  -  " + k.Description;
                kindLabel.MaximumSize = new Size(326, 0);
                titleBox.Text = t.title ?? "";
                styleBox.Items.Clear();
                for (int i = 0; i + 1 < k.Styles.Length; i += 2) styleBox.Items.Add(k.Styles[i + 1]);
                int si = Array.IndexOf(k.Styles, t.style);
                styleBox.SelectedIndex = styleBox.Items.Count == 0 ? -1 : (si >= 0 ? si / 2 : 0);
                SetVisible(styleRow, k.Styles.Length > 0);
                SetVisible(srcRow, k.UsesSource);
                if (k.UsesSource) { FillSources(); }
                SetVisible(actionRow, k.UsesAction);
                if (k.UsesAction)
                {
                    int ai = -1;
                    for (int i = 0; i < ArxCatalog.ArxActions.Length; i += 2) if (ArxCatalog.ArxActions[i] == (t.action ?? "")) ai = i / 2;
                    actionBox.SelectedIndex = ai;
                }
                SetVisible(textRow, k.UsesText);
                textBox.Text = t.text ?? "";
                UpdateTextHint();
                colorButton.BackColor = string.IsNullOrEmpty(t.color) ? ArxUi.Field : ParseColor(t.color, ArxUi.Field);
                colorButton.Text = string.IsNullOrEmpty(t.color) ? "Do tema" : t.color;
                colorButton.ForeColor = ArxUi.Text;
                sizeBox.Value = Math.Max(40, Math.Min(300, t.size));
                ArxPage p = CurrentPage();
                xBox.Maximum = p.cols - 1; yBox.Maximum = p.rows - 1; wBox.Minimum = 1; hBox.Minimum = 1; wBox.Maximum = p.cols; hBox.Maximum = p.rows;
                xBox.Value = t.x; yBox.Value = t.y; wBox.Value = t.w; hBox.Value = t.h;
            }
            loading = false;
        }

        private void UpdateTextHint()
        {
            if (selected == null) return;
            ArxTileKind k = ArxCatalog.Kind(selected.type);
            string hint = k.TextHint;
            if (k.UsesAction)
            {
                switch (selected.action ?? "")
                {
                    case "run:": hint = "Caminho do programa ou arquivo, ou um site (https://...)"; break;
                    case "keys:": hint = "Teclas com +. Ex.: ctrl+shift+esc, win+e, alt+f4, f13"; break;
                    case "type:": hint = "O texto que vai ser digitado onde o cursor estiver"; break;
                    case "page:": hint = "Botão.página. Ex.: 3.2 = botão 3, página 2"; break;
                    default: hint = "Não precisa de texto para esta ação"; break;
                }
            }
            textHint.Text = hint;
        }

        private static void SetVisible(List<Control> group, bool visible)
        {
            foreach (Control c in group) c.Visible = visible;
        }

        private sealed class SourceItem
        {
            public string Id, Name;
            public override string ToString() { return Name; }
        }

        private void FillSources()
        {
            bool was = loading;
            loading = true;
            string cur = selected != null ? selected.src : "";
            srcBox.BeginUpdate();
            srcBox.Items.Clear();
            foreach (string[] m in ArxCatalog.Metrics) srcBox.Items.Add(new SourceItem { Id = m[0], Name = m[1] });
            foreach (string s in PcInfo.SensorNames()) srcBox.Items.Add(new SourceItem { Id = "s:" + s, Name = "Afterburner: " + s });
            if (!string.IsNullOrEmpty(cur) && !srcBox.Items.Cast<SourceItem>().Any(i => i.Id == cur)) srcBox.Items.Add(new SourceItem { Id = cur, Name = ArxCatalog.MetricName(cur) });
            srcBox.SelectedItem = srcBox.Items.Cast<SourceItem>().FirstOrDefault(i => i.Id == cur);
            srcBox.EndUpdate();
            loading = was;
        }

        private void Edit(Action<ArxTile> change)
        {
            if (loading || selected == null) return;
            change(selected);
            Changed();
            int i = CurrentPage() != null ? CurrentPage().tiles.IndexOf(selected) : -1;
            if (i >= 0 && i < tileList.Items.Count)
            {
                loading = true;
                tileList.Items[i] = ArxCatalog.TileLabel(selected);
                loading = false;
            }
        }

        private void OnPositionBoxes()
        {
            if (loading || selected == null) return;
            ArxPage p = CurrentPage();
            selected.x = (int)xBox.Value; selected.y = (int)yBox.Value; selected.w = (int)wBox.Value; selected.h = (int)hBox.Value;
            ArxProfile.ClampTile(p, selected);
            Changed(); LoadProps();
        }

        private void PickColor()
        {
            if (selected == null) return;
            using (ColorDialog d = new ColorDialog { FullOpen = true, Color = ParseColor(selected.color, ArxUi.Accent) })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string hex = "#" + d.Color.R.ToString("x2") + d.Color.G.ToString("x2") + d.Color.B.ToString("x2");
                Edit(t => t.color = hex);
                LoadProps();
            }
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            try { return string.IsNullOrEmpty(hex) ? fallback : ColorTranslator.FromHtml(hex); } catch { return fallback; }
        }

        // ------------------------------------------------------------------ chamadas da prévia
        internal void SelectTileFromPreview(int id)
        {
            ArxPage p = CurrentPage();
            selected = id == 0 || p == null ? null : p.tiles.FirstOrDefault(t => t.id == id);
            loading = true;
            tileList.SelectedIndex = selected == null ? -1 : p.tiles.IndexOf(selected);
            loading = false;
            LoadProps();
            PushEditState();
        }

        internal void MoveTileFromPreview(int id, int x, int y, int w, int h)
        {
            ArxPage p = CurrentPage();
            ArxTile t = p == null ? null : p.tiles.FirstOrDefault(i => i.id == id);
            if (t == null) return;
            t.x = x; t.y = y; t.w = w; t.h = h;
            ArxProfile.ClampTile(p, t);
            selected = t;
            Changed(); LoadProps();
        }

        internal void PageFromPreview(int g, int p)
        {
            if (g == curGroup && p == curPage) return;
            curGroup = g; curPage = p; selected = null;
            RefreshTree();
        }

        // ------------------------------------------------------------------ toques (do aparelho ou da prévia)
        internal void HandleTap(string id, bool fromPreview)
        {
            if (!fromPreview && arx.Log != null && id != null && id.StartsWith("bench")) { arx.Log("MEDIDA " + id); return; }
            if (!fromPreview && arx.Log != null) arx.Log("TOQUE " + id);
            if (!fromPreview && id == "ready")
            {
                // a página do aparelho acabou de carregar: manda tudo de novo agora
                arx.Forget("l"); arx.Forget("d"); arx.Forget("art");
                layoutDirty = true; resyncArt = true; lastData = DateTime.MinValue;
                return;
            }
            if (string.IsNullOrEmpty(id) || id[0] != 'a' || id.Length < 2 || !char.IsDigit(id[1])) return;
            string[] parts = id.Substring(1).Split('_');
            int tileId;
            if (!int.TryParse(parts[0], out tileId)) return;
            ArxTile t = profile.FindTile(tileId);
            if (t == null) return;
            string cmd = parts.Length > 1 ? parts[1] : "";
            switch (t.type)
            {
                case "media":
                    if (cmd == "prev") ArxActions.Run("media:prev", "");
                    else if (cmd == "play") ArxActions.Run("media:play", "");
                    else if (cmd == "next") ArxActions.Run("media:next", "");
                    break;
                case "volume":
                    if (cmd == "down") ArxActions.Run("vol:down", "");
                    else if (cmd == "up") ArxActions.Run("vol:up", "");
                    else if (cmd == "mute") ArxActions.Run("vol:mute", "");
                    break;
                case "button":
                    if (t.action != "page:") ArxActions.Run(t.action, t.text);
                    break;
            }
        }

        // ------------------------------------------------------------------ envio dos dados
        private void Changed()
        {
            layoutDirty = true;
            saveDirty = true;
            saveAt = DateTime.UtcNow.AddMilliseconds(800);
        }

        private string LayoutJson()
        {
            var settings = profile.settings;
            return ArxProfile.Json().Serialize(new { groups = profile.groups, settings = settings });
        }

        private static string B64(string s)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
        }

        private void ShowPreviewPage()
        {
            if (!previewReady) return;
            try { preview.Document.InvokeScript("showPage", new object[] { curGroup, curPage }); } catch { }
            PushEditState();
        }

        private void PushEditState()
        {
            if (!previewReady) return;
            try { preview.Document.InvokeScript("setEdit", new object[] { editMode.Checked, selected == null ? 0 : selected.id }); } catch { }
        }

        private bool firstTick = true;
        // Quando o Arx do aparelho é fechado e aberto de novo, a página recarrega e às vezes perde
        // o layout enviado antes dela terminar de carregar. Reenviar de tempos em tempos resolve
        // (a página ignora se o conteúdo for o mesmo).
        private string lastLayoutB64;
        private DateTime lastLayoutRefresh = DateTime.MinValue, lastArtRefresh = DateTime.MinValue;
        private DateTime lastBenchCheck = DateTime.MinValue;
        private volatile int arxConnecting;
        private volatile string arxStatusText;

        private void OnTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;
            if (firstTick) { firstTick = false; if (arx.Log != null) arx.Log("timer do Arx rodando"); }

            // conexão com o Arx (tenta de novo a cada 5 s enquanto o LGS não responde)
            if (!profile.settings.enabled) { SetStatus("Arx: desligado", ArxUi.Muted); }
            else if (!arx.IsInitialized && arxConnecting == 0 && (now - lastArxTry).TotalSeconds >= 5)
            {
                // o SDK às vezes demora para responder: liga numa thread separada para a janela nunca travar
                lastArxTry = now;
                arxConnecting = 1;
                SetStatus("Arx: conectando ao Logitech Gaming Software...", ArxUi.Muted);
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    string status;
                    bool ok = false;
                    try { ok = arx.Initialize(out status); } catch (Exception ex) { status = ex.Message; }
                    if (arx.Log != null) arx.Log("iniciar Arx: " + status);
                    arxStatusText = ok ? null : status;
                    if (ok) layoutDirty = true;
                    arxConnecting = 0;
                });
            }
            if (arxStatusText != null && !arx.IsInitialized) SetStatus("Arx: " + arxStatusText, ArxUi.Warn);

            string tap;
            while ((tap = arx.NextTap()) != null) HandleTap(tap, false);

            // diagnóstico: criar o arquivo "arx-medir.txt" ao lado do programa faz o aparelho medir o fps de cada página
            string benchFlag = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "arx-medir.txt");
            if ((now - lastBenchCheck).TotalSeconds >= 2)
            {
                lastBenchCheck = now;
                if (File.Exists(benchFlag)) { try { File.Delete(benchFlag); } catch { } arx.Send("cmd", "bench" + DateTime.Now.Ticks); if (arx.Log != null) arx.Log("pedindo medição ao aparelho"); }
            }

            if (resync) { resync = false; layoutDirty = true; resyncArt = true; arx.Send("d", B64(metrics.Json)); }

            if (layoutDirty)
            {
                layoutDirty = false;
                string json = LayoutJson();
                lastLayoutB64 = B64(json);
                arx.Send("l", lastLayoutB64);
                if (previewReady)
                {
                    try
                    {
                        preview.Document.InvokeScript("setLayoutJson", new object[] { json });
                        preview.Document.InvokeScript("showPage", new object[] { curGroup, curPage });
                        PushEditState();
                        lastPreviewData = "";
                    }
                    catch { }
                }
            }

            if (arx.DeviceConnected && lastLayoutB64 != null && (now - lastLayoutRefresh).TotalSeconds >= 60)
            {
                lastLayoutRefresh = now;
                arx.Forget("l");
                arx.Send("l", lastLayoutB64);
            }
            if (arx.DeviceConnected && (now - lastArtRefresh).TotalSeconds >= 120)
            {
                lastArtRefresh = now;
                string artNow = metrics.ArtUri;
                if (!string.IsNullOrEmpty(artNow)) { arx.Forget("art"); arx.Send("art", artNow); }
            }

            if ((now - lastData).TotalMilliseconds >= profile.settings.dataMs)
            {
                lastData = now;
                string data = metrics.Json;
                if (profile.settings.enabled && arx.DeviceConnected) arx.Send("d", B64(data));
                if (previewReady && Visible && WindowState != FormWindowState.Minimized && data != lastPreviewData)
                {
                    lastPreviewData = data;
                    try { preview.Document.InvokeScript("setDataJson", new object[] { data }); } catch { }
                }
            }

            if ((metrics.ArtVersion != sentArtVersion || resyncArt) && (arx.DeviceConnected || previewReady))
            {
                sentArtVersion = metrics.ArtVersion; resyncArt = false;
                string art = metrics.ArtUri;
                arx.Send("art", art);
                if (previewReady) { try { preview.Document.InvokeScript("setArt", new object[] { art }); } catch { } }
            }

            int fps = Math.Max(2, Math.Min(30, profile.settings.spectrumFps));
            if ((now - lastSpectrum).TotalMilliseconds >= 1000.0 / fps)
            {
                lastSpectrum = now;
                if ((arx.DeviceConnected || (previewReady && Visible)) && NeedsSpectrum())
                {
                    string hex = metrics.SpectrumHex();
                    if (hex.Length > 0)
                    {
                        if (arx.DeviceConnected) arx.Send("s", hex);
                        if (previewReady && Visible && WindowState != FormWindowState.Minimized) { try { preview.Document.InvokeScript("setSpectrum", new object[] { hex }); } catch { } }
                    }
                }
            }

            if (saveDirty && now >= saveAt)
            {
                saveDirty = false;
                try { profile.Save(); } catch (Exception ex) { SetStatus("Erro ao salvar: " + ex.Message, ArxUi.Warn); }
            }

            if ((now - lastStatus).TotalMilliseconds >= 500 && arx.IsInitialized)
            {
                lastStatus = now;
                if (arx.DeviceConnected) SetStatus("Arx: " + arx.DeviceName + " conectado" + (arx.Focused ? ", mostrando o Arx Control Studio" : " (abra o applet \"Arx Control Studio\" no Arx)"), ArxUi.Good);
                else SetStatus("Arx: pronto. Abra o app Arx Control no celular ou tablet (mesmo Wi-Fi do PC).", ArxUi.Accent);
            }
        }

        private bool NeedsSpectrum()
        {
            foreach (ArxTile t in profile.AllTiles()) if (t.type == "spectrum" || t.type == "vu") return true;
            return false;
        }

        private void SetStatus(string text, Color color)
        {
            if (arxStatus.Text != text) arxStatus.Text = text;
            arxStatus.ForeColor = color;
        }

        // ------------------------------------------------------------------ configurações
        private void ShowSettings()
        {
            ArxSettings s = profile.settings;
            using (Form d = new Form())
            {
                d.Text = "Configurações"; d.BackColor = ArxUi.Panel; d.ForeColor = ArxUi.Text; d.Font = ArxUi.Normal;
                d.FormBorderStyle = FormBorderStyle.FixedDialog; d.MaximizeBox = d.MinimizeBox = false; d.StartPosition = FormStartPosition.CenterParent;
                d.ClientSize = new Size(460, 400);
                FlowLayoutPanel f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16), AutoScroll = true };
                d.Controls.Add(f);

                f.Controls.Add(Header("CORES"));
                string accent = s.accent, bg = s.background, tile = s.tileColor;
                Func<string, string, Action<string>, Control> colorPick = (label, value, set) =>
                {
                    Panel row = new Panel { Width = 410, Height = 34 };
                    row.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(0, 8), ForeColor = ArxUi.Muted });
                    Button b = new Button { Location = new Point(180, 3), Size = new Size(120, 28), FlatStyle = FlatStyle.Flat, Text = value, BackColor = ParseColor(value, ArxUi.Field), ForeColor = Color.White };
                    b.Click += delegate
                    {
                        using (ColorDialog cd = new ColorDialog { FullOpen = true, Color = ParseColor(b.Text, ArxUi.Accent) })
                        {
                            if (cd.ShowDialog(d) != DialogResult.OK) return;
                            string hex = "#" + cd.Color.R.ToString("x2") + cd.Color.G.ToString("x2") + cd.Color.B.ToString("x2");
                            b.Text = hex; b.BackColor = cd.Color; set(hex);
                        }
                    };
                    row.Controls.Add(b);
                    return row;
                };
                f.Controls.Add(colorPick("Cor de destaque", accent, v => accent = v));
                f.Controls.Add(colorPick("Fundo", bg, v => bg = v));
                f.Controls.Add(colorPick("Fundo dos itens", tile, v => tile = v));

                Label h2 = Header("ATUALIZAÇÃO"); h2.Margin = new Padding(0, 12, 0, 4); f.Controls.Add(h2);
                NumericUpDown dataMs = new NumericUpDown(); Num(dataMs, 250, 5000); dataMs.Increment = 250; dataMs.Value = Math.Max(250, Math.Min(5000, s.dataMs));
                NumericUpDown specFps = new NumericUpDown(); Num(specFps, 2, 30); specFps.Value = Math.Max(2, Math.Min(30, s.spectrumFps));
                f.Controls.Add(LabeledRow("Sensores a cada (ms)", dataMs));
                f.Controls.Add(LabeledRow("Visualizador (quadros/s)", specFps));
                f.Controls.Add(new Label { Text = "Se o iPad ou o celular ficar lento, diminua os quadros do visualizador.", Width = 410, Height = 32, ForeColor = ArxUi.Muted, Font = new Font("Segoe UI", 8.5f) });

                Label h3 = Header("RELÓGIO E IDIOMA"); h3.Margin = new Padding(0, 8, 0, 4); f.Controls.Add(h3);
                ComboBox devBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 }; StyleCombo(devBox);
                devBox.Items.AddRange(new object[] { "Automático (pelo tamanho da tela)", "Tablet", "Celular" });
                devBox.SelectedIndex = s.device == "tablet" ? 1 : (s.device == "phone" ? 2 : 0);
                f.Controls.Add(LabeledRow("Tipo de aparelho", devBox));
                CheckBox kbColor = new CheckBox { Text = "Cores acompanham a cor do teclado (LED)", Checked = s.followKeyboard, AutoSize = true };
                f.Controls.Add(kbColor);
                CheckBox c24 = new CheckBox { Text = "Relógio de 24 horas", Checked = s.clock24, AutoSize = true };
                CheckBox csec = new CheckBox { Text = "Mostrar os segundos", Checked = s.showSeconds, AutoSize = true };
                ComboBox lang = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 }; StyleCombo(lang);
                lang.Items.AddRange(new object[] { "Português", "English" }); lang.SelectedIndex = s.language == "en" ? 1 : 0;
                f.Controls.Add(c24); f.Controls.Add(csec); f.Controls.Add(LabeledRow("Idioma no aparelho", lang));

                Button ok = MakeButton("Salvar", true); ok.Margin = new Padding(0, 14, 0, 0);
                ok.Click += delegate
                {
                    s.accent = accent; s.background = bg; s.tileColor = tile;
                    s.dataMs = (int)dataMs.Value; s.spectrumFps = (int)specFps.Value;
                    s.followKeyboard = kbColor.Checked;
                    s.device = devBox.SelectedIndex == 1 ? "tablet" : (devBox.SelectedIndex == 2 ? "phone" : "auto");
                    s.clock24 = c24.Checked; s.showSeconds = csec.Checked; s.language = lang.SelectedIndex == 1 ? "en" : "pt";
                    metrics.IntervalMs = s.dataMs;
                    Changed();
                    d.DialogResult = DialogResult.OK;
                };
                f.Controls.Add(ok);
                d.ShowDialog(this);
            }
        }

        private static Control LabeledRow(string label, Control box)
        {
            Panel row = new Panel { Width = 410, Height = 34 };
            row.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(0, 8), ForeColor = ArxUi.Muted });
            box.Location = new Point(180, 4); if (box.Width > 220) box.Width = 220;
            row.Controls.Add(box);
            return row;
        }

        private void ResetToDefaults()
        {
            if (MessageBox.Show(this, "Trocar todas as páginas pelas páginas prontas? As suas páginas atuais vão ser substituídas (fica uma cópia em arx-perfil.json.antes).", "Páginas prontas", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { if (File.Exists(ArxProfile.PathOnDisk)) File.Copy(ArxProfile.PathOnDisk, ArxProfile.PathOnDisk + ".antes", true); } catch { }
            ArxSettings keep = profile.settings;
            profile = ArxProfile.LoadDefault();
            profile.settings = keep;
            curGroup = 0; curPage = 0; selected = null;
            Changed(); RefreshTree(); ShowPreviewPage();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!reallyExit && e.CloseReason == CloseReason.UserClosing)
            {
                // fechar a janela só esconde: o Arx continua funcionando
                e.Cancel = true;
                Hide();
                ShowInTaskbar = false;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            if (saveDirty) { try { profile.Save(); } catch { } }
            arx.Dispose();
            metrics.Dispose();
            base.OnFormClosed(e);
        }
    }
}
