#!/usr/bin/env python3
"""Generate Sidecar app icon (app.ico) and a preview PNG."""
from PIL import Image, ImageDraw


def make(size):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pad = max(1, round(size * 0.05))
    # blue filled circle
    d.ellipse([pad, pad, size - pad - 1, size - pad - 1], fill=(31, 118, 220, 255))
    # white sound waves (two arcs opening right)
    w = max(1, round(size * 0.11))
    cx = size * 0.40
    cy = size * 0.50
    for frac in (0.20, 0.38):
        r = size * frac
        box = [cx - r, cy - r, cx + r, cy + r]
        d.arc(box, start=-58, end=58, fill=(255, 255, 255, 255), width=w)
    return img


sizes = [16, 24, 32, 48, 64, 128, 256]
imgs = [make(s) for s in sizes]

imgs[-1].save("icon_preview.png")
imgs[0].save("app.ico", format="ICO", sizes=[(s, s) for s in sizes], append_images=imgs[1:])
print("OK: app.ico + icon_preview.png")
