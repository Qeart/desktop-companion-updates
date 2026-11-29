using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Aurum.Distribution;

namespace Aurum;

/// <summary>An in-app notice also visible when Windows notification banners are disabled.</summary>
internal sealed class UpdateNoticeWindow : Window
{
    internal UpdateNoticeWindow(UpdateStatus status, Action openUpdates)
    {
        Title = "Aurum — dostępna aktualizacja"; Width = 350; SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true;
        Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
        FontFamily = new FontFamily("Segoe UI"); Foreground = PetAppearance.Ink("#F1E8D5");
        var panel = new StackPanel { Margin = new Thickness(18) };
        Content = new Border { Background = PetAppearance.Ink("#101419"), BorderBrush = PetAppearance.Ink("#79623A"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Child = panel };
        panel.Children.Add(new TextBlock { Text = "A U R U M  /  AKTUALIZACJA", Foreground = PetAppearance.Ink("#E8C77F"), FontSize = 13, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "Dostępna wersja " + status.NewVersion, FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 7) });
        panel.Children.Add(new TextBlock { Text = status.Stage == UpdateStage.Ready
                ? "Aktualizacja jest pobrana. Wybierz dogodny moment na ponowne uruchomienie Aurum."
                : "Możesz pobrać aktualizację i zastosować ją po zakończeniu walki.",
            TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = PetAppearance.Ink("#BDB4A5") });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        var update = Button(status.Stage == UpdateStage.Ready ? "Zastosuj aktualizację…" : "Pobierz aktualizację…");
        update.Click += (_, _) => { Close(); openUpdates(); };
        var later = Button("Później"); later.Click += (_, _) => Close();
        buttons.Children.Add(update); buttons.Children.Add(later); panel.Children.Add(buttons);
        Loaded += (_, _) => { var area = SystemParameters.WorkArea; Left = area.Right - ActualWidth - 20; Top = area.Bottom - ActualHeight - 20; };
    }

    private static Button Button(string text) => new() { Content = text, Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 8, 0),
        Background = PetAppearance.Ink("#30291D"), Foreground = PetAppearance.Ink("#F2D38F"), BorderBrush = PetAppearance.Ink("#79623A") };

    internal void RenderPreview(string directory, UpdateStage stage)
    {
        var root = (FrameworkElement)Content;
        root.Measure(new Size(Width, double.PositiveInfinity));
        var height = Math.Ceiling(root.DesiredSize.Height);
        root.Arrange(new Rect(0, 0, Width, height)); root.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)Width, (int)height, 96, 96, PixelFormats.Pbgra32); bitmap.Render(root);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(Path.Combine(directory, "update-notice-" + stage + ".png")); encoder.Save(output);
        Close();
    }
}
