using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using MyCADToolBox.Core;
using Acad = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace MyCADToolBox.AutoCAD
{
    internal sealed class DrawingCommands : IDisposable
    {
        private enum Stage { LoadQueued, Loading, Received, WaitForIdle, RunQueued }
        private sealed class Request
        {
            internal readonly string Id = Guid.NewGuid().ToString("N");
            internal Document Drawing;
            internal ToolCommand Command;
            internal HashSet<string> Names;
            internal Stage Stage;
            internal DateTime QueuedAt;
        }

        private readonly Dictionary<Document, Dictionary<string, HashSet<string>>> loaded = new Dictionary<Document, Dictionary<string, HashSet<string>>>();
        private Request pending;
        private const int LispActive = 32;
        internal event Action<string> Status;

        internal DrawingCommands()
        {
            Acad.DocumentManager.DocumentToBeDeactivated += OnDeactivate;
            Acad.DocumentManager.DocumentToBeDestroyed += OnDestroy;
        }

        internal bool IsLoaded(Document doc, string file) =>
            doc != null && loaded.TryGetValue(doc, out var paths) && paths.ContainsKey(file);

        private static int ActiveFlags() => Convert.ToInt32(Acad.GetSystemVariable("CMDACTIVE"));
        private static bool Current(Document doc) => doc != null && ReferenceEquals(Acad.DocumentManager.MdiActiveDocument, doc);

        internal string Check(Document doc)
        {
            if (!Current(doc)) return "请先激活要运行命令的图纸。";
            if (pending != null) return "正在处理上一次点击，请稍候。";
            if (ActiveFlags() != 0) return "请先完成当前 CAD 操作。";
            return null;
        }

        internal void Run(Document doc, ToolCommand command)
        {
            string problem = Check(doc);
            if (problem != null) { Tell(problem); return; }
            doc.Window?.Focus();
            problem = Check(doc);
            if (problem != null) { Tell(problem); return; }
            if (command.File == null)
            {
                doc.SendStringToExecute(command.Name + "\n", false, false, true);
                Tell("已发送 " + command.Name);
                return;
            }

            bool needsLoad = !IsLoaded(doc, command.File);
            if (needsLoad && !File.Exists(command.File)) { Tell("找不到 LSP 文件：" + command.File); return; }
            var job = new Request { Drawing = doc, Command = command, Stage = needsLoad ? Stage.LoadQueued : Stage.RunQueued };
            pending = job;
            doc.LispWillStart += OnLispStart;
            doc.LispEnded += OnLispEnd;
            doc.LispCancelled += OnCancel;
            doc.CommandWillStart += OnCommand;
            Acad.Idle += OnIdle;
            Queue(job);
        }

        private void Queue(Request job)
        {
            try
            {
                job.QueuedAt = DateTime.UtcNow;
                string input = job.Stage == Stage.LoadQueued ? LispBridge.LoadExpression(job.Id) : LispBridge.RunExpression(job.Id);
                job.Drawing.SendStringToExecute(input + "\n", false, false, false);
                Tell(job.Stage == Stage.LoadQueued ? "正在加载 " + Path.GetFileName(job.Command.File) : "准备运行 " + job.Command.Name);
            }
            catch (Exception ex) { Finish("发送失败。" + ex.Message); }
        }

        // Called by the expression when CAD actually consumes the queued input.
        internal string Take(string ticket)
        {
            var job = pending;
            if (job == null || ticket != job.Id) return null;
            if (!Current(job.Drawing) || (ActiveFlags() & ~LispActive) != 0)
            {
                Finish("图纸或当前操作已变化，请重新点击。");
                return null;
            }
            if (job.Stage == Stage.LoadQueued)
            {
                try
                {
                    job.Names = new HashSet<string>(LispCommands.Read(job.Command.File), StringComparer.OrdinalIgnoreCase)
                    {
                        job.Command.Name
                    };
                    if (loaded.TryGetValue(job.Drawing, out var otherFiles))
                    {
                        foreach (var file in otherFiles)
                        {
                            string overlap = file.Value.FirstOrDefault(job.Names.Contains);
                            if (overlap == null) continue;
                            Finish("命令 " + overlap + " 已由当前图纸中的 " + Path.GetFileName(file.Key) + " 加载。");
                            return null;
                        }
                    }
                    job.Stage = Stage.Loading;
                    return job.Command.File;
                }
                catch (Exception ex) { Finish("无法读取 LSP。" + ex.Message); return null; }
            }
            if (job.Stage != Stage.RunQueued) return null;
            string name = job.Command.Name;
            Finish("已向当前图纸发送 " + name);
            return name;
        }

        internal void Receipt(string ticket, bool success, string error)
        {
            var job = pending;
            if (job?.Id != ticket || job.Stage != Stage.Loading || !Current(job.Drawing)) return;
            if (!success) { Finish("LSP 加载失败，可重试。" + error); return; }
            if (!loaded.TryGetValue(job.Drawing, out var files))
                loaded[job.Drawing] = files = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            files.Add(job.Command.File, job.Names);
            job.Stage = Stage.Received;
        }

        private void OnLispEnd(object sender, EventArgs e)
        {
            if (pending?.Stage == Stage.Received) pending.Stage = Stage.WaitForIdle;
            else if (pending?.Stage == Stage.Loading) Finish("未收到加载回执，请检查 CAD 命令行并重试。");
        }

        private void OnIdle(object sender, EventArgs e)
        {
            var job = pending;
            if (job == null) return;
            try
            {
                if (!Current(job.Drawing)) { Finish("图纸已切换，本次运行已取消。"); return; }
                if (job.Stage == Stage.WaitForIdle)
                {
                    int flags = ActiveFlags();
                    if ((flags & ~LispActive) != 0) { Finish("已开始其他 CAD 操作，本次运行已取消。"); return; }
                    if (flags != 0 || !job.Drawing.Editor.IsQuiescent) return;
                    job.Stage = Stage.RunQueued;
                    Queue(job);
                }
                else if ((job.Stage == Stage.LoadQueued || job.Stage == Stage.RunQueued)
                    && DateTime.UtcNow - job.QueuedAt > TimeSpan.FromSeconds(30))
                    Finish("CAD 未接收请求，请检查命令行并重试。");
            }
            catch (Exception ex) { Finish(ex.Message); }
        }

        private void OnLispStart(object sender, LispWillStartEventArgs e)
        {
            var job = pending;
            if (job != null && job.Stage != Stage.Loading && job.Stage != Stage.Received &&
                (e.FirstLine ?? "").IndexOf(job.Id, StringComparison.OrdinalIgnoreCase) < 0)
                Finish("已开始其他 LISP 操作，本次运行已取消。");
        }
        private void OnCommand(object sender, CommandEventArgs e)
        {
            if (pending != null && pending.Stage != Stage.Loading) Finish("已开始其他 CAD 操作，本次运行已取消。");
        }
        private void OnCancel(object sender, EventArgs e) => Finish("LSP 操作已取消，可重试。");
        private void OnDeactivate(object sender, DocumentCollectionEventArgs e)
        {
            if (pending != null && ReferenceEquals(pending.Drawing, e.Document)) Finish("原图纸已切换，本次运行已取消。");
        }
        private void OnDestroy(object sender, DocumentCollectionEventArgs e)
        {
            OnDeactivate(sender, e);
            loaded.Remove(e.Document);
        }

        private void Tell(string message) => Status?.Invoke(message);
        private void Finish(string message)
        {
            if (pending != null)
            {
                Document doc = pending.Drawing;
                pending = null;
                Acad.Idle -= OnIdle;
                doc.LispWillStart -= OnLispStart;
                doc.LispEnded -= OnLispEnd;
                doc.LispCancelled -= OnCancel;
                doc.CommandWillStart -= OnCommand;
            }
            if (message != null) Tell(message);
        }

        public void Dispose()
        {
            Finish(null);
            Acad.DocumentManager.DocumentToBeDeactivated -= OnDeactivate;
            Acad.DocumentManager.DocumentToBeDestroyed -= OnDestroy;
            loaded.Clear();
        }
    }
}
