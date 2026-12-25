using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VietClip;

internal static class CopyFallback
{
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern nint GetClipboardOwner();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] static extern bool OpenClipboard(nint owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern nint SetClipboardData(uint format, nint data);
    [DllImport("kernel32.dll")] static extern nint GlobalAlloc(uint flags, nuint size);
    [DllImport("kernel32.dll")] static extern nint GlobalLock(nint handle);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(nint handle);
    [DllImport("kernel32.dll")] static extern nint GlobalFree(nint handle);

    internal static async Task<string?> Read(nint source, nint owner, Func<bool> active)
    {
        if (new[]{1, 16, 17, 18, 91, 92}.AnyDown()) return null;
        uint before = GetClipboardSequenceNumber();
        var data = Clipboard.GetDataObject();
        foreach (var format in data?.GetFormats(false) ?? Array.Empty<string>())
            if (format is not ("UnicodeText" or "Text" or "OEMText" or "Locale")) return null;
        string? saved = Clipboard.ContainsText() ? Clipboard.GetText() : null;
        if (saved == null && data?.GetFormats(false).Length > 0) return null;
        if (!active() || before != GetClipboardSequenceNumber()) return null;
        SendKeys.SendWait("^c");
        for (int i = 0; i < 20; i++)
        {
            await Task.Delay(20);
            uint copied = GetClipboardSequenceNumber();
            if (copied == before) continue;
            GetWindowThreadProcessId(source, out var pid);
            GetWindowThreadProcessId(GetClipboardOwner(), out var writer);
            if (pid == 0 || writer != pid) return null;
            try
            {
                var text = Clipboard.GetText();
                Restore(owner, copied, saved);
                return active() ? text : null;
            }
            catch (ExternalException) { }
        }
        return null;
    }

    static bool AnyDown(this int[] keys) => Array.Exists(keys, Selection.Down);

    static void Restore(nint owner, uint sequence, string? saved)
    {
        nint memory = 0;
        try
        {
            if (saved != null)
            {
                var chars = (saved + '\0').ToCharArray();
                memory = GlobalAlloc(2, (nuint)(chars.Length * 2));
                if (memory == 0) return;
                var ptr = GlobalLock(memory);
                if (ptr == 0) return;
                Marshal.Copy(chars, 0, ptr, chars.Length);
                GlobalUnlock(memory);
            }
            if (!OpenClipboard(owner)) throw new ExternalException();
            try
            {
                if (GetClipboardSequenceNumber() != sequence || !EmptyClipboard()) return;
                if (memory != 0 && SetClipboardData(13, memory) != 0) memory = 0;
            }
            finally { CloseClipboard(); }
        }
        finally { if (memory != 0) GlobalFree(memory); }
    }
}
