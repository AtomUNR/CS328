"""Pixel art for the Tower Summit level: three hooded acolytes, three hazards and the Ember Ward power-up.

Style rule: same family as the existing art (black outline, cream, greys, one accent colour, chunky pixels,
point filtered). The acolytes are palette swaps of the Hooded Summoner with their own accessories, so they
read as one family with the rest of the tower.

Run:  py Tools/Tiles/generate_summit_art.py      (from the project root)
"""
import importlib.util
import math
import os

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
spec = importlib.util.spec_from_file_location('g', os.path.join(HERE, 'generate_dragon_fire.py'))
g = importlib.util.module_from_spec(spec)
spec.loader.exec_module(g)

OUT_ENEMY = os.path.join(ROOT, 'Assets', 'Art', 'Enemies', 'Summit')
OUT_HAZARD = os.path.join(ROOT, 'Assets', 'Art', 'Hazards', 'Summit')
OUT_ITEM = os.path.join(ROOT, 'Assets', 'Art', 'Items')

K = (12, 12, 17, 255)
CREAM = (249, 228, 202, 255)
GREY = (91, 93, 108, 255)
DGREY = (51, 52, 64, 255)
CLEAR = (0, 0, 0, 0)
UP = 4                      # every sprite is drawn on a small grid and enlarged by this much


def save(folder, name, grid, up=UP):
    os.makedirs(folder, exist_ok=True)
    big = []
    for row in grid:
        line = [p for p in row for _ in range(up)]
        big.extend([list(line) for _ in range(up)])
    g.write_png(os.path.join(folder, name), big)
    print('wrote', os.path.join(folder, name), len(big[0]), 'x', len(big))


def blank(w, h):
    return [[CLEAR] * w for _ in range(h)]


def put(c, x, y, col):
    if 0 <= y < len(c) and 0 <= x < len(c[0]):
        c[y][x] = col


def outline(c):
    """Add a one cell black outline around every opaque cell."""
    h, w = len(c), len(c[0])
    add = []
    for y in range(h):
        for x in range(w):
            if c[y][x][3] == 0:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and c[ny][nx][3] > 0 and c[ny][nx] != K:
                        add.append((x, y))
                        break
    for x, y in add:
        c[y][x] = K


# ------------------------------------------------------------------------------------------ the acolytes

def base_grid():
    w, h, px = g.read_png(os.path.join(ROOT, 'Assets', 'Art', 'Enemies', 'BombSummoner', 'HoodedSummoner.png'))
    s, x0, y0 = 6.5, 117, 105
    gw, gh = 32, 45
    cmap = {(0, 0, 0): 'K', (249, 228, 202): 'C', (82, 80, 78): 'G', (51, 49, 47): 'D', (27, 27, 26): 'K'}
    cells = []
    for j in range(gh):
        row = []
        for i in range(gw):
            p = px[int(y0 + (j + .5) * s)][int(x0 + (i + .5) * s)]
            row.append('.' if p[3] == 0 else cmap.get(tuple(p[:3]), 'K'))
        cells.append(row)
    return cells


def paint(cells, robe, robe_dark, trim):
    """Turn the letter grid into colours. robe/robe_dark replace the greys, trim tints some of the cream."""
    cv = blank(len(cells[0]) + 12, len(cells) + 4)       # padding for accessories
    for j, row in enumerate(cells):
        for i, ch in enumerate(row):
            col = {'K': K, 'C': CREAM, 'G': robe, 'D': robe_dark}.get(ch)
            if col is not None:
                cv[j + 2][i + 6] = col
    return cv


def shift(cv, dx, dy):
    h, w = len(cv), len(cv[0])
    out = blank(w, h)
    for y in range(h):
        for x in range(w):
            if cv[y][x][3]:
                put(out, x + dx, y + dy, cv[y][x])
    return out


def under(back, front):
    for y in range(len(front)):
        for x in range(len(front[0])):
            if front[y][x][3]:
                back[y][x] = front[y][x]
    return back


def swirl(cv, cx, cy, rx, ry, a0, a1, col, hi):
    steps = 40
    for s in range(steps + 1):
        a = math.radians(a0 + (a1 - a0) * s / steps)
        x = round(cx + math.cos(a) * rx)
        y = round(cy + math.sin(a) * ry)
        put(cv, x, y, col if s % 5 else hi)


def gale(cells):
    teal, teal_d, teal_l = (70, 190, 178, 255), (38, 120, 120, 255), (190, 245, 235, 255)
    cv = paint(cells, teal_d, DGREY, teal)
    # wind scarf blowing off the shoulder + two swirls either side of the cloak
    for i in range(9):
        put(cv, 33 + i, 21 + int(math.sin(i * 0.9) * 1.6), teal)
        put(cv, 33 + i, 22 + int(math.sin(i * 0.9) * 1.6), teal_l if i % 3 == 0 else teal)
    swirl(cv, 4, 31, 4, 6, 100, 300, teal, teal_l)
    swirl(cv, 40, 33, 3, 5, -80, 120, teal, teal_l)
    swirl(cv, 38, 12, 3, 3, 20, 330, teal, teal_l)
    return cv


def echo(cells):
    vio, vio_d, vio_l = (150, 110, 210, 255), (96, 66, 150, 255), (222, 204, 252, 255)
    cv = paint(cells, vio_d, DGREY, vio)
    ghost = paint(cells, vio, vio, vio)
    # the afterimage: the whole figure again, shifted back and recoloured as a faint violet silhouette
    for y in range(len(ghost)):
        for x in range(len(ghost[0])):
            if ghost[y][x][3]:
                ghost[y][x] = vio_l if (x + y) % 2 == 0 else vio
    ghost = shift(ghost, -5, 2)
    outline(ghost)
    back = blank(len(cv[0]), len(cv))
    back = under(back, ghost)
    back = under(back, cv)
    # a rune on the brow
    for x, y in ((21, 9), (22, 8), (23, 9), (22, 10)):
        put(back, x, y, vio_l)
    return back


def frost(cells):
    ice, ice_d, ice_l = (110, 175, 236, 255), (62, 108, 178, 255), (214, 240, 255, 255)
    cv = paint(cells, ice_d, DGREY, ice)
    # crystal shards on each shoulder
    for sx, sy in ((10, 18), (36, 18)):
        for k, hgt in enumerate((5, 8, 5)):
            for t in range(hgt):
                put(cv, sx + k, sy - t - (0 if k != 1 else 1), ice_l if t == hgt - 1 or k == 0 else ice)
    # icicle fringe along the hem
    for x in range(14, 38, 3):
        for t in range(3 - (x % 2)):
            put(cv, x, 45 + t, ice if t else ice_l)
    # snow flecks
    for x, y in ((8, 10), (42, 14), (6, 36), (43, 30), (24, 2)):
        put(cv, x, y, ice_l)
    return cv


# ------------------------------------------------------------------------------------------ hazards and the power-up

def gust_vent():
    teal, teal_l = (70, 190, 178, 255), (190, 245, 235, 255)
    cv = blank(16, 16)
    for y in range(1, 15):
        for x in range(1, 15):
            cv[y][x] = GREY if (x + y) % 5 else DGREY
    for x in range(2, 14):
        cv[2][x] = CREAM
    # three arrows pointing right: the script rotates the sprite to the real push direction
    for k, ox in enumerate((3, 6, 9)):
        for t in range(4):
            put(cv, ox + t, 8 - t, teal if k else teal_l)
            put(cv, ox + t, 8 + t, teal if k else teal_l)
    outline(cv)
    for i in range(16):
        for j in (0, 15):
            put(cv, i, j, K)
            put(cv, j, i, K)
    return cv


def storm_rod():
    vio, vio_l = (150, 110, 210, 255), (240, 228, 255, 255)
    cv = blank(12, 26)
    for y in range(6, 22):                      # the pole
        for x in range(5, 8):
            cv[y][x] = GREY if x == 5 else CREAM if x == 6 else DGREY
    for y in range(22, 25):                     # the base
        for x in range(2, 10):
            cv[y][x] = GREY if y == 22 else DGREY
    for k in range(4):                          # the bolt on top
        put(cv, 6 + (k % 2), 1 + k * 1, vio_l if k % 2 == 0 else vio)
    for x, y in ((4, 3), (8, 3), (5, 5), (7, 5)):
        put(cv, x, y, vio)
    put(cv, 6, 0, vio_l)
    outline(cv)
    return cv


def gravity_well():
    vio, vio_d, vio_l = (150, 110, 210, 255), (84, 58, 132, 255), (222, 204, 252, 255)
    size = 24
    cv = blank(size, size)
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            dx, dy = x - c, y - c
            r = math.hypot(dx, dy)
            if r > 11.2:
                continue
            ang = math.atan2(dy, dx)
            if r < 3.0:
                col = K
            else:
                arm = (ang + r * 0.55) % (math.pi * 2 / 3)
                col = vio if arm < 0.5 else (vio_d if arm < 1.4 else DGREY)
                if r > 9.5:
                    col = GREY if arm < 1.0 else DGREY
            cv[y][x] = col
    put(cv, 12, 12, vio_l)
    put(cv, 11, 11, vio_l)
    outline(cv)
    return cv


def ember_ward():
    orange, orange_l = (240, 140, 50, 255), (255, 214, 120, 255)
    size = 16
    cv = blank(size, size + 3)
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            r = math.hypot(x - c, y - c + 1)
            if r <= 6.2:
                cv[y + 3][x] = orange_l if r < 3.0 else orange
    for x, y in ((7, 1), (8, 0), (8, 2), (7, 2)):  # a flame licking off the top
        put(cv, x, y, orange_l if y > 0 else orange)
    put(cv, 6, 5, CREAM)
    put(cv, 7, 5, CREAM)
    put(cv, 6, 6, CREAM)
    outline(cv)
    return cv


def ward_ring():
    orange = (255, 190, 90, 190)
    size = 22
    cv = blank(size, size)
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            r = math.hypot(x - c, y - c)
            if 9.0 <= r <= 10.6:
                cv[y][x] = orange
    return cv


def main():
    cells = base_grid()
    for name, fn in (('Gale_Acolyte', gale), ('Echo_Acolyte', echo), ('Frost_Acolyte', frost)):
        cv = fn(cells)
        outline(cv)
        save(OUT_ENEMY, name + '.png', cv)
    save(OUT_HAZARD, 'GustVent.png', gust_vent())
    save(OUT_HAZARD, 'StormRod.png', storm_rod())
    save(OUT_HAZARD, 'GravityWell.png', gravity_well())
    save(OUT_ITEM, 'EmberWard.png', ember_ward())
    save(OUT_ITEM, 'WardRing.png', ward_ring())


if __name__ == '__main__':
    main()
