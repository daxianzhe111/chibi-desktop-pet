using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

internal sealed class SkinEditor : Window
{
    private readonly Action<PetSkin> apply;
    private readonly TextBox name = new TextBox { Text = "我的皮肤", Margin = new Thickness(0, 6, 0, 12) };
    private readonly CheckBox background = new CheckBox { Content = "AI 识别主体并去背景", IsChecked = true };
    private readonly CheckBox chibi = new CheckBox { Content = "启用 Q 版重绘（会改变角色细节）", IsChecked = false,
        Margin = new Thickness(0, 0, 0, 8) };
    private readonly Slider strength = new Slider { Minimum = 0.15, Maximum = 0.85, Value = 0.30,
        TickFrequency = 0.05, ToolTip = "较低时更接近原图，较高时重绘变化更大。" };
    private readonly ComboBox completion = new ComboBox { SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 8) };
    private readonly CheckBox reference = new CheckBox { Content = "参考原角色（需安装参考图组件）", IsChecked = true };
    private readonly Slider referenceStrength = new Slider { Minimum = 0.1, Maximum = 1.0, Value = 0.65,
        ToolTip = "越大越强调原图特征；过大可能限制 Q 版变化。" };
    private readonly TextBox details = new TextBox { MaxLength = 300, ToolTip = "可填英文服装描述，例如 blue dress, black shoes；只用于推测缺失部分和重绘。" };
    private readonly CheckBox eyes = new CheckBox { Content = "眼睛跟随鼠标与眨眼", IsChecked = true };
    private readonly Slider radius = new Slider { Minimum = 1, Maximum = 70, Value = 15 };
    private readonly TextBlock status = new TextBlock { Text = "选择或拖入一张角色图片开始。", TextWrapping = TextWrapping.Wrap };
    private readonly PetSprite preview = new PetSprite();
    private readonly Border stage;
    private readonly Button save = new Button { Content = "保存并使用", Height = 38, IsEnabled = false };
    private readonly Button showCompletion = new Button { Content = "查看第一步补全结果", IsEnabled = false, Margin = new Thickness(0, 8, 0, 0) };
    private readonly DispatcherTimer timer;
    private BitmapSource source;
    private ImportResult result;
    private int picking;
    private bool updating;
    private bool busy;
    private AiImport job;
    private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();

    public SkinEditor(Action<PetSkin> apply)
    {
        this.apply = apply;
        Title = "自定义桌宠皮肤";
        Width = 820;
        Height = 750;
        MinWidth = 740;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.FromRgb(246, 247, 251));
        AllowDrop = true;
        var root = new Grid { Margin = new Thickness(24) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition());
        var heading = new StackPanel { Margin = new Thickness(0, 0, 0, 20) };
        heading.Children.Add(new TextBlock { Text = "把喜欢的角色带到桌面", FontSize = 23, FontWeight = FontWeights.SemiBold });
        heading.Children.Add(new TextBlock
        {
            Text = "先选择是否补全身体，再决定是否转换 Q 版。补全阶段保护已有区域；缺失服装只能推测。",
            Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap
        });
        Grid.SetColumnSpan(heading, 2);
        root.Children.Add(heading);
        stage = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(66, 73, 93)),
            CornerRadius = new CornerRadius(16), Margin = new Thickness(0, 0, 22, 0),
            Padding = new Thickness(22), Child = preview
        };
        preview.Visibility = Visibility.Hidden;
        preview.MouseLeftButtonDown += PickEye;
        Grid.SetRow(stage, 1);
        root.Children.Add(stage);
        var panel = new StackPanel();
        var scroll = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetRow(scroll, 1);
        Grid.SetColumn(scroll, 1);
        root.Children.Add(scroll);
        var choose = new Button { Content = "选择图片 / 拖入图片", Height = 38 };
        choose.Click += (_, __) =>
        {
            var dialog = new OpenFileDialog { Filter = "图片|*.png;*.jpg;*.jpeg;*.bmp;*.webp;*.gif|所有文件|*.*" };
            if (dialog.ShowDialog(this) == true) LoadImage(dialog.FileName);
        };
        panel.Children.Add(choose);
        Label(panel, "皮肤名称", 16);
        panel.Children.Add(name);
        Label(panel, "第一步：人物补全（实验）", 8);
        completion.Items.Add("完整人物：不补全");
        completion.Items.Add("半身人物：补全下半身");
        completion.Items.Add("只有头像：补全身体");
        panel.Children.Add(completion);
        Label(panel, "缺失服装描述（选填，英文）", 0);
        panel.Children.Add(details);
        Label(panel, "第二步：Q 版转换（可选）", 8);
        panel.Children.Add(chibi);
        Label(panel, "Q 版重绘强度", 0);
        panel.Children.Add(strength);
        strength.IsEnabled = chibi.IsChecked == true;
        chibi.Checked += (_, __) => strength.IsEnabled = true;
        chibi.Unchecked += (_, __) => strength.IsEnabled = false;
        panel.Children.Add(reference);
        Label(panel, "参考图约束强度", 0);
        panel.Children.Add(referenceStrength);
        var installReference = new Button { Content = "安装参考图组件（约 2.6 GB）", Margin = new Thickness(0, 6, 0, 8) };
        installReference.Click += (_, __) => InstallReference();
        panel.Children.Add(installReference);
        panel.Children.Add(background);
        panel.Children.Add(new TextBlock
        {
            Text = "低强度更接近原图，但 Q 版变化较小。重绘无法保证角色完全一致；已有 Q 版图建议关闭重绘。",
            Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.DimGray, FontSize = 12
        });
        var process = new Button { Content = "重新智能识别", Height = 30, Margin = new Thickness(0, 8, 0, 16) };
        process.Click += (_, __) => Generate();
        panel.Children.Add(process);
        panel.Children.Add(eyes);
        var positions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var left = new Button { Content = "点选画面左眼", Padding = new Thickness(6) };
        var right = new Button { Content = "点选画面右眼", Padding = new Thickness(6), Margin = new Thickness(8, 0, 0, 0) };
        left.Click += (_, __) => BeginPick(1);
        right.Click += (_, __) => BeginPick(2);
        positions.Children.Add(left); positions.Children.Add(right);
        panel.Children.Add(positions);
        Label(panel, "眼睛覆盖范围", 10);
        panel.Children.Add(radius);
        panel.Children.Add(new TextBlock
        {
            Text = "移动鼠标检查视线。可点选眼睛中心微调，覆盖范围用于限定原虹膜的移动区域。",
            FontSize = 12, Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 14)
        });
        panel.Children.Add(status);
        panel.Children.Add(showCompletion);
        showCompletion.Click += (_, __) =>
        {
            if (result == null || result.CompletedImage == null) return;
            new Window { Title = "补全结果（转 Q 版前）", Width = 600, Height = 680, Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = new Image { Source = result.CompletedImage, Stretch = Stretch.Uniform } }.Show();
        };
        save.Margin = new Thickness(0, 18, 0, 0);
        save.Click += (_, __) => SaveSkin();
        panel.Children.Add(save);
        radius.ValueChanged += (_, __) => Refresh();
        eyes.Checked += (_, __) => Refresh();
        eyes.Unchecked += (_, __) => Refresh();
        name.TextChanged += (_, __) => Refresh();
        Drop += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (paths.Length > 0) LoadImage(paths[0]);
                e.Handled = true;
            }
        };
        DragOver += (_, e) =>
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        Content = root;
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        timer.Tick += (_, __) => { if (busy) PollImport(); else AnimatePreview(); };
        timer.Start();
        Closed += (_, __) => { timer.Stop(); if (job != null) job.Dispose(); };
    }

    private void InstallReference()
    {
        if (busy) { status.Text = "请先等待当前生成完成，再安装参考图组件。"; return; }
        try
        {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = Path.Combine(root, "ai-runtime", "Scripts", "python.exe"),
                Arguments = "\"" + Path.Combine(root, "setup_reference.py") + "\"",
                WorkingDirectory = root, UseShellExecute = true
            });
            status.Text = "下载窗口已打开。完成后点击“重新智能识别”；下载失败可重新点击继续。";
        }
        catch (Exception ex) { status.Text = "无法启动安装：" + ex.Message; }
    }

    private static void Label(Panel panel, string text, double top)
    {
        panel.Children.Add(new TextBlock { Text = text, Margin = new Thickness(0, top, 0, 5) });
    }

    private void LoadImage(string path)
    {
        if (busy) return;
        try
        {
            source = ImportImage.Read(path);
            name.Text = Path.GetFileNameWithoutExtension(path);
            Generate();
        }
        catch (Exception ex) { status.Text = "读取失败，请换一张图片。" + ex.Message; }
    }

    private void Generate()
    {
        if (source == null || busy) return;
        busy = true;
        save.IsEnabled = false;
        showCompletion.IsEnabled = false;
        status.Text = "正在启动本地重绘与识别，请稍候…";
        result = null;
        preview.Visibility = Visibility.Hidden;
        bool remove = background.IsChecked == true;
        try
        {
            string mode = completion.SelectedIndex == 1 ? "half" : completion.SelectedIndex == 2 ? "portrait" : "none";
            job = new AiImport(source, remove, chibi.IsChecked == true, strength.Value, mode,
                reference.IsChecked == true && (chibi.IsChecked == true || mode != "none"), referenceStrength.Value, details.Text);
        }
        catch (Exception ex)
        {
            busy = false;
            status.Text = "启动识别失败。" + ex.Message;
        }
    }

    private void PollImport()
    {
        try
        {
            if (!job.Finished) { status.Text = job.Progress; return; }
            result = job.Read();
            updating = true;
            radius.Maximum = Math.Min(result.Image.PixelWidth, result.Image.PixelHeight) / 8.0;
            radius.Value = Math.Max(1, Math.Min(radius.Maximum, result.Radius));
            eyes.IsChecked = result.EyesFound;
            updating = false;
            picking = 0;
            preview.Cursor = Cursors.Arrow;
            preview.Visibility = Visibility.Visible;
            status.Text = result.EyesFound ? "AI 已定位双眼。移动鼠标查看原虹膜跟随效果。" :
                "主体已处理。未可靠识别双眼，可点选两只眼睛后开启鼠标跟随。";
            Refresh();
        }
        catch (Exception ex)
        {
            result = null;
            preview.Visibility = Visibility.Hidden;
            status.Text = "识别失败。" + ex.Message;
        }
        updating = false;
        job.Dispose();
        job = null;
        busy = false;
        save.IsEnabled = result != null;
        showCompletion.IsEnabled = result != null && result.CompletedImage != null;
    }

    private void BeginPick(int eye)
    {
        if (result == null || busy) return;
        picking = eye;
        preview.Cursor = Cursors.Cross;
        status.Text = eye == 1 ? "在预览中点击画面左边眼睛的中心。" : "在预览中点击画面右边眼睛的中心。";
    }

    private void PickEye(object sender, MouseButtonEventArgs e)
    {
        if (picking == 0 || result == null) return;
        Point point = e.GetPosition(preview);
        var layout = new SpriteLayout(preview.RenderSize, 0, preview.Skin.CharacterBounds);
        var pixel = new Point((point.X - layout.Left) / layout.Scale, (point.Y - layout.Top) / layout.Scale);
        if (!preview.Skin.ImageRect.Contains(pixel)) return;
        if (picking == 1) result.Left = pixel; else result.Right = pixel;
        picking = 0;
        preview.Cursor = Cursors.Arrow;
        eyes.IsChecked = true;
        status.Text = "眼睛位置已更新。移动鼠标检查效果，调整覆盖范围以盖住原来的虹膜。";
        Refresh();
    }

    private PetSkin CurrentSkin()
    {
        double scale = radius.Value / Math.Max(1, result.Radius);
        Vector left = result.OriginalEyes ? result.LeftRadii * scale : new Vector(radius.Value, radius.Value * 1.05);
        Vector right = result.OriginalEyes ? result.RightRadii * scale : left;
        return new PetSkin(string.IsNullOrWhiteSpace(name.Text) ? "我的皮肤" : name.Text.Trim(),
            result.Image, result.Left, result.Right, eyes.IsChecked == true ? radius.Value : 0,
            ImportImage.EyeColor(result.Image, result.Left), left, right);
    }

    private void Refresh()
    {
        if (updating || result == null) return;
        preview.Skin = CurrentSkin();
        preview.InvalidateVisual();
    }

    private void AnimatePreview()
    {
        if (result == null || !IsVisible) return;
        var skin = preview.Skin;
        Point mouse = Mouse.GetPosition(preview);
        var layout = new SpriteLayout(preview.RenderSize, 0, skin.CharacterBounds);
        Vector left = mouse - layout.ToLocal(skin.LeftEye);
        Vector right = mouse - layout.ToLocal(skin.RightEye);
        left /= Math.Max(16, left.Length);
        right /= Math.Max(16, right.Length);
        double phase = clock.Elapsed.TotalSeconds % 3.6;
        double blink = phase < 0.18 ? Math.Sin(Math.PI * phase / 0.18) : 0;
        preview.Update(left, right, 0, picking > 0 ? 0 : blink, 2);
    }

    private void SaveSkin()
    {
        if (result == null || busy) return;
        try
        {
            var skin = CurrentSkin();
            CustomSkinStore.Save(skin);
            apply(skin);
            Close();
        }
        catch (Exception ex) { status.Text = "保存失败。" + ex.Message; }
    }
}
