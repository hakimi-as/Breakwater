using System.Runtime.InteropServices;
using System.Buffers.Binary;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using Microsoft.Win32;
using Panel_ = System.Windows.Controls.Panel;
namespace Breakwater;

/// <summary>Shows the verified picture of a device: its own clip, a real model or a real photo turntable. Then what Breakwater drew for that model itself, and a plain symbol for a device it does not know.</summary>
sealed class Stage : Border
{
    readonly Grid inside = new(); MediaElement? clip; Action<double>? turn; double angle; Point grab; bool wantPlay; readonly double tall; object? job;
    public event Action<string>? Failed;
    public Stage(double height) { tall = height; Height = height; Background = Ui.B("#06091332"); CornerRadius = new(18); BorderBrush = Ui.B("#ffffff10"); BorderThickness = new(1); Child = inside; ClipToBounds = true; }
    public bool Turns => turn != null;
    static string Frame_(string set, int i) => $"pack://application:,,,/Breakwater;component/assets/{set}/{i:00}.png"; static readonly Dictionary<string, BitmapImage> stills = [];
    /// <summary>One small picture of a model Breakwater drew, from the side it comes to rest at.</summary>
    public static BitmapImage Still(string set) { if (stills.TryGetValue(set, out var b)) return b; b = new(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelHeight = 128; b.UriSource = new(Frame_(set, 7)); b.EndInit(); b.Freeze(); return stills[set] = b; }
    public void Show(string kind, string? media, string? model = null)
    {
        Stop(); inside.Children.Clear(); turn = null; Cursor = null;
        if (media == null && Devices.Drawn(model) is { } set) { try { Photos([.. Enumerable.Range(0, 72).Select(i => Frame_(set, i))], set); } catch (Exception e) when (Unreadable(e)) { Fail(kind, e.Message); } return; }
        if (media == null) { Symbol(kind); return; }
        try
        {
            var type = Path.GetExtension(media).ToLowerInvariant();
            if (Directory.Exists(media)) Photos(Devices.Turntable(media)); else if (type == ".glb") Solid(media, kind); else Film(media, kind);
        }
        catch (Exception e) when (Unreadable(e)) { Fail(kind, e.Message); }
    }
    static bool Unreadable(Exception e) => e is IOException or InvalidDataException or NotSupportedException or JsonException or KeyNotFoundException or ArgumentException or InvalidOperationException or UnauthorizedAccessException or COMException;
    /// <summary>A model can be large, so it is read off the UI thread, with the symbol in its place until then.</summary>
    async void Solid(string file, string kind)
    {
        Symbol(kind); var mine = job = new object();
        try { var m = await Task.Run(() => { var g = Glb.Load(File.ReadAllBytes(file)); g.Freeze(); return g; }); if (job != mine) return; inside.Children.Clear(); Model(new() { Children = { m } }); }
        catch (Exception e) when (Unreadable(e)) { if (job == mine) Fail(kind, e.Message); }
    }
    /// <summary>The fictional headphones of the design package. Only the card marked as a demo shows them.</summary>
    internal static string DemoFrame(int i) => Frame_("demo", i);
    public void Demo() { Stop(); inside.Children.Clear(); try { Photos([.. Enumerable.Range(0, 72).Select(i => DemoFrame(i))]); } catch (Exception e) when (e is IOException or NotSupportedException or COMException or ArgumentException) { Fail("Headphones", e.Message); } }
    void Fail(string kind, string why) { Stop(); inside.Children.Clear(); Symbol(kind); Failed?.Invoke(why); }
    void Symbol(string kind) => inside.Children.Add(new Border { Width = 52, Height = 52, CornerRadius = new(26), Background = Ui.B("#ffffff14"), Child = Ui.Icon(DevicesPanel.Glyph(kind), 26) });
    static bool Quiet => Comfort.Still || Comfort.Saver;
    void Film(string file, string kind)
    {
        clip = new MediaElement { Source = new(file), IsMuted = true, Volume = 0, LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, Stretch = Stretch.Uniform, ScrubbingEnabled = true, Height = tall };
        clip.MediaFailed += (_, _) => Fail(kind, "This clip could not be read. Try an H.264 MP4."); wantPlay = !Quiet; inside.Children.Add(clip);
        if (wantPlay) clip.Play(); else { clip.Play(); clip.Pause(); }                                                                 // a still first frame under reduced motion
    }
    public bool HasClip => clip != null;
    public void Replay() { if (clip == null) return; clip.Position = TimeSpan.Zero; clip.Play(); }
    /// <summary>Nothing keeps decoding once it is out of sight.</summary>
    public void Stop() { turn = null; arrive = null; opening = false; job = null; if (clip == null) return; clip.Stop(); clip.Close(); clip.Source = null; clip = null; }
    /// <summary>How many pictures there are of the case opening, and how long they take. The last one runs into the first of the turntable.</summary>
    public const int Opens = 54; const double Rise = 2.1; Action? arrive; bool opening;
    static BitmapImage Picture(string file, int high) { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelHeight = high; b.UriSource = new(file); b.EndInit(); b.Freeze(); return b; }
    /// <summary>The case opens and the earbuds rise out of it. A picture that is late holds the one before it.</summary>
    static void Opening(Image img, string set, int high, double from, Func<bool> alive, Action done)
    {
        var all = new BitmapImage?[Opens]; int ready = 0, first = Math.Min(Opens - 1, (int)(from / Rise * Opens)); double start = -1;
        try { all[first] = Picture(Frame_(set + "/open", first), high); } catch (Exception e) when (Unreadable(e)) { done(); return; } img.Source = all[first]; ready = first + 1;
        Task.Run(() => { try { for (int i = first + 1; i < Opens; i++) { all[i] = Picture(Frame_(set + "/open", i), high); Volatile.Write(ref ready, i + 1); } } catch (Exception e) when (Unreadable(e)) { Volatile.Write(ref ready, -1); } });
        Frame.Run(Step); bool Step(double dt, double now)
        {
            if (!alive()) return false; if (start < 0) start = now - from; int have = Volatile.Read(ref ready); if (have < 0) { done(); return false; }
            int i = (int)((now - start) / Rise * Opens); if (i >= Opens && have == Opens) { done(); return false; } img.Source = all[Math.Clamp(i, first, have - 1)]; return true;
        }
    }
    static (string key, long at) greeted;
    /// <summary>The same arrival, small, for the notch. When the notice is written anew meanwhile, as when the battery is known, it goes on where it was.</summary>
    public static Image Greet(string key, string set, double tall)
    {
        var img = new Image { Height = tall, VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality); long now = Environment.TickCount64; if (greeted.key != key || now - greeted.at > 8000) greeted = (key, now); double gone = (now - greeted.at) / 1000.0;
        if (Quiet || gone >= Rise) img.Source = Still(set); else { bool live = true; img.Unloaded += (_, _) => live = false; Opening(img, set, 128, gone, () => live, () => img.Source = Still(set)); } return img;
    }
    void Photos(string[] files, string? opens = null)
    {
        if (files.Length < 24) throw new InvalidDataException("A turntable needs at least 24 photos."); var img = new Image { Stretch = Stretch.Uniform, Margin = new(6) }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality); inside.Children.Add(img); int n = files.Length, high = (int)(tall * 2); var cache = new System.Collections.Concurrent.ConcurrentDictionary<int, BitmapImage>();
        if (files[0].StartsWith("pack:", StringComparison.Ordinal)) high = Math.Min(304, high); BitmapImage Read(int i) => Picture(files[i], high);
        int Of(double a) => ((int)Math.Round(a / 360 * n) % n + n) % n; int rest = Of(35); cache[rest] = Read(rest);
        Action<double> go = a => { if (cache.TryGetValue(Of(a), out var b)) img.Source = b; }; turn = go; if (opens == null) Entrance(360, 2.2); else { arrive = () => { if (Quiet) { Entrance(); return; } int run = ++rotation; angle = 0; opening = true; Cursor = Cursors.SizeWE; Opening(img, opens, high, 0, () => opening = run == rotation && turn == go, () => { opening = false; Entrance(395, 2.6, true); }); }; arrive(); }
        // The others are read in the order they turn past. One that is late is passed over, so the turn never waits for the disk.
        Task.Run(() => { for (int k = 1; k < n && turn == go; k++) try { int i = (rest + k) % n; cache[i] = Read(i); } catch (Exception e) when (Unreadable(e)) { } Dispatcher.BeginInvoke(() => { if (turn == go && !opening) go(angle); }); });
    }
    void Model(Model3DGroup m)
    {
        var b = m.Bounds; if (b.IsEmpty) throw new InvalidDataException("The model file is empty."); var mid = new Point3D(b.X + b.SizeX / 2, b.Y + b.SizeY / 2, b.Z + b.SizeZ / 2); double wide = Math.Sqrt(b.SizeX * b.SizeX + b.SizeZ * b.SizeZ), room = Math.Max(wide / .76, b.SizeY / .76 * (300 / tall)), far = room / 2 / Math.Tan(16 * Math.PI / 180);
        var spin = new AxisAngleRotation3D(new(0, 1, 0), 0); m.Transform = new RotateTransform3D(spin, mid); var tilt = far * .16; var eye = new Point3D(mid.X, mid.Y + tilt, mid.Z + far);
        var scene = new Model3DGroup { Children = { new AmbientLight(Color.FromRgb(96, 98, 106)), new DirectionalLight(Color.FromRgb(190, 190, 196), new(-.5, -.8, -.9)), new DirectionalLight(Color.FromRgb(70, 78, 96), new(.9, -.1, -.4)), m } };
        inside.Children.Add(new Viewport3D { Camera = new PerspectiveCamera(eye, mid - eye, new(0, 1, 0), 32) { NearPlaneDistance = far / 100, FarPlaneDistance = far * 10 }, Children = { new ModelVisual3D { Content = scene } }, IsHitTestVisible = false }); turn = a => spin.Angle = a; Entrance();
    }
    /// <summary>28 degrees of travel, coming to rest at three-quarters.</summary>
    int rotation;
    public void Nudge(double degrees)
    {
        rotation++;
        angle += degrees;
        turn?.Invoke(angle);
    }
    public void Spin() { if (arrive != null) arrive(); else if (turn != null) Entrance(360, 2.2); }
    void Entrance(double sweep = 28, double seconds = 1.1, bool gently = false) { int run = ++rotation; Cursor = Cursors.SizeWE; var go = turn!; if (Quiet) { angle = 35; go(angle); return; } double start = -1; angle = 35 - sweep; go(angle); Frame.Run(Step); bool Step(double dt, double now) { if (run != rotation || turn != go || IsMouseCaptured) return false; if (start < 0) start = now; double q = M.Clamp((now - start) / seconds); angle = 35 - sweep + sweep * (gently ? q * q * (3 - 2 * q) : 1 - Math.Pow(1 - q, 3)); go(angle); return q < 1; } }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { if (turn == null) { if (clip != null) Replay(); return; } rotation++; grab = e.GetPosition(this); CaptureMouse(); e.Handled = true; }
    protected override void OnMouseMove(MouseEventArgs e) { if (!IsMouseCaptured) return; var p = e.GetPosition(this); angle += (p.X - grab.X) * .6; grab = p; turn?.Invoke(angle); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();
}

/// <summary>Reads plain binary glTF: positions, normals, texture coordinates, base colour. shortcut: no Draco, skins or animation; use a full loader if a maker's file needs them.</summary>
static class Glb
{
    public static Model3DGroup Load(byte[] f)
    {
        uint U(int at) => BinaryPrimitives.ReadUInt32LittleEndian(f.AsSpan(at)); if (f.Length < 28 || U(0) != 0x46546C67 || U(4) != 2) throw new InvalidDataException("This is not a glTF 2.0 .glb file.");
        int size = (int)U(12), bin = 20 + size + 8; if (size < 2 || bin > f.Length) throw new InvalidDataException("The model file is cut short."); var g = JsonDocument.Parse(f.AsMemory(20, size)).RootElement;
        if (g.TryGetProperty("extensionsRequired", out var need) && need.GetArrayLength() > 0) throw new NotSupportedException("This model needs a glTF extension Breakwater does not read. Export it without compression.");
        (int at, int stride, int count, int type) View(int accessor)
        {
            var a = g.GetProperty("accessors")[accessor]; var v = g.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()]; int type = a.GetProperty("componentType").GetInt32(), n = a.GetProperty("type").GetString() switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, _ => 4 }, unit = type is 5120 or 5121 ? 1 : type is 5122 or 5123 ? 2 : 4;
            int at = bin + Int(v, "byteOffset") + Int(a, "byteOffset"), stride = Int(v, "byteStride", unit * n), count = a.GetProperty("count").GetInt32(); if (count < 0 || at < bin || (long)at + (long)stride * Math.Max(0, count - 1) + unit * n > f.Length) throw new InvalidDataException("The model file points outside itself."); return (at, stride, count, type);
        }
        float F(int at) => BinaryPrimitives.ReadSingleLittleEndian(f.AsSpan(at));
        Material Paint(JsonElement p)
        {
            Brush b = new SolidColorBrush(Color.FromRgb(214, 214, 218)); if (!p.TryGetProperty("material", out var mi)) return new DiffuseMaterial(b);
            if (g.GetProperty("materials")[mi.GetInt32()].TryGetProperty("pbrMetallicRoughness", out var pbr))
            {
                if (pbr.TryGetProperty("baseColorFactor", out var c)) { byte S(int i) => (byte)(255 * Math.Pow(Math.Clamp(c[i].GetDouble(), 0, 1), 1 / 2.2)); b = new SolidColorBrush(Color.FromArgb((byte)(255 * Math.Clamp(c[3].GetDouble(), 0, 1)), S(0), S(1), S(2))); }
                if (pbr.TryGetProperty("baseColorTexture", out var t) && g.GetProperty("images")[g.GetProperty("textures")[t.GetProperty("index").GetInt32()].GetProperty("source").GetInt32()].TryGetProperty("bufferView", out var bv)) { var v = g.GetProperty("bufferViews")[bv.GetInt32()]; var img = new BitmapImage(); img.BeginInit(); img.CacheOption = BitmapCacheOption.OnLoad; img.DecodePixelWidth = 1024; img.StreamSource = new MemoryStream(f, bin + Int(v, "byteOffset"), v.GetProperty("byteLength").GetInt32()); img.EndInit(); img.Freeze(); b = new ImageBrush(img) { ViewportUnits = BrushMappingMode.Absolute, TileMode = TileMode.Tile }; }
            }
            return new MaterialGroup { Children = { new DiffuseMaterial(b), new SpecularMaterial(new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)), 40) } };
        }
        Model3DGroup Node(int i, int depth)
        {
            if (depth > 32) throw new InvalidDataException("The model is nested too deeply."); var n = g.GetProperty("nodes")[i]; var o = new Model3DGroup(); double[] D(string k) => [.. n.GetProperty(k).EnumerateArray().Select(x => x.GetDouble())];
            if (n.TryGetProperty("matrix", out _)) { var m = D("matrix"); o.Transform = new MatrixTransform3D(new(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15])); }
            else { var m = Matrix3D.Identity; if (n.TryGetProperty("scale", out _)) { var s = D("scale"); m.Scale(new(s[0], s[1], s[2])); } if (n.TryGetProperty("rotation", out _)) { var r = D("rotation"); m.Rotate(new Quaternion(r[0], r[1], r[2], r[3])); } if (n.TryGetProperty("translation", out _)) { var t = D("translation"); m.Translate(new(t[0], t[1], t[2])); } o.Transform = new MatrixTransform3D(m); }
            if (n.TryGetProperty("mesh", out var mesh)) foreach (var p in g.GetProperty("meshes")[mesh.GetInt32()].GetProperty("primitives").EnumerateArray())
                {
                    if (Int(p, "mode", 4) != 4) continue; var at = p.GetProperty("attributes"); var geo = new MeshGeometry3D(); var v = View(at.GetProperty("POSITION").GetInt32()); for (int j = 0; j < v.count; j++) geo.Positions.Add(new(F(v.at + j * v.stride), F(v.at + j * v.stride + 4), F(v.at + j * v.stride + 8)));
                    if (at.TryGetProperty("NORMAL", out var ni)) { var w = View(ni.GetInt32()); for (int j = 0; j < w.count; j++) geo.Normals.Add(new(F(w.at + j * w.stride), F(w.at + j * w.stride + 4), F(w.at + j * w.stride + 8))); }
                    if (at.TryGetProperty("TEXCOORD_0", out var ti) && View(ti.GetInt32()) is { type: 5126 } uv) for (int j = 0; j < uv.count; j++) geo.TextureCoordinates.Add(new(F(uv.at + j * uv.stride), F(uv.at + j * uv.stride + 4)));
                    if (p.TryGetProperty("indices", out var ii)) { var x = View(ii.GetInt32()); for (int j = 0; j < x.count; j++) { int k = x.at + j * x.stride; geo.TriangleIndices.Add(x.type == 5125 ? (int)U(k) : x.type == 5123 ? BinaryPrimitives.ReadUInt16LittleEndian(f.AsSpan(k)) : f[k]); } } else for (int j = 0; j < v.count; j++) geo.TriangleIndices.Add(j);
                    geo.Freeze(); var paint = Paint(p); o.Children.Add(new GeometryModel3D(geo, paint) { BackMaterial = paint });
                }
            if (n.TryGetProperty("children", out var kids)) foreach (var c in kids.EnumerateArray()) o.Children.Add(Node(c.GetInt32(), depth + 1)); return o;
        }
        var all = new Model3DGroup(); foreach (var n in g.GetProperty("scenes")[Int(g, "scene")].GetProperty("nodes").EnumerateArray()) all.Children.Add(Node(n.GetInt32(), 0)); return all;
    }
    static int Int(JsonElement e, string k, int d = 0) => e.TryGetProperty(k, out var v) ? v.GetInt32() : d;
}

sealed class DevicesPanel : Panel
{
    public static DevicesPanel For(Screen32 s) => Get(s, x => new DevicesPanel(x)); string? key; readonly Stage stage = new(150); string? trial, trialFor; bool choosing; string shown = "", trouble = ""; readonly Slider bar; readonly Live volume = new(() => Audio.Output, (t, v) => Audio.SetVolume(false, t, v), App.Notice);
    DevicesPanel(Screen32 s) : base("Audio devices", s, 408, 24, new(20)) { Origin = new(.72f, 0); bar = Ui.Slider("Output volume", 0, volume.Set); Devices.Changed += Refresh; Audio.Changed += Level; stage.Failed += w => { trouble = w; if (Active == this) App.Ui.BeginInvoke(() => { if (Active == this) Rebuild(); }); }; }
    public override void Dispose() { Devices.Changed -= Refresh; Audio.Changed -= Level; stage.Stop(); base.Dispose(); }
    public static string Glyph(string kind) => kind switch { "Earbuds" => "pods", "Headphones" or "Headset" => "phones", "Microphone" => "mic", _ => "sound" };
    public static string Called(AudioDevice d) => Scenes.Private ? d.Kind : d.Name;
    public void Show(string k) { key = k; Launch(); }
    void Refresh() { if (Active == this) Rebuild(); } void Level() { if (Visible && !volume.Pending) bar.Show(Audio.Output.Value); }
    protected override void FocusFirst() => Win.MoveFocus(new(FocusNavigationDirection.First)); protected override void Hidden() { stage.Stop(); shown = ""; trial = null; choosing = false; trouble = ""; }
    AudioDevice? Picked => Devices.All.FirstOrDefault(d => d.Key == key) ?? Devices.All.FirstOrDefault(d => d.Default) ?? Devices.All.FirstOrDefault();
    protected override UIElement Build()
    {
        if (stage.Parent is Panel_ old) old.Children.Remove(stage); if (bar.Parent is Panel_ b0) b0.Children.Remove(bar); var d = Picked; int on = Devices.All.Count(x => x.Active); var body = new StackPanel { Children = { Ui.Title("Audio devices", on == 1 ? "1 connected" : $"{on} connected") } };
        if (d == null) { body.Children.Add(Ui.Card(new TextBlock { Text = Audio.Output.Ok ? "Reading your devices…" : Audio.Output.Reason, TextWrapping = TextWrapping.Wrap, FontSize = 12 })); body.Children.Add(Links()); return body; }
        if (trialFor != d.Key) { trial = null; trialFor = d.Key; choosing = false; trouble = ""; }
        var list = new StackPanel(); foreach (var x in Devices.All) { var row = Ui.Button(Ui.Sides(Ui.Row(10, Ui.Icon(Glyph(x.Kind), 17), new TextBlock { Text = Called(x), FontSize = 12, MaxWidth = 210, TextTrimming = TextTrimming.CharacterEllipsis }), x == d ? Ui.Icon("check", 13, Ui.B("#ffcb78")) : new Border()), $"{Called(x)}, {x.Status}", () => { key = x.Key; Rebuild(); }, x == d ? "#ffffff1c" : null, 12, new(10, 8, 10, 8)); row.HorizontalContentAlignment = HorizontalAlignment.Stretch; if (!x.Active) row.Opacity = .65; row.Margin = new(0, 0, 0, 4); list.Children.Add(row); } body.Children.Add(Scroll(list, 147));
        string? model = Devices.ModelOf(d), media = trial ?? Devices.MediaOf(d); string face = d.Key + media + (Scenes.Private ? null : model); if (shown != face) { shown = face; trouble = ""; stage.Show(d.Kind, media, Scenes.Private ? null : model); } stage.Margin = new(0, 10, 0, 12); body.Children.Add(stage);
        var name = new TextBlock { Text = Called(d), FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center }; body.Children.Add(name);
        var facts = new List<string> { d.Status }; if (Devices.BatteryOf(d) is { } pct && d.Active) facts.Add($"{pct}%"); string line = string.Join(" · ", facts), info = Scenes.Private ? "" : trouble != "" ? trouble : trial != null ? "Preview only. Keep it if this is the exact product." : media != null || Devices.Drawn(model) != null ? model! : model != null ? Recognise.IsApple(model) ? model + ". Apple's own pairing clip has not been added." : model + ". No matching clip or model yet." : d.Kind == "Earbuds" || d.Kind.StartsWith("Head") ? "Exact model not confirmed." : d.Kind + ".";
        body.Children.Add(new TextBlock { Text = line + "\n" + info, FontSize = 11.5, Opacity = .85, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new(12, 5, 12, 10), LineHeight = 16 });
        if (d.Default && Audio.Output.Ok) { bar.Show(Audio.Output.Value); var i = Ui.Icon("sound", 15); i.Margin = new(4, 0, 9, 0); body.Children.Add(new DockPanel { Margin = new(0, 0, 0, 10), Children = { i, bar } }); }
        if (choosing) Choose(body, d); else Actions(body, d, model, media); body.Children.Add(Links()); return Scroll(body);
    }
    static UIElement Links() { var g = Ui.Grid(2, 7, Ui.Pill("Sound settings ↗", () => { CloseActive(false); Catalog.OpenSettings("sound"); }), Ui.Pill("Bluetooth ↗", () => { CloseActive(false); Catalog.OpenSettings("bluetooth"); })); g.Margin = new(-3.5, 3.5, -3.5, -3.5); return g; }
    void Actions(StackPanel body, AudioDevice d, string? model, string? media)
    {
        if (!d.Strong) return; var keys = new List<UIElement>();                                     // jacks and built-in speakers have no product to match
        if (trial != null) { keys.Add(Ui.Button(Ui.Text("Keep for this device", 12, 600), "Keep for this device", async () => { try { var name = await Devices.Import(trial); trial = null; Devices.Bind(d, model!, name); Rebuild(); } catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { trouble = e.Message; Rebuild(); } }, "#ffffff24", 12, new(6, 9, 6, 9))); keys.Add(Ui.Pill("Discard", () => { trial = null; Rebuild(); })); }
        else
        {
            keys.Add(Ui.Pill(model == null ? "Choose model" : "Change model", () => { choosing = true; Rebuild(); })); if (model != null) keys.Add(Ui.Pill(media == null ? "Add product clip" : "Replace clip", () => Browse(d, model))); if (media != null && stage.HasClip) keys.Add(Ui.Pill("Replay", stage.Replay)); if (Store.Saved.Models.ContainsKey(d.Key)) keys.Add(Ui.Pill("Forget match", () => { Devices.Forget(d.Key); Rebuild(); }));
        }
        var g = Ui.Grid(keys.Count == 1 ? 1 : 2, 7, [.. keys]); g.Margin = new(-3.5, -3.5, -3.5, -3.5); body.Children.Add(g);
    }
    void Browse(AudioDevice d, string model)
    {
        Busy = true; string? file = null;
        try { var o = new OpenFileDialog { Title = $"Clip, .glb model or first turntable photo for {model}", Filter = "Product media|*.mp4;*.mov;*.m4v;*.wmv;*.glb;*.jpg;*.jpeg;*.png|All files|*.*" }; if (o.ShowDialog(Win) == true) file = o.FileName; } finally { Busy = false; }
        if (file == null) return; if (Devices.All.All(x => x.Key != d.Key)) { App.Notice("That device has gone. Select it again."); return; }
        if (Path.GetExtension(file).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png") file = Path.GetDirectoryName(file)!; trial = file; Win.Activate(); Rebuild();
    }
    void Choose(StackPanel body, AudioDevice d)
    {
        bool pods = d.Name.Contains("airpods", StringComparison.OrdinalIgnoreCase) || Devices.EvidenceOf(d).StartsWith("004C"); if (pods) { var list = new StackPanel(); foreach (var m in Recognise.AppleModels) { var b = Ui.Button(Ui.Text(m, 12), m, () => Take(m), "#ffffff0c", 10, new(10, 7, 10, 7)); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Margin = new(0, 0, 0, 4); list.Children.Add(b); } body.Children.Add(Scroll(list, 110)); }
        else { var box = new TextBox { FontSize = 13, MaxLength = 80, Text = Scenes.Private ? "" : d.Name, Padding = new(8) }; AutomationProperties.SetName(box, "Exact model and variant"); body.Children.Add(Ui.Card(box, "#09091247", 12, new(2))); var ok = Ui.Pill("This is the exact model", () => { if (box.Text.Trim() != "") Take(box.Text.Trim()); }); ok.Margin = new(0, 7, 0, 0); body.Children.Add(ok); }
        var back = Ui.Pill("Back", () => { choosing = false; Rebuild(); }); back.Margin = new(0, 7, 0, 0); body.Children.Add(back); void Take(string m) { choosing = false; Devices.Bind(d, m, null); Rebuild(); }
    }
}
