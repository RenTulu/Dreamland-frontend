using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dreamlands.Models;
using Dreamlands.Services;
using Dreamlands.Themes;
using Windows.ApplicationModel;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Shapes;

namespace Dreamlands
{
    public sealed partial class MainPage : Page
    {
        enum ViewMode { Systems, Games }
        enum MenuMode { None, Main, UiSettings, Theme, Folders, Scraper, Gamelist, Emulator, Jump }

        readonly List<ConsoleItem> consoles = new List<ConsoleItem>();
        readonly List<Game> allGames = new List<Game>();
        readonly List<Game> games = new List<Game>();
        readonly List<string> menuItems = new List<string>();
        readonly List<FolderRow> folderRows = new List<FolderRow>();
        readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        readonly DispatcherTimer screensaverTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        readonly List<Storyboard> ambientBoards = new List<Storyboard>();

        ThemePalette theme;
        ViewMode view = ViewMode.Systems;
        MenuMode menu = MenuMode.None;
        ConsoleItem currentSystem;
        int sysSel;
        int gameSel;
        int menuSel;
        bool screensaverOn;
        bool mediaOpen;
        IReadOnlyList<AppInfo> emuApps = new List<AppInfo>();
        Game pendingLaunch;
        string typedPfn = "";

        class FolderRow
        {
            public string Token;
            public string Label;
        }

        public MainPage()
        {
            InitializeComponent();
            theme = ThemePalette.Current;
            Loaded += async (s, e) =>
            {
                ApplyTheme();
                Focus(FocusState.Programmatic);
                TickClock();
                clock.Tick += (s2, e2) => TickClock();
                clock.Start();
                screensaverTimer.Tick += (s2, e2) => ShowRandomScreensaver();
                Ambient.SizeChanged += (s2, e2) => { BuildAmbient(); BuildOrnaments(); };
                SystemStage.SizeChanged += (s2, e2) => { if (view == ViewMode.Systems) RenderSystems(false); };
                SizeChanged += (s2, e2) => BuildOrnaments();
                await SystemCatalog.LoadAsync();
                await RefreshAsync();
            };
            SystemNavigationManager.GetForCurrentView().BackRequested += (s, e) =>
            {
                if (HandleBack()) e.Handled = true;
            };
        }

        // ---------- theme ----------
        void ApplyTheme()
        {
            theme = ThemePalette.Current;
            Root.Background = theme.Brush(theme.Background);
            HelpBar.Background = theme.Brush(theme.HelpBar);
            MenuPanel.Background = theme.Brush(theme.Panel);
            MenuPanel.BorderBrush = theme.Brush(theme.Line);
            ClockText.Foreground = theme.Brush(theme.Primary);
            ClockTextGames.Foreground = theme.Brush(theme.Primary);
            BrandText.Foreground = theme.Brush(theme.Secondary);
            BrandText.FontFamily = theme.TitleFamily;
            SysNameText.Foreground = theme.Brush(theme.Primary);
            SysNameText.FontFamily = theme.TitleFamily;
            SysInfoText.Foreground = theme.Brush(theme.Secondary);
            SysInfoText.FontFamily = theme.BodyFamily;
            SysCountText.Foreground = theme.Brush(theme.Primary);
            SysCountText.FontFamily = theme.BodyFamily;
            SysLineTop.Fill = theme.Brush(theme.Line);
            SysLineBot.Fill = theme.Brush(theme.Line);
            GameSysName.Foreground = theme.Brush(theme.Primary);
            GameSysName.FontFamily = theme.TitleFamily;
            GameSysInfo.Foreground = theme.Brush(theme.Secondary);
            GameSysInfo.FontFamily = theme.BodyFamily;
            GameCountText.Foreground = theme.Brush(theme.Primary);
            GameCountText.FontFamily = theme.BodyFamily;
            ListRule.Fill = theme.Brush(theme.Line);
            DescText.Foreground = theme.Brush(theme.Primary);
            DescText.FontFamily = theme.BodyFamily;
            MediaFallback.Foreground = theme.Brush(theme.Secondary);
            MediaFallback.FontFamily = theme.BodyFamily;
            BoxFrame.BorderBrush = theme.Brush(theme.Line);
            BoxFrame.Background = theme.Brush(theme.Panel);
            WatermarkText.Foreground = theme.Brush(theme.Ornament);
            WatermarkText.FontFamily = theme.TitleFamily;
            EmptyText.Foreground = theme.Brush(theme.Secondary);
            EmptyText.FontFamily = theme.BodyFamily;
            Status.Foreground = theme.Brush(theme.Muted);
            Status.FontFamily = theme.BodyFamily;
            MenuTitle.Foreground = theme.Brush(theme.Primary);
            MenuTitle.FontFamily = theme.TitleFamily;
            MenuFooter.Foreground = theme.Brush(theme.Muted);
            Screensaver.Background = new SolidColorBrush(Color.FromArgb(242, theme.Background.R, theme.Background.G, theme.Background.B));
            ScreensaverTitle.Foreground = theme.Brush(theme.Secondary);
            ScreensaverTitle.FontFamily = theme.TitleFamily;
            HelpBar.Visibility = AppSettings.ShowHelpBar ? Visibility.Visible : Visibility.Collapsed;
            Ornaments.Visibility = theme.AnimatedOrnaments ? Visibility.Visible : Visibility.Collapsed;
            Ambient.Visibility = theme.AnimatedOrnaments ? Visibility.Visible : Visibility.Collapsed;
            BuildOrnaments();
            BuildAmbient();
            RenderHelp();
            if (view == ViewMode.Systems) RenderSystems(false);
            else RenderGames();
            if (menu != MenuMode.None) RenderMenu();
        }

        async Task SetThemeAsync(string id)
        {
            AppSettings.Theme = id;
            foreach (var c in consoles) await c.LoadArtAsync(AppSettings.IsCthulhu);
            ApplyTheme();
            UpdateSystemArt();
        }

        // ---------- clock / ambient ----------
        void TickClock()
        {
            var t = DateTime.Now.ToString("HH:mm");
            ClockText.Text = t;
            ClockTextGames.Text = t;
        }

        void BuildOrnaments()
        {
            Ornaments.Children.Clear();
            if (!theme.AnimatedOrnaments || ActualWidth < 100) return;
            double w = ActualWidth, h = ActualHeight;
            AddTentacle(24, h - 90, false);
            AddTentacle(w - 24, h - 90, true);
            AddTentacle(24, 120, false);
            AddTentacle(w - 24, 120, true);
        }

        void AddTentacle(double x, double y, bool flip)
        {
            var path = new Path
            {
                Data = ParsePath(flip
                    ? "M0,0 C-40,10 -30,50 -70,58 C-96,64 -90,96 -60,104"
                    : "M0,0 C40,10 30,50 70,58 C96,64 90,96 60,104"),
                Stroke = theme.Brush(theme.Ornament),
                StrokeThickness = 8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Opacity = 0.55
            };
            var rot = new RotateTransform { CenterX = 0, CenterY = 0 };
            path.RenderTransform = rot;
            Canvas.SetLeft(path, x);
            Canvas.SetTop(path, y);
            Ornaments.Children.Add(path);

            var a = new DoubleAnimation
            {
                From = -6, To = 6,
                Duration = TimeSpan.FromSeconds(3.2),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Storyboard.SetTarget(a, rot);
            Storyboard.SetTargetProperty(a, "Angle");
            var sb = new Storyboard();
            sb.Children.Add(a);
            sb.Begin();
            ambientBoards.Add(sb);
        }

        static Geometry ParsePath(string d)
        {
            var t = d.Replace(",", " ").Replace("M", " M ").Replace("C", " C ")
                     .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            double N(int i) => double.Parse(t[i], System.Globalization.CultureInfo.InvariantCulture);
            var fig = new PathFigure();
            int k = 0;
            while (k < t.Length)
            {
                if (t[k] == "M") { fig.StartPoint = new Windows.Foundation.Point(N(k + 1), N(k + 2)); k += 3; }
                else if (t[k] == "C")
                {
                    k++;
                    while (k < t.Length && t[k] != "M" && t[k] != "C")
                    {
                        fig.Segments.Add(new BezierSegment
                        {
                            Point1 = new Windows.Foundation.Point(N(k), N(k + 1)),
                            Point2 = new Windows.Foundation.Point(N(k + 2), N(k + 3)),
                            Point3 = new Windows.Foundation.Point(N(k + 4), N(k + 5))
                        });
                        k += 6;
                    }
                }
                else k++;
            }
            var g = new PathGeometry();
            g.Figures.Add(fig);
            return g;
        }

        void BuildAmbient()
        {
            foreach (var sb in ambientBoards) sb.Stop();
            ambientBoards.Clear();
            Ambient.Children.Clear();
            if (!theme.AnimatedOrnaments || Ambient.ActualWidth < 100) return;
            double w = Ambient.ActualWidth, h = Ambient.ActualHeight;
            AddFog(w * 0.05, h * 0.18, 520, theme.Secondary, 0.035, 8);
            AddFog(w * 0.55, h * 0.05, 640, theme.Accent, 0.03, 11);
            AddRipple(w * 0.5, h * 0.62, 180);
            AddRipple(w * 0.5, h * 0.62, 280);
        }

        void AddFog(double x, double y, double size, Color color, double opacity, double seconds)
        {
            var fog = new Grid { Width = size, Height = size, RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5) };
            for (int k = 0; k < 6; k++)
            {
                fog.Children.Add(new Ellipse
                {
                    Fill = new SolidColorBrush(color),
                    Opacity = opacity,
                    Margin = new Thickness(size * 0.07 * k)
                });
            }
            var t = new CompositeTransform();
            fog.RenderTransform = t;
            Canvas.SetLeft(fog, x);
            Canvas.SetTop(fog, y);
            Ambient.Children.Add(fog);
            var sb = new Storyboard();
            foreach (var prop in new[] { "ScaleX", "ScaleY" })
            {
                var a = new DoubleAnimation
                {
                    From = 1, To = 1.18,
                    Duration = TimeSpan.FromSeconds(seconds),
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                Storyboard.SetTarget(a, t);
                Storyboard.SetTargetProperty(a, prop);
                sb.Children.Add(a);
            }
            sb.Begin();
            ambientBoards.Add(sb);
        }

        void AddRipple(double cx, double cy, double size)
        {
            var e = new Ellipse
            {
                Width = size, Height = size * 0.28,
                Stroke = theme.Brush(theme.Secondary),
                StrokeThickness = 1.5,
                Opacity = 0.18
            };
            Canvas.SetLeft(e, cx - size / 2);
            Canvas.SetTop(e, cy);
            Ambient.Children.Add(e);
            var fade = new DoubleAnimation
            {
                From = 0.22, To = 0.04,
                Duration = TimeSpan.FromSeconds(4.5),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            Storyboard.SetTarget(fade, e);
            Storyboard.SetTargetProperty(fade, "Opacity");
            var sb = new Storyboard();
            sb.Children.Add(fade);
            sb.Begin();
            ambientBoards.Add(sb);
        }

        static void FadeIn(UIElement el)
        {
            el.Opacity = 0;
            var a = new DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(280) };
            Storyboard.SetTarget(a, el);
            Storyboard.SetTargetProperty(a, "Opacity");
            var sb = new Storyboard();
            sb.Children.Add(a);
            sb.Begin();
        }

        // ---------- library ----------
        async Task RefreshAsync()
        {
            allGames.Clear();
            allGames.AddRange(await Library.ScanAsync());
            AppSettings.ApplyHistory(allGames);

            consoles.Clear();
            foreach (var proto in SystemCatalog.All)
            {
                int n = allGames.Count(g => g.System == proto.Libretro);
                if (n == 0 && !proto.AlwaysShow) continue;
                var c = ConsoleItem.FromDef(proto);
                c.GameCount = n;
                c.CountText = n == 1 ? "1 Game" : n + " Games";
                await c.LoadArtAsync(AppSettings.IsCthulhu);
                consoles.Add(c);
            }
            if (sysSel >= consoles.Count) sysSel = Math.Max(0, consoles.Count - 1);
            ShowSystems();
            Status.Text = allGames.Count == 0 ? "" : allGames.Count + " games on " + consoles.Count + " systems";
        }

        void ShowSystems()
        {
            view = ViewMode.Systems;
            GamesView.Visibility = Visibility.Collapsed;
            SystemView.Visibility = Visibility.Visible;
            FadeIn(SystemView);
            EmptyText.Visibility = consoles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            RenderSystems(false);
            RenderHelp();
            Focus(FocusState.Programmatic);
        }

        async void EnterSystem(ConsoleItem c)
        {
            currentSystem = c;
            games.Clear();
            games.AddRange(allGames.Where(g => g.System == c.System));
            gameSel = 0;
            view = ViewMode.Games;
            SystemView.Visibility = Visibility.Collapsed;
            GamesView.Visibility = Visibility.Visible;
            FadeIn(GamesView);
            RenderGames();
            RenderHelp();
            Focus(FocusState.Programmatic);
            await ScrapeAsync(games);
            if (view == ViewMode.Games) RenderGames();
        }

        void UpdateSystemArt()
        {
            if (consoles.Count == 0) { SystemArt.Source = null; return; }
            sysSel = Math.Max(0, Math.Min(consoles.Count - 1, sysSel));
            SystemArt.Source = consoles[sysSel].BackgroundArt;
        }

        void RenderSystems(bool animate)
        {
            SystemStage.Children.Clear();
            if (consoles.Count == 0)
            {
                SysNameText.Text = "";
                SysInfoText.Text = "";
                SysCountText.Text = "";
                return;
            }
            sysSel = Math.Max(0, Math.Min(consoles.Count - 1, sysSel));
            var c = consoles[sysSel];
            SysNameText.Text = c.FullName;
            SysInfoText.Text = c.InfoLine;
            SysCountText.Text = c.CountText;
            UpdateSystemArt();

            double stageW = SystemStage.ActualWidth > 10 ? SystemStage.ActualWidth : 1600;
            double cx = stageW / 2;
            for (int i = 0; i < consoles.Count; i++)
            {
                int d = i - sysSel;
                if (Math.Abs(d) > 4) continue;
                var item = consoles[i];
                double scale = d == 0 ? 1.35 : Math.Max(0.55, 1.0 - Math.Abs(d) * 0.12);
                double w = 200 * scale, h = 145 * scale;
                var img = new Image { Source = item.Art, Width = w, Height = h, Stretch = Stretch.Uniform, Opacity = d == 0 ? 1 : 0.55 };
                double x = cx + d * 210 - w / 2;
                double y = 150 - h / 2;
                Canvas.SetLeft(img, x);
                Canvas.SetTop(img, y);
                Canvas.SetZIndex(img, 20 - Math.Abs(d));
                SystemStage.Children.Add(img);
            }
        }

        void RenderGames()
        {
            GameListHost.Children.Clear();
            MetaHost.Children.Clear();
            if (currentSystem != null)
            {
                GameSysName.Text = currentSystem.FullName;
                GameSysInfo.Text = currentSystem.InfoLine;
                WatermarkText.Text = currentSystem.Name;
            }
            int favs = games.Count(g => g.Favorite);
            GameCountText.Text = games.Count + (games.Count == 1 ? " Game" : " Games") + (favs > 0 ? "   ★ " + favs : "");

            if (games.Count == 0)
            {
                MediaShot.Source = null;
                MediaBox.Source = null;
                BoxFrame.Visibility = Visibility.Collapsed;
                MediaFallback.Visibility = Visibility.Visible;
                MediaFallback.Text = "No games found for this system.";
                DescText.Text = "Add matching ROM files to a ROM folder, then press B to return.";
                return;
            }

            gameSel = Math.Max(0, Math.Min(games.Count - 1, gameSel));
            int window = 11;
            int start = Math.Max(0, Math.Min(gameSel - window / 2, Math.Max(0, games.Count - window)));
            int end = Math.Min(games.Count, start + window);
            for (int i = start; i < end; i++)
            {
                var g = games[i];
                bool sel = i == gameSel;
                var row = new Border
                {
                    Background = sel ? theme.Brush(theme.Selector) : new SolidColorBrush(Colors.Transparent),
                    Padding = new Thickness(12, 7, 12, 7),
                    Margin = new Thickness(0, 1, 0, 1)
                };
                var line = new StackPanel { Orientation = Orientation.Horizontal };
                line.Children.Add(new TextBlock
                {
                    Text = g.Favorite ? "★" : "☆",
                    FontSize = 20,
                    Width = 28,
                    Foreground = sel ? theme.Brush(theme.SelectorText) : theme.Brush(theme.Muted),
                    FontFamily = theme.BodyFamily
                });
                line.Children.Add(new TextBlock
                {
                    Text = g.Title,
                    FontSize = 22,
                    Foreground = sel ? theme.Brush(theme.SelectorText) : theme.Brush(theme.Muted),
                    FontFamily = theme.BodyFamily,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                row.Child = line;
                GameListHost.Children.Add(row);
            }

            var cur = games[gameSel];
            MediaShot.Source = cur.Screenshot ?? cur.Art;
            MediaBox.Source = cur.Art;
            bool hasMedia = cur.Screenshot != null || cur.Art != null;
            MediaFallback.Visibility = hasMedia ? Visibility.Collapsed : Visibility.Visible;
            MediaFallback.Text = cur.Title;
            BoxFrame.Visibility = cur.Art != null && cur.Screenshot != null ? Visibility.Visible : Visibility.Collapsed;
            DescText.Text = cur.DescriptionOrFallback;

            AddMeta("Rating", cur.RatingText);
            AddMeta("Released", cur.Meta(cur.ReleaseDate));
            AddMeta("Players", cur.Meta(cur.Players));
            AddMeta("Genre", cur.Meta(cur.Genre));
            AddMeta("Developer", cur.Meta(cur.Developer));
            AddMeta("Publisher", cur.Meta(cur.Publisher));
            AddMeta("Last Played", cur.LastPlayedText);
            AddMeta("Play Count", cur.PlayCountText);
        }

        void AddMeta(string label, string value)
        {
            var box = new Border
            {
                Background = theme.Brush(theme.Panel),
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(10, 8, 10, 8)
            };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 14,
                Foreground = theme.Brush(theme.PanelLabel),
                FontFamily = theme.BodyFamily,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = value,
                FontSize = 18,
                Foreground = theme.Brush(theme.Primary),
                FontFamily = theme.BodyFamily,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            });
            box.Child = sp;
            MetaHost.Children.Add(box);
        }

        async Task ScrapeAsync(List<Game> list)
        {
            var work = list.ToList();
            int total = work.Count, done = 0, hit = 0;
            if (total == 0) { Status.Text = "Nothing to scrape"; return; }
            await Task.WhenAll(work.Select(async g =>
            {
                if (await Scraper.FetchArtAsync(g)) hit++;
                done++;
                Status.Text = "Scraping art " + done + "/" + total + " (" + hit + " found)";
            }));
            Status.Text = total + " games, " + hit + " with art";
        }

        // ---------- help bar ----------
        void RenderHelp()
        {
            HelpHost.Children.Clear();
            if (!AppSettings.ShowHelpBar) return;
            if (menu != MenuMode.None)
            {
                AddHelp("≡", "Menu", theme.Primary);
                AddHelp("A", "Select", Color.FromArgb(255, 0x3D, 0xDC, 0x84));
                AddHelp("B", "Back", Color.FromArgb(255, 0xE0, 0x4F, 0x5F));
                return;
            }
            if (mediaOpen)
            {
                AddHelp("B", "Close", Color.FromArgb(255, 0xE0, 0x4F, 0x5F));
                return;
            }
            if (screensaverOn)
            {
                AddHelp("A", "Launch", Color.FromArgb(255, 0x3D, 0xDC, 0x84));
                AddHelp("B", "Close", Color.FromArgb(255, 0xE0, 0x4F, 0x5F));
                return;
            }
            if (view == ViewMode.Systems)
            {
                AddHelp("≡", "Menu", theme.Primary);
                AddHelp("A", "Select", Color.FromArgb(255, 0x3D, 0xDC, 0x84));
                AddHelp("X", "Screensaver", Color.FromArgb(255, 0x4C, 0x8D, 0xFF));
            }
            else
            {
                AddHelp("☰", "Options", theme.Primary);
                AddHelp("≡", "Menu", theme.Primary);
                AddHelp("A", "Select", Color.FromArgb(255, 0x3D, 0xDC, 0x84));
                AddHelp("B", "Back", Color.FromArgb(255, 0xE0, 0x4F, 0x5F));
                AddHelp("X", "View Media", Color.FromArgb(255, 0x4C, 0x8D, 0xFF));
                AddHelp("Y", "Favorites", Color.FromArgb(255, 0xF2, 0xC9, 0x4C));
            }
        }

        void AddHelp(string button, string label, Color color)
        {
            var chip = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 0, 14, 0) };
            chip.Children.Add(new Border
            {
                Width = 28, Height = 28, CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(color),
                Child = new TextBlock
                {
                    Text = button, FontSize = 14, FontWeight = Windows.UI.Text.FontWeights.Bold,
                    Foreground = new SolidColorBrush(Colors.Black),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                }
            });
            chip.Children.Add(new TextBlock
            {
                Text = label, FontSize = 18, Margin = new Thickness(8, 0, 0, 0),
                Foreground = theme.Brush(theme.Primary), FontFamily = theme.BodyFamily,
                VerticalAlignment = VerticalAlignment.Center
            });
            HelpHost.Children.Add(chip);
        }

        // ---------- menus ----------
        void OpenMenu(MenuMode mode)
        {
            menu = mode;
            menuSel = 0;
            MenuOverlay.Visibility = Visibility.Visible;
            RenderMenu();
            RenderHelp();
        }

        void CloseMenu()
        {
            menu = MenuMode.None;
            MenuOverlay.Visibility = Visibility.Collapsed;
            RenderHelp();
            Focus(FocusState.Programmatic);
        }

        void RenderMenu()
        {
            MenuHost.Children.Clear();
            menuItems.Clear();
            switch (menu)
            {
                case MenuMode.Main:
                    MenuTitle.Text = "MAIN MENU";
                    menuItems.AddRange(new[] { "SCRAPER", "UI SETTINGS", "ROM FOLDERS", "RESET EMULATORS", "CLOSE" });
                    break;
                case MenuMode.UiSettings:
                    MenuTitle.Text = "UI SETTINGS";
                    menuItems.Add("THEME");
                    menuItems.Add("HELP BAR");
                    menuItems.Add("BACK");
                    break;
                case MenuMode.Theme:
                    MenuTitle.Text = "THEME";
                    menuItems.Add("CTHULHU");
                    menuItems.Add("LINEAR");
                    menuItems.Add("BACK");
                    break;
                case MenuMode.Scraper:
                    MenuTitle.Text = "SCRAPER";
                    menuItems.Add("SCRAPE THIS SYSTEM");
                    menuItems.Add("SCRAPE ALL SYSTEMS");
                    menuItems.Add("BACK");
                    break;
                case MenuMode.Folders:
                    MenuTitle.Text = "ROM FOLDERS";
                    foreach (var f in folderRows) menuItems.Add("REMOVE  " + f.Label);
                    menuItems.Add("ADD FOLDER");
                    menuItems.Add("BACK");
                    break;
                case MenuMode.Gamelist:
                    MenuTitle.Text = "GAMELIST OPTIONS";
                    menuItems.Add("JUMP TO...");
                    menuItems.Add("SORT BY NAME");
                    menuItems.Add("SCRAPE THIS GAME");
                    menuItems.Add("TOGGLE FAVORITE");
                    menuItems.Add("BACK");
                    break;
                case MenuMode.Jump:
                    MenuTitle.Text = "JUMP TO";
                    foreach (var letter in games.Select(g => LetterOf(g.Title)).Distinct())
                        menuItems.Add(letter);
                    menuItems.Add("BACK");
                    break;
                case MenuMode.Emulator:
                    MenuTitle.Text = "CHOOSE EMULATOR";
                    foreach (var a in emuApps) menuItems.Add(a.DisplayInfo.DisplayName);
                    menuItems.Add("CANCEL");
                    break;
            }
            if (menuSel >= menuItems.Count) menuSel = Math.Max(0, menuItems.Count - 1);
            for (int i = 0; i < menuItems.Count; i++)
            {
                bool sel = i == menuSel;
                string label = menuItems[i];
                if (menu == MenuMode.UiSettings && label == "THEME")
                    label = "THEME                          " + theme.DisplayName.ToUpperInvariant();
                if (menu == MenuMode.UiSettings && label == "HELP BAR")
                    label = "HELP BAR                       " + (AppSettings.ShowHelpBar ? "ON" : "OFF");
                if (menu == MenuMode.Theme && ((label == "CTHULHU" && AppSettings.IsCthulhu) || (label == "LINEAR" && !AppSettings.IsCthulhu)))
                    label = label + "   ✓";
                var row = new Border
                {
                    Background = sel ? theme.Brush(theme.Selector) : new SolidColorBrush(Colors.Transparent),
                    Padding = new Thickness(18, 12, 18, 12)
                };
                row.Child = new TextBlock
                {
                    Text = label,
                    FontSize = 22,
                    FontFamily = theme.BodyFamily,
                    Foreground = sel ? theme.Brush(theme.SelectorText) : theme.Brush(theme.Primary)
                };
                MenuHost.Children.Add(row);
            }
            MenuFooter.Text = "Dreamlands";
        }

        static string LetterOf(string title)
        {
            if (string.IsNullOrEmpty(title)) return "#";
            char c = char.ToUpperInvariant(title[0]);
            return char.IsLetter(c) ? c.ToString() : "#";
        }

        async Task ActivateMenuAsync()
        {
            if (menuItems.Count == 0) return;
            string item = menuItems[menuSel];
            switch (menu)
            {
                case MenuMode.Main:
                    if (item == "SCRAPER") OpenMenu(MenuMode.Scraper);
                    else if (item == "UI SETTINGS") OpenMenu(MenuMode.UiSettings);
                    else if (item == "ROM FOLDERS") await OpenFoldersAsync();
                    else if (item == "RESET EMULATORS")
                    {
                        Emulators.Clear();
                        Status.Text = "Emulator choices cleared. You will be asked again on next launch.";
                        CloseMenu();
                    }
                    else CloseMenu();
                    break;
                case MenuMode.UiSettings:
                    if (item == "THEME") OpenMenu(MenuMode.Theme);
                    else if (item == "HELP BAR")
                    {
                        AppSettings.ShowHelpBar = !AppSettings.ShowHelpBar;
                        HelpBar.Visibility = AppSettings.ShowHelpBar ? Visibility.Visible : Visibility.Collapsed;
                        RenderMenu();
                        RenderHelp();
                    }
                    else OpenMenu(MenuMode.Main);
                    break;
                case MenuMode.Theme:
                    if (item.StartsWith("CTHULHU")) await SetThemeAsync(AppSettings.ThemeCthulhu);
                    else if (item.StartsWith("LINEAR")) await SetThemeAsync(AppSettings.ThemeLinear);
                    OpenMenu(MenuMode.UiSettings);
                    break;
                case MenuMode.Scraper:
                    CloseMenu();
                    if (item == "SCRAPE THIS SYSTEM") await ScrapeAsync(view == ViewMode.Games ? games : allGames);
                    else if (item == "SCRAPE ALL SYSTEMS") await ScrapeAsync(allGames);
                    if (view == ViewMode.Games) RenderGames();
                    break;
                case MenuMode.Folders:
                    if (item == "ADD FOLDER")
                    {
                        if (await Library.PickFolderAsync()) await RefreshAsync();
                        await OpenFoldersAsync();
                    }
                    else if (item == "BACK") OpenMenu(MenuMode.Main);
                    else if (item.StartsWith("REMOVE  "))
                    {
                        int idx = menuSel;
                        if (idx >= 0 && idx < folderRows.Count)
                        {
                            Library.RemoveFolder(folderRows[idx].Token);
                            await RefreshAsync();
                            await OpenFoldersAsync();
                        }
                    }
                    break;
                case MenuMode.Gamelist:
                    if (item == "JUMP TO...") OpenMenu(MenuMode.Jump);
                    else if (item == "SORT BY NAME")
                    {
                        games.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
                        gameSel = 0;
                        CloseMenu();
                        RenderGames();
                    }
                    else if (item == "SCRAPE THIS GAME" && games.Count > 0)
                    {
                        CloseMenu();
                        await Scraper.FetchArtAsync(games[gameSel]);
                        RenderGames();
                    }
                    else if (item == "TOGGLE FAVORITE" && games.Count > 0)
                    {
                        AppSettings.ToggleFavorite(games[gameSel]);
                        CloseMenu();
                        RenderGames();
                    }
                    else CloseMenu();
                    break;
                case MenuMode.Jump:
                    if (item == "BACK") OpenMenu(MenuMode.Gamelist);
                    else
                    {
                        int idx = games.FindIndex(g => LetterOf(g.Title) == item);
                        if (idx >= 0) gameSel = idx;
                        CloseMenu();
                        RenderGames();
                    }
                    break;
                case MenuMode.Emulator:
                    if (item == "CANCEL" || pendingLaunch == null)
                    {
                        typedPfn = "";
                        pendingLaunch = null;
                        CloseMenu();
                    }
                    else
                    {
                        typedPfn = emuApps[menuSel].PackageFamilyName;
                        CloseMenu();
                    }
                    break;
            }
        }

        async Task OpenFoldersAsync()
        {
            folderRows.Clear();
            foreach (var it in await Library.ListFoldersAsync())
                folderRows.Add(new FolderRow { Token = it.Key, Label = it.Value });
            OpenMenu(MenuMode.Folders);
        }

        // ---------- input ----------
        void Page_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (HandleKey(e.Key)) e.Handled = true;
        }

        bool HandleBack()
        {
            if (mediaOpen) { CloseMedia(); return true; }
            if (screensaverOn) { StopScreensaver(); return true; }
            if (menu != MenuMode.None)
            {
                if (menu == MenuMode.Main) CloseMenu();
                else if (menu == MenuMode.UiSettings || menu == MenuMode.Scraper || menu == MenuMode.Folders) OpenMenu(MenuMode.Main);
                else if (menu == MenuMode.Theme) OpenMenu(MenuMode.UiSettings);
                else if (menu == MenuMode.Jump) OpenMenu(MenuMode.Gamelist);
                else CloseMenu();
                return true;
            }
            if (view == ViewMode.Games) { ShowSystems(); return true; }
            return false;
        }

        bool HandleKey(VirtualKey k)
        {
            if (mediaOpen)
            {
                if (k == VirtualKey.Escape || k == VirtualKey.GamepadB || k == VirtualKey.GamepadX) { CloseMedia(); return true; }
                return true;
            }
            if (screensaverOn)
            {
                if (k == VirtualKey.GamepadA || k == VirtualKey.Enter) { StopScreensaver(); if (games.Count > 0) _ = LaunchAsync(games[Math.Max(0, gameSel)]); return true; }
                if (k == VirtualKey.Left || k == VirtualKey.GamepadDPadLeft) { ShowRandomScreensaver(); return true; }
                if (k == VirtualKey.Right || k == VirtualKey.GamepadDPadRight) { ShowRandomScreensaver(); return true; }
                StopScreensaver();
                return true;
            }
            if (menu != MenuMode.None) return HandleMenuKey(k);

            if (k == VirtualKey.GamepadMenu || k == VirtualKey.Escape) { OpenMenu(MenuMode.Main); return true; }

            if (view == ViewMode.Systems)
            {
                if (IsLeft(k)) { MoveSystem(-1); return true; }
                if (IsRight(k)) { MoveSystem(1); return true; }
                if (k == VirtualKey.GamepadLeftShoulder) { MoveSystem(-1); return true; }
                if (k == VirtualKey.GamepadRightShoulder) { MoveSystem(1); return true; }
                if (k == VirtualKey.GamepadLeftTrigger) { sysSel = 0; RenderSystems(true); return true; }
                if (k == VirtualKey.GamepadRightTrigger) { sysSel = Math.Max(0, consoles.Count - 1); RenderSystems(true); return true; }
                if (k == VirtualKey.GamepadA || k == VirtualKey.Enter)
                {
                    if (consoles.Count > 0) EnterSystem(consoles[sysSel]);
                    return true;
                }
                if (k == VirtualKey.GamepadX) { StartScreensaver(); return true; }
                return false;
            }

            if (k == VirtualKey.GamepadView) { OpenMenu(MenuMode.Gamelist); return true; }
            if (IsUp(k)) { MoveGame(-1); return true; }
            if (IsDown(k)) { MoveGame(1); return true; }
            if (k == VirtualKey.GamepadLeftShoulder) { MoveGame(-10); return true; }
            if (k == VirtualKey.GamepadRightShoulder) { MoveGame(10); return true; }
            if (k == VirtualKey.GamepadLeftTrigger) { gameSel = 0; RenderGames(); return true; }
            if (k == VirtualKey.GamepadRightTrigger) { gameSel = Math.Max(0, games.Count - 1); RenderGames(); return true; }
            if (k == VirtualKey.GamepadA || k == VirtualKey.Enter)
            {
                if (games.Count > 0) _ = LaunchAsync(games[gameSel]);
                return true;
            }
            if (k == VirtualKey.GamepadB || k == VirtualKey.Back) { ShowSystems(); return true; }
            if (k == VirtualKey.GamepadY && games.Count > 0) { AppSettings.ToggleFavorite(games[gameSel]); RenderGames(); return true; }
            if (k == VirtualKey.GamepadX) { OpenMedia(); return true; }
            return false;
        }

        bool HandleMenuKey(VirtualKey k)
        {
            if (IsUp(k)) { menuSel = Math.Max(0, menuSel - 1); RenderMenu(); return true; }
            if (IsDown(k)) { menuSel = Math.Min(menuItems.Count - 1, menuSel + 1); RenderMenu(); return true; }
            if (k == VirtualKey.GamepadA || k == VirtualKey.Enter) { _ = ActivateMenuAsync(); return true; }
            if (k == VirtualKey.GamepadB || k == VirtualKey.Escape || k == VirtualKey.GamepadMenu) { HandleBack(); return true; }
            if (menu == MenuMode.UiSettings && (IsLeft(k) || IsRight(k)))
            {
                if (menuItems[menuSel] == "THEME")
                {
                    _ = SetThemeAsync(AppSettings.IsCthulhu ? AppSettings.ThemeLinear : AppSettings.ThemeCthulhu);
                    RenderMenu();
                    return true;
                }
                if (menuItems[menuSel] == "HELP BAR")
                {
                    AppSettings.ShowHelpBar = !AppSettings.ShowHelpBar;
                    HelpBar.Visibility = AppSettings.ShowHelpBar ? Visibility.Visible : Visibility.Collapsed;
                    RenderMenu();
                    RenderHelp();
                    return true;
                }
            }
            return true;
        }

        static bool IsLeft(VirtualKey k) => k == VirtualKey.Left || k == VirtualKey.GamepadDPadLeft || k == VirtualKey.GamepadLeftThumbstickLeft;
        static bool IsRight(VirtualKey k) => k == VirtualKey.Right || k == VirtualKey.GamepadDPadRight || k == VirtualKey.GamepadLeftThumbstickRight;
        static bool IsUp(VirtualKey k) => k == VirtualKey.Up || k == VirtualKey.GamepadDPadUp || k == VirtualKey.GamepadLeftThumbstickUp;
        static bool IsDown(VirtualKey k) => k == VirtualKey.Down || k == VirtualKey.GamepadDPadDown || k == VirtualKey.GamepadLeftThumbstickDown;

        void MoveSystem(int by)
        {
            if (consoles.Count == 0) return;
            sysSel = Math.Max(0, Math.Min(consoles.Count - 1, sysSel + by));
            RenderSystems(true);
        }

        void MoveGame(int by)
        {
            if (games.Count == 0) return;
            gameSel = Math.Max(0, Math.Min(games.Count - 1, gameSel + by));
            RenderGames();
        }

        // ---------- media / screensaver ----------
        void OpenMedia()
        {
            if (games.Count == 0) return;
            var g = games[gameSel];
            MediaViewerImage.Source = g.Screenshot ?? g.Art;
            MediaViewer.Visibility = Visibility.Visible;
            mediaOpen = true;
            RenderHelp();
        }

        void CloseMedia()
        {
            mediaOpen = false;
            MediaViewer.Visibility = Visibility.Collapsed;
            RenderHelp();
        }

        void StartScreensaver()
        {
            screensaverOn = true;
            Screensaver.Visibility = Visibility.Visible;
            ShowRandomScreensaver();
            screensaverTimer.Start();
            RenderHelp();
        }

        void StopScreensaver()
        {
            screensaverOn = false;
            screensaverTimer.Stop();
            Screensaver.Visibility = Visibility.Collapsed;
            RenderHelp();
        }

        void ShowRandomScreensaver()
        {
            var pool = allGames.Where(game => game.DisplayArt != null).ToList();
            if (pool.Count == 0) pool = allGames;
            if (pool.Count == 0)
            {
                ScreensaverTitle.Text = "No games to display";
                ScreensaverImage.Source = null;
                return;
            }
            var pick = pool[new Random().Next(pool.Count)];
            ScreensaverImage.Source = pick.DisplayArt;
            ScreensaverTitle.Text = pick.Title;
        }

        // ---------- launching ----------
        async Task LaunchAsync(Game g)
        {
            var pfn = Emulators.Get(g.System);
            if (string.IsNullOrEmpty(pfn))
            {
                pfn = await PickEmulatorAsync(g);
                if (string.IsNullOrEmpty(pfn)) return;
                Emulators.Set(g.System, pfn);
            }
            bool ok = await Launcher.LaunchFileAsync(g.File, new LauncherOptions { TargetApplicationPackageFamilyName = pfn });
            if (ok) AppSettings.RecordPlay(g);
            Status.Text = ok ? "Launched " + g.Title : "The emulator refused " + g.Title + ". Try Reset Emulators.";
            if (view == ViewMode.Games) RenderGames();
            Focus(FocusState.Programmatic);
        }

        async Task<string> PickEmulatorAsync(Game g)
        {
            try { emuApps = await Launcher.FindFileHandlersAsync(g.File.FileType); }
            catch { emuApps = new List<AppInfo>(); }
            pendingLaunch = g;
            typedPfn = "";
            if (emuApps.Count == 0)
            {
                Status.Text = "No emulator found for " + g.File.FileType + ". Install one, then launch again.";
                pendingLaunch = null;
                return null;
            }
            OpenMenu(MenuMode.Emulator);
            while (menu == MenuMode.Emulator) await Task.Delay(50);
            pendingLaunch = null;
            return string.IsNullOrEmpty(typedPfn) ? null : typedPfn;
        }
    }
}
