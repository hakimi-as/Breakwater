using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Graphics.DirectX;
using Windows.Graphics.Effects;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;
using WinRT;

namespace Breakwater;

// The pieces of the Windows compositor that .NET does not project: a target for a plain HWND, Direct2D shapes as clips,
// one saturation effect, and bitmaps as brushes.

[GeneratedComInterface, Guid("AF86E2E0-B12D-4C6A-9C5A-D7AA65101E90")]
partial interface IInspectableAbi { void GetIids(out uint count, out nint iids); void GetRuntimeClassName(out nint name); void GetTrustLevel(out int level); }
[GeneratedComInterface, Guid("CAFF7902-670C-4181-A624-DA977203B845")]
partial interface IGeometrySource2DAbi : IInspectableAbi { }
[GeneratedComInterface, Guid("0657AF73-53FD-47CF-84FF-C8492D2A80A3")]
partial interface IGeometrySource2DInterop { void GetGeometry(out nint geometry); [PreserveSig] int TryGetGeometryUsingFactory(nint factory, out nint geometry); }
[GeneratedComInterface, Guid("CB51C0CE-8FE6-4636-B202-861FAA07D8F3")]
partial interface IGraphicsEffectAbi : IInspectableAbi { void GetName(out nint name); void SetName(nint name); }
[GeneratedComInterface, Guid("2D8F9DDC-4339-4EB9-9216-F9DEB75658A2")]
partial interface IGraphicsEffectSourceAbi : IInspectableAbi { }
[GeneratedComInterface, Guid("2FC57384-A068-44D7-A331-30982FCF7177")]
partial interface IGraphicsEffectD2D1Interop
{
    void GetEffectId(out Guid id);
    [PreserveSig] int GetNamedPropertyMapping(nint name, out uint index, out int mapping);
    void GetPropertyCount(out uint count);
    void GetProperty(uint index, out nint value);
    void GetSource(uint index, out nint source);
    void GetSourceCount(out uint count);
}

abstract class Inspectable
{
    public void GetIids(out uint count, out nint iids) { count = 0; iids = 0; }
    public void GetRuntimeClassName(out nint name) => name = 0;
    public void GetTrustLevel(out int level) => level = 0;
}

[GeneratedComClass]
partial class GeometrySource(nint geometry) : Inspectable, IInspectableAbi, IGeometrySource2DAbi, IGeometrySource2DInterop
{
    readonly nint g = geometry;
    ~GeometrySource() => Marshal.Release(g);
    public void GetGeometry(out nint geometry) { Marshal.AddRef(g); geometry = g; }
    public int TryGetGeometryUsingFactory(nint factory, out nint geometry) { geometry = 0; return unchecked((int)0x80004001); }
}

/// <summary>Direct2D saturation over a named brush parameter.</summary>
[GeneratedComClass]
partial class SaturationEffect(float amount, string source) : Inspectable, IInspectableAbi, IGraphicsEffectAbi, IGraphicsEffectSourceAbi, IGraphicsEffectD2D1Interop
{
    readonly CompositionEffectSourceParameter input = new(source);
    public void GetName(out nint name) => name = 0;
    public void SetName(nint name) { }
    public void GetEffectId(out Guid id) => id = new("5CB2D9CF-327D-459F-A0CE-40C0B2086BF7");
    public int GetNamedPropertyMapping(nint name, out uint index, out int mapping) { index = 0; mapping = 0; return unchecked((int)0x80070057); }
    public void GetPropertyCount(out uint count) => count = 1;
    public void GetProperty(uint index, out nint value)
    {
        var box = MarshalInspectable<object>.FromManaged(PropertyValue.CreateSingle(amount));
        try { Marshal.ThrowExceptionForHR(Marshal.QueryInterface(box, new Guid("4BD682DD-7554-40E9-9A9B-82654EDE7E62"), out value)); } finally { Marshal.Release(box); }
    }
    public void GetSource(uint index, out nint s) => s = MarshalInterface<IGraphicsEffectSource>.FromManaged(input);
    public void GetSourceCount(out uint count) => count = 1;
}

/// <summary>Builds Direct2D path geometry and hands it to the compositor.</summary>
static unsafe class Shapes
{
    static readonly StrategyBasedComWrappers Wrap = new();
    static readonly nint Factory = CreateFactory();
    [DllImport("d2d1")] static extern int D2D1CreateFactory(int type, in Guid iid, nint options, out nint factory);
    static nint CreateFactory() { Marshal.ThrowExceptionForHR(D2D1CreateFactory(1, new Guid("06152247-6f50-465a-9245-118bfd3b6007"), 0, out var f)); return f; }

    /// <summary>One or more figures. Overlapping figures cut holes (even-odd), which is how the rim ring is made.</summary>
    public static CompositionPath Path(bool closed, params Vector2[][] figures)
    {
        if (!Sound(figures)) throw new ArgumentException("An outline needs three real points.");                         // never hand DWM an empty or broken shape
        nint path, sink;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged<nint, nint*, int>)(*(void***)Factory)[10])(Factory, &path));   // CreatePathGeometry
        Marshal.ThrowExceptionForHR(((delegate* unmanaged<nint, nint*, int>)(*(void***)path)[17])(path, &sink));         // Open
        var s = *(void***)sink;
        foreach (var pts in figures)
        {
            ((delegate* unmanaged<nint, Vector2, int, void>)s[5])(sink, pts[0], closed ? 0 : 1);                         // BeginFigure
            fixed (Vector2* p = pts) ((delegate* unmanaged<nint, Vector2*, uint, void>)s[6])(sink, p + 1, (uint)pts.Length - 1);
            ((delegate* unmanaged<nint, int, void>)s[8])(sink, closed ? 1 : 0);                                          // EndFigure
        }
        var hr = ((delegate* unmanaged<nint, int>)s[9])(sink);                                                           // Close
        Marshal.Release(sink);
        Marshal.ThrowExceptionForHR(hr);
        var ccw = Wrap.GetOrCreateComInterfaceForObject(new GeometrySource(path), CreateComInterfaceFlags.None);
        try { return new CompositionPath(MarshalInterface<IGeometrySource2D>.FromAbi(ccw)); } finally { Marshal.Release(ccw); }
    }

    public static bool Sound(Vector2[][] figures) => figures.Length > 0 && figures.All(f => f.Length > 2 && f.All(p => float.IsFinite(p.X) && float.IsFinite(p.Y)));

    /// <summary>The same outline pulled inwards by d along its own normals, whichever way round it runs. Never by more than a low shape has.</summary>
    public static Vector2[] Inset(Vector2[] p, float d)
    {
        int n = p.Length; float area = 0; for (int i = 0; i < n; i++) { var (a, b) = (p[i], p[(i + 1) % n]); area += a.X * b.Y - b.X * a.Y; }
        d = Math.Min(d, .3f * Math.Min(p.Max(v => v.X) - p.Min(v => v.X), p.Max(v => v.Y) - p.Min(v => v.Y))) * (area < 0 ? -1 : 1); var r = new Vector2[n];
        Vector2 Edge(int i, int by) { for (int j = i, s = 0; s < n; s++) { int to = ((j + by) % n + n) % n; var e = (p[to] - p[j]) * by; if (e.LengthSquared() > 1e-4f) return Vector2.Normalize(e); j = to; } return default; }
        for (int i = 0; i < n; i++) { var (a, b) = (Edge(i, -1), Edge(i, 1)); var m = new Vector2(-a.Y - b.Y, a.X + b.X); float l = m.Length(); r[i] = l < .01f ? p[i] : p[i] + m / l * d / Math.Max(.5f, l / 2); }
        return r;
    }

    public static Vector2[] RoundRect(float x, float y, float w, float h, float r)
    {
        w = Math.Max(1, w); h = Math.Max(1, h);
        r = Math.Max(0.01f, Math.Min(r, Math.Min(w, h) / 2));
        const int n = 16;
        var p = new Vector2[4 * (n + 1)];
        for (int c = 0, k = 0; c < 4; c++)
        {
            float cx = c is 0 or 3 ? x + r : x + w - r, cy = c < 2 ? y + r : y + h - r;
            for (int i = 0; i <= n; i++) { var a = MathF.PI + (c + i / (float)n) * MathF.PI / 2; p[k++] = new(cx + r * MathF.Cos(a), cy + r * MathF.Sin(a)); }
        }
        return p;
    }

    public static IGraphicsEffect Saturate(float amount, string source)
    {
        var ccw = Wrap.GetOrCreateComInterfaceForObject(new SaturationEffect(amount, source), CreateComInterfaceFlags.None);
        try { return MarshalInterface<IGraphicsEffect>.FromAbi(ccw); } finally { Marshal.Release(ccw); }
    }
}

[ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICompositorDesktopInterop { void CreateDesktopWindowTarget(nint hwnd, bool topmost, out nint target); }
[ComImport, Guid("25297D5C-3AD4-4C9C-B5CF-E36A38512330"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICompositorInterop { void ForHandle(nint h, out nint s); void ForSwapChain(nint c, out nint s); void CreateGraphicsDevice(nint device, out nint graphics); }
[ComImport, Guid("FD04E6E3-FE0C-4C3C-AB19-A07601A576EE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICompositionDrawingSurfaceInterop { void BeginDraw(nint rect, in Guid iid, out nint obj, out long offset); void EndDraw(); }

static unsafe class Compose
{
    [StructLayout(LayoutKind.Sequential)] struct QueueOptions { public int Size, Thread, Apartment; }
    [DllImport("CoreMessaging")] static extern int CreateDispatcherQueueController(QueueOptions o, out nint controller);
    [DllImport("d3d11")] static extern int D3D11CreateDevice(nint adapter, int driver, nint module, uint flags, nint levels, uint count, uint sdk, out nint device, out int level, out nint context);
    static Compositor? shared;
    static CompositionGraphicsDevice? graphics;
    static nint device, context, queue;

    public static Compositor C
    {
        get
        {
            if (shared != null) return shared;
            Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(new QueueOptions { Size = 12, Thread = 2, Apartment = 2 }, out queue));
            return shared = new Compositor();
        }
    }
    static T Interop<T>(IWinRTObject o) => (T)Marshal.GetObjectForIUnknown(o.NativeObject.ThisPtr);

    public static DesktopWindowTarget Target(nint hwnd)
    {
        Interop<ICompositorDesktopInterop>(C).CreateDesktopWindowTarget(hwnd, false, out var p);
        try { return DesktopWindowTarget.FromAbi(p); } finally { Marshal.Release(p); }
    }

    static void OpenDevice()
    {
        if (context != 0) { Marshal.Release(context); Marshal.Release(device); }
        if (D3D11CreateDevice(0, 1, 0, 0x20, 0, 0, 7, out device, out _, out context) < 0)
            Marshal.ThrowExceptionForHR(D3D11CreateDevice(0, 5, 0, 0x20, 0, 0, 7, out device, out _, out context));   // WARP when no GPU will do it
        Interop<ICompositorInterop>(C).CreateGraphicsDevice(device, out var p);
        try { graphics = CompositionGraphicsDevice.FromAbi(p); } finally { Marshal.Release(p); }
    }

    /// <summary>Uploads premultiplied BGRA pixels as a brush. A lost graphics device is replaced once.</summary>
    public static CompositionSurfaceBrush Brush(BitmapSource bmp)
    {
        if (bmp.Format != System.Windows.Media.PixelFormats.Pbgra32) bmp = new FormatConvertedBitmap(bmp, System.Windows.Media.PixelFormats.Pbgra32, null, 0);
        int w = bmp.PixelWidth, h = bmp.PixelHeight;
        var px = new byte[w * h * 4];
        bmp.CopyPixels(px, w * 4, 0);
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                if (graphics == null || attempt > 0) OpenDevice();
                var surface = graphics!.CreateDrawingSurface(new Size(w, h), DirectXPixelFormat.B8G8R8A8UIntNormalized, DirectXAlphaMode.Premultiplied);
                var draw = Interop<ICompositionDrawingSurfaceInterop>(surface);
                draw.BeginDraw(0, new Guid("6F15AAF2-D208-4E89-9AB4-489535D34F9C"), out var tex, out var at);           // ID3D11Texture2D
                int ox = (int)at, oy = (int)(at >> 32);
                var box = stackalloc uint[] { (uint)ox, (uint)oy, 0, (uint)(ox + w), (uint)(oy + h), 1 };
                fixed (byte* p = px) ((delegate* unmanaged<nint, nint, uint, uint*, void*, uint, uint, void>)(*(void***)context)[48])(context, tex, 0, box, p, (uint)w * 4, 0);
                Marshal.Release(tex);
                draw.EndDraw();
                var b = C.CreateSurfaceBrush(surface);
                b.Stretch = CompositionStretch.Fill;
                return b;
            }
            catch (COMException) when (attempt == 0) { }
        }
    }
    /// <summary>After sleep or a driver reset, forget the device so the next upload opens a new one.</summary>
    public static void DropDevice() { Tally.Hit("dropdevice"); graphics = null; }

    static readonly Dictionary<float, CompositionEffectFactory> saturate = [];
    public static CompositionBrush LiveBackdrop(float colour = 1.3f)
    {
        if (!saturate.TryGetValue(colour, out var f)) saturate[colour] = f = C.CreateEffectFactory(Shapes.Saturate(colour, "b"));
        var e = f.CreateBrush();
        e.SetSourceParameter("b", C.CreateHostBackdropBrush());
        return e;
    }
}
