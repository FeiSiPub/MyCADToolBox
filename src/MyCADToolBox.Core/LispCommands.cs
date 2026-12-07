using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MyCADToolBox.Core
{
    public static class LispCommands
    {
        public static List<string> Read(string file)
        {
            var data = File.ReadAllBytes(file);
            try
            {
                using (var stream = new MemoryStream(data))
                using (var reader = new StreamReader(stream, new UTF8Encoding(false, true), true))
                    return Parse(reader.ReadToEnd());
            }
            catch (DecoderFallbackException)
            {
                return Parse(Encoding.GetEncoding(936).GetString(data));
            }
        }

        // Track the head of each list. Quoted data and function bodies used as strings never become buttons.
        private sealed class ListFrame
        {
            internal bool Data;
            internal bool DeclaresCommand;
            internal int Position;
        }

        private static List<string> Parse(string text)
        {
            var names = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var frames = new Stack<ListFrame>();
            frames.Push(new ListFrame());
            bool quoted = false;
            for (int i = 0; i < text.Length;)
            {
                char c = text[i++];
                if (char.IsWhiteSpace(c)) continue;
                if (c == ';')
                {
                    if (i < text.Length && text[i] == '|')
                    {
                        int end = text.IndexOf("|;", i + 1, StringComparison.Ordinal);
                        i = end < 0 ? text.Length : end + 2;
                    }
                    else while (i < text.Length && text[i] != '\r' && text[i] != '\n') i++;
                    continue;
                }
                if (c == '\'' || c == '\x60') { quoted = true; continue; }
                if (c == ')')
                {
                    if (frames.Count > 1) frames.Pop();
                    quoted = false;
                    continue;
                }
                var frame = frames.Peek();
                int position = frame.Position++;
                bool data = frame.Data || quoted;
                quoted = false;
                if (c == '(') { frames.Push(new ListFrame { Data = data }); continue; }
                if (c == '"')
                {
                    while (i < text.Length)
                    {
                        char value = text[i++];
                        if (value == '\\' && i < text.Length) i++;
                        else if (value == '"') break;
                    }
                    continue;
                }
                int start = i - 1;
                while (i < text.Length && !char.IsWhiteSpace(text[i]) && "();\"'\x60".IndexOf(text[i]) < 0) i++;
                if (data) continue;
                string atom = text.Substring(start, i - start);
                if (position == 0)
                {
                    frame.Data = atom.Equals("quote", StringComparison.OrdinalIgnoreCase);
                    frame.DeclaresCommand = atom.Equals("defun", StringComparison.OrdinalIgnoreCase)
                        || atom.Equals("defun-q", StringComparison.OrdinalIgnoreCase);
                }
                else if (position == 1 && frame.DeclaresCommand && atom.StartsWith("c:", StringComparison.OrdinalIgnoreCase))
                {
                    string name = atom.Substring(2);
                    if (Library.IsCommandName(name) && seen.Add(name)) names.Add(name);
                }
            }
            return names;
        }
    }
}
