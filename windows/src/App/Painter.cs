using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Kit;

namespace Oblo;

sealed class DrawingException(string what, int code) : Exception($"{what}: 0x{code:X8}");

/// Draws the sea with Direct3D 11, on a window or into a picture. Direct3D is called through its tables of functions,
/// so the app needs no library for it. The numbers are the places in those tables, in the order of d3d11.h and dxgi.h.
sealed unsafe class Painter : IDisposable
{
    [DllImport("d3d11.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int D3D11CreateDevice(nint adapter, int driver, nint software, uint flags, int* levels, uint count, uint sdk, out nint device, out int level, out nint context);
    [DllImport("d3dcompiler_47.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int D3DCompile(byte* text, nint length, [MarshalAs(UnmanagedType.LPStr)] string name, nint defines, nint include, [MarshalAs(UnmanagedType.LPStr)] string entry, [MarshalAs(UnmanagedType.LPStr)] string target, uint flags, uint effects, out nint code, out nint errors);

    [StructLayout(LayoutKind.Sequential)] struct BufferDesc { public uint Bytes, Usage, Bind, Cpu, Misc, Stride; }
    [StructLayout(LayoutKind.Sequential)] struct TextureDesc { public uint Width, Height, Mips, Array, Format, Samples, Quality, Usage, Bind, Cpu, Misc; }
    [StructLayout(LayoutKind.Sequential)] struct SwapDesc { public uint Width, Height, Format; public int Stereo; public uint Samples, Quality, Usage, Buffers, Scaling, Effect, Alpha, Flags; }
    [StructLayout(LayoutKind.Sequential)] struct Viewport { public float X, Y, Width, Height, Near, Far; }
    [StructLayout(LayoutKind.Sequential)] struct Mapped { public nint Data; public uint Row, Depth; }
    [StructLayout(LayoutKind.Sequential)] struct Values { public float Width, Height, Time, Metres, Light, Fish, Left, Top; }
    [StructLayout(LayoutKind.Sequential)] struct Pixels { public void* Data; public uint Row, Slice; }

    const uint Bgra = 87, RenderTarget = 0x20;
    static readonly Guid Texture = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c"), DxgiDevice = new("54ec77fa-1377-44e6-8c32-88fd5f44c84c"), Factory2 = new("50c83a1c-e072-4c48-87b0-3630fa36a6d0");

    nint device, context, factory, corner, paint, mark, constants;
    /// True when there is no graphics card and the processor draws.
    public bool NoCard { get; private set; }

    static void* At(nint o, int place) => (*(void***)o)[place];
    static void Ok(int code, string what) { if (code < 0) throw new DrawingException(what, code); }
    public static void Release(ref nint o) { if (o == 0) return; ((delegate* unmanaged[Stdcall]<nint, uint>)At(o, 2))(o); o = 0; }

    public Painter()
    {
        try
        {
            const uint bgraSupport = 0x20; int feature = 0xb000; // 11.0
            int code = D3D11CreateDevice(0, 1 /* hardware */, 0, bgraSupport, &feature, 1, 7, out device, out _, out context);
            if (code < 0) { Host.Log($"no graphics card for Direct3D 11 (0x{code:X8})"); Ok(D3D11CreateDevice(0, 5 /* WARP */, 0, bgraSupport, &feature, 1, 7, out device, out _, out context), "Direct3D 11"); }
            FindFactory(); Compile();
            var b = new BufferDesc { Bytes = (uint)sizeof(Values), Bind = 4 /* constant buffer */ };
            fixed (nint* c = &constants) Ok(((delegate* unmanaged[Stdcall]<nint, BufferDesc*, void*, nint*, int>)At(device, 3))(device, &b, null, c), "CreateBuffer");
        }
        catch { Dispose(); throw; }
    }
    void FindFactory()
    {
        nint dxgi = 0, adapter = 0;
        try
        {
            fixed (Guid* id = &DxgiDevice) Ok(((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)At(device, 0))(device, id, &dxgi), "IDXGIDevice");
            Ok(((delegate* unmanaged[Stdcall]<nint, nint*, int>)At(dxgi, 7))(dxgi, &adapter), "GetAdapter");
            byte* d = stackalloc byte[512]; Ok(((delegate* unmanaged[Stdcall]<nint, byte*, int>)At(adapter, 8))(adapter, d), "GetDesc");
            uint maker = *(uint*)(d + 256), model = *(uint*)(d + 260); NoCard = maker == 0x1414 && model == 0x8c; // Microsoft's own renderer, which runs on the processor
            Host.Log($"drawing with {new string((char*)d)}{(NoCard ? ", on the processor" : "")}");
            fixed (Guid* id = &Factory2) fixed (nint* f = &factory) Ok(((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)At(adapter, 6))(adapter, id, f), "IDXGIFactory2");
        }
        finally { Release(ref adapter); Release(ref dxgi); }
    }
    /// Compiled when the app starts, by a part of Windows, so building the app needs no tools for shaders.
    void Compile()
    {
        var watch = Stopwatch.StartNew(); using var r = new StreamReader(typeof(Painter).Assembly.GetManifestResourceStream("Water.hlsl")!); var text = Encoding.UTF8.GetBytes(r.ReadToEnd());
        nint a = Code(text, "corner", "vs_5_0"), b = 0, m = 0;
        try
        {
            b = Code(text, "paint", "ps_5_0"); m = Code(text, "mark", "ps_5_0");
            fixed (nint* v = &corner) Ok(((delegate* unmanaged[Stdcall]<nint, void*, nint, nint, nint*, int>)At(device, 12))(device, Start(a), Size(a), 0, v), "CreateVertexShader");
            fixed (nint* p = &paint) Ok(((delegate* unmanaged[Stdcall]<nint, void*, nint, nint, nint*, int>)At(device, 15))(device, Start(b), Size(b), 0, p), "CreatePixelShader");
            fixed (nint* p = &mark) Ok(((delegate* unmanaged[Stdcall]<nint, void*, nint, nint, nint*, int>)At(device, 15))(device, Start(m), Size(m), 0, p), "CreatePixelShader");
        }
        finally { Release(ref a); Release(ref b); Release(ref m); }
        Host.Log($"the shader is ready after {watch.ElapsedMilliseconds} ms");
    }
    static void* Start(nint blob) => ((delegate* unmanaged[Stdcall]<nint, void*>)At(blob, 3))(blob);
    static nint Size(nint blob) => ((delegate* unmanaged[Stdcall]<nint, nint>)At(blob, 4))(blob);
    static nint Code(byte[] text, string entry, string target)
    {
        nint code, errors; int result; const uint exact = 1 << 13, best = 1 << 15;
        fixed (byte* t = text) result = D3DCompile(t, text.Length, "Water.hlsl", 0, 0, entry, target, exact | best, 0, out code, out errors);
        if (errors != 0) { if (result < 0) Host.Log(Marshal.PtrToStringAnsi((nint)Start(errors)) ?? ""); Release(ref errors); }
        Ok(result, "D3DCompile " + entry); return code;
    }

    /// The pictures of one window. They are stretched to its size.
    public sealed class Surface : IDisposable
    {
        internal nint Chain, View, Text; internal uint Width, Height;
        /// For a piece of a picture: where it begins, and how large the whole is.
        public (float X, float Y, float Width, float Height)? Piece;
        public void Dispose() { Release(ref Text); Release(ref View); Release(ref Chain); }
    }
    public Surface On(nint window, int width, int height)
    {
        var s = new Surface { Width = (uint)Math.Max(1, width), Height = (uint)Math.Max(1, height) };
        try
        {
            var d = new SwapDesc { Width = s.Width, Height = s.Height, Format = Bgra, Samples = 1, Usage = RenderTarget, Buffers = 2, Effect = 3 /* flip, and keep the last picture */, Alpha = 3 /* ignore */ };
            fixed (nint* c = &s.Chain) Ok(((delegate* unmanaged[Stdcall]<nint, nint, nint, SwapDesc*, void*, nint, nint*, int>)At(factory, 15))(factory, device, window, &d, null, 0, c), "CreateSwapChainForHwnd");
            nint back = 0;
            fixed (Guid* id = &Texture) Ok(((delegate* unmanaged[Stdcall]<nint, uint, Guid*, nint*, int>)At(s.Chain, 9))(s.Chain, 0, id, &back), "GetBuffer");
            try { s.View = View(back); } finally { Release(ref back); }
            return s;
        }
        catch { s.Dispose(); throw; }
    }
    nint View(nint texture) { nint v = 0; Ok(((delegate* unmanaged[Stdcall]<nint, nint, void*, nint*, int>)At(device, 9))(device, texture, null, &v), "CreateRenderTargetView"); return v; }

    /// Writes on a surface: how much of each pixel is covered with ink, as large as the surface.
    public void Write(Surface s, byte[] ink)
    {
        nint t = 0; Release(ref s.Text);
        fixed (byte* i = ink) fixed (nint* v = &s.Text)
            try
            {
                var d = new TextureDesc { Width = s.Width, Height = s.Height, Mips = 1, Array = 1, Format = 61 /* one byte */, Samples = 1, Usage = 1 /* never changes */, Bind = 8 /* for shaders */ }; var all = new Pixels { Data = i, Row = s.Width };
                Ok(((delegate* unmanaged[Stdcall]<nint, TextureDesc*, Pixels*, nint*, int>)At(device, 5))(device, &d, &all, &t), "CreateTexture2D");
                Ok(((delegate* unmanaged[Stdcall]<nint, nint, void*, nint*, int>)At(device, 7))(device, t, null, v), "CreateShaderResourceView");
            }
            finally { Release(ref t); }
    }
    public void Draw(Surface s, (float Time, float Metres, float Light, float Fish) u)
    {
        Encode(s.View, s.Width, s.Height, u, s.Piece, s.Text); Ok(((delegate* unmanaged[Stdcall]<nint, uint, uint, int>)At(s.Chain, 8))(s.Chain, 0, 0), "Present");
    }
    void Encode(nint view, uint width, uint height, (float Time, float Metres, float Light, float Fish) u, (float X, float Y, float Width, float Height)? piece = null, nint text = 0)
    {
        var all = new Values { Width = width, Height = height, Time = u.Time, Metres = u.Metres, Light = u.Light, Fish = u.Fish }; var port = new Viewport { Width = width, Height = height, Far = 1 };
        if (piece is { } q) { all.Width = q.Width; all.Height = q.Height; all.Left = q.X; all.Top = q.Y; }
        nint c = context, k = constants;
        ((delegate* unmanaged[Stdcall]<nint, nint, uint, void*, void*, uint, uint, void>)At(c, 48))(c, k, 0, null, &all, 0, 0); // UpdateSubresource
        ((delegate* unmanaged[Stdcall]<nint, uint, nint*, nint, void>)At(c, 33))(c, 1, &view, 0); // OMSetRenderTargets
        ((delegate* unmanaged[Stdcall]<nint, uint, Viewport*, void>)At(c, 44))(c, 1, &port); // RSSetViewports
        ((delegate* unmanaged[Stdcall]<nint, int, void>)At(c, 24))(c, 4); // IASetPrimitiveTopology: triangles
        ((delegate* unmanaged[Stdcall]<nint, nint, void*, uint, void>)At(c, 11))(c, corner, null, 0); // VSSetShader
        ((delegate* unmanaged[Stdcall]<nint, nint, void*, uint, void>)At(c, 9))(c, text != 0 ? mark : paint, null, 0); // PSSetShader
        ((delegate* unmanaged[Stdcall]<nint, uint, uint, nint*, void>)At(c, 8))(c, 0, 1, &text); // PSSetShaderResources
        ((delegate* unmanaged[Stdcall]<nint, uint, uint, nint*, void>)At(c, 16))(c, 0, 1, &k); // PSSetConstantBuffers
        ((delegate* unmanaged[Stdcall]<nint, uint, uint, void>)At(c, 13))(c, 3, 0); // Draw
    }
    /// The rows of a picture, four bytes a pixel: blue, green, red, alpha.
    public byte[] Picture(int width, int height, (float, float, float, float) u)
    {
        nint target = 0, copy = 0, view = 0;
        try
        {
            var d = new TextureDesc { Width = (uint)width, Height = (uint)height, Mips = 1, Array = 1, Format = Bgra, Samples = 1, Bind = 0x20 /* render target */ };
            Ok(((delegate* unmanaged[Stdcall]<nint, TextureDesc*, void*, nint*, int>)At(device, 5))(device, &d, null, &target), "CreateTexture2D"); view = View(target);
            d.Bind = 0; d.Usage = 3; d.Cpu = 0x20000; // one that the processor can read
            Ok(((delegate* unmanaged[Stdcall]<nint, TextureDesc*, void*, nint*, int>)At(device, 5))(device, &d, null, &copy), "CreateTexture2D");
            Encode(view, d.Width, d.Height, u); ((delegate* unmanaged[Stdcall]<nint, nint, nint, void>)At(context, 47))(context, copy, target); // CopyResource
            Mapped m; Ok(((delegate* unmanaged[Stdcall]<nint, nint, uint, int, uint, Mapped*, int>)At(context, 14))(context, copy, 0, 1 /* read */, 0, &m), "Map");
            var all = new byte[width * height * 4]; for (int y = 0; y < height; y++) Marshal.Copy(m.Data + y * (nint)m.Row, all, y * width * 4, width * 4);
            ((delegate* unmanaged[Stdcall]<nint, nint, uint, void>)At(context, 15))(context, copy, 0); return all; // Unmap
        }
        finally { Release(ref view); Release(ref copy); Release(ref target); }
    }
    public void Dispose() { Release(ref constants); Release(ref mark); Release(ref paint); Release(ref corner); Release(ref factory); Release(ref context); Release(ref device); }
}
