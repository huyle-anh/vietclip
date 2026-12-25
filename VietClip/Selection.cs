using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace VietClip;

internal static class Selection
{
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    internal static bool Down(int key) => GetAsyncKeyState(key) < 0;

    internal static bool Allowed(nint window, string[] excluded)
    {
        GetWindowThreadProcessId(window, out var pid);
        if (pid == 0 || pid == Environment.ProcessId) return false;
        using var process = Process.GetProcessById((int)pid);
        return !excluded.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase);
    }

    internal record Result(string? Text, bool CanCopy = false);
    internal static Result Read(nint window, System.Drawing.Point point, bool mouse, string[] excluded)
    {
        if (!Allowed(window, excluded)) return new(null);
        var focus = AutomationElement.FocusedElement;
        if (focus == null || focus.Current.IsPassword) return new(null);
        var target = mouse ? AutomationElement.FromPoint(new System.Windows.Point(point.X, point.Y)) : focus;
        if (target == null) return new(null);
        var root = AutomationElement.FromHandle(window);
        var chain = new List<AutomationElement>();
        for (var element = target; element != null; element = TreeWalker.ControlViewWalker.GetParent(element))
        {
            if (element.Current.IsPassword) return new(null);
            chain.Add(element);
            if (Automation.Compare(root, element)) break;
        }
        if (chain.Count == 0 || !Automation.Compare(root, chain[^1])) return new(null);

        bool supported = false;
        foreach (var element in chain)
        {
            if (element.TryGetCurrentPattern(TextPattern.Pattern, out var value))
            {
                var pattern = (TextPattern)value;
                if (pattern.SupportedTextSelection != SupportedTextSelection.None)
                {
                    supported = true;
                    foreach (var range in pattern.GetSelection())
                    {
                        var text = range.GetText(12001);
                        if (!string.IsNullOrWhiteSpace(text))
                            return new(text);
                    }
                }
            }
        }
        var type = focus.Current.ControlType;
        return new(null, !supported && Safe(focus) && (type == ControlType.Edit || type == ControlType.Document));
    }

    static bool Safe(AutomationElement element) =>
        element.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty, true) is false;

    internal static bool Valid(string text) =>
        text.Length is > 0 and <= 12000 && text.Any(char.IsLetter) &&
        !Uri.TryCreate(text, UriKind.Absolute, out _) &&
        !System.Text.RegularExpressions.Regex.IsMatch(text, @"^(?:www\.|[^\s/]+\.[a-zA-Z]{2,}(?:[/?#]|$))",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
}
