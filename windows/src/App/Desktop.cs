using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Threading;
using Kit;
using Oblo.Core;
using Forms = System.Windows.Forms;

namespace Oblo;

/// What the desktop should show. Away: the PC is locked, asleep, or in use by someone else.
sealed record Orders(bool Shown, bool Away, bool OnBattery, bool Saver, bool Still, bool NoAnimations, bool Gauge);

/// A window on every display, under the icons. It draws only while someone can see it.
/// All of it lives on its own thread: windows inside Explorer's share their input with it, and the panel shouldn't.
sealed class Desktop
{
    readonly Func<(double Metres, double Light, bool Fish)> now; readonly Thread thread; readonly Native.WinEventProc hear; readonly List<nint> hooks = [];
    Dispatcher dispatcher = null!; DispatcherTimer timer = null!, look = null!, again = null!;
    List<Pane> panes = []; Painter? painter; Orders orders = new(false, false, false, false, false, false, false); DateTime began = DateTime.UtcNow; bool running, missing; int failures; DateTime failed;
    /// Why nothing can be drawn, for people. Told on the sea's own thread.
    public Action<string?> Problem = _ => { };

    public Desktop(Func<(double, double, bool)> now)
    {
        this.now = now; hear = Hear; using var ready = new ManualResetEventSlim();
        thread = new Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher; dispatcher.UnhandledException += (_, e) => { Host.Log($"unhandled: {e.Exception}"); e.Handled = true; };
            timer = new(DispatcherPriority.Render); timer.Tick += (_, _) => Draw(all: false);
            // Windows move many times a second: look at them at most four times.
            look = new() { Interval = TimeSpan.FromMilliseconds(250) }; look.Tick += (_, _) => { look.Stop(); Look(); };
            again = new() { Interval = TimeSpan.FromSeconds(2) }; again.Tick += (_, _) => { again.Stop(); Check(); };
            foreach (var (a, b) in new[] { (Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND), (Native.EVENT_SYSTEM_MOVESIZEEND, Native.EVENT_SYSTEM_MOVESIZEEND), (Native.EVENT_SYSTEM_MINIMIZESTART, Native.EVENT_SYSTEM_MINIMIZEEND),
                (Native.EVENT_SYSTEM_DESKTOPSWITCH, Native.EVENT_SYSTEM_DESKTOPSWITCH), (Native.EVENT_OBJECT_DESTROY, Native.EVENT_OBJECT_HIDE), (Native.EVENT_OBJECT_LOCATIONCHANGE, Native.EVENT_OBJECT_LOCATIONCHANGE), (Native.EVENT_OBJECT_CLOAKED, Native.EVENT_OBJECT_UNCLOAKED) })
                hooks.Add(Native.SetWinEventHook(a, b, 0, hear, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS));
            ready.Set(); Dispatcher.Run();
        }) { IsBackground = true, Name = "Sea" };
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); ready.Wait();
    }
    public void Set(Orders o) => dispatcher.BeginInvoke(() => { orders = o; Check(); });
    /// Explorer has started again, or the displays have changed.
    public void Again() => dispatcher.BeginInvoke(() => { failures = 0; again.Stop(); again.Start(); });
    public void Stop()
    {
        dispatcher.BeginInvoke(() => { hooks.ForEach(h => Native.UnhookWinEvent(h)); timer.Stop(); Clear(); painter?.Dispose(); painter = null; dispatcher.InvokeShutdown(); });
        thread.Join(3000);
    }

    void Hear(nint hook, uint what, nint h, int thing, int child, uint thread, uint time)
    {
        if (thing != Native.OBJID_WINDOW || child != 0 || look.IsEnabled || !orders.Shown) return;
        if (what >= Native.EVENT_OBJECT_DESTROY && (h == 0 || (Native.IsWindow(h) && Native.GetAncestorRoot(h) != h))) return; // a part of a window
        look.Start();
    }

    // MARK: windows

    /// Makes the windows if they are missing or no longer fit, then draws.
    void Check()
    {
        if (!orders.Shown) { Clear(); Schedule(); return; }
        if (panes.Count == 0 || panes.Any(p => !p.Alive) || !Display.All().SequenceEqual(panes.Select(p => p.Display))) Build();
        Look(); if (!running && !orders.Away) Draw(all: false);
    }
    void Build()
    {
        if (failures > 3) return;
        var host = Behind(); if (host == 0) { if (!missing) Host.Log("Explorer's desktop isn't there"); missing = true; Clear(); again.Stop(); again.Start(); return; }
        missing = false; var old = panes; panes = [];
        try
        {
            painter ??= new Painter();
            foreach (var d in Display.All()) { var p = new Pane(host, d); panes.Add(p); p.Surface = painter.On(p.Handle, Size(d, d.Bounds.Width), Size(d, d.Bounds.Height)); }
            Host.Log($"the sea is on {panes.Count} display(s), in {Native.ClassName(host)} 0x{host:X} of {Native.ClassName(Native.GetParent(host))}"); if (!orders.Away) Draw(all: true); Problem(null);
        }
        catch (Exception e) when (e is DrawingException or DllNotFoundException or System.ComponentModel.Win32Exception) { Fail(e); }
        old.ForEach(p => p.Dispose());
    }
    /// Water is soft, so it is drawn at 0.7 pixels per point, as on the Mac. The work goes down with the square of it.
    int Size(Display d, int pixels) => (int)Math.Round(pixels / d.Scale * (painter!.NoCard ? 0.5 : 0.7));
    void Clear() { panes.ForEach(p => p.Dispose()); panes = []; }
    /// The graphics card can go away, for example while its driver is updated. Start over, but not forever.
    void Fail(Exception e)
    {
        Host.Log($"could not draw: {e.Message}"); Clear(); painter?.Dispose(); painter = null; running = false; timer.Stop();
        if (DateTime.UtcNow - failed > TimeSpan.FromMinutes(10)) failures = 0; failed = DateTime.UtcNow;
        if (++failures > 3) Problem(e.Message); else { again.Stop(); again.Start(); }
    }
    /// The window of Explorer behind the icons.
    static nint Behind()
    {
        var progman = Native.FindWindow("Progman", null); if (progman == 0) return 0;
        // Undocumented: makes Explorer put a window between the wallpaper and the icons.
        Native.SendMessageTimeout(progman, 0x052C, 0xD, 0x1, 0, 1000, out _); Native.SendMessageTimeout(progman, 0x052C, 0, 0, 0, 1000, out _);
        // Windows 11 24H2 and later: it is inside Progman, behind the icons.
        if (Native.FindWindowEx(progman, 0, "WorkerW", null) is var inside && inside != 0) return inside;
        // Before: it comes right after the window that has the icons.
        nint found = 0;
        Native.EnumWindows((h, _) => { if (Native.FindWindowEx(h, 0, "SHELLDLL_DefView", null) != 0 && Native.FindWindowEx(0, h, "WorkerW", null) is var w && w != 0) { found = w; return false; } return true; }, 0);
        return found;
    }

    // MARK: drawing

    void Look()
    {
        bool back = false;
        if (panes.Count > 0) { var windows = Windows(); foreach (var p in panes) { bool seen = !p.Area.HiddenBy(windows); back |= seen && !p.Seen; p.Seen = seen; } }
        Schedule(); if (back && !running && !orders.Away) Draw(all: false);
    }
    void Schedule()
    {
        double rate = Pace.Rate(orders.OnBattery, orders.Saver, orders.Still, orders.NoAnimations, painter?.NoCard == true); bool was = running;
        running = rate > 0 && orders.Shown && !orders.Away && panes.Any(p => p.Seen);
        if (!running) { timer.Stop(); return; }
        // Time loses its small steps when it gets long, so it starts again when nobody is looking.
        if (!was && DateTime.UtcNow - began > TimeSpan.FromHours(6)) began = DateTime.UtcNow;
        timer.Interval = TimeSpan.FromSeconds(1 / rate); if (!timer.IsEnabled) { timer.Start(); Draw(all: false); }
    }
    void Draw(bool all)
    {
        if (painter == null) return; var (metres, light, fish) = now();
        try
        {
            var u = ((float)(DateTime.UtcNow - began).TotalSeconds + 60, (float)metres, (float)light, fish ? 1f : 0f);
            foreach (var p in panes) if (p.Alive && p.Surface != null && (all || p.Seen)) { painter.Draw(p.Surface, u); p.Gauge(painter, u, orders.Gauge ? Math.Round(metres) + " m" : null); }
        }
        catch (DrawingException e) { Fail(e); }
    }
    /// The windows that hide what is behind them.
    static List<Box> Windows()
    {
        var all = new List<Box>(); uint me = (uint)Environment.ProcessId;
        Native.EnumWindows((h, _) =>
        {
            if (!Native.IsWindowVisible(h) || Native.IsIconic(h) || Native.IsCloaked(h) || Native.ProcessId(h) == me) return true;
            long ex = (long)Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE); if ((ex & (Native.WS_EX_TOOLWINDOW | Native.WS_EX_TRANSPARENT)) != 0) return true;
            if ((ex & Native.WS_EX_LAYERED) != 0 && (!Native.GetLayeredWindowAttributes(h, out uint _, out var alpha, out var flags) || (flags & Native.LWA_COLORKEY) != 0 || ((flags & Native.LWA_ALPHA) != 0 && alpha < 255))) return true;
            if (Native.ClassName(h) is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow" or "XamlExplorerHostIslandWindow") return true;
            if (Native.DwmGetWindowRect(h, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out var r, 16) != 0) Native.GetWindowRect(h, out r);
            all.Add(new(r.Left, r.Top, r.Right, r.Bottom)); return true;
        }, 0);
        return all;
    }
}

/// The sea on one display, inside Explorer's window behind the icons.
sealed class Pane : Inside, IDisposable
{
    public readonly Display Display; public Painter.Surface? Surface; public bool Seen = true; readonly nint host; Gauge? gauge;
    /// Explorer takes its windows with it when it stops, and hides or replaces them at times.
    public bool Alive => Handle != 0 && Native.IsWindowVisible(Handle);
    /// Without the taskbar, which windows never cover.
    public Box Area => new(Display.Work.Left, Display.Work.Top, Display.Work.Right, Display.Work.Bottom);

    public Pane(nint host, Display d)
    {
        Display = d; this.host = host; var p = new Native.POINT { X = d.Bounds.Left, Y = d.Bounds.Top }; Native.ScreenToClient(host, ref p);
        Make("Oblo sea", host, p.X, p.Y, d.Bounds.Width, d.Bounds.Height); // in front of another live wallpaper
    }
    public void Gauge(Painter painter, (float, float, float, float) u, string? text)
    {
        if (text == null) { gauge?.Dispose(); gauge = null; return; }
        (gauge ??= new Gauge(host, Display)).Show(painter, u, text);
    }
    public void Dispose() { Surface?.Dispose(); Surface = null; gauge?.Dispose(); gauge = null; if (Handle != 0) DestroyHandle(); }
}

/// A plain window inside one of Explorer's, in front of the others there.
abstract class Inside : Forms.NativeWindow
{
    protected void Make(string name, nint host, int x, int y, int w, int h)
    {
        CreateHandle(new Forms.CreateParams { Caption = name, Parent = host, X = x, Y = y, Width = w, Height = h, Style = unchecked((int)(Native.WS_CHILD | Native.WS_VISIBLE | Native.WS_CLIPSIBLINGS)), ExStyle = (int)(Native.WS_EX_NOACTIVATE | Native.WS_EX_NOPARENTNOTIFY) });
        Native.SetWindowPos(Handle, Native.HWND_TOP, x, y, w, h, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
    }
    protected override void WndProc(ref Forms.Message m) { if (m.Msg == Native.WM_ERASEBKGND) { m.Result = 1; return; } base.WndProc(ref m); }
}
