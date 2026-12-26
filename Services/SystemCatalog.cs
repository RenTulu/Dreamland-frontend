using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Storage;

namespace Dreamlands.Services
{
    public sealed class SystemDef
    {
        public string Id { get; set; }
        public string Folder { get; set; }
        public List<string> Aliases { get; set; } = new List<string>();
        public string Name { get; set; }
        public string FullName { get; set; }
        public string Manufacturer { get; set; }
        public string Year { get; set; }
        public string Hardware { get; set; }
        public List<string> Extensions { get; set; } = new List<string>();
        public string Libretro { get; set; }
        public bool AlwaysShow { get; set; }

        public bool MatchesFolder(string folderName)
        {
            if (string.IsNullOrEmpty(folderName)) return false;
            if (string.Equals(folderName, Folder, StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(folderName, Id, StringComparison.OrdinalIgnoreCase)) return true;
            return Aliases.Any(a => string.Equals(a, folderName, StringComparison.OrdinalIgnoreCase));
        }

        public bool AcceptsExtension(string ext)
        {
            if (string.IsNullOrEmpty(ext)) return false;
            return Extensions.Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase));
        }
    }

    public static class SystemCatalog
    {
        static List<SystemDef> systems = new List<SystemDef>();
        static Dictionary<string, List<SystemDef>> byExt = new Dictionary<string, List<SystemDef>>(StringComparer.OrdinalIgnoreCase);

        public static IReadOnlyList<SystemDef> All => systems;

        public static async Task LoadAsync()
        {
            if (systems.Count > 0) return;
            var file = await StorageFile.GetFileFromApplicationUriAsync(new Uri("ms-appx:///Config/systems.json"));
            var json = JsonObject.Parse(await FileIO.ReadTextAsync(file));
            var list = new List<SystemDef>();
            foreach (var item in json.GetNamedArray("systems"))
            {
                var o = item.GetObject();
                var def = new SystemDef
                {
                    Id = Str(o, "id"),
                    Folder = Str(o, "folder"),
                    Name = Str(o, "name"),
                    FullName = Str(o, "fullName"),
                    Manufacturer = Str(o, "manufacturer"),
                    Year = Str(o, "year"),
                    Hardware = Str(o, "hardware"),
                    Libretro = Str(o, "libretro"),
                    AlwaysShow = o.ContainsKey("alwaysShow") && o.GetNamedBoolean("alwaysShow")
                };
                if (o.ContainsKey("aliases"))
                    foreach (var a in o.GetNamedArray("aliases")) def.Aliases.Add(a.GetString());
                if (o.ContainsKey("extensions"))
                    foreach (var e in o.GetNamedArray("extensions")) def.Extensions.Add(e.GetString());
                list.Add(def);
            }
            systems = list;
            byExt = new Dictionary<string, List<SystemDef>>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in systems)
            {
                foreach (var ext in s.Extensions)
                {
                    if (!byExt.TryGetValue(ext, out var bucket))
                    {
                        bucket = new List<SystemDef>();
                        byExt[ext] = bucket;
                    }
                    bucket.Add(s);
                }
            }
        }

        public static SystemDef FindByFolder(string folderName) =>
            systems.FirstOrDefault(s => s.MatchesFolder(folderName));

        public static SystemDef FindByLibretro(string libretro) =>
            systems.FirstOrDefault(s => string.Equals(s.Libretro, libretro, StringComparison.OrdinalIgnoreCase));

        public static SystemDef FindById(string id) =>
            systems.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));

        // Unique extensions can identify a system even in a mixed ROM folder.
        // Shared extensions such as .iso or .zip need a matching folder name.
        public static SystemDef FindByUniqueExtension(string ext)
        {
            if (string.IsNullOrEmpty(ext) || !byExt.TryGetValue(ext, out var bucket)) return null;
            return bucket.Count == 1 ? bucket[0] : null;
        }

        public static IEnumerable<string> AllExtensions => byExt.Keys;

        static string Str(JsonObject o, string key) =>
            o.ContainsKey(key) && o.GetNamedValue(key).ValueType == JsonValueType.String ? o.GetNamedString(key) : "";
    }
}
