using System;
using System.Collections.Generic;
using System.Globalization;
using Dreamlands.Models;
using Windows.Storage;

namespace Dreamlands.Services
{
    public static class AppSettings
    {
        public const string ThemeCthulhu = "cthulhu";
        public const string ThemeLinear = "linear";

        const string ThemeKey = "theme";
        const string HelpKey = "helpbar";
        const string FavKey = "favorites";
        const string PlayKey = "playhistory";

        static ApplicationDataContainer Values => ApplicationData.Current.LocalSettings;

        public static string Theme
        {
            get
            {
                var s = Values.Values[ThemeKey] as string;
                return s == ThemeLinear ? ThemeLinear : ThemeCthulhu; // Cthulhu is the first-launch default
            }
            set => Values.Values[ThemeKey] = value == ThemeLinear ? ThemeLinear : ThemeCthulhu;
        }

        public static bool IsCthulhu => Theme != ThemeLinear;

        public static bool ShowHelpBar
        {
            get
            {
                if (Values.Values[HelpKey] is bool b) return b;
                return true;
            }
            set => Values.Values[HelpKey] = value;
        }

        public static void ApplyHistory(IEnumerable<Game> games)
        {
            var favs = LoadSet(FavKey);
            var plays = LoadMap(PlayKey);
            foreach (var g in games)
            {
                g.Favorite = favs.Contains(g.Key);
                if (plays.TryGetValue(g.Key, out var rec))
                {
                    g.LastPlayed = rec.When;
                    g.PlayCount = rec.Count;
                }
            }
        }

        public static void ToggleFavorite(Game g)
        {
            var favs = LoadSet(FavKey);
            if (favs.Contains(g.Key)) favs.Remove(g.Key);
            else favs.Add(g.Key);
            g.Favorite = favs.Contains(g.Key);
            SaveSet(FavKey, favs);
            g.Notify(nameof(Game.Favorite));
        }

        public static void RecordPlay(Game g)
        {
            var plays = LoadMap(PlayKey);
            plays.TryGetValue(g.Key, out var rec);
            rec.When = DateTime.Now;
            rec.Count = rec.Count + 1;
            plays[g.Key] = rec;
            SaveMap(PlayKey, plays);
            g.LastPlayed = rec.When;
            g.PlayCount = rec.Count;
            g.NotifyAll();
        }

        static HashSet<string> LoadSet(string key)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            var s = Values.Values[key] as string;
            if (string.IsNullOrEmpty(s)) return set;
            foreach (var line in s.Split('\n'))
                if (!string.IsNullOrEmpty(line)) set.Add(line);
            return set;
        }

        static void SaveSet(string key, HashSet<string> set) =>
            Values.Values[key] = string.Join("\n", set);

        struct PlayRec
        {
            public DateTime When;
            public int Count;
        }

        static Dictionary<string, PlayRec> LoadMap(string key)
        {
            var d = new Dictionary<string, PlayRec>(StringComparer.Ordinal);
            var s = Values.Values[key] as string;
            if (string.IsNullOrEmpty(s)) return d;
            foreach (var line in s.Split('\n'))
            {
                var parts = line.Split('\t');
                if (parts.Length < 3) continue;
                if (!DateTime.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var when)) continue;
                int.TryParse(parts[2], out var count);
                d[parts[0]] = new PlayRec { When = when, Count = count };
            }
            return d;
        }

        static void SaveMap(string key, Dictionary<string, PlayRec> map)
        {
            var lines = new List<string>();
            foreach (var kv in map)
                lines.Add(kv.Key + "\t" + kv.Value.When.ToString("o", CultureInfo.InvariantCulture) + "\t" + kv.Value.Count);
            Values.Values[key] = string.Join("\n", lines);
        }
    }
}
