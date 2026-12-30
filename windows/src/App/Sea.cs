using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Kit;
using Microsoft.Win32;
using Oblo.Core;
using Windows.System.Power;
using Forms = System.Windows.Forms;

namespace Oblo;

/// Runs the sea: how deep it is now, and whether and how often it is drawn.
sealed class Sea
{
    readonly Store<AppState> store; readonly Desktop desktop; readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher; readonly string? power = Host.Env("POWER"); nint screen;
    bool asleep, off, locked, elsewhere, saver, animations = true; string? problem;
    public event Action? Changed;

    public static double Hour => double.TryParse(Host.Env("HOUR"), System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : Dive.Hour(DateTime.Now);
    /// Why the sea stands still or isn't there, if someone may wonder.
    public string? Note => problem != null ? "The sea can\u2019t be drawn on this PC." : !store.State.On ? null : !animations ? "It stands still because animation effects are off in Windows." : saver && store.State.Still ? "It stands still because energy saver is on." : null;

    public Sea(Store<AppState> store)
    {
        this.store = store; desktop = new(() => { var s = store.State; var (m, l) = s.At(Hour); return (m, l, s.Fish); });
        desktop.Problem = p => dispatcher.BeginInvoke(() => { if (p == problem) return; problem = p; Changed?.Invoke(); });
        store.Changed += Apply; Messages.On("TaskbarCreated", desktop.Again); Messages.Watch(Hear);
        screen = Native.RegisterPowerSettingNotification(Messages.Handle, ref Native.GUID_CONSOLE_DISPLAY_STATE, 0);
        SystemEvents.PowerModeChanged += (_, e) => Later(() => asleep = e.Mode == PowerModes.Suspend || (e.Mode != PowerModes.Resume && asleep));
        SystemEvents.SessionSwitch += (_, e) => Later(() =>
        {
            if (e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.SessionUnlock) locked = e.Reason == SessionSwitchReason.SessionLock;
            if (e.Reason is SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect) elsewhere = true;
            if (e.Reason is SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect) elsewhere = false;
        });
        SystemEvents.DisplaySettingsChanged += (_, _) => desktop.Again();
        SystemEvents.UserPreferenceChanged += (_, e) => { if (e.Category is UserPreferenceCategory.Desktop or UserPreferenceCategory.General) { Later(() => { }); desktop.Again(); } }; // another wallpaper, or another place for the taskbar
        try { PowerManager.EnergySaverStatusChanged += (_, _) => Later(() => { }); } catch (COMException e) { Host.Log("no news of energy saver: " + e.Message); }
        Application.Current.Exit += (_, _) => { desktop.Stop(); Native.UnregisterPowerSettingNotification(screen); };
        Host.Every(30, Apply); Apply();
    }
    void Later(Action a) => dispatcher.BeginInvoke(() => { a(); Apply(); });
    void Apply()
    {
        var s = store.State; animations = !Theme.Still; bool battery = power != null || Forms.SystemInformation.PowerStatus.PowerLineStatus == Forms.PowerLineStatus.Offline;
        try { saver = power == "saver" || PowerManager.EnergySaverStatus == EnergySaverStatus.On; } catch (COMException) { saver = false; }
        desktop.Set(new(s.On, asleep || off || locked || elsewhere, battery, saver, s.Still, !animations, s.Gauge)); Changed?.Invoke();
    }
    nint Hear(nint h, int message, nint w, nint l, ref bool handled)
    {
        if (message != Native.WM_POWERBROADCAST || w != Native.PBT_POWERSETTINGCHANGE || l == 0) return 0;
        var p = Marshal.PtrToStructure<Native.POWERBROADCAST_SETTING>(l); if (p.PowerSetting == Native.GUID_CONSOLE_DISPLAY_STATE) Later(() => off = p.Data == 0);
        return 0;
    }
}
