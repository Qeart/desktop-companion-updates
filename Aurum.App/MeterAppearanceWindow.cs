using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Aurum;

internal sealed class MeterAppearanceWindow : Window
{
    private readonly UserSettings _settings;
    private readonly Action _appearanceChanged;
    private readonly Slider _transparency;
    private readonly TextBlock _percentage = new() { Foreground = PetAppearance.Gold, FontWeight = FontWeights.SemiBold };
    private bool _refreshing;

    internal MeterAppearanceWindow(UserSettings settings, Action appearanceChanged)
    {
        _settings = settings; _appearanceChanged = appearanceChanged;
        Title = "Aurum · ustawienia licznika"; Width = 380; SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
        FontFamily = new FontFamily("Segoe UI"); Foreground = PetAppearance.Ink("#F4EDDF");
        var body = new StackPanel { Margin = new Thickness(18,15,18,18) };
        var header = new Grid { Margin = new Thickness(0,0,0,18) };
        header.ColumnDefinitions.Add(new()); header.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        var title = new TextBlock { Text = "USTAWIENIA LICZNIKA", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = PetAppearance.Gold, VerticalAlignment = VerticalAlignment.Center, Cursor = System.Windows.Input.Cursors.SizeAll };
        title.MouseLeftButtonDown += (_,e) => { if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed) DragMove(); };
        var close = new Button { Content = "×", Width = 25, Height = 25, Padding = new Thickness(0), FontSize = 17 };
        close.Click += (_,_) => Close(); Grid.SetColumn(close,1); header.Children.Add(title); header.Children.Add(close); body.Children.Add(header);
        var caption = new Grid(); caption.ColumnDefinitions.Add(new()); caption.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        caption.Children.Add(new TextBlock { Text = "Przezroczystość tła", FontSize = 12 }); Grid.SetColumn(_percentage,1); caption.Children.Add(_percentage); body.Children.Add(caption);
        _transparency = new Slider { Minimum = 0, Maximum = 90, TickFrequency = 1, IsSnapToTickEnabled = true, Margin = new Thickness(0,10,0,5), Style = (Style)FindResource("AurumSlider") };
        _transparency.ValueChanged += (_,_) => {
            if (_refreshing) return;
            _settings.MeterBackgroundOpacity = 1 - _transparency.Value / 100;
            _percentage.Text = $"{_transparency.Value:0}%";
            _appearanceChanged();
        };
        body.Children.Add(_transparency);
        body.Children.Add(new TextBlock { Text = "Wyższa wartość odsłania grę. Nicki i wyniki pozostają czytelne.", FontSize = 10.5, Foreground = PetAppearance.Muted, TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new TextBlock { Text = "Kłódka obok energii · Ctrl+Shift+L", FontSize = 10, Foreground = PetAppearance.Muted, Margin = new Thickness(0,14,0,0) });
        Content = new Border { Background = PetAppearance.Ink("#F514171C"), BorderBrush = PetAppearance.Ink("#8D7040"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Child = body };
        RefreshState();
    }
    internal void RefreshState()
    {
        _refreshing = true;
        _transparency.Value = (1 - (double.IsFinite(_settings.MeterBackgroundOpacity) ? Math.Clamp(_settings.MeterBackgroundOpacity,.1,1) : .88)) * 100;
        _percentage.Text = $"{_transparency.Value:0}%";
        _refreshing = false;
    }
}
