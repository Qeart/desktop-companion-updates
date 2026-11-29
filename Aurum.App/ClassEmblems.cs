using System.Windows.Media;
using AionMeter.Core.Events;

namespace Aurum;

/// <summary>Original vector class symbols; shared frozen drawings avoid image work during meter refresh.</summary>
internal static class ClassEmblems
{
    private sealed record Emblem(ImageSource Icon, Brush Accent);
    private static readonly IReadOnlyDictionary<GameClass, Emblem> Images = new Dictionary<GameClass, Emblem>
    {
        [GameClass.Unknown] = Make("#A7A7AE", "M8,2 L14,8 8,14 2,8 Z M8,5 L8,9 M8,11 L8,12"),
        [GameClass.Gladiator] = Make("#CF9C76", "M2,2 L5,3 12,10 10,12 3,5 Z M14,2 L11,3 4,10 6,12 13,5 Z M2,11 L5,14 M11,14 L14,11"),
        [GameClass.Templar] = Make("#8EAFD8", "M8,1.5 L13.5,4 13,9 Q12,12 8,14.5 Q4,12 3,9 L2.5,4 Z M8,4 L8,11 M5,7 L11,7"),
        [GameClass.Ranger] = Make("#91C4A0", "M4,2 Q14,8 4,14 M4,2 L6,8 4,14 M1,8 L14,8 M11,5 L14,8 11,11"),
        [GameClass.Assassin] = Make("#B59ED5", "M4,1 L6,6 5,10 3,10 2,6 Z M2,11 L6,11 M4,11 L4,15 M12,1 L14,6 13,10 11,10 10,6 Z M10,11 L14,11 M12,11 L12,15"),
        [GameClass.Sorcerer] = Make("#E2AC81", "M3,14 L10,5 M10,1 L11,4 14,5 11,6 10,9 9,6 6,5 9,4 Z M2,4 L4,4 M3,3 L3,5"),
        [GameClass.Elementalist] = Make("#83C4CE", "M8,1 Q14,6 12,11 Q10,15 6,14 Q1,13 3,8 Q5,5 8,8 Q12,11 8,13 Q4,12 5,9 M8,1 Q9,5 6,6"),
        [GameClass.Cleric] = Make("#D8D8BF", "M6,2 L10,2 10,6 14,6 14,10 10,10 10,14 6,14 6,10 2,10 2,6 6,6 Z"),
        [GameClass.Chanter] = Make("#E2BF73", "M3,2 Q1,11 8,14 Q15,11 13,2 M3,5 L13,5 M5,5 L6,12 M8,5 L8,14 M11,5 L10,12 M5,2 Q8,0 11,2"),
    };

    internal static ImageSource Icon(GameClass cls) => Images.GetValueOrDefault(cls, Images[GameClass.Unknown]).Icon;
    internal static Brush Accent(GameClass cls) => Images.GetValueOrDefault(cls, Images[GameClass.Unknown]).Accent;

    private static Emblem Make(string color, string shape)
    {
        var accent = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!; accent.Freeze();
        var background = new SolidColorBrush(Color.FromArgb(35, accent.Color.R, accent.Color.G, accent.Color.B)); background.Freeze();
        var pen = new Pen(accent, 1.1) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; pen.Freeze();
        var geometry = Geometry.Parse(shape); geometry.Freeze();
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new System.Windows.Rect(0, 0, 16, 16))));
        group.Children.Add(new GeometryDrawing(background, pen, geometry)); group.Freeze();
        var image = new DrawingImage(group); image.Freeze(); return new(image, accent);
    }
}
