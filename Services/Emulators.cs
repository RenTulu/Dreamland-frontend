using System.Collections.Generic;
using System.Linq;
using Windows.Storage;

namespace Dreamlands.Services
{
    // Remembers which emulator app (Package Family Name) handles each system.
    public static class Emulators
    {
        const string Key = "emulators";

        static Dictionary<string, string> Load()
        {
            var d = new Dictionary<string, string>();
            var s = ApplicationData.Current.LocalSettings.Values[Key] as string;
            if (string.IsNullOrEmpty(s)) return d;
            foreach (var line in s.Split('\n'))
            {
                var i = line.LastIndexOf('=');
                if (i > 0) d[line.Substring(0, i)] = line.Substring(i + 1);
            }
            return d;
        }

        public static string Get(string system) => Load().TryGetValue(system, out var p) ? p : null;

        public static void Set(string system, string pfn)
        {
            var d = Load();
            d[system] = pfn;
            ApplicationData.Current.LocalSettings.Values[Key] = string.Join("\n", d.Select(kv => kv.Key + "=" + kv.Value));
        }

        public static void Clear() => ApplicationData.Current.LocalSettings.Values.Remove(Key);
    }
}
