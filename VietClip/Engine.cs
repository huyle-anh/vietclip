using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;

namespace VietClip;

internal sealed class Engine(Dispatcher dispatcher, Action<JsonElement> receive) : IDisposable
{
    Process? worker;
    internal void Start(string directory)
    {
        Dispose();
        var path = Path.Combine(AppContext.BaseDirectory, "engine");
        var info = new ProcessStartInfo(Path.Combine(path, "node.exe"))
        {
            WorkingDirectory = path, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
            ArgumentList = { "worker.mjs", Path.Combine(directory, "models") }
        };
        var child = new Process { StartInfo = info };
        child.OutputDataReceived += (_, e) => dispatcher.InvokeAsync(() =>
        {
            if (worker != child) return;
            try { receive(JsonSerializer.Deserialize<JsonElement>(e.Data ?? """{"status":"failed"}""")); }
            catch (JsonException) { }
        });
        if (!child.Start()) throw new InvalidOperationException();
        worker = child;
        child.BeginOutputReadLine();
    }

    internal void Send(int id, string? text)
    {
        try { worker?.StandardInput.WriteLine(JsonSerializer.Serialize(new {id, text})); }
        catch (IOException) { receive(JsonSerializer.Deserialize<JsonElement>("""{"status":"failed"}""")); }
    }

    public void Dispose()
    {
        var child = worker;
        worker = null;
        if (child == null) return;
        try { if (!child.HasExited) child.Kill(true); }
        catch (InvalidOperationException) { }
        child.Dispose();
    }
}
