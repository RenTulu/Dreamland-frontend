using System;
using System.Threading.Tasks;
using Windows.ApplicationModel.Activation;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace Dreamlands
{
    sealed partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            // Gamepad-first: no mouse cursor mode on Xbox
            RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;

            // Instead of silently closing, show the error on screen and save it to crash.txt
            UnhandledException += (s, e) =>
            {
                e.Handled = true;
                ShowError(e.Exception);
            };
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            try
            {
                if (!(Window.Current.Content is Frame frame))
                {
                    frame = new Frame();
                    frame.NavigationFailed += (s, args) =>
                    {
                        args.Handled = true;
                        ShowError(args.Exception);
                    };
                    Window.Current.Content = frame;
                }
                if (frame.Content == null) frame.Navigate(typeof(MainPage), e.Arguments);
                Window.Current.Activate();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        static void ShowError(Exception ex)
        {
            var text = "DREAMLANDS CRASH\n\n" + ex;
            _ = SaveLogAsync(text);
            Window.Current.Content = new ScrollViewer
            {
                Background = new SolidColorBrush(Colors.Black),
                Content = new TextBlock
                {
                    Text = text,
                    Foreground = new SolidColorBrush(Colors.White),
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = new FontFamily("Consolas, Courier New"),
                    FontSize = 18,
                    Margin = new Thickness(48)
                }
            };
            Window.Current.Activate();
        }

        static async Task SaveLogAsync(string text)
        {
            try
            {
                var f = await ApplicationData.Current.LocalFolder.CreateFileAsync("crash.txt", CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteTextAsync(f, text);
            }
            catch { }
        }
    }
}
