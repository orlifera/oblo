using System;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;
using Kit;

namespace Oblo;

/// The depth in a corner, like on a dive computer. At the right, because icons fill a desktop from the left.
sealed class Gauge : Forms.NativeWindow, IDisposable
{
    readonly Display display; readonly nint host; string text = "";
    public Gauge(nint host, Display d)
    {
        display = d; this.host = host;
        CreateHandle(new Forms.CreateParams { Caption = "Oblo depth", Parent = host, Width = 1, Height = 1, Style = unchecked((int)(Native.WS_CHILD | Native.WS_CLIPSIBLINGS)), ExStyle = (int)(Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE | Native.WS_EX_NOPARENTNOTIFY) });
    }
    public void Show(string s)
    {
        if (s == text) return; text = s; double k = display.Scale; int w = (int)(180 * k), h = (int)(56 * k);
        using var b = new Drawing.Bitmap(w, h, Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Drawing.Graphics.FromImage(b)) using (var f = new Drawing.Font("Segoe UI Light", (float)(34 * k), Drawing.GraphicsUnit.Pixel)) using (var c = new Drawing.SolidBrush(Drawing.Color.FromArgb(178, 255, 255, 255)))
        using (var right = new Drawing.StringFormat { Alignment = Drawing.StringAlignment.Far, LineAlignment = Drawing.StringAlignment.Far })
        { g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAlias; g.DrawString(s, f, c, new Drawing.RectangleF(0, 0, w, h), right); }
        var p = new Native.POINT { X = display.Work.Right - (int)(32 * k) - w, Y = display.Work.Bottom - (int)(24 * k) - h }; Native.ScreenToClient(host, ref p);
        Native.SetWindowPos(Handle, Native.HWND_TOP, p.X, p.Y, w, h, Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        nint dc = Native.CreateCompatibleDC(0), picture = b.GetHbitmap(Drawing.Color.FromArgb(0)), old = Native.SelectObject(dc, picture);
        try
        {
            var size = new Native.SIZE { Width = w, Height = h }; var from = new Native.POINT(); var blend = new Native.BLENDFUNCTION { Alpha = 255, Format = 1 };
            if (!Native.UpdateLayeredWindow(Handle, 0, 0, ref size, dc, ref from, 0, ref blend, Native.ULW_ALPHA)) Host.Log($"the depth could not be drawn: {System.Runtime.InteropServices.Marshal.GetLastWin32Error()}");
        }
        finally { Native.SelectObject(dc, old); Native.DeleteObject(picture); Native.DeleteDC(dc); }
    }
    public void Dispose() { if (Handle != 0) DestroyHandle(); }
}
