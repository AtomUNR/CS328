"""
Placeholder scenery for the Tower Roof level (pure Python, standard library only).

  cloud_1.png, cloud_2.png, cloud_3.png   pale pixel-art clouds that float in the sky beyond the roof
  crown_pedestal.png                       the dais with a crown on it, in the middle of the roof

Everything is drawn at 20 pixels per tile to match the tile art. Replace any file with real art and the
Tower Roof scene keeps working (the scene builder only needs the file names).

Run:  py Tools/Tiles/generate_roof_art.py
Output: Assets/Art/Tiles/roof/
"""

import os
import struct
import zlib

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Art', 'Tiles', 'roof')

CLOUD_FILL = (222, 226, 238, 255)
CLOUD_SHADE = (188, 194, 214, 255)
CLOUD_LINE = (150, 156, 182, 255)

STONE = (86, 86, 92, 255)
STONE_LIGHT = (140, 140, 148, 255)
STONE_DARK = (44, 44, 50, 255)
GOLD = (246, 200, 70, 255)
GOLD_LIGHT = (255, 236, 150, 255)
GOLD_DARK = (176, 128, 34, 255)
GEM = (210, 60, 70, 255)


def write_png(path, px):
    h, w = len(px), len(px[0])
    raw = b''.join(b'\x00' + bytes(v for p in row for v in (p if p else (0, 0, 0, 0))) for row in px)

    def chunk(tag, data):
        c = struct.pack('>I', len(data)) + tag + data
        return c + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)

    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) +
                chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def canvas(w, h):
    return [[None] * w for _ in range(h)]


def blob(px, circles, fill, shade):
    """Union of circles (cx, cy, r). Lower half gets the shade colour."""
    h, w = len(px), len(px[0])
    lowest = max(cy for cx, cy, r in circles)
    for y in range(h):
        for x in range(w):
            if any((x - cx) ** 2 + (y - cy) ** 2 <= r * r for cx, cy, r in circles):
                px[y][x] = shade if y > lowest - 2 else fill


def outline(px, color):
    h, w = len(px), len(px[0])
    edge = []
    for y in range(h):
        for x in range(w):
            if px[y][x] is None:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if nx < 0 or ny < 0 or nx >= w or ny >= h or px[ny][nx] is None:
                    edge.append((x, y))
                    break
    for x, y in edge:
        px[y][x] = color


def cloud(circles, w, h, path):
    px = canvas(w, h)
    blob(px, circles, CLOUD_FILL, CLOUD_SHADE)
    outline(px, CLOUD_LINE)
    write_png(path, px)


def rect(px, x0, y0, x1, y1, color):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 0 <= y < len(px) and 0 <= x < len(px[0]):
                px[y][x] = color


def crown_pedestal(path):
    w, h = 100, 70
    px = canvas(w, h)
    # Rounded stone dais, 5 x 2 tiles, in the lower part of the image.
    for y in range(30, 68):
        for x in range(0, 100):
            dx = (x - 49.5) / 49.5
            dy = (y - 49) / 19.0
            if dx * dx + dy * dy <= 1.0:
                px[y][x] = STONE
    for y in range(30, 68):
        for x in range(0, 100):
            if px[y][x] is not None and y > 56:
                px[y][x] = STONE_DARK
            elif px[y][x] is not None and y < 40:
                px[y][x] = STONE_LIGHT
    outline(px, STONE_DARK)
    # The crown: band and five points, with a gem in the middle.
    x0, x1, base = 33, 67, 42
    rect(px, x0, base - 10, x1, base, GOLD)
    rect(px, x0, base - 10, x1, base - 9, GOLD_LIGHT)
    rect(px, x0, base - 1, x1, base, GOLD_DARK)
    for i, cx in enumerate((x0 + 2, 41, 50, 59, x1 - 2)):
        tip = 14 if i % 2 == 0 else 20
        for y in range(tip, base - 9):
            half = max(1, (y - tip) // 3 + 1) if i not in (1, 2, 3) else max(1, (y - tip) // 4 + 1)
            rect(px, cx - half, y, cx + half, y, GOLD if y > tip + 1 else GOLD_LIGHT)
    rect(px, 48, base - 7, 52, base - 3, GEM)
    outline_color = (96, 66, 20, 255)
    for y in range(h):
        for x in range(w):
            if px[y][x] in (GOLD, GOLD_LIGHT, GOLD_DARK, GEM):
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and px[ny][nx] is None:
                        px[ny][nx] = outline_color
    write_png(path, px)


def main():
    os.makedirs(OUT, exist_ok=True)
    cloud([(20, 24, 12), (40, 18, 15), (62, 24, 12), (30, 28, 12), (52, 28, 12)], 80, 40, os.path.join(OUT, 'cloud_1.png'))
    cloud([(14, 16, 9), (30, 13, 11), (46, 17, 9), (24, 19, 9)], 60, 28, os.path.join(OUT, 'cloud_2.png'))
    cloud([(24, 28, 14), (50, 20, 18), (78, 24, 15), (100, 30, 11), (40, 32, 14), (66, 32, 14)], 112, 46, os.path.join(OUT, 'cloud_3.png'))
    crown_pedestal(os.path.join(OUT, 'crown_pedestal.png'))
    print('Wrote', os.path.abspath(OUT))


if __name__ == '__main__':
    main()
