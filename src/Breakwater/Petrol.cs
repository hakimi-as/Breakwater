namespace Breakwater;

/// <summary>W1, The Last Petrol Station: an attendant, a cat, one road and a great deal of sky.</summary>
sealed class Petrol : World
{
    const int Warm = 0xFFD08A, Ink = 0x0D0B20, Dust = 0x9A5A48, Pale = 0xBFD4FF, Red = 0xE0402E, Home = 342, Spot = 322, Dish = 306;
    const int Open_ = Sky | Mesa | Flat | Ground, Behind = All & ~Front & ~Weed, Before = All & ~Weed;
    /// <summary>How much power there is under the canopy and in the cabin; boost: how clear the stars are; shade: clouds.</summary>
    double yard = 1, cabin = 1, boost, shade, door; bool man, cat, tube1 = true, tube2 = true, mugless; readonly int[] stars; readonly bool keeps;
    /// <summary>The cat's story: 1 the cup was caught, 2 the saucer is out, 3 to 5 quiet visits, from 5 on it sleeps on the pump.</summary>
    int chapter; static string File_ => Path.Combine(Store.Folder, "world-W1.txt");

    public Petrol(Paper p, int? seed) : base(p, seed)
    {
        keeps = seed == null; try { if (keeps && File.Exists(File_) && int.TryParse(File.ReadAllText(File_), out int n)) chapter = Math.Clamp(n, 0, 5); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("world", e); }
        stars = [.. Enumerable.Range(0, W * 150).Where(i => Of[i] == Sky && (Lit[i] >> 8 & 255) > 105 && (Lit[i] & 255) > 140)];
        Events =
        [
            new("Shooting star", Often.Minor, 3, 20, ["sky"], Shooting), new("Satellite", Often.Minor, 2, 60, [], Satellite), new("Lamp flicker", Often.Minor, 2, 40, ["power"], Flicker), new("Tumbleweed", Often.Minor, 2, 50, ["road"], Tumble), new("Far headlights", Often.Minor, 2, 40, ["road"], FarLights), new("Bats", Often.Minor, 1.5, 60, [], Bats),
            new("Cat stroll", Often.Animal, 3, 60, ["cat"], Stroll), new("Cat wash", Often.Animal, 3, 50, ["cat"], Wash), new("Cat nap", Often.Animal, 2, 120, ["cat"], Nap), new("Coyote", Often.Animal, 1.5, 200, ["verge"], Coyote), new("Hare", Often.Animal, 2, 120, ["verge"], Hare), new("Owl", Often.Animal, 1.5, 200, ["roof"], Owl), new("Howl", Often.Animal, 1, 300, ["mesa"], Howl), new("Geese", Often.Animal, 1, 300, ["sky"], Geese),
            new("Paper cup", Often.Animal, 4, 300, ["cat", "verge"], PaperCup, () => chapter == 0), new("The saucer", Often.People, 5, 300, ["man", "door"], Saucer, () => chapter == 1), new("Cat at the saucer", Often.Animal, 4, 300, ["cat"], Visit, () => chapter >= 2), new("Cat on the pump", Often.Animal, 4, 300, ["cat"], OnPump, () => chapter >= 5),
            new("Car", Often.People, 4, 20, ["road"], Car), new("Car leaving", Often.People, 3, 20, ["road"], Away), new("Truck", Often.People, 2, 90, ["road"], Truck), new("Cyclist", Often.People, 1.5, 200, ["road"], Cyclist), new("Fuel stop", Often.People, 2, 240, ["road", "man"], Fuel), new("Sweep", Often.People, 2, 240, ["man", "door"], Sweep), new("Coffee refill", Often.People, 3, 150, ["man", "door"], Refill), new("Lantern walker", Often.People, 1, 300, ["far"], Lantern),
            new("Dust front", Often.Weather, 2, 900, ["weather", "power", "sky"], DustFront), new("Rain", Often.Weather, 2, 900, ["weather", "sky"], Rain), new("Distant storm", Often.Weather, 2, 600, ["weather", "mesa"], Storm), new("Power cut", Often.Weather, 1.5, 900, ["power", "man"], PowerCut),
            new("Meteor in three", Often.Rare, 2, 600, ["sky"], Meteor), new("Star coach", Often.Rare, 1.5, 1200, ["road", "cat"], Coach), new("Night train", Often.Rare, 2, 600, ["far"], Train), new("Airship", Often.Rare, 1.5, 900, ["sky"], Airship),
            new("The road overhead", Often.Legend, 1, 3600, ["sky", "road"], RoadOverhead), new("Sky whale", Often.Legend, 1, 3600, ["sky"], Whale), new("The mesa looks", Often.Legend, 1, 3600, ["mesa"], MesaEye),
            new("A visitor", Often.Secret, 1, 9000, ["sky", "mesa", "far", "man", "cat", "door", "verge"], Visitor),
        ];
    }
    public override bool Settled => yard == 1 && cabin == 1 && boost == 0 && shade == 0 && door == 0 && tube1 && tube2 && !mugless;
    void Chapter(int n) { if (n <= chapter) return; chapter = Math.Min(n, 5); if (keeps) try { Directory.CreateDirectory(Store.Folder); File.WriteAllText(File_, chapter.ToString()); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("world", e); } }

    // ------------------------------------------------------------ the place
    protected override void Ground_()
    {
        if (yard >= 1 && cabin >= 1) Array.Copy(Lit, Px, Px.Length);
        else for (int y = 0, i = 0; y < H; y++) for (int x = 0; x < W; x++, i++) Px[i] = Lit[i] == Dark[i] ? Lit[i] : Mix(Dark[i], Lit[i], x < 345 ? yard : x > 355 ? cabin : yard + (cabin - yard) * (x - 345) / 10);
        if (shade > 0) for (int i = 0; i < W * 218; i++) if ((Of[i] & (Sky | Mesa | Flat)) != 0) Px[i] = Mix(Px[i], 0x1B2244, shade * .8);
        if (boost > 0) for (int i = 0; i < W * 150; i++) if (Of[i] == Sky) { double k = Math.Clamp(((Px[i] >> 8 & 255) - 45) / 60.0, 0, 1) * Math.Min(1, (150 - i / W) / 45.0); if (k > 0) Px[i] = Dim(Px[i], 1 + boost * .6 * k); }
        foreach (int i in stars) { double h = Hash(i, 3), s = Math.Sin(T * (1.1 + h * 2.3) + h * 40); if (h > .35 && s > .55) Px[i] = Dim(Px[i], .62); else if (h > .8 && s < -.8 && shade <= 0) { Dot(i % W - 1, i / W, Pale, .35, Sky); Dot(i % W + 1, i / W, Pale, .35, Sky); } }
        if (!tube1 && yard > .1) { Box(229, 131, 24, 4, 0x3A3048); Shadow(205, 268); } if (!tube2 && yard > .1) { Box(304, 135, 24, 4, 0x3A3048); Shadow(285, 345); }
        if (T % 2.5 < .5) { Dot(451, 66, Red); Add(450, 66, Red, .35); Add(452, 66, Red, .35); Add(451, 65, Red, .35); }
        if (door > 0) { int n = (int)Math.Round(15 * door); Box(403, 159, n, 50, cabin > .3 ? 0xF0A850 : 0x20203C); Box(403 + n, 159, 1, 50, 0x3C2530); if (cabin > .3) for (int y = 209; y < 222; y++) for (int x = 398 - (y - 209); x < 403 + n + (y - 209); x++) Add(x, y, 0xA06028, .5 * Steps(1 - (y - 209) / 14.0, x, y), Ground); }
        if (chapter >= 2) Show("saucer", Dish, 211);
    }
    /// <summary>One tube is out: less light beneath it.</summary>
    void Shadow(int a, int b) { for (int y = 120; y < 232; y++) for (int x = a; x < b; x++) { int i = y * W + x; if ((Of[i] & (House | Ground | Front)) != 0) Px[i] = Mix(Px[i], Dark[i], .45); } }

    protected override void Live()
    {
        double c = T % 23;
        if (!man) { bool look = T % 67 > 60; string pose = mugless ? look ? "gazebare" : "hands" : look ? "gaze" : c is > 17 and < 17.4 or > 19.6 and < 20 ? "sip1" : c is >= 17.4 and <= 19.6 ? "sip2" : "side"; Man(pose, Home, true); if (pose is "side" or "gaze") Steam(Home - 6, 183); }
        if (!cat) Cat(T % 31 > 27 ? "catback" : T % 1.6 < .8 || T % 19 < 12 ? "catsit" : "catsit2", Spot);
        // moths, for as long as there is a lamp
        if (cabin > .6) Put(On.Yard, () => { for (int i = 0; i < 3; i++) { double a = T * (2.3 + i * .9) + i * 2, r = 6 + 4 * Math.Sin(T * 1.7 + i * 3); Dot(392 + Math.Cos(a) * r * 1.4, 150 + Math.Sin(a * 1.3) * r * .7 + 2, 0xFFE8B8, .8); } });
        man = cat = false;
    }
    double Light(double x) => .62 + .38 * (x < 345 ? yard : cabin);
    void Man(string pose, double x, bool left, double y = 209) { man = true; double l = Light(x); Put(On.Yard, () => Show(pose, x, y, left, l)); }
    void Cat(string pose, double x, double y = 210, bool left = true) { cat = true; double l = Light(x); Put(On.Yard, () => Show(pose, x, y, left, l)); }
    void Steam(double x, double y) => Put(On.Yard, () => { for (int i = 0; i < 4; i++) { double k = (T * .55 + i * .25) % 1; Add(x + Math.Sin(k * 7 + i * 2 + T) * 1.4, y - k * 9, 0xB8B4D0, .55 * (1 - k), Behind); } });
    /// <summary>At thirty pixels a second the feet stand still on the ground.</summary>
    IEnumerable<int> Walk(double from, double to, string gait = "walk") { double d = Math.Abs(to - from); for (double at = 0; at < d; at += 2.5) { Man(gait + (int)(at / 3.75) % 8, from + Math.Sign(to - from) * at, to < from); yield return 0; } }
    IEnumerable<int> Stand(string pose, double x, bool left, double seconds) { foreach (var i in Wait(seconds)) { Man(pose, x, left); yield return i; } }
    IEnumerable<int> Pad(double from, double to, double speed = 1.5) { double d = Math.Abs(to - from); int n = 0; for (double at = 0; at < d; at += speed) { Cat("catwalk" + n++ / 2 % 4, from + Math.Sign(to - from) * at, 210, to < from); yield return 0; } }
    IEnumerable<int> Sit(string pose, double x, double seconds, bool left = true, double y = 210) { foreach (var i in Wait(seconds)) { Cat(pose, x, y, left); yield return i; } }
    /// <summary>In through the door, a while behind the window, and out again.</summary>
    IEnumerable<int> Inside(double seconds)
    {
        for (int i = 0; i < 6; i++) { door = i / 5.0; Man("back", 410, false); yield return 0; }
        int n = (int)(seconds * Beat); for (int i = 0; i < n; i++) { man = true; door = i < n - 8 ? Math.Max(0, 1 - i / 6.0) : (i - n + 8) / 8.0; double k = i / (double)n, x = 388 - 26 * Math.Min(1, Math.Min(k, 1 - k) * 3.2); Put(On.Yard, () => { for (int y = 162; y < 188; y++) for (int a = -6; a <= 6; a++) { double X = x + a; int at = y * W + (int)X; if (X is > 353 and < 392 && (Lit[at] >> 16 & 255) > 170 && (y < 170 ? a * a + (y - 166) * (y - 166) * 1.1 < 15 : Math.Abs(a) < 6)) Px[at] = Mix(Px[at], 0x4A2A30, .85); } }); yield return 0; }
        for (int i = 0; i < 6; i++) { door = 1 - i / 5.0; Man("front", 410, false); yield return 0; } door = 0;
    }

    // ------------------------------------------------------------ small things
    IEnumerable<int> Streak(double x, double y, double dx, double dy, int beats, int tail, int c) { for (int i = 0; i < beats; i++) { double X = x + dx * i, Y = y + dy * i, k = Math.Sin(Math.PI * (i + 1) / (beats + 1)); Put(On.Sky, () => { double l = Math.Sqrt(dx * dx + dy * dy); for (int j = 0; j < tail; j++) Add(X - dx / l * j, Y - dy / l * j, c, k * (1 - j / (double)tail), Sky); Dot(X, Y, 0xFFFFFF, k, Sky); }); yield return 0; } }
    IEnumerable<int> Shooting() => Streak(Roll(60, 420), Roll(8, 60), Dice.Next(2) == 0 ? 9 : -9, Roll(2.5, 5), Dice.Next(7, 12), 26, Pale);
    IEnumerable<int> Satellite() { double x = -4, y = Roll(20, 90), dy = Roll(-.12, .12); for (; x < W; x += .9) { double X = x, Y = y += dy; Put(On.Sky, () => { Dot(X, Y, 0xE8F0FF, T % 3 < .3 ? 1 : .7, Sky); }); yield return 0; } }
    IEnumerable<int> Flicker() { bool first = Dice.Next(2) == 0; int n = Dice.Next(24, 48); for (int i = 0; i < n; i++) { bool on = Dice.NextDouble() > .45; if (first) tube1 = on; else tube2 = on; yield return 0; } tube1 = tube2 = true; }
    IEnumerable<int> Tumble()
    {
        double turn = 0; for (double z = 130; z > 11; z -= .32 + z * .006) { turn += .5; double hop = Math.Abs(Math.Sin(turn * .7)) * .5; var (x, y, s) = At(z, 0, -2.4, .42 + hop); double r = Math.Max(1, 9.5 * s), a0 = turn; Put(On.Verge, () => { for (int j = 0; j < 9; j++) { double a = a0 + j * .7; Line(x + Math.Cos(a) * r, y + Math.Sin(a) * r, x + Math.Cos(a + 2.2) * r, y + Math.Sin(a + 2.2) * r, j % 3 == 0 ? 0x8A5C50 : 0x3E2A3C, 1, Before); } }); yield return 0; }
    }
    IEnumerable<int> FarLights() { for (double z = 420; z > 150; z -= 1.6) { var (x, y, _) = At(z, 0, 0, .7); double k = Math.Min(1, (420 - z) / 40) * Math.Min(1, (z - 150) / 25); Put(On.Far, () => { Glow(x, y, 7, 3, Warm, .7 * k, Before); Dot(x, y, 0xFFF0CC, k, Before); Dot(x + 2, y, 0xFFF0CC, k * .8, Before); }); yield return 0; } }
    IEnumerable<int> Bats() { int n = Dice.Next(3, 6); double side = Dice.Next(2) == 0 ? 1 : -1; for (int i = 0; i < 150; i++) { int q = i; Put(On.Sky, () => { for (int b = 0; b < n; b++) { double k = q * 3.4 - b * 17, x = side > 0 ? k - 10 : W + 10 - k, y = 146 + 12 * Math.Sin(k * .03 + b) + 6 * Math.Sin(q * .5 + b * 2); int f = (q + b) % 4 < 2 ? 1 : -1; Dot(x, y, Ink, 1, Sky); for (int s = -1; s <= 1; s += 2) { Dot(x + s, y - f, Ink, 1, Sky); Dot(x + 2 * s, y - f, Ink, 1, Sky); Dot(x + 3 * s, y, Ink, 1, Sky); } } }); yield return 0; } }

    // ------------------------------------------------------------ animals
    IEnumerable<int> Stroll()
    {
        double to = Roll(225, 285); foreach (var i in Pad(Spot, to)) yield return i; foreach (var i in Sit("catback", to, Roll(3, 8))) yield return i; foreach (var i in Sit("catup", to, 3)) yield return i; foreach (var i in Pad(to, Spot)) yield return i;
    }
    IEnumerable<int> Wash() { for (int i = Dice.Next(50, 110); i > 0; i--) { Cat(i / 4 % 2 == 0 ? "catwash1" : "catwash2", Spot); yield return 0; } }
    IEnumerable<int> Nap() { for (int i = Dice.Next(300, 700); i > 0; i--) { Cat(i / 14 % 2 == 0 ? "catnap1" : "catnap2", Spot); yield return 0; } foreach (var i in Sit("catup", Spot, 1.5)) yield return i; }
    /// <summary>The strip between the forecourt and the road, from the right of the picture to the left.</summary>
    static (double y, double size) Verge(double x) => (217 + Math.Max(0, x - 180) * .066, Math.Clamp(.55 + (x - 180) * .0035, .45, 1.15));
    void Beast(string name, double x, bool left) { var (y, s) = Verge(x); double l = .7 + .5 * yard * Math.Max(0, 1 - Math.Abs(x - 250) / 110); Put(On.Verge, () => Show(name, x, y, left, l, Before, size: s)); }
    IEnumerable<int> Coyote()
    {
        int n = 0; double stop = Roll(250, 330); for (double x = 492; x > 130; x -= 2.2 * Verge(x).size) { if (x < stop) { stop = -1; foreach (var _ in Wait(3)) { Beast("foxstop", x, T % 2 < 1.2); yield return 0; } } Beast("fox" + n++ / 2 % 4, x, true); yield return 0; }
    }
    IEnumerable<int> Hare() { for (double x = 486; x > 140;) { int hops = Dice.Next(2, 6); for (int h = 0; h < hops; h++) for (int i = 0; i < 5; i++) { double s = Verge(x).size; x -= 3.6 * s; double X = x, up = Math.Sin(Math.PI * i / 4) * 4 * s; var (y, _) = Verge(X); Put(On.Verge, () => Show("hare1", X, y - up, true, 1.3, Before, size: s)); yield return 0; } foreach (var _ in Wait(Roll(.4, 2))) { Beast("hare0", x, true); yield return 0; } } }
    IEnumerable<int> Owl()
    {
        const double px = 268, py = 109; for (int i = 0; i < 40; i++) { double k = i / 40.0, x = -10 + (px + 10) * k, y = 40 + (py - 40) * k * k + Math.Sin(k * 9) * 4; int f = i / 3 % 2; Put(On.Air, () => Show("owlfly" + f, x, y, false, 2, All)); yield return 0; }
        foreach (var _ in Wait(Roll(14, 30))) { Put(On.Air, () => Show(T % 9 > 6 ? "owlaway" : "owl", px, py, T % 4 < 2, 1.5, All)); yield return 0; }
        for (int i = 0; i < 46; i++) { double x = px + i * 5, y = py - 4 - i * 1.5 + Math.Sin(i * .2) * 4; int f = i / 3 % 2; Put(On.Air, () => Show("owlfly" + f, x, y, false, 2, All)); yield return 0; }
    }
    IEnumerable<int> Howl()
    {
        foreach (var _ in Wait(14)) { double c = T % 5; bool up = c < 2.6; Put(On.Far, () => { Show("coyote" + (up ? 1 : 0), 145, 175, true, 1, Sky | Mesa); if (up) for (int r = 0; r < 3; r++) { double k = (c * .8 + r / 3.0) % 1; for (double a = -2.9; a < -1.7; a += .16) Add(140 + Math.Cos(a) * (4 + k * 14), 168 + Math.Sin(a) * (4 + k * 14), Pale, .3 * (1 - k), Sky); } }); yield return 0; }
    }
    IEnumerable<int> Geese() { double y0 = Roll(30, 80); for (int i = 0; i < 330; i++) { int q = i; Put(On.Sky, () => { for (int b = -4; b <= 4; b++) { double x = -10 + q * 1.7 - Math.Abs(b) * 7, y = y0 + b * 4 - q * .05; int f = (q / 3 + Math.Abs(b)) % 3 - 1; Dot(x, y, 0x8792C8, 1, Sky); Dot(x - 1, y, 0x8792C8, 1, Sky); Dot(x - 1, y - 1 + f, 0x6672B0, 1, Sky); Dot(x - 2, y - 2 * f, 0x4A5698, 1, Sky); } }); yield return 0; } }

    // the cat's story
    IEnumerable<int> PaperCup()
    {
        double x = 150; for (; x < 296; x += 2.6) { double X = x, up = Math.Abs(Math.Sin(x * .11)) * 5; Put(On.Yard, () => Show("cup", X, 212 - up, (int)X / 6 % 2 == 0, 1.1)); if (x > 220) Cat(x > 262 ? "catwalk0" : "catup", Spot, 210, true); yield return 0; }
        void Cup() => Put(On.Yard, () => Show("cup", Dish - 3, 211));
        for (double a = Spot; a > 314; a -= 3) { Cup(); Cat("catpounce", a, 210, true); yield return 0; } foreach (var _ in Wait(4)) { Cup(); Cat(T % 1 < .5 ? "catpounce" : "catwash1", 314); yield return 0; } foreach (var _ in Wait(6)) { Cup(); Cat("catsit", 314); yield return 0; } foreach (var i in Pad(314, Spot)) { Cup(); yield return i; } Chapter(1);
    }
    IEnumerable<int> Saucer()
    {
        foreach (var i in Walk(Home, 410, "mug")) yield return i; foreach (var i in Inside(5)) yield return i; foreach (var i in Walk(410, Dish + 8)) yield return i; foreach (var i in Stand("hands", Dish + 8, true, 1)) yield return i; Chapter(2); foreach (var i in Stand("hands", Dish + 8, true, 2)) yield return i;
        foreach (var i in Walk(Dish + 8, 410)) yield return i; foreach (var i in Inside(3)) yield return i; foreach (var i in Walk(410, Home, "mug")) yield return i;
    }
    IEnumerable<int> Visit() { foreach (var i in Pad(Spot, 313)) yield return i; foreach (var _ in Wait(9)) { Cat(T % .8 < .4 ? "catnap1" : "catnap2", 313); yield return 0; } foreach (var i in Sit("catwash1", 313, 2)) yield return i; foreach (var i in Pad(313, Spot)) yield return i; if (chapter >= 2) Chapter(chapter + 1); }
    IEnumerable<int> OnPump()
    {
        foreach (var i in Pad(Spot, 284)) yield return i; for (int i = 0; i < 8; i++) { double k = i / 7.0; Cat("catpounce", 284, 210 - 40 * k - 10 * Math.Sin(Math.PI * k), true); yield return 0; }
        for (int i = Dice.Next(700, 1400); i > 0; i--) { Cat(i / 15 % 2 == 0 ? "catnap1" : "catnap2", 283, 170); yield return 0; } foreach (var i in Sit("catup", 283, 2, true, 170)) yield return i;
        for (int i = 0; i < 7; i++) { double k = i / 6.0; Cat("catpounce", 284 + 4 * k, 170 + 40 * k * k, false); yield return 0; } foreach (var i in Pad(288, Spot)) yield return i;
    }

    // ------------------------------------------------------------ the road
    /// <summary>A place on the road, in metres, as the picture has it. z0: how far away on the far lane; t: nearer along the road; w: across it, towards us; h: up.</summary>
    static (double x, double y, double s) At(double z0, double t, double w, double h)
    {
        double s0 = 23.04 / z0, side = (307.7 * s0 - 274.6) / (s0 * 21.7) + .48 * t - .876 * w, s = 23.04 / Math.Max(3.5, z0 - .876 * t - .48 * w); return (240 + side * s * 21.7, 213.6 + 35.5 * s + 2.5 * Math.Max(0, 1 - s / .35) - h * 21.7 * s, s);
    }
    /// <summary>Something that drives. u is the length from its back to its front; dir 1 comes, -1 leaves.</summary>
    readonly record struct Ride(double Z, double Lane, int Dir);
    static (double x, double y) P(Ride r, double u, double w, double h) { var (x, y, _) = At(r.Z, r.Dir * u, r.Lane + w, h); return (x, y); }
    int Lit_(int c, Ride r, double u) { double x = At(r.Z, r.Dir * u, r.Lane, 0).x; return Mix(Dim(c, .75), Sum(c, 0x805028, .5), yard * .5 * Math.Max(0, 1 - Math.Abs(x - 255) / 120)); }
    /// <summary>A side cut out of one outline, from the back over the top to the front, and as wide as wide: what faces us of it.</summary>
    void Body(Ride r, (double u, double h)[] cut, double wide, int c, int[]? glass = null)
    {
        for (int i = 0; i + 1 < cut.Length; i++)
        {
            var (a, b) = (cut[i], cut[i + 1]); var (x, _, s) = At(r.Z, r.Dir * a.u, r.Lane, 0); double z = 23.04 / s, over = (x - 240) / (s * 21.7), nt = -(b.h - a.h) * r.Dir, nh = b.u - a.u; if (nt * (.876 * z - .48 * over) + nh * (1.64 - a.h) <= 0) continue;
            Poly([P(r, a.u, -wide / 2, a.h), P(r, b.u, -wide / 2, b.h), P(r, b.u, wide / 2, b.h), P(r, a.u, wide / 2, a.h)], glass?.Contains(i) == true ? 0x2A3560 : Lit_(Dim(c, Math.Abs(nh) > Math.Abs(nt) ? 1.3 : .8), r, a.u), 1, Before);
        }
        Side(r, cut, wide, Lit_(c, r, 2));
    }
    void Side(Ride r, (double u, double h)[] p, double wide, int c, double a = 1) => Poly([.. p.Select(q => P(r, q.u, wide / 2, q.h))], c, a, Before);
    void Wheel(Ride r, double u, double wide, double big) { Side(r, [.. Enumerable.Range(0, 12).Select(i => (u + Math.Cos(i * Math.PI / 6) * big, big + Math.Sin(i * Math.PI / 6) * big))], wide, 0x0B0A18); Side(r, [.. Enumerable.Range(0, 8).Select(i => (u + Math.Cos(i * Math.PI / 4) * big * .5, big + Math.Sin(i * Math.PI / 4) * big * .5))], wide, 0x4A4A68); }
    void Shade_(Ride r, double length, double wide) => Poly([P(r, -.2, -wide / 2, 0), P(r, length + .2, -wide / 2, 0), P(r, length + .2, wide / 2 + .2, 0), P(r, -.2, wide / 2 + .2, 0)], 0x05050F, .6, Ground);
    void Lamps(Ride r, double length, double wide, double high, bool brake = false)
    {
        double u = r.Dir > 0 ? length : 0; int c = r.Dir > 0 ? 0xFFF0C8 : Red; foreach (int e in new[] { -1, 1 }) { var (x, y, s) = At(r.Z, r.Dir * u, r.Lane + e * wide * .38, high); double q = Math.Max(1, 3.6 * s); Oval(x, y, q * .8, q * .6, c, 1, Before); Glow(x, y, (r.Dir > 0 ? 18 : brake ? 14 : 8) * Math.Min(1.3, s) + 3, (r.Dir > 0 ? 12 : 6) * Math.Min(1.3, s) + 2, r.Dir > 0 ? Warm : Red, .6, Before); }
        if (r.Dir > 0) { var (x, y, s) = At(r.Z, length + 4, r.Lane, 0); Glow(x, y, 62 * s, 11 * s, 0xC08A50, .65, Ground); }
    }
    void CarAt(Ride r, int c, bool lamps = true, bool brake = false)
    {
        Shade_(r, 4.3, 1.75); foreach (var u in new[] { .85, 3.4 }) Wheel(r, u, 1.5, .33);
        Body(r, [(0, .35), (.05, .95), (.55, 1), (1.05, 1.42), (2.45, 1.45), (3.1, .98), (4.15, .82), (4.3, .35)], 1.75, c, [2, 4]);
        Side(r, [(1.0, 1.02), (1.25, 1.34), (1.75, 1.36), (1.75, 1.02)], 1.76, 0x202A50); Side(r, [(1.85, 1.02), (1.85, 1.36), (2.4, 1.36), (2.85, 1.0)], 1.76, 0x2A3868); Side(r, [(0, .6), (0, .66), (4.25, .62), (4.25, .56)], 1.76, Dim(c, 1.5)); foreach (var u in new[] { .85, 3.4 }) Wheel(r, u, 1.78, .33); if (lamps) Lamps(r, 4.3, 1.75, .66, brake);
    }
    static readonly int[] paints = [0x7A3440, 0x3C6078, 0x8A6A48, 0x54506E, 0x3E6A5A];
    void TruckAt(Ride r)
    {
        void Cab() { Body(r, [(12.6, .5), (12.6, 2.9), (13, 3.2), (14.3, 3.1), (14.75, 1.9), (15, 1.8), (15, .5)], 2.4, 0x8A3A3C, [3]); Side(r, [(13.4, 1.9), (13.4, 2.75), (14.2, 2.75), (14.5, 1.9)], 2.42, 0x2A3868); }
        void Load() { Body(r, [(0, 1), (0, 3.9), (12.2, 3.9), (12.2, 1)], 2.5, 0x565C84); for (int i = 1; i < 8; i++) Side(r, [(i * 1.5, 1.1), (i * 1.5, 3.8), (i * 1.5 + .06, 3.8), (i * 1.5 + .06, 1.1)], 2.51, 0x3E4468); Side(r, [(0, 2.2), (0, 2.7), (12.2, 2.7), (12.2, 2.2)], 2.52, 0xA04848); }
        Shade_(r, 15, 2.5); Side(r, [(0, .7), (0, 1), (14, 1), (14, .7)], 2.2, 0x15132A); if (r.Dir > 0) { Load(); Cab(); } else { Cab(); Load(); } foreach (var u in new[] { 1, 2.1, 11.6, 14 }) Wheel(r, u, 2.5, .5);
        for (double u = .3; u < 12; u += 2.9) { var (x, y) = P(r, u, 1.27, 1.05); Dot(x, y, 0xFF9A40, 1, Before); } for (int i = -2; i <= 2; i++) { var (x, y) = P(r, r.Dir > 0 ? 13 : 0, i * .45, r.Dir > 0 ? 3.28 : 3.95); Dot(x, y, r.Dir > 0 ? 0xFFC060 : Red, 1, Before); } Lamps(r, 15, 2.4, .9);
    }
    /// <summary>Light on the canopy before anything is there.</summary>
    void Herald(double z) { double k = Ease(95, 45, z) * (1 - Ease(24, 16, z)); if (k > 0) Put(On.Yard, () => Glow(205 + (95 - z) * 1.4, 126, 62, 20, 0xC89058, .55 * k, House | Front)); }
    IEnumerable<int> Pass(Action<Ride> draw, double metres, int dir, double length)
    {
        double lane = dir > 0 ? 0 : 4.4, z = dir > 0 ? 330 : 3; for (; dir > 0 ? z > -length - 12 : z < 330; z -= dir * metres / Beat) { double q = z; if (dir > 0 && z < 9) break; if (dir > 0) Herald(z); Put(On.Road, () => { if (q > (dir > 0 ? 9 : 6.3)) draw(new(q, lane, dir)); }); yield return 0; }
    }
    IEnumerable<int> Car() { int c = paints[Dice.Next(paints.Length)]; return Pass(r => CarAt(r, c), Roll(17, 24), 1, 4.3); }
    IEnumerable<int> Away() { int c = paints[Dice.Next(paints.Length)]; return Pass(r => CarAt(r, c), Roll(14, 20), -1, 4.3); }
    IEnumerable<int> Truck() => Pass(TruckAt, 16, Dice.Next(3) == 0 ? -1 : 1, 15);
    IEnumerable<int> Cyclist() => Pass(r =>
    {
        void L(double u0, double h0, double u1, double h1, int c, double thick = 1) { var (a, b) = (P(r, u0, 0, h0), P(r, u1, 0, h1)); int n = (int)Math.Max(1, Math.Round(thick * At(r.Z, 0, r.Lane, 0).s)); for (int i = 0; i < n; i++) Line(a.x + i, a.y, b.x + i, b.y, Lit_(c, r, .8), 1, Before); }
        void Ring(double u) { for (int i = 0; i < 14; i++) { double a = i * Math.PI / 7, b = a + Math.PI / 7; L(u + Math.Cos(a) * .34, .34 + Math.Sin(a) * .34, u + Math.Cos(b) * .34, .34 + Math.Sin(b) * .34, 0x8088B0); } } double turn = T * 6;
        Ring(.35); Ring(1.4); L(.35, .34, .6, .85, Red); L(.6, .8, 1.25, .85, Red); L(.8, .32, 1.25, .85, Red); L(.35, .34, .8, .32, Red); L(1.25, 1, 1.4, .34, Red);
        foreach (var e in new[] { Math.PI, 0 }) { double fx = .8 + Math.Cos(turn + e) * .17, fy = .32 + Math.Sin(-turn - e) * .17; L(.6, .95, .95, .68 + (fy - .32) * .5, 0x3A4070, 3); L(.95, .68 + (fy - .32) * .5, fx, fy, 0x3A4070, 3); }
        L(.6, .95, .95, 1.45, 0xB06848, 6); L(.95, 1.4, 1.25, 1.02, 0xB06848, 3); var (hx, hy, s) = At(r.Z, r.Dir * 1.05, r.Lane, 1.62); Oval(hx, hy, 2.6 * s + .4, 3 * s + .4, 0xE0C080, 1, Before); var (lx, ly, _) = At(r.Z, r.Dir * 1.5, r.Lane, .95); Glow(lx, ly, 14 * s + 2, 8 * s + 2, Warm, .8, Before); Dot(lx, ly, 0xFFF4D8, 1, Before);
    }, 6.5, 1, 1.7);
    IEnumerable<int> Fuel()
    {
        int c = paints[Dice.Next(paints.Length)]; const double stop = 26; for (double z = 300; z > stop + .2; z -= Math.Min(1.7, .06 + (z - stop) * .045)) { double q = z; Herald(z); Put(On.Road, () => CarAt(new(q, 0, 1), c)); yield return 0; }
        void Parked() => Put(On.Road, () => CarAt(new(stop, 0, 1), c, false)); void Hose() => Put(On.Road, () => { var (x, y) = P(new(stop, 0, 1), .5, -.9, .9); for (int i = 0; i <= 24; i++) { double k = i / 24.0; Dot(286 + (x - 286) * k, 190 + (y - 190) * k + Math.Sin(k * Math.PI) * 7, Ink, 1, Before); } });
        foreach (var i in Stand("side", Home, true, 1)) { Parked(); yield return i; } foreach (var i in Walk(Home, 284)) { Parked(); yield return i; } foreach (var i in Stand("hands", 284, true, 9)) { Parked(); Hose(); yield return i; } foreach (var i in Stand("front", 284, true, 2)) { Parked(); yield return i; } foreach (var i in Walk(284, Home)) { Parked(); yield return i; }
        double v = .1; for (double z = stop; z > 9; z -= v) { v = Math.Min(1.6, v + .035); double q = z; Put(On.Road, () => CarAt(new(q, 0, 1), c)); yield return 0; }
    }

    // ------------------------------------------------------------ people
    IEnumerable<int> Refill() { foreach (var i in Walk(Home, 410, "mug")) yield return i; foreach (var i in Inside(Roll(6, 12))) yield return i; foreach (var i in Walk(410, Home, "mug")) yield return i; foreach (var i in Stand("sip1", Home, true, .4)) yield return i; foreach (var i in Stand("sip2", Home, true, 2)) yield return i; }
    IEnumerable<int> Sweep()
    {
        foreach (var i in Walk(Home, 410, "mug")) yield return i; foreach (var i in Inside(4)) yield return i; double x = 410; foreach (int to in new[] { 386, 362, 334 }) { foreach (var i in Walk(x, to)) yield return i; x = to; for (int i = 0; i < 52; i++) { int f = i / 3 % 4; Man("broom" + f, x, true); if (f == 2) { double X = x; Put(On.Yard, () => { for (int k = 0; k < 7; k++) Add(X - 10 - Dice.Next(12), 208 - Dice.Next(6), 0xA08070, .45, Behind); }); } yield return 0; } }
        foreach (var i in Walk(x, 410)) yield return i; foreach (var i in Inside(3)) yield return i; foreach (var i in Walk(410, Home, "mug")) yield return i;
    }
    /// <summary>Somebody on the way from the mesas to the forecourt: k from 0, far away, to 1, here.</summary>
    static (double x, double y, double size) Path_(double k) { double s = .1 + .9 * k * k; return (18 + 290 * Math.Pow(k, 1.15), 216 - 6 * k * k, s); }
    IEnumerable<int> Lantern()
    {
        for (int i = 0; i < 620; i++) { double k = .46 * Math.Sin(Math.PI * i / 620); bool back = i > 310; var (x, y, s) = Path_(.12 + k); int f = i / 2 % 8; Put(On.Far, () => { Show("walk" + f, x, y, back, .55, Before & ~House, size: s); double lx = x + (back ? -7 : 7) * s, ly = y - 15 * s; Glow(lx, ly, 20 * s + 3, 14 * s + 2, 0xE09048, .8, Open_); Dot(lx, ly, 0xFFE8B0, 1, Open_); }); yield return 0; }
    }

    // ------------------------------------------------------------ weather
    IEnumerable<int> DustFront()
    {
        const int n = 62 * Beat; for (int i = 0; i < n; i++)
        {
            double t = i / (double)Beat, k = Ease(0, 16, t) * (1 - Ease(48, 62, t)), lull = Ease(26, 30, t) * (1 - Ease(38, 42, t)), much = k * (1 - .6 * lull); yard = 1 - Ease(12, 13, t) * (1 - Ease(52, 53, t)); double reach = Ease(0, 16, t) * 620;
            Put(On.Far, () => { for (int y = 84; y < 219; y++) for (int x = 0; x < W; x++) { int at = y * W + x; if ((Of[at] & (Sky | Mesa | Flat)) == 0) continue; double d = much * Math.Clamp((reach - x + 26 * Noise(y * .07, 3)) / 70, 0, 1) * Ease(84, 150 + 24 * Noise(x * .02 + t * .3, 8), y) * (.62 + .38 * Noise(x * .035 - t * 1.6, y * .06)); if (d > .02) Px[at] = Mix(Px[at], y > 186 ? 0x8A5046 : Dust, Steps(d, x, y, 7)); } });
            Put(On.Air, () => { for (int j = 0; j < 130 * much; j++) { double h = Hash(j, 5), x = (h * W + t * (110 + 130 * Hash(j, 6))) % W, y = 130 + Hash(j, 7) * 138; Box(x, y, 2 + (int)(h * 3), 1, 0xC08868, .35); } });
            if (lull > 0) Put(On.Verge, () => { foreach (double from in new[] { 130.0, 205 }) foreach (int e in new[] { -3, 3 }) for (int j = 0; j < 90; j++) { double q = j / 89.0; if (j % 3 == 2) continue; Dot(from + (279 - from) * q + e * (1.1 - .5 * q), 228 - 11 * q - Math.Sin(q * 3.1) * 2, 0x14102A, .8 * lull, Ground); } });      // two sets of tracks that end as one, beneath the dark pump
            yield return 0;
        }
        yard = 1;
    }
    IEnumerable<int> Rain()
    {
        const int n = 55 * Beat; for (int i = 0; i < n; i++)
        {
            int q = i; double t = i / (double)Beat, k = Ease(0, 9, t) * (1 - Ease(45, 55, t)); shade = k; Put(On.Air, () =>
            {
                for (int j = 0; j < 260 * k; j++) { double v = 9 + 5 * Hash(j, 1), x = (Hash(j, 2) * 520 + q * -1.6 % 520 + 520) % 520, y = (Hash(j, 3) * 290 + q * v) % 290 - 10; Line(x, y, x - 1.4, y + 6, 0x8FA4DC, .26); }
                for (int j = 0; j < 60 * k; j++) { int s = q / 4 * 131 + j, a = q % 4; double x = Hash(s, 4) * W, y = 212 + Hash(s, 5) * 56; if (y < 219 && x is > 190 and < 400) continue; Dot(x - a, y, 0xA8B4E0, .5 - a * .1, Ground); Dot(x + a, y, 0xA8B4E0, .5 - a * .1, Ground); }
                for (int x = 186; x < 352; x += 7) { double y = 131 + (x - 186) * .13 + (Hash(x, 1) * 80 + q * 7) % 80; Line(x, y, x, y + 2, 0xB8C4F0, .5 * k); }      // what runs off the canopy
                for (int y = 219; y < 262; y++) for (int x = 200; x < 300; x++) if (Hash(y, q / 3) > .45) Add(x + 3 * Math.Sin(y * .9 + q * .4), y, 0xB07038, .2 * k * yard * Steps(1 - Math.Abs(x - 250) / 50.0, x, y), Ground);
            }); yield return 0;
        }
        shade = 0;
    }
    IEnumerable<int> Storm()
    {
        const int n = 46 * Beat; int flash = 0, seed = 0; double bx = 90; for (int i = 0; i < n; i++)
        {
            double t = i / (double)Beat, k = Ease(0, 8, t) * (1 - Ease(38, 46, t)); if (flash > 0) flash--; else if (k > .7 && Dice.NextDouble() < .035) { flash = 5; seed = Dice.Next(9999); bx = Roll(25, 185); } int f = flash, s = seed; double b = bx;
            Put(On.Far, () =>
            {
                double l = f is 5 or 4 or 2 ? 1 : f > 0 ? .35 : 0; for (int y = 112; y < 160; y++) for (int x = 0; x < 260; x++) { if (Of[y * W + x] != Sky) continue; double top = 124 - 15 * Noise(x * .045 + t * .02, 4) - 6 * Noise(x * .16 + t * .04, 7) + Math.Abs(x - 95) * .09, d = k * Ease(top, top + 5, y) * (1 - Ease(143, 154, y)) * (1 - Ease(170, 250, x)); double lump = Noise(x * .07 + t * .03, y * .16); if (d <= .03) continue; double near = l * Math.Max(0, 1 - Math.Abs(x - b) / 75); Dot(x, y, Mix(Mix(0x1C1E48, 0x3A3768, Steps(lump, x, y, 3)), 0xB0B4F0, near * (.45 + .5 * lump)), Steps(d, x, y, 6)); }
                for (int x = 5; x < 210; x += 3) if (Hash(x, 9) > .4) Line(x, 152, x - 4, 176, 0x5A5A98, .28 * k, Sky);
                if (l > .5) { double x = b, y = 144; for (int j = 0; j < 9; j++) { double nx = x + (Hash(s, j) - .5) * 9, ny = y + 4; Line(x, y, nx, ny, 0xF0ECFF, 1, Sky); if (j == 4) Line(nx, ny, nx + (Hash(s, 50) - .5) * 24, ny + 9, 0xB8B4F0, .8, Sky); (x, y) = (nx, ny); } Glow(b, 160, 70, 34, 0x6068B8, .5, Sky | Mesa | Flat); }
            }); yield return 0;
        }
    }
    IEnumerable<int> PowerCut()
    {
        foreach (var _ in Wait(1.2)) { yard = cabin = Dice.NextDouble() > .5 ? 1 : .2; yield return 0; } yard = cabin = 0;
        for (int i = 0; i < 24 * Beat; i++) { boost = Math.Min(1, i / 40.0); Man(i < 30 ? "side" : "gaze", Home, true); yield return 0; }
        for (int i = 0; i < 16; i++) { yard = Dice.NextDouble() > .5 ? .8 : .1; boost = 1 - i / 15.0; Man("side", Home, true); yield return 0; } yard = 1; foreach (var _ in Wait(1.4)) { cabin = Dice.NextDouble() > .4 ? .9 : .1; yield return 0; } cabin = 1; boost = 0;
    }

    // ------------------------------------------------------------ rare
    IEnumerable<int> Meteor()
    {
        const double x = 70, y = 14; for (int i = 0; i < 64; i++)
        {
            int q = i; Put(On.Sky, () =>
            {
                void Head(double X, double Y, double dx, double dy, double k, double big) { double l = Math.Sqrt(dx * dx + dy * dy); for (int j = 0; j < 46 * big; j++) for (int w = -1; w <= 1; w++) Add(X - dx / l * j, Y - dy / l * j + w, j < 12 ? 0xFFE0A0 : 0xD07858, k * (1 - j / (46 * big)) * (w == 0 ? 1 : .45), Sky); Glow(X, Y, 11 * big, 9 * big, 0xFFC880, k, Sky); Oval(X, Y, 2 * big, 1.6 * big, 0xFFFFFF, k, Sky); }
                if (q < 26) Head(x + q * 6, y + q * 2, 6, 2, Math.Min(1, q / 5.0), 1); else { double k = q - 26, f = 1 - k / 38; if (k < 7) { Glow(226, 66, 60 - k * 4, 44 - k * 3, 0xFFE0B0, .9 - k * .12, Sky | House | Mesa); Glow(226, 210, 150, 26, 0xA07048, .5 - k * .07, Ground | Flat); } foreach (var (dx, dy) in new[] { (5.2, .6), (4.6, 1.9), (3.6, 3) }) Head(226 + dx * k, 66 + dy * k, dx, dy, f, .7); }
            }); if (i > 20) Man("gaze", Home, true); yield return 0;
        }
    }
    const int Hole = 0xFE01FD; readonly int[] before = new int[W * 190];
    /// <summary>No lamps, no driver. Through its windows one sees the sky, as it was half a second ago.</summary>
    IEnumerable<int> Coach()
    {
        foreach (var _ in Pass(r =>
        {
            Shade_(r, 11, 2.5); foreach (var u in new[] { 2, 8.8 }) Wheel(r, u, 2.3, .5); Body(r, [(0, .5), (0, 3), (.3, 3.2), (10.7, 3.2), (11, 2.9), (11, .5)], 2.5, 0x252848); for (int i = 0; i < 6; i++) Side(r, [(.7 + i * 1.65, 1.5), (.7 + i * 1.65, 2.75), (2.1 + i * 1.65, 2.75), (2.1 + i * 1.65, 1.5)], 2.52, Hole); if (r.Dir > 0) Poly([P(r, 11.02, -1.1, 1.4), P(r, 11.02, 1.1, 1.4), P(r, 11.02, 1.1, 2.75), P(r, 11.02, -1.1, 2.75)], Hole, 1, Before); foreach (var u in new[] { 2, 8.8 }) Wheel(r, u, 2.52, .5); Side(r, [(0, 1.1), (0, 1.18), (11, 1.18), (11, 1.1)], 2.52, 0x5A6098);
            for (int i = 0; i < Px.Length; i++) if (Px[i] == Hole) { int x = i % W, y = i / W; int c = before[Math.Clamp(y - 150, 0, 100) * W + (x + 140 + (int)((T - .5) * 2)) % W]; Px[i] = Dim(c, 1.5); }
        }, 9, 1, 11))
        { if (Now % 3 == 0) Array.Copy(Lit, before, before.Length); Cat(T % 1 < .5 ? "catback" : "catup", Spot); yield return 0; }
    }
    IEnumerable<int> Train()
    {
        const int cars = 17; for (double x = -6; x < 360 + cars * 9; x += 1.5) { double X = x; Put(On.Far, () => { for (int i = 0; i < cars; i++) { double a = X - i * 9; Box(a - 8, 189, 8, 3, i == 0 ? 0x2A2030 : 0x1A1738, 1, Sky | Mesa | Flat); if (i is > 0 and < 7) for (int w = 1; w < 8; w += 2) Dot(a - 8 + w, 190, Warm, 1, Sky | Mesa | Flat); Dot(a, 191, Ink, 1, Mesa | Flat); } Glow(X + 7, 190, 12, 4, Warm, .8, Sky | Mesa | Flat); Dot(X, 190, 0xFFF4D0, 1, Mesa | Flat); for (int j = 0; j < 20; j++) Add(X - j * 2.5, 187 - j * .25 - Hash(j, (int)X / 4) * 3, 0x7A6890, .5 * (1 - j / 20.0), Sky | Mesa); }); yield return 0; }
    }
    IEnumerable<int> Airship()
    {
        for (double x = -50; x < W + 50; x += .8) { double X = x, y = 58 + 3 * Math.Sin(x * .03); Put(On.Sky, () => { Poly([(X - 34, y), (X - 44, y - 10), (X - 37, y - 10), (X - 26, y - 4)], 0x7A3040, 1, Sky); Poly([(X - 34, y), (X - 44, y + 10), (X - 37, y + 10), (X - 26, y + 4)], 0x602838, 1, Sky); Oval(X, y, 38, 11, 0x4A4E84, 1, Sky); Oval(X + 1, y - 2, 35, 7.5, 0x666CA8, 1, Sky); Oval(X + 3, y - 5, 26, 3, 0x8C92C8, 1, Sky); Box(X - 30, y + 1, 62, 2, 0xA04050, 1, Sky); Box(X - 9, y + 11, 20, 4, 0x2A2440, 1, Sky); for (int i = 0; i < 6; i++) Box(X - 7 + i * 3, y + 12, 2, 2, Warm, 1, Sky); Glow(X + 1, y + 15, 20, 7, 0xC08850, .5, Sky); if (T % 2 < .4) { Dot(X + 38, y, 0xFFFFFF, 1, Sky); Dot(X - 44, y - 10, Red, 1, Sky); } }); yield return 0; }
    }

    // ------------------------------------------------------------ legends
    static readonly (double x, double y)[] river = [(96, 136), (118, 124), (155, 104), (195, 84), (250, 62), (305, 36), (345, 20), (400, -4)];
    static (double x, double y) River(double k) { double a = Math.Clamp(k, 0, .9999) * (river.Length - 1); int i = (int)a; a -= i; return (river[i].x + (river[i + 1].x - river[i].x) * a, river[i].y + (river[i + 1].y - river[i].y) * a); }
    IEnumerable<int> RoadOverhead()
    {
        const int n = 50 * Beat; for (int i = 0; i < n; i++)
        {
            double t = i / (double)Beat, k = Ease(0, 8, t) * (1 - Ease(42, 50, t)); Put(On.Sky, () =>
            {
                for (int j = 0; j < 700; j++) { double q = j / 700.0, wide = 2 + 11 * q; var (x, y) = River(q); for (int e = -1; e <= 1; e += 2) Add(x + e * wide * .4, y + e * wide, 0x8FA8E8, (j % 3 == 0 ? .5 : .28) * k * Math.Min(1, q * 5), Sky); if ((q * 22 + t * .2) % 1 < .5) Dot(x, y, 0xFFE0A8, .75 * k * Math.Min(1, q * 5), Sky); for (double w = -wide + 1; w < wide; w += .8) Dot(x + w * .4, y + w, 0x0C1136, .2 * k, Sky); }
                for (int c = 0; c < 5; c++) { double q = 1.15 - (t - 7 - c * 6.5) / 11; if (q is < 0 or > 1) continue; var (x, y) = River(q); double s = .5 + 2 * q, off = 5 * q; for (int e = -1; e <= 1; e += 2) { Glow(x + e * s * 1.4, y + off + e * s, 5 * s, 3.4 * s, Warm, .9 * k, Sky); Oval(x + e * s * 1.4, y + off + e * s, s * .8, s * .7, 0xFFF6E0, k, Sky); } for (int j = 2; j < 16; j++) { var (a, b) = River(q + j * .008); Add(a, b + off, Red, .6 * k * (1 - j / 16.0), Sky); } }
            }); if (i > 5 * Beat && i < 45 * Beat && !Busy_) Man("gaze", Home, true); yield return 0;
        }
    }
    /// <summary>He is at something else, and is left to it.</summary>
    bool Busy_ => man || Events.Any(e => e.Needs.Contains("man") && Running.Contains(e.Name));
    IEnumerable<int> Whale()
    {
        for (double at = -80; at < W + 110; at += .9)
        {
            double X = at, t = T, y0 = 78 + 10 * Math.Sin(at * .018) - at * .04; Put(On.Sky, () =>
            {
                // along the body, from the nose: how far its back and its belly are from the middle
                for (int u = 0; u < 118; u++) { double k = u / 118.0, sway = Math.Sin(t * 1.5 - k * 3.2) * 10 * k * k, x = X - u, c = y0 + sway - 6 * k, up = 15 * Math.Pow(Math.Sin(Math.PI * Math.Min(1, Math.Pow(k, .6) * .98 + .02)), .8) + 1, low = up * (k < .5 ? 1.25 : 1); for (double y = c - up; y <= c + low; y++) { double d = (y - c) / (y < c ? up : low), edge = Math.Abs(d); int X_ = (int)x, Y_ = (int)y; Dot(X_, Y_, d > .35 && k < .55 && (Y_ + u / 12) % 3 == 0 ? 0x8FB0F0 : d > .35 ? 0x4868B8 : 0x22337C, .3 + .5 * Steps(edge, X_, Y_), Sky); if (Hash(u, (int)((y - c) * 1.01 + 90)) > .965) Dot(X_, Y_, 0xE8F0FF, .6 + .4 * Math.Sin(t * 3 + u), Sky); } Add(x, c - up, 0xA8C4FF, .6, Sky); Add(x, c + low, 0x6080D0, .5, Sky); }
                double tail = Math.Sin(t * 1.5 - 3.2) * 10, tx = X - 116, ty = y0 + tail - 6, f = Math.Sin(t * 1.5 - 3.9) * 7; Poly([(tx + 3, ty), (tx - 9, ty - 9 + f), (tx - 23, ty - 11 + f), (tx - 13, ty), (tx - 21, ty + 8 + f), (tx - 8, ty + 6 + f)], 0x6C8CE0, .8, Sky);
                double fin = Math.Sin(t * 1.1) * 7; Poly([(X - 32, y0 + 10), (X - 46, y0 + 12), (X - 62, y0 + 29 + fin), (X - 53, y0 + 27 + fin)], 0x5878CC, .9, Sky); Box(X - 17, y0 + 3, 2, 2, 0xFFE8B8, 1, Sky); for (int j = 0; j < 26; j++) { double k = (t * .25 + j / 26.0) % 1; Add(X - 130 - 50 * k + 6 * Math.Sin(j), y0 + 20 * (Hash(j, 2) - .5) + tail, Pale, .7 * (1 - k), Sky); }
            }); if (at is > 60 and < 380 && !Busy_) Man("gaze", Home, true); yield return 0;
        }
    }
    IEnumerable<int> MesaEye()
    {
        const int n = 20 * Beat; for (int i = 0; i < n; i++)
        {
            double t = i / (double)Beat, open = Ease(1, 4, t) * (1 - Ease(16, 18.5, t)) * (t is > 8 and < 8.35 or > 8.7 and < 9 ? .1 : 1), look = 5 * Math.Sin(Math.Max(0, t - 5) * .7); Put(On.Far, () => { const double x = 43, y = 176; double h = 7 * open; if (h < .4) { if (t is > .5 and < 19.3) Line(x - 14, y, x + 14, y, 0x0C0E2C, 1, Mesa); return; } for (int a = -15; a <= 15; a++) { double e = h * (1 - a * a / 225.0); for (double b = -e; b <= e; b++) { double r = Math.Sqrt((a - look) * (a - look) + b * b); Dot(x + a, y + b, r < 1.8 || Math.Abs(a - look) < 1 && Math.Abs(b) < 4.6 ? 0x14060C : r < 3.4 ? 0xFFE090 : r < 5.4 ? 0xE08838 : 0x6A2C40, 1, Mesa); } Dot(x + a, y - e - 1, 0x0A0B24, 1, Mesa); Dot(x + a, y + e + 1, 0x0A0B24, 1, Mesa); } Glow(x, y, 30, 15, 0xA05028, .5 * open, Mesa | Sky); }); yield return 0;
        }
    }

    // ------------------------------------------------------------ the secret
    IEnumerable<int> Visitor()
    {
        void Ship(double x, double y, double k) => Put(On.Sky, () => { Glow(x, y, 26, 18, 0x90C8FF, .8 * k, Sky | Mesa); Oval(x, y, 5, 2, 0xE8F8FF, k, Sky); Oval(x, y - 2, 2.4, 1.8, 0xB8E0FF, k, Sky); for (int j = -4; j <= 4; j += 4) Dot(x + j, y + 2, (int)(T * 6 + j) % 2 == 0 ? Red : 0x80FFC8, k, Sky); }); void Beyond() => Put(On.Far, () => Glow(96, 180, 34, 24, 0x70A8E8, .55 + .12 * Math.Sin(T * 3), Sky));
        for (int i = 0; i < 90; i++) { double k = i / 89.0; Ship(330 - 234 * Ease(0, 1, k), 20 + 158 * k * k, 1); if (i > 20) Man("gaze", Home, true); yield return 0; } foreach (var _ in Wait(4)) { Beyond(); yield return 0; }
        // on foot, slowly, as from very far
        for (double k = 0; k < 1;) { var (x, y, s) = Path_(k); k += .0012 + .0035 * s; int f = (int)(x / 3.75 / Math.Max(.25, s)) % 8; Put(s < .8 ? On.Far : On.Yard, () => Show("suit" + f, x, y, false, .75 + .3 * yard * k, s < .8 ? Before & ~House : Behind, size: s)); Beyond(); if (k > .5) Cat("catup", Spot + 46 * Ease(.75, .95, k)); yield return 0; }
        const double cx = Spot + 46; void Guest(string pose, double x = 308, bool left = false) { Beyond(); Put(On.Yard, () => Show(pose, x, 210, left)); } foreach (var i in Stand("side", Home, true, 2.5)) { Guest("suit"); Cat("catup", cx); yield return i; }
        for (double x = Home; x > 325; x -= 2.5) { Man("mug" + (int)(x / 3.75) % 8, x, true); Guest("suit"); Cat("catsit", cx); yield return 0; } foreach (var i in Stand("side", 325, true, 1)) { Guest("suit"); Cat("catsit", cx); yield return i; } mugless = true;
        foreach (var i in Stand("hands", 325, true, 4)) { Guest("suitmug"); Put(On.Yard, () => Add(317, 184 - T * 5 % 7, 0xC8C4E0, .6, Behind)); Cat("catsit", cx); yield return i; } foreach (var i in Stand("gazebare", 325, true, 6)) { Guest("suitmug"); Cat("catback", cx); yield return i; } foreach (var i in Walk(325, Home)) { Guest("suitmug"); Cat("catsit", cx); yield return i; }
        for (double k = 1; k > 0;) { var (x, y, s) = Path_(k); k -= .0012 + .0042 * s; int f = (int)(x / 3.75 / Math.Max(.25, s)) % 8; Put(s < .8 ? On.Far : On.Yard, () => Show("suit" + f, x, y, true, .75 + .3 * yard * k, s < .8 ? Before & ~House : Behind, size: s)); Beyond(); Cat(k > .8 ? "catsit" : "catback", cx); if (k > .1) Man("hands", Home, true); yield return 0; }
        for (int i = 0; i < 70; i++) { double k = i / 69.0; Ship(96 + 300 * k * k, 178 - 190 * Math.Pow(k, 1.4), 1); Cat("catback", cx); Man("gazebare", Home, true); yield return 0; } foreach (var i in Pad(cx, Spot)) yield return i;
        foreach (var i in Walk(Home, 410)) yield return i; mugless = false; foreach (var i in Inside(6)) yield return i; foreach (var i in Walk(410, Home, "mug")) yield return i;
    }
}
