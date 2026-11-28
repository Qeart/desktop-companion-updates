using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AionMeter.Core.Pets;

namespace Aurum;

internal sealed class GenusInsightAdviceWindow : Window
{
    private readonly GenusInsightVisual _visual = new();
    internal GenusInsightAdviceWindow()
    {
        Title = "Aurum • BiS Genus Insight"; Width = 206; Height = 1;
        AllowsTransparency = true; WindowStyle = WindowStyle.None; Background = Brushes.Transparent;
        ShowActivated = false; ShowInTaskbar = false; Topmost = true; ResizeMode = ResizeMode.NoResize; IsHitTestVisible = false; Focusable = false;
        Content = _visual;
        SourceInitialized += (_, _) => { var handle = new WindowInteropHelper(this).Handle; Native.SetWindowLongPtr(handle, -20, Native.GetWindowLongPtr(handle, -20) | 0x08000000 | 0x80 | 0x20); };
    }
    internal void Present(GenusInsightPanel panel, GenusInsightAdvice advice, GameViewport game)
    {
        var dpi = VisualTreeHelper.GetDpi(this); var scale = game.Height / 1080d;
        var top = panel.Rows.Min(r => r.Y) - 70 * scale;
        _visual.Advice = advice; _visual.TopPixel = top; _visual.Scale = scale;
        Width = 206 * scale / dpi.DpiScaleX;
        Height = (panel.Rows.Max(r => r.Y) - top + 56 * scale) / dpi.DpiScaleY;
        _visual.LayoutTransform = new ScaleTransform(scale / dpi.DpiScaleX, scale / dpi.DpiScaleY);
        Left = (game.X + GenusInsightScreenReader.BodyArea(game.Width, game.Height).X - 218 * scale) / dpi.DpiScaleX;
        Top = (game.Y + top) / dpi.DpiScaleY;
        _visual.InvalidateVisual(); if (!IsVisible) Show();
    }
    internal void RenderPreview(GenusInsightPanel panel, GenusInsightAdvice advice, string background, string output)
    {
        var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.UriSource = new Uri(Path.GetFullPath(background)); image.EndInit(); image.Freeze();
        var scale = image.PixelHeight / 1080d; var top = panel.Rows.Min(r => r.Y) - 70 * scale;
        _visual.Advice = advice; _visual.TopPixel = top; _visual.Scale = scale;
        var height = (panel.Rows.Max(r => r.Y) - top) / scale + 56;
        _visual.Measure(new Size(206, height)); _visual.Arrange(new Rect(0, 0, 206, height));
        var rendered = new RenderTargetBitmap(206, (int)Math.Ceiling(height), 96, 96, PixelFormats.Pbgra32); rendered.Render(_visual);
        var visual = new DrawingVisual(); using (var drawing = visual.RenderOpen()) {
            drawing.DrawImage(image, new Rect(0, 0, image.PixelWidth, image.PixelHeight));
            drawing.DrawImage(rendered, new Rect(GenusInsightScreenReader.BodyArea(image.PixelWidth, image.PixelHeight).X - 218 * scale, top, 206 * scale, height * scale));
        }
        var bitmap = new RenderTargetBitmap(image.PixelWidth, image.PixelHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(visual);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using var file = File.Create(output); encoder.Save(file);
    }
}

internal sealed class GenusInsightVisual : FrameworkElement
{
    internal GenusInsightAdvice? Advice;
    internal double TopPixel, Scale = 1;
    protected override void OnRender(DrawingContext drawing)
    {
        if (Advice == null) return;
        void Text(string text, double x, double y, double width, double size, string color, int lines = 1)
        {
            var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), size, PetAppearance.Ink(color), VisualTreeHelper.GetDpi(this).PixelsPerDip)
                { MaxTextWidth = width, MaxLineCount = lines, Trimming = TextTrimming.CharacterEllipsis };
            drawing.DrawText(formatted, new Point(x, y));
        }
        drawing.DrawRoundedRectangle(PetAppearance.Ink("#F00D1116"), new Pen(PetAppearance.Ink("#8F784C"), 1), new Rect(.5, .5, 205, 42), 6, 6);
        Text("A U R U M  /  GENUS", 10, 5, 186, 9, "#E6C580");
        Text(Advice.Genus + " · " + Advice.ClassLabel + " · PvE DPS", 10, 21, 186, 10, "#F4E4BE");
        foreach (var row in Advice.Rows) {
            var y = (row.Y - TopPixel) / Scale - 18;
            var color = row.Matches ? "#A8E2B3" : row.Alternative ? "#B9D0E1" : "#F1CF84";
            drawing.DrawRoundedRectangle(PetAppearance.Ink("#ED101419"), new Pen(PetAppearance.Ink(row.Matches ? "#67996C" : "#605139"), .8), new Rect(.5, y, 205, 38), 5, 5);
            Text(row.Matches ? "✓" : row.Alternative ? "≈" : "·", 9, y + 8, 18, 16, color);
            Text(string.Join(" / ", row.Targets), 30, y + 4, 169, 12, color, 2);
        }
        var bottom = (Advice.Rows.Max(r => r.Y) - TopPixel) / Scale + 24;
        Text("✓ typ BiS   ≈ alternatywa", 7, bottom, 196, 9, "#D6C8AA");
        Text("Wartość i limity oceniaj osobno.", 7, bottom + 14, 196, 8.5, "#B4AC9C");
    }
}
