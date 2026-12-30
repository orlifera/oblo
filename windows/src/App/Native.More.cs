using System;
using System.Runtime.InteropServices;

namespace Kit;

public static partial class Native
{
    public const long WS_EX_NOPARENTNOTIFY = 0x00000004L, WS_CLIPSIBLINGS = 0x04000000L;
    public const uint LWA_COLORKEY = 1, ULW_ALPHA = 2;
    public const int WM_ERASEBKGND = 0x0014, DWMWA_EXTENDED_FRAME_BOUNDS = 9;

    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int Width, Height; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte Op, Flags, Alpha, Format; }

    [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr hWnd, out uint key, out byte alpha, out uint flags);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmGetWindowRect(IntPtr hWnd, int attribute, out RECT r, int size);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr hWnd, IntPtr screen, IntPtr to, ref SIZE size, IntPtr source, ref POINT from, uint key, ref BLENDFUNCTION blend, uint flags);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
}
