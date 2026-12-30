"""Draws the earbuds Breakwater shows for AirPods Pro: an original model made of plain shapes, traced here, nothing of Apple's.
python tools/pods.py <folder> [frames] [height] [only these]      needs numpy, numba, pillow
python tools/pods.py open <folder> [frames] [height] [only these]   the same pair rising out of its case"""
import sys, os, math
os.environ.setdefault('NUMBA_NUM_THREADS', '6')                      # leaves the PC usable meanwhile
import numpy as np
from numba import njit, prange
from PIL import Image

# One bud in millimetres. x: away from the head, y: up, z: forward.
@njit(fastmath=True, cache=True)
def smin(a, b, k):
    h = max(k - abs(a - b), 0.) / k
    return min(a, b) - h * h * k * .25

@njit(fastmath=True, cache=True)
def ellipsoid(x, y, z, a, b, c):
    k0 = math.sqrt((x / a) ** 2 + (y / b) ** 2 + (z / c) ** 2); k1 = math.sqrt((x / a / a) ** 2 + (y / b / b) ** 2 + (z / c / c) ** 2)
    return k0 * (k0 - 1.) / k1 if k1 > 1e-9 else -min(a, b, c)

@njit(fastmath=True, cache=True)
def cone(x, y, z, ax, ay, az, bx, by, bz, r1, r2):                    # a round cone from a to b
    bax, bay, baz = bx - ax, by - ay, bz - az; l2 = bax * bax + bay * bay + baz * baz; rr = r1 - r2; a2 = l2 - rr * rr; il2 = 1. / l2
    px, py, pz = x - ax, y - ay, z - az; yy = px * bax + py * bay + pz * baz; zz = yy - l2
    qx, qy, qz = px * l2 - bax * yy, py * l2 - bay * yy, pz * l2 - baz * yy; x2 = qx * qx + qy * qy + qz * qz; y2 = yy * yy * l2; z2 = zz * zz * l2
    k = math.copysign(1., rr) * rr * rr * x2
    if math.copysign(1., zz) * a2 * z2 > k: return math.sqrt(x2 + z2) * il2 - r2
    if math.copysign(1., yy) * a2 * y2 < k: return math.sqrt(x2 + y2) * il2 - r1
    return (math.sqrt(x2 * a2 * il2) + yy * rr) * il2 - r1

T = np.array([-.90, -.16, .40]); T /= np.linalg.norm(T); TX, TY, TZ = T          # where the tip points
V = np.array([.80, .52, -.30]); V /= np.linalg.norm(V); VX, VY, VZ = V            # where the outer vent looks
U = np.cross(V, [0., .5, 1.]); U /= np.linalg.norm(U); W = np.cross(U, V); UX, UY, UZ = U; WX, WY, WZ = W

@njit(fastmath=True, cache=True)
def bud(x, y, z):
    """distance, material: 0 gloss white, 1 silicone, 2 black mesh, 3 chrome, 4 dark inside"""
    shell = ellipsoid(x, y, z, 7.5, 8.9, 9.1)
    shell = smin(shell, cone(x, y, z, 0., 0., 0., TX * 7.6, TY * 7.6, TZ * 7.6, 6.6, 4.3), 4.)
    # the stem, a little flattened, leaning forward as it goes down
    sx = 2.1; t = (y + 24.) / 26.; cz = 6.6 - 1.9 * t; px, pz = (x - sx) / .93, z - cz
    stem = cone(px, y, pz, 0., 1.5, 0., 0., -20.6, 0., 3.35, 3.05) * .95
    foot = -(y + 22.4)                                                # cut flat at the foot
    stem = -smin(-stem, -foot, 1.1)
    # the pressure sensor: a shallow flat on the front of the stem
    dz = pz - 3.02; dent = max(max(abs(px) - 1.25, abs(y + 13.) - 4.6), abs(dz) - .32); stem = -smin(-stem, dent, .5) if dent < 2. else stem
    shell = smin(shell, stem, 3.4); m = 0
    # vents, sunk a little
    vu, vw, vn = x * UX + y * UY + z * UZ, x * WX + y * WY + z * WZ, x * VX + y * VY + z * VZ
    oval = math.hypot(max(abs(vu) - 2.5, 0.), vw) - 1.35
    if vn > 0.:
        if oval < 0.: m = 2; shell += min(.28, -oval * .9)
    iu, iw = y - 4.6, z + 3.2
    if x < -2. and math.hypot(max(abs(iw) - 1., 0.), iu) < .85: m = 2; shell += .16
    if y < -20.35: m = 3
    if y < -22.05 and math.hypot(px, pz) < 2.0: m = 2
    # the silicone tip: a soft mushroom with an opening
    q = x * TX + y * TY + z * TZ; r = math.sqrt(max(x * x + y * y + z * z - q * q, 0.)); qr = q
    tip = 1e9
    s = (qr - 8.4) / 5.4; R = 6.25 - 2.0 * min(max(s, 0.), 1.) ** 1.6
    body = max(r - R, 8.4 - qr); body = -smin(-(r - R), -(max(8.4 - qr, qr - 13.8)), 1.9) * .82
    under = max(r - 5.5, qr - 9.6)                                    # hollow behind the skirt
    tip = max(body, -under); hole = max(r - 2.35, 12.0 - qr); tip = -smin(-tip, hole, .55)
    neck = max(r - 4.2, max(6. - qr, qr - 11.5)); d = min(shell, neck); mm = m if shell < neck else 1
    core = max(r - 2.5, max(10. - qr, qr - 12.2))
    if tip < d: d = tip; mm = 1
    if core < d: d = core; mm = 4
    return d, mm

RIM = 4.5; HZ = -8.6                                                   # where the case parts, and its hinge
@njit(fastmath=True, cache=True)
def pebble(x, y, z, off):                                            # the case, all in one; off makes it smaller all round
    qx, qy = max(abs(x) - 10.3, 0.), max(abs(y + 2.9) - 2.6, 0.); d = math.hypot(qx, qy) - 20. + min(max(abs(x) - 10.3, abs(y + 2.9) - 2.6), 0.)
    a, b = d + 8.6, abs(z) - 2.25
    return math.hypot(max(a, 0.), max(b, 0.)) + min(max(a, b), 0.) - 8.6 + off

@njit(fastmath=True, cache=True)
def case(x, y, z, co, si):
    """distance, material: 0 gloss white, 5 its light, 6 matt inside"""
    all_ = pebble(x, y, z, 0.); body = -smin(-all_, RIM - .12 - y, .5); m = 0
    face = max(pebble(x, y, z, 1.7), RIM - 1.6 - y)                   # the floor of the lip
    wx = abs(x) - 13.4; well = max(math.hypot(max(abs(wx) - 3.4, 0.), max(abs(z) - .6, 0.)) - 8., -23.6 - y)
    hole = max(min(face, well), pebble(x, y, z, 1.3)); d = -smin(-body, hole, .5)
    if hole < .25 and -hole > body - .3: m = 6
    if z > 0. and math.hypot(x, y + 5.) < .62 and m == 0: m = 5
    # the lid turns back round the hinge
    ly, lz = y - RIM, z - HZ; yy, zz = RIM + ly * co - lz * si, HZ + ly * si + lz * co
    lid = -smin(-pebble(x, yy, zz, 0.), yy - RIM - .12, .5); cup = max(pebble(x, yy, zz, 1.9), RIM - 1. - yy); l = -smin(-lid, cup, .5)
    if l < d: return l * .95, (6 if cup < .25 and -cup > lid - .3 else 0)
    return d * .95, m

GAP = 15.6
@njit(fastmath=True, cache=True)
def world(x, y, z, S):
    """S: is there a case, height of the buds, height of the case, cosine and sine of the lid, half the gap between the buds, how far back they sit"""
    if S[0] > 0.:
        c, mc = case(x, y - S[2], z, S[3], S[4]); p, mp = pair(x, y - S[1], z + S[6], S[5])
        return (c, mc) if c < p else (p, mp)
    return pair(x, y, z, GAP)

@njit(fastmath=True, cache=True)
def pair(x, y, z, gap):
    a, ma = bud(x - gap, y, z)
    if x < 4.:
        b, mb = bud(-x - gap, y, z)
        if b < a: return b, mb
    return a, ma

@njit(fastmath=True, cache=True)
def box(dx, dy, dz, cx, cy, cz, w, h, soft):                          # a soft light panel, looked at along d
    f = dx * cx + dy * cy + dz * cz
    if f <= 0.: return 0.
    l = math.hypot(cx, cz); rx, rz = cz / l, -cx / l; ux, uy, uz = cy * rz, cz * rx - cx * rz, -cy * rx
    a = abs((dx * rx + dz * rz) / f); b = abs((dx * ux + dy * uy + dz * uz) / f)
    p = min(max((w + soft - a) / (2 * soft), 0.), 1.); q = min(max((h + soft - b) / (2 * soft), 0.), 1.)
    return p * p * (3 - 2 * p) * q * q * (3 - 2 * q)

@njit(fastmath=True, cache=True)
def studio(dx, dy, dz, soft):
    v = .30 + .34 * max(dy, 0.) - .10 * max(-dy, 0.)
    v += 3.4 * box(dx, dy, dz, -.62, .62, .48, .55, .42, .06 + soft)   # key, upper left
    v += 2.6 * box(dx, dy, dz, .93, .18, .32, .16, .95, .04 + soft)    # a tall strip on the right
    v += 2.2 * box(dx, dy, dz, -.55, .1, -.83, .3, 1.2, .08 + soft)     # rim, behind
    return v

@njit(fastmath=True, cache=True)
def march(ox, oy, oz, dx, dy, dz, far, S):
    t = 0.
    for _ in range(150):
        d, m = world(ox + dx * t, oy + dy * t, oz + dz * t, S)
        if d < .004: return t, m
        t += d * .8
        if t > far: break
    return -1., 0

@njit(fastmath=True, cache=True)
def shade(px, py, pz, dx, dy, dz, m, L, seed, S):
    e = .03
    nx = world(px + e, py, pz, S)[0] - world(px - e, py, pz, S)[0]; ny = world(px, py + e, pz, S)[0] - world(px, py - e, pz, S)[0]; nz = world(px, py, pz + e, S)[0] - world(px, py, pz - e, S)[0]
    l = math.sqrt(nx * nx + ny * ny + nz * nz) + 1e-9; nx /= l; ny /= l; nz /= l
    c = L[0]; s = L[1]                                                # the lights stay with the camera; turn into its frame
    # light gathered over the hemisphere, with what stands in its way
    tx, ty, tz = (0., 1., 0.) if abs(ny) < .9 else (1., 0., 0.); ux, uy, uz = ty * nz - tz * ny, tz * nx - tx * nz, tx * ny - ty * nx; k = 1. / math.sqrt(ux * ux + uy * uy + uz * uz); ux *= k; uy *= k; uz *= k
    wx, wy, wz = ny * uz - nz * uy, nz * ux - nx * uz, nx * uy - ny * ux; dif = 0.; N = 26
    for i in range(N):
        a = 6.2831853 * ((i * .61803399 + seed) % 1.); r2 = (i + .5) / N; r = math.sqrt(r2); h = math.sqrt(1. - r2); ca, sa = math.cos(a) * r, math.sin(a) * r
        hx, hy, hz = ux * ca + wx * sa + nx * h, uy * ca + wy * sa + ny * h, uz * ca + wz * sa + nz * h
        t = .35; seen = 1.
        for _ in range(9):
            d = world(px + hx * t, py + hy * t, pz + hz * t, S)[0]; seen = min(seen, 5. * d / t); 
            if d < .02: seen = 0.; break
            t += max(d, .3)
            if t > 26.: break
        seen = max(seen, 0.); dif += studio(hx * c - hz * s, hy, hx * s + hz * c, .25) * seen + .46 * (1. - seen)     # white light bounces back off white
    dif /= N
    q = dx * nx + dy * ny + dz * nz; rx, ry, rz = dx - 2 * q * nx, dy - 2 * q * ny, dz - 2 * q * nz; f = (1. - min(max(-q, 0.), 1.)) ** 5
    soft = (.02, .5, .3, .05, .5, .3, .5)[m]; spec = studio(rx * c - rz * s, ry, rx * s + rz * c, soft)
    t, hit = march(px + nx * .06, py + ny * .06, pz + nz * .06, rx, ry, rz, 40., S)
    if t > 0.: spec = (.5, .5, .05, .5, .1, .5, .4)[hit]
    if m == 0: v = .86 * dif + (.085 + .75 * f) * spec
    elif m == 1: v = .66 * dif + .06 + (.03 + .3 * f) * spec
    elif m == 2: v = .008 * dif + (.004 + .05 * f) * spec + (.012 if (int(math.floor(px * 3.2)) + int(math.floor(py * 3.2)) + int(math.floor(pz * 3.2))) % 2 == 0 else 0.)
    elif m == 3: v = .06 * dif + .62 * spec
    elif m == 5: v = 1.
    elif m == 6: v = .62 * dif + .03 * spec
    else: v = .035 * dif + .004
    return v

@njit(parallel=True, fastmath=True, cache=True)
def frame(W, H, angle, up, AA, S, mid, half, lamp, fade):
    out = np.zeros((H, W, 4)); ca, sa = math.cos(angle), math.sin(angle); ce, se = math.cos(up), math.sin(up); D = 210.; L = (ca, sa)
    for j in prange(H):
        for i in range(W):
            tot = 0.; cov = 0.; led = 0.; num = 0.
            for a in range(AA):
                for b in range(AA):
                    X = ((i + (a + .5) / AA) / H - W / H / 2) * 2 * half; Y = (.5 - (j + (b + .5) / AA) / H) * 2 * half
                    # the camera's own frame: right, up, towards; then round the upright axis
                    vx, vy, vz = X, Y, -D; k = 1. / math.sqrt(X * X + Y * Y + D * D); vx *= k; vy *= k; vz *= k
                    y1, z1 = vy * ce + vz * se, -vy * se + vz * ce; oy, oz = D * -se * -1., D * ce
                    dx, dy, dz = vx * ca + z1 * sa, y1, -vx * sa + z1 * ca; ox, oz2 = oz * sa, oz * ca
                    # start near the model
                    s0 = D - 62.; px, py, pz = ox + dx * s0, oy + mid + dy * s0, oz2 + dz * s0
                    t, m = march(px, py, pz, dx, dy, dz, 130., S)
                    if t > 0.:
                        seed = math.sin(i * 12.9898 + j * 78.233 + a * 37.719 + b * 9.151) * 43758.5453; seed -= math.floor(seed)
                        hx, hy, hz = px + dx * t, py + dy * t, pz + dz * t; k = 1.
                        if S[0] > 0. and fade < 1. and case(hx, hy - S[2], hz, S[3], S[4])[0] < pair(hx, hy - S[1], hz + S[6], S[5])[0]: k = fade      # the case takes its leave
                        if k <= 0.: continue
                        if m == 5: led += k * lamp; tot += k * (.25 + .75 * lamp); cov += k; continue
                        tot += k * min(shade(hx, hy, hz, dx, dy, dz, m, L, seed, S), 1.6); cov += k
            if cov > 0.: out[j, i, 0] = tot / cov; out[j, i, 1] = led / cov; out[j, i, 3] = cov / (AA * AA)
    return out

def tone(v): v = np.clip(v * .98, 0, None); v = v * (1 + v * .30) / (1 + v * .62); return np.clip(v, 0, 1) ** (1 / 2.2)

def ease(t, a, b): q = min(max((t - a) / (b - a), 0), 1); return q * q * q * (q * (q * 6 - 15) + 10)

def opening(t):
    """The state of things t of the way through: lid, buds, case, how close the buds stand, and the camera that ends where the turntable begins."""
    lid = math.radians(104 * ease(t, .10, .46)); out = ease(t, .34, .80); buds = 4 + 21 * out; gone = ease(t, .70, 1.)
    return (1. if t < 1 else 0., buds, -30 * gone, math.cos(lid), math.sin(lid), GAP - 2 * (1 - out), 3.5 * (1 - out)), dict(up=math.radians(9 + 9 * (1 - ease(t, .3, 1.))), mid=-1. + 6 * ease(t, .2, .7) + (18.2 - 5.) * ease(t, .6, 1.) if t < 1 else -6.8, half=33. - 12.2 * ease(t, .55, 1.), lamp=ease(t, .04, .16), fade=1 - ease(t, .70, .93))

if __name__ == '__main__':
    opens = sys.argv[1] == 'open'; arg = sys.argv[2 if opens else 1:]; to = arg[0]; n = int(arg[1]) if len(arg) > 1 else 72; H = int(arg[2]) if len(arg) > 2 else 304; W = int(H * 1.18 / 2) * 2
    only = [int(x) for x in arg[3].split(',')] if len(arg) > 3 else range(n); os.makedirs(to, exist_ok=True)
    for i in only:
        if opens: S, c = opening(i / n); o = frame(W, H, 0., c['up'], 3, S, c['mid'], c['half'], c['lamp'], c['fade'])
        else: o = frame(W, H, math.radians(i * 360 / n), math.radians(9), 3, (0., 0., 0., 1., 0., GAP, 0.), -6.8, 20.8, 0., 1.)
        g = tone(o[..., 0]); rgb = np.stack([g * .992, g * .996, np.minimum(g * 1.008, 1)], -1); k = o[..., 1:2]; rgb = rgb * (1 - k) + np.array([1., .796, .47]) * k; a = o[..., 3:]
        if opens: a = a * np.clip((1 - (np.arange(H) + .5) / H) / .09, 0, 1)[:, None, None]      # nothing is cut off hard at the lower edge
        Image.fromarray((np.concatenate([rgb, a], -1) * 255 + .5).astype('uint8'), 'RGBA').save(f'{to}/{i:02}.png', optimize=True)
