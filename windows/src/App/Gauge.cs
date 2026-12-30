using System;
using Drawing = System.Drawing;
using Kit;

namespace Oblo;

/// The depth in a corner, like on a dive computer. At the right, because icons fill a desktop from the left.
/// Windows inside Explorer's can't be see-through, so this one draws its own piece of the sea, in full detail to keep the
/// text sharp.
sealed class Gauge : Inside, IDisposable
{
    readonly int width, height; readonly double scale; readonly (float, float, float, float) piece; Painter.Surface? surface; string text = "";
    public Gauge(nint host, Display d)
    {
        scale = d.Scale; width = (int)(160 * scale); height = (int)(48 * scale);
        int x = d.Work.Right - (int)(32 * scale) - width, y = d.Work.Bottom - (int)(24 * scale) - height; piece = (x - d.Bounds.Left, y - d.Bounds.Top, d.Bounds.Width, d.Bounds.Height);
        var p = new Native.POINT { X = x, Y = y }; Native.ScreenToClient(host, ref p); Make("Oblo depth", host, p.X, p.Y, width, height);
    }
    public void Show(Painter painter, (float, float, float, float) u, string s)
    {
        if (surface == null) { surface = painter.On(Handle, width, height); surface.Piece = piece; }
        if (s != text) { painter.Write(surface, Ink(s)); text = s; }
        painter.Draw(surface, u);
    }
    byte[] Ink(string s)
    {
        using var b = new Drawing.Bitmap(width, height, Drawing.Imaging.PixelFormat.Format32bppRgb);
        using (var g = Drawing.Graphics.FromImage(b)) using (var f = new Drawing.Font("Segoe UI Light", (float)(34 * scale), Drawing.GraphicsUnit.Pixel)) using (var right = new Drawing.StringFormat(Drawing.StringFormat.GenericTypographic) { Alignment = Drawing.StringAlignment.Far, LineAlignment = Drawing.StringAlignment.Center })
        { g.Clear(Drawing.Color.Black); g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAlias; g.DrawString(s, f, Drawing.Brushes.White, new Drawing.RectangleF(0, 0, width, height), right); }
        var d = b.LockBits(new(0, 0, width, height), Drawing.Imaging.ImageLockMode.ReadOnly, b.PixelFormat); var ink = new byte[width * height];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) ink[y * width + x] = System.Runtime.InteropServices.Marshal.ReadByte(d.Scan0, y * d.Stride + x * 4);
        b.UnlockBits(d); return ink;
    }
    public void Dispose() { surface?.Dispose(); surface = null; if (Handle != 0) DestroyHandle(); }
}
