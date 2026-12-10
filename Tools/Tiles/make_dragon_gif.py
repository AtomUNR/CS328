"""
Saves a looping GIF preview of the dragon's fire animation (pure Python, standard library only).
Run after generate_dragon_fire.py:   py Tools/Tiles/make_dragon_gif.py
Writes docs/dragon_fire_preview.gif
"""
import os
import struct
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_dragon_fire as gen

BACKGROUND = (28, 36, 70, 255)
ZOOM = 3
DELAY_CS = 10          # hundredths of a second per frame
HOLD_CS = 80           # extra pause on the last frame before it loops


def lzw(indices, min_bits):
    clear, end = 1 << min_bits, (1 << min_bits) + 1
    out, cur, nbits = bytearray(), 0, 0
    code_size = min_bits + 1
    table = {}
    nxt = end + 1

    def emit(code):
        nonlocal cur, nbits
        cur |= code << nbits
        nbits += code_size
        while nbits >= 8:
            out.append(cur & 255)
            cur >>= 8
            nbits -= 8

    emit(clear)
    prefix = None
    for k in indices:
        if prefix is None:
            prefix = k
            continue
        key = (prefix << 8) | k
        if key in table:
            prefix = table[key]
        else:
            emit(prefix)
            if nxt < 4096:
                table[key] = nxt
                nxt += 1
                if nxt - 1 == (1 << code_size) and code_size < 12:
                    code_size += 1
            else:
                emit(clear)
                table, nxt, code_size = {}, end + 1, min_bits + 1
            prefix = k
    if prefix is not None:
        emit(prefix)
    emit(end)
    if nbits:
        out.append(cur & 255)
    return bytes(out)


def main():
    _, frames = gen.make_frames()
    h, w = len(frames[0]), len(frames[0][0])
    flat = []
    for f in frames:
        rows = []
        for row in f:
            r = [p if p[3] == 255 else BACKGROUND for p in row]
            r = [p for p in r for _ in range(ZOOM)]
            rows.extend([r] * ZOOM)
        flat.append(rows)
    colors = sorted({p[:3] for rows in flat for r in rows for p in set(r)})
    if len(colors) > 256:
        raise SystemExit('too many colours: %d' % len(colors))
    index = {c: i for i, c in enumerate(colors)}
    bits = max(2, (len(colors) - 1).bit_length())
    palette = b''.join(bytes(c) for c in colors) + bytes(3 * ((1 << bits) - len(colors)))
    W, H = w * ZOOM, h * ZOOM
    g = bytearray(b'GIF89a' + struct.pack('<HHBBB', W, H, 0x80 | (bits - 1), 0, 0) + palette)
    g += b'\x21\xff\x0bNETSCAPE2.0\x03\x01\x00\x00\x00'
    for i, rows in enumerate(flat):
        delay = DELAY_CS + (HOLD_CS if i == len(flat) - 1 else 0)
        g += b'\x21\xf9\x04\x00' + struct.pack('<H', delay) + b'\x00\x00'
        g += b'\x2c' + struct.pack('<HHHHB', 0, 0, W, H, 0) + bytes([bits])
        data = lzw([index[p[:3]] for r in rows for p in r], bits)
        for j in range(0, len(data), 255):
            block = data[j:j + 255]
            g += bytes([len(block)]) + block
        g += b'\x00'
    g += b'\x3b'
    out = os.path.join(gen.HERE, '..', '..', 'docs', 'dragon_fire_preview.gif')
    open(out, 'wb').write(g)
    print('Wrote', os.path.abspath(out), len(g), 'bytes,', W, 'x', H)


if __name__ == '__main__':
    main()
