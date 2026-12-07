using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using MyCADToolBox.Core;

namespace MyCADToolBox.Manager
{
    internal sealed class ImportForm : Form
    {
        private readonly Library original;
        private readonly string path;
        private readonly ComboBox target = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        private readonly DataGridView grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.CellSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        private readonly Label status = Ui.Label("");
        private readonly Button confirm;
        private readonly bool layoutEdited;
        internal Library Saved { get; private set; }
        private ToolGroup Group => target.SelectedItem as ToolGroup;

        internal ImportForm(Library original, string groupId, string file, bool layoutEdited = false)
        {
            this.original = original;
            this.layoutEdited = layoutEdited;
            path = Library.NormalizeLispPath(file);
            var names = LispCommands.Read(path);
            Text = "导入 LSP · 我的工具箱";
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Font;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(600, 380);
            ClientSize = new Size(780, 440);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12),
                ColumnCount = 1, RowCount = 5 };
            foreach (var height in new[] { -1, -1, 100, -1, -1 })
                layout.RowStyles.Add(height < 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, height));

            var fileLabel = new Label { Text = path, Dock = DockStyle.Fill, AutoEllipsis = true, Height = 28 };
            layout.Controls.Add(fileLabel, 0, 0);
            target.Items.Add("仅入库");
            foreach (var g in original.Groups) target.Items.Add(g);
            target.SelectedItem = (object)original.FindGroup(groupId) ?? target.Items[0];
            target.Enabled = groupId == null;
            layout.Controls.Add(Ui.Bar(Ui.Label("添加到"), target,
                Ui.Button("全选", () => SelectRows(true)), Ui.Button("清空选择", () => SelectRows(false)),
                Ui.Button("手填命令…", Manual)), 0, 1);
            grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "pick", HeaderText = "选用", FillWeight = 33 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "command", HeaderText = "CAD 命令", ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "alias", HeaderText = "按钮名称（可选）" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "state", HeaderText = "登记状态", ReadOnly = true, FillWeight = 130 });
            foreach (var col in grid.Columns.Cast<DataGridViewColumn>()) col.SortMode = DataGridViewColumnSortMode.NotSortable;
            foreach (var name in names) grid.Rows.Add(true, name, "", "");
            layout.Controls.Add(grid, 0, 2);
            layout.Controls.Add(status, 0, 3);
            confirm = Ui.Button("保存", Commit);
            var cancel = Ui.Button("取消", () => Close());
            cancel.DialogResult = DialogResult.Cancel;
            layout.Controls.Add(Ui.Bar(confirm, cancel), 0, 4);
            Controls.Add(layout);
            AcceptButton = confirm;
            CancelButton = cancel;
            target.SelectedIndexChanged += (s, e) => UpdateRows(true);
            grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.CellValueChanged += (s, e) => { if (e.ColumnIndex == 0) UpdateSummary(); };
            UpdateRows(true);
            Shown += (s, e) => { if (confirm.Enabled) confirm.Focus(); };
        }

        private void Manual()
        {
            var name = Ui.Ask(this, "手填命令", "输入在 CAD 中运行的命令名");
            if (name == null) return;
            if (!Library.IsCommandName(name)) { status.Text = "请输入一个有效的 CAD 命令名。"; return; }
            var row = Rows().FirstOrDefault(r => string.Equals(NameOf(r), name, StringComparison.OrdinalIgnoreCase));
            if (row == null)
            {
                row = grid.Rows[grid.Rows.Add(true, name, "", "")];
                UpdateRows(false);
            }
            grid.CurrentCell = row.Cells["command"];
        }

        private IEnumerable<DataGridViewRow> Rows() => grid.Rows.Cast<DataGridViewRow>();
        private static string NameOf(DataGridViewRow row) => (string)row.Cells["command"].Value;
        private IEnumerable<DataGridViewRow> SelectedRows() => Rows().Where(r => !r.Cells["pick"].ReadOnly && Equals(r.Cells["pick"].Value, true));

        private void UpdateRows(bool resetSelection)
        {
            foreach (var row in Rows())
            {
                var state = original.Inspect(NameOf(row), path, Group);
                bool available = state == ImportState.New || (state == ImportState.InLibrary && Group != null);
                var pick = row.Cells["pick"];
                pick.ReadOnly = !available;
                row.Cells["alias"].ReadOnly = !available || Group == null;
                if (!available || resetSelection) pick.Value = available;
                row.Cells["state"].Value = state == ImportState.New ? "新命令" :
                    state == ImportState.InGroup ? "本组已有" : state == ImportState.InLibrary ? "已入库" : "同名 · 其他来源";
                if (state == ImportState.OtherSource)
                    row.Cells["state"].ToolTipText = original.FindCommand(NameOf(row)).File ?? "已有 CAD 命令";
                row.DefaultCellStyle.ForeColor = available ? SystemColors.ControlText : SystemColors.GrayText;
            }
            UpdateSummary();
        }

        private void SelectRows(bool value)
        {
            foreach (var row in Rows().Where(r => !r.Cells["pick"].ReadOnly)) row.Cells["pick"].Value = value;
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            int count = SelectedRows().Count();
            confirm.Enabled = count > 0;
            confirm.Text = Group == null ? "登记到命令库" : "加入「" + Group.Name + "」";
            status.Text = grid.Rows.Count == 0 ? "没有识别到显式命令，可用「手填命令」补充。" :
                "已选 " + count + " 条命令" + (layoutEdited ? "，确认时一并保存当前布局修改。" : "。");
        }

        private void Commit()
        {
            grid.EndEdit();
            try
            {
                var next = LibraryStore.Copy(original);
                var group = next.FindGroup(Group?.Id);
                foreach (var row in SelectedRows())
                    next.Add(NameOf(row), path, group, row.Cells["alias"].Value as string);
                LibraryStore.Save(next);
                Saved = next;
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { status.Text = "保存失败，可重试。" + ex.Message; }
        }
    }
}
