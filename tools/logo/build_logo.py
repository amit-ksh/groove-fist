"""Builds the Ronin Rumble title logo as pixel art: assets/ui/logo.png (native size, shown at whole-number scales).

Run from the repo root:  python tools/logo/build_logo.py

Early-90s arcade treatment, all original: block capitals from the game's own pixel font (assets/fonts/
RoninPixel.ttf) scaled by whole pixels and slanted one pixel per step, an airbrushed-chrome gradient (sky, white
horizon line, molten gold), a dark ink outline, a crimson 3D extrusion, speed lines and a katana slash.
"""

import os

from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FONT = os.path.join(ROOT, "assets", "fonts", "RoninPixel.ttf")
OUT = os.path.join(ROOT, "assets", "ui", "logo.png")

INK = (18, 8, 26, 255)
EXTRUDE = [(150, 18, 40, 255), (112, 12, 34, 255), (78, 8, 28, 255)]  # Front to back.
HIGHLIGHT = (255, 255, 255, 255)
# Chrome bands, top to bottom, as fractions of the letter height. Hard steps, no blending: pixel-art banding.
CHROME = [
    (0.00, (40, 70, 170)), (0.14, (64, 120, 220)), (0.28, (120, 190, 250)), (0.40, (200, 240, 255)),
    (0.48, (255, 255, 255)), (0.53, (90, 40, 30)), (0.60, (170, 70, 30)), (0.70, (235, 130, 40)),
    (0.82, (255, 190, 70)), (0.92, (255, 235, 150)),
]
SLASH = (230, 255, 250, 255)
SLASH_GLOW = (60, 230, 200, 255)
SPEED = [(255, 80, 150, 255), (255, 170, 60, 255)]
RIBBON = (190, 20, 50, 255)
RIBBON_DARK = (110, 8, 30, 255)
RIBBON_TEXT = (255, 240, 200, 255)


def letters(text, scale):
    """1-bit capitals from the 8 px font, scaled by whole pixels. Returns an 'L' mask with tight bounds."""
    font = ImageFont.truetype(FONT, 8)
    probe = Image.new("L", (len(text) * 8 + 8, 12), 0)
    draw = ImageDraw.Draw(probe)
    draw.fontmode = "1"
    draw.text((0, 0), text, font=font, fill=255)
    mask = probe.crop(probe.getbbox())
    return mask.resize((mask.width * scale, mask.height * scale), Image.NEAREST)


def slant(mask, step):
    """Italic by whole pixels: each band of `step` rows shifts one pixel right of the band below it."""
    shift = mask.height // step + 1
    out = Image.new("L", (mask.width + shift, mask.height), 0)
    for y in range(mask.height):
        offset = (mask.height - 1 - y) // step
        out.paste(mask.crop((0, y, mask.width, y + 1)), (offset, y))
    return out


def chrome(mask):
    """Colours the letters with hard chrome bands and a one-pixel white top edge on every stroke."""
    out = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    pixels, src = out.load(), mask.load()
    for y in range(mask.height):
        t = y / max(1, mask.height - 1)
        colour = [c for edge, c in CHROME if t >= edge][-1]
        for x in range(mask.width):
            if src[x, y]:
                top_edge = y == 0 or not src[x, y - 1]
                pixels[x, y] = HIGHLIGHT if top_edge and t < 0.5 else (*colour, 255)
    return out


def dilate(mask, radius):
    out = Image.new("L", (mask.width + radius * 2, mask.height + radius * 2), 0)
    for dx in range(-radius, radius + 1):
        for dy in range(-radius, radius + 1):
            if abs(dx) + abs(dy) <= radius + (radius > 1):
                out.paste(255, (radius + dx, radius + dy), mask)
    return out


def holes(mask, size):
    """Enclosed background (letter counters) of `mask`, placed on a canvas of `size`."""
    canvas = Image.new("L", (size[0] + 2, size[1] + 2), 0)
    canvas.paste(mask, (1, 1))
    ImageDraw.floodfill(canvas, (0, 0), 128)
    return canvas.point(lambda v: 255 if v == 0 else 0).crop((1, 1, size[0] + 1, size[1] + 1))


def word(text, scale, step):
    """One logo line: extrusion, ink outline and chrome face, as RGBA."""
    face_mask = slant(letters(text, scale), step)
    pad, depth = 1, 4
    size = (face_mask.width + pad * 2 + depth, face_mask.height + pad * 2 + depth)
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    outline = dilate(face_mask, pad)
    # Extrusion: the outlined shape stepped down (and right every other step), back layers first. It never fills
    # a letter's counters, so O, R and B stay open.
    counters = holes(outline, size)
    for layer in range(depth, 0, -1):
        colour = EXTRUDE[min(len(EXTRUDE) - 1, (layer - 1) * len(EXTRUDE) // depth)]
        shifted = Image.new("L", size, 0)
        shifted.paste(outline, (layer // 2, layer))
        out.paste(Image.new("RGBA", size, colour), (0, 0), ImageChops.subtract(shifted, counters))
    out.paste(Image.new("RGBA", outline.size, INK), (0, 0), outline)
    face = chrome(face_mask)
    out.alpha_composite(face, (pad, pad))
    return out


def ribbon(text, width):
    font = ImageFont.truetype(FONT, 8)
    height = 14
    out = Image.new("RGBA", (width, height + 2), (0, 0, 0, 0))
    draw = ImageDraw.Draw(out)
    draw.fontmode = "1"
    draw.polygon([(6, 0), (width - 1, 0), (width - 7, height - 1), (0, height - 1)], fill=RIBBON)
    draw.line([(1, height), (width - 7, height)], fill=RIBBON_DARK)
    draw.line([(0, height + 1), (width - 8, height + 1)], fill=INK)
    text_width = int(draw.textlength(text, font=font))
    draw.text(((width - text_width) // 2, 3), text, font=font, fill=RIBBON_TEXT)
    return out


def main():
    top = word("RONIN", 5, 4)
    bottom = word("RUMBLE", 6, 4)
    width = max(top.width, bottom.width) + 40
    tagline = ribbon("TYPE. STRIKE. SURVIVE.", 210)
    height = top.height + bottom.height + tagline.height + 6
    logo = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    draw = ImageDraw.Draw(logo)

    top_x = (width - top.width) // 2 - 14
    bottom_x = (width - bottom.width) // 2 + 6

    # Speed lines streaking in from the left, stopping short of each word.
    for index, (y, left) in enumerate(((10, top_x), (18, top_x), (26, top_x), (top.height + 14, bottom_x),
                                       (top.height + 24, bottom_x), (top.height + 34, bottom_x))):
        length = left - (6, 20, 2, 14, 4, 26)[index]
        draw.line([(0, y), (length - 8, y)], fill=SPEED[index % 2])
        draw.line([(length - 4, y), (length - 1, y)], fill=SPEED[index % 2])
    logo.alpha_composite(top, (top_x, 0))
    logo.alpha_composite(bottom, (bottom_x, top.height - 4))

    # Katana slash across RONIN: a bright core with a teal edge, tapering at both ends.
    start, end = (top_x + top.width // 3, top.height - 8), (top_x + top.width + 14, 2)
    steps = end[0] - start[0]
    for i in range(steps + 1):
        x = start[0] + i
        y = round(start[1] + (end[1] - start[1]) * i / steps)
        thickness = 1 if steps * 0.2 < i < steps * 0.8 else 0
        for t in range(-thickness, thickness + 1):
            if 0 <= y + t < height:
                logo.putpixel((x, y + t), SLASH if abs(t) < thickness else SLASH_GLOW)

    logo.alpha_composite(tagline, ((width - tagline.width) // 2 + 4, top.height + bottom.height - 2))
    logo = logo.crop(logo.getbbox())
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    logo.save(OUT)
    print(f"{os.path.relpath(OUT, ROOT)}: {logo.width}x{logo.height}")


main()
