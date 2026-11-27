using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed class PetSkin
{
    public static readonly PetSkin[] Choices =
    {
        CreateDefault("蓝团子", 0x6BAED6, "blue"),
        CreateDefault("紫团子", 0xB19AD3, "purple"),
        CreateDefault("橙团子", 0xE8A263, "orange")
    };

    private static PetSkin CreateDefault(string name, uint rgb, string id)
    {
        var skin = new PetSkin(name, DefaultPetArt.Create(ToColor(rgb)),
            new Point(194, 245), new Point(318, 245), 38, rgb);
        skin.Id = "builtin:" + id;
        return skin;
    }

    public readonly string Name;
    public string Id { get; internal set; }
    public readonly Color ThemeColor;
    public readonly Rect ImageRect;
    public readonly Rect CharacterBounds;
    public readonly Point LeftEye;
    public readonly Point RightEye;
    public readonly Geometry LeftOpening;
    public readonly Geometry RightOpening;
    public readonly Vector IrisScale;
    public readonly Brush Iris;
    public readonly Brush IrisEdge;
    public readonly Brush Pupil;
    public readonly Brush InnerLight;
    public readonly Brush Eyelid;
    public readonly BitmapSource Artwork;
    public readonly bool Custom;
    public readonly bool AnimateEyes;
    public readonly bool OriginalEyes;

    public PetSkin(string name, BitmapSource artwork, Point left, Point right, double radius, uint color,
        Vector? leftRadii = null, Vector? rightRadii = null)
    {
        Name = name;
        Id = "custom:" + Guid.NewGuid().ToString("N");
        Artwork = artwork;
        ThemeColor = PickTheme(artwork);
        ImageRect = new Rect(0, 0, artwork.PixelWidth, artwork.PixelHeight);
        CharacterBounds = ImageRect;
        LeftEye = left;
        RightEye = right;
        OriginalEyes = leftRadii.HasValue && rightRadii.HasValue;
        Vector lr = leftRadii ?? new Vector(radius, radius * 1.05);
        Vector rr = rightRadii ?? new Vector(radius, radius * 1.05);
        LeftOpening = new EllipseGeometry(left, lr.X, lr.Y);
        RightOpening = new EllipseGeometry(right, rr.X, rr.Y);
        IrisScale = new Vector(radius / 56, radius / 56);
        Iris = CreateIris((color >> 1) & 0x7F7F7F, color, 0xD7DDEA);
        IrisEdge = Solid(color);
        Pupil = Solid(0x292535);
        InnerLight = Solid(color);
        Eyelid = Solid(0xFFEDE4);
        Custom = true;
        AnimateEyes = radius > 0;
    }

    public static Geometry ParseShape(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    private static Color PickTheme(BitmapSource artwork)
    {
        var image = new FormatConvertedBitmap(artwork, PixelFormats.Bgra32, null, 0);
        int w = image.PixelWidth, h = image.PixelHeight;
        var pixels = new byte[w * h * 4];
        image.CopyPixels(pixels, w * 4, 0);
        double[] weights = new double[36];
        double[] reds = new double[36], greens = new double[36], blues = new double[36];
        for (int y = 0; y < h; y += Math.Max(1, h / 100))
            for (int x = 0; x < w; x += Math.Max(1, w / 100))
            {
                int p = (y * w + x) * 4;
                if (pixels[p + 3] < 160) continue;
                double r = pixels[p + 2] / 255.0, g = pixels[p + 1] / 255.0, b = pixels[p] / 255.0;
                double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                double delta = max - min;
                if (delta < 0.06 || max < 0.15 || min > 0.90) continue;
                double hue;
                if (max == r) hue = ((g - b) / delta + 6) % 6;
                else if (max == g) hue = (b - r) / delta + 2;
                else hue = (r - g) / delta + 4;
                int bin = Math.Min(35, (int)(hue * 6));
                double weight = delta * delta;
                weights[bin] += weight;
                reds[bin] += r * weight; greens[bin] += g * weight; blues[bin] += b * weight;
            }
        int best = 0;
        for (int i = 1; i < weights.Length; i++)
            if (weights[i] > weights[best]) best = i;
        if (weights[best] == 0) return Color.FromRgb(141, 147, 184);
        return Color.FromRgb((byte)(reds[best] / weights[best] * 255),
            (byte)(greens[best] / weights[best] * 255), (byte)(blues[best] / weights[best] * 255));
    }

    public static Brush Solid(uint rgb)
    {
        var brush = new SolidColorBrush(ToColor(rgb));
        brush.Freeze();
        return brush;
    }

    private static Color ToColor(uint rgb)
    {
        return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }

    private static Brush CreateIris(uint top, uint middle, uint bottom)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0.5, 0),
            EndPoint = new Point(0.5, 1)
        };
        brush.GradientStops.Add(new GradientStop(ToColor(top), 0));
        brush.GradientStops.Add(new GradientStop(ToColor(middle), 0.55));
        brush.GradientStops.Add(new GradientStop(ToColor(bottom), 1));
        brush.Freeze();
        return brush;
    }
}
