"""Cuts what W1, The Last Petrol Station, needs out of its design sheets: python -I w1.py <PN06 folder> <walls folder>
plate: the scene without its figures. dark: the same with the lights off. mask: what each pixel belongs to. sprites: every figure."""
import sys, math
from PIL import Image, ImageDraw
src, out = sys.argv[1], sys.argv[2]
W, H = 480, 270
scene = Image.open(f"{src}/scene.png").convert("RGB"); plate = scene.copy(); q = plate.load()
# ---- the figures go: each row goes on with what stands beside them
for y in range(196, 212):
    for x in range(315, 331): q[x, y] = q[302 + (x - 315) % 13, y]
for y in range(162, 212):
    for x in range(330, 350): q[x, y] = q[329 - (x - 330) % 26, y]
# ---- mask
SKY, MESA, FLAT, GROUND, HOUSE, FRONT, WEED = 0, 1, 2, 3, 4, 5, 6
lum = lambda c: (c[0]*3 + c[1]*6 + c[2]) / 10
m = Image.new("L", (W, H), GROUND); d = ImageDraw.Draw(m); k = m.load()
d.rectangle([0, 0, W, 192], fill=SKY)
for x in range(W):
    y = 192
    while y > 160 and q[x, y][0] < q[x, y][2] * .82: k[x, y] = MESA; y -= 1
for y in range(193, 219):
    for x in range(0, 350):
        r, g, b = q[x, y]
        if lum((r, g, b)) > 62 and b > r * .98: k[x, y] = FLAT
d.polygon([(181, 119), (273, 109), (350, 117), (479, 132), (479, 217), (350, 217), (350, 152), (181, 130)], fill=HOUSE)
d.rectangle([402, 107, 439, 126], fill=HOUSE); d.rectangle([381, 118, 402, 126], fill=HOUSE); d.rectangle([461, 120, 469, 134], fill=HOUSE)
for y in range(64, 128):
    for x in range(430, 462):
        if k[x, y] == SKY and lum(q[x, y]) < 20: k[x, y] = HOUSE
d.rectangle([240, 139, 247, 209], fill=FRONT); d.rectangle([292, 128, 301, 210], fill=FRONT)
for a in (251, 275):
    d.rectangle([a, 172, a + 15, 209], fill=FRONT)
    for y in range(185, 210):
        for x in range(a + 15, a + 19):
            if lum(q[x, y]) < 45 and k[x, y] != FRONT: k[x, y] = FRONT
for y in range(206, H):
    for x in range(0, 115):
        if lum(q[x, y]) < 15: k[x, y] = WEED
m.save(f"{out}/W1.mask.png", optimize=True)
# ---- lights off: what the lamps warm turns to the blue of the night
dark = plate.copy(); z = dark.load()
for y in range(H):
    for x in range(W):
        r, g, b = q[x, y]; c = k[x, y]
        if c in (HOUSE, FRONT) or (c == GROUND and y > 205):
            l = lum((r, g, b)); red = min(1, max(0, r - g * 1.9) / 90); t = l * (.6 - .3 * min(1, l / 200))
            f = 1 if c == FRONT else min(1, max(0, (r / max(b, 1) - .62) / .35))
            n = (t * .66 + 34 * red, t * .68 + 3, t * 1.2 + 15 - 8 * red)
            z[x, y] = tuple(int(max(0, min(255, o + (e - o) * f))) for o, e in zip((r, g, b), n))
plate.save(f"{out}/W1.plate.png", optimize=True); dark.save(f"{out}/W1.dark.png", optimize=True)
# ---- sprites
bank = []
def put(name, i): bank.append((name, i))
def actor(name):
    i = Image.open(f"{src}/views/actor-{name}.png").convert("RGB"); g = i.getpixel((3, 3)); p = i.load()
    near = lambda c: sum(abs(a - b) for a, b in zip(c, g)) < 46
    # smoke is left out: it is drawn as it rises
    on = [(x, y) for y in range(i.height) for x in range(i.width) if not near(p[x, y]) and not (abs(p[x, y][0] - p[x, y][1]) < 40 and p[x, y][2] > p[x, y][0] + 6 and p[x, y][0] > 95)]
    x0, y0, x1, y1 = min(x for x, _ in on), min(y for _, y in on), max(x for x, _ in on) + 1, max(y for _, y in on) + 1
    s = (y1 - y0) / 38; w = round((x1 - x0) / s); o = Image.new("RGBA", (w, 38)); on = set(on)
    for Y in range(38):
        for X in range(w):
            cell = [(x, y) for y in range(int(y0 + (Y + .25) * s), int(y0 + (Y + .8) * s) + 1) for x in range(int(x0 + (X + .25) * s), int(x0 + (X + .8) * s) + 1)]
            hit = [p[c] for c in cell if c in on]
            if len(hit) * 2 > len(cell): hit.sort(key=lum); o.putpixel((X, Y), hit[len(hit) // 2] + (255,))
    return o
def night(i):
    """The light of the forecourt on a figure: as dark as the one painted in the scene, warmer on the side of the lamps."""
    i = i.copy(); p = i.load()
    for y in range(i.height):
        for x in range(i.width):
            r, g, b, a = p[x, y]
            if a: p[x, y] = (int(r * .78), int(g * .66), int(b * .76), a) if r > b * 1.15 else (int(r * .55), int(g * .55), int(b * .78), a)
    return i
def edge(i):
    """A dark line around it, as the scene has it."""
    o = Image.new("RGBA", (i.width + 2, i.height + 1)); o.paste(i, (1, 1)); s = i.load(); p = o.load()
    for y in range(o.height):
        for x in range(o.width):
            if p[x, y][3] == 0 and any(0 <= x - 1 + a < i.width and 0 <= y - 1 + b < i.height and s[x - 1 + a, y - 1 + b][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))): p[x, y] = (12, 10, 34, 255)
    return o
front, side, back = actor("front"), actor("left"), actor("back")      # the sheet calls the one that looks to the right "left"
print("actor sizes", front.size, side.size, back.size)
CUP = [(x, y) for y in range(12, 22) for x in range(side.width) if (c := side.getpixel((x, y)))[3] and c[0] > 185 and c[1] > 150]
def bare(i):
    i = i.copy()
    for y in range(12, 22):
        for x in range(i.width):
            r, g, b, a = i.getpixel((x, y))
            if a and r > 185 and g > 150: i.putpixel((x, y), (0, 0, 0, 0))
    return i
CLOTH, SHADE, BOOT, BOOT2 = (70, 68, 118, 255), (48, 46, 92, 255), (168, 92, 58, 255), (112, 62, 52, 255)
def leg(d, hip, knee, foot, c, boot, toe):
    def limb(a, b, w):
        n = max(abs(a[0] - b[0]), abs(a[1] - b[1]), 1) * 2
        for j in range(int(n) + 1):
            x, y = a[0] + (b[0] - a[0]) * j / n, a[1] + (b[1] - a[1]) * j / n; d.rectangle([round(x - w / 2), round(y), round(x - w / 2) + w - 1, round(y)], fill=c)
    limb(hip, knee, 5); limb(knee, foot, 4); x, y = round(foot[0]), round(foot[1]); d.rectangle([x - 2, y, x + 3, y + 1], fill=boot)
    if toe: d.rectangle([x + 2, y - 1, x + 4, y], fill=boot); d.point((x - 2, y + 1), fill=(0, 0, 0, 0))
def stride(f, top):
    """One of eight steps, to the right. The upper half bobs; each foot is flat on the ground for half of it."""
    i = Image.new("RGBA", (30, 40)); d = ImageDraw.Draw(i); a = f / 8 * 2 * math.pi; up = 1 if f % 4 in (1, 2) else 0; hx, hy = 13, 24 - up
    def pose(p):
        p %= 2 * math.pi
        if p < math.pi: x = 7.5 * math.cos(p); return (hx + x * .55 + 1, 30), (hx + x, 36), p < .5      # on the ground, going back
        x = 7.5 * math.cos(p); lift = 3.6 * math.sin(p - math.pi); return (hx + x * .5 + 2.6, 29.5 - lift * .5), (hx + x - .6, 36 - lift), p > 5.3
    k_, f_, t = pose(a + math.pi); leg(d, (hx, hy), k_, f_, SHADE, BOOT2, t); k_, f_, t = pose(a); leg(d, (hx, hy), k_, f_, CLOTH, BOOT, t)
    u = top.crop((0, 0, top.width, 25)); i.alpha_composite(u, (hx - 6, 0 if up else 1)); return i
def finish(name, i): put(name, edge(night(i)))
empty = bare(side)
for f in range(8): finish(f"mug{f}", stride(f, side)); finish(f"walk{f}", stride(f, empty))
def still(top): i = Image.new("RGBA", (30, 40)); i.alpha_composite(top, (7, 1)); return i
finish("side", still(side)); finish("hands", still(empty)); finish("front", front); finish("back", back)
def lift(i, n):
    """The cup goes up to the mouth: n rows."""
    o = bare(i); [o.putpixel((max(0, x - min(n, 2)), y - n), side.getpixel((x, y))) for x, y in CUP]; return o
finish("sip1", still(lift(side, 3))); finish("sip2", still(lift(side, 6)))
def gaze(i):
    """Looks up: the head leans back by a pixel, the peak points at the sky."""
    o = i.copy(); head = i.crop((0, 0, i.width, 10)); o.paste((0, 0, 0, 0), (0, 0, i.width, 10)); w = i.width
    for y in range(10):
        for x in range(w):
            c = head.getpixel((x, y))
            if c[3]:
                n = (x - 1 - (1 if y < 5 else 0), y - (2 if x > 7 else 1 if x > 4 else 0))
                if 0 <= n[0] and n[1] >= 0: o.putpixel(n, c)
                elif n[1] < 0 <= n[0]: o.putpixel((n[0], 0), c)
    for x in range(2, 8):
        if o.getpixel((x, 9))[3] == 0: o.putpixel((x, 9), i.getpixel((min(x + 1, w - 1), 9)))
    return o
finish("gaze", still(gaze(side))); finish("gazebare", still(gaze(empty)))
def broom(n):
    i = still(empty); d = ImageDraw.Draw(i); x = [21, 23, 25, 23][n]; d.line([(15, 15), (x, 35)], fill=(178, 120, 70, 255)); d.rectangle([x - 2, 35, x + 3, 38], fill=(214, 168, 84, 255)); d.rectangle([15, 16, 17, 18], fill=(222, 140, 104, 255)); d.rectangle([16, 22, 18, 24], fill=(222, 140, 104, 255)); return i
for n in range(4): finish(f"broom{n}", broom(n))
# the one from further away: white cloth, a round helmet, no peak
def suit(i):
    i = i.copy(); p = i.load()
    for y in range(i.height):
        for x in range(i.width):
            r, g, b, a = p[x, y]
            if not a: continue
            if y < 12: p[x, y] = (0, 0, 0, 0)
            else: l = lum((r, g, b)); v = min(255, 120 + l * 1.5) if b > r else min(255, 90 + l * .9); p[x, y] = (int(v), int(v), int(min(255, v * 1.08)), 255)
    d = ImageDraw.Draw(i); d.ellipse([6, 0, 18, 12], fill=(226, 228, 240, 255)); d.rectangle([12, 3, 18, 8], fill=(36, 44, 92, 255)); d.point([(17, 4), (16, 4)], fill=(255, 208, 138, 255)); d.rectangle([4, 13, 7, 22], fill=(168, 172, 196, 255)); return i
for f in range(8): finish(f"suit{f}", suit(stride(f, empty)))
finish("suit", suit(still(empty))); finish("suitmug", suit(still(empty)))
i = bank[-1][1]; d = ImageDraw.Draw(i); d.rectangle([18, 17, 21, 20], fill=(232, 206, 150, 255)); d.point((22, 18), fill=(232, 206, 150, 255))
# animals: '#' body, '+' a lit edge, 'o' eye, '-' paler
INK = {"#": (13, 11, 32, 255), "+": (74, 48, 62, 255), "o": (255, 208, 138, 255), "-": (128, 92, 98, 255), "*": (206, 170, 150, 255), "%": (92, 60, 66, 255)}
def art(name, text, ink=INK):
    rows = text.strip("\n").split("\n"); w = max(map(len, rows)); i = Image.new("RGBA", (w, len(rows)))
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c in ink: i.putpixel((x, y), ink[c])
    put(name, i)
art("catsit", """
.......#..#
.......####
.......####
.......#o##
.......####
#.....####.
#....#####.
#....#####.
#...######.
.#..######.
.#########.
..########.
""")
art("catsit2", """
.......#..#
.......####
.......####
.......#o##
.......####
......####.
.#...#####.
#....#####.
#...######.
#...######.
.#########.
..########.
""")
art("catback", """
.......#..#
.......####
.......####
.......####
.......####
#.....####.
#....#####.
#....#####.
#...######.
.#..######.
.#########.
..########.
""")
art("catup", """
......#....
.....##.##.
.......####
.......###o
.......####
#.....####.
#....#####.
#....#####.
#...######.
.#..######.
.#########.
..########.
""")
art("catwash1", """
...........
.......#..#
.......####
.......####
.......####
#.....####-
#....####.#
#....#####.
#...######.
.#..######.
.#########.
..########.
""")
art("catwash2", """
.......#..#
.......####
.......###-
.......####
.......###.
#.....####.
#....#####.
#....#####.
#...######.
.#..######.
.#########.
..########.
""")
for n, legs in enumerate(["..#..#.....#..#.\n.#....#...#....#", "...#.#.....#.#..\n...#..#....#..#.", "....##......##..\n....##......##..", "...#.#.....#.#..\n..#..#....#..#.."]):
    art(f"catwalk{n}", f"""
#............#.#
#............###
.#..........##o#
..#############.
...###########..
...##########...
{legs}
""")
art("catnap1", "....#####.#.#\n..###########\n.############\n############.\n.##########..")
art("catnap2", "..........#.#\n...##########\n.############\n############.\n.##########..")
art("catpounce", "............#.#.\n...........####.\n.#########.#o#..\n#..###########..\n....#########.#.\n..###..####...##")
for n, legs in enumerate(["...#.#......#.#....\n..#...#....#...#...", "....##.......##....\n....#.#......#.#...", "...#.#......##.....\n...#..#.....#.#....", "....#.#.....#.#....\n...#...#...#...#..."]):
    art(f"fox{n}", f"""
..............#.#..
..............%###.
.............%%#o##
-#%..%%%%%%%%%##...
.##%%%%%%%%%##.....
..#.##%%%%%##......
...#########.......
{legs}
""")
art("foxstop", """
..............#.#..
..............%###.
.............%#o#o.
.....%%%%%%%%%###..
-#%%%%%%%%%##......
.##.##%%%%%##......
....########.......
....#.#.....##.....
....#.#.....##.....
""")
art("hare0", "......#.#.\n......#.#.\n......###.\n......#o#.\n..%####...\n.#######..\n-######.#.\n..##...#..")
art("hare1", "......##..\n.....##...\n......###.\n.######o#.\n-######...\n##.....##.\n#........#")
art("owl", ".#...#.\n.#####.\n.#o#o#.\n.#####.\n#%%%%%#\n#%%%%%#\n##%%%##\n.#####.\n..#.#..")
art("owlaway", ".#...#.\n.#####.\n.#####.\n.#####.\n#######\n#######\n#######\n.#####.\n..#.#..")
art("owlfly0", "##.........##\n####.....####\n..#########..\n....#####....\n.....###.....")
art("owlfly1", ".....###.....\n...#######...\n.###########.\n###..###..###\n#.....#.....#")
art("coyote0", "..#....\n..##...\n.###...\n.####..\n..#####\n..#..#.\n..#..#.")
art("coyote1", "#......\n##.....\n.##....\n.####..\n..#####\n..#..#.\n..#..#.")
art("cup", "****\n*-**\n.**.")
art("saucer", ".*****.\n..---..")
# ---- one sheet
sheet = Image.new("RGBA", (256, 400)); x = y = h = 0; lines = []
for n, i in sorted(bank, key=lambda b: -b[1].height):
    if x + i.width > 256: x, y, h = 0, y + h, 0
    sheet.paste(i, (x, y)); lines.append(f"{n} {x} {y} {i.width} {i.height}"); x += i.width; h = max(h, i.height)
sheet.crop((0, 0, 256, y + h)).save(f"{out}/W1.sprites.png", optimize=True); open(f"{out}/W1.sprites.txt", "w", newline="\n").write("\n".join(lines) + "\n")
Image.open(f"{src}/PN06-4K.png").save(f"{out}/W1.png", optimize=True); print(len(bank), "sprites")
