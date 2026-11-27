using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

internal static class PetName
{
    private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pet-name.xml");

    public static string Load(PetSkin skin)
    {
        try
        {
            if (File.Exists(FilePath))
            {
                XElement root = XElement.Load(FilePath);
                XElement saved = root.Elements("skin").FirstOrDefault(x => (string)x.Attribute("id") == skin.Id);
                if (saved != null) return Validate((string)saved.Element("name"));
                if (skin.Id == PetSkin.Choices[0].Id && root.Element("name") != null)
                    return Validate((string)root.Element("name"));
            }
        }
        catch (Exception ex)
        {
            if (!(ex is IOException || ex is UnauthorizedAccessException ||
                ex is System.Xml.XmlException || ex is ArgumentException)) throw;
        }
        return skin.Name;
    }

    private static string Validate(string value)
    {
        value = (value ?? "").Trim();
        if (value.Length == 0 || value.Length > 20)
            throw new ArgumentException("请输入 1～20 个字符的名字。");
        foreach (char character in value)
            if (char.IsControl(character))
                throw new ArgumentException("名字请使用单行文字。");
        return value;
    }

    public static string Save(PetSkin skin, string value)
    {
        string name = Validate(value);
        string temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            XElement root = File.Exists(FilePath) ? XElement.Load(FilePath) : new XElement("pet");
            XElement saved = root.Elements("skin").FirstOrDefault(x => (string)x.Attribute("id") == skin.Id);
            if (saved == null)
            {
                saved = new XElement("skin", new XAttribute("id", skin.Id));
                root.Add(saved);
            }
            saved.SetElementValue("name", name);
            root.Save(temporary);
            if (File.Exists(FilePath))
                File.Replace(temporary, FilePath, null);
            else
                File.Move(temporary, FilePath);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
        return name;
    }

    public static string Edit(Window owner, PetSkin skin)
    {
        var dialog = new Window
        {
            Title = "给桌宠起名字",
            Width = 340, Height = 205,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Owner = owner, Topmost = true
        };
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "给“" + skin.Name + "”起名字（最多 20 个字符）",
            TextTrimming = TextTrimming.CharacterEllipsis });
        var input = new TextBox { Text = Load(skin), MaxLength = 20, Margin = new Thickness(0, 10, 0, 8) };
        panel.Children.Add(input);
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.Firebrick };
        panel.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0) };
        var cancel = new Button { Content = "取消", IsCancel = true, MinWidth = 70, Padding = new Thickness(8, 4, 8, 4) };
        var save = new Button { Content = "保存", IsDefault = true, MinWidth = 70, Padding = new Thickness(8, 4, 8, 4),
            Margin = new Thickness(8, 0, 0, 0) };
        string result = null;
        save.Click += (_, __) =>
        {
            try
            {
                result = Save(skin, input.Text);
                dialog.DialogResult = true;
            }
            catch (Exception ex)
            {
                if (!(ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException ||
                    ex is System.Xml.XmlException)) throw;
                error.Text = ex.Message;
            }
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        dialog.Loaded += (_, __) => { input.Focus(); input.SelectAll(); };
        return dialog.ShowDialog() == true ? result : null;
    }
}
