using System;
using System.Drawing;
using System.Windows.Forms;

namespace MyCADToolBox.Manager
{
    internal static class Ui
    {
        internal static OpenFileDialog LispPicker() => new OpenFileDialog
        {
            Filter = "AutoLISP 文件 (*.lsp)|*.lsp",
            Title = "选择要登记的 LSP",
            Multiselect = false, CheckFileExists = true, RestoreDirectory = true
        };

        internal static Button Button(string caption, Action action)
        {
            var button = new Button { Text = caption, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(5, 3, 5, 3), UseVisualStyleBackColor = true, Margin = new Padding(3) };
            button.Click += (s, e) => action();
            return button;
        }

        internal static FlowLayoutPanel Bar(params Control[] controls)
        {
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            panel.Controls.AddRange(controls);
            return panel;
        }

        internal static Label Label(string text) => new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left,
            Margin = new Padding(4, 9, 8, 6) };

        internal static string Ask(Form owner, string title, string label, string initial = "")
        {
            using (var dialog = new Form { Text = title, StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false,
                AutoScaleMode = AutoScaleMode.Font, Font = owner.Font, ClientSize = new Size(410, 125) })
            {
                var input = new TextBox { Text = initial, Left = 14, Top = 38, Width = 380 };
                var ok = new Button { Text = "确定", Left = 230, Top = 82, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "取消", Left = 318, Top = 82, DialogResult = DialogResult.Cancel };
                dialog.Controls.AddRange(new Control[] { new Label { Text = label, AutoSize = true, Left = 14, Top = 12 },
                    input, ok, cancel });
                dialog.AcceptButton = ok;
                dialog.CancelButton = cancel;
                dialog.Shown += (s, e) => { input.Focus(); input.SelectAll(); };
                return dialog.ShowDialog(owner) == DialogResult.OK ? input.Text.Trim() : null;
            }
        }
    }
}
