using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace VietClip;

internal record Settings(string[] Excluded, bool Fallback)
{
    internal static readonly string Data = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VietClip");
    static readonly string FileName = Path.Combine(Data, "settings.json");

    internal static Settings Load()
    {
        Directory.CreateDirectory(Data);
        if (!File.Exists(FileName)) return new([], false);
        var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FileName));
        return settings?.Excluded != null ? settings : throw new InvalidDataException();
    }

    internal Settings Edit()
    {
        var list = new TextBox { Text = string.Join(Environment.NewLine, Excluded), AcceptsReturn = true,
            Height = 140, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0,8,0,14) };
        var fallback = new CheckBox { IsChecked = Fallback, Content = "Dùng Ctrl+C khi không đọc được vùng chọn" };
        var save = new Button { Content = "Lưu", Padding = new Thickness(18,5,18,5), HorizontalAlignment = HorizontalAlignment.Right };
        var window = new Window { Title = "Cài đặt VietClip", Width = 410, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, ResizeMode = ResizeMode.NoResize,
            Content = new StackPanel { Margin = new Thickness(20), Children = {
                new TextBlock { Text = "Ứng dụng loại trừ, mỗi dòng một tên (ví dụ chrome.exe)" },
                list, fallback,
                new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .75, Margin = new Thickness(0,6,0,16),
                    Text = "Ctrl+C có thể ghi vào lịch sử clipboard của Windows. Chỉ bật nếu bạn chấp nhận rủi ro này." },
                save } } };
        Settings updated = this;
        save.Click += (_, _) =>
        {
            var names = list.Text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? s[..^4] : s)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var next = new Settings(names, fallback.IsChecked == true);
            try
            {
                File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(next));
                File.Move(FileName + ".tmp", FileName, true);
                updated = next;
                window.Close();
            }
            catch (Exception) { MessageBox.Show(window, "Không thể lưu cài đặt."); }
        };
        window.ShowDialog();
        return updated;
    }
}
