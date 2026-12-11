using System.ComponentModel;
using System.Runtime.CompilerServices;
using Windows.Storage;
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
}
