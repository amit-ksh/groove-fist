"""Generates the arena's hand-painted textures into assets/textures/ (ART_STYLE section 11).

Run from the repo root:  python tools/textures/build_textures.py

A painterly steampunk city, all original: tileable colour fields from value noise, Voronoi cobbles and cut-stone
slabs with a bevel light, then hundreds of soft directional brush strokes on top so every surface reads as
painted. Fixed seed, so reruns are identical. The game samples these with linear filtering and mipmaps.
"""

import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "assets", "textures")


def save(image, name):
    os.makedirs(OUT, exist_ok=True)
    image.save(os.path.join(OUT, name))
    print(f"assets/textures/{name}: {image.width}x{image.height}")


def noise(width, height, cells, rng):
    """Tileable value noise in [0, 1]: a random grid, bicubic-upsampled from a 3x3 tiling and cropped."""
    grid = rng.random((cells, max(1, round(cells * height / width))))
    tiled = np.tile(grid, (3, 3))
    image = Image.fromarray((tiled * 255).astype(np.uint8).T)
    big = image.resize((width * 3, height * 3), Image.BICUBIC)
    return np.asarray(big.crop((width, height, width * 2, height * 2)), dtype=np.float32) / 255.0


def field(width, height, colours, rng, cells=6):
    """A colour field blending between palette entries by low-frequency noise."""
    t = noise(width, height, cells, rng) * 0.7 + noise(width, height, cells * 3, rng) * 0.3
    colours = np.array(colours, dtype=np.float32)
    position = t * (len(colours) - 1)
    low = np.clip(position.astype(int), 0, len(colours) - 2)
    frac = (position - low)[..., None]
    return colours[low] * (1 - frac) + colours[low + 1] * frac


def to_image(array):
    return Image.fromarray(np.clip(array, 0, 255).astype(np.uint8))


def strokes(image, rng, count, length, width, colours, angle=0.0, spread=180.0, alpha=(40, 110), mask=None,
            jitter=18):
    """Paints soft elliptical brush strokes over `image` (RGB), wrapping at the edges so tiles stay seamless.
    `mask` (bool array) restricts where strokes may start."""
    w, h = image.size
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for _ in range(count):
        for _attempt in range(8):
            x, y = rng.uniform(0, w), rng.uniform(0, h)
            if mask is None or mask[int(y) % h, int(x) % w]:
                break
        else:
            continue
        sl = rng.uniform(*length)
        sw = rng.uniform(*width)
        base = colours[rng.randrange(len(colours))]
        colour = tuple(int(np.clip(c + rng.uniform(-jitter, jitter), 0, 255)) for c in base)
        a = int(rng.uniform(*alpha))
        size = int(max(sl, sw) * 2 + 4)
        patch = Image.new("RGBA", (size, size), (0, 0, 0, 0))
        ImageDraw.Draw(patch).ellipse(((size - sl) / 2, (size - sw) / 2, (size + sl) / 2, (size + sw) / 2),
                                      fill=(*colour, a))
        patch = patch.rotate(angle + rng.uniform(-spread / 2, spread / 2), resample=Image.BICUBIC)
        patch = patch.filter(ImageFilter.GaussianBlur(max(0.6, sw * 0.18)))
        for ox in (-w, 0, w):
            for oy in (-h, 0, h):
                px, py = int(x - size / 2 + ox), int(y - size / 2 + oy)
                if -size < px < w and -size < py < h:
                    layer.alpha_composite(patch, (max(px, 0), max(py, 0)),
                                          (max(0, -px), max(0, -py), size, size))
    out = image.convert("RGBA")
    out.alpha_composite(layer)
    return out.convert("RGB")


def voronoi(size, cells, rng, jitter=0.8):
    """Tileable Voronoi: per pixel the nearest cell id and the gap to the second nearest (for grout)."""
    step = size / cells
    points = [((i + 0.5 + rng.uniform(-jitter, jitter) * 0.5) * step, (j + 0.5 + rng.uniform(-jitter, jitter) * 0.5) * step)
              for j in range(cells) for i in range(cells)]
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    best = np.full((size, size), 1e9, np.float32)
    second = np.full((size, size), 1e9, np.float32)
    owner = np.zeros((size, size), np.int32)
    for index, (px, py) in enumerate(points):
        for ox in (-size, 0, size):
            for oy in (-size, 0, size):
                d = np.hypot(xs - (px + ox), ys - (py + oy))
                closer = d < best
                second = np.where(closer, best, np.minimum(second, d))
                owner = np.where(closer, index, owner)
                best = np.where(closer, d, best)
    return owner, best, second - best, step


def cobbles(rng):
    """512 px = 4 m of road: rounded cobbles in warm greys and browns, dark grout, lit from the top-left."""
    size = 512
    owner, centre, gap, step = voronoi(size, 10, rng)
    palette = np.array([(122, 110, 104), (104, 96, 98), (138, 122, 108), (96, 88, 92), (118, 104, 90)], np.float32)
    shade = palette[owner % len(palette)] * (0.85 + 0.3 * np.asarray(rng.random(owner.max() + 1))[owner])[..., None]
    bevel = 1.15 - 0.45 * np.clip(centre / (step * 0.6), 0, 1)[..., None]
    grout = np.clip(gap / 7.0, 0, 1)[..., None]
    base = shade * bevel * grout + np.array((44, 38, 44), np.float32) * (1 - grout)
    base *= (0.9 + 0.2 * noise(size, size, 8, rng))[..., None]
    image = to_image(base)
    stone = np.asarray(grout[..., 0] > 0.9)
    image = strokes(image, rng, 900, (10, 26), (3, 7), [tuple(int(c) for c in p) for p in palette * 1.15], 135, 50,
                    (30, 80), stone)
    image = strokes(image, rng, 200, (6, 14), (2, 4), [(70, 62, 66), (60, 54, 58)], 135, 60, (40, 90), ~stone)
    return image


def flagstones(rng):
    """512 px = 4 m: four big sandstone slabs with chipped joints, cracks and warm brush strokes."""
    size = 512
    base = field(size, size, [(176, 152, 124), (160, 136, 110), (186, 164, 136), (150, 128, 106)], rng, 5)
    image = to_image(base)
    draw = ImageDraw.Draw(image)
    for line in (0, 256):
        for offset, colour in ((0, (92, 76, 66)), (1, (104, 88, 76)), (2, (198, 178, 150))):
            draw.line((0, line + offset, size, line + offset), fill=colour, width=2)
            draw.line((line + offset, 0, line + offset, size), fill=colour, width=2)
    for _ in range(5):  # Hairline cracks.
        x, y = rng.uniform(20, size - 20), rng.uniform(20, size - 20)
        points = [(x, y)]
        for _ in range(rng.randrange(4, 8)):
            x += rng.uniform(-24, 24)
            y += rng.uniform(-24, 24)
            points.append((x, y))
        draw.line(points, fill=(120, 100, 86), width=2)
    return strokes(image, rng, 1400, (16, 40), (4, 9),
                   [(190, 168, 140), (168, 144, 118), (150, 128, 108), (200, 182, 156)], 20, 40, (25, 70))


def rail(rng):
    """256x64 = 4 m x 1 m: a riveted dark-iron panel between polished brass rails."""
    w, h = 256, 64
    image = to_image(field(w, h, [(46, 44, 54), (58, 56, 66), (40, 38, 48)], rng, 6))
    draw = ImageDraw.Draw(image)
    for y0, y1 in ((0, 11), (h - 11, h - 1)):
        for y in range(y0, y1 + 1):
            t = (y - y0) / max(1, y1 - y0)
            glow = 1 - abs(t - 0.35) * 1.6
            draw.line((0, y, w, y), fill=(int(150 + 90 * glow), int(108 + 70 * glow), int(46 + 40 * glow)))
    for x in range(16, w, 32):  # Posts and rivets.
        draw.rectangle((x - 3, 12, x + 3, h - 12), fill=(30, 28, 36))
        for y in (18, h - 18):
            draw.ellipse((x - 2, y - 2, x + 2, y + 2), fill=(196, 150, 80))
    return strokes(image, rng, 220, (12, 30), (2, 5), [(70, 68, 82), (34, 32, 40), (210, 170, 96)], 0, 20, (20, 60))


def window(draw, box, glow, frame, arch=True, round_window=False):
    x0, y0, x1, y1 = box
    if round_window:
        draw.ellipse((x0 - 5, y0 - 5, x1 + 5, y1 + 5), fill=frame)
        draw.ellipse(box, fill=glow)
        draw.line(((x0 + x1) / 2, y0, (x0 + x1) / 2, y1), fill=frame, width=3)
        draw.line((x0, (y0 + y1) / 2, x1, (y0 + y1) / 2), fill=frame, width=3)
        return
    r = (x1 - x0) / 2
    draw.rectangle((x0 - 5, y0 + (r if arch else 0) - 5, x1 + 5, y1 + 5), fill=frame)
    if arch:
        draw.pieslice((x0 - 5, y0 - 5, x1 + 5, y0 + 2 * r + 5), 180, 360, fill=frame)
        draw.pieslice((x0, y0, x1, y0 + 2 * r), 180, 360, fill=glow)
    draw.rectangle((x0, y0 + (r if arch else 0), x1, y1), fill=glow)
    draw.line(((x0 + x1) / 2, y0, (x0 + x1) / 2, y1), fill=frame, width=3)
    draw.line((x0, y0 + (y1 - y0) * 0.6, x1, y0 + (y1 - y0) * 0.6), fill=frame, width=3)


def glow_wash(image, colour, boxes, radius=26):
    """Soft light spilling from windows onto the wall around them."""
    layer = Image.new("RGBA", image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    for x0, y0, x1, y1 in boxes:
        draw.ellipse((x0 - radius, y0 - radius, x1 + radius, y1 + radius), fill=(*colour, 70))
    layer = layer.filter(ImageFilter.GaussianBlur(radius * 0.7))
    out = image.convert("RGBA")
    out.alpha_composite(layer)
    return out.convert("RGB")


def facade(rng, kind):
    """512x1024 = 4 m x 8 m storefront in one of three painted styles."""
    w, h = 512, 1024
    if kind == "stone":  # Uptown limestone with warm arched windows and brass bands.
        wall = [(206, 186, 156), (190, 168, 138), (216, 198, 170)]
        trim, frame, glow, accent = (172, 126, 62), (92, 66, 48), (255, 198, 110), (70, 136, 124)
    elif kind == "brick":  # Undercity brick, copper pipes, teal glow.
        wall = [(112, 62, 56), (94, 50, 48), (124, 72, 62)]
        trim, frame, glow, accent = (150, 96, 58), (40, 34, 40), (110, 236, 214), (184, 110, 58)
    else:  # Teal plaster with gold trim and round windows.
        wall = [(76, 128, 132), (64, 112, 118), (86, 140, 142)]
        trim, frame, glow, accent = (214, 170, 84), (44, 54, 64), (140, 200, 255), (214, 170, 84)
    image = to_image(field(w, h, wall, rng, 5))
    draw = ImageDraw.Draw(image)
    dark = tuple(int(c * 0.72) for c in wall[0])
    if kind == "brick":
        for row, y in enumerate(range(0, h, 32)):
            draw.line((0, y, w, y), fill=dark, width=3)
            for x in range((row % 2) * 32, w, 64):
                draw.line((x, y, x, y + 32), fill=dark, width=3)
    else:
        for row, y in enumerate(range(0, h, 96 if kind == "stone" else 1024)):
            draw.line((0, y, w, y), fill=dark, width=2)
            if kind == "stone":
                for x in range((row % 2) * 96, w, 192):
                    draw.line((x, y, x, y + 96), fill=dark, width=2)
    # Paint the wall first, then the fittings over it, so glass and trim stay clean.
    image = strokes(image, rng, 2600, (18, 48), (5, 11), wall + [dark], 90 if kind != "stone" else 0, 30, (18, 55))
    image = strokes(image, rng, 160, (40, 120), (4, 9), [tuple(int(c * 0.6) for c in wall[1])], 90, 6, (16, 40))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, w, 40), fill=trim)  # Cornice.
    draw.rectangle((0, 40, w, 52), fill=tuple(int(c * 0.6) for c in trim))
    draw.rectangle((0, 560, w, 588), fill=trim)  # Band between floors.
    boxes = []
    if kind == "plaster":
        for cx, cy in ((128, 300), (384, 300)):
            box = (cx - 64, cy - 64, cx + 64, cy + 64)
            window(draw, box, glow, frame, round_window=True)
            boxes.append(box)
    else:
        for left in (60, 290):
            box = (left, 140 if kind == "stone" else 170, left + 162, 470)
            window(draw, box, glow if rng.random() < 0.75 else (60, 60, 84), frame, arch=kind == "stone")
            boxes.append(box)
    # Ground floor: a wide shop window, a door and an awning or a sign board.
    shop = (40, 690, 330, 960)
    window(draw, shop, glow, frame, arch=False)
    boxes.append(shop)
    draw.rectangle((370, 700, 470, 1000), fill=frame)
    draw.rectangle((382, 712, 458, 1000), fill=(96, 62, 44) if kind != "brick" else (52, 44, 50))
    draw.ellipse((440, 850, 450, 860), fill=trim)
    draw.rectangle((30, 610, 340, 660), fill=accent)  # Sign board.
    draw.rectangle((30, 610, 340, 616), fill=tuple(min(255, c + 40) for c in accent))
    if kind == "brick":  # Copper pipes running up the wall with brackets.
        for x in (488, 18):
            draw.rectangle((x - 9, 52, x + 9, h), fill=accent)
            draw.rectangle((x - 3, 52, x + 1, h), fill=tuple(min(255, c + 60) for c in accent))
            for y in range(120, h, 180):
                draw.rectangle((x - 13, y, x + 13, y + 10), fill=(60, 44, 40))
    draw.rectangle((0, 1000, w, h), fill=tuple(int(c * 0.55) for c in wall[0]))  # Plinth.
    image = glow_wash(image, glow, boxes)
    # A light unifying pass over everything, then soften the hard drawn edges into paint.
    image = strokes(image, rng, 500, (14, 34), (4, 8), wall + [glow, trim], 90, 40, (10, 26))
    return image.filter(ImageFilter.GaussianBlur(0.9))


def roof(rng):
    """256 px = 2 m of patina-copper roof tiles."""
    size = 256
    image = to_image(field(size, size, [(64, 120, 108), (82, 140, 122), (54, 100, 96), (100, 150, 126)], rng, 4))
    draw = ImageDraw.Draw(image)
    for row, y in enumerate(range(0, size, 32)):
        draw.line((0, y, size, y), fill=(36, 70, 66), width=3)
        for x in range((row % 2) * 16, size, 32):
            draw.arc((x - 16, y - 16, x + 16, y + 16), 0, 180, fill=(40, 76, 70), width=2)
    return strokes(image, rng, 700, (10, 26), (3, 7), [(96, 156, 132), (60, 108, 100), (170, 120, 70)], 0, 40,
                   (25, 70))


def lamp():
    """64x192 sprite: a brass lamppost holding a glowing arcane crystal in a cage."""
    image = Image.new("RGBA", (64, 192), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    halo = Image.new("RGBA", (64, 192), (0, 0, 0, 0))
    ImageDraw.Draw(halo).ellipse((6, 8, 58, 60), fill=(90, 220, 255, 150))
    image.alpha_composite(halo.filter(ImageFilter.GaussianBlur(9)))
    draw.rectangle((29, 52, 35, 186), fill=(150, 108, 52, 255))
    draw.rectangle((31, 52, 32, 186), fill=(222, 178, 100, 255))
    draw.rectangle((22, 178, 42, 191), fill=(92, 66, 40, 255))
    draw.polygon([(32, 12), (46, 34), (32, 56), (18, 34)], fill=(150, 240, 255, 255))
    draw.polygon([(32, 18), (40, 34), (32, 48), (26, 34)], fill=(235, 255, 255, 255))
    for x in (18, 46):
        draw.line((x, 22, x, 48), fill=(176, 128, 60, 255), width=2)
    draw.rectangle((16, 48, 48, 54), fill=(176, 128, 60, 255))
    draw.polygon([(16, 22), (48, 22), (32, 8)], outline=(176, 128, 60, 255))
    return image


def crates(rng):
    """96x96 sprite: a stack of banded wooden crates."""
    image = Image.new("RGBA", (96, 96), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    for x0, y0, s in ((4, 44, 48), (48, 52, 42), (20, 4, 42)):
        draw.rectangle((x0, y0, x0 + s, y0 + s), fill=(30, 22, 20, 255))
        draw.rectangle((x0 + 2, y0 + 2, x0 + s - 2, y0 + s - 2), fill=(150, 104, 62, 255))
        for i in range(1, 4):
            y = y0 + i * s // 4
            draw.line((x0 + 2, y, x0 + s - 2, y), fill=(112, 76, 46, 255), width=2)
        draw.line((x0 + 2, y0 + 2, x0 + s - 2, y0 + s - 2), fill=(176, 128, 74, 255), width=4)
        draw.rectangle((x0 + 2, y0 + 2, x0 + s - 2, y0 + 6), fill=(186, 150, 84, 255))
    return image


def sky(rng):
    """1024x384 backdrop: a golden-hour sky of teal and amber cloud strokes over far spires and airships."""
    w, h = 1024, 384
    horizon = int(h * 0.8)
    ys = np.linspace(0, 1, h)[:, None]
    top, middle, low = np.array((52, 104, 132)), np.array((120, 156, 160)), np.array((246, 190, 120))
    upper = top + (middle - top) * np.clip(ys / 0.55, 0, 1)
    lower = middle + (low - middle) * np.clip((ys - 0.55) / 0.45, 0, 1)
    gradient = np.where(ys < 0.55, upper, lower)
    base = np.broadcast_to(gradient[:, None, :], (h, w, 3)).astype(np.float32).copy()
    base *= (0.95 + 0.1 * noise(w, h, 6, rng))[..., None]
    image = to_image(base)
    image = strokes(image, rng, 500, (60, 180), (14, 34), [(250, 214, 160), (232, 170, 120), (170, 190, 190)], 4, 14,
                    (25, 70), mask=(np.arange(h)[:, None] < horizon - 40) & np.ones((1, w), bool))
    sun = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(sun).ellipse((640, horizon - 150, 820, horizon + 30), fill=(255, 236, 180, 200))
    image = image.convert("RGBA")
    image.alpha_composite(sun.filter(ImageFilter.GaussianBlur(26)))
    draw = ImageDraw.Draw(image)
    far, near = (112, 120, 140, 255), (70, 74, 96, 255)
    x = 0
    while x < w:  # Far city: towers, domes and needle spires.
        tw = rng.randrange(18, 60)
        th = rng.randrange(30, 120)
        colour = far if rng.random() < 0.6 else near
        draw.rectangle((x, horizon - th, x + tw, h), fill=colour)
        if rng.random() < 0.4:
            draw.ellipse((x - 4, horizon - th - tw // 2, x + tw + 4, horizon - th + tw // 2), fill=colour)
        if rng.random() < 0.35:
            draw.polygon([(x + tw // 2 - 4, horizon - th), (x + tw // 2, horizon - th - rng.randrange(40, 90)),
                          (x + tw // 2 + 4, horizon - th)], fill=colour)
        for wy in range(horizon - th + 8, horizon, 14):
            for wx in range(x + 5, x + tw - 4, 10):
                if rng.random() < 0.2:
                    draw.rectangle((wx, wy, wx + 3, wy + 5), fill=(255, 206, 130, 255))
        x += tw + rng.randrange(0, 12)
    for ax, ay, s in ((220, 90, 1.0), (520, 60, 0.6), (880, 120, 0.8)):  # Airships.
        draw.ellipse((ax - 50 * s, ay - 14 * s, ax + 50 * s, ay + 14 * s), fill=(80, 76, 96, 255))
        draw.rectangle((ax - 14 * s, ay + 12 * s, ax + 14 * s, ay + 20 * s), fill=(66, 60, 80, 255))
        draw.polygon([(ax + 46 * s, ay), (ax + 62 * s, ay - 12 * s), (ax + 62 * s, ay + 12 * s)], fill=(80, 76, 96, 255))
    haze = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(haze).rectangle((0, horizon - 30, w, h), fill=(246, 200, 150, 90))
    image.alpha_composite(haze.filter(ImageFilter.GaussianBlur(18)))
    return image.convert("RGB").filter(ImageFilter.GaussianBlur(0.7))


def brush(rng):
    """256 px greyscale stroke field for the characters' painted shading (mid-grey average)."""
    image = Image.new("RGB", (256, 256), (128, 128, 128))
    image = strokes(image, rng, 900, (16, 40), (4, 10), [(200, 200, 200), (60, 60, 60)], 30, 50, (30, 80), jitter=30)
    return image.convert("L").filter(ImageFilter.GaussianBlur(1.2))


def main():
    rng = random.Random(2077)
    np_rng = np.random.default_rng(2077)

    class Both:  # One seeded source for both the stdlib and numpy calls.
        uniform, randrange, choice = rng.uniform, rng.randrange, rng.choice

        @staticmethod
        def random(shape=None):
            return np_rng.random(shape) if shape is not None else rng.random()

    r = Both()
    save(cobbles(r), "cobbles.png")
    save(flagstones(r), "flagstones.png")
    save(rail(r), "rail.png")
    save(facade(r, "stone"), "facade_stone.png")
    save(facade(r, "brick"), "facade_brick.png")
    save(facade(r, "plaster"), "facade_plaster.png")
    save(roof(r), "roof.png")
    save(lamp(), "lamp.png")
    save(crates(r), "crates.png")
    save(sky(r), "sky.png")
    save(brush(r), "brush.png")


main()
