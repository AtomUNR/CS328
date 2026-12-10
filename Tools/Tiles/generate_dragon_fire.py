"""
Makes the dragon boss's "shoots fire into the air" animation (pure Python, standard library only).

Reads the boss picture Tools/Tiles/source/dragon.png, shrinks it to a clean pixel-art grid, then builds 11 frames:
the three heads rear back, a fireball swells in each mouth, then the three fireballs are spat up into the sky.

Writes to Assets/Art/Enemies/Dragon/:
  Dragon_Idle.png                    the dragon standing still (same canvas size as the fire frames)
  Dragon_Fire_00.png .. _10.png      the animation, one picture per frame (Dragon_Fire_00 is the idle pose)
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
PAD_TOP = 210       # empty space added above the dragon for the fireballs to fly into
PAD_SIDE = 70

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


# Each head: name, x range on the canvas, the row where the head meets its neck, the MOUTH (where the fireball forms),
# the direction the fireball flies (-1 up-left, 0 straight up, 1 up-right), and two unused spare slots.
HEADS = [
    ('left', PAD_SIDE + 4, PAD_SIDE + 66, PAD_TOP + 76, at(17, 77), -1, 0, 0),
    ('centre', PAD_SIDE + 68, PAD_SIDE + 127, PAD_TOP + 58, at(98, 54), 0, 0, 0),
    ('right', PAD_SIDE + 120, PAD_SIDE + 192, PAD_TOP + 70, at(176, 66), 1, 0, 0),
]


def lean_back(base, d):
    """Each head rises d pixels (rears back); the neck just below it stretches to follow."""
    cv = [row[:] for row in base]
    if d <= 0:
        return cv, 0
    for name, x0, x1, cut, start, direction, _a, _b in HEADS:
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


def fireball(cv, frame, idx, start, direction, rise, radius, travel, tail):
    """A fireball of the given radius (in 2-pixel cells) `travel` pixels from the mouth, flying up (and a little
    sideways for the outer heads), with a tapering tail of flame behind it. Outlined like the rest of the art."""
    sx, sy = start
    sy -= rise
    vx, vy = direction * 0.38, 1.0
    norm = math.hypot(vx, vy)
    vx, vy = vx / norm, vy / norm
    bx, by = vx * travel / CELL, vy * travel / CELL          # ball centre in cells, y up
    cells = {}

    def put(cx, cy, col):
        cells[(int(round(cx)), int(round(cy)))] = col

    r = radius
    for k in range(int(tail), 0, -1):                        # the tail first, so the ball paints over it
        t = k / float(tail)
        rr = r * (1.0 - t) * 0.95 + 0.4
        col = FIRE_RED if t > 0.72 else FIRE_ORANGE
        tx, ty = bx - vx * k * 1.5, by - vy * k * 1.5
        for dy in range(-int(rr) - 1, int(rr) + 2):
            for dx in range(-int(rr) - 1, int(rr) + 2):
                if dx * dx + dy * dy <= rr * rr + hash01(frame, idx, k * 31 + dx * 7 + dy) * 1.2:
                    put(tx + dx, ty + dy, col)
    for dy in range(-int(r) - 2, int(r) + 3):
        for dx in range(-int(r) - 2, int(r) + 3):
            d = math.hypot(dx, dy)
            wobble = (hash01(frame, idx, dx * 13 + dy * 5 + 900) - 0.5) * 0.9
            if d <= r + wobble:
                f = d / max(r, 0.5)
                col = FIRE_CORE if f < 0.4 else (FIRE_YELLOW if f < 0.75 else FIRE_ORANGE)
                put(bx + dx, by + dy, col)
    for s_ in range(int(r)):                                 # a few sparks around it
        a = hash01(frame, idx, 400 + s_) * 6.28
        d = r + 2 + hash01(frame, idx, 500 + s_) * 3
        put(bx + math.cos(a) * d - vx * 3, by + math.sin(a) * d - vy * 3, FIRE_YELLOW if s_ % 2 else FIRE_ORANGE)

    def paint(cx, cy, col, over_art):
        for dy in range(CELL):
            for dx in range(CELL):
                x, y = sx + cx * CELL + dx, sy - cy * CELL - dy
                if 0 <= y < len(cv) and 0 <= x < len(cv[0]) and (over_art or cv[y][x][3] == 0):
                    cv[y][x] = col

    for (cx, cy) in cells:                                    # the outline first, around every cell
        for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (cx + ox, cy + oy) not in cells:
                paint(cx + ox, cy + oy, OUTLINE, False)
    for (cx, cy), col in cells.items():
        paint(cx, cy, col, True)


# (how far the heads rear back in pixels, fireball radius in cells, pixels travelled from the mouth, tail length)
TIMELINE = [(0, 0, 0, 0), (3, 1.8, 0, 0), (6, 3.2, 0, 0), (8, 4.6, 0, 0), (8, 6.0, 14, 6),
            (6, 6.0, 44, 12), (5, 5.6, 84, 14), (3, 5.0, 124, 14), (2, 4.2, 160, 11), (1, 3.0, 192, 7), (0, 0, 0, 0)]


def make_frames():
    base = load_dragon()
    frames = []
    for i, (rise, radius, travel, tail) in enumerate(TIMELINE):
        cv, _ = lean_back(base, rise)
        if radius > 0:
            for idx, (name, x0, x1, cut, start, direction, _a, _b) in enumerate(HEADS):
                fireball(cv, i, idx, start, direction, rise, radius, travel, tail)
        frames.append(cv)
    return base, frames


def main():
    os.makedirs(OUT, exist_ok=True)
    base, frames = make_frames()
    write_png(os.path.join(OUT, 'Dragon_Idle.png'), base)
    for i, f in enumerate(frames):
        write_png(os.path.join(OUT, 'Dragon_Fire_%02d.png' % i), f)
    h, w = len(frames[0]), len(frames[0][0])
    cols = 4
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
