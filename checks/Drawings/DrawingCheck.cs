using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using MyCADToolBox.Core;
using Acad = Autodesk.AutoCAD.ApplicationServices.Core.Application;

[assembly: CommandClass(typeof(MyCADToolBox.Checks.DrawingCheck))]

namespace MyCADToolBox.Checks
{
    // Optional desktop check. Runs the same entry that the palette calls after user confirmation.
    public sealed class DrawingCheck
    {
        private Document a, b;
        private ToolCommand first, second;
        private object runtime;
        private MethodInfo run;
        private int step;
        private DateTime started;
        private bool checking;

        [CommandMethod("MCTBCHECKDRAWINGS", CommandFlags.Session)]
        public void Start()
        {
            var docs = Acad.DocumentManager;
            a = docs.MdiActiveDocument;
            string folder = Environment.GetEnvironmentVariable("MYCADTOOLBOX_CHECK_DIR");
            try
            {
                if (string.IsNullOrEmpty(folder) || !Same(a.Name, Path.Combine(folder, "A.dwg"))
                    || !Same(LibraryStore.FileName, Path.Combine(folder, "toolbox.json")))
                    throw new InvalidOperationException("请按验收说明使用临时 A.dwg 和临时配置。");
                var library = LibraryStore.Read();
                var buttons = library.FindGroup("favorites")?.Buttons;
                if (buttons?.Count != 2) throw new InvalidOperationException("请先在常用组导入两个样例按钮。");
                first = library.FindCommand(buttons[0].Command);
                second = library.FindCommand(buttons[1].Command);
                if (first.Name != "MCTBMARKA" || second.Name != "MCTBMARKB" ||
                    !Same(first.File, Path.Combine(folder, "TwoMarks.lsp")) || !Same(second.File, first.File))
                    throw new InvalidOperationException("临时配置必须引用指定的双命令样例。");
                var plugin = AppDomain.CurrentDomain.GetAssemblies().Single(x => x.GetName().Name == "MyCADToolBox.AutoCAD");
                runtime = plugin.GetType("MyCADToolBox.AutoCAD.Plugin").GetProperty("Runtime",
                    BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null);
                run = runtime.GetType().GetMethod("Run", BindingFlags.NonPublic | BindingFlags.Instance);
                b = docs.Open(Path.Combine(folder, "B.dwg"), false);
                docs.MdiActiveDocument = a;
                if (Count(a, "A-1") + Count(a, "B-1") + Count(b, "A-1") + Count(b, "B-1") != 0)
                    throw new InvalidOperationException("请使用两张未运行过样例的图纸。");
                started = DateTime.UtcNow;
                step = 0;
                Acad.Idle += Check;
            }
            catch (System.Exception ex) { Report("FAIL " + ex.Message); }
        }

        private static bool Same(string left, string right) => left != null && right != null &&
            string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);

        private void Check(object sender, EventArgs e)
        {
            if (checking) return;
            checking = true;
            try
            {
                if (DateTime.UtcNow - started > TimeSpan.FromSeconds(30)) throw new TimeoutException("当前步骤 " + step);
                var docs = Acad.DocumentManager;
                var current = docs.MdiActiveDocument;
                if (current == null || !current.Editor.IsQuiescent || Convert.ToInt32(Acad.GetSystemVariable("CMDACTIVE")) != 0) return;
                if (step == 0 && current == a)
                {
                    step++;
                    run.Invoke(runtime, new object[] { a, second });
                }
                else if (step == 1 && Count(a, "B-1") == 1)
                {
                    if (Count(a, "A-1") != 0 || Count(a, "B-2") != 0 || Count(b, "B-1") != 0)
                        throw new InvalidOperationException("首次运行生成了额外标记。");
                    step++;
                    run.Invoke(runtime, new object[] { a, first });
                }
                else if (step == 2 && Count(a, "A-1") == 1)
                {
                    step++;
                    docs.MdiActiveDocument = b;
                }
                else if (step == 3 && current == b)
                {
                    step++;
                    run.Invoke(runtime, new object[] { b, second });
                    if (runtime.GetType().GetField("pending", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(runtime) == null)
                        throw new InvalidOperationException("B 的加载未排队，无法验证切图取消。");
                    docs.MdiActiveDocument = a;
                    docs.MdiActiveDocument = b;
                    started = DateTime.UtcNow;
                }
                else if (step == 4 && DateTime.UtcNow - started > TimeSpan.FromSeconds(2))
                {
                    if (Count(a, "B-1") != 1 || Count(a, "B-2") != 0 || Count(b, "B-1") != 0)
                        throw new InvalidOperationException("切图后检测到额外标记。");
                    Report("PASS A 各有一个 A-1、B-1，B 在切图后保持零标记。");
                }
            }
            catch (System.Exception ex) { Report("FAIL " + ex.GetBaseException().Message); }
            finally { checking = false; }
        }

        private void Report(string result)
        {
            Acad.Idle -= Check;
            Acad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\nMyCADToolBox " + result + "\n");
        }

        private static int Count(Document doc, string text)
        {
            using (var tr = doc.Database.TransactionManager.StartOpenCloseTransaction())
            {
                var table = (BlockTable)tr.GetObject(doc.Database.BlockTableId, OpenMode.ForRead);
                var space = (BlockTableRecord)tr.GetObject(table[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                return space.Cast<ObjectId>().Count(id => id.ObjectClass.DxfName == "TEXT"
                    && ((DBText)tr.GetObject(id, OpenMode.ForRead)).TextString == text);
            }
        }
    }
}
