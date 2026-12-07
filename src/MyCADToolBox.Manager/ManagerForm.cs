using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using MyCADToolBox.Core;

namespace MyCADToolBox.Manager
{
    internal sealed class ManagerForm : Form
    {
        private Library library;
        private bool dirty;
        private readonly ListBox groups = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        private readonly ListView items = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
            HideSelection = false, MultiSelect = false };
        private readonly Label status = Ui.Label("");
        private readonly Button save;
        private readonly FlowLayoutPanel actions = Ui.Bar();
        private readonly ComboBox placeInto = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
        private ToolGroup Group => groups.SelectedItem as ToolGroup;
        private int Selection => items.SelectedIndices.Count == 0 ? -1 : items.SelectedIndices[0];

        internal ManagerForm(Library library)
        {
            this.library = library;
            Text = "我的工具箱 · 管理器";
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Font;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 460);
            ClientSize = new Size(920, 560);
            var layout = Stack();
            layout.Padding = new Padding(10);
            layout.Controls.Add(Ui.Bar(Ui.Button("导入 LSP…", Pick), Ui.Button("登记已有命令…", AddKnown),
                Ui.Label("也可拖入一个 .lsp 文件")), 0, 0);
            var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1,
                Size = new Size(880, 450), SplitterDistance = 210 };
            var left = Stack();
            left.Controls.Add(Ui.Label("命令库与分组"), 0, 0);
            left.Controls.Add(groups, 0, 1);
            left.Controls.Add(Ui.Bar(Ui.Button("新建组", NewGroup), Ui.Button("改名", RenameGroup),
                Ui.Button("删除组", DeleteGroup), Ui.Button("组上移", () => MoveGroup(-1)), Ui.Button("组下移", () => MoveGroup(1))), 0, 2);
            split.Panel1.Controls.Add(left);
            var right = Stack();
            right.Controls.Add(Ui.Label("按使用顺序排列"), 0, 0);
            items.Columns.Add("按钮名称", 160);
            items.Columns.Add("CAD 命令", 145);
            items.Columns.Add("来源", 350);
            right.Controls.Add(items, 0, 1);
            right.Controls.Add(actions, 0, 2);
            split.Panel2.Controls.Add(right);
            layout.Controls.Add(split, 0, 1);
            save = Ui.Button("保存修改", SaveChanges);
            layout.Controls.Add(Ui.Bar(save, status), 0, 2);
            Controls.Add(layout);
            groups.SelectedIndexChanged += (s, e) => ShowItems();
            FormClosing += ClosingForm;
            WireDrop(this);
            WireDrop(groups);
            WireDrop(items);
            ShowGroups(null);
            UpdateStatus();
        }

        private static TableLayoutPanel Stack()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return panel;
        }

        private void ShowGroups(string selected)
        {
            groups.BeginUpdate();
            groups.Items.Clear();
            groups.Items.Add("全部命令");
            foreach (var group in library.Groups) groups.Items.Add(group);
            groups.SelectedItem = (object)library.FindGroup(selected) ?? groups.Items[0];
            groups.EndUpdate();
        }

        private void ShowItems(int selected = -1)
        {
            items.BeginUpdate();
            items.Items.Clear();
            if (Group == null)
                foreach (var c in library.Commands) AddRow(c.Name, c);
            else
                foreach (var b in Group.Buttons) AddRow(b.DisplayName, library.FindCommand(b.Command));
            if (selected >= 0 && selected < items.Items.Count)
            {
                items.Items[selected].Selected = true;
                items.Items[selected].EnsureVisible();
            }
            items.EndUpdate();
            // Keep the group selector alive when replacing the context-specific action buttons.
            actions.Controls.Remove(placeInto);
            while (actions.Controls.Count > 0) actions.Controls[0].Dispose();
            if (Group == null)
            {
                placeInto.Items.Clear();
                foreach (var group in library.Groups) placeInto.Items.Add(group);
                if (placeInto.Items.Count > 0) placeInto.SelectedIndex = 0;
                actions.Controls.Add(placeInto);
                actions.Controls.Add(Ui.Button("将所选命令加入组", Place));
            }
            else actions.Controls.AddRange(new Control[] {
                Ui.Button("按钮改名", RenameButton), Ui.Button("上移", () => MoveButton(-1)),
                Ui.Button("下移", () => MoveButton(1)), Ui.Button("移出组", RemoveButton) });
        }

        private void AddRow(string caption, ToolCommand command)
        {
            items.Items.Add(new ListViewItem(new[] { caption, command.Name, command.File ?? "已有 CAD 命令" }));
        }

        private void WireDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += (s, e) =>
                e.Effect = DroppedFile(e) == null ? DragDropEffects.None : DragDropEffects.Copy;
            control.DragDrop += (s, e) => { var path = DroppedFile(e); if (path != null) Import(path); };
        }

        private static string DroppedFile(DragEventArgs e)
        {
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            return paths?.Length == 1 && string.Equals(Path.GetExtension(paths[0]), ".lsp", StringComparison.OrdinalIgnoreCase)
                ? paths[0] : null;
        }

        private void Pick()
        {
            using (var dialog = Ui.LispPicker())
                if (dialog.ShowDialog(this) == DialogResult.OK) Import(dialog.FileName);
        }

        private void Import(string path)
        {
            var current = Group?.Id;
            try
            {
                using (var dialog = new ImportForm(library, current, path, dirty))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    library = dialog.Saved;
                }
                dirty = false;
                ShowGroups(current);
                UpdateStatus("已保存。");
            }
            catch (Exception ex) { Inform("无法导入文件。" + ex.Message); }
        }

        private void AddKnown()
        {
            var name = Ui.Ask(this, "登记已有命令", "输入在 AutoCAD 命令行运行的名称");
            if (name == null) return;
            if (!Library.IsCommandName(name)) { Inform("请输入一个有效的 CAD 命令名。"); return; }
            if (!library.Add(name, null, Group))
            {
                Inform(library.Inspect(name, null, Group) == ImportState.OtherSource ? "同名命令已经关联了 LSP 文件。" : "这里已有此命令。");
                return;
            }
            Edit();
        }

        private void Place()
        {
            if (Selection < 0 || !(placeInto.SelectedItem is ToolGroup target)) return;
            var command = library.Commands[Selection];
            if (library.Add(command.Name, command.File, target))
            {
                dirty = true;
                ShowGroups(target.Id);
                UpdateStatus();
            }
            else Inform("本组已有此命令。");
        }

        private void NewGroup()
        {
            var name = Ui.Ask(this, "新建组", "分组名称");
            if (string.IsNullOrWhiteSpace(name)) return;
            var group = new ToolGroup { Name = name };
            library.Groups.Add(group);
            EditGroups(group.Id);
        }

        private void RenameGroup()
        {
            if (Group == null) return;
            string name = Ui.Ask(this, "分组改名", "分组名称", Group.Name);
            if (string.IsNullOrWhiteSpace(name)) return;
            Group.Name = name;
            EditGroups(Group.Id);
        }

        private void DeleteGroup()
        {
            if (Group == null || MessageBox.Show(this, "移除分组「" + Group.Name + "」？组内命令仍可在命令库找到。",
                "删除组", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            library.Groups.Remove(Group);
            EditGroups(null);
        }

        private void RenameButton()
        {
            if (Selection < 0) return;
            var button = Group.Buttons[Selection];
            string caption = Ui.Ask(this, "按钮改名", "按钮名称（清空后显示 CAD 命令名）", button.DisplayName);
            if (caption == null) return;
            button.Caption = caption.Length == 0 ? null : caption;
            Edit(Selection);
        }

        private void RemoveButton()
        {
            if (Selection < 0) return;
            int index = Selection;
            Group.Buttons.RemoveAt(index);
            Edit(Math.Min(index, Group.Buttons.Count - 1));
        }

        private static bool MoveItem<T>(List<T> values, int index, int delta)
        {
            int target = index + delta;
            if (index < 0 || target < 0 || target >= values.Count) return false;
            var entry = values[index];
            values.RemoveAt(index);
            values.Insert(target, entry);
            return true;
        }

        private void MoveGroup(int delta)
        {
            var group = Group;
            if (group != null && MoveItem(library.Groups, library.Groups.IndexOf(group), delta)) EditGroups(group.Id);
        }

        private void MoveButton(int delta)
        {
            int index = Selection;
            if (MoveItem(Group.Buttons, index, delta)) Edit(index + delta);
        }

        private void Edit(int selected = -1) { dirty = true; ShowItems(selected); UpdateStatus(); }
        private void EditGroups(string id) { dirty = true; ShowGroups(id); UpdateStatus(); }
        private void Inform(string message) => MessageBox.Show(this, message, "我的工具箱");
        private void UpdateStatus(string text = null)
        {
            save.Enabled = dirty;
            status.Text = text ?? (dirty ? "有待保存的修改。" : "已与本机命令库同步。");
        }

        private void SaveChanges()
        {
            try { LibraryStore.Save(library); dirty = false; UpdateStatus("已保存，返回图纸即可使用。"); }
            catch (Exception ex) { UpdateStatus("保存失败，可重试。" + ex.Message); }
        }

        private void ClosingForm(object sender, FormClosingEventArgs e)
        {
            if (!dirty) return;
            var choice = MessageBox.Show(this, "是否保存本次布局修改？", "我的工具箱",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (choice == DialogResult.Yes) SaveChanges();
            e.Cancel = choice == DialogResult.Cancel || (choice == DialogResult.Yes && dirty);
        }
    }
}
