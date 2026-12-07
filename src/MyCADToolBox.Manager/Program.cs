using System;
using System.Linq;
using System.Windows.Forms;
using MyCADToolBox.Core;

namespace MyCADToolBox.Manager
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                var library = LibraryStore.Read();
                int groupOption = Array.IndexOf(args, "--group");
                string group = groupOption >= 0 && groupOption + 1 < args.Length ? args[groupOption + 1] : null;
                if (group != null && library.FindGroup(group) == null)
                    throw new InvalidOperationException("原分组已不存在。请回到面板重新选择分组。");
                if (args.Contains("--import"))
                {
                    // The contextual shortcut owns only the picker and one confirmation window.
                    using (var picker = Ui.LispPicker())
                    {
                        if (picker.ShowDialog() != DialogResult.OK) return;
                        using (var review = new ImportForm(library, group, picker.FileName))
                            review.ShowDialog();
                    }
                }
                else Application.Run(new ManagerForm(library));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "我的工具箱", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
