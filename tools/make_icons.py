#!/usr/bin/env python3
"""Draws the original app icon (strawberry ice cream cone) and writes every
Android mipmap and iOS AppIcon size. Requires Pillow.

    python3 tools/make_icons.py
"""
import json
import math
import os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 1024


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def background():
    img = Image.new("RGB", (S, S))
    top, bottom = (255, 196, 214), (255, 236, 214)
    d = ImageDraw.Draw(img)
    for y in range(S):
        d.line([(0, y), (S, y)], fill=lerp(top, bottom, y / S))
    # soft polka dots
    dots = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    dd = ImageDraw.Draw(dots)
    for i in range(7):
        for j in range(7):
            if (i + j) % 2:
                continue
            cx, cy = 80 + i * 145, 70 + j * 150
            dd.ellipse([cx - 22, cy - 22, cx + 22, cy + 22], fill=(255, 255, 255, 70))
    img.paste(dots, (0, 0), dots)
    return img


def shadow(layer, blur=18, offset=(0, 14), alpha=70):
    a = layer.split()[3].point(lambda v: min(v, alpha))
    sh = Image.new("RGBA", layer.size, (120, 40, 60, 0))
    sh.putalpha(a)
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    out = Image.new("RGBA", layer.size, (0, 0, 0, 0))
    out.paste(sh, offset, sh)
    return out


def cone_layer():
    L = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(L)
    tip = (512, 930)
    left, right = (340, 560), (684, 560)
    d.polygon([left, right, tip], fill=(240, 176, 92))
    # waffle grid
    for k in range(-6, 8):
        x0 = 340 + k * 52
        d.line([(x0, 560), (x0 + 220, 930)], fill=(214, 140, 64), width=9)
        d.line([(x0 + 120, 560), (x0 - 100, 930)], fill=(214, 140, 64), width=9)
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).polygon([left, right, tip], fill=255)
    L.putalpha(Image.composite(L.split()[3], Image.new("L", (S, S), 0), mask))
    # rim
    d = ImageDraw.Draw(L)
    d.rounded_rectangle([322, 540, 702, 600], radius=30, fill=(232, 160, 80))
    return L


def scoop(cx, cy, r, base, light):
    L = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(L)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=base)
    # drippy bottom edge
    for k in range(-3, 4):
        x = cx + k * r * 0.28
        h = r * (0.22 + 0.12 * ((k * 7) % 3))
        d.ellipse([x - r * 0.2, cy + r * 0.55 - h * 0.2, x + r * 0.2, cy + r * 0.55 + h], fill=base)
    # highlight
    d.ellipse([cx - r * 0.55, cy - r * 0.62, cx - r * 0.12, cy - r * 0.3], fill=light)
    return L


def strawberry(cx, cy, r):
    L = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(L)
    d.polygon([(cx - r, cy - r * 0.35), (cx + r, cy - r * 0.35), (cx, cy + r * 1.15)], fill=(233, 52, 72))
    d.ellipse([cx - r, cy - r * 0.95, cx + r, cy + r * 0.45], fill=(233, 52, 72))
    for i in range(9):
        a = i * 2.4
        sx = cx + math.cos(a) * r * 0.55 * ((i % 3) / 3 + 0.4)
        sy = cy + math.sin(a) * r * 0.35 + r * 0.1
        d.ellipse([sx - 7, sy - 10, sx + 7, sy + 10], fill=(255, 230, 150))
    for k in range(5):
        a = math.pi + k * math.pi / 4
        x2, y2 = cx + math.cos(a) * r * 0.75, cy - r * 0.55 + math.sin(a) * r * 0.4
        d.polygon([(cx - 18, cy - r * 0.6), (cx + 18, cy - r * 0.6), (x2, y2)], fill=(84, 186, 96))
    d.rounded_rectangle([cx - 8, cy - r * 1.15, cx + 8, cy - r * 0.6], radius=6, fill=(70, 150, 80))
    return L


def compose(with_bg=True):
    base = background().convert("RGBA") if with_bg else Image.new("RGBA", (S, S), (0, 0, 0, 0))
    art = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    for layer in (cone_layer(),
                  scoop(512, 470, 190, (255, 238, 214), (255, 255, 255)),
                  scoop(512, 300, 165, (255, 140, 170), (255, 205, 220)),
                  strawberry(560, 150, 70)):
        art = Image.alpha_composite(art, layer)
    # sprinkles on the pink scoop
    d = ImageDraw.Draw(art)
    cols = [(255, 214, 92), (120, 200, 255), (140, 220, 150), (255, 255, 255), (190, 150, 255)]
    for i, (x, y, a) in enumerate([(430, 280, 20), (600, 300, -30), (470, 360, 60), (560, 230, 10),
                                   (400, 330, -50), (630, 360, 35), (520, 320, -10)]):
        dx, dy = 22 * math.cos(math.radians(a)), 22 * math.sin(math.radians(a))
        d.line([(x - dx, y - dy), (x + dx, y + dy)], fill=cols[i % len(cols)], width=13)
    base = Image.alpha_composite(base, shadow(art))
    return Image.alpha_composite(base, art)


def save(img, path, size):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.resize((size, size), Image.LANCZOS).save(path)


def main():
    full = compose(True).convert("RGB")
    save(full, os.path.join(ROOT, "assets/icon/app_icon.png"), 1024)

    # Android legacy + round launcher icons
    android = {"mdpi": 48, "hdpi": 72, "xhdpi": 96, "xxhdpi": 144, "xxxhdpi": 192}
    for name, px in android.items():
        d = os.path.join(ROOT, f"android/app/src/main/res/mipmap-{name}")
        save(full, os.path.join(d, "ic_launcher.png"), px)
        m = Image.new("L", (px * 4, px * 4), 0)
        ImageDraw.Draw(m).ellipse([0, 0, px * 4, px * 4], fill=255)
        r = full.resize((px * 4, px * 4), Image.LANCZOS).convert("RGBA")
        r.putalpha(m)
        r.resize((px, px), Image.LANCZOS).save(os.path.join(d, "ic_launcher_round.png"))

    # Android adaptive icon (foreground art scaled into the 66% safe zone)
    fg_art = compose(False)
    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    small = fg_art.resize((int(S * 0.62), int(S * 0.62)), Image.LANCZOS)
    canvas.paste(small, ((S - small.width) // 2, (S - small.height) // 2), small)
    bg = background()
    for name, px in android.items():
        d = os.path.join(ROOT, f"android/app/src/main/res/mipmap-{name}")
        save(canvas, os.path.join(d, "ic_launcher_foreground.png"), px * 108 // 48)
        save(bg, os.path.join(d, "ic_launcher_background.png"), px * 108 // 48)
    adaptive = os.path.join(ROOT, "android/app/src/main/res/mipmap-anydpi-v26")
    os.makedirs(adaptive, exist_ok=True)
    xml = ('<?xml version="1.0" encoding="utf-8"?>\n'
           '<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">\n'
           '    <background android:drawable="@mipmap/ic_launcher_background"/>\n'
           '    <foreground android:drawable="@mipmap/ic_launcher_foreground"/>\n'
           '</adaptive-icon>\n')
    for n in ("ic_launcher.xml", "ic_launcher_round.xml"):
        with open(os.path.join(adaptive, n), "w") as f:
            f.write(xml)

    # iOS: single 1024 universal icon (Xcode 14+), no alpha
    ios = os.path.join(ROOT, "ios/Runner/Assets.xcassets/AppIcon.appiconset")
    if os.path.isdir(ios):
        for f in os.listdir(ios):
            os.remove(os.path.join(ios, f))
        full.save(os.path.join(ios, "AppIcon-1024.png"))
        with open(os.path.join(ios, "Contents.json"), "w") as f:
            json.dump({"images": [{"filename": "AppIcon-1024.png", "idiom": "universal",
                                   "platform": "ios", "size": "1024x1024"}],
                       "info": {"author": "xcode", "version": 1}}, f, indent=2)
    print("icons written")


if __name__ == "__main__":
    main()
