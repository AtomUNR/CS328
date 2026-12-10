"""
Paints the Tower Roof level (pure Python, standard library only), the same way First Level is made:
one big painted background image, with the collisions and characters added on top in the scene.

The roof is the top of a castle tower: a round stone floor with a red royal carpet, a ring of battlements
(the stone "guards") running all the way around its edge, blue torches on the wall, distant castle spires and
clouds in the sky beyond.

Writes, to Assets/Art/Levels/:
  TowerRoof.png           the roof, 1536 x 864
  TowerRoof_layout.txt    sizes and positions in world units (key=value), read by TowerRoofBuilder.cs
and to Assets/Art/Levels/TowerRoof/:
  crown_pedestal.png      the crown on its dais (placed on top of the roof as an object)

Change the numbers below, run this, then rebuild the scene (Tools > Battle Tower > Rebuild Tower Roof scene):
the collision ring and the object positions follow the picture.

Run:  py Tools/Tiles/generate_roof_art.py
"""

import math
import os
import random
import struct
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
LEVELS = os.path.join(HERE, '..', '..', 'Assets', 'Art', 'Levels')
PROPS = os.path.join(LEVELS, 'TowerRoof')

BASE_W, BASE_H = 384, 216      # the drawing; it is enlarged 4x (nearest) for the final 1536 x 864 picture
SCALE = 4
MAP_WIDTH = 28.0               # world units across, like the First Level maps
UNIT = MAP_WIDTH / BASE_W      # world units per base pixel

CX, CY = BASE_W / 2.0, BASE_H / 2.0
R_OUT = 102.0                  # outer edge of the battlements, in base pixels
R_MID = 91.0                   # the merlons (the raised blocks) sit between here and R_OUT
R_IN = 81.0                    # inner edge of the wall: the floor ends here
MERLONS = 28                   # blocks around the ring

# Where things go, in world units from the middle of the picture (x right, y up).
PORTAL_AT = (0.0, -3.9)
CROWN_AT = (0.0, 0.3)
DRAGON_REST_AT = (0.0, 6.7)

SKY_TOP = (46, 68, 114)
SKY_BOTTOM = (130, 160, 204)
CLOUD = (236, 240, 250)
CLOUD_SHADE = (198, 206, 228)
FAR_STONE = (146, 160, 194)
FAR_STONE_DARK = (116, 130, 168)
FAR_ROOF = (88, 102, 150)
FLOOR = (96, 100, 120)
FLOOR_ALT = (90, 94, 114)
MORTAR = (76, 79, 98)
WALL = (194, 168, 132)
WALL_MORTAR = (150, 126, 98)
MERLON_TOP = (236, 216, 180)
MERLON_SIDE = (158, 134, 104)
LEDGE = (132, 110, 88)
OUTLINE = (84, 68, 58)
CARPET = (156, 38, 48)
CARPET_DARK = (120, 28, 40)
GOLD = (224, 178, 72)
GOLD_DIM = (176, 150, 96)
FLAME = (70, 190, 255)
FLAME_CORE = (214, 246, 255)
SCONCE = (92, 82, 78)


def write_png(path, px):
    h, w = len(px), len(px[0])
    raw = b''.join(b'\x00' + bytes(v for p in row for v in (p + (255,) if len(p) == 3 else p)) for row in px)

    def chunk(tag, data):
        c = struct.pack('>I', len(data)) + tag + data
        return c + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)

    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) +
                chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def shade(c, d):
    return tuple(max(0, min(255, v + d)) for v in c)


def px_of(wx, wy):
    """World units (x right, y up, from the middle) -> base pixel."""
    return int(round(CX + wx / UNIT)), int(round(CY - wy / UNIT))


# ---------------------------------------------------------------------------------------------- sky

def paint_sky(px):
    for y in range(BASE_H):
        c = lerp(SKY_TOP, SKY_BOTTOM, y / (BASE_H - 1))
        for x in range(BASE_W):
            px[y][x] = c
    for y in range(2, BASE_H - 2, 18):                  # dithered bands, so it is not a smooth gradient
        for x in range(BASE_W):
            if (x + y) % 2 == 0:
                px[y][x] = shade(px[y][x], 5)


def rect(px, x0, y0, x1, y1, c):
    for y in range(max(0, y0), min(BASE_H - 1, y1) + 1):
        for x in range(max(0, x0), min(BASE_W - 1, x1) + 1):
            px[y][x] = c


def far_tower(px, cx, bottom, width, height, with_flag):
    """A distant castle tower: stone shaft, battlements, a pointed slate roof."""
    x0, x1 = cx - width // 2, cx + width // 2
    top = bottom - height
    rect(px, x0, top, x1, bottom, FAR_STONE)
    rect(px, x1 - width // 4, top, x1, bottom, FAR_STONE_DARK)
    for i, x in enumerate(range(x0, x1 + 1, 4)):         # battlements
        if i % 2 == 0:
            rect(px, x, top - 3, min(x + 2, x1), top, FAR_STONE)
    for y in range(top + height // 5, bottom, 9):        # a few slit windows
        rect(px, cx - 1, y, cx, y + 3, FAR_STONE_DARK)
    roof_h = width
    for i in range(roof_h):                              # pointed roof
        half = (width // 2 + 2) * (roof_h - i) // roof_h
        rect(px, cx - half, top - 4 - i, cx + half, top - 4 - i, FAR_ROOF)
    if with_flag:
        rect(px, cx, top - 4 - roof_h - 8, cx, top - 4 - roof_h, FAR_STONE_DARK)
        rect(px, cx + 1, top - 4 - roof_h - 8, cx + 5, top - 4 - roof_h - 5, (196, 60, 70))


def cloud(px, cx, cy, scale):
    circles = [(-14, 3, 7), (-5, -1, 9), (6, 0, 10), (16, 3, 7), (0, 5, 8), (-8, 5, 7), (9, 5, 7)]
    for dy in range(-14, 12):
        for dx in range(-26, 28):
            for (ox, oy, r) in circles:
                rr = r * scale
                if ((dx - ox * scale) / rr) ** 2 + ((dy - oy * scale) / rr) ** 2 <= 1.0:
                    x, y = int(cx + dx), int(cy + dy)
                    if 0 <= x < BASE_W and 0 <= y < BASE_H:
                        px[y][x] = CLOUD_SHADE if dy > 3 * scale else CLOUD
                    break


# ---------------------------------------------------------------------------------------------- the roof

def torch(px, cx, cy):
    """A wall sconce with a blue flame, like the torches in the tower interior."""
    for y in range(4, 9):
        for x in range(-1, 2):
            px[cy + y][cx + x] = SCONCE
    for y, half in ((-3, 0), (-2, 1), (-1, 1), (0, 2), (1, 2), (2, 1), (3, 1), (4, 0)):
        for x in range(-half, half + 1):
            px[cy + y + 1][cx + x] = FLAME
    for y in range(0, 5):
        px[cy + y][cx] = FLAME_CORE


def paint_roof(px, rng):
    two_pi = 2.0 * math.pi
    carpet_half = 11
    for y in range(BASE_H):
        for x in range(BASE_W):
            dx, dy = x - CX + 0.5, y - CY + 0.5
            r = math.hypot(dx, dy)
            if r > R_OUT:
                continue                                  # sky
            ang = math.atan2(dy, dx) + math.pi            # 0 .. 2*pi
            seg_pos = ang / two_pi * MERLONS
            seg, frac = int(seg_pos), seg_pos - int(seg_pos)

            if r >= R_MID:
                if seg % 2 == 0:                          # a merlon: lit top, dark sides
                    c = MERLON_TOP
                    if frac < 0.12 or frac > 0.88:
                        c = MERLON_SIDE
                    elif r < R_MID + 2.0:
                        c = shade(MERLON_TOP, -26)
                else:                                     # the gap between two merlons: a low stone ledge
                    c = LEDGE if r < R_OUT - 2.0 else MERLON_SIDE
                if r > R_OUT - 1.2 or (seg % 2 == 0 and (frac < 0.05 or frac > 0.95)):
                    c = OUTLINE
                px[y][x] = c
            elif r >= R_IN:                               # the wall face under the battlements
                c = WALL
                ring = int(r - R_IN)
                if ring % 5 == 4:
                    c = WALL_MORTAR
                else:
                    arc = ang * (R_IN + 4.0) / 9.0 + (0.5 if (ring // 5) % 2 else 0.0)
                    if arc - int(arc) < 0.09:
                        c = WALL_MORTAR
                if r < R_IN + 1.2:
                    c = shade(WALL, 22)
                px[y][x] = c
            else:                                         # the floor
                tx, ty = int(x) // 24, int(y) // 24
                shift = 12 if ty % 2 else 0
                c = FLOOR if (tx + ty) % 3 else FLOOR_ALT
                if y % 24 == 23 or (x + shift) % 24 == 23:
                    c = MORTAR
                elif rng.random() < 0.03:
                    c = shade(c, rng.choice((-5, 5)))
                ax = abs(dx)
                if ax <= carpet_half:                     # the royal carpet, from the portal to the dragon
                    c = CARPET
                    if ax >= carpet_half - 1.5:
                        c = GOLD
                    elif ax >= carpet_half - 3.5:
                        c = CARPET_DARK
                    else:
                        d = abs((int(dy) % 22) - 11)
                        if ax + d <= 4:
                            c = GOLD_DIM
                # a faint gold ring around the middle, where the crown stands
                if abs(r - 0) < 0.1:
                    pass
                rc = math.hypot(dx, dy)
                if 26.0 <= rc <= 27.2 or 20.0 <= rc <= 20.8:
                    c = GOLD_DIM
                # the floor in the shadow of the wall
                gap = R_IN - r
                if gap < 7.0:
                    c = shade(c, int(-(7.0 - gap) * 2.4))
                px[y][x] = c

    # Blue torches on the wall, all the way round except over the dragon.
    for k in range(8):
        a = k * two_pi / 8 + math.pi / 8
        tx = int(CX + math.cos(a) * (R_IN + 3.0))
        ty = int(CY + math.sin(a) * (R_IN + 3.0))
        if ty < CY - R_IN + 12 and abs(tx - CX) < 40:
            continue
        torch(px, tx, ty - 3)


def enlarge(px, k):
    out = []
    for row in px:
        big = [p for p in row for _ in range(k)]
        for _ in range(k):
            out.append(big)
    return out


def paint_map():
    rng = random.Random(11)
    px = [[(0, 0, 0)] * BASE_W for _ in range(BASE_H)]
    paint_sky(px)
    # Distant castle towers, then the clouds in front of their feet.
    far_tower(px, 38, 212, 20, 74, True)
    far_tower(px, 62, 216, 14, 44, False)
    far_tower(px, 350, 214, 22, 84, True)
    far_tower(px, 328, 216, 12, 36, False)
    for cx, cy, s in ((60, 30, 0.8), (322, 26, 1.0), (352, 56, 0.6), (30, 66, 0.55), (92, 188, 0.7), (300, 196, 0.8)):
        cloud(px, cx, cy, s)
    paint_roof(px, rng)
    return px


# ---------------------------------------------------------------------------------------------- the crown

def crown_pedestal(path):
    stone, stone_light, stone_dark = (86, 86, 92, 255), (140, 140, 148, 255), (44, 44, 50, 255)
    gold, gold_light, gold_dark, gem = (246, 200, 70, 255), (255, 236, 150, 255), (176, 128, 34, 255), (210, 60, 70, 255)
    edge = (96, 66, 20, 255)
    w, h = 100, 70
    px = [[(0, 0, 0, 0)] * w for _ in range(h)]

    def block(x0, y0, x1, y1, c):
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
    block(x0, base - 10, x1, base, gold)
    block(x0, base - 10, x1, base - 9, gold_light)
    block(x0, base - 1, x1, base, gold_dark)
    for i, cx in enumerate((x0 + 2, 41, 50, 59, x1 - 2)):
        tip = 14 if i % 2 == 0 else 20
        for y in range(tip, base - 9):
            half = max(1, (y - tip) // 3 + 1) if i not in (1, 2, 3) else max(1, (y - tip) // 4 + 1)
            block(cx - half, y, cx + half, y, gold if y > tip + 1 else gold_light)
    block(48, base - 7, 52, base - 3, gem)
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
    write_png(os.path.join(LEVELS, 'TowerRoof.png'), enlarge(paint_map(), SCALE))
    with open(os.path.join(LEVELS, 'TowerRoof_layout.txt'), 'w', newline='\n') as f:
        f.write('# World units, measured from the middle of TowerRoof.png. Written by generate_roof_art.py.\n')
        f.write('map_width=%.4f\n' % MAP_WIDTH)
        f.write('outer_radius=%.4f\n' % (R_OUT * UNIT))
        f.write('inner_radius=%.4f\n' % (R_IN * UNIT))
        f.write('portal=%.4f,%.4f\n' % PORTAL_AT)
        f.write('crown=%.4f,%.4f\n' % CROWN_AT)
        f.write('dragon_rest=%.4f,%.4f\n' % DRAGON_REST_AT)
    crown_pedestal(os.path.join(PROPS, 'crown_pedestal.png'))
    print('Wrote', os.path.abspath(LEVELS))


if __name__ == '__main__':
    main()
