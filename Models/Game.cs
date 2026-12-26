using System;
using System.ComponentModel;
using Windows.Storage;
using Windows.UI.Xaml.Media.Imaging;

namespace Dreamlands.Models
{
    public class Game : INotifyPropertyChanged
    {
        public string Title { get; set; }
        public string System { get; set; }          // libretro thumbnail system name
        public string SystemId { get; set; }
        public StorageFile File { get; set; }

        public string ShortSystem => System.Contains(" - ") ? System.Substring(System.IndexOf(" - ") + 3) : System;

        public string Description { get; set; }
        public string ReleaseDate { get; set; }
        public string Developer { get; set; }
        public string Publisher { get; set; }
        public string Genre { get; set; }
        public string Players { get; set; }
        public double Rating { get; set; }          // 0..1, 0 = unknown
        public DateTime? LastPlayed { get; set; }
        public int PlayCount { get; set; }
        public bool Favorite { get; set; }

        BitmapImage _art;
        public BitmapImage Art
        {
            get => _art;
            set { _art = value; Notify(nameof(Art)); Notify(nameof(DisplayArt)); }
        }

        BitmapImage _screenshot;
        public BitmapImage Screenshot
        {
            get => _screenshot;
            set { _screenshot = value; Notify(nameof(Screenshot)); Notify(nameof(DisplayArt)); }
        }

        public BitmapImage DisplayArt => Screenshot ?? Art;

        public string Key => (System ?? "") + "|" + (Title ?? "");

        public string DescriptionOrFallback =>
            string.IsNullOrWhiteSpace(Description)
                ? "No description scraped yet. Box art and screenshots still load from the libretro thumbnail library when a matching ROM name is found."
                : Description;

        public string RatingText
        {
            get
            {
                if (Rating <= 0) return "Unknown";
                int filled = (int)Math.Round(Rating * 5);
                if (filled < 0) filled = 0;
                if (filled > 5) filled = 5;
                return new string('★', filled) + new string('☆', 5 - filled);
            }
        }

        public string LastPlayedText
        {
            get
            {
                if (!LastPlayed.HasValue) return "Never";
                var span = DateTime.Now - LastPlayed.Value;
                if (span.TotalMinutes < 2) return "Just Now";
                if (span.TotalHours < 1) return ((int)span.TotalMinutes) + " Minutes Ago";
                if (span.TotalHours < 24) return ((int)span.TotalHours) + (span.TotalHours < 2 ? " Hour Ago" : " Hours Ago");
                if (span.TotalDays < 2) return "Yesterday";
                if (span.TotalDays < 30) return ((int)span.TotalDays) + " Days Ago";
                return LastPlayed.Value.ToString("yyyy-MM-dd");
            }
        }

        public string PlayCountText => PlayCount <= 0 ? "Never" : PlayCount == 1 ? "1 Play" : PlayCount + " Plays";

        public string Meta(string value) => string.IsNullOrWhiteSpace(value) ? "Unknown" : value;

        public event PropertyChangedEventHandler PropertyChanged;

        public void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public void NotifyAll()
        {
            Notify(nameof(Art));
            Notify(nameof(Screenshot));
            Notify(nameof(DisplayArt));
            Notify(nameof(Favorite));
            Notify(nameof(LastPlayed));
            Notify(nameof(LastPlayedText));
        }
    }
}
