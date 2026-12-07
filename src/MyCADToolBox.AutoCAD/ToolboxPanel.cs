using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using MyCADToolBox.Core;
using Acad = Autodesk.AutoCAD.ApplicationServices.Core.Application;
using AcadUi = Autodesk.AutoCAD.ApplicationServices.Application;

namespace MyCADToolBox.AutoCAD
{
    internal sealed class ToolboxPanel : UserControl
    {
        private readonly DrawingCommands runtime;
        private readonly Panel scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Label status = new Label { Dock = DockStyle.Bottom, Height = 43, AutoEllipsis = true, Padding = new Padding(5, 2, 5, 2) };
        private readonly ToolTip tips = new ToolTip();
        private DateTime nextCheck;
        private DateTime? lastWrite;
        private long lastLength;
        private Process manager;

        internal ToolboxPanel(DrawingCommands runtime)
        {
            this.runtime = runtime;
            Dock = DockStyle.Fill;
            Font = SystemFonts.MessageBoxFont;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, WrapContents = false };
            bar.Controls.Add(Button("维护", () => OpenManager(false, null)));
            bar.Controls.Add(Button("导入 LSP", () => OpenManager(true, null)));
            Controls.Add(scroll);
            Controls.Add(status);
            Controls.Add(bar);
            runtime.Status += SetStatus;
        }

        internal void RefreshIfChanged()
        {
            if (DateTime.UtcNow < nextCheck) return;
            nextCheck = DateTime.UtcNow.AddMilliseconds(600);
            try
            {
                var doc = Acad.DocumentManager.MdiActiveDocument;
                if (doc != null && !doc.Editor.IsQuiescent) return;
                var file = new FileInfo(LibraryStore.FileName);
                DateTime stamp = file.Exists ? file.LastWriteTimeUtc : DateTime.MinValue;
                long length = file.Exists ? file.Length : 0;
                if (lastWrite == stamp && lastLength == length) return;
                var library = LibraryStore.Read();
                Render(library);
                lastWrite = stamp;
                lastLength = length;
                SetStatus(library.Groups.Count == 0 ? "可在「维护」中新建分组。" : "");
            }
            catch (Exception ex) { SetStatus("读取命令库失败。" + ex.Message); }
        }

        private void Render(Library library)
        {
            int offset = -scroll.AutoScrollPosition.Y;
            scroll.SuspendLayout();
            try
            {
                tips.RemoveAll();
                while (scroll.Controls.Count > 0) scroll.Controls[0].Dispose();
                var rows = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(4) };
                rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                scroll.Controls.Add(rows);
                foreach (var group in library.Groups)
                {
                    var header = new Panel { Dock = DockStyle.Fill, Height = 34 };
                    var title = new Label { Text = group.Name, AutoEllipsis = true, Dock = DockStyle.Fill,
                        TextAlign = ContentAlignment.MiddleLeft };
                    var add = Button("＋", () => OpenManager(true, group.Id));
                    add.AccessibleName = "从 LSP 添加命令到" + group.Name;
                    add.Dock = DockStyle.Right;
                    header.Controls.Add(title);
                    header.Controls.Add(add);
                    tips.SetToolTip(add, add.AccessibleName);
                    rows.Controls.Add(header);
                    foreach (var placement in group.Buttons)
                    {
                        var command = library.FindCommand(placement.Command);
                        var button = Button(placement.DisplayName, () => Execute(command));
                        button.AutoSize = false;
                        button.Height = 32;
                        button.Dock = DockStyle.Fill;
                        button.AutoEllipsis = true;
                        button.TextAlign = ContentAlignment.MiddleLeft;
                        tips.SetToolTip(button, command.Name + (command.File == null ? "" : Environment.NewLine + command.File));
                        rows.Controls.Add(button);
                    }
                }
            }
            finally { scroll.ResumeLayout(true); scroll.AutoScrollPosition = new Point(0, offset); }
        }

        private static Button Button(string text, Action action)
        {
            var button = new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                UseVisualStyleBackColor = true, Padding = new Padding(4, 1, 4, 1) };
            button.Click += (s, e) => action();
            return button;
        }

        private void OpenManager(bool import, string group)
        {
            try
            {
                if (manager != null && !manager.HasExited)
                {
                    SetStatus("管理窗口已打开，请先完成该窗口中的操作。");
                    return;
                }
                manager?.Dispose();
                string folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string exe = Path.Combine(folder, "MyCADToolBox.Manager.exe");
                if (!File.Exists(exe)) { SetStatus("找不到管理器，请将完整试用包解压到同一目录。"); return; }
                string args = import ? "--import" : "";
                if (group != null) args += " --group " + group;
                manager = Process.Start(new ProcessStartInfo(exe, args) { WorkingDirectory = folder, UseShellExecute = false });
            }
            catch (Exception ex) { SetStatus("打开管理器失败。" + ex.Message); }
        }

        private void Execute(ToolCommand command)
        {
            try
            {
                var doc = Acad.DocumentManager.MdiActiveDocument;
                string problem = runtime.Check(doc);
                if (problem != null) { SetStatus(problem); return; }
                if (command.File != null && !runtime.IsLoaded(doc, command.File))
                {
                    using (var confirm = new Form { Text = "首次在当前图纸运行", StartPosition = FormStartPosition.CenterParent,
                        Font = SystemFonts.MessageBoxFont, ClientSize = new Size(490, 155), FormBorderStyle = FormBorderStyle.FixedDialog,
                        MaximizeBox = false, MinimizeBox = false })
                    {
                        var message = new Label { Dock = DockStyle.Fill, Padding = new Padding(12), AutoEllipsis = true,
                            Text = "在当前图纸中加载此文件，并运行 " + command.Name + "？" + Environment.NewLine + Environment.NewLine + command.File };
                        var run = Button("加载并运行", () => confirm.DialogResult = DialogResult.OK);
                        var cancel = Button("取消", () => confirm.DialogResult = DialogResult.Cancel);
                        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 41, FlowDirection = FlowDirection.RightToLeft };
                        actions.Controls.Add(cancel);
                        actions.Controls.Add(run);
                        confirm.Controls.Add(message);
                        confirm.Controls.Add(actions);
                        confirm.AcceptButton = run;
                        confirm.CancelButton = cancel;
                        if (AcadUi.ShowModalDialog(confirm) != DialogResult.OK) return;
                    }
                }
                runtime.Run(doc, command);
            }
            catch (Exception ex) { SetStatus("运行请求失败。" + ex.Message); }
        }

        private void SetStatus(string message) { status.Text = message; tips.SetToolTip(status, message); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                runtime.Status -= SetStatus;
                manager?.Dispose();
                tips.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
