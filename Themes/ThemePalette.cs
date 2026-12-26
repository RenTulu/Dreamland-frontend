using Windows.UI;
using Windows.UI.Xaml.Media;

namespace Dreamlands.Themes
{
    public sealed class ThemePalette
    {
        public string Id;
        public string DisplayName;
        public Color Background;
        public Color Primary;
        public Color Secondary;
        public Color Muted;
        public Color Selector;
        public Color SelectorText;
        public Color Panel;
        public Color PanelLabel;
        public Color HelpBar;
        public Color Line;
        public Color Accent;
        public Color Ornament;
        public string TitleFont;
        public string BodyFont;
        public bool AnimatedOrnaments;

        public SolidColorBrush Brush(Color c) => new SolidColorBrush(c);
        public FontFamily TitleFamily => new FontFamily(TitleFont);
        public FontFamily BodyFamily => new FontFamily(BodyFont);

        public static ThemePalette Cthulhu => new ThemePalette
        {
            Id = "cthulhu",
            DisplayName = "Cthulhu",
            Background = Color.FromArgb(255, 0x05, 0x0A, 0x0A),
            Primary = Color.FromArgb(255, 0xD6, 0xF5, 0xE8),
            Secondary = Color.FromArgb(255, 0x6F, 0xE0, 0xB5),
            Muted = Color.FromArgb(255, 0x3F, 0x8F, 0x78),
            Selector = Color.FromArgb(255, 0x6F, 0xE0, 0xB5),
            SelectorText = Color.FromArgb(255, 0x05, 0x0A, 0x0A),
            Panel = Color.FromArgb(255, 0x0E, 0x1C, 0x19),
            PanelLabel = Color.FromArgb(255, 0x7A, 0x3E, 0x9D),
            HelpBar = Color.FromArgb(255, 0x02, 0x06, 0x06),
            Line = Color.FromArgb(255, 0x1F, 0x5C, 0x4A),
            Accent = Color.FromArgb(255, 0x7A, 0x3E, 0x9D),
            Ornament = Color.FromArgb(255, 0x1F, 0x5C, 0x4A),
            TitleFont = "ms-appx:///Assets/Fonts/CinzelDecorative-Regular.ttf#Cinzel Decorative",
            BodyFont = "ms-appx:///Assets/Fonts/IMFeENrm28P.ttf#IM FELL English",
            AnimatedOrnaments = true
        };

        public static ThemePalette Linear => new ThemePalette
        {
            Id = "linear",
            DisplayName = "Linear",
            Background = Color.FromArgb(255, 0x37, 0x37, 0x37),
            Primary = Color.FromArgb(255, 0xFA, 0xFA, 0xFA),
            Secondary = Color.FromArgb(255, 0xC2, 0xC2, 0xC2),
            Muted = Color.FromArgb(255, 0x77, 0x77, 0x77),
            Selector = Color.FromArgb(255, 0xFF, 0xFF, 0xFF),
            SelectorText = Color.FromArgb(255, 0x11, 0x11, 0x11),
            Panel = Color.FromArgb(255, 0x30, 0x30, 0x30),
            PanelLabel = Color.FromArgb(255, 0xAB, 0xAB, 0xAB),
            HelpBar = Color.FromArgb(255, 0x00, 0x00, 0x00),
            Line = Color.FromArgb(255, 0xFA, 0xFA, 0xFA),
            Accent = Color.FromArgb(255, 0xFA, 0xFA, 0xFA),
            Ornament = Color.FromArgb(255, 0x54, 0x54, 0x54),
            TitleFont = "ms-appx:///Assets/Fonts/Oxygen-Light.ttf#Oxygen Light",
            BodyFont = "ms-appx:///Assets/Fonts/Oxygen-Regular.ttf#Oxygen",
            AnimatedOrnaments = false
        };

        public static ThemePalette Current =>
            Services.AppSettings.IsCthulhu ? Cthulhu : Linear;
    }
}
