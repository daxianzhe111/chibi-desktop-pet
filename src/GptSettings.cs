using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

internal sealed class GptSettings
{
    public static readonly string[] Models = { "gpt-image-2.5-sunburst", "gpt-image-2.5-flare", "gpt-image-1.5" };
    public string Key = "";
    public string Model = Models[0];
    public string Quality = "medium";
    public bool Remember;
    public string SafetyId = Guid.NewGuid().ToString("N");
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ChibiDesktopPet.OpenAI.v1");
    private static string FilePath { get { return Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "ChibiDesktopPet", "gpt-settings.xml"); } }

    public static GptSettings Load() { return LoadFrom(FilePath); }
    internal static GptSettings LoadFrom(string path)
    {
        var settings = new GptSettings();
        try
        {
            if (!File.Exists(path)) return settings;
            var root = XElement.Load(path);
            string model = (string)root.Element("model"), quality = (string)root.Element("quality");
            if (Array.IndexOf(Models, model) >= 0) settings.Model = model;
            if (quality == "low" || quality == "medium" || quality == "high") settings.Quality = quality;
            Guid id;
            if (Guid.TryParseExact((string)root.Element("safetyId"), "N", out id)) settings.SafetyId = id.ToString("N");
            var encrypted = (string)root.Element("protectedKey");
            if (!string.IsNullOrEmpty(encrypted))
            {
                settings.Key = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(encrypted),
                    Entropy, DataProtectionScope.CurrentUser));
                settings.Remember = true;
            }
        }
        catch (Exception ex)
        {
            if (!(ex is IOException || ex is UnauthorizedAccessException || ex is System.Xml.XmlException ||
                  ex is CryptographicException || ex is FormatException || ex is ArgumentException)) throw;
        }
        return settings;
    }

    public void Save() { SaveTo(FilePath); }
    internal void SaveTo(string path)
    {
        var root = new XElement("gpt", new XElement("model", Model), new XElement("quality", Quality),
            new XElement("safetyId", SafetyId));
        if (Remember && !string.IsNullOrEmpty(Key)) root.Add(new XElement("protectedKey", Convert.ToBase64String(
            ProtectedData.Protect(Encoding.UTF8.GetBytes(Key), Entropy, DataProtectionScope.CurrentUser))));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            root.Save(temporary);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
