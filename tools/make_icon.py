#!/usr/bin/env python3
"""Generate AudioSidecar app icon (app.ico, multi-size, BMP-encoded frames) and a preview PNG.

BMP frames are used (not PNG-compressed icon frames) so that GDI/.NET can render
the icon correctly everywhere (tray, taskbar, window, Icon.ToBitmap).
"""
import struct
from PIL import Image, ImageDraw


def make(size):
    ss = 4
    S = size * ss
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pad = max(ss, round(S * 0.045))
    d.ellipse([pad, pad, S - pad - 1, S - pad - 1], fill=(31, 118, 220, 255))
    w = max(ss, round(S * 0.11))
    cx = S * 0.40
    cy = S * 0.50
    for frac in (0.20, 0.38):
        r = S * frac
        box = [cx - r, cy - r, cx + r, cy + r]
        d.arc(box, start=-58, end=58, fill=(255, 255, 255, 255), width=w)
    return img.resize((size, size), Image.LANCZOS)


def bmp_frame(img):
    w, h = img.size
    px = img.load()
    rows = []
    for y in range(h - 1, -1, -1):
        row = bytearray()
        for x in range(w):
            r, g, b, a = px[x, y]
            row += bytes((b, g, r, a))
        rows.append(bytes(row))
    pixels = b"".join(rows)
    # BITMAPINFOHEADER: 40 bytes; biHeight doubled (XOR + AND mask)
    hdr = struct.pack("<IiiHHIIiiII", 40, w, h * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    mask_stride = ((w + 31) // 32) * 4
    mask = b"\x00" * (mask_stride * h)
    return hdr + pixels + mask


def write_ico(path, imgs):
    n = len(imgs)
    header = struct.pack("<HHH", 0, 1, n)
    entries = []
    data = []
    offset = 6 + 16 * n
    for img in imgs:
        w, h = img.size
        fr = bmp_frame(img)
        entries.append(struct.pack("<BBBBHHII",
                                   w if w < 256 else 0,
                                   h if h < 256 else 0,
                                   0, 0, 1, 32, len(fr), offset))
        data.append(fr)
        offset += len(fr)
    with open(path, "wb") as f:
        f.write(header)
        for e in entries:
            f.write(e)
        for fr in data:
            f.write(fr)


sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
imgs = [make(s) for s in sizes]
imgs[-1].save("icon_preview.png")
write_ico("app.ico", imgs)
print("OK: app.ico (%d BMP frames) + icon_preview.png" % len(imgs))
