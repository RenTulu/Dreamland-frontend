using System;
using System.Threading.Tasks;
using Dreamlands.Services;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;

namespace Dreamlands.Models
{
    // One system on the carousel. Art comes from drop-in files when present,
    // otherwise from the bundled original wordmarks.
    public class ConsoleItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string FullName { get; set; }
        public string System { get; set; }          // libretro thumbnail name, matches Game.System
        public string Manufacturer { get; set; }
        public string Year { get; set; }
        public string Hardware { get; set; }
        public int GameCount { get; set; }
        public string CountText { get; set; }
        public ImageSource Art { get; set; }
        public ImageSource BackgroundArt { get; set; }

        public string InfoLine
        {
            get
            {
                var year = string.IsNullOrEmpty(Year) ? "----" : Year;
                return Manufacturer + "  /  " + year + "  /  " + Hardware;
            }
        }

        public static ConsoleItem FromDef(SystemDef def) => new ConsoleItem
        {
            Id = def.Id,
            Name = def.Name,
            FullName = def.FullName,
            System = def.Libretro,
            Manufacturer = def.Manufacturer,
            Year = def.Year,
            Hardware = def.Hardware
        };

        public async Task LoadArtAsync(bool cthulhu)
        {
            string theme = cthulhu ? "cthulhu" : "linear";
            Art = await LoadImageAsync(new[]
            {
                "ms-appdata:///local/systems/" + Id + "/logo.png",
                "ms-appdata:///local/systems/" + Id + "/logo.svg",
                "ms-appx:///Assets/Systems/" + Id + "/logo-" + theme + ".svg",
                "ms-appx:///Assets/Systems/" + Id + "/logo.png",
                "ms-appx:///Assets/Systems/" + Id + "/logo.svg"
            }) ?? await FallbackLogoAsync(cthulhu);

            BackgroundArt = await LoadImageAsync(new[]
            {
                "ms-appdata:///local/systems/" + Id + "/art.png",
                "ms-appdata:///local/systems/" + Id + "/art.svg",
                "ms-appx:///Assets/Systems/" + Id + "/art-" + theme + ".svg",
                "ms-appx:///Assets/Systems/" + Id + "/art.png",
                "ms-appx:///Assets/Systems/" + Id + "/art.svg"
            });
        }

        static async Task<ImageSource> LoadImageAsync(string[] uris)
        {
            foreach (var uri in uris)
            {
                try
                {
                    var file = await StorageFile.GetFileFromApplicationUriAsync(new Uri(uri));
                    if (file == null) continue;
                    if (uri.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
                    {
                        var svg = new SvgImageSource { RasterizePixelWidth = 440, RasterizePixelHeight = 280 };
                        using (var stream = await file.OpenReadAsync())
                            await svg.SetSourceAsync(stream);
                        return svg;
                    }
                    var bmp = new BitmapImage();
                    using (var stream = await file.OpenReadAsync())
                        await bmp.SetSourceAsync(stream);
                    return bmp;
                }
                catch { }
            }
            return null;
        }

        async Task<ImageSource> FallbackLogoAsync(bool cthulhu)
        {
            string fill = cthulhu ? "#0B1A17" : "#2B2B2B";
            string stroke = cthulhu ? "#6FE0B5" : "#FAFAFA";
            string svgText =
                "<svg xmlns='http://www.w3.org/2000/svg' width='440' height='280' viewBox='0 0 440 280'>" +
                "<rect x='18' y='28' width='404' height='224' rx='18' fill='" + fill + "' stroke='" + stroke + "' stroke-width='4'/>" +
                "<text x='220' y='150' text-anchor='middle' font-size='28' fill='" + stroke + "'>" + Escape(Name) + "</text>" +
                "</svg>";
            var svg = new SvgImageSource { RasterizePixelWidth = 440, RasterizePixelHeight = 280 };
            using (var ms = new InMemoryRandomAccessStream())
            {
                var w = new DataWriter(ms);
                w.WriteString(svgText);
                await w.StoreAsync();
                w.DetachStream();
                ms.Seek(0);
                await svg.SetSourceAsync(ms);
            }
            return svg;
        }

        static string Escape(string s) =>
            (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }
}
