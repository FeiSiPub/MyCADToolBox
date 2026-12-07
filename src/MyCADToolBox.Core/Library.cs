using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;

namespace MyCADToolBox.Core
{
    [DataContract]
    public sealed class Library
    {
        [DataMember(IsRequired = true)] public int Version { get; private set; } = 1;
        [DataMember(IsRequired = true)] public List<ToolCommand> Commands { get; private set; } = new List<ToolCommand>();
        [DataMember(IsRequired = true)] public List<ToolGroup> Groups { get; private set; } = new List<ToolGroup>();

        public static Library New()
        {
            var library = new Library();
            library.Groups.Add(new ToolGroup { Id = "favorites", Name = "常用" });
            return library;
        }

        public ToolGroup FindGroup(string id) => Groups.FirstOrDefault(g => g.Id == id);
        public ToolCommand FindCommand(string name) => Commands.FirstOrDefault(c =>
            string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

        public static bool IsCommandName(string name) => !string.IsNullOrEmpty(name)
            && name.Any(char.IsLetterOrDigit)
            && name.All(c => char.IsLetterOrDigit(c) || "_-+.:".Contains(c));

        public static string NormalizeLispPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.GetExtension(path).Equals(".lsp", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("请选择一个 .lsp 文件。");
            return Path.GetFullPath(path);
        }

        public ImportState Inspect(string name, string path, ToolGroup group)
        {
            var existing = FindCommand(name);
            if (existing == null) return ImportState.New;
            if (!string.Equals(existing.File, path, StringComparison.OrdinalIgnoreCase)) return ImportState.OtherSource;
            if (group?.Buttons.Any(b => string.Equals(b.Command, name, StringComparison.OrdinalIgnoreCase)) == true)
                return ImportState.InGroup;
            return ImportState.InLibrary;
        }

        // A command's registered CAD name is stable. Each placement owns its caption and order.
        public bool Add(string name, string path, ToolGroup group, string caption = null)
        {
            name = name?.Trim();
            if (!IsCommandName(name)) throw new ArgumentException("请输入单个 CAD 命令名。");
            if (path != null) path = NormalizeLispPath(path);
            var state = Inspect(name, path, group);
            if (state == ImportState.OtherSource || state == ImportState.InGroup) return false;
            if (state == ImportState.New) Commands.Add(new ToolCommand { Name = name, File = path });
            if (group != null) group.Buttons.Add(new ToolButton
            {
                Command = FindCommand(name).Name,
                Caption = string.IsNullOrWhiteSpace(caption) ? null : caption.Trim()
            });
            return state == ImportState.New || group != null;
        }

        internal void Validate()
        {
            if (Version != 1 || Groups == null || Commands == null)
                throw new InvalidDataException("工具箱配置版本或内容无法识别。");
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var command in Commands)
            {
                if (command == null || !IsCommandName(command.Name) || !names.Add(command.Name))
                    throw new InvalidDataException("配置中存在无效或重复的命令名。");
                if (command.File != null && (!Path.IsPathRooted(command.File)
                    || !string.Equals(Path.GetExtension(command.File), ".lsp", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("命令的 LSP 路径无效：" + command.Name);
            }
            var ids = new HashSet<string>();
            foreach (var group in Groups)
            {
                if (group == null || string.IsNullOrWhiteSpace(group.Name) || string.IsNullOrEmpty(group.Id)
                    || !group.Id.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_') || !ids.Add(group.Id))
                    throw new InvalidDataException("配置中存在无效的分组。");
                var placed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (group.Buttons == null || group.Buttons.Any(b => b == null || !names.Contains(b.Command) || !placed.Add(b.Command)))
                    throw new InvalidDataException("分组中的命令引用无效或重复：" + group.Name);
            }
        }
    }

    public enum ImportState { New, InLibrary, InGroup, OtherSource }

    [DataContract]
    public sealed class ToolCommand
    {
        [DataMember(IsRequired = true)] public string Name { get; set; }
        [DataMember(EmitDefaultValue = false)] public string File { get; set; }
        public override string ToString() => Name;
    }

    [DataContract]
    public sealed class ToolGroup
    {
        [DataMember(IsRequired = true)] public string Id { get; set; } = Guid.NewGuid().ToString("N");
        [DataMember(IsRequired = true)] public string Name { get; set; }
        [DataMember(IsRequired = true)] public List<ToolButton> Buttons { get; private set; } = new List<ToolButton>();
        public override string ToString() => Name;
    }

    [DataContract]
    public sealed class ToolButton
    {
        [DataMember(IsRequired = true)] public string Command { get; set; }
        [DataMember(EmitDefaultValue = false)] public string Caption { get; set; }
        public string DisplayName => string.IsNullOrWhiteSpace(Caption) ? Command : Caption;
        public override string ToString() => DisplayName;
    }
}
