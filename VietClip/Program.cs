using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Point = System.Drawing.Point;
using static VietClip.Selection;

namespace VietClip;

internal sealed class Program : Application
{
    readonly Card card;
    readonly Engine engine;
    readonly Forms.NotifyIcon tray;
    readonly Forms.ToolStripMenuItem status = new() { Enabled = false };
    readonly Forms.ToolStripMenuItem retry = new("Thử tải lại") { Visible = false };
    Settings settings;
    bool mouseSelection, paused, editing, ready, reading, waiting, left, other, keyboard, gesture, inCard;
    long due, lastClick;
    Point start, anchor;
    nint source;
    int version;
    string? original;
    static readonly int[] Navigation = [35,36,37,38,39,40,33,34];

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\VietClip", out var first);
        if (!first) return;
        Settings config;
        try { config = Settings.Load(); }
        catch (Exception)
        {
            MessageBox.Show($"Không thể đọc cài đặt trong {Settings.Data}. VietClip sẽ đóng để bảo vệ danh sách loại trừ.");
            return;
        }
        new Program(config).Run();
    }

    Program(Settings config)
    {
        settings = config;
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        card = new Card();
        engine = new Engine(Dispatcher, Receive);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(status);
        menu.Items.Add(retry);
        retry.Click += (_, _) => StartEngine();
        var pause = menu.Items.Add("Tạm dừng");
        pause.Click += (_, _) =>
        {
            paused = !paused;
            pause.Text = paused ? "Tiếp tục" : "Tạm dừng";
            Cancel();
        };
        menu.Items.Add("Cài đặt…", null, (_, _) =>
        {
            if (editing) return;
            editing = true;
            Cancel();
            settings = settings.Edit();
            editing = false;
        });
        menu.Items.Add("Thoát", null, (_, _) => Shutdown());
        tray = new Forms.NotifyIcon { Icon = System.Drawing.SystemIcons.Information,
            ContextMenuStrip = menu, Visible = true, Text = "VietClip" };
        Exit += (_, _) => { tray.Dispose(); menu.Dispose(); engine.Dispose(); };
        StartEngine();
        new DispatcherTimer(TimeSpan.FromMilliseconds(25), DispatcherPriority.Background, Tick, Dispatcher).Start();
    }

    void StartEngine()
    {
        ready = false;
        retry.Visible = false;
        status.Text = "Đang nạp mô hình…";
        try { engine.Start(Settings.Data); }
        catch (Exception) { Failed(); }
    }

    void Failed()
    {
        ready = false;
        retry.Visible = true;
        Cancel();
        if (status.Text == "Không thể nạp mô hình") return;
        status.Text = "Không thể nạp mô hình";
        tray.ShowBalloonTip(5000, "VietClip", "Kiểm tra kết nối và tệp ứng dụng, rồi chọn Thử tải lại.", Forms.ToolTipIcon.Warning);
    }

    void Receive(JsonElement frame)
    {
        if (frame.TryGetProperty("status", out var state))
        {
            switch (state.GetString())
            {
                case "download":
                    status.Text = "Đang tải mô hình…";
                    tray.ShowBalloonTip(4000, "VietClip", status.Text, Forms.ToolTipIcon.Info);
                    break;
                case "ready":
                    ready = true;
                    status.Text = "Sẵn sàng · EN → VI";
                    tray.ShowBalloonTip(3000, "VietClip", "Bôi đen tiếng Anh để dịch.", Forms.ToolTipIcon.Info);
                    break;
                default: Failed(); break;
            }
            return;
        }
        if (original == null || !card.IsVisible || !Active(frame.GetProperty("id").GetInt32())) return;
        bool ok = frame.TryGetProperty("result", out var result);
        card.Display(anchor, original, ok ? result.GetString() : null, !ok);
        original = null;
    }

    bool Active(int id) => id == version && source == GetForegroundWindow() && ready && !paused && !editing;
    void Cancel()
    {
        version++;
        due = 0;
        waiting = false;
        if (original != null && ready) engine.Send(version, null);
        original = null;
        if (card.IsVisible) card.Hide();
    }

    void Tick(object? sender, EventArgs args)
    {
        if (!ready || paused || editing) return;
        var now = Environment.TickCount64;
        var point = Forms.Cursor.Position;
        bool mouse = Down(1), outside = Down(2) || Down(4);
        bool keys = (Down(16) && Array.Exists(Navigation, Down)) || (Down(17) && Down(65));
        if ((source != GetForegroundWindow() && (waiting || card.IsVisible || reading)) ||
            Down(27) || (outside && !other) || (Down(17) && Down(67)))
            Cancel();
        other = outside;
        if (Down(27) || outside)
        {
            gesture = false;
            keyboard = false;
            left = mouse;
            return;
        }
        if (mouse && !left)
        {
            inCard = card.IsVisible && card.IsMouseOver;
            if (!inCard)
            {
                Cancel();
                gesture = now - lastClick <= Forms.SystemInformation.DoubleClickTime &&
                    Math.Abs(point.X-start.X) <= 5 && Math.Abs(point.Y-start.Y) <= 5 || Down(16);
                lastClick = now;
                start = point;
            }
        }
        if (mouse && !inCard && (Math.Abs(point.X-start.X) > 3 || Math.Abs(point.Y-start.Y) > 3))
            gesture = true;
        if (keys && !keyboard) Cancel();
        if ((!mouse && left && !inCard && gesture) || (!keys && keyboard))
        {
            Cancel();
            source = GetForegroundWindow();
            anchor = point;
            waiting = true;
            due = now + 350;
            mouseSelection = left && !mouse;
        }
        left = mouse;
        keyboard = keys;
        if (waiting && !reading && !mouse && !keys && now >= due && !Down(16) && !Down(17))
            Capture(version, source, anchor, mouseSelection);
    }

    async void Capture(int id, nint window, Point point, bool mouse)
    {
        waiting = false;
        reading = true;
        try
        {
            var config = settings;
            var selection = await Task.Run(() => Read(window, point, mouse, config.Excluded));
            if (!Active(id)) return;
            var text = selection.Text;
            if (selection.CanCopy && config.Fallback)
                text = await CopyFallback.Read(window, card.Handle, () => Active(id));
            if (text == null || text.Length > 12000 || !Active(id) || !Valid(text.Trim())) return;
            original = text.Trim();
            card.Display(point, original, null);
            engine.Send(id, original);
        }
        catch (Exception) { if (id == version) Cancel(); }
        finally { reading = false; }
    }
}
