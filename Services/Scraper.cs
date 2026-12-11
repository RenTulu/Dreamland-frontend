using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Dreamlands.Models;
using Windows.Storage;
using Windows.UI.Xaml.Media.Imaging;

namespace Dreamlands.Services
{
    // Pulls box art from the libretro thumbnail server (no API key).
    // Matches on ROM file name, so No-Intro style names work best: "Super Mario World (USA)".
    public static class Scraper
    {
        static readonly HttpClient Http = new HttpClient();
        static readonly SemaphoreSlim Gate = new SemaphoreSlim(4);
        static readonly string[] Kinds = { "Named_Boxarts", "Named_Titles", "Named_Snaps" }; // fallback order

        static string Safe(string s)
        {
            foreach (var c in "&*/:`<>?\\|\"") s = s.Replace(c, '_');
            return s;
        }

        public static async Task<bool> FetchArtAsync(Game g)
        {
            await Gate.WaitAsync();
            try
            {
                var dir = await ApplicationData.Current.LocalFolder.CreateFolderAsync("art", CreationCollisionOption.OpenIfExists);
                var cache = Safe(g.System + "_" + g.Title) + ".png";

                if (await dir.TryGetItemAsync(cache) == null)
                {
                    byte[] bytes = null;
                    foreach (var kind in Kinds)
                    {
                        var url = $"https://thumbnails.libretro.com/{Uri.EscapeDataString(g.System)}/{kind}/{Uri.EscapeDataString(Safe(g.Title))}.png";
                        try
                        {
                            var r = await Http.GetAsync(url);
                            if (r.IsSuccessStatusCode) { bytes = await r.Content.ReadAsByteArrayAsync(); break; }
                        }
                        catch { }
                    }
                    if (bytes == null) return false;
                    var file = await dir.CreateFileAsync(cache, CreationCollisionOption.ReplaceExisting);
                    await FileIO.WriteBytesAsync(file, bytes);
                }

                g.Art = new BitmapImage(new Uri("ms-appdata:///local/art/" + Uri.EscapeDataString(cache)));
                return true;
            }
            finally { Gate.Release(); }
        }
    }
}
