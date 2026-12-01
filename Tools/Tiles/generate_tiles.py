"""
Generates the 20x20 pixel tiles for the room-based levels (pure Python, standard library only).

Each biome gets its own strict palette so a room's mood reads at a glance against the black void:
  exterior  muted purples and dusty pinks (ruins)
  interior  slate blue with tan trim (the tower, floors 1-2)
  summit    stark monochrome grayscale (the top floor and the boss)
  rest      warm wood and crisp whites (the rest and shop area)

Floors are deliberately quiet (very little noise) so hazards, doors and characters stand out.

Run:  py Tools/Tiles/generate_tiles.py
Output: Assets/Art/Tiles/<biome>/<tile>.png
"""

import os
import random
import struct
import zlib

T = 20  # tile size in pixels

BIOMES = {
    #            floor            floor alt        wall             wall dark        trim             accent (doors/stairs)
    'exterior': ((92, 74, 96),   (89, 72, 93),   (54, 41, 70),    (38, 29, 52),    (185, 138, 154), (236, 208, 176)),
    'interior': ((44, 50, 82),   (42, 48, 79),   (28, 32, 58),    (18, 21, 40),    (200, 176, 140), (236, 220, 180)),
    'summit':   ((60, 60, 60),   (57, 57, 57),   (34, 34, 34),    (20, 20, 20),    (176, 176, 176), (232, 232, 232)),
    'rest':     ((142, 100, 62), (138, 97, 60),  (78, 56, 44),    (52, 37, 30),    (240, 236, 226), (255, 226, 150)),
}


def shade(c, d):
    return tuple(max(0, min(255, v + d)) for v in c)


def write_png(path, pixels):
    h = len(pixels)
    w = len(pixels[0])
    raw = b''.join(b'\x00' + bytes(v for px in row for v in (px + (255,) if len(px) == 3 else px)) for row in pixels)

    def chunk(tag, data):
        c = struct.pack('>I', len(data)) + tag + data
        return c + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)

    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + \
          chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    with open(path, 'wb') as f:
        f.write(png)


def blank(color):
    return [[color for _ in range(T)] for _ in range(T)]


def floor_tile(base, alt, seed, paver):
    rng = random.Random(seed)
    px = blank(base)
    for _ in range(5):                      # very sparse specks keep the floor quiet
        x, y = rng.randrange(T), rng.randrange(T)
        px[y][x] = shade(base, rng.choice((-6, 6)))
    if paver:                               # faint paver seams on two edges
        seam = shade(alt, -5)
        for i in range(T):
            px[T - 1][i] = seam
            px[i][T - 1] = seam
    return px


def wall_tile(wall, dark, trim, top):
    px = blank(wall)
    for y in range(T):                      # brick courses
        if y % 7 == 6:
            for x in range(T):
                px[y][x] = dark
        else:
            off = 0 if (y // 7) % 2 == 0 else 5
            for x in range(T):
                if (x + off) % 10 == 9:
                    px[y][x] = dark
    if top:                                 # lit top edge so the wall reads as a wall
        for x in range(T):
            px[0][x] = trim
            px[1][x] = shade(trim, -30)
    return px


def door_tile(floor, accent):
    px = blank(shade(floor, 10))
    for i in range(T):                      # bright frame so doorways are obvious
        for k in (0, 1):
            px[k][i] = accent
            px[T - 1 - k][i] = accent
            px[i][k] = accent
            px[i][T - 1 - k] = accent
    return px


def stairs_tile(floor, accent):
    px = blank(shade(floor, 6))
    for row, y in enumerate((5, 10, 15)):   # three chevrons pointing up
        half = 6 - row * 1
        for dx in range(-half, half + 1):
            yy = y + abs(dx) // 2
            if 0 <= yy < T:
                px[yy][10 + dx] = accent
                if yy + 1 < T:
                    px[yy + 1][10 + dx] = shade(accent, -60)
    return px


def pit_tile():
    return blank((0, 0, 0))


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    out = os.path.join(here, '..', '..', 'Assets', 'Art', 'Tiles')
    for biome, (floor, alt, wall, dark, trim, accent) in BIOMES.items():
        folder = os.path.join(out, biome)
        os.makedirs(folder, exist_ok=True)
        tiles = {
            'floor_a': floor_tile(floor, alt, 1, True),
            'floor_b': floor_tile(alt, floor, 2, True),
            'wall': wall_tile(wall, dark, trim, False),
            'wall_top': wall_tile(wall, dark, trim, True),
            'door': door_tile(floor, accent),
            'stairs': stairs_tile(floor, accent),
            'pit': pit_tile(),
        }
        for name, px in tiles.items():
            write_png(os.path.join(folder, name + '.png'), px)
        print(biome, 'ok:', ', '.join(tiles))


if __name__ == '__main__':
    main()
