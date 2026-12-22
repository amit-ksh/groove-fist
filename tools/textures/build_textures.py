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


def wall(rng, kind):
    """512 px = 4 m of plain painted wall for the modelled buildings, whose windows and trim are real geometry."""
    size = 512
    if kind == "stone":
        colours, course, joint = [(206, 186, 156), (190, 168, 138), (216, 198, 170)], 64, 128
    elif kind == "brick":
        colours, course, joint = [(116, 64, 56), (98, 52, 48), (128, 74, 62)], 32, 64
    else:
        colours, course, joint = [(80, 132, 134), (68, 116, 120), (90, 144, 144)], 0, 0
    image = to_image(field(size, size, colours, rng, 5))
    draw = ImageDraw.Draw(image)
    dark = tuple(int(c * 0.72) for c in colours[0])
    if course:
        for row, y in enumerate(range(0, size, course)):
            draw.line((0, y, size, y), fill=dark, width=3 if kind == "brick" else 2)
            for x in range((row % 2) * joint // 2, size, joint):
                draw.line((x, y, x, y + course), fill=dark, width=3 if kind == "brick" else 2)
    image = strokes(image, rng, 1800, (18, 46), (5, 11), colours + [dark], 0 if kind == "stone" else 90, 30, (18, 50))
    # Weathering: grime running down and a darker band at the foot of the wall.
    image = strokes(image, rng, 120, (60, 160), (4, 10), [tuple(int(c * 0.62) for c in colours[1])], 90, 6, (12, 34))
    return image.filter(ImageFilter.GaussianBlur(0.7))


def wood(rng):
    """256 px = 2 m of painted planks."""
    size = 256
    image = to_image(field(size, size, [(150, 104, 62), (132, 90, 54), (166, 118, 72)], rng, 4))
    draw = ImageDraw.Draw(image)
    for y in range(0, size, 32):
        draw.line((0, y, size, y), fill=(84, 56, 36), width=3)
    return strokes(image, rng, 900, (30, 80), (2, 5), [(176, 128, 80), (120, 82, 50)], 0, 6, (25, 70))


def cloth(rng, colour):
    """256 px = 2 m of striped canvas: the stall roofs and shop awnings."""
    size = 256
    image = Image.new("RGB", (size, size), (234, 222, 200))
    draw = ImageDraw.Draw(image)
    for x in range(0, size, 64):
        draw.rectangle((x, 0, x + 31, size), fill=colour)
    return strokes(image, rng, 500, (30, 70), (3, 7), [colour, (240, 230, 210)], 90, 10, (15, 45))


def leaves(rng):
    """256 px of painted foliage: layered green strokes with warm light catching the tops."""
    size = 256
    image = to_image(field(size, size, [(52, 96, 58), (40, 80, 50), (66, 112, 64)], rng, 5))
    image = strokes(image, rng, 1400, (8, 22), (4, 9), [(72, 128, 70), (38, 74, 46), (110, 150, 80), (150, 170, 90)],
                    120, 120, (40, 110))
    return image.filter(ImageFilter.GaussianBlur(0.6))


def roof(rng, palette=((64, 120, 108), (82, 140, 122), (54, 100, 96), (100, 150, 126)), line=(36, 70, 66)):
    """256 px = 2 m of roof tiles: patina copper by default, or any palette (slate, terracotta)."""
    size = 256
    image = to_image(field(size, size, list(palette), rng, 4))
    draw = ImageDraw.Draw(image)
    for row, y in enumerate(range(0, size, 32)):
        draw.line((0, y, size, y), fill=line, width=3)
        for x in range((row % 2) * 16, size, 32):
            draw.arc((x - 16, y - 16, x + 16, y + 16), 0, 180, fill=line, width=2)
    return strokes(image, rng, 700, (10, 26), (3, 7), [palette[3], palette[2], (170, 120, 70)], 0, 40,
                   (25, 70))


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
    save(wall(r, "stone"), "wall_stone.png")
    save(wall(r, "brick"), "wall_brick.png")
    save(wall(r, "plaster"), "wall_plaster.png")
    save(wood(r), "wood.png")
    save(cloth(r, (176, 52, 60)), "cloth_red.png")
    save(cloth(r, (44, 110, 140)), "cloth_teal.png")
    save(leaves(r), "leaves.png")
    save(roof(r), "roof.png")
    save(roof(r, ((76, 82, 98), (90, 96, 112), (64, 68, 84), (104, 110, 124)), (40, 42, 54)), "roof_slate.png")
    save(roof(r, ((150, 76, 54), (170, 92, 62), (128, 64, 48), (186, 110, 74)), (88, 44, 34)), "roof_clay.png")
    save(sky(r), "sky.png")
    save(brush(r), "brush.png")


main()
