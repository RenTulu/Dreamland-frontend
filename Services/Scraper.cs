using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Dreamlands.Models;
using Windows.Storage;
using Windows.UI.Xaml.Media.Imaging;

namespace Dreamlands.Services
{
    // Pulls box art and screenshots from the libretro thumbnail server (no API key).
    // Matches on ROM file name, so No-Intro style names work best: "Super Mario World (USA)".
    public static class Scraper
    {
        static readonly HttpClient Http = new HttpClient();
        static readonly SemaphoreSlim Gate = new SemaphoreSlim(4);

        static string Safe(string s)
        {
            foreach (var c in "&*/:`<>?\\|\"") s = s.Replace(c, '_');
            return s;
        }

        public static async Task<bool> FetchArtAsync(Game g)
        {
            bool box = await FetchKindAsync(g, "Named_Boxarts", "box", img => g.Art = img);
            bool snap = await FetchKindAsync(g, "Named_Snaps", "snap", img => g.Screenshot = img);
            if (!box)
                box = await FetchKindAsync(g, "Named_Titles", "title", img => { if (g.Art == null) g.Art = img; });
            return box || snap;
        }

        static async Task<bool> FetchKindAsync(Game g, string kind, string tag, Action<BitmapImage> assign)
        {
            await Gate.WaitAsync();
            try
            {
                var dir = await ApplicationData.Current.LocalFolder.CreateFolderAsync("art", CreationCollisionOption.OpenIfExists);
                var cache = Safe(g.System + "_" + g.Title) + "_" + tag + ".png";
                var legacy = Safe(g.System + "_" + g.Title) + ".png";

                if (await dir.TryGetItemAsync(cache) == null)
                {
                    // Keep previously scraped box art working after the cache rename.
                    if (tag == "box" && await dir.TryGetItemAsync(legacy) != null)
                        cache = legacy;
                    else
                    {
                        byte[] bytes = null;
                        var url = $"https://thumbnails.libretro.com/{Uri.EscapeDataString(g.System)}/{kind}/{Uri.EscapeDataString(Safe(g.Title))}.png";
                        try
                        {
                            var r = await Http.GetAsync(url);
                            if (r.IsSuccessStatusCode) bytes = await r.Content.ReadAsByteArrayAsync();
                        }
                        catch { }
                        if (bytes == null) return false;
                        var file = await dir.CreateFileAsync(cache, CreationCollisionOption.ReplaceExisting);
                        await FileIO.WriteBytesAsync(file, bytes);
                    }
                }

                assign(new BitmapImage(new Uri("ms-appdata:///local/art/" + Uri.EscapeDataString(cache))));
                return true;
            }
            finally { Gate.Release(); }
        }
    }
}
