"""Builds the Ronin Rumble title logo: assets/ui/logo.png (ART_STYLE section 11). All original artwork.

Run from the repo root:  python tools/logo/build_logo.py

An emblem drawn from the game itself, the hero's brass ring with its eight lane notches around a glowing teal
crystal, crossed by a katana; the title in the engraved display serif (assets/fonts/RoninDisplay.ttf) with a
molten-gold fill, a dark outline and a soft shadow; and the tagline between two brass rules. Drawn at twice the
size and downsampled, so every edge is smooth.
"""

import math
import os

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FONT = os.path.join(ROOT, "assets", "fonts", "RoninDisplay.ttf")
OUT = os.path.join(ROOT, "assets", "ui", "logo.png")
S = 2  # Supersampling factor.
W, H = 1400 * S, 620 * S

GOLD_TOP = (255, 236, 176)
GOLD_MID = (232, 178, 84)
GOLD_LOW = (150, 92, 38)
INK = (22, 16, 20, 255)
BRASS = (196, 146, 72, 255)
BRASS_DARK = (110, 76, 40, 255)
TEAL = (110, 236, 220)


def gradient_fill(mask, top, mid, low):
    """Paints `mask` with a vertical three-stop gradient over the mask's own height."""
    box = mask.getbbox()
    fill = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    if not box:
        return fill
    y0, y1 = box[1], box[3]
    draw = ImageDraw.Draw(fill)
    for y in range(y0, y1):
        t = (y - y0) / max(1, y1 - y0 - 1)
        a, b, u = (top, mid, t / 0.5) if t < 0.5 else (mid, low, (t - 0.5) / 0.5)
        draw.line((0, y, mask.width, y), fill=tuple(int(a[i] + (b[i] - a[i]) * u) for i in range(3)) + (255,))
    out = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    out.paste(fill, (0, 0), mask)
    return out


def emblem(size):
    """The beat ring: a brass band with eight lane notches, a teal crystal glow inside, a katana across."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    c, r = size / 2, size * 0.4
    glow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse((c - r * 0.75, c - r * 0.75, c + r * 0.75, c + r * 0.75), fill=TEAL + (150,))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(size * 0.06)))
    draw = ImageDraw.Draw(img)
    band = size * 0.055
    draw.ellipse((c - r - band, c - r - band, c + r + band, c + r + band), fill=INK)
    draw.ellipse((c - r - band * 0.6, c - r - band * 0.6, c + r + band * 0.6, c + r + band * 0.6), fill=BRASS)
    draw.ellipse((c - r + band * 0.6, c - r + band * 0.6, c + r - band * 0.6, c + r - band * 0.6), fill=INK)
    draw.ellipse((c - r + band, c - r + band, c + r - band, c + r - band), fill=(0, 0, 0, 0))
    for lane in range(8):  # Lane notches: a bright tick on the band for each of the eight directions.
        a = lane * math.pi / 4
        for width, colour, reach in ((band * 0.9, INK, 1.9), (band * 0.45, GOLD_TOP + (255,), 1.5)):
            x0, y0 = c + math.sin(a) * (r - band * reach), c - math.cos(a) * (r - band * reach)
            x1, y1 = c + math.sin(a) * (r + band * reach), c - math.cos(a) * (r + band * reach)
            draw.line((x0, y0, x1, y1), fill=colour, width=int(width))
    # A four-point crystal at the centre.
    k = size * 0.1
    draw.polygon([(c, c - k * 1.5), (c + k * 0.7, c), (c, c + k * 1.5), (c - k * 0.7, c)], fill=INK)
    draw.polygon([(c, c - k * 1.3), (c + k * 0.55, c), (c, c + k * 1.3), (c - k * 0.55, c)], fill=TEAL + (255,))
    draw.polygon([(c, c - k * 1.3), (c + k * 0.55, c), (c, c)], fill=(220, 255, 250, 255))
    # The katana: a long slim blade from lower left to upper right, with a guard and wrapped grip.
    a = math.radians(-35)
    ux, uy = math.cos(a), math.sin(a)
    px, py = -uy, ux

    def at(t, s):
        return (c + ux * t + px * s, c + uy * t + py * s)

    blade = [at(-size * 0.2, -size * 0.012), at(size * 0.5, -size * 0.004), at(size * 0.53, size * 0.01),
             at(-size * 0.2, size * 0.014)]
    outline = [at(-size * 0.21, -size * 0.022), at(size * 0.51, -size * 0.014), at(size * 0.55, size * 0.012),
               at(-size * 0.21, size * 0.024)]
    draw.polygon(outline, fill=INK)
    draw.polygon(blade, fill=(232, 240, 244, 255))
    draw.line([at(-size * 0.19, -size * 0.004), at(size * 0.5, -size * 0.002)], fill=(255, 255, 255, 255), width=S)
    draw.polygon([at(-size * 0.235, -size * 0.05), at(-size * 0.205, -size * 0.05), at(-size * 0.205, size * 0.05),
                  at(-size * 0.235, size * 0.05)], fill=BRASS)
    for step in range(6):
        t = -size * (0.25 + step * 0.035)
        draw.polygon([at(t, -size * 0.02), at(t - size * 0.03, -size * 0.02), at(t - size * 0.03, size * 0.02),
                      at(t, size * 0.02)], fill=INK if step % 2 else (60, 40, 70, 255))
    return img


def title(text, size):
    font = ImageFont.truetype(FONT, size)
    box = font.getbbox(text)
    pad = size // 4
    mask = Image.new("L", (box[2] - box[0] + pad * 2, box[3] - box[1] + pad * 2), 0)
    ImageDraw.Draw(mask).text((pad - box[0], pad - box[1]), text, font=font, fill=255)
    stroke = mask.filter(ImageFilter.MaxFilter(size // 18 * 2 + 1))
    shadow = stroke.filter(ImageFilter.GaussianBlur(size // 14))
    out = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    out.paste((0, 0, 0, 150), (size // 30, size // 18), shadow)
    out.paste(INK, (0, 0), stroke)
    out.alpha_composite(gradient_fill(mask, GOLD_TOP, GOLD_MID, GOLD_LOW))
    # A thin engraved highlight across the upper third of the letters.
    line = Image.new("L", mask.size, 0)
    ImageDraw.Draw(line).rectangle((0, int(mask.height * 0.42), mask.width, int(mask.height * 0.44)), fill=120)
    out.alpha_composite(Image.merge("RGBA", (*(Image.new("L", mask.size, 255),) * 3, ImageChops.multiply(line, mask))))
    return out


def tagline(text, size, width):
    font = ImageFont.truetype(FONT, size)
    box = font.getbbox(text)
    out = Image.new("RGBA", (width, size * 2), (0, 0, 0, 0))
    draw = ImageDraw.Draw(out)
    tw = box[2] - box[0]
    x = (width - tw) // 2
    y = size // 2
    draw.text((x - box[0] + S * 2, y - box[1] + S * 2), text, font=font, fill=(0, 0, 0, 160))
    draw.text((x - box[0], y - box[1]), text, font=font, fill=(244, 228, 196, 255))
    mid = y + (box[3] - box[1]) // 2
    gap = size
    for x0, x1 in ((x - gap - width // 5, x - gap), (x + tw + gap, x + tw + gap + width // 5)):
        draw.line((x0, mid, x1, mid), fill=BRASS, width=S * 3)
        draw.ellipse((x1 - S * 5 if x0 < x else x0 - S * 5, mid - S * 5, (x1 if x0 < x else x0) + S * 5, mid + S * 5),
                     fill=GOLD_TOP + (255,))
    return out


def main():
    logo = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    mark = emblem(int(H * 0.5))
    logo.alpha_composite(mark, ((W - mark.width) // 2, 0))
    words = title("RONIN RUMBLE", int(H * 0.25))
    top = int(H * 0.44)
    logo.alpha_composite(words, ((W - words.width) // 2, top))
    tag = tagline("TYPE. STRIKE. SURVIVE.", int(H * 0.055), W)
    logo.alpha_composite(tag, (0, top + words.height - int(H * 0.04)))
    logo = logo.crop(logo.getbbox())
    logo = logo.resize((logo.width // S, logo.height // S), Image.LANCZOS)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    logo.save(OUT)
    print(f"{os.path.relpath(OUT, ROOT)}: {logo.width}x{logo.height}")


main()
