"""Generates the painted textures still in use into assets/textures/ (ART_STYLE sections 11-12).

Run from the repo root:  python tools/textures/build_textures.py

All original: tileable colour fields from value noise under hundreds of soft directional brush strokes. Wood for
the club's bar top, and the greyscale brush field behind the characters' painted shading (the street's cobbles,
walls, roofs, cloth, foliage and sky went with the street in Step 32). Fixed seeds, so reruns are identical. The game
samples these with linear filtering and mipmaps.
"""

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










def wood(rng):
    """256 px = 2 m of painted planks."""
    size = 256
    image = to_image(field(size, size, [(150, 104, 62), (132, 90, 54), (166, 118, 72)], rng, 4))
    draw = ImageDraw.Draw(image)
    for y in range(0, size, 32):
        draw.line((0, y, size, y), fill=(84, 56, 36), width=3)
    return strokes(image, rng, 900, (30, 80), (2, 5), [(176, 128, 80), (120, 82, 50)], 0, 6, (25, 70))










def brush(rng):
    """256 px greyscale stroke field for the characters' painted shading (mid-grey average)."""
    image = Image.new("RGB", (256, 256), (128, 128, 128))
    image = strokes(image, rng, 900, (16, 40), (4, 10), [(200, 200, 200), (60, 60, 60)], 30, 50, (30, 80), jitter=30)
    return image.convert("L").filter(ImageFilter.GaussianBlur(1.2))


def seeded(seed):
    """One seeded source for both the stdlib and numpy calls; each texture gets its own, so changing one never
    reshuffles another."""
    rng = random.Random(seed)
    np_rng = np.random.default_rng(seed)

    class Both:
        uniform, randrange, choice = rng.uniform, rng.randrange, rng.choice

        @staticmethod
        def random(shape=None):
            return np_rng.random(shape) if shape is not None else rng.random()

    return Both()


def main():
    save(wood(seeded(3201)), "wood.png")
    save(brush(seeded(3202)), "brush.png")


main()
