#!/usr/bin/env python3
"""Draws mod/Preview.png (launcher and Workshop icon): a ladder and an up arrow. Standard library only.

    python3 tools/preview/make_preview.py
"""
import os
import struct
import zlib

W = H = 512
BG_TOP, BG_BOTTOM = (18, 32, 48), (8, 14, 22)
STEEL, RUNG, ARROW = (196, 204, 210), (150, 160, 168), (232, 170, 60)


def main():
    px = [[lerp(BG_TOP, BG_BOTTOM, y / (H - 1)) for _ in range(W)] for y in range(H)]

    def rect(x0, y0, x1, y1, c):
        for y in range(max(0, y0), min(H, y1)):
            row = px[y]
            for x in range(max(0, x0), min(W, x1)):
                row[x] = c

    # ladder: two rails, eight rungs
    rect(96, 40, 124, 472, STEEL)
    rect(280, 40, 308, 472, STEEL)
    for i in range(8):
        y = 70 + i * 52
        rect(124, y, 280, y + 16, RUNG)
    # up arrow on the right
    for y in range(90, 230):
        half = (y - 90) * 0.5
        rect(int(410 - half), y, int(410 + half) + 1, y + 1, ARROW)
    rect(392, 230, 429, 400, ARROW)

    raw = b"".join(b"\x00" + bytes(v for p in row for v in p) for row in px)
    out = os.path.join(os.path.dirname(__file__), "..", "..", "mod", "Preview.png")
    with open(out, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 2, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(raw, 9)))
        f.write(chunk(b"IEND", b""))
    print("wrote", os.path.normpath(out))


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)


if __name__ == "__main__":
    main()
