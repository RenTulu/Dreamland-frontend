using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.UI.Xaml.Media.Imaging;

namespace Dreamlands.Models
{
    public class Game : INotifyPropertyChanged
    {
        public string Title { get; set; }
        public string System { get; set; }          // libretro thumbnail system name
        public StorageFile File { get; set; }

        public string ShortSystem => System.Contains(" - ") ? System.Substring(System.IndexOf(" - ") + 3) : System;

        BitmapImage _art;
        public BitmapImage Art
        {
            get => _art;
            set { _art = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Art))); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    // One console tile on the home screen, with Lovecraft-style art drawn as SVG.
    public class ConsoleItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string System { get; set; }          // must match Game.System
        public string CountText { get; set; }
        public SvgImageSource Art { get; set; }
        string Shape;

        ConsoleItem(string id, string name, string system, string shape)
        { Id = id; Name = name; System = system; Shape = shape; }

        static string Dpad(int x, int y) =>
            $"<rect x='{x - 8}' y='{y - 3}' width='16' height='6' fill='#6FE0B5' stroke='none'/><rect x='{x - 3}' y='{y - 8}' width='6' height='16' fill='#6FE0B5' stroke='none'/>";
        static string Btns(int x, int y) =>
            $"<circle cx='{x}' cy='{y}' r='4' fill='#7A3E9D' stroke='none'/><circle cx='{x + 10}' cy='{y - 6}' r='4' fill='#7A3E9D' stroke='none'/>";

        public static readonly List<ConsoleItem> Catalog = new List<ConsoleItem>
        {
            new ConsoleItem("scummvm", "SCUMMVM", "ScummVM",
                "<rect x='58' y='54' width='104' height='74' rx='8'/><rect x='68' y='64' width='84' height='50' fill='#12261F'/><path d='M96,72 L96,102 L104,95 L109,107 L115,105 L110,93 L120,93 Z' fill='#6FE0B5' stroke='none'/><circle cx='146' cy='121' r='3' fill='#7A3E9D' stroke='none'/><rect x='96' y='128' width='28' height='8'/>"),
            new ConsoleItem("nes", "NES", "Nintendo - Nintendo Entertainment System",
                "<rect x='45' y='80' width='130' height='44' rx='3'/><rect x='58' y='86' width='104' height='8' fill='#6FE0B5' stroke='none'/><rect x='60' y='104' width='30' height='10' fill='#7A3E9D' stroke='none'/><rect x='130' y='104' width='30' height='10' fill='#7A3E9D' stroke='none'/>"),
            new ConsoleItem("snes", "SUPER NINTENDO", "Nintendo - Super Nintendo Entertainment System",
                "<rect x='48' y='82' width='124' height='40' rx='12'/><rect x='72' y='90' width='76' height='10' fill='#050A0A'/><circle cx='64' cy='110' r='4' fill='#7A3E9D' stroke='none'/><circle cx='156' cy='110' r='4' fill='#6FE0B5' stroke='none'/>"),
            new ConsoleItem("gb", "GAME BOY", "Nintendo - Game Boy",
                "<rect x='80' y='52' width='60' height='88' rx='5'/><rect x='88' y='60' width='44' height='34' fill='#12261F'/>" + Dpad(97, 112) + Btns(116, 112)),
            new ConsoleItem("gbc", "GAME BOY COLOR", "Nintendo - Game Boy Color",
                "<rect x='80' y='52' width='60' height='88' rx='5' fill='#1B0F26'/><rect x='88' y='60' width='44' height='34' fill='#1F5C4A'/>" + Dpad(97, 112) + Btns(116, 112)),
            new ConsoleItem("gba", "GAME BOY ADVANCE", "Nintendo - Game Boy Advance",
                "<rect x='48' y='78' width='124' height='54' rx='14'/><rect x='80' y='86' width='60' height='38' fill='#12261F'/>" + Dpad(64, 105) + Btns(152, 108)),
            new ConsoleItem("n64", "NINTENDO 64", "Nintendo - Nintendo 64",
                "<rect x='60' y='84' width='100' height='36' rx='6'/><rect x='80' y='72' width='60' height='14' rx='2'/><rect x='72' y='106' width='10' height='6' fill='#6FE0B5' stroke='none'/><rect x='92' y='106' width='10' height='6' fill='#6FE0B5' stroke='none'/><rect x='112' y='106' width='10' height='6' fill='#6FE0B5' stroke='none'/><rect x='132' y='106' width='10' height='6' fill='#6FE0B5' stroke='none'/>"),
            new ConsoleItem("md", "MEGA DRIVE / GENESIS", "Sega - Mega Drive - Genesis",
                "<rect x='46' y='84' width='128' height='38' rx='4'/><circle cx='110' cy='96' r='16' fill='#12261F'/><rect x='62' y='108' width='96' height='6' fill='#6FE0B5' stroke='none'/>"),
            new ConsoleItem("sms", "MASTER SYSTEM", "Sega - Master System - Mark III",
                "<rect x='50' y='86' width='120' height='34' rx='3'/><rect x='62' y='93' width='46' height='8' fill='#6FE0B5' stroke='none'/><rect x='118' y='93' width='14' height='8' fill='#7A3E9D' stroke='none'/>"),
            new ConsoleItem("gg", "GAME GEAR", "Sega - Game Gear",
                "<rect x='44' y='80' width='132' height='48' rx='10'/><rect x='82' y='87' width='56' height='34' fill='#12261F'/>" + Dpad(62, 104) + Btns(158, 108)),
            new ConsoleItem("pce", "PC ENGINE", "NEC - PC Engine - TurboGrafx 16",
                "<rect x='72' y='76' width='76' height='52' rx='4'/><rect x='84' y='84' width='52' height='8' fill='#6FE0B5' stroke='none'/><circle cx='110' cy='108' r='8' fill='#7A3E9D' stroke='none'/>"),
        };

        // A fresh copy for the library, so counts and art don't leak between refreshes.
        public ConsoleItem Clone() => new ConsoleItem(Id, Name, System, Shape);

        // Transparent console silhouette only. The tentacles, moon and eye are
        // animated XAML shapes drawn around it (see CthulhuScene).
        string BuildSvg() =>
            "<svg xmlns='http://www.w3.org/2000/svg' width='220' height='160' viewBox='0 0 220 160'>" +
            "<g fill='#0B1A17' stroke='#6FE0B5' stroke-width='2' stroke-linejoin='round'>" + Shape + "</g>" +
            "</svg>";

        public async Task LoadArtAsync()
        {
            var svg = new SvgImageSource { RasterizePixelWidth = 440, RasterizePixelHeight = 320 };
            using (var ms = new InMemoryRandomAccessStream())
            {
                var w = new DataWriter(ms);
                w.WriteString(BuildSvg());
                await w.StoreAsync();
                w.DetachStream();
                ms.Seek(0);
                await svg.SetSourceAsync(ms);
            }
            Art = svg;
        }
    }
}
