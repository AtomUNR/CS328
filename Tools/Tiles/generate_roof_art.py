"""
Paints the Tower Roof level in 2.5D (pure Python, standard library only), the same way First Level is made:
painted background pictures, with the collisions and characters added on top in the scene.

The roof is the top of a castle tower seen from the front and above. The round floor becomes an ellipse, the ring
of battlements (the stone "guards") has real height, and the tower's brick body drops away below it into the
clouds. The picture is split in two so characters can walk BEHIND the near wall:

  TowerRoof.png         everything behind the characters: sky, the tower body, the floor, the far wall
  TowerRoof_front.png   everything in front of the characters: the near half of the wall (transparent elsewhere)

Writes, to Assets/Art/Levels/:
  TowerRoof.png, TowerRoof_front.png   1536 x 864 each
  TowerRoof_layout.txt                 sizes and positions in world units (key=value), read by TowerRoofBuilder.cs
and to Assets/Art/Levels/TowerRoof/:
  crown_pedestal.png                   the crown on its dais (placed on top of the roof as an object)

Change the numbers below, run this, then rebuild the scene (Tools > Battle Tower > Rebuild Tower Roof scene):
the collision ellipse and the object positions follow the picture.

Run:  py Tools/Tiles/generate_roof_art.py            (add  --preview some.png  to also save both layers combined)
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

CXI = BASE_W / 2.0             # the roof's centre, in base pixels
CYF = 100.0                     # centre of the floor ellipse
RATIO = 0.60                   # how squashed the circle looks from this angle (1 = straight down)
R_IN = 98.0                    # floor radius (inner edge of the wall)
R_MID = 107.0                   # the merlons (the raised blocks) sit between here and R_OUT
R_OUT = 118.0                  # outer edge of the wall and of the tower body
WALL_H = 18.0                  # height of the wall, in pixels
MERLON_H = 7.0                 # how far the merlons stand above the wall
MERLONS = 32                   # blocks around the ring
STEPS = 3200                   # angular steps used to sweep the wall

# Where things go. World units from the middle of the picture (x right, y up).
def world_y(px_y):
    return (BASE_H / 2.0 - px_y) * UNIT


# The floor the player can stand on: the floor ellipse, minus the band at the front that the near wall hides.
WALK_CENTER_Y = CYF - WALL_H / 2.0
WALK_RX = R_IN - 2.0
WALK_RY = R_IN * RATIO - WALL_H / 2.0 - 2.0
PORTAL_AT = (0.0, world_y(CYF + 16.0))
CROWN_AT = (0.0, world_y(CYF - 4.0))
DRAGON_REST_AT = (0.0, world_y(CYF - R_OUT * RATIO - WALL_H))

SKY_TOP = (22, 32, 66)
SKY_BOTTOM = (58, 78, 130)
CLOUD = (236, 240, 250)
CLOUD_SHADE = (198, 206, 228)
FAR_STONE = (146, 160, 194)
FAR_STONE_DARK = (116, 130, 168)
FAR_ROOF = (88, 102, 150)
FLOOR = (126,120,116)
FLOOR_ALT = (118,112,110)
MORTAR = (84,80,82)
WALL = (88,84,98)
WALL_MORTAR = (40,37,47)
MERLON_TOP = (208,202,184)
MERLON_SIDE = (148,142,128)
LEDGE = (112,106,100)
OUTLINE = (26,24,32)
CARPET = (52,58,98)
CARPET_DARK = (40,44,78)
GOLD = (206,198,176)
GOLD_DIM = (150,144,130)
FLAME = (255,150,40)
FLAME_CORE = (255,232,150)
SCONCE = (120,98,70)
WINDOW = (20,20,30)
WINDOW_LIT = (255, 214, 120)
BANNER = (46,50,78)
CREAM = (214,206,184)
TRIM = (190,184,166)
TRIM_DARK = (132,126,114)
IVY = (72,124,50)
IVY_DARK = (46,88,40)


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


def new_canvas(fill):
    return [[fill] * BASE_W for _ in range(BASE_H)]


def put(cv, x, y, c):
    if 0 <= x < BASE_W and 0 <= y < BASE_H:
        cv[y][x] = c


def block(cv, x0, y0, x1, y1, c):
    for y in range(max(0, y0), min(BASE_H - 1, y1) + 1):
        for x in range(max(0, x0), min(BASE_W - 1, x1) + 1):
            cv[y][x] = c


# ---------------------------------------------------------------------------------------------- sky

def paint_sky(cv):
    for y in range(BASE_H):
        c = lerp(SKY_TOP, SKY_BOTTOM, y / (BASE_H - 1))
        for x in range(BASE_W):
            cv[y][x] = c
    for y in range(2, BASE_H - 2, 18):                  # dithered bands, so it is not a smooth gradient
        for x in range(BASE_W):
            if (x + y) % 2 == 0:
                cv[y][x] = shade(cv[y][x], 5)


def far_tower(cv, cx, bottom, width, height, with_flag):
    """A distant castle tower: stone shaft, battlements, a pointed slate roof."""
    x0, x1 = cx - width // 2, cx + width // 2
    top = bottom - height
    block(cv, x0, top, x1, bottom, FAR_STONE)
    block(cv, x1 - width // 4, top, x1, bottom, FAR_STONE_DARK)
    for i, x in enumerate(range(x0, x1 + 1, 4)):
        if i % 2 == 0:
            block(cv, x, top - 3, min(x + 2, x1), top, FAR_STONE)
    for y in range(top + height // 5, bottom, 9):
        block(cv, cx - 1, y, cx, y + 3, FAR_STONE_DARK)
    roof_h = width
    for i in range(roof_h):
        half = (width // 2 + 2) * (roof_h - i) // roof_h
        block(cv, cx - half, top - 4 - i, cx + half, top - 4 - i, FAR_ROOF)
    if with_flag:
        block(cv, cx, top - 4 - roof_h - 8, cx, top - 4 - roof_h, FAR_STONE_DARK)
        block(cv, cx + 1, top - 4 - roof_h - 8, cx + 5, top - 4 - roof_h - 5, (196, 60, 70))


def cloud(cv, cx, cy, scale):
    circles = [(-14, 3, 7), (-5, -1, 9), (6, 0, 10), (16, 3, 7), (0, 5, 8), (-8, 5, 7), (9, 5, 7)]
    for dy in range(-14, 12):
        for dx in range(-26, 28):
            for (ox, oy, r) in circles:
                rr = r * scale
                if ((dx - ox * scale) / rr) ** 2 + ((dy - oy * scale) / rr) ** 2 <= 1.0:
                    x, y = int(cx + dx), int(cy + dy)
                    if 0 <= x < BASE_W and 0 <= y < BASE_H:
                        cv[y][x] = CLOUD_SHADE if dy > 3 * scale else CLOUD
                    break


# ---------------------------------------------------------------------------------------------- the tower

def base_y(x, radius=R_OUT):
    """Screen y of the front of the tower's base circle at screen column x."""
    d = (x - CXI) / radius
    return CYF + RATIO * radius * math.sqrt(max(0.0, 1.0 - d * d))


def brick(theta, v, light, face=WALL, row=6.0, arc=9.0, radius=R_OUT):
    """Colour of a brick wall at angle theta around the tower and vertical position v (pixels, 0 at the base)."""
    r = int(math.floor(v / row))
    u = theta * radius / arc + (0.5 if r % 2 else 0.0)
    mortar = (v / row - math.floor(v / row)) > 0.82 or (u - math.floor(u)) < 0.1
    return shade(WALL_MORTAR if mortar else face, light)


def light_for(theta, inner=False):
    """Light comes from the upper left; faces turned that way are brighter."""
    nx, ny = math.cos(theta), math.sin(theta)
    if inner:
        nx, ny = -nx, -ny
    return -20.0 + 34.0 * (-0.75 * nx - 0.45 * ny)


def paint_tower_body(cv):
    """The brick tower below the roof, down to the bottom of the picture."""
    for x in range(int(CXI - R_OUT), int(CXI + R_OUT) + 1):
        d = (x - CXI) / R_OUT
        if abs(d) > 1.0:
            continue
        theta = math.acos(max(-1.0, min(1.0, d)))        # front half: 0 .. pi
        yb = base_y(x)
        edge = -int(12 * d * d)                          # the round body darkens toward its edges
        for y in range(int(yb), BASE_H):
            v = y - yb
            if v < 7:                                    # a band of light stone trim under the roof edge, like the entrance tower
                c = shade(TRIM, light_for(theta) * 0.5 + edge)
                if (theta * R_OUT / 9.0 + 0.5 * (int(v) // 3)) % 1.0 < 0.1 or v > 5:
                    c = shade(TRIM_DARK, edge)
                if int(v) == 6:
                    c = shade(OUTLINE, 10)
            else:
                c = brick(theta, v, light_for(theta) + edge)
            cv[y][x] = c
    # Arched slit windows in a row down the front, some lit.
    for i, deg in enumerate((28, 52, 76, 104, 128, 152)):
        theta = math.radians(deg)
        x = int(CXI + R_OUT * math.cos(theta))
        yb = base_y(x)
        for row_y, lit in ((yb + 16, i % 2 == 0), (yb + 38, i % 2 == 1)):
            if row_y + 9 >= BASE_H:
                continue
            col = WINDOW_LIT if lit else WINDOW
            iy = int(row_y)
            block(cv, x - 2, iy, x + 2, iy + 11, TRIM)
            block(cv, x - 1, iy + 2, x + 1, iy + 10, col)
            put(cv, x, iy + 1, col)
            put(cv, x - 2, iy, TRIM_DARK)
            put(cv, x + 2, iy, TRIM_DARK)
    # Ivy trailing down from the trim band.
    ivy_rng = random.Random(5)
    for k in range(26):
        theta = math.radians(ivy_rng.uniform(8, 172))
        x = int(CXI + R_OUT * math.cos(theta))
        yb = base_y(x)
        for dy in range(7, 7 + ivy_rng.randint(6, 26)):
            put(cv, x + (1 if (dy // 4) % 2 else 0), int(yb) + dy, IVY if dy % 3 else IVY_DARK)
            if dy % 5 == 0:
                put(cv, x + 2, int(yb) + dy, IVY)
                put(cv, x - 1, int(yb) + dy + 1, IVY_DARK)
    # Two banners hang down the front of the tower.
    for deg in (62, 118):
        theta = math.radians(deg)
        x = int(CXI + R_OUT * math.cos(theta))
        yb = base_y(x)
        for dx in range(-6, 7):
            for dy in range(8, 8 + 33 - abs(dx) // 2):
                y = int(yb) + dy
                c = BANNER if abs(dx) < 5 else CREAM
                if dy > 29 - abs(dx):
                    c = shade(BANNER, -20)
                put(cv, x + dx, y, c)
        # The emblem: the stepped blue tower from the main menu, with its orange windows.
        tower = [".....T.....",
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
        colors = {'B': (122, 142, 196), 'O': (255, 160, 40), 'T': (255, 120, 40)}
        for ty, row in enumerate(tower):
            for tx, ch in enumerate(row):
                if ch in colors:
                    put(cv, x - 5 + tx, int(yb) + 15 + ty, colors[ch])


# ---------------------------------------------------------------------------------------------- the floor

def paint_floor(cv, rng):
    carpet_half = 11
    for y in range(int(CYF - R_IN * RATIO) - 1, int(CYF + R_IN * RATIO) + 2):
        for x in range(int(CXI - R_IN) - 1, int(CXI + R_IN) + 2):
            fx = x - CXI + 0.5
            fy = (y - CYF + 0.5) / RATIO                  # back into floor space
            r = math.hypot(fx, fy)
            if r > R_IN:
                continue
            tx, ty = int(math.floor((fx + 400) / 24)), int(math.floor((fy + 400) / 24))
            shift = 12 if ty % 2 else 0
            c = FLOOR if (tx + ty) % 3 else FLOOR_ALT
            if int(math.floor(fy + 400)) % 24 == 23 or int(math.floor(fx + 400 + shift)) % 24 == 23:
                c = MORTAR
            elif rng.random() < 0.03:
                c = shade(c, rng.choice((-5, 5)))
            ax = abs(fx)
            if ax <= carpet_half:                         # the royal carpet, from the portal to the dragon
                c = CARPET
                if ax >= carpet_half - 1.5:
                    c = GOLD
                elif ax >= carpet_half - 3.5:
                    c = CARPET_DARK
                else:
                    d = abs((int(math.floor(fy + 400)) % 22) - 11)
                    if ax + d <= 4:
                        c = GOLD_DIM
            if 26.0 <= r <= 27.2 or 20.0 <= r <= 20.8:    # a faint gold ring where the crown stands
                c = GOLD_DIM
            gap = R_IN - r                                # the floor is in the shadow of the wall
            reach = 12.0 if fy < 0 else 6.0
            if gap < reach:
                c = shade(c, -(reach - gap) * 2.2)
            cv[y][x] = c


# ---------------------------------------------------------------------------------------------- the wall

def point(r, z, theta):
    return CXI + r * math.cos(theta), CYF + RATIO * r * math.sin(theta) - z


def vcol(cv, x, y_top, y_bottom, color_at):
    x = int(round(x))
    for y in range(int(round(y_top)), int(round(y_bottom)) + 1):
        put(cv, x, y, color_at(y))


def radial(cv, theta, r0, r1, z, color):
    r = r0
    while r <= r1 + 0.01:
        x, y = point(r, z, theta)
        put(cv, int(round(x)), int(round(y)), color)
        r += 0.4


def wall_step(cv, theta):
    """Paints the slice of the wall at one angle: the face the viewer sees, the top walkway and the merlons."""
    c, s = math.cos(theta), math.sin(theta)
    seg_pos = (theta % (2 * math.pi)) / (2 * math.pi) * MERLONS
    seg, frac = int(seg_pos), seg_pos - int(seg_pos)
    merlon = seg % 2 == 0
    edge = merlon and (frac < 0.07 or frac > 0.93)
    lift = MERLON_H if merlon else 0.0

    # The walkway along the top of the wall (always visible), with a mortar joint at each block edge.
    walk = shade(MERLON_TOP, -12)
    radial(cv, theta, R_IN, R_MID, WALL_H, walk)

    if s < 0:
        # Far half: we look at the INNER face of the wall, and at the inside of each merlon.
        xi, yb = point(R_IN, 0.0, theta)
        light = light_for(theta, inner=True)
        vcol(cv, xi, yb - WALL_H, yb, lambda y: brick(theta, y - yb, light, WALL, radius=R_IN))
        if merlon:
            xm, ym = point(R_MID, WALL_H, theta)
            vcol(cv, xm, ym - MERLON_H, ym, lambda y: shade(MERLON_SIDE, light * 0.6 - (14 if edge else 0)))
            radial(cv, theta, R_MID, R_OUT, WALL_H + MERLON_H, MERLON_SIDE if edge else MERLON_TOP)
            xo, yo = point(R_OUT, WALL_H + MERLON_H, theta)
            put(cv, int(round(xo)), int(round(yo)), OUTLINE)
        else:
            radial(cv, theta, R_MID, R_OUT, WALL_H, LEDGE)
            xo, yo = point(R_OUT, WALL_H, theta)
            put(cv, int(round(xo)), int(round(yo)), OUTLINE)
    else:
        # Near half: we look at the OUTER face, and at the tops of the merlons.
        if merlon:
            radial(cv, theta, R_MID, R_OUT, WALL_H + MERLON_H, MERLON_SIDE if edge else MERLON_TOP)
        else:
            radial(cv, theta, R_MID, R_OUT, WALL_H, LEDGE)
        xo, yb = point(R_OUT, 0.0, theta)
        light = light_for(theta)
        top = yb - WALL_H - lift
        base = yb
        vcol(cv, xo, top, base,
             lambda y: shade(MERLON_SIDE, -20) if (edge and y < yb - WALL_H) else brick(theta, y - yb, light + 6))
        put(cv, int(round(xo)), int(round(top)) - 1, OUTLINE)


def paint_wall(back, front):
    steps = [(math.sin(t), t) for t in (2 * math.pi * k / STEPS for k in range(STEPS))]
    steps.sort()
    for s, theta in steps:                                 # painted from the far side to the near side
        wall_step(back if s < 0 else front, theta)


def torch(cv, cx, cy):
    """A wall sconce with a blue flame, like the torches in the tower interior."""
    for y in range(4, 9):
        for x in range(-1, 2):
            put(cv, cx + x, cy + y, SCONCE)
    for y, half in ((-3, 0), (-2, 1), (-1, 1), (0, 2), (1, 2), (2, 1), (3, 1), (4, 0)):
        for x in range(-half, half + 1):
            put(cv, cx + x, cy + y + 1, FLAME)
    for y in range(0, 5):
        put(cv, cx, cy + y, FLAME_CORE)


def paint_torches(back):
    for deg in (-150, -125, -55, -30):                     # on the far wall, clear of the dragon in the middle
        theta = math.radians(deg)
        x, yb = point(R_IN, 0.0, theta)
        torch(back, int(round(x)), int(round(yb - WALL_H * 0.62)) - 4)


# ---------------------------------------------------------------------------------------------- put it together

def enlarge(px, k):
    out = []
    for row in px:
        big = [p for p in row for _ in range(k)]
        for _ in range(k):
            out.append(big)
    return out


def paint_all():
    rng = random.Random(11)
    back = new_canvas((0, 0, 0))
    front = new_canvas((0, 0, 0, 0))
    paint_sky(back)
    paint_tower_body(back)
    paint_floor(back, rng)
    paint_wall(back, front)
    paint_torches(back)
    # The tower rises out of a sea of clouds.
    for row_y, scale, xs in ((208, 1.2, range(-10, 400, 46)), (214, 1.4, range(10, 400, 52)), (224, 1.5, range(-20, 400, 44))):
        for cx in xs:                                   # a thick bank of cloud hides the foot of the tower
            cloud(back, cx, row_y, scale)
    return back, front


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
    back, front = paint_all()
    write_png(os.path.join(LEVELS, 'TowerRoof.png'), enlarge(back, SCALE))
    write_png(os.path.join(LEVELS, 'TowerRoof_front.png'), enlarge(front, SCALE))
    if '--preview' in sys.argv:
        out = sys.argv[sys.argv.index('--preview') + 1]
        both = [[f if (len(f) == 3 or f[3] > 0) else b for b, f in zip(brow, frow)] for brow, frow in zip(back, front)]
        write_png(out, enlarge(both, SCALE))
    with open(os.path.join(LEVELS, 'TowerRoof_layout.txt'), 'w', newline='\n') as f:
        f.write('# World units, measured from the middle of TowerRoof.png. Written by generate_roof_art.py.\n')
        f.write('map_width=%.4f\n' % MAP_WIDTH)
        f.write('walk_center=%.4f,%.4f\n' % (0.0, world_y(WALK_CENTER_Y)))
        f.write('walk_radii=%.4f,%.4f\n' % (WALK_RX * UNIT, WALK_RY * UNIT))
        f.write('portal=%.4f,%.4f\n' % PORTAL_AT)
        f.write('crown=%.4f,%.4f\n' % CROWN_AT)
        f.write('dragon_rest=%.4f,%.4f\n' % DRAGON_REST_AT)
    crown_pedestal(os.path.join(PROPS, 'crown_pedestal.png'))
    print('Wrote', os.path.abspath(LEVELS))


if __name__ == '__main__':
    main()
