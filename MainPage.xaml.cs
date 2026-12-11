using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Dreamlands.Models;
using Dreamlands.Services;
using Windows.ApplicationModel;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace Dreamlands
{
    public sealed partial class MainPage : Page
    {
        public ObservableCollection<Game> Games { get; } = new ObservableCollection<Game>();

        public MainPage()
        {
            InitializeComponent();
            Loaded += async (s, e) => await RefreshAsync();
        }

        async Task RefreshAsync()
        {
            Games.Clear();
            foreach (var g in await Library.ScanAsync()) Games.Add(g);
            Status.Text = Games.Count == 0 ? "Awaken the deep: add a ROM folder." : $"{Games.Count} games";
            await ScrapeAsync();
            Grid.Focus(FocusState.Programmatic);
        }

        async Task ScrapeAsync()
        {
            int total = Games.Count, done = 0, hit = 0;
            await Task.WhenAll(Games.ToList().Select(async g =>
            {
                if (await Scraper.FetchArtAsync(g)) hit++;
                done++;
                Status.Text = $"Scraping art {done}/{total} ({hit} found)";
            }));
            Status.Text = $"{total} games, {hit} with art";
        }

        async void AddFolder_Click(object sender, RoutedEventArgs e)
        {
            if (await Library.PickFolderAsync()) await RefreshAsync();
        }

        async void Scrape_Click(object sender, RoutedEventArgs e) => await ScrapeAsync();

        void ResetEmus_Click(object sender, RoutedEventArgs e)
        {
            Emulators.Clear();
            Status.Text = "Emulator choices cleared. You'll be asked again on next launch.";
        }

        // Each system remembers its own emulator. First launch asks which one.
        async void Grid_ItemClick(object sender, ItemClickEventArgs e)
        {
            var g = (Game)e.ClickedItem;
            var pfn = Emulators.Get(g.System);
            if (string.IsNullOrEmpty(pfn))
            {
                pfn = await PickEmulatorAsync(g);
                if (string.IsNullOrEmpty(pfn)) return;
                Emulators.Set(g.System, pfn);
            }
            bool ok = await Launcher.LaunchFileAsync(g.File, new LauncherOptions { TargetApplicationPackageFamilyName = pfn });
            Status.Text = ok ? $"Summoned {g.Title}" : $"The emulator refused {g.Title}. Try Reset emulators.";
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
