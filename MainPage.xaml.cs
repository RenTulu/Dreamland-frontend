using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Dreamlands.Models;
using Dreamlands.Services;
using Windows.ApplicationModel;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Markup;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;
using Windows.UI.Xaml.Shapes;

namespace Dreamlands
{
    // ---------- 3D cards ----------
    internal abstract class CoverCard : Grid
    {
        protected static readonly Brush Dim = new SolidColorBrush(Color.FromArgb(255, 0x1F, 0x5C, 0x4A));
        protected static readonly Brush Glow = new SolidColorBrush(Color.FromArgb(255, 0x6F, 0xE0, 0xB5));

        public readonly PlaneProjection Proj = new PlaneProjection();
        protected readonly Border Frame = new Border();

        protected CoverCard(double w, double h)
        {
            Width = w;
            Height = h;
            Projection = Proj;
            Frame.Background = new SolidColorBrush(Color.FromArgb(255, 0x0E, 0x1C, 0x19));
            Frame.BorderBrush = Dim;
            Frame.BorderThickness = new Thickness(2);
            Children.Add(Frame);
        }

        Storyboard bob;

        public virtual void Detach() { StopBob(); }

        void StopBob()
        {
            if (bob == null) return;
            bob.Stop();
            bob = null;
            Proj.GlobalOffsetY = 0;
        }

        public void SetFocused(bool f)
        {
            Frame.BorderBrush = f ? Glow : Dim;
            Frame.BorderThickness = new Thickness(f ? 4 : 2);

            // The selected cover gently floats up and down.
            if (f && bob == null)
            {
                var a = new DoubleAnimation
                {
                    From = 0, To = -12,
                    Duration = TimeSpan.FromSeconds(1.6),
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                Storyboard.SetTarget(a, Proj);
                Storyboard.SetTargetProperty(a, "GlobalOffsetY");
                bob = new Storyboard();
                bob.Children.Add(a);
                bob.Begin();
            }
            else if (!f) StopBob();
        }
    }

    internal sealed class GameCard : CoverCard
    {
        readonly Game game;
        readonly Image img = new Image { Stretch = Stretch.Uniform };

        public GameCard(Game g) : base(260, 340)
        {
            game = g;
            var inner = new Grid();
            inner.Children.Add(new TextBlock
            {
                Text = g.Title,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(16),
                FontFamily = new FontFamily("Consolas, Courier New"),
                FontSize = 20,
                Foreground = Glow
            });
            inner.Children.Add(img);
            Frame.Child = inner;
            img.Source = g.Art;
            g.PropertyChanged += OnGameChanged;
        }

        void OnGameChanged(object s, PropertyChangedEventArgs e) => img.Source = game.Art;
        public override void Detach() { base.Detach(); game.PropertyChanged -= OnGameChanged; }
    }

    // The animated Cthulhu art: a moon, four writhing tentacles, and a blinking,
    // glancing eye. Used on every console tile and as the logo in the header.
    internal static class CthulhuScene
    {
        static readonly Random Rnd = new Random();
        static Color C(byte r, byte g, byte b) => Color.FromArgb(255, r, g, b);
        static Brush Teal => new SolidColorBrush(C(0x6F, 0xE0, 0xB5));
        static Brush Dark => new SolidColorBrush(C(0x05, 0x0A, 0x0A));

        static void Animate(Storyboard sb, Timeline t, DependencyObject target, string prop)
        {
            Storyboard.SetTarget(t, target);
            Storyboard.SetTargetProperty(t, prop);
            sb.Children.Add(t);
        }

        static LinearDoubleKeyFrame Key(double sec, double v) =>
            new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(sec)), Value = v };

        // silhouette may be null (header logo has no console). Returns a 220x160 canvas.
        public static Canvas Build(ImageSource silhouette, double eyeX, double eyeY, double eyeScale, out Storyboard storyboard)
        {
            var sb = new Storyboard();
            var cv = new Canvas
            {
                Width = 220,
                Height = 160,
                Clip = new RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, 220, 160) }
            };
            cv.Children.Add(new Rectangle { Width = 220, Height = 160, Fill = new SolidColorBrush(C(0x07, 0x10, 0x0F)) });

            var moon = new Ellipse
            {
                Width = 124, Height = 124,
                Fill = new SolidColorBrush(C(0x0E, 0x1C, 0x19)),
                Stroke = new SolidColorBrush(C(0x1F, 0x5C, 0x4A)),
                StrokeThickness = 2
            };
            Canvas.SetLeft(moon, 48);
            Canvas.SetTop(moon, 18);
            cv.Children.Add(moon);

            AddTentacle(cv, sb, "M0,152 C30,142 20,104 50,98 C72,94 78,72 62,60", 0, 152);
            AddTentacle(cv, sb, "M220,152 C190,142 200,104 170,98 C148,94 142,72 158,60", 220, 152);
            AddTentacle(cv, sb, "M0,112 C18,108 26,88 12,76", 0, 112);
            AddTentacle(cv, sb, "M220,112 C202,108 194,88 208,76", 220, 112);

            if (silhouette != null)
                cv.Children.Add(new Image { Source = silhouette, Width = 220, Height = 160, Stretch = Stretch.Fill });

            AddEye(cv, sb, eyeX, eyeY, eyeScale);
            storyboard = sb;
            return cv;
        }

        // Tiny parser for the "M x,y C x1,y1 x2,y2 x3,y3 ..." paths used by the tentacles.
        static Geometry ParsePath(string d)
        {
            var t = d.Replace(",", " ").Replace("M", " M ").Replace("C", " C ")
                     .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            double N(int i) => double.Parse(t[i], System.Globalization.CultureInfo.InvariantCulture);
            var fig = new PathFigure();
            int k = 0;
            while (k < t.Length)
            {
                if (t[k] == "M")
                {
                    fig.StartPoint = new Windows.Foundation.Point(N(k + 1), N(k + 2));
                    k += 3;
                }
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

        static void AddTentacle(Canvas cv, Storyboard sb, string data, double px, double py)
        {
            var rot = new RotateTransform { CenterX = px, CenterY = py };
            var group = new Canvas { RenderTransform = rot };
            group.Children.Add(new Path
            {
                Data = ParsePath(data),
                Stroke = new SolidColorBrush(C(0x1F, 0x5C, 0x4A)),
                StrokeThickness = 9,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            group.Children.Add(new Path // thin bright highlight so the tentacle pops
            {
                Data = ParsePath(data),
                Stroke = new SolidColorBrush(C(0x3F, 0xBF, 0x98)),
                StrokeThickness = 2,
                Opacity = 0.55,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            cv.Children.Add(group);

            double secs = 2.4 + Rnd.NextDouble() * 1.8;
            Animate(sb, new DoubleAnimation
            {
                From = -7, To = 7,
                Duration = TimeSpan.FromSeconds(secs),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            }, rot, "Angle");
        }

        static void AddEye(Canvas cv, Storyboard sb, double cx, double cy, double k)
        {
            double w = 34 * k, h = 18 * k;

            // Pulsing glow behind the eye.
            var glow = new Ellipse { Width = w * 1.9, Height = h * 2.2, Fill = Teal, Opacity = 0.1 };
            Canvas.SetLeft(glow, cx - w * 0.95);
            Canvas.SetTop(glow, cy - h * 1.1);
            cv.Children.Add(glow);
            Animate(sb, new DoubleAnimation
            {
                From = 0.06, To = 0.4,
                Duration = TimeSpan.FromSeconds(1.7),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            }, glow, "Opacity");

            var blink = new ScaleTransform();
            var eye = new Grid { Width = w, Height = h, RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5), RenderTransform = blink };
            eye.Children.Add(new Ellipse { Fill = Dark, Stroke = Teal, StrokeThickness = 2 });

            var look = new TranslateTransform();
            var iris = new Grid
            {
                Width = 12 * k, Height = 12 * k,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransform = look
            };
            iris.Children.Add(new Ellipse { Fill = Teal });
            iris.Children.Add(new Rectangle
            {
                Width = 3 * k, Height = 11 * k, Fill = Dark,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            eye.Children.Add(iris);
            Canvas.SetLeft(eye, cx - w / 2);
            Canvas.SetTop(eye, cy - h / 2);
            cv.Children.Add(eye);

            // Blink every few seconds.
            var b = new DoubleAnimationUsingKeyFrames
            {
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromSeconds(Rnd.NextDouble() * 3)
            };
            b.KeyFrames.Add(Key(3.2, 1));
            b.KeyFrames.Add(Key(3.3, 0.08));
            b.KeyFrames.Add(Key(3.42, 1));
            b.KeyFrames.Add(Key(4.4, 1));
            Animate(sb, b, blink, "ScaleY");

            // Glance left, then right, then back to centre.
            var g = new DoubleAnimationUsingKeyFrames
            {
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromSeconds(Rnd.NextDouble() * 4)
            };
            g.KeyFrames.Add(Key(2.0, 0));
            g.KeyFrames.Add(Key(2.6, -4 * k));
            g.KeyFrames.Add(Key(4.0, -4 * k));
            g.KeyFrames.Add(Key(4.6, 4 * k));
            g.KeyFrames.Add(Key(5.8, 4 * k));
            g.KeyFrames.Add(Key(6.4, 0));
            g.KeyFrames.Add(Key(7.5, 0));
            Animate(sb, g, look, "X");
        }
    }

    internal sealed class ConsoleCard : CoverCard
    {
        readonly Storyboard sb;

        public ConsoleCard(ConsoleItem c) : base(300, 218)
        {
            Frame.Background = new SolidColorBrush(Color.FromArgb(255, 0x07, 0x10, 0x0F));
            var scene = CthulhuScene.Build(c.Art, 110, 24, 1.0, out sb);
            Frame.Child = new Viewbox { Child = scene, Stretch = Stretch.Uniform, Margin = new Thickness(4) };
            Loaded += (s, e) => sb.Begin();
        }

        public override void Detach() { base.Detach(); sb.Stop(); }
    }

    // ---------- 3D carousel (used for both the console and the game screens) ----------
    internal sealed class Carousel3D
    {
        // If the side covers lean the wrong way on your Xbox, change this to -55.
        const double Tilt = 55;
        const int Reach = 6; // covers shown on each side of the selected one

        readonly Grid stage;
        readonly double gap, step;
        readonly Dictionary<int, CoverCard> live = new Dictionary<int, CoverCard>();
        Func<int, CoverCard> make;
        int count;

        public int Sel { get; private set; }
        public event Action SelectionChanged;
        public event Action<int> Activated;

        public Carousel3D(Grid stage, double firstGap, double stepGap)
        {
            this.stage = stage;
            gap = firstGap;
            step = stepGap;
        }

        public void Load(int n, Func<int, CoverCard> factory)
        {
            Clear();
            count = n;
            make = factory;
            Sel = 0;
            Update(false);
        }

        public void Clear()
        {
            foreach (var c in live.Values) c.Detach();
            live.Clear();
            stage.Children.Clear();
            count = 0;
        }

        void Targets(int d, out double x, out double rot, out double z, out double op)
        {
            int a = Math.Abs(d), s = Math.Sign(d);
            x = d == 0 ? 0 : s * (gap + (a - 1) * step);
            rot = d == 0 ? 0 : s * -Tilt;
            z = d == 0 ? 140 : -60 - a * 30;
            op = Math.Max(0, 1 - a * 0.16);
        }

        void PlaceNow(CoverCard c, int d)
        {
            Targets(d, out var x, out var rot, out var z, out var op);
            c.Proj.GlobalOffsetX = x;
            c.Proj.RotationY = rot;
            c.Proj.GlobalOffsetZ = z;
            c.Opacity = op;
            Canvas.SetZIndex(c, 100 - Math.Abs(d));
        }

        static void Anim(Storyboard sb, DependencyObject target, string prop, double to)
        {
            var a = new DoubleAnimation
            {
                To = to,
                Duration = TimeSpan.FromMilliseconds(260),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(a, target);
            Storyboard.SetTargetProperty(a, prop);
            sb.Children.Add(a);
        }

        public void Update(bool animate)
        {
            if (count == 0) { SelectionChanged?.Invoke(); return; }

            Sel = Math.Max(0, Math.Min(count - 1, Sel));
            var keep = new HashSet<int>();
            var sb = new Storyboard();

            for (int i = Math.Max(0, Sel - Reach); i <= Math.Min(count - 1, Sel + Reach); i++)
            {
                keep.Add(i);
                int d = i - Sel;
                if (!live.TryGetValue(i, out var c))
                {
                    c = make(i);
                    int idx = i;
                    c.Tapped += (s, e) => OnTapped(idx);
                    live[i] = c;
                    stage.Children.Add(c);
                    PlaceNow(c, animate ? d + Math.Sign(d) : d); // new covers slide in from the edge
                }

                if (animate)
                {
                    Targets(d, out var x, out var rot, out var z, out var op);
                    Anim(sb, c.Proj, "GlobalOffsetX", x);
                    Anim(sb, c.Proj, "RotationY", rot);
                    Anim(sb, c.Proj, "GlobalOffsetZ", z);
                    Anim(sb, c, "Opacity", op);
                }
                else PlaceNow(c, d);

                Canvas.SetZIndex(c, 100 - Math.Abs(d));
                c.SetFocused(d == 0);
            }

            foreach (var k in live.Keys.Where(k => !keep.Contains(k)).ToList())
            {
                live[k].Detach();
                stage.Children.Remove(live[k]);
                live.Remove(k);
            }

            if (animate) sb.Begin();
            SelectionChanged?.Invoke();
        }

        void Move(int by)
        {
            if (count == 0) return;
            int next = Math.Max(0, Math.Min(count - 1, Sel + by));
            if (next == Sel) return;
            Sel = next;
            Update(true);
        }

        void OnTapped(int idx)
        {
            if (idx == Sel) Activated?.Invoke(idx);
            else { Sel = idx; Update(true); }
        }

        // Returns true if the key was used.
        public bool HandleKey(VirtualKey k)
        {
            switch (k)
            {
                case VirtualKey.Left:
                case VirtualKey.GamepadDPadLeft:
                case VirtualKey.GamepadLeftThumbstickLeft:
                    Move(-1); return true;
                case VirtualKey.Right:
                case VirtualKey.GamepadDPadRight:
                case VirtualKey.GamepadLeftThumbstickRight:
                    Move(1); return true;
                case VirtualKey.GamepadLeftShoulder: Move(-10); return true;
                case VirtualKey.GamepadRightShoulder: Move(10); return true;
                case VirtualKey.Enter:
                case VirtualKey.GamepadA:
                    if (count > 0) Activated?.Invoke(Sel);
                    return true;
                default: return false; // up/down fall through to the header buttons
            }
        }
    }

    public sealed partial class MainPage : Page
    {
        readonly List<ConsoleItem> consoles = new List<ConsoleItem>();
        readonly List<Game> allGames = new List<Game>();
        readonly List<Game> games = new List<Game>();     // games of the console being browsed
        readonly Carousel3D consoleCar, gameCar;
        readonly Storyboard logoSb;
        bool inGames;

        public MainPage()
        {
            InitializeComponent();
            Library.Systems[".scummvm"] = "ScummVM"; // ScummVM hook files show up under the ScummVM tab
            LogoHost.Child = CthulhuScene.Build(null, 110, 80, 2.2, out logoSb); // animated Cthulhu logo in the header

            consoleCar = new Carousel3D(ConsoleStage, 290, 120);
            gameCar = new Carousel3D(Stage, 230, 95);

            consoleCar.SelectionChanged += () =>
            {
                if (consoles.Count == 0) { ConsoleTitle.Text = ""; ConsoleSub.Text = ""; return; }
                var c = consoles[consoleCar.Sel];
                ConsoleTitle.Text = c.Name;
                ConsoleSub.Text = $"{c.CountText}   {consoleCar.Sel + 1} / {consoles.Count}";
            };
            consoleCar.Activated += i => EnterConsole(consoles[i]);

            gameCar.SelectionChanged += () =>
            {
                if (games.Count == 0) { TitleText.Text = "NO GAMES FOUND"; SubText.Text = "ADD .SCUMMVM GAME FILES TO A ROM FOLDER, THEN PRESS B"; return; }
                TitleText.Text = games[gameCar.Sel].Title.ToUpperInvariant();
                SubText.Text = $"{gameCar.Sel + 1} / {games.Count}";
            };
            gameCar.Activated += i => _ = LaunchAsync(games[i]);

            Ambient.SizeChanged += (s, e) => BuildAmbient();
            Loaded += async (s, e) => { logoSb.Begin(); BuildAmbient(); await RefreshAsync(); };
            SystemNavigationManager.GetForCurrentView().BackRequested += (s, e) =>
            {
                if (inGames) { e.Handled = true; GoBack(); }
            };
        }

        // ---------- ambient animation ----------
        bool ambientBuilt;

        void BuildAmbient()
        {
            if (ambientBuilt || Ambient.ActualWidth < 100 || Ambient.ActualHeight < 100) return;
            ambientBuilt = true;
            double w = Ambient.ActualWidth, h = Ambient.ActualHeight;
            var rnd = new Random();

            // Slowly breathing fog, one green and one purple.
            AddFog(w * 0.02, h * 0.25, 640, Color.FromArgb(255, 0x6F, 0xE0, 0xB5), 0.018, 8);
            AddFog(w * 0.50, h * 0.02, 720, Color.FromArgb(255, 0x7A, 0x3E, 0x9D), 0.026, 11);

            // Bubbles rising from the deep. Change 18 for more or fewer.
            for (int i = 0; i < 18; i++) AddBubble(rnd, w, h);

            Pulse(TitleLogo, 0.7, 2.6);
            Pulse(HeaderSub, 0.45, 1.1);
        }

        void AddFog(double x, double y, double size, Color color, double layerOpacity, double seconds)
        {
            // Stacked circles fake a soft glow (XAML has no blur or radial gradient).
            var fog = new Grid
            {
                Width = size,
                Height = size,
                RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5)
            };
            for (int k = 0; k < 7; k++)
            {
                double inset = size * 0.065 * k;
                fog.Children.Add(new Ellipse
                {
                    Fill = new SolidColorBrush(color),
                    Opacity = layerOpacity,
                    Margin = new Thickness(inset)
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
                    From = 1, To = 1.2,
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
        }

        void AddBubble(Random rnd, double w, double h)
        {
            double size = 4 + rnd.NextDouble() * 10;
            bool purple = rnd.NextDouble() < 0.25;
            var e = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(purple ? Color.FromArgb(255, 0x7A, 0x3E, 0x9D) : Color.FromArgb(255, 0x6F, 0xE0, 0xB5)),
                Opacity = 0.12 + rnd.NextDouble() * 0.25
            };
            var t = new TranslateTransform();
            e.RenderTransform = t;
            Canvas.SetLeft(e, rnd.NextDouble() * w);
            Canvas.SetTop(e, h + 20);
            Ambient.Children.Add(e);

            double rise = 14 + rnd.NextDouble() * 18;
            var up = new DoubleAnimation
            {
                From = 0, To = -(h + 60),
                Duration = TimeSpan.FromSeconds(rise),
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromSeconds(rnd.NextDouble() * rise) // staggered start
            };
            Storyboard.SetTarget(up, t);
            Storyboard.SetTargetProperty(up, "Y");

            var sway = new DoubleAnimation
            {
                From = -14, To = 14,
                Duration = TimeSpan.FromSeconds(3 + rnd.NextDouble() * 3),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Storyboard.SetTarget(sway, t);
            Storyboard.SetTargetProperty(sway, "X");

            var sb = new Storyboard();
            sb.Children.Add(up);
            sb.Children.Add(sway);
            sb.Begin();
        }

        static void Pulse(UIElement el, double min, double seconds)
        {
            var a = new DoubleAnimation
            {
                From = 1, To = min,
                Duration = TimeSpan.FromSeconds(seconds),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Storyboard.SetTarget(a, el);
            Storyboard.SetTargetProperty(a, "Opacity");
            var sb = new Storyboard();
            sb.Children.Add(a);
            sb.Begin();
        }

        static void FadeIn(UIElement el)
        {
            el.Opacity = 0;
            var a = new DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(380) };
            Storyboard.SetTarget(a, el);
            Storyboard.SetTargetProperty(a, "Opacity");
            var sb = new Storyboard();
            sb.Children.Add(a);
            sb.Begin();
        }

        // ---------- library + home screen ----------
        async Task RefreshAsync()
        {
            allGames.Clear();
            allGames.AddRange(await Library.ScanAsync());

            consoles.Clear();
            foreach (var proto in ConsoleItem.Catalog)
            {
                int n = allGames.Count(g => g.System == proto.System);
                if (n == 0 && proto.Id != "scummvm") continue; // the ScummVM tab is always there
                var c = proto.Clone();
                c.CountText = n == 0 ? "NO GAMES YET" : n == 1 ? "1 GAME" : $"{n} GAMES";
                await c.LoadArtAsync();
                consoles.Add(c);
            }

            ShowConsoles();
            Status.Text = allGames.Count == 0 ? "" : $"{allGames.Count} GAMES ON {consoles.Count} SYSTEMS";
        }

        void ShowConsoles()
        {
            inGames = false;
            gameCar.Clear();
            GamesPanel.Visibility = Visibility.Collapsed;
            ConsolePanel.Visibility = Visibility.Visible;
            FadeIn(ConsolePanel);
            HeaderSub.Text = "> SELECT A SYSTEM_";
            EmptyText.Visibility = consoles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            consoleCar.Load(consoles.Count, i => new ConsoleCard(consoles[i]));
            ConsoleHost.Focus(FocusState.Programmatic);
        }

        async void EnterConsole(ConsoleItem c)
        {
            games.Clear();
            games.AddRange(allGames.Where(g => g.System == c.System));
            inGames = true;
            consoleCar.Clear();
            ConsolePanel.Visibility = Visibility.Collapsed;
            GamesPanel.Visibility = Visibility.Visible;
            FadeIn(GamesPanel);
            HeaderSub.Text = "> " + c.Name + "_";
            gameCar.Load(games.Count, i => new GameCard(games[i]));
            StageHost.Focus(FocusState.Programmatic);
            await ScrapeAsync(games);
        }

        void GoBack()
        {
            if (inGames) ShowConsoles();
        }

        async Task ScrapeAsync(List<Game> list)
        {
            var work = list.ToList();
            int total = work.Count, done = 0, hit = 0;
            await Task.WhenAll(work.Select(async g =>
            {
                if (await Scraper.FetchArtAsync(g)) hit++;
                done++;
                Status.Text = $"SCRAPING ART {done}/{total} ({hit} FOUND)";
            }));
            Status.Text = $"{total} GAMES, {hit} WITH ART";
        }

        async void AddFolder_Click(object sender, RoutedEventArgs e)
        {
            if (await Library.PickFolderAsync()) await RefreshAsync();
        }

        // Manage several ROM folders: add as many as you like, remove any.
        async void Folders_Click(object sender, RoutedEventArgs e)
        {
            bool changed = false;
            while (true)
            {
                var items = await Library.ListFoldersAsync();
                var panel = new StackPanel();
                ContentDialog dlg = null;
                bool removed = false;

                if (items.Count == 0)
                    panel.Children.Add(new TextBlock { Text = "No folders yet. Add one to start." });

                foreach (var it in items)
                {
                    var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    row.Children.Add(new TextBlock { Text = it.Value, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
                    var rm = new Button { Content = "Remove", Margin = new Thickness(12, 0, 0, 0) };
                    Grid.SetColumn(rm, 1);
                    string token = it.Key;
                    rm.Click += (s2, e2) => { Library.RemoveFolder(token); removed = true; changed = true; dlg.Hide(); };
                    row.Children.Add(rm);
                    panel.Children.Add(row);
                }

                dlg = new ContentDialog
                {
                    Title = "ROM folders",
                    Content = new ScrollViewer { Content = panel, MaxHeight = 360 },
                    PrimaryButtonText = "Add folder",
                    CloseButtonText = "Done"
                };
                var result = await dlg.ShowAsync();
                if (removed) continue;
                if (result == ContentDialogResult.Primary)
                {
                    if (await Library.PickFolderAsync()) changed = true;
                    continue;
                }
                break;
            }
            if (changed) await RefreshAsync();
        }

        async void Scrape_Click(object sender, RoutedEventArgs e) => await ScrapeAsync(inGames ? games : allGames);

        void ResetEmus_Click(object sender, RoutedEventArgs e)
        {
            Emulators.Clear();
            Status.Text = "EMULATOR CHOICES CLEARED. YOU'LL BE ASKED AGAIN ON NEXT LAUNCH.";
        }

        // ---------- input ----------
        void Console_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (consoleCar.HandleKey(e.Key)) e.Handled = true;
        }

        void Stage_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Escape || e.Key == VirtualKey.GamepadB) { GoBack(); e.Handled = true; return; }
            if (gameCar.HandleKey(e.Key)) e.Handled = true;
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
            Status.Text = ok ? $"SUMMONED {g.Title.ToUpperInvariant()}" : $"THE EMULATOR REFUSED {g.Title.ToUpperInvariant()}. TRY RESET EMULATORS.";
            StageHost.Focus(FocusState.Programmatic);
        }

        async Task<string> PickEmulatorAsync(Game g)
        {
            IReadOnlyList<AppInfo> apps;
            try { apps = await Launcher.FindFileHandlersAsync(g.File.FileType); }
            catch { apps = new List<AppInfo>(); }

            var combo = new ComboBox
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                PlaceholderText = apps.Count > 0 ? "Choose an installed emulator" : "No emulators found"
            };
            foreach (var a in apps) combo.Items.Add(a.DisplayInfo.DisplayName);

            var box = new TextBox { Header = "Or paste a Package Family Name", Margin = new Thickness(0, 12, 0, 0) };
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = $"Which emulator runs {g.ShortSystem}?", Margin = new Thickness(0, 0, 0, 12) });
            panel.Children.Add(combo);
            panel.Children.Add(box);

            var dlg = new ContentDialog { Title = "Choose emulator", Content = panel, PrimaryButtonText = "Save", CloseButtonText = "Cancel" };
            if (await dlg.ShowAsync() != ContentDialogResult.Primary) return null;
            if (!string.IsNullOrWhiteSpace(box.Text)) return box.Text.Trim();
            return combo.SelectedIndex >= 0 ? apps[combo.SelectedIndex].PackageFamilyName : null;
        }
    }
}
