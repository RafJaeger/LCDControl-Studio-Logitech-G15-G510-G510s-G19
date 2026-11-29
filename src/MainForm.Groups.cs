using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LCDControlStudio
{
    internal sealed class PageInfo
    {
        public LcdPage Id;
        public string Name;
        public int Group;
    }

    /// <summary>
    /// Os 4 botões do G510 = 4 grupos. Cada grupo tem quantas páginas o usuário quiser:
    /// criar, renomear, duplicar, reordenar, mover de grupo e excluir.
    /// Páginas criadas pelo usuário usam ids a partir de 1000.
    /// </summary>
    public sealed partial class MainForm
    {
        // Cada botão tem um tema: 1 = informações do sistema, 2 = hardware e rede, 3 = som, 4 = custom e integrações.
        internal static readonly string[] GroupNames = { "Sistema", "Hardware e rede", "Som", "Custom e integrações" };
        private readonly List<PageInfo> pageRegistry = new List<PageInfo>();
        private int currentGroup;

        private object[] PageItems
        {
            get { return pageRegistry.OrderBy(p => p.Group).Select(p => (object)p.Name).ToArray(); }
        }

        private void InitDefaultRegistry()
        {
            pageRegistry.Clear();
            Action<LcdPage, string, int> add = (id, name, group) => pageRegistry.Add(new PageInfo { Id = id, Name = name, Group = group });
            add(LcdPage.Dashboard, "Dashboard", 0);
            add(LcdPage.DashboardAlt, "Dashboard 2", 0);
            add(LcdPage.DashboardCompact, "Dashboard 3", 0);
            add(LcdPage.Info1, "Info", 0);
            add(LcdPage.Info2, "Info 2", 0);
            add(LcdPage.Info3, "Info 3", 0);
            add(LcdPage.SystemDetail, "System", 1);
            add(LcdPage.SystemAlt, "System 2", 1);
            add(LcdPage.SystemCompact, "System 3", 1);
            add(LcdPage.Net1, "Rede", 1);
            add(LcdPage.Net2, "Rede 2", 1);
            add(LcdPage.Net3, "Rede 3", 1);
            add(LcdPage.AudioDetail, "Meters", 2);
            add(LcdPage.AudioAlt, "Meters 2", 2);
            add(LcdPage.AudioXp, "Meters XP", 2);
            add(LcdPage.Player, "Player", 2);
            add(LcdPage.Player2, "Player 2", 2);
            add(LcdPage.Player3, "Player 3", 2);
            add(LcdPage.Visual1, "Visual", 2);
            add(LcdPage.Visual2, "Visual 2", 2);
            add(LcdPage.Visual3, "Visual 3", 2);
            add(LcdPage.Visual4, "Visual 4", 2);
            add(LcdPage.Visual5, "Visual 5", 2);
            add(LcdPage.Visual6, "Visual 6", 2);
            add(LcdPage.Visual7, "Visual 7", 2);
            add(LcdPage.Custom1, "Custom 1", 3);
            add(LcdPage.Custom2, "Custom 2", 3);
            add(LcdPage.Custom3, "Custom 3", 3);
            add(LcdPage.Custom4, "Custom 4", 3);
            add(LcdPage.Custom5, "Custom 5", 3);
        }

        /// <summary>Garante que páginas prontas novas apareçam em perfis antigos (entram no fim do grupo delas).</summary>
        private void EnsureBuiltinPages()
        {
            List<PageInfo> saved = new List<PageInfo>(pageRegistry);
            InitDefaultRegistry();
            List<PageInfo> defaults = new List<PageInfo>(pageRegistry);
            pageRegistry.Clear();
            pageRegistry.AddRange(saved);
            foreach (PageInfo d in defaults)
            {
                if (pageRegistry.Any(p => p.Id == d.Id)) continue;
                if (FindPageByName(d.Name) != null) d.Name = UniquePageName(d.Name);
                int last = pageRegistry.FindLastIndex(p => p.Group == d.Group);
                pageRegistry.Insert(last < 0 ? pageRegistry.Count : last + 1, d);
            }
        }

        private PageInfo FindPage(LcdPage id)
        {
            return pageRegistry.FirstOrDefault(p => p.Id == id);
        }

        private PageInfo FindPageByName(string name)
        {
            return pageRegistry.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private int GroupOf(LcdPage id)
        {
            PageInfo info = FindPage(id);
            return info == null ? 0 : info.Group;
        }

        private LcdPage[] GroupPages(int group)
        {
            return pageRegistry.Where(p => p.Group == group).Select(p => p.Id).ToArray();
        }

        /// <summary>Botão do teclado: abre o grupo; apertando de novo, vai para a próxima página dele.</summary>
        private void CycleGroup(int group)
        {
            LcdPage[] pages = GroupPages(group).Where(HasPageWidgets).ToArray();
            if (pages.Length == 0) pages = GroupPages(group);
            if (pages.Length == 0) return;
            int index = Array.IndexOf(pages, page);
            OpenPage(index < 0 ? pages[0] : pages[(index + 1) % pages.Length]);
        }

        private string UniquePageName(string baseName)
        {
            if (FindPageByName(baseName) == null) return baseName;
            for (int i = 2; i < 999; i++)
            {
                string candidate = baseName + " " + i;
                if (FindPageByName(candidate) == null) return candidate;
            }
            return baseName + " " + Guid.NewGuid().ToString("N").Substring(0, 4);
        }

        private LcdPage AddPage(int group, string name)
        {
            int next = Math.Max(1000, pageRegistry.Select(p => (int)p.Id).DefaultIfEmpty(0).Max() + 1);
            PageInfo info = new PageInfo { Id = (LcdPage)next, Name = UniquePageName(name), Group = group };
            // entra logo depois da última página do grupo
            int last = pageRegistry.FindLastIndex(p => p.Group == group);
            pageRegistry.Insert(last < 0 ? pageRegistry.Count : last + 1, info);
            RefreshPageLists();
            MarkProfileDirty();
            return info.Id;
        }

        private void RefreshPageLists()
        {
            foreach (ComboBox combo in new[] { pageSelector, editorPageSelector })
            {
                bool was = updatingPageSelector;
                updatingPageSelector = true;
                updatingEditorPageSelector = true;
                combo.Items.Clear();
                combo.Items.AddRange(PageItems);
                updatingPageSelector = was;
                updatingEditorPageSelector = false;
            }
            SyncPageSelector();
            RebuildPageChips();
        }

        // ------------------------------------------------------------------
        // Menu de cada página (clique direito no botão da página)
        // ------------------------------------------------------------------
        private void ShowPageMenu(Control anchor, LcdPage target)
        {
            PageInfo info = FindPage(target);
            if (info == null) return;
            ContextMenuStrip menu = new ContextMenuStrip { ShowImageMargin = false, Font = new Font("Segoe UI", 10F) };
            menu.Items.Add(Lang.T("Renomear..."), null, delegate
            {
                string name = AskText(Lang.T("Nome da página"), info.Name);
                if (string.IsNullOrWhiteSpace(name) || name == info.Name) return;
                if (FindPageByName(name.Trim()) != null) { Flash("Já existe uma página com esse nome"); return; }
                info.Name = name.Trim();
                RefreshPageLists();
                MarkProfileDirty();
            });
            menu.Items.Add(Lang.T("Duplicar"), null, delegate
            {
                PushUndo();
                LcdPage copy = AddPage(info.Group, info.Name + " cópia");
                foreach (LayoutWidget w in customWidgets.Where(w => w.Page == target).ToList())
                {
                    LayoutWidget c = w.Clone();
                    c.Page = copy;
                    customWidgets.Add(c);
                }
                OpenPage(copy);
                RebuildPageChips();
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Lang.T("◄  Mover para a esquerda"), null, delegate { MovePage(info, -1); });
            menu.Items.Add(Lang.T("►  Mover para a direita"), null, delegate { MovePage(info, 1); });
            ToolStripMenuItem toGroup = new ToolStripMenuItem(Lang.T("Mover para o botão"));
            for (int g = 0; g < GroupNames.Length; g++)
            {
                int group = g;
                ToolStripItem item = toGroup.DropDownItems.Add(Lang.T("Botão") + " " + (g + 1) + " · " + Lang.T(GroupNames[g]), null, delegate
                {
                    pageRegistry.Remove(info);
                    info.Group = group;
                    int last = pageRegistry.FindLastIndex(p => p.Group == group);
                    pageRegistry.Insert(last < 0 ? pageRegistry.Count : last + 1, info);
                    currentGroup = group;
                    RefreshPageLists();
                    MarkProfileDirty();
                });
                item.Enabled = group != info.Group;
            }
            menu.Items.Add(toGroup);
            menu.Items.Add(new ToolStripSeparator());
            ToolStripItem delete = menu.Items.Add(Lang.T("Excluir página"), null, delegate
            {
                if (pageRegistry.Count(p => p.Group == info.Group) <= 1) { Flash("Cada botão precisa de pelo menos uma página"); return; }
                if (MessageBox.Show(this, "Excluir a página \"" + info.Name + "\" e tudo o que está nela?\n(Ctrl+Z desfaz os itens)", "LCDControl Studio", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                PushUndo();
                LcdPage[] same = GroupPages(info.Group);
                int index = Array.IndexOf(same, info.Id);
                customWidgets.RemoveAll(w => w.Page == info.Id);
                pageRegistry.Remove(info);
                LcdPage[] rest = GroupPages(info.Group);
                OpenPage(rest[Math.Max(0, Math.Min(rest.Length - 1, index - 1))]);
                RefreshPageLists();
                MarkProfileDirty();
            });
            delete.ForeColor = Color.FromArgb(200, 60, 50);
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        private void MovePage(PageInfo info, int direction)
        {
            List<PageInfo> same = pageRegistry.Where(p => p.Group == info.Group).ToList();
            int i = same.IndexOf(info), j = i + direction;
            if (j < 0 || j >= same.Count) return;
            int a = pageRegistry.IndexOf(same[i]), b = pageRegistry.IndexOf(same[j]);
            pageRegistry[a] = same[j];
            pageRegistry[b] = same[i];
            RefreshPageLists();
            MarkProfileDirty();
        }

        private string AskText(string title, string value)
        {
            using (Form form = new Form())
            using (TextBox box = new TextBox())
            using (Button ok = new Button())
            {
                form.Text = title;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ClientSize = new Size(320, 86);
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.BackColor = Ui.Panel2;
                form.ForeColor = Ui.Text;
                box.Text = value;
                box.SetBounds(12, 12, 296, 26);
                box.BackColor = Ui.Input;
                box.ForeColor = Ui.Text;
                box.Font = new Font("Segoe UI", 11F);
                ok.Text = "OK";
                ok.SetBounds(220, 48, 88, 30);
                StyleButton(ok, true);
                ok.DialogResult = DialogResult.OK;
                form.AcceptButton = ok;
                form.Controls.Add(box);
                form.Controls.Add(ok);
                return form.ShowDialog(this) == DialogResult.OK ? box.Text : null;
            }
        }

        // ------------------------------------------------------------------
        // Abas dos 4 botões + botões das páginas do grupo
        // ------------------------------------------------------------------
        private FlowLayoutPanel groupTabs;
        private readonly List<Button> groupButtons = new List<Button>();

        private void BuildGroupTabs(FlowLayoutPanel host)
        {
            groupTabs = host;
        }

        private void RebuildPageChips()
        {
            if (pageChips == null || groupTabs == null) return;
            if (page != LcdPage.Notification) currentGroup = GroupOf(page);

            groupTabs.SuspendLayout();
            if (groupButtons.Count == 0)
            {
                for (int g = 0; g < GroupNames.Length; g++)
                {
                    int group = g;
                    Button tab = new Button { Text = Lang.T("Botão") + " " + (g + 1) + " · " + Lang.T(GroupNames[g]), Height = 32, Margin = new Padding(0, 0, 6, 6) };
                    StyleButton(tab, false);
                    tab.Width = TextRenderer.MeasureText(tab.Text, Font).Width + 30;
                    tab.Click += delegate
                    {
                        currentGroup = group;
                        LcdPage[] pages = GroupPages(group);
                        if (pages.Length > 0 && GroupOf(page) != group) OpenPage(pages[0]);
                        SyncEditorPageToCurrent();
                        selectedWidgetIndex = -1;
                        LoadSelectedWidgetIntoEditor();
                        RebuildPageChips();
                    };
                    groupButtons.Add(tab);
                    groupTabs.Controls.Add(tab);
                }
            }
            for (int g = 0; g < groupButtons.Count; g++)
            {
                StyleButton(groupButtons[g], g == currentGroup);
            }
            groupTabs.ResumeLayout();

            pageChips.SuspendLayout();
            foreach (Control c in pageChips.Controls.Cast<Control>().ToList())
            {
                pageChips.Controls.Remove(c);
                c.Dispose();
            }
            foreach (PageInfo info in pageRegistry.Where(p => p.Group == currentGroup))
            {
                PageInfo current = info;
                Button chip = new Button { Text = info.Name, Tag = info.Name, Height = 28, Margin = new Padding(0, 0, 5, 5) };
                StyleButton(chip, info.Id == page);
                if (info.Id != page && !HasPageWidgets(info.Id)) chip.ForeColor = Ui.Muted;
                chip.Width = TextRenderer.MeasureText(info.Name, Font).Width + 24;
                chip.MouseUp += delegate(object sender, MouseEventArgs e)
                {
                    if (e.Button == MouseButtons.Right) ShowPageMenu(chip, current.Id);
                };
                chip.Click += delegate
                {
                    OpenPage(current.Id);
                    SyncEditorPageToCurrent();
                    selectedWidgetIndex = -1;
                    LoadSelectedWidgetIntoEditor();
                    RebuildPageChips();
                };
                pageChips.Controls.Add(chip);
            }
            Button add = new Button { Text = Lang.T("+ Nova página"), Height = 28, Margin = new Padding(0, 0, 5, 5) };
            StyleButton(add, false);
            add.ForeColor = Ui.Accent;
            add.Width = TextRenderer.MeasureText(add.Text, Font).Width + 24;
            add.Click += delegate { OpenNewPage(); };
            pageChips.Controls.Add(add);
            Label hint = new Label { Text = Lang.T("botão direito na página: renomear, duplicar, mover, excluir"), ForeColor = Ui.Muted, AutoSize = true, Margin = new Padding(6, 7, 0, 0) };
            pageChips.Controls.Add(hint);
            pageChips.ResumeLayout();
            lastChipPage = page;
        }

        private void OpenNewPage()
        {
            int group = currentGroup;
            LcdPage created = AddPage(group, GroupNames[group] == "Custom" ? "Custom" : GroupNames[group]);
            OpenPage(created);
            SyncEditorPageToCurrent();
            selectedWidgetIndex = -1;
            LoadSelectedWidgetIntoEditor();
            ShowSection("Editor");
            RebuildPageChips();
            Flash("Página \"" + PageName(created) + "\" criada no Botão " + (group + 1) + ": adicione itens ou aplique um modelo");
        }

        // ------------------------------------------------------------------
        // Salvar / carregar
        // ------------------------------------------------------------------
        private IEnumerable<string> SerializeRegistry()
        {
            foreach (PageInfo info in pageRegistry)
            {
                yield return "pagedef=" + (int)info.Id + "|" + EncodeSetting(info.Name) + "|" + info.Group;
            }
        }

        private bool registryLoadedFromFile;

        private void LoadRegistryLine(string value)
        {
            if (!registryLoadedFromFile)
            {
                registryLoadedFromFile = true;
                pageRegistry.Clear();
            }
            string[] parts = value.Split('|');
            if (parts.Length < 3) return;
            int id = ParseInt(parts[0], -1);
            string name = DecodeSetting(parts[1]);
            int group = Math.Max(0, Math.Min(GroupNames.Length - 1, ParseInt(parts[2], 0)));
            if (id < 0 || string.IsNullOrEmpty(name) || pageRegistry.Any(p => (int)p.Id == id)) return;
            pageRegistry.Add(new PageInfo { Id = (LcdPage)id, Name = name, Group = group });
        }
    }
}
