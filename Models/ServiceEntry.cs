using System.ComponentModel;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SeshBox.Models;

public class ServiceEntry : INotifyPropertyChanged
{
    private bool _isActive;

    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public string ColorHex { get; set; } = "#444455";
    public string Label { get; set; } = "?";

    [JsonIgnore]
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value) return;
            _isActive = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsActive)));
        }
    }

    /// <summary>Official icon when cached, otherwise the brand-colored tile.</summary>
    [JsonIgnore]
    public Brush TileBrush
    {
        get
        {
            var iconPath = IconCache.TryGet(Id);
            if (iconPath != null)
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(iconPath);
                    bmp.EndInit();
                    bmp.Freeze();
                    return new ImageBrush(bmp) { Stretch = Stretch.UniformToFill };
                }
                catch
                {
                    // Corrupt cached icon: fall through to the colored tile.
                }
            }

            try
            {
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(ColorHex));
            }
            catch
            {
                return new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x55));
            }
        }
    }

    [JsonIgnore]
    public Visibility LabelVisibility =>
        IconCache.TryGet(Id) == null ? Visibility.Visible : Visibility.Collapsed;

    public void RefreshIcon()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TileBrush)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LabelVisibility)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ServiceEntry Clone() => new()
    {
        Id = Id, Name = Name, Url = Url, ColorHex = ColorHex, Label = Label
    };
}
