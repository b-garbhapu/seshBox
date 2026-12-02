using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using SeshBox.Models;

namespace SeshBox;

public partial class MainWindow : Window
{
    private readonly SettingsStore _store = new();
    private readonly AppSettings _settings;
    private readonly Dictionary<string, WebView2> _views = new();
    private readonly ObservableCollection<ServiceEntry> _available = new();
    private readonly string _userDataFolder;
    private string? _activeId;

    private WindowState _preFullScreenState = WindowState.Normal;
    private WindowChrome? _savedChrome;
    private bool _isFullScreen;

    public MainWindow()
    {
        InitializeComponent();

        _userDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "seshBox", "WebView2");

        _settings = _store.Load();
        TileList.ItemsSource = _settings.Services;
        CatalogGrid.ItemsSource = _available;

        Loaded += (_, _) =>
        {
            if (_settings.Services.Count > 0)
                SelectService(_settings.Services[0]);
            _ = RefreshIconsAsync(_settings.Services.ToList());
        };
    }

    // ---- Custom chrome ----

    private void Minimize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaxRestore_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        bool maximized = WindowState == WindowState.Maximized;
        // A chromed borderless window overflows the screen edges when maximized; compensate.
        RootGrid.Margin = maximized && !_isFullScreen ? new Thickness(8) : new Thickness(0);
        MaxRestoreButton.Content = maximized ? "\uE923" : "\uE922";
        MaxRestoreButton.ToolTip = maximized ? "Restore" : "Maximize";
    }

    // ---- Icons ----

    private static async Task RefreshIconsAsync(IEnumerable<ServiceEntry> services)
    {
        foreach (var svc in services)
            if (await IconCache.EnsureAsync(svc))
                svc.RefreshIcon();
    }

    // ---- Service selection & webview lifecycle ----

    private async void SelectService(ServiceEntry svc)
    {
        foreach (var s in _settings.Services)
            s.IsActive = s.Id == svc.Id;
        _activeId = svc.Id;

        AddPanel.Visibility = Visibility.Collapsed;
        EmptyHint.Visibility = Visibility.Collapsed;

        if (!_views.TryGetValue(svc.Id, out var view))
        {
            view = new WebView2
            {
                CreationProperties = new CoreWebView2CreationProperties
                {
                    UserDataFolder = _userDataFolder,
                    ProfileName = svc.Id
                },
                DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 14, 14, 18)
            };
            _views[svc.Id] = view;
            ContentHost.Children.Add(view);

            try
            {
                await view.EnsureCoreWebView2Async();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not start the browser engine (WebView2 Runtime).\n\n" + ex.Message,
                    "seshBox", MessageBoxButton.OK, MessageBoxImage.Error);
                ContentHost.Children.Remove(view);
                _views.Remove(svc.Id);
                return;
            }

            view.CoreWebView2.Settings.IsStatusBarEnabled = false;
            view.CoreWebView2.ContainsFullScreenElementChanged += CoreWebView2_FullScreenChanged;
            // Open target=_blank links in the same view instead of spawning windows.
            view.CoreWebView2.NewWindowRequested += (s, e) =>
            {
                e.Handled = true;
                ((CoreWebView2)s!).Navigate(e.Uri);
            };
            view.Source = new Uri(svc.Url);
        }

        foreach (var kv in _views)
            kv.Value.Visibility = kv.Key == svc.Id ? Visibility.Visible : Visibility.Collapsed;
    }

    private void DisposeView(string serviceId)
    {
        if (_views.TryGetValue(serviceId, out var view))
        {
            ContentHost.Children.Remove(view);
            view.Dispose();
            _views.Remove(serviceId);
        }
        if (AddPanel.Visibility != Visibility.Visible &&
            _views.Values.All(v => v.Visibility != Visibility.Visible))
            EmptyHint.Visibility = Visibility.Visible;
    }

    // ---- Fullscreen video handling ----

    private void CoreWebView2_FullScreenChanged(object? sender, object e)
    {
        var core = (CoreWebView2)sender!;
        SetFullScreen(core.ContainsFullScreenElement);
    }

    private void SetFullScreen(bool on)
    {
        if (on == _isFullScreen) return;
        _isFullScreen = on;

        if (on)
        {
            _preFullScreenState = WindowState;
            // Drop the chrome so the borderless window can cover the taskbar.
            _savedChrome = WindowChrome.GetWindowChrome(this);
            WindowChrome.SetWindowChrome(this, null);
            TopBarRow.Height = new GridLength(0);
            RailColumn.Width = new GridLength(0);
            RootGrid.Margin = new Thickness(0);
            ResizeMode = ResizeMode.NoResize;
            // Toggle through Normal so the borderless window covers the taskbar.
            WindowState = WindowState.Normal;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowChrome.SetWindowChrome(this, _savedChrome);
            TopBarRow.Height = new GridLength(36);
            RailColumn.Width = new GridLength(84);
            ResizeMode = ResizeMode.CanResize;
            WindowState = _preFullScreenState;
            RootGrid.Margin = WindowState == WindowState.Maximized ? new Thickness(8) : new Thickness(0);
        }
    }

    // ---- Tile interactions ----

    private void Tile_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is ServiceEntry svc)
            SelectService(svc);
    }

    private static ServiceEntry? EntryFromMenuItem(object sender) =>
        (sender as FrameworkElement)?.DataContext as ServiceEntry;

    private void ReloadService_Click(object sender, RoutedEventArgs e)
    {
        var svc = EntryFromMenuItem(sender);
        if (svc != null && _views.TryGetValue(svc.Id, out var view) && view.CoreWebView2 != null)
            view.CoreWebView2.Navigate(svc.Url);
    }

    private void RemoveService_Click(object sender, RoutedEventArgs e)
    {
        var svc = EntryFromMenuItem(sender);
        if (svc == null) return;

        _settings.Services.Remove(svc);
        _store.Save(_settings);
        DisposeView(svc.Id);
        RefreshTiles();
    }

    private void MoveUp_Click(object sender, RoutedEventArgs e) => MoveService(sender, -1);
    private void MoveDown_Click(object sender, RoutedEventArgs e) => MoveService(sender, +1);

    private void MoveService(object sender, int delta)
    {
        var svc = EntryFromMenuItem(sender);
        if (svc == null) return;

        int index = _settings.Services.IndexOf(svc);
        int target = index + delta;
        if (index < 0 || target < 0 || target >= _settings.Services.Count) return;

        _settings.Services.RemoveAt(index);
        _settings.Services.Insert(target, svc);
        _store.Save(_settings);
        RefreshTiles();
    }

    private void RefreshTiles()
    {
        TileList.ItemsSource = null;
        TileList.ItemsSource = _settings.Services;
    }

    // ---- Add services (inline panel, no dialogs) ----

    private void AddService_Click(object sender, RoutedEventArgs e)
    {
        var existing = _settings.Services.Select(s => s.Id).ToHashSet();
        _available.Clear();
        foreach (var s in Catalog.All.Where(s => !existing.Contains(s.Id)))
            _available.Add(s);
        _ = RefreshIconsAsync(_available.ToList());

        foreach (var s in _settings.Services) s.IsActive = false;
        foreach (var v in _views.Values) v.Visibility = Visibility.Collapsed;
        EmptyHint.Visibility = Visibility.Collapsed;
        CustomError.Visibility = Visibility.Collapsed;
        AddPanel.Visibility = Visibility.Visible;
    }

    private void CloseAddPanel_Click(object sender, RoutedEventArgs e)
    {
        AddPanel.Visibility = Visibility.Collapsed;
        var active = _settings.Services.FirstOrDefault(s => s.Id == _activeId)
                     ?? _settings.Services.FirstOrDefault();
        if (active != null)
            SelectService(active);
        else
            EmptyHint.Visibility = Visibility.Visible;
    }

    private void CatalogCard_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not ServiceEntry src) return;

        var clone = src.Clone();
        _settings.Services.Add(clone);
        _store.Save(_settings);
        RefreshTiles();
        _available.Remove(src);
        _ = RefreshIconsAsync(new[] { clone });
    }

    private void CustomUrl_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AddCustom_Click(sender, e);
    }

    private void AddCustom_Click(object sender, RoutedEventArgs e)
    {
        var name = CustomName.Text.Trim();
        var url = CustomUrl.Text.Trim();

        if (url.Length == 0)
        {
            ShowCustomError("Enter a URL first.");
            return;
        }
        if (!url.StartsWith("http://") && !url.StartsWith("https://"))
            url = "https://" + url;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !uri.Host.Contains('.'))
        {
            ShowCustomError("That URL doesn't look valid.");
            return;
        }

        if (name.Length == 0) name = uri.Host;

        var entry = new ServiceEntry
        {
            Id = "custom-" + Guid.NewGuid().ToString("N")[..8],
            Name = name,
            Url = url,
            ColorHex = "#444455",
            Label = name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant()
        };

        _settings.Services.Add(entry);
        _store.Save(_settings);
        RefreshTiles();
        _ = RefreshIconsAsync(new[] { entry });

        CustomName.Clear();
        CustomUrl.Clear();
        CustomError.Visibility = Visibility.Collapsed;
    }

    private void ShowCustomError(string message)
    {
        CustomError.Text = message;
        CustomError.Visibility = Visibility.Visible;
    }
}
