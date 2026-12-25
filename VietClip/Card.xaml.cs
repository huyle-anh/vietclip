using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Point = System.Drawing.Point;
using Screen = System.Windows.Forms.Screen;

namespace VietClip;

public partial class Card : Window
{
    [DllImport("user32.dll")] static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLongW(nint hwnd, int index, int style);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    internal readonly nint Handle;

    public Card()
    {
        InitializeComponent();
        Handle = new WindowInteropHelper(this).EnsureHandle();
        SetWindowLongW(Handle, -20, GetWindowLongW(Handle, -20) | 0x08000080);
        HwndSource.FromHwnd(Handle).AddHook(NoActivate);
    }

    static nint NoActivate(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        const int WM_MOUSEACTIVATE = 0x21;
        const int MA_NOACTIVATE = 3;
        if (msg != WM_MOUSEACTIVATE) return 0;
        handled = true;
        return MA_NOACTIVATE;
    }

    internal void Display(Point point, string original, string? result, bool failed = false)
    {
        bool dark = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1) is 0;
        Panel.Background = dark ? new SolidColorBrush(Color.FromRgb(33,36,43)) : Brushes.White;
        Foreground = dark ? Brushes.WhiteSmoke : Brushes.MidnightBlue;
        LanguageLabel.Foreground = dark ? Brushes.Turquoise : Brushes.Teal;
        Original.Text = original;
        Translated.Text = failed ? "Không thể dịch. Vui lòng thử lại." : result ?? "Đang dịch…";
        Copy.Visibility = result == null ? Visibility.Collapsed : Visibility.Visible;
        Copy.Content = "⧉  Sao chép";
        Scroll.ScrollToTop();
        var area = Screen.FromPoint(point).WorkingArea;
        if (!IsVisible)
        {
            Opacity = 0;
            SetWindowPos(Handle, -1, area.Left, area.Top, 0, 0, 0x11);
            Show();
        }
        var dpi = VisualTreeHelper.GetDpi(this);
        Width = Math.Min(354, area.Width / dpi.DpiScaleX);
        Scroll.MaxHeight = Math.Clamp(area.Height / dpi.DpiScaleY - 145, 30, 260);
        UpdateLayout();
        int w = (int)Math.Ceiling(ActualWidth * dpi.DpiScaleX);
        int h = (int)Math.Ceiling(ActualHeight * dpi.DpiScaleY);
        int gap = (int)(12 * dpi.DpiScaleY);
        int x = Math.Clamp(point.X - w/2, area.Left, Math.Max(area.Left, area.Right - w));
        int y = point.Y + gap + h <= area.Bottom ? point.Y + gap : point.Y - gap - h;
        SetWindowPos(Handle, -1, x, Math.Max(area.Top, y), 0, 0, 0x11);
        Opacity = 1;
    }

    void Dismiss(object sender, RoutedEventArgs e) => Hide();
    void CopyText(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(Translated.Text); Copy.Content = "✓  Đã sao chép"; }
        catch (ExternalException) { Copy.Content = "Thử lại"; }
    }
}
