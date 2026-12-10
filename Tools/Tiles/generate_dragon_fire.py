"""
Makes the dragon boss's "shoots fire into the air" animation (pure Python, standard library only).

Reads the boss picture Tools/Tiles/source/dragon.png, shrinks it to a clean pixel-art grid, then builds 10 frames:
the three heads rear back, flames build up out of all three mouths into tall plumes, then die away.

Writes to Assets/Art/Enemies/Dragon/:
  Dragon_Idle.png                    the dragon standing still (same canvas size as the fire frames)
  Dragon_Fire_00.png .. _09.png      the animation, one picture per frame (Dragon_Fire_00 is the idle pose)
  Dragon_Fire_Sheet.png              all frames side by side (for looking at, not used by the game)

Play them in the game with the BossFireAnimation component (Assets/Scripts/Enemies/BossFireAnimation.cs).

Run:  py Tools/Tiles/generate_dragon_fire.py
"""

import math
import os
import random
import struct
import sys
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, 'source', 'dragon.png')
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Art', 'Enemies', 'Dragon')

SHRINK = 7          # source pixels per output pixel (the source art is chunky, so this keeps it crisp)
CELL = 2            # output pixels per "art pixel" (the source blocks are about 14 px = 2 output pixels)
PAD_TOP = 130       # empty space added above the dragon for the flames
PAD_SIDE = 10

OUTLINE = (12, 12, 17, 255)
CREAM = (254, 246, 233, 255)
GREY = (91, 93, 108, 255)
FIRE_CORE = (255, 246, 214, 255)
FIRE_YELLOW = (255, 214, 70, 255)
FIRE_ORANGE = (255, 140, 30, 255)
FIRE_RED = (214, 60, 30, 255)
GLOW = (255, 170, 60, 255)


def read_png(path):
    d = open(path, 'rb').read()
    p, idat, pal = 8, b'', None
    while p < len(d):
        n, = struct.unpack('>I', d[p:p + 4])
        t, c = d[p + 4:p + 8], d[p + 8:p + 8 + n]
        p += 12 + n
        if t == b'IHDR':
            w, h, bd, ct = struct.unpack('>IIBB', c[:10])
        elif t == b'IDAT':
            idat += c
        elif t == b'PLTE':
            pal = c
    raw = zlib.decompress(idat)
    ch = {0: 1, 2: 3, 3: 1, 4: 2, 6: 4}[ct]
    stride = w * ch
    out, prev, pos = [], bytearray(stride), 0
    for _ in range(h):
        f = raw[pos]
        line = bytearray(raw[pos + 1:pos + 1 + stride])
        pos += 1 + stride
        for i in range(stride):
            a = line[i - ch] if i >= ch else 0
            b = prev[i]
            c2 = prev[i - ch] if i >= ch else 0
            if f == 1:
                line[i] = (line[i] + a) & 255
            elif f == 2:
                line[i] = (line[i] + b) & 255
            elif f == 3:
                line[i] = (line[i] + ((a + b) >> 1)) & 255
            elif f == 4:
                pa, pb, pc = abs(b - c2), abs(a - c2), abs(a + b - 2 * c2)
                line[i] = (line[i] + (a if pa <= pb and pa <= pc else (b if pb <= pc else c2))) & 255
        prev = line
        row = []
        for x in range(w):
            if ct == 6:
                row.append(tuple(line[x * 4:x * 4 + 4]))
            elif ct == 2:
                row.append(tuple(line[x * 3:x * 3 + 3]) + (255,))
            elif ct == 3:
                i = line[x]
                row.append(tuple(pal[i * 3:i * 3 + 3]) + (255,))
            else:
                row.append((line[x],) * 3 + (255,))
        out.append(row)
    return w, h, out


def write_png(path, px):
    h, w = len(px), len(px[0])
    raw = b''.join(b'\x00' + bytes(v for p in row for v in p) for row in px)

    def chunk(tag, data):
        c = struct.pack('>I', len(data)) + tag + data
        return c + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)

    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) +
                chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def snap(p):
    """Clean up the source's compression noise: every pixel becomes transparent, outline, cream or grey."""
    if p[3] < 128:
        return (0, 0, 0, 0)
    best, bd = None, 1e9
    for c in (OUTLINE, CREAM, GREY):
        d = sum((p[i] - c[i]) ** 2 for i in range(3))
        if d < bd:
            best, bd = c, d
    return best


def load_dragon():
    w, h, px = read_png(SOURCE)
    ow, oh = w // SHRINK, h // SHRINK
    small = [[snap(px[min(h - 1, y * SHRINK + SHRINK // 2)][min(w - 1, x * SHRINK + SHRINK // 2)]) for x in range(ow)]
             for y in range(oh)]
    canvas_w, canvas_h = ow + PAD_SIDE * 2, oh + PAD_TOP
    cv = [[(0, 0, 0, 0)] * canvas_w for _ in range(canvas_h)]
    for y in range(oh):
        for x in range(ow):
            cv[y + PAD_TOP][x + PAD_SIDE] = small[y][x]
    return cv


# Where things are on the canvas (x, y), found by looking at the picture. y is measured on the padded canvas.
def at(x, y):
    return x + PAD_SIDE, y + PAD_TOP


HEADS = [
    # name, region x0, x1 (canvas), the row where the head meets its neck, flame start, direction (-1 left, 0 up, 1 right), length, width
    ('left', *[PAD_SIDE + v for v in (4, 66)], PAD_TOP + 76, at(16, 78), -1, 34, 5),
    ('centre', PAD_SIDE + 68, PAD_SIDE + 127, PAD_TOP + 58, at(97, 6), 0, 50, 7),
    ('right', PAD_SIDE + 120, PAD_SIDE + 192, PAD_TOP + 70, at(168, 64), 1, 34, 5),
]


def lean_back(base, d):
    """Each head rises d pixels (rears back); the neck just below it stretches to follow."""
    cv = [row[:] for row in base]
    if d <= 0:
        return cv, 0
    for name, x0, x1, cut, start, direction, length, width in HEADS:
        for x in range(x0, x1):
            for y in range(cut):
                cv[y][x] = (0, 0, 0, 0)
            for y in range(cut):
                if y - d >= 0 and base[y][x][3]:
                    cv[y - d][x] = base[y][x]
            if base[cut][x][3]:
                for y in range(cut - d, cut):
                    cv[y][x] = base[cut][x]
    return cv, d


def hash01(a, b, c):
    r = random.Random(a * 7919 + b * 104729 + c * 1299709)
    return r.random()


def flame(cv, frame, idx, start, direction, length_cells, width_cells, rise):
    """One plume of fire rising from `start`, drawn in 2-pixel cells over the dragon (outlined like the art)."""
    if length_cells <= 0:
        return
    sx, sy = start
    sy -= rise
    cells = {}
    for k in range(length_cells + 1):
        t = k / float(length_cells)
        taper = (1.0 - t ** 1.3) * (0.55 + 0.45 * min(1.0, k / 4.0))
        hw = max(0.0, (width_cells * taper) + (hash01(frame, idx, k) - 0.5) * 1.6)
        sway = (hash01(frame, idx, k + 50) - 0.5) * 2.2 * min(1.0, k / 6.0)
        bend = direction * min(k, 12) * 0.55 * (1.0 - min(1.0, k / 30.0) * 0.4)
        ax = bend + sway
        for cx in range(int(math.floor(ax - hw)), int(math.ceil(ax + hw)) + 1):
            off = abs(cx - ax) / max(hw, 0.5)
            if off > 1.0 and k > 0:
                continue
            if k > length_cells * 0.82:
                col = FIRE_RED if off > 0.35 or t > 0.93 else FIRE_ORANGE
            elif off < 0.28 and t < 0.75:
                col = FIRE_CORE
            elif off < 0.62:
                col = FIRE_YELLOW
            else:
                col = FIRE_ORANGE
            cells[(cx, k)] = col
    # sparks drifting off the tip
    for s in range(int(length_cells / 6)):
        k = length_cells + 2 + int(hash01(frame, idx, 200 + s) * 9)
        cx = int((hash01(frame, idx, 300 + s) - 0.5) * 14) + int(direction * 6)
        cells[(cx, k)] = FIRE_ORANGE if s % 2 else FIRE_YELLOW

    def paint(cx, k, col, over_art):
        for dy in range(CELL):
            for dx in range(CELL):
                x, y = sx + cx * CELL + dx, sy - k * CELL - dy
                if 0 <= y < len(cv) and 0 <= x < len(cv[0]) and (over_art or cv[y][x][3] == 0):
                    cv[y][x] = col

    for (cx, k), col in cells.items():                 # the outline first, around every flame cell
        for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (cx + ox, k + oy) not in cells:
                paint(cx + ox, k + oy, OUTLINE, False)
    for (cx, k), col in cells.items():
        paint(cx, k, col, True)


# (rise of the heads in pixels, flame length as a fraction, flame width as a fraction)
TIMELINE = [(0, 0.0, 1.0), (4, 0.08, 0.6), (8, 0.3, 0.8), (8, 0.62, 1.0), (6, 0.9, 1.0),
            (6, 1.0, 1.0), (6, 1.0, 1.0), (4, 0.78, 0.8), (2, 0.42, 0.6), (0, 0.14, 0.4)]


def make_frames():
    base = load_dragon()
    frames = []
    for i, (rise, grow, wide) in enumerate(TIMELINE):
        cv, _ = lean_back(base, rise)
        for idx, (name, x0, x1, cut, start, direction, length, width) in enumerate(HEADS):
            flame(cv, i, idx, start, direction, int(length * grow), max(1, int(round(width * wide))), rise)
        frames.append(cv)
    return base, frames


def main():
    os.makedirs(OUT, exist_ok=True)
    base, frames = make_frames()
    write_png(os.path.join(OUT, 'Dragon_Idle.png'), base)
    for i, f in enumerate(frames):
        write_png(os.path.join(OUT, 'Dragon_Fire_%02d.png' % i), f)
    h, w = len(frames[0]), len(frames[0][0])
    cols = 5
    rows = (len(frames) + cols - 1) // cols
    sheet = [[(0, 0, 0, 0)] * (w * cols) for _ in range(h * rows)]
    for i, f in enumerate(frames):
        ox, oy = (i % cols) * w, (i // cols) * h
        for y in range(h):
            sheet[oy + y][ox:ox + w] = f[y]
    write_png(os.path.join(OUT, 'Dragon_Fire_Sheet.png'), sheet)
    print('Wrote %d frames of %dx%d to %s' % (len(frames), w, h, os.path.abspath(OUT)))


if __name__ == '__main__':
    main()
