using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace MyCADToolBox.Core
{
    public static class LibraryStore
    {
        public static string FileName => Environment.GetEnvironmentVariable("MYCADTOOLBOX_CONFIG")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MyCADToolBox", "toolbox.json");

        public static Library Read()
        {
            try
            {
                using (var stream = new FileStream(FileName, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                {
                    var library = (Library)new DataContractJsonSerializer(typeof(Library)).ReadObject(stream);
                    if (library == null) throw new InvalidDataException("配置文件为空。");
                    library.Validate();
                    return library;
                }
            }
            catch (FileNotFoundException) { return Library.New(); }
            catch (DirectoryNotFoundException) { return Library.New(); }
        }

        public static Library Copy(Library value)
        {
            var serializer = new DataContractJsonSerializer(typeof(Library));
            using (var stream = new MemoryStream())
            {
                serializer.WriteObject(stream, value);
                stream.Position = 0;
                return (Library)serializer.ReadObject(stream);
            }
        }

        public static void Save(Library library)
        {
            library.Validate();
            string file = Path.GetFullPath(FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temporary = file + ".tmp";
            try
            {
                using (var stream = File.Create(temporary))
                    new DataContractJsonSerializer(typeof(Library)).WriteObject(stream, library);
                if (File.Exists(file)) File.Replace(temporary, file, null);
                else File.Move(temporary, file);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
