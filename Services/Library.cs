using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dreamlands.Models;
using Windows.Storage;
using Windows.Storage.AccessCache;
using Windows.Storage.Pickers;
using Windows.Storage.Search;

namespace Dreamlands.Services
{
    public static class Library
    {
        // extension -> libretro thumbnail system name
        public static readonly Dictionary<string, string> Systems = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".nes"] = "Nintendo - Nintendo Entertainment System",
            [".sfc"] = "Nintendo - Super Nintendo Entertainment System",
            [".smc"] = "Nintendo - Super Nintendo Entertainment System",
            [".gb"]  = "Nintendo - Game Boy",
            [".gbc"] = "Nintendo - Game Boy Color",
            [".gba"] = "Nintendo - Game Boy Advance",
            [".n64"] = "Nintendo - Nintendo 64",
            [".z64"] = "Nintendo - Nintendo 64",
            [".v64"] = "Nintendo - Nintendo 64",
            [".md"]  = "Sega - Mega Drive - Genesis",
            [".gen"] = "Sega - Mega Drive - Genesis",
            [".smd"] = "Sega - Mega Drive - Genesis",
            [".sms"] = "Sega - Master System - Mark III",
            [".gg"]  = "Sega - Game Gear",
            [".pce"] = "NEC - PC Engine - TurboGrafx 16",
        };

        const string Key = "folders";

        static List<string> Tokens()
        {
            var s = ApplicationData.Current.LocalSettings.Values[Key] as string;
            return string.IsNullOrEmpty(s) ? new List<string>() : s.Split('|').ToList();
        }

        public static async Task<bool> PickFolderAsync()
        {
            var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.ComputerFolder };
            picker.FileTypeFilter.Add("*");
            var folder = await picker.PickSingleFolderAsync();
            if (folder == null) return false;
            foreach (var t in Tokens())
            {
                try
                {
                    var existing = await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(t);
                    if (existing.IsEqual(folder)) return false; // already added
                }
                catch { }
            }
            var tokens = Tokens();
            tokens.Add(StorageApplicationPermissions.FutureAccessList.Add(folder));
            ApplicationData.Current.LocalSettings.Values[Key] = string.Join("|", tokens);
            return true;
        }

        // Saved ROM folders as (token, label) pairs.
        public static async Task<List<KeyValuePair<string, string>>> ListFoldersAsync()
        {
            var list = new List<KeyValuePair<string, string>>();
            foreach (var t in Tokens())
            {
                try
                {
                    var f = await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(t);
                    list.Add(new KeyValuePair<string, string>(t, string.IsNullOrEmpty(f.Path) ? f.DisplayName : f.Path));
                }
                catch { }
            }
            return list;
        }

        public static void RemoveFolder(string token)
        {
            var tokens = Tokens();
            tokens.Remove(token);
            ApplicationData.Current.LocalSettings.Values[Key] = string.Join("|", tokens);
            try { StorageApplicationPermissions.FutureAccessList.Remove(token); } catch { }
        }

        public static async Task<List<Game>> ScanAsync()
        {
            var games = new List<Game>();
            var opts = new QueryOptions(CommonFileQuery.OrderByName, Systems.Keys) { FolderDepth = FolderDepth.Deep };
            foreach (var t in Tokens())
            {
                try
                {
                    var folder = await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(t);
                    foreach (var f in await folder.CreateFileQueryWithOptions(opts).GetFilesAsync())
                        games.Add(new Game { File = f, Title = Path.GetFileNameWithoutExtension(f.Name), System = Systems[f.FileType] });
                }
                catch { /* folder gone or access revoked */ }
            }
            return games.OrderBy(g => g.Title).ToList();
        }
    }
}
