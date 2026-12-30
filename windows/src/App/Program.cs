using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Kit;
using Oblo.Core;

namespace Oblo;

static class Program
{
    static Store<AppState> store = null!;
    static Sea? sea;
    static Flyout panel = null!;
    static Action refresh = () => { };

    [STAThread]
    static int Main() => Host.Run("Oblo", Start, () => panel.Show());

    static void Start()
    {
        store = new(Host.DataFolder) { Problem = m => Host.Log("could not save: " + m) };
        if (Host.Env("SNAPSHOT") is { } path) { if (Host.Env("SEA") != null) Water(path); else Shot.Save(Content(), 340, path); return; }
        sea = new(store); panel = new Flyout(340, Content);
        var tray = new Tray(Porthole, Tip, panel.Toggle, faint: !store.State.On);
        sea.Changed += () => { tray.Set(Porthole, Tip, !store.State.On); if (panel.Open) refresh(); };
        if (Host.Env("PANEL") != null) panel.Show();
    }
    const string Porthole = "\uECCB";
    static string Tip => store.State.On ? "Oblò, on" : "Oblò, off";

    /// The water at the chosen depth, always at the same moment: the picture that the Mac app draws for its tests.
    static void Water(string path)
    {
        var (m, l) = store.State.At(Sea.Hour); using var p = new Painter();
        var b = BitmapSource.Create(960, 600, 96, 96, PixelFormats.Bgr32, null, p.Picture(960, 600, (60, (float)m, (float)l, store.State.Fish ? 1 : 0)), 960 * 4);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var f = File.Create(path)) e.Save(f); Environment.Exit(0);
    }

    static UIElement Content()
    {
        var s = store.State; bool showing = false; static string Metres(double m) => Math.Round(m) + " m";
        void Set(Func<AppState, AppState> change) { if (!showing) store.Update(change); }
        var depth = Ui.Slider("Depth", s.At(Sea.Hour).Metres, Dive.Least, Dive.Most, Metres, v => Set(x => x with { Depth = v })); var slider = depth.Children.OfType<Slider>().First();
        var day = Ui.Check("Go down with the day", s.Depth == null, v => { var m = store.State.At(Sea.Hour).Metres; Set(x => x with { Depth = v ? null : m }); });
        var note = Ui.Text("", 12, faint: true);
        refresh = () =>
        {
            showing = true; // moving the slider here is not a choice of the user
            if (!slider.IsMouseCaptureWithin) slider.Value = store.State.At(Sea.Hour).Metres;
            day.IsChecked = store.State.Depth == null; note.Text = sea?.Note ?? ""; note.Visibility = sea?.Note == null ? Visibility.Collapsed : Visibility.Visible; showing = false;
        };
        refresh();
        var on = Ui.Check("On", s.On, v => Set(x => x with { On = v })); on.MinWidth = 0; // or it doesn't reach the edge
        var all = Ui.Column(14, Ui.Between(Ui.Text("Oblò", 20, bold: true), on), depth, day, note, Ui.Divider());
        void Add(FrameworkElement e, double gap = 8) { e.Margin = new Thickness(0, gap, 0, 0); all.Children.Add(e); }
        Add(Ui.Check("Fish", s.Fish, v => Set(x => x with { Fish = v })), 14); Add(Ui.Check("Show the depth on the desktop", s.Gauge, v => Set(x => x with { Gauge = v }))); Add(Ui.Check("Stand still when energy saver is on", s.Still, v => Set(x => x with { Still = v })));
        Add(Ui.Divider(), 14); Add(Ui.Check("Open when I sign in", Startup.On, v => Startup.On = v), 14); Add(Ui.Between(Ui.Text(""), Ui.Button("Quit", Host.Quit)), 4);
        return all;
    }
}
