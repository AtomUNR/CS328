"""
Placeholder pixel-art dragon (pure Python, standard library only). Replace Assets/Art/Enemies/Dragon/Dragon.png
with real art whenever you like: the Dragon object uses whatever sprite is in that file.

Run:  py Tools/Dragon/generate_dragon.py
"""

import math
import os
import struct
import zlib

W, H = 64, 56
OUTLINE = (24, 10, 16, 255)
BODY = (178, 44, 38, 255)
BODY_DARK = (118, 26, 30, 255)
BELLY = (240, 160, 70, 255)
WING = (132, 34, 62, 255)
WING_BONE = (214, 80, 60, 255)
HORN = (236, 226, 196, 255)
EYE = (255, 222, 80, 255)
TEETH = (250, 246, 236, 255)
FIRE = (255, 150, 40, 255)

px = [[None for _ in range(W)] for _ in range(H)]


def put(x, y, c):
    if 0 <= x < W and 0 <= y < H:
        px[y][x] = c


def ellipse(cx, cy, rx, ry, c):
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                put(x, y, c)


def polygon(points, c):
    ys = [p[1] for p in points]
    for y in range(min(ys), max(ys) + 1):
        xs = []
        n = len(points)
        for i in range(n):
            (x1, y1), (x2, y2) = points[i], points[(i + 1) % n]
            if y1 == y2:
                continue
            if min(y1, y2) <= y < max(y1, y2):
                xs.append(x1 + (y - y1) * (x2 - x1) / (y2 - y1))
        xs.sort()
        for i in range(0, len(xs) - 1, 2):
            for x in range(int(round(xs[i])), int(round(xs[i + 1])) + 1):
                put(x, y, c)


def mirror(points):
    return [(W - 1 - x, y) for x, y in points]


def draw():
    # y grows downward in this canvas; flipped when saved so the sprite is upright in Unity.
    # Wings (behind the body)
    wing_l = [(20, 24), (1, 6), (5, 22), (2, 36), (11, 32), (14, 42), (22, 36)]
    polygon(wing_l, WING)
    polygon(mirror(wing_l), WING)
    for a, b in (((20, 24), (3, 8)), ((20, 26), (4, 24)), ((21, 30), (9, 34))):   # wing bones
        for t in range(0, 21):
            x = int(a[0] + (b[0] - a[0]) * t / 20)
            y = int(a[1] + (b[1] - a[1]) * t / 20)
            put(x, y, WING_BONE)
            put(W - 1 - x, y, WING_BONE)
    # Tail curling below
    ellipse(32, 52, 9, 3, BODY_DARK)
    # Body
    ellipse(32, 33, 14, 17, BODY)
    ellipse(32, 36, 8, 13, BELLY)
    for y in range(26, 46, 4):            # belly plates
        for x in range(26, 39):
            put(x, y, shade(BELLY, -30))
    # Feet and claws
    ellipse(21, 49, 5, 3, BODY_DARK)
    ellipse(43, 49, 5, 3, BODY_DARK)
    for x in (17, 20, 23, 40, 43, 46):
        put(x, 52, TEETH)
    # Head
    ellipse(32, 15, 12, 10, BODY)
    ellipse(32, 20, 7, 5, BODY_DARK)      # snout
    put(29, 20, OUTLINE); put(35, 20, OUTLINE)   # nostrils
    # Mouth with a glint of fire
    for x in range(26, 39):
        put(x, 24, OUTLINE)
    for x in (27, 30, 33, 36):
        put(x, 25, TEETH)
    for x in range(29, 36):
        put(x, 23, FIRE)
    # Horns
    horn_l = [(23, 9), (18, 0), (26, 6)]
    polygon(horn_l, HORN)
    polygon(mirror(horn_l), HORN)
    # Eyes
    for ex in (25, 38):
        for dx in range(3):
            for dy in range(2):
                put(ex + dx, 13 + dy, EYE)
        put(ex + 1, 13, OUTLINE)
    # Brow ridge
    for x in range(23, 29):
        put(x, 11, BODY_DARK)
    for x in range(35, 41):
        put(x, 11, BODY_DARK)


def shade(c, d):
    return tuple(max(0, min(255, v + d)) for v in c[:3]) + (255,)


def outline():
    out = [row[:] for row in px]
    for y in range(H):
        for x in range(W):
            if px[y][x] is None:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < W and 0 <= ny < H and px[ny][nx] is not None:
                        out[y][x] = OUTLINE
                        break
    return out


def write_png(path, rows):
    raw = b''
    for row in reversed(rows):                 # flip so up is up in Unity
        raw += b'\x00' + b''.join(bytes(c if c else (0, 0, 0, 0)) for c in row)

    def chunk(tag, data):
        c = struct.pack('>I', len(data)) + tag + data
        return c + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)

    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', W, H, 8, 6, 0, 0, 0)) + \
          chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    with open(path, 'wb') as f:
        f.write(png)


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    folder = os.path.join(here, '..', '..', 'Assets', 'Art', 'Enemies', 'Dragon')
    os.makedirs(folder, exist_ok=True)
    draw()
    write_png(os.path.join(folder, 'Dragon.png'), outline())
    print('wrote', os.path.join(folder, 'Dragon.png'))


if __name__ == '__main__':
    main()
