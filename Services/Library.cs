using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dreamlands.Models;
using Windows.Storage;
using Windows.Storage.AccessCache;
using Windows.Storage.Pickers;

namespace Dreamlands.Services
{
    public static class Library
    {
        const string Key = "folders";

        static readonly HashSet<string> Sidecar = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".bin", ".img", ".sub", ".ccd"
        };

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
            if (SystemCatalog.All.Count == 0) await SystemCatalog.LoadAsync();
            var games = new List<Game>();
            foreach (var t in Tokens())
            {
                try
                {
                    var folder = await StorageApplicationPermissions.FutureAccessList.GetFolderAsync(t);
                    await ScanFolderAsync(folder, SystemCatalog.FindByFolder(folder.Name), games);
                }
                catch { /* folder gone or access revoked */ }
            }
            return games
                .GroupBy(g => g.System + "|" + g.Title, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(g => g.Title)
                .ToList();
        }

        static async Task ScanFolderAsync(StorageFolder folder, SystemDef inherited, List<Game> games)
        {
            var here = SystemCatalog.FindByFolder(folder.Name) ?? inherited;
            IReadOnlyList<StorageFile> files;
            IReadOnlyList<StorageFolder> children;
            try
            {
                files = await folder.GetFilesAsync();
                children = await folder.GetFoldersAsync();
            }
            catch { return; }

            var names = new HashSet<string>(files.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);

            if (here != null && here.Id == "rpgmaker")
            {
                var marker = files.FirstOrDefault(f =>
                    f.Name.Equals("Game.ini", StringComparison.OrdinalIgnoreCase) ||
                    f.Name.Equals("Game.exe", StringComparison.OrdinalIgnoreCase) ||
                    f.FileType.Equals(".rxproj", StringComparison.OrdinalIgnoreCase) ||
                    f.FileType.Equals(".rvproj2", StringComparison.OrdinalIgnoreCase));
                if (marker != null)
                {
                    games.Add(MakeGame(marker, here, folder.DisplayName));
                    return; // treat the folder as one RPG Maker game
                }
            }

            foreach (var file in files)
            {
                var ext = file.FileType ?? "";
                if (Sidecar.Contains(ext))
                {
                    var stem = Path.GetFileNameWithoutExtension(file.Name);
                    if (names.Contains(stem + ".cue") || names.Contains(stem + ".gdi")) continue;
                }

                SystemDef sys = null;
                if (here != null && (here.AcceptsExtension(ext) || IsGeneric(ext)))
                    sys = here;
                if (sys == null)
                    sys = SystemCatalog.FindByUniqueExtension(ext);
                if (sys == null) continue;
                if (here != null && sys != here && !here.AcceptsExtension(ext) && SystemCatalog.FindByUniqueExtension(ext) == null)
                    continue;

                games.Add(MakeGame(file, sys, Path.GetFileNameWithoutExtension(file.Name)));
            }

            foreach (var child in children)
                await ScanFolderAsync(child, here, games);
        }

        static bool IsGeneric(string ext)
        {
            switch ((ext ?? "").ToLowerInvariant())
            {
                case ".zip":
                case ".7z":
                case ".chd":
                case ".cue":
                case ".iso":
                case ".bin":
                case ".img":
                case ".pbp":
                case ".cso":
                    return true;
                default:
                    return false;
            }
        }

        static Game MakeGame(StorageFile file, SystemDef sys, string title) => new Game
        {
            File = file,
            Title = title,
            System = sys.Libretro,
            SystemId = sys.Id
        };
    }
}
