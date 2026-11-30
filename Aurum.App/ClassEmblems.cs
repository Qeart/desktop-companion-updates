using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AionMeter.Core.Events;

namespace Aurum;

/// <summary>Game icons decoded once, shared and frozen across all meter rows.</summary>
internal static class ClassEmblems
{
    private sealed record Emblem(ImageSource Icon, Brush Accent);
    private static readonly IReadOnlyDictionary<GameClass, Emblem> Images = new Dictionary<GameClass, Emblem>
    {
        [GameClass.Unknown] = new(UnknownIcon(), Brush("#A7A7AE")),
        [GameClass.Gladiator] = Make("gladiator", "#CF9C76"),
        [GameClass.Templar] = Make("templar", "#8EAFD8"),
        [GameClass.Ranger] = Make("ranger", "#91C4A0"),
        [GameClass.Assassin] = Make("assassin", "#B59ED5"),
        [GameClass.Sorcerer] = Make("sorcerer", "#E2AC81"),
        [GameClass.Elementalist] = Make("elementalist", "#83C4CE"),
        [GameClass.Cleric] = Make("cleric", "#D8D8BF"),
        [GameClass.Chanter] = Make("chanter", "#E2BF73"),
        [GameClass.Brawler] = Make("brawler", "#A7A7AE"),
    };

    internal static ImageSource Icon(GameClass cls) => Images.GetValueOrDefault(cls, Images[GameClass.Unknown]).Icon;
    internal static Brush Accent(GameClass cls) => Images.GetValueOrDefault(cls, Images[GameClass.Unknown]).Accent;

    internal static ImageSource EnergyIcon { get; } = Load("odyle");

    private static Emblem Make(string name, string color) => new(Load(name), Brush(color));
    private static Brush Brush(string color)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
        brush.Freeze(); return brush;
    }
    private static BitmapImage Load(string name)
    {
        var image = new BitmapImage(); image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "data", "aion-icons", name + ".png"));
        image.EndInit(); image.Freeze(); return image;
    }
    private static DrawingImage UnknownIcon()
    {
        // No invented class symbol for an unidentified player.
        var image = new DrawingImage(new GeometryDrawing(Brushes.Gray, null,
            new EllipseGeometry(new System.Windows.Point(8, 8), 2, 2)));
        image.Freeze(); return image;
    }
}
