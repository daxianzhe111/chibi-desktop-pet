using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        bool first;
        using (var instance = new Mutex(true, @"Local\ChibiDesktopPet", out first))
        {
            if (first)
                new Application().Run(new PetWindow());
        }
    }
}

internal sealed class PetWindow : Window
{
    private readonly PetSprite sprite = new PetSprite();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly DispatcherTimer timer;
    private Point pressScreen;
    private Point pressWindow;
    private bool dragging;
    private double reactionTime = double.NegativeInfinity;
    private double nextBlink = 2.8;
    private readonly Random random = new Random();
    private Vector leftGaze;
    private Vector rightGaze;
    private readonly List<PetSkin> skins = new List<PetSkin>(PetSkin.Choices);
    private MenuItem skinMenu;
    private SkinEditor editor;
    private readonly TextBlock nameLabel = new TextBlock
    {
        FontSize = 11, Foreground = Brushes.White, TextAlignment = TextAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(7, 2, 7, 2)
    };
    private readonly Border namePlate;
    internal PetSprite Sprite { get { return sprite; } }

    public PetWindow()
    {
        Title = PetName.Load(sprite.Skin);
        Width = 112;
        Height = 166;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        UseLayoutRounding = true;
        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition());
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(20) });
        layout.Children.Add(sprite);
        namePlate = new Border
        {
            Child = nameLabel, CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Color.FromArgb(205, 49, 57, 78)),
            HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = Width, VerticalAlignment = VerticalAlignment.Top
        };
        namePlate.SetBinding(MaxWidthProperty, new System.Windows.Data.Binding("ActualWidth") { Source = this });
        Grid.SetRow(namePlate, 1);
        layout.Children.Add(namePlate);
        Content = layout;
        UpdateName();

        var menu = new ContextMenu();
        skins.AddRange(CustomSkinStore.Load());
        skinMenu = CreateSkinMenu();
        menu.Items.Add(skinMenu);
        AddItem(menu.Items, "自定义皮肤…", OpenEditor);
        AddItem(menu.Items, "修改名字…", RenamePet);
        var deleteSkin = new MenuItem { Header = "删除当前自定义皮肤…", IsEnabled = false };
        deleteSkin.Click += (_, __) => DeleteCurrentSkin();
        menu.Items.Add(deleteSkin);
        menu.Opened += (_, __) => deleteSkin.IsEnabled = CustomSkinStore.CanDelete(sprite.Skin);
        var sizes = new MenuItem { Header = "大小" };
        AddItem(sizes.Items, "迷你", () => ResizePet(84));
        AddItem(sizes.Items, "小（默认）", () => ResizePet(112));
        AddItem(sizes.Items, "中", () => ResizePet(152));
        menu.Items.Add(sizes);
        menu.Items.Add(new Separator());
        AddItem(menu.Items, "退出", Close);
        ContextMenu = menu;

        timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(25) };
        timer.Tick += (_, __) => Animate();
        Loaded += (_, __) =>
        {
            Rect area = WorkArea(Forms.Screen.PrimaryScreen);
            Left = area.Right - Width - 20;
            Top = area.Bottom - Height - 14;
            Animate();
            timer.Start();
        };
        Closed += (_, __) => { timer.Stop(); if (editor != null) editor.Close(); };
        MouseLeftButtonDown += BeginDrag;
        MouseMove += MoveDrag;
        MouseLeftButtonUp += EndDrag;
        LostMouseCapture += (_, __) => dragging = false;
    }

    private void DeleteCurrentSkin()
    {
        PetSkin skin = sprite.Skin;
        if (!CustomSkinStore.CanDelete(skin)) return;
        if (MessageBox.Show(this, "确定删除自定义皮肤“" + PetName.Load(skin) + "”？",
            "删除自定义皮肤", MessageBoxButton.YesNo, MessageBoxImage.Question,
            MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try
        {
            CustomSkinStore.Delete(skin);
        }
        catch (Exception ex)
        {
            if (!(ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is ArgumentException)) throw;
            MessageBox.Show(this, "删除失败，皮肤已保留。\n" + ex.Message, "删除自定义皮肤",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        skins.Remove(skin);
        sprite.Skin = PetSkin.Choices[0];
        UpdateName();
        skinMenu = CreateSkinMenu();
        ContextMenu.Items[0] = skinMenu;
        Animate();
    }

    private void RenamePet()
    {
        string renamed = PetName.Edit(this, sprite.Skin);
        if (renamed == null) return;
        UpdateName();
        skinMenu = CreateSkinMenu();
        ContextMenu.Items[0] = skinMenu;
    }

    private void UpdateName()
    {
        string name = PetName.Load(sprite.Skin);
        Title = name;
        nameLabel.Text = name;
        nameLabel.ToolTip = name;
        Color color = sprite.Skin.ThemeColor;
        namePlate.Background = new SolidColorBrush(Color.FromArgb(240,
            (byte)(18 + color.R * 0.27), (byte)(18 + color.G * 0.27), (byte)(18 + color.B * 0.27)));
        namePlate.BorderBrush = new SolidColorBrush(Color.FromArgb(220,
            (byte)(70 + color.R * 0.65), (byte)(70 + color.G * 0.65), (byte)(70 + color.B * 0.65)));
        namePlate.BorderThickness = new Thickness(1);
        nameLabel.Foreground = new SolidColorBrush(Color.FromRgb(
            (byte)(205 + color.R * 0.19), (byte)(205 + color.G * 0.19), (byte)(205 + color.B * 0.19)));
    }

    private void OpenEditor()
    {
        if (editor != null) { editor.Activate(); return; }
        editor = new SkinEditor(skin =>
        {
            skins.Add(skin);
            sprite.Skin = skin;
            UpdateName();
            skinMenu = CreateSkinMenu();
            ContextMenu.Items[0] = skinMenu;
            Animate();
        });
        editor.Closed += (_, __) => editor = null;
        editor.Show();
    }

    private MenuItem CreateSkinMenu()
    {
        var menu = new MenuItem { Header = "皮肤" };
        MenuItem selected = null;
        foreach (PetSkin skin in skins)
        {
            var item = new MenuItem
            {
                Header = PetName.Load(skin),
                ToolTip = skin.Name,
                IsCheckable = true,
                IsChecked = skin == sprite.Skin
            };
            if (item.IsChecked)
                selected = item;
            item.Click += (_, __) =>
            {
                selected.IsChecked = false;
                selected = item;
                selected.IsChecked = true;
                sprite.Skin = skin;
                UpdateName();
                Animate();
            };
            menu.Items.Add(item);
        }
        return menu;
    }

    private static void AddItem(ItemCollection items, string label, Action action)
    {
        var item = new MenuItem { Header = label };
        item.Click += (_, __) => action();
        items.Add(item);
    }

    private static Point CursorScreen()
    {
        var cursor = Forms.Cursor.Position;
        return new Point(cursor.X, cursor.Y);
    }

    private Rect WorkArea(Forms.Screen screen)
    {
        var area = screen.WorkingArea;
        Matrix transform = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
        return new Rect(transform.Transform(new Point(area.Left, area.Top)),
            transform.Transform(new Point(area.Right, area.Bottom)));
    }

    private void ResizePet(double width)
    {
        var center = PointToScreen(new Point(ActualWidth / 2, ActualHeight / 2));
        var screen = Forms.Screen.FromPoint(new System.Drawing.Point((int)center.X, (int)center.Y));
        var area = WorkArea(screen);
        double height = Math.Round(width * 1.30) + 20;
        Left = Clamp(Left + Width - width, area.Left, area.Right - width);
        Top = Clamp(Top + Height - height, area.Top, area.Bottom - height);
        Width = width;
        Height = height;
    }

    private static double Clamp(double value, double min, double max)
    {
        return Math.Max(min, Math.Min(value, max));
    }

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        pressScreen = CursorScreen();
        pressWindow = new Point(Left, Top);
        dragging = false;
        CaptureMouse();
        e.Handled = true;
    }

    private void MoveDrag(object sender, MouseEventArgs e)
    {
        if (!IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed)
            return;

        var transform = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
        Vector delta = transform.Transform(CursorScreen() - pressScreen);
        if (!dragging && delta.Length < SystemParameters.MinimumHorizontalDragDistance)
            return;

        dragging = true;
        Left = pressWindow.X + delta.X;
        Top = pressWindow.Y + delta.Y;
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured)
            return;

        if (!dragging)
            reactionTime = clock.Elapsed.TotalSeconds;
        ReleaseMouseCapture();
        e.Handled = true;
    }

    private void Animate()
    {
        double t = clock.Elapsed.TotalSeconds;
        double reaction = t - reactionTime;
        double hop = reaction < 0.46 ? Math.Sin(Math.PI * reaction / 0.46) * 90 : 0;
        double lift = Math.Sin(t * 2.5) * 12 - hop;
        double phase = (t - nextBlink) / 0.18;
        double blink = phase >= 0 && phase <= 1 ? Math.Sin(Math.PI * phase) : 0;
        if (phase > 1)
            nextBlink = t + 2.4 + random.NextDouble() * 2.4;

        Point cursor = sprite.PointFromScreen(CursorScreen());
        var skin = sprite.Skin;
        var layout = new SpriteLayout(sprite.RenderSize, lift, skin.CharacterBounds);
        leftGaze += (Gaze(cursor - layout.ToLocal(skin.LeftEye)) - leftGaze) * 0.65;
        rightGaze += (Gaze(cursor - layout.ToLocal(skin.RightEye)) - rightGaze) * 0.65;
        sprite.Update(leftGaze, rightGaze, lift, blink, reaction);
    }

    private static Vector Gaze(Vector direction)
    {
        return direction / Math.Max(16, direction.Length);
    }
}

internal struct SpriteLayout
{
    public readonly double Scale;
    public readonly double Left;
    public readonly double Top;

    public SpriteLayout(Size size, double lift, Rect character)
    {
        double heightRatio = character.Height / 1277;
        Scale = Math.Min(size.Width / character.Width, size.Height / (1490 * heightRatio));
        Left = (size.Width - character.Width * Scale) / 2 - character.Left * Scale;
        Top = size.Height - (character.Bottom + (13 - lift) * heightRatio) * Scale;
    }

    public Point ToLocal(Point point)
    {
        return new Point(Left + point.X * Scale, Top + point.Y * Scale);
    }
}

internal sealed class PetSprite : FrameworkElement
{
    private static readonly Geometry Heart = PetSkin.ParseShape(
        "M 0,29 C -8,19 -28,7 -28,-6 C -28,-21 -10,-26 0,-12 C 10,-26 28,-21 28,-6 C 28,7 8,19 0,29 Z");

    private static readonly Brush Pink = PetSkin.Solid(0xFF8FAB);
    private static readonly Brush PalePink = PetSkin.Solid(0xFFC7DB);
    private static readonly Brush White = PetSkin.Solid(0xFFF9F4);
    private static readonly Pen LidLine = new Pen(PetSkin.Solid(0x4B2A31), 7);
    private Vector leftGaze;
    private Vector rightGaze;
    private double lift;
    private double blink;
    private double reaction = 2;

    public PetSkin Skin { get; set; }

    public PetSprite()
    {
        Skin = PetSkin.Choices[0];
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    public void Update(Vector left, Vector right, double lift, double blink, double reaction)
    {
        leftGaze = left;
        rightGaze = right;
        this.lift = lift;
        this.blink = blink;
        this.reaction = reaction;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        Draw(dc, RenderSize, leftGaze, rightGaze, lift, blink, reaction);
    }

    public void Draw(DrawingContext dc, Size size, Vector left, Vector right,
        double lift, double blink, double reaction)
    {
        Rect character = Skin.CharacterBounds;
        var layout = new SpriteLayout(size, lift, character);
        if (layout.Scale <= 0)
            return;

        dc.PushTransform(new TranslateTransform(layout.Left, layout.Top));
        dc.PushTransform(new ScaleTransform(layout.Scale, layout.Scale));
        dc.DrawImage(Skin.Artwork, Skin.ImageRect);
        if (Skin.AnimateEyes)
        {
            DrawEye(dc, Skin.LeftOpening, Skin.LeftEye, left, blink);
            DrawEye(dc, Skin.RightOpening, Skin.RightEye, right, blink);
        }
        if (reaction < 0.95)
        {
            double opacity = Math.Min(1, (0.95 - reaction) * 3.5);
            dc.PushOpacity(opacity);
            DrawHeart(dc, character.X + character.Width * 0.707 + reaction * 95,
                character.Y + character.Height * 0.139 - reaction * 204, 1.24, Pink);
            DrawHeart(dc, character.X + character.Width * 0.803 + reaction * 110,
                character.Y + character.Height * 0.251 - reaction * 180, 0.70, PalePink);
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
    }

    private void DrawEye(DrawingContext dc, Geometry opening, Point origin, Vector gaze, double blink)
    {
        dc.PushClip(opening);
        if (Skin.Custom)
            dc.DrawGeometry(White, null, opening);
        if (Skin.OriginalEyes)
        {
            Rect area = opening.Bounds;
            dc.PushTransform(new TranslateTransform(gaze.X * area.Width * 0.16,
                gaze.Y * area.Height * 0.13));
            dc.PushClip(opening);
            dc.DrawImage(Skin.Artwork, Skin.ImageRect);
            dc.Pop();
            dc.Pop();
        }
        else
        {
            Vector scale = Skin.IrisScale;
            dc.PushTransform(new TranslateTransform(origin.X + gaze.X * 27 * scale.X,
                origin.Y + gaze.Y * 22 * scale.Y));
            dc.PushTransform(new ScaleTransform(scale.X, scale.Y));
            dc.DrawEllipse(Skin.IrisEdge, null, new Point(), 43, 48);
            dc.DrawEllipse(Skin.Iris, null, new Point(), 40, 45);
            dc.DrawEllipse(Skin.InnerLight, null, new Point(1, 29), 25, 15);
            dc.DrawEllipse(Skin.Pupil, null, new Point(0, -7), 17, 23);
            dc.DrawEllipse(White, null, new Point(-15, -24), 12, 12);
            dc.DrawEllipse(White, null, new Point(11, -31), 4.5, 4.5);
            dc.Pop();
            dc.Pop();
        }

        if (blink > 0)
        {
            Rect bounds = opening.Bounds;
            dc.DrawRectangle(Skin.Eyelid, null,
                new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height * blink));
            double y = bounds.Y + bounds.Height * (0.12 + 0.60 * blink);
            if (blink > 0.67)
            {
                var line = new StreamGeometry();
                using (var path = line.Open())
                {
                    path.BeginFigure(new Point(bounds.Left + 8, y), false, false);
                    path.QuadraticBezierTo(new Point(origin.X, y - bounds.Height * 0.30),
                        new Point(bounds.Right - 8, y - 3), true, false);
                }
                dc.DrawGeometry(null, LidLine, line);
            }
        }
        dc.Pop();
    }

    private static void DrawHeart(DrawingContext dc, double x, double y, double scale, Brush fill)
    {
        dc.PushTransform(new TranslateTransform(x, y));
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.DrawGeometry(fill, null, Heart);
        dc.Pop();
        dc.Pop();
    }

}
