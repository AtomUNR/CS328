"""
Paints the Tower Roof level (pure Python, standard library only), the same way First Level is made:
one big painted background image, with the collisions and characters added on top in the scene.

Writes, to Assets/Art/Levels/:
  TowerRoof.png             the roof, 1536 x 864 (a 32 x 18 tile layout, 48 px per tile)
  TowerRoof_collision.txt   the same layout as text, one character per tile:
                              '#' solid (battlements, cliff rim)   '.' floor   ' ' open sky
and to Assets/Art/Levels/TowerRoof/:
  crown_pedestal.png        the crown on its dais (placed on top of the roof as an object)

TowerRoofBuilder.cs (Tools > Battle Tower > Rebuild Tower Roof scene) turns the '#' tiles into colliders, so
change the layout tables below, run this, then rebuild the scene and the collisions follow the picture.

The layout comes from the level sketch: a stepped, battlemented wall across the back that rises toward the
middle (where the dragon sits), a ragged cliff edge on the right, open sky and clouds around the outside.

Run:  py Tools/Tiles/generate_roof_art.py
"""

import os
import random
import struct
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
LEVELS = os.path.join(HERE, '..', '..', 'Assets', 'Art', 'Levels')
PROPS = os.path.join(LEVELS, 'TowerRoof')

W, H = 32, 18          # tiles
T = 12                 # pixels per tile in the base drawing
SCALE = 4              # the base drawing is enlarged 4x (nearest) for the final 48 px per tile
LAST_ROOF_COLUMN = 26  # columns beyond this are open sky

# Row (counted from the top) of the back wall's top edge, for each column. The wall is two rows thick, so the
# floor starts two rows lower.
WALL_TOP = [
    5, 5, 5, 4, 4, 4, 3, 3,
    3, 2, 2, 2, 1, 1, 1, 1,
    1, 1, 1, 1, 1, 1, 1, 2,
    2, 2, 2, 3, 3, 3, 3, 3,
]

# Last floor column + 1 on each row (counted from the top): the cliff edge. Rows 0 and 1 have no floor.
EDGE = [-1, -1, 26, 26, 27, 28, 28, 27, 28, 26, 27, 28, 27, 26, 26, 26, 26, 26]

# Where things go, in tiles from the middle of the room (x right, y up). The builder uses the same numbers.
PORTAL_AT = (1.5, -3.5)

SKY_TOP = (46, 68, 114)
SKY_BOTTOM = (122, 154, 200)
CLOUD = (234, 238, 248)
CLOUD_SHADE = (196, 204, 226)
FLOOR = (54, 56, 88)
FLOOR_ALT = (50, 52, 82)
MORTAR = (40, 42, 68)
FLOOR_SHADOW = (38, 40, 64)
WALL = (190, 164, 128)
WALL_FACE = (166, 140, 108)
WALL_LIGHT = (232, 212, 176)
WALL_MORTAR = (138, 114, 88)
WALL_DARK = (96, 78, 66)
RUNE = (118, 104, 112)
FLAME = (70, 190, 255)
FLAME_CORE = (214, 246, 255)
SCONCE = (92, 82, 78)


def layout():
    """Returns (wall, floor): two H x W grids of booleans."""
    wall = [[False] * W for _ in range(H)]
    floor = [[False] * W for _ in range(H)]
    for x in range(LAST_ROOF_COLUMN + 1):
        top = WALL_TOP[x]
        for row in range(top, H - 1):
            if row < top + 2:
                merlon = (x // 2) % 2 == 0           # battlements: the top row on every other pair of columns
                if row == top and not merlon:
                    continue
                wall[row][x] = True
            elif 1 <= x <= EDGE[row] - 1:
                floor[row][x] = True
    # Anything touching the floor that is not floor is a solid rim (so nobody walks off the roof).
    for row in range(H):
        for x in range(W):
            if floor[row][x] or wall[row][x]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, row + dy
                if 0 <= nx < W and 0 <= ny < H and floor[ny][nx]:
                    wall[row][x] = True
                    break
    return wall, floor


# ---------------------------------------------------------------------------------------------- drawing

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


def paint_sky(px, rng):
    h, w = len(px), len(px[0])
    for y in range(h):
        row_color = lerp(SKY_TOP, SKY_BOTTOM, y / (h - 1))
        for x in range(w):
            px[y][x] = row_color
    # Dithered bands so the sky does not look like a smooth gradient.
    for y in range(2, h - 2, 18):
        for x in range(w):
            if (x + y) % 2 == 0:
                px[y][x] = shade(px[y][x], 5)

    def cloud(cx, cy, scale):
        circles = [(-14, 3, 7), (-5, -1, 9), (6, 0, 10), (16, 3, 7), (0, 5, 8), (-8, 5, 7), (9, 5, 7)]
        for dy in range(-14, 12):
            for dx in range(-26, 28):
                for (ox, oy, r) in circles:
                    rx, ry = r * scale, r * scale
                    if ((dx - ox * scale) / rx) ** 2 + ((dy - oy * scale) / ry) ** 2 <= 1.0:
                        x, y = int(cx + dx), int(cy + dy)
                        if 0 <= x < w and 0 <= y < h:
                            px[y][x] = CLOUD_SHADE if dy > 3 * scale else CLOUD
                        break

    # From the sketch: top left, left, top right; plus two beyond the cliff.
    for cx, cy, s in ((66, 20, 0.8), (26, 54, 0.55), (288, 12, 1.0), (350, 76, 0.6), (362, 168, 0.5)):
        cloud(cx, cy, s)


def paint_floor_cell(px, x0, y0, tx, ty, rng):
    for y in range(T):
        for x in range(T):
            c = FLOOR if ((tx + ty) % 3) else FLOOR_ALT
            if y % 6 == 5:
                c = MORTAR
            elif (x + (6 if (y // 6) % 2 else 0)) % 12 == 11:
                c = MORTAR
            elif rng.random() < 0.04:
                c = shade(c, rng.choice((-5, 5)))
            px[y0 + y][x0 + x] = c


def paint_wall_cell(px, x0, y0, above_open, right_open, left_open, rng):
    for y in range(T):
        for x in range(T):
            c = WALL if above_open else WALL_FACE
            if y % 6 == 5:
                c = WALL_MORTAR
            elif (x + (6 if (y // 6) % 2 else 0)) % 12 == 11:
                c = WALL_MORTAR
            if above_open and y < 3:
                c = WALL_LIGHT
            if right_open and x >= T - 2:
                c = WALL_DARK
            if left_open and x < 1:
                c = WALL_LIGHT
            px[y0 + y][x0 + x] = c


def torch(px, cx, cy):
    """A wall sconce with a blue flame, in the style of the tower interior."""
    for y in range(6, 11):
        for x in range(-1, 2):
            px[cy + y][cx + x] = SCONCE
    for y, half in ((-3, 0), (-2, 1), (-1, 1), (0, 2), (1, 2), (2, 1), (3, 1), (4, 0)):
        for x in range(-half, half + 1):
            px[cy + y + 3][cx + x] = FLAME
    for y in range(0, 5):
        px[cy + y + 2][cx] = FLAME_CORE


def paint_map(wall, floor):
    rng = random.Random(7)
    w, h = W * T, H * T
    px = [[(0, 0, 0)] * w for _ in range(h)]
    paint_sky(px, rng)

    def is_wall(x, r):
        return 0 <= x < W and 0 <= r < H and wall[r][x]

    for r in range(H):
        for x in range(W):
            x0, y0 = x * T, r * T
            if floor[r][x]:
                paint_floor_cell(px, x0, y0, x, r, rng)
            elif wall[r][x]:
                paint_wall_cell(px, x0, y0, not is_wall(x, r - 1) and not floor[r - 1][x] if r > 0 else True,
                                x + 1 >= W or not (is_wall(x + 1, r) or floor[r][x + 1]),
                                x == 0 or not (is_wall(x - 1, r) or floor[r][x - 1]), rng)

    # The floor right under a wall sits in shadow.
    for r in range(1, H):
        for x in range(W):
            if floor[r][x] and (is_wall(x, r - 1)):
                for y in range(4):
                    for xx in range(T):
                        px[r * T + y][x * T + xx] = shade(px[r * T + y][x * T + xx], -10 + y * 2)

    # Torches on the back wall, away from the dragon's spot.
    for tx in (4, 9, 24):
        r = WALL_TOP[tx] + 1
        if wall[r][tx] and wall[r][tx] is True:
            torch(px, tx * T + T // 2, r * T + 1)

    # A faint rune circle where the portal sits (the portal itself is an object on top).
    pcx = int((W / 2 + PORTAL_AT[0]) * T)
    pcy = int((H / 2 - PORTAL_AT[1]) * T)
    for y in range(-30, 31):
        for x in range(-34, 35):
            d = ((x / 34.0) ** 2 + (y / 30.0) ** 2) ** 0.5
            if (0.93 <= d <= 1.0 or 0.62 <= d <= 0.67) and 0 <= pcx + x < w and 0 <= pcy + y < h:
                if floor[(pcy + y) // T][(pcx + x) // T]:
                    px[pcy + y][pcx + x] = RUNE
    return px


def enlarge(px, k):
    out = []
    for row in px:
        big = [p for p in row for _ in range(k)]
        for _ in range(k):
            out.append(big)
    return out


# ---------------------------------------------------------------------------------------------- the crown

def crown_pedestal(path):
    stone, stone_light, stone_dark = (86, 86, 92, 255), (140, 140, 148, 255), (44, 44, 50, 255)
    gold, gold_light, gold_dark, gem = (246, 200, 70, 255), (255, 236, 150, 255), (176, 128, 34, 255), (210, 60, 70, 255)
    edge = (96, 66, 20, 255)
    w, h = 100, 70
    px = [[(0, 0, 0, 0)] * w for _ in range(h)]

    def rect(x0, y0, x1, y1, c):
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
    rect(x0, base - 10, x1, base, gold)
    rect(x0, base - 10, x1, base - 9, gold_light)
    rect(x0, base - 1, x1, base, gold_dark)
    for i, cx in enumerate((x0 + 2, 41, 50, 59, x1 - 2)):
        tip = 14 if i % 2 == 0 else 20
        for y in range(tip, base - 9):
            half = max(1, (y - tip) // 3 + 1) if i not in (1, 2, 3) else max(1, (y - tip) // 4 + 1)
            rect(cx - half, y, cx + half, y, gold if y > tip + 1 else gold_light)
    rect(48, base - 7, 52, base - 3, gem)
    snapshot = [row[:] for row in px]
    for y in range(h):
        for x in range(w):
            if snapshot[y][x][3] == 0:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and snapshot[ny][nx] in (gold, gold_light, gold_dark, gem):
                        px[y][x] = edge
                        break
    write_png(path, px)


def main():
    os.makedirs(PROPS, exist_ok=True)
    wall, floor = layout()
    write_png(os.path.join(LEVELS, 'TowerRoof.png'), enlarge(paint_map(wall, floor), SCALE))
    with open(os.path.join(LEVELS, 'TowerRoof_collision.txt'), 'w', newline='\n') as f:
        for r in range(H):
            f.write(''.join('#' if wall[r][x] else ('.' if floor[r][x] else ' ') for x in range(W)) + '\n')
    crown_pedestal(os.path.join(PROPS, 'crown_pedestal.png'))
    print('Wrote', os.path.abspath(LEVELS))


if __name__ == '__main__':
    main()
