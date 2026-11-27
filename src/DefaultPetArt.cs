using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Original code-drawn demo artwork, distributed under the MIT source license.
internal static class DefaultPetArt
{
    public static BitmapSource Create(Color color)
    {
        var visual = new DrawingVisual();
        var edge = new Pen(new SolidColorBrush(Color.FromRgb(43, 49, 72)), 7);
        var fill = new SolidColorBrush(color);
        var light = new SolidColorBrush(Color.FromRgb(
            (byte)(150 + color.R * 0.4), (byte)(150 + color.G * 0.4), (byte)(150 + color.B * 0.4)));
        using (var dc = visual.RenderOpen())
        {
            dc.DrawEllipse(fill, edge, new Point(184, 438), 37, 21);
            dc.DrawEllipse(fill, edge, new Point(328, 438), 37, 21);
            dc.DrawEllipse(fill, edge, new Point(256, 357), 108, 92);
            dc.DrawGeometry(fill, edge, Geometry.Parse("M 113,174 Q 85,42 161,95 L 210,152 Z"));
            dc.DrawGeometry(fill, edge, Geometry.Parse("M 399,174 Q 427,42 351,95 L 302,152 Z"));
            dc.DrawEllipse(fill, edge, new Point(256, 225), 175, 151);
            dc.DrawEllipse(light, null, new Point(256, 278), 138, 86);
            dc.DrawEllipse(Brushes.White, edge, new Point(194, 245), 40, 43);
            dc.DrawEllipse(Brushes.White, edge, new Point(318, 245), 40, 43);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(248, 160, 181)), null, new Point(138, 292), 25, 12);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(248, 160, 181)), null, new Point(374, 292), 25, 12);
            dc.DrawGeometry(null, new Pen(edge.Brush, 6),
                Geometry.Parse("M 232,302 Q 244,321 256,307 Q 268,321 280,302"));
            dc.DrawEllipse(fill, edge, new Point(143, 357), 33, 44);
            dc.DrawEllipse(fill, edge, new Point(369, 357), 33, 44);
            dc.DrawEllipse(light, null, new Point(256, 382), 46, 42);
        }
        var bitmap = new RenderTargetBitmap(512, 480, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
