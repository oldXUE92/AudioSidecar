#!/usr/bin/env python3
"""Generate AudioSidecar app icon (app.ico, multi-size) and a preview PNG."""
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


sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
base = make(256)
base.save("icon_preview.png")
base.save("app.ico", format="ICO", sizes=[(s, s) for s in sizes])
print("OK: app.ico (%d sizes) + icon_preview.png" % len(sizes))
