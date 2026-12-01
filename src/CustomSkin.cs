using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

internal static class CustomSkinStore
{
    private static readonly string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "skins");

    public static IEnumerable<PetSkin> Load()
    {
        var skins = new List<PetSkin>();
        if (!Directory.Exists(Folder)) return skins;
        foreach (string path in Directory.GetFiles(Folder, "*.xml"))
        {
            try
            {
                var root = XElement.Load(path);
                var imagePath = Path.ChangeExtension(path, ".png");
                var image = ImportImage.Read(imagePath, false);
                double radius = (double)root.Element("radius");
                var left = new Point((double)root.Element("lx"), (double)root.Element("ly"));
                var right = new Point((double)root.Element("rx"), (double)root.Element("ry"));
                if (radius < 0 || radius > Math.Min(image.PixelWidth, image.PixelHeight) / 8.0 ||
                    !new Rect(0, 0, image.PixelWidth, image.PixelHeight).Contains(left) ||
                    !new Rect(0, 0, image.PixelWidth, image.PixelHeight).Contains(right)) continue;
                Vector? lr = null, rr = null;
                if (root.Element("lrx") != null)
                {
                    lr = new Vector((double)root.Element("lrx"), (double)root.Element("lry"));
                    rr = new Vector((double)root.Element("rrx"), (double)root.Element("rry"));
                    if (lr.Value.X <= 0 || lr.Value.Y <= 0 || rr.Value.X <= 0 || rr.Value.Y <= 0 ||
                        lr.Value.X > image.PixelWidth / 4.0 || rr.Value.X > image.PixelWidth / 4.0 ||
                        lr.Value.Y > image.PixelHeight / 4.0 || rr.Value.Y > image.PixelHeight / 4.0) continue;
                }
                var skin = new PetSkin((string)root.Element("name"), image, left, right,
                    radius, (uint)root.Element("color"), lr, rr);
                skin.Id = "custom:" + Path.GetFileNameWithoutExtension(path);
                skins.Add(skin);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is System.Xml.XmlException || ex is FormatException ||
                    ex is ArgumentException || ex is InvalidOperationException || ex is OverflowException ||
                    ex is NotSupportedException)) throw;
            }
        }
        return skins;
    }

    public static bool CanDelete(PetSkin skin)
    {
        Guid key;
        return skin != null && skin.Id != null && skin.Id.StartsWith("custom:", StringComparison.Ordinal) &&
            Guid.TryParseExact(skin.Id.Substring(7), "N", out key);
    }

    public static void Delete(PetSkin skin)
    {
        if (!CanDelete(skin)) throw new ArgumentException("只能删除已保存的自定义皮肤。");
        string stem = Path.Combine(Folder, skin.Id.Substring(7));
        string backup = Path.Combine(Folder, ".deleted", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(backup);
        string xml = stem + ".xml", png = stem + ".png";
        string savedXml = Path.Combine(backup, "skin.xml");
        bool moved = false;
        try
        {
            File.Move(xml, savedXml);
            moved = true;
            if (File.Exists(png)) File.Move(png, Path.Combine(backup, "skin.png"));
        }
        catch
        {
            if (moved) File.Move(savedXml, xml);
            throw;
        }
    }

    public static void Save(PetSkin skin)
    {
        Directory.CreateDirectory(Folder);
        string stem = Path.Combine(Folder, Guid.NewGuid().ToString("N"));
        string temporary = stem + ".tmp";
        try
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(skin.Artwork));
            using (var stream = File.Create(temporary)) encoder.Save(stream);
            File.Move(temporary, stem + ".png");
            double radius = skin.AnimateEyes ? skin.LeftOpening.Bounds.Width / 2 : 0;
            var root = new XElement("skin", new XElement("name", skin.Name),
                new XElement("lx", skin.LeftEye.X), new XElement("ly", skin.LeftEye.Y),
                new XElement("rx", skin.RightEye.X), new XElement("ry", skin.RightEye.Y),
                new XElement("radius", radius),
                new XElement("color", ImportImage.EyeColor(skin.Artwork, skin.LeftEye)));
            if (skin.OriginalEyes)
            {
                root.Add(new XElement("lrx", skin.LeftOpening.Bounds.Width / 2),
                    new XElement("lry", skin.LeftOpening.Bounds.Height / 2),
                    new XElement("rrx", skin.RightOpening.Bounds.Width / 2),
                    new XElement("rry", skin.RightOpening.Bounds.Height / 2));
            }
            root.Save(temporary);
            File.Move(temporary, stem + ".xml");
            skin.Id = "custom:" + Path.GetFileName(stem);
        }
        catch
        {
            if (File.Exists(temporary)) File.Delete(temporary);
            if (File.Exists(stem + ".png")) File.Delete(stem + ".png");
            throw;
        }
    }
}

internal sealed class ImportResult
{
    public BitmapSource Image;
    public BitmapSource CompletedImage;
    public string Notice;
    public Point Left;
    public Point Right;
    public double Radius;
    public bool EyesFound;
    public bool OriginalEyes;
    public Vector LeftRadii;
    public Vector RightRadii;
}

internal static class ImportImage
{
    public static BitmapSource Read(string path, bool resize = true)
    {
        using (var stream = File.OpenRead(path))
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            if (resize) image.DecodePixelWidth = 800;
            image.EndInit();
            image.Freeze();
            if (image.PixelHeight > 4000) throw new ArgumentException("图片过于狭长，请先裁剪角色。");
            return image;
        }
    }

    public static uint EyeColor(BitmapSource image, Point point)
    {
        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        byte[] pixel = new byte[4];
        int x = Math.Max(0, Math.Min(image.PixelWidth - 1, (int)point.X));
        int y = Math.Max(0, Math.Min(image.PixelHeight - 1, (int)point.Y));
        converted.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return (uint)(pixel[2] << 16 | pixel[1] << 8 | pixel[0]);
    }
}
