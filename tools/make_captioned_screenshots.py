#!/usr/bin/env python3
"""Builds store-style screenshots with a caption from the raw captures.

    python3 tools/make_captioned_screenshots.py

Reads  store/screenshots/{iphone,ipad,android}/*.png
Writes store/screenshots_captioned/{iphone,ipad,android}/*.png at the same
pixel size as the raw capture (so each still fits its store slot).
Captions are in CAPTIONS below, keyed by the file name without its number.
"""
import os
import re
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "store", "screenshots")
DST = os.path.join(ROOT, "store", "screenshots_captioned")
FONT = "/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf"

CAPTIONS = {
    "home": ("Make yummy ice cream!", "A cosy 3D kitchen for little chefs"),
    "pick_strawberries": ("Pick ripe strawberries", "Drag them into the bowl"),
    "wash": ("Wash the fruit", "Tap for splashy bubbles"),
    "chop": ("Chop chop!", "Slice the strawberries"),
    "slice": ("Chop chop!", "Slice the strawberries"),
    "blender": ("Blend it smooth", "Into the blender they go"),
    "choose_cone_or_cup": ("Cone or cup?", "You choose!"),
    "decorate": ("Decorate your treat", "Sprinkles, syrup and more"),
    "cone_decorate": ("Stack scoops on cones", "Sprinkles, syrup and more"),
    "tada": ("Ta-da! You made it!", "Confetti for every treat"),
    "level_complete": ("Earn stars & rewards", "New flavors, badges and modes"),
    "well_done": ("Earn stars & rewards", "New flavors, badges and modes"),
    "game_modes": ("6 fun game modes", "30 levels to play"),
}

TOP = (255, 122, 156)      # strawberry pink
BOTTOM = (255, 214, 170)   # peach
TEXT = (255, 255, 255)
SUB = (110, 40, 55)


def gradient(w, h):
    img = Image.new("RGB", (w, h))
    px = img.load()
    for y in range(h):
        t = y / max(1, h - 1)
        c = tuple(int(TOP[i] + (BOTTOM[i] - TOP[i]) * t) for i in range(3))
        for x in range(w):
            px[x, y] = c
    return img


def dots(img, keep_clear):
    """Soft sprinkle dots for a playful background, kept off the caption."""
    d = ImageDraw.Draw(img, "RGBA")
    w, h = img.size
    colors = [(255, 255, 255, 70), (255, 240, 120, 90), (140, 220, 255, 80), (180, 255, 200, 80)]
    import random
    rnd = random.Random(7)
    for _ in range(60):
        r = rnd.randint(w // 160, w // 70)
        x, y = rnd.randint(0, w), rnd.randint(0, h)
        if y - r < keep_clear and w * 0.08 < x < w * 0.92:
            continue
        d.ellipse((x - r, y - r, x + r, y + r), fill=rnd.choice(colors))


def fit_font(text, max_w, size):
    while size > 10:
        f = ImageFont.truetype(FONT, size)
        if f.getlength(text) <= max_w:
            return f
        size -= 2
    return ImageFont.truetype(FONT, size)


def rounded(img, radius):
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, img.size[0] - 1, img.size[1] - 1), radius, fill=255)
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.paste(img, (0, 0), mask)
    return out


def build(src_path, dst_path, title, subtitle):
    shot = Image.open(src_path).convert("RGB")
    W, H = shot.size
    margin = int(W * 0.06)
    title_font = fit_font(title, W - 2 * margin, int(W * 0.085))
    sub_font = fit_font(subtitle, W - 2 * margin, int(W * 0.045))
    y = int(H * 0.045)
    caption_end = y + int(title_font.size * 1.4) + int(sub_font.size * 1.3)

    canvas = gradient(W, H).convert("RGBA")
    dots(canvas, caption_end)
    draw = ImageDraw.Draw(canvas)
    tw = title_font.getlength(title)
    shadow = (200, 50, 90, 160)
    off = max(2, W // 300)
    draw.text(((W - tw) / 2 + off, y + off), title, font=title_font, fill=shadow)
    draw.text(((W - tw) / 2, y), title, font=title_font, fill=TEXT)
    y += int(title_font.size * 1.4)
    sw = sub_font.getlength(subtitle)
    draw.text(((W - sw) / 2, y), subtitle, font=sub_font, fill=SUB)
    caption_bottom = y + int(sub_font.size * 2.2)

    # Screenshot in a white rounded frame with a soft shadow
    avail_h = H - caption_bottom - int(H * 0.03)
    avail_w = W - 2 * margin
    scale = min(avail_w / W, avail_h / H)
    sw_, sh_ = int(W * scale), int(H * scale)
    small = shot.resize((sw_, sh_), Image.LANCZOS)
    radius = int(sw_ * 0.06)
    border = max(6, W // 110)
    fx = (W - sw_) // 2
    fy = caption_bottom

    sh = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle(
        (fx - border, fy - border + border, fx + sw_ + border, fy + sh_ + border * 2),
        radius + border, fill=(120, 30, 60, 90))
    sh = sh.filter(ImageFilter.GaussianBlur(border * 2))
    canvas = Image.alpha_composite(canvas, sh)
    ImageDraw.Draw(canvas).rounded_rectangle(
        (fx - border, fy - border, fx + sw_ + border, fy + sh_ + border),
        radius + border, fill=(255, 255, 255, 255))
    canvas.paste(rounded(small, radius), (fx, fy), rounded(small, radius))

    canvas.convert("RGB").save(dst_path, optimize=True)


def main():
    for device in ("iphone", "ipad", "android"):
        src_dir = os.path.join(SRC, device)
        dst_dir = os.path.join(DST, device)
        os.makedirs(dst_dir, exist_ok=True)
        for name in sorted(os.listdir(src_dir)):
            if not name.endswith(".png"):
                continue
            key = re.sub(r"^\d+_", "", name[:-4])
            if key not in CAPTIONS:
                print("no caption for", device, name)
                continue
            build(os.path.join(src_dir, name), os.path.join(dst_dir, name), *CAPTIONS[key])
            print("wrote", os.path.relpath(os.path.join(dst_dir, name), ROOT))


if __name__ == "__main__":
    main()
