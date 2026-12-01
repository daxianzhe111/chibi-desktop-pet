using System;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

internal sealed class AiImport : IDisposable
{
    private readonly string folder;
    private readonly Process process;
    private readonly Stopwatch elapsed = Stopwatch.StartNew();

    public AiImport(BitmapSource source, bool remove, bool chibi = false, double strength = 0.30, string completion = "none", bool reference = false, double referenceStrength = 0.65, string details = "", GptSettings gpt = null)
    {
        string root = AppDomain.CurrentDomain.BaseDirectory;
        string python = Path.Combine(root, "ai-runtime", "Scripts", "python.exe");
        string script = Path.Combine(root, "pet_ai.py");
        if (!File.Exists(python) || !File.Exists(script))
            throw new InvalidOperationException("缺少本地识别组件，请使用包含 ai-runtime 和 models 文件夹的完整程序。");
        folder = Path.Combine(Path.GetTempPath(), "ChibiDesktopPet-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string input = Path.Combine(folder, "input.png");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using (var stream = File.Create(input)) encoder.Save(stream);
        process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = python,
                Arguments = Quote(script) + " " + Quote(input) + " " + Quote(folder) +
                    (remove ? "" : " --keep-background") + (chibi ? " --chibi" : "") +
                    " --strength " + strength.ToString(CultureInfo.InvariantCulture) +
                    " --complete " + (completion == "half" ? "half" : completion == "portrait" ? "portrait" : "none") +
                    (reference ? " --reference" : "") +
                    " --reference-strength " + referenceStrength.ToString(CultureInfo.InvariantCulture) +
                    " --details-b64 " + Quote(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(details ?? ""))) +
                    (gpt == null ? "" : " --provider gpt --gpt-model " + gpt.Model + " --gpt-quality " + gpt.Quality),
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = root
            }
        };
        if (gpt != null)
        {
            if (Array.IndexOf(GptSettings.Models, gpt.Model) < 0 ||
                !(gpt.Quality == "low" || gpt.Quality == "medium" || gpt.Quality == "high"))
                throw new ArgumentException("无效的 GPT 模型或画质设置。");
            process.StartInfo.EnvironmentVariables["PET_OPENAI_API_KEY"] = gpt.Key;
            process.StartInfo.EnvironmentVariables["PET_OPENAI_SAFETY_ID"] = gpt.SafetyId;
        }
        try { process.Start(); }
        catch { Dispose(); throw; }
    }

    private static string Quote(string path) { return "\"" + path + "\""; }

    public bool Finished
    {
        get
        {
            if (elapsed.Elapsed.TotalSeconds > 1200)
                throw new InvalidOperationException("本地识别超时，请重试或使用分辨率较小的图片。");
            return process.HasExited;
        }
    }

    public string Progress
    {
        get
        {
            string path = Path.Combine(folder, "progress.txt");
            try { return File.Exists(path) ? File.ReadAllText(path) : "正在启动本地模型…"; }
            catch (IOException) { return "正在生成桌宠形象…"; }
        }
    }

    public ImportResult Read()
    {
        string metadata = Path.Combine(folder, "result.xml");
        if (process.ExitCode != 0 || !File.Exists(metadata))
        {
            string error = Path.Combine(folder, "error.txt");
            string detail = File.Exists(error) ? File.ReadAllText(error) : "请检查本地模型文件是否完整。";
            if (detail.Length > 700) detail = detail.Substring(detail.Length - 700);
            string generatedPath = Path.Combine(folder, "generated-path.txt");
            if (File.Exists(generatedPath)) detail += "\nGPT 原始结果已保存在：" + File.ReadAllText(generatedPath);
            throw new InvalidOperationException("处理失败。" + detail);
        }
        var root = XElement.Load(metadata);
        var image = ImportImage.Read(Path.Combine(folder, "character.png"), false);
        var result = new ImportResult
        {
            Image = image,
            Notice = File.Exists(Path.Combine(folder, "warnings.txt")) ? File.ReadAllText(Path.Combine(folder, "warnings.txt")) : null,
            CompletedImage = File.Exists(Path.Combine(folder, "completed.png")) ? ImportImage.Read(Path.Combine(folder, "completed.png"), false) : null,
            EyesFound = (bool)root.Element("found"),
            Left = new Point(image.PixelWidth * 0.4, image.PixelHeight * 0.4),
            Right = new Point(image.PixelWidth * 0.6, image.PixelHeight * 0.4),
            Radius = image.PixelWidth * 0.035
        };
        if (result.EyesFound)
        {
            XElement left = root.Element("left"), right = root.Element("right");
            result.Left = new Point((double)left.Element("x"), (double)left.Element("y"));
            result.Right = new Point((double)right.Element("x"), (double)right.Element("y"));
            result.LeftRadii = new Vector((double)left.Element("rx"), (double)left.Element("ry"));
            result.RightRadii = new Vector((double)right.Element("rx"), (double)right.Element("ry"));
            result.Radius = (result.LeftRadii.X + result.RightRadii.X) / 2;
            result.OriginalEyes = true;
        }
        return result;
    }

    public void Dispose()
    {
        if (process != null)
        {
            try { if (!process.HasExited) { process.Kill(); process.WaitForExit(3000); } }
            catch (InvalidOperationException) { }
            process.Dispose();
        }
        if (folder != null && Directory.Exists(folder))
        {
            try
            {
                foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                Directory.Delete(folder);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
