using System;
using System.Runtime.InteropServices;

namespace Kit;

public static partial class Native
{
    public const long WS_EX_NOPARENTNOTIFY = 0x00000004L, WS_CLIPSIBLINGS = 0x04000000L;
    public const uint LWA_COLORKEY = 1;
    public const int WM_ERASEBKGND = 0x0014, DWMWA_EXTENDED_FRAME_BOUNDS = 9;

    [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr hWnd, out uint key, out byte alpha, out uint flags);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmGetWindowRect(IntPtr hWnd, int attribute, out RECT r, int size);
}
