"""
Paints the Tower Roof level (pure Python, standard library only), the same way First Level is made:
painted pictures, with the collisions and characters added on top in the scene.

The roof is the top of the castle tower seen from straight above (2D): a round stone floor with a royal carpet,
ringed by a dark brick wall and light stone battlements (the stone "guards"), with two banners and torches.
It is painted on its own transparent layer so small clouds can drift by BEHIND it.

Writes, to Assets/Art/Levels/:
  TowerRoof_sky.png       the night sky (1536 x 864)
  TowerRoof.png           the roof, transparent outside the circle (1536 x 864)
  TowerRoof_layout.txt    sizes and positions in world units (key=value), read by TowerRoofBuilder.cs
and to Assets/Art/Levels/TowerRoof/:
  crown_pedestal.png      the crown on its dais (placed on top of the roof as an object)
  cloud_a/b/c.png         small clouds that drift across the sky (placed and animated by the scene builder)

Change the numbers below, run this, then rebuild the scene (Tools > Battle Tower > Rebuild Tower Roof scene).

Run:  py Tools/Tiles/generate_roof_art.py            (add  --preview some.png  to also save sky + roof combined)
"""

import math
import os
import random
import struct
import sys
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
LEVELS = os.path.join(HERE, '..', '..', 'Assets', 'Art', 'Levels')
PROPS = os.path.join(LEVELS, 'TowerRoof')

BASE_W, BASE_H = 384, 216      # the drawing; it is enlarged 4x (nearest) for the final 1536 x 864 picture
SCALE = 4
MAP_WIDTH = 34.0               # world units across, like the First Level maps
UNIT = MAP_WIDTH / BASE_W      # world units per base pixel

CXI, CYF = BASE_W / 2.0, BASE_H / 2.0
R_OUT = 104.0                  # outer edge of the battlements, in base pixels
R_MID = 94.0                   # the merlons (the raised blocks) sit between here and R_OUT
R_IN = 80.0                    # inner edge of the brick wall: the floor ends here
MERLONS = 32                   # blocks around the ring


def world_y(px_y):
    return (BASE_H / 2.0 - px_y) * UNIT


# Where things go. World units from the middle of the picture (x right, y up).
WALK_R = (R_IN - 2.0) * UNIT
PORTAL_AT = (0.0, world_y(CYF + 52.0))
CROWN_AT = (0.0, world_y(CYF - 2.0))
DRAGON_REST_AT = (0.0, world_y(CYF - R_OUT))

SKY_TOP = (22, 32, 66)
SKY_BOTTOM = (58, 78, 130)
CLOUD = (226, 232, 246, 255)
CLOUD_SHADE = (176, 188, 216, 255)
FLOOR = (126, 120, 116)
FLOOR_ALT = (118, 112, 110)
MORTAR = (84, 80, 82)
WALL = (88, 84, 98)
WALL_MORTAR = (40, 37, 47)
MERLON_TOP = (208, 202, 184)
MERLON_SIDE = (148, 142, 128)
LEDGE = (112, 106, 100)
OUTLINE = (26, 24, 32)
CARPET = (52, 58, 98)
CARPET_DARK = (40, 44, 78)
GOLD = (206, 198, 176)
GOLD_DIM = (150, 144, 130)
FLAME = (255, 150, 40)
FLAME_CORE = (255, 232, 150)
SCONCE = (120, 98, 70)
BANNER = (46, 50, 78)
CREAM = (214, 206, 184)
EMBLEM = {'B': (122, 142, 196), 'O': (255, 160, 40), 'T': (255, 120, 40)}
TOWER_EMBLEM = [".....T.....",
                "....BBB....",
                "....BOB....",
                "...BBBBB...",
                "...BOBOB...",
                "..BBBBBBB..",
                "..BOBOBOB..",
                ".BBBBBBBBB.",
                ".BOBOBOBOB.",
                "BBBBBBBBBBB",
                "BOBOBOBOBOB"]


def write_png(path, px):
    h, w = len(px), len(px[0])
    raw = b''.join(b'\x00' + bytes(v for p in row for v in (p if len(p) == 4 else p + (255,))) for row in px)

    def chunk(tag, data):
        c = struct.pack('>I', len(data)) + tag + data
        return c + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)

    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) +
                chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def shade(c, d):
    return tuple(max(0, min(255, int(v + d))) for v in c[:3])


def put(cv, x, y, c):
    if 0 <= y < len(cv) and 0 <= x < len(cv[0]):
        cv[y][x] = c


def enlarge(px, k):
    out = []
    for row in px:
        big = [p for p in row for _ in range(k)]
        for _ in range(k):
            out.append(big)
    return out


# ---------------------------------------------------------------------------------------------- sky and clouds

def paint_sky():
    cv = [[(0, 0, 0)] * BASE_W for _ in range(BASE_H)]
    for y in range(BASE_H):
        c = lerp(SKY_TOP, SKY_BOTTOM, y / (BASE_H - 1))
        for x in range(BASE_W):
            cv[y][x] = shade(c, 5) if (y % 18 == 2 and (x + y) % 2 == 0) else c
    rng = random.Random(3)
    for _ in range(40):                                   # a few faint stars
        put(cv, rng.randrange(BASE_W), rng.randrange(BASE_H // 2), (150, 166, 214))
    return cv


def cloud_sprite(w, h, seed):
    """A small cloud on a transparent background: a flat bottom and a few round puffs."""
    rng = random.Random(seed)
    cv = [[(0, 0, 0, 0)] * w for _ in range(h)]
    puffs = []
    for i in range(4):
        r = rng.uniform(h * 0.25, h * 0.42)
        puffs.append((w * (0.2 + 0.2 * i) + rng.uniform(-2, 2), h * 0.62 - r * rng.uniform(0.2, 0.9), r))
    for y in range(h - 2):
        for x in range(w):
            for (px, py, r) in puffs:
                if (x - px) ** 2 + (y - py) ** 2 <= r * r or (abs(x - px) < r * 0.9 and py < y and y > h * 0.62):
                    cv[y][x] = CLOUD_SHADE if y > h * 0.72 else CLOUD
                    break
    return cv


# ---------------------------------------------------------------------------------------------- the roof

def torch(cv, cx, cy):
    """A wall sconce with an orange flame, like the torches by the tower entrance."""
    for y in range(4, 9):
        for x in range(-1, 2):
            put(cv, cx + x, cy + y, SCONCE)
    for y, half in ((-3, 0), (-2, 1), (-1, 1), (0, 2), (1, 2), (2, 1), (3, 1), (4, 0)):
        for x in range(-half, half + 1):
            put(cv, cx + x, cy + y + 1, FLAME)
    for y in range(0, 5):
        put(cv, cx, cy + y, FLAME_CORE)


def banner(cv, cx, cy):
    """A hanging banner with the stepped blue tower on it."""
    for dy in range(-14, 15):
        for dx in range(-7, 8):
            if dy > 12 - abs(dx) // 2:
                continue
            c = BANNER if abs(dx) < 6 else CREAM
            if dy <= -13:
                c = CREAM
            put(cv, cx + dx, cy + dy, c)
    for ty, row in enumerate(TOWER_EMBLEM):
        for tx, ch in enumerate(row):
            if ch in EMBLEM:
                put(cv, cx - 5 + tx, cy - 9 + ty, EMBLEM[ch])


def paint_roof():
    rng = random.Random(11)
    cv = [[(0, 0, 0, 0)] * BASE_W for _ in range(BASE_H)]
    two_pi = 2.0 * math.pi
    carpet_half = 11
    for y in range(BASE_H):
        for x in range(BASE_W):
            dx, dy = x - CXI + 0.5, y - CYF + 0.5
            r = math.hypot(dx, dy)
            if r > R_OUT:
                continue                                  # outside the circle stays transparent (sky shows)
            ang = math.atan2(dy, dx) + math.pi
            seg_pos = ang / two_pi * MERLONS
            seg, frac = int(seg_pos), seg_pos - int(seg_pos)

            if r >= R_MID:                                # the battlements
                if seg % 2 == 0:
                    c = MERLON_TOP
                    if frac < 0.12 or frac > 0.88:
                        c = MERLON_SIDE
                    elif r < R_MID + 2.0:
                        c = shade(MERLON_TOP, -26)
                else:
                    c = LEDGE if r < R_OUT - 2.0 else MERLON_SIDE
                if r > R_OUT - 1.2 or (seg % 2 == 0 and (frac < 0.05 or frac > 0.95)):
                    c = OUTLINE
            elif r >= R_IN:                               # the dark brick wall seen from above
                ring = int(r - R_IN)
                c = WALL
                if ring % 5 == 4:
                    c = WALL_MORTAR
                else:
                    arc = ang * (R_IN + 6.0) / 11.0 + (0.5 if (ring // 5) % 2 else 0.0)
                    if arc - int(arc) < 0.09:
                        c = WALL_MORTAR
                if r < R_IN + 1.2:
                    c = shade(WALL, 22)
            else:                                         # the floor
                tx, ty = int(math.floor((dx + 400) / 24)), int(math.floor((dy + 400) / 24))
                shift = 12 if ty % 2 else 0
                c = FLOOR if (tx + ty) % 3 else FLOOR_ALT
                if int(math.floor(dy + 400)) % 24 == 23 or int(math.floor(dx + 400 + shift)) % 24 == 23:
                    c = MORTAR
                elif rng.random() < 0.03:
                    c = shade(c, rng.choice((-5, 5)))
                ax = abs(dx)
                if ax <= carpet_half:                     # the carpet, from the portal to the dragon
                    c = CARPET
                    if ax >= carpet_half - 1.5:
                        c = GOLD
                    elif ax >= carpet_half - 3.5:
                        c = CARPET_DARK
                    else:
                        d = abs((int(math.floor(dy + 400)) % 22) - 11)
                        if ax + d <= 4:
                            c = GOLD_DIM
                if 26.0 <= r <= 27.2 or 20.0 <= r <= 20.8:
                    c = GOLD_DIM
                gap = R_IN - r                            # the floor is in the shadow of the wall
                if gap < 8.0:
                    c = shade(c, int(-(8.0 - gap) * 2.4))
            cv[y][x] = c

    # Orange torches on the wall, all the way round except over the dragon (top) and where the banners hang.
    for k in range(10):
        a = k * two_pi / 10 + math.pi / 10
        tx, ty = CXI + math.cos(a) * (R_IN + 6.0), CYF + math.sin(a) * (R_IN + 6.0)
        if abs(tx - CXI) < 40 and ty < CYF:
            continue
        if abs(ty - CYF) < 24 or abs(tx - CXI) < 14:
            continue
        torch(cv, int(tx), int(ty) - 3)
    banner(cv, int(CXI - (R_IN + R_MID) / 2.0), int(CYF))
    banner(cv, int(CXI + (R_IN + R_MID) / 2.0), int(CYF))
    return cv


# ---------------------------------------------------------------------------------------------- the crown

def crown_pedestal(path):
    stone, stone_light, stone_dark = (86, 86, 92, 255), (140, 140, 148, 255), (44, 44, 50, 255)
    gold, gold_light, gold_dark, gem = (246, 200, 70, 255), (255, 236, 150, 255), (176, 128, 34, 255), (210, 60, 70, 255)
    edge = (96, 66, 20, 255)
    w, h = 100, 70
    px = [[(0, 0, 0, 0)] * w for _ in range(h)]

    def box(x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if 0 <= y < h and 0 <= x < w:
                    px[y][x] = c

    for y in range(30, 68):
        for x in range(w):
            dx, dy = (x - 49.5) / 49.5, (y - 49) / 19.0
            if dx * dx + dy * dy <= 1.0:
                px[y][x] = stone_dark if y > 56 else (stone_light if y < 40 else stone)
    x0, x1, base = 33, 67, 42
    box(x0, base - 10, x1, base, gold)
    box(x0, base - 10, x1, base - 9, gold_light)
    box(x0, base - 1, x1, base, gold_dark)
    for i, cx in enumerate((x0 + 2, 41, 50, 59, x1 - 2)):
        tip = 14 if i % 2 == 0 else 20
        for y in range(tip, base - 9):
            half = max(1, (y - tip) // 3 + 1) if i not in (1, 2, 3) else max(1, (y - tip) // 4 + 1)
            box(cx - half, y, cx + half, y, gold if y > tip + 1 else gold_light)
    box(48, base - 7, 52, base - 3, gem)
    snapshot = [row[:] for row in px]
    for y in range(h):
        for x in range(w):
            if snapshot[y][x][3] == 0:
                for ddx, ddy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + ddx, y + ddy
                    if 0 <= nx < w and 0 <= ny < h and snapshot[ny][nx] in (gold, gold_light, gold_dark, gem):
                        px[y][x] = edge
                        break
    write_png(path, px)


def main():
    os.makedirs(PROPS, exist_ok=True)
    sky, roof = paint_sky(), paint_roof()
    write_png(os.path.join(LEVELS, 'TowerRoof_sky.png'), enlarge(sky, SCALE))
    write_png(os.path.join(LEVELS, 'TowerRoof.png'), enlarge(roof, SCALE))
    if '--preview' in sys.argv:
        out = sys.argv[sys.argv.index('--preview') + 1]
        both = [[r if len(r) == 3 or r[3] > 0 else s for s, r in zip(srow, rrow)] for srow, rrow in zip(sky, roof)]
        write_png(out, enlarge(both, SCALE))
    for name, (w, h, seed) in {'cloud_a': (44, 20, 1), 'cloud_b': (32, 15, 2), 'cloud_c': (56, 24, 3)}.items():
        write_png(os.path.join(PROPS, name + '.png'), enlarge(cloud_sprite(w, h, seed), 3))
    with open(os.path.join(LEVELS, 'TowerRoof_layout.txt'), 'w', newline='\n') as f:
        f.write('# World units, measured from the middle of TowerRoof.png. Written by generate_roof_art.py.\n')
        f.write('map_width=%.4f\n' % MAP_WIDTH)
        f.write('walk_center=%.4f,%.4f\n' % (0.0, world_y(CYF)))
        f.write('walk_radii=%.4f,%.4f\n' % (WALK_R, WALK_R))
        f.write('portal=%.4f,%.4f\n' % PORTAL_AT)
        f.write('crown=%.4f,%.4f\n' % CROWN_AT)
        f.write('dragon_rest=%.4f,%.4f\n' % DRAGON_REST_AT)
    crown_pedestal(os.path.join(PROPS, 'crown_pedestal.png'))
    print('Wrote', os.path.abspath(LEVELS))


if __name__ == '__main__':
    main()
