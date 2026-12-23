"""Builds the Groove Fist title logo: assets/ui/logo.png (ART_STYLE section 13). All original artwork.

Run from the repo root:  python tools/logo/build_logo.py

A mirror ball with a gloved fist punching out of it and four sparkles; GROOVE FIST in the fat 70s italic
(assets/fonts/GrooveDisplay.ttf) with a sunset-chrome fill, a horizon highlight, a deep violet 3D extrude, a dark
outline and a neon cyan glow; and the tagline in the body face between two pink rules. Drawn at twice the size
and downsampled, so every edge is smooth.
"""

import math
import os

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DISPLAY = os.path.join(ROOT, "assets", "fonts", "GrooveDisplay.ttf")
BODY = os.path.join(ROOT, "assets", "fonts", "GrooveSans.ttf")
OUT = os.path.join(ROOT, "assets", "ui", "logo.png")
S = 2  # Supersampling factor.
W, H = 1500 * S, 700 * S

INK = (20, 8, 34, 255)
EXTRUDE_NEAR = (120, 30, 140)
EXTRUDE_FAR = (46, 12, 70)
SUNSET = [(0.0, (255, 246, 150)), (0.38, (255, 176, 64)), (0.5, (255, 255, 255)), (0.53, (255, 110, 170)),
          (0.8, (236, 48, 160)), (1.0, (150, 40, 190))]
CYAN = (60, 240, 255)
PINK = (255, 70, 180)
GLOVE = [(0.0, (255, 120, 120)), (0.55, (226, 34, 64)), (1.0, (130, 10, 40))]


def ramp(stops, t):
    for (t0, c0), (t1, c1) in zip(stops, stops[1:]):
        if t <= t1:
            u = 0.0 if t1 == t0 else (t - t0) / (t1 - t0)
            return tuple(int(c0[i] + (c1[i] - c0[i]) * u) for i in range(3))
    return stops[-1][1]


def gradient_fill(mask, stops):
    """Paints `mask` with a vertical gradient over the mask's own height."""
    box = mask.getbbox()
    fill = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    if not box:
        return fill
    y0, y1 = box[1], box[3]
    draw = ImageDraw.Draw(fill)
    for y in range(y0, y1):
        draw.line((0, y, mask.width, y), fill=ramp(stops, (y - y0) / max(1, y1 - y0 - 1)) + (255,))
    out = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    out.paste(fill, (0, 0), mask)
    return out


def glow(mask, colour, radius, strength=1.0):
    blurred = mask.filter(ImageFilter.GaussianBlur(radius))
    if strength != 1.0:
        blurred = blurred.point(lambda v: min(255, int(v * strength)))
    out = Image.new("RGBA", mask.size, colour + (0,))
    out.putalpha(blurred)
    return out


def sparkle(draw, x, y, r, colour):
    """A four-point star: two thin diamonds crossed."""
    k = r * 0.16
    draw.polygon([(x, y - r), (x + k, y - k), (x + r, y), (x + k, y + k), (x, y + r), (x - k, y + k), (x - r, y),
                  (x - k, y - k)], fill=colour)


def mirror_ball(size):
    """A faceted ball: rows of tiles that narrow toward the poles, lit from the upper left, with a hanging cord."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    c, r = size / 2, size * 0.44
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).ellipse((c - r, c - r, c + r, c + r), fill=255)
    tiles = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(tiles)
    rows = 12

    def at(lat, lon):
        return (c + r * math.cos(lat) * math.sin(lon), c + r * math.sin(lat))

    for row in range(rows):
        lat0 = -math.pi / 2 + math.pi * row / rows
        lat1 = -math.pi / 2 + math.pi * (row + 1) / rows
        cols = max(4, round(20 * math.cos((lat0 + lat1) / 2)))
        for col in range(cols):
            lon0 = -math.pi / 2 + math.pi * col / cols
            lon1 = -math.pi / 2 + math.pi * (col + 1) / cols
            corners = [at(lat0, lon0), at(lat0, lon1), at(lat1, lon1), at(lat1, lon0)]
            mx = sum(x for x, _ in corners) / 4
            my = sum(y for _, y in corners) / 4
            # Pull each corner toward the tile centre, leaving dark grout between the mirrors.
            inset = [(mx + (x - mx) * 0.82, my + (y - my) * 0.82) for x, y in corners]
            # Facets facing the light (upper left) are bright, the far side falls to violet.
            lat, lon = (lat0 + lat1) / 2, (lon0 + lon1) / 2
            nx, ny, nz = math.cos(lat) * math.sin(lon), math.sin(lat), math.cos(lat) * math.cos(lon)
            light = max(0.0, -0.5 * nx - 0.55 * ny + 0.67 * nz)
            jitter = ((row * 7 + col * 13) % 5) / 5
            v = min(1.0, 0.1 + light * 0.75 + jitter * 0.2)
            colour = (int(70 + 185 * v), int(60 + 180 * v), int(120 + 135 * v), 255)
            if (row * 3 + col * 5) % 13 == 0:
                colour = PINK + (255,) if col % 2 else CYAN + (255,)
            draw.polygon(inset, fill=colour)
    base = Image.new("RGBA", (size, size), (34, 18, 60, 255))
    base.alpha_composite(tiles)
    ball = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ball.paste(base, (0, 0), mask)
    ring = mask.filter(ImageFilter.MaxFilter(int(size * 0.03) // 2 * 2 + 1))
    img.paste(INK, (0, 0), ring)
    img.alpha_composite(ball)
    shine = Image.new("L", (size, size), 0)
    ImageDraw.Draw(shine).ellipse((c - r * 0.62, c - r * 0.7, c - r * 0.12, c - r * 0.25), fill=110)
    shine = ImageChops.multiply(shine.filter(ImageFilter.GaussianBlur(size * 0.03)), mask)
    img.alpha_composite(Image.merge("RGBA", (*(Image.new("L", (size, size), 255),) * 3, shine)))
    return img


def fist(width):
    """A red boxing glove in side view, punching to the right: the padded fist, the thumb along its top, a cuff
    with a white band and laces at the wrist."""
    u = width / 100
    height = int(70 * u)
    img = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    glove = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(glove)
    d.ellipse((30 * u, 6 * u, 96 * u, 66 * u), fill=255)  # The padded fist.
    d.rounded_rectangle((18 * u, 14 * u, 60 * u, 60 * u), radius=14 * u, fill=255)  # The back of the hand.
    cuff = Image.new("L", img.size, 0)
    ImageDraw.Draw(cuff).rounded_rectangle((3 * u, 18 * u, 30 * u, 56 * u), radius=5 * u, fill=255)
    both = ImageChops.lighter(glove, cuff)
    img.paste(INK, (0, 0), both.filter(ImageFilter.MaxFilter(int(5 * u) // 2 * 2 + 1)))
    img.alpha_composite(gradient_fill(cuff, [(0.0, (255, 250, 252)), (1.0, (200, 190, 214))]))
    img.alpha_composite(gradient_fill(glove, GLOVE))
    draw = ImageDraw.Draw(img)
    line = max(S, int(2 * u))
    draw.line((30 * u, 18 * u, 30 * u, 56 * u), fill=INK, width=line)  # Where glove meets cuff.
    draw.rectangle((8 * u, 18 * u, 16 * u, 56 * u), fill=PINK + (255,))  # The cuff's band.
    for k in range(3):  # Laces.
        y = (26 + k * 10) * u
        draw.line((19 * u, y, 27 * u, y + 4 * u), fill=INK, width=line)
    # The thumb: a padded lobe lying along the top of the fist, with its seam.
    thumb = (34 * u, 4 * u, 78 * u, 30 * u)
    thumb_mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(thumb_mask).ellipse(thumb, fill=255)
    thumb_mask = ImageChops.multiply(thumb_mask, glove.filter(ImageFilter.MaxFilter(int(3 * u) // 2 * 2 + 1)))
    img.alpha_composite(gradient_fill(thumb_mask, [(0.0, (255, 150, 150)), (1.0, (232, 50, 80))]))
    draw.arc(thumb, 20, 200, fill=INK, width=line)
    draw.arc((66 * u, 22 * u, 92 * u, 56 * u), 280, 60, fill=(120, 10, 40, 255), width=line)  # Knuckle crease.
    shine = Image.new("L", img.size, 0)
    ImageDraw.Draw(shine).ellipse((44 * u, 12 * u, 76 * u, 22 * u), fill=200)
    shine = ImageChops.multiply(shine.filter(ImageFilter.GaussianBlur(2.5 * u)), glove)
    img.alpha_composite(Image.merge("RGBA", (*(Image.new("L", img.size, 255),) * 3, shine)))
    return img


def emblem(height):
    """The ball in the middle; the glove bursts out of its right side, trailing speed lines."""
    width = int(height * 1.9)
    img = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    ball = mirror_ball(int(height * 0.9))
    bx, by = (width - ball.width) // 2 - int(height * 0.12), (height - ball.height) // 2
    halo = Image.new("L", img.size, 0)
    ImageDraw.Draw(halo).ellipse((bx + ball.width * 0.12, by + ball.height * 0.12, bx + ball.width * 0.88,
                                  by + ball.height * 0.88), fill=255)
    img.alpha_composite(glow(halo, PINK, height * 0.06, 0.9))
    img.alpha_composite(ball, (bx, by))
    draw = ImageDraw.Draw(img)
    glove = fist(int(height * 0.62))
    gx, gy = bx + int(ball.width * 0.62), by + int(ball.height * 0.46)
    for k, (dy, length) in enumerate(((0.16, 0.34), (0.3, 0.46), (0.44, 0.3))):
        y = gy + glove.height * dy * 1.6
        x1 = gx + glove.width * 0.12
        for colour, w in ((INK, 0.035), ((CYAN if k % 2 else (255, 240, 120)) + (255,), 0.016)):
            draw.line((x1 - height * length, y, x1, y), fill=colour, width=int(height * w))
    img.alpha_composite(glove, (gx, gy))
    for x, y, r, colour in ((0.3, 0.12, 0.08, (255, 255, 255)), (0.64, 0.08, 0.055, CYAN), (0.24, 0.7, 0.045, PINK),
                            (0.88, 0.4, 0.05, (255, 240, 150))):
        sparkle(draw, width * x, height * y, height * r, colour + (255,))
    return img


def title(text, size):
    font = ImageFont.truetype(DISPLAY, size)
    box = font.getbbox(text)
    pad = int(size * 0.6)  # Room for the glow to fade out fully.
    depth = size // 9
    mask = Image.new("L", (box[2] - box[0] + pad * 2 + depth, box[3] - box[1] + pad * 2 + depth), 0)
    ImageDraw.Draw(mask).text((pad - box[0], pad - box[1]), text, font=font, fill=255)
    stroke = mask.filter(ImageFilter.MaxFilter(size // 14 * 2 + 1))
    out = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    # Neon glow around the whole word, then the extrude stepping down-right, then the face.
    solid = ImageChops.lighter(stroke, ImageChops.offset(stroke, depth, depth))
    out.alpha_composite(glow(solid, CYAN, size // 7, 1.6))
    for step in range(depth, 0, -1):
        tone = ramp([(0.0, EXTRUDE_NEAR), (1.0, EXTRUDE_FAR)], step / depth)
        layer = Image.new("RGBA", mask.size, (0, 0, 0, 0))
        layer.paste(INK, (0, 0), ImageChops.offset(stroke, step, step))
        layer.paste(tone + (255,), (0, 0), ImageChops.offset(mask, step, step))
        out.alpha_composite(layer)
    out.paste(INK, (0, 0), stroke)
    out.alpha_composite(gradient_fill(mask, SUNSET))
    # A thin white inner rim along the top edges of the letters.
    rim = ImageChops.subtract(mask, ImageChops.offset(mask, 0, size // 40))
    out.alpha_composite(Image.merge("RGBA", (*(Image.new("L", mask.size, 255),) * 3, rim.point(lambda v: v * 3 // 4))))
    return out


def tagline(text, size, width):
    font = ImageFont.truetype(BODY, size)
    spaced = " ".join(text)
    box = font.getbbox(spaced)
    out = Image.new("RGBA", (width, size * 3), (0, 0, 0, 0))
    tw = box[2] - box[0]
    x = (width - tw) // 2
    y = size
    mask = Image.new("L", out.size, 0)
    ImageDraw.Draw(mask).text((x - box[0], y - box[1]), spaced, font=font, fill=255)
    out.alpha_composite(glow(mask, CYAN, size // 4, 1.4))
    out.paste(INK, (0, 0), mask.filter(ImageFilter.MaxFilter(5)))
    out.paste((236, 255, 255, 255), (0, 0), mask)
    draw = ImageDraw.Draw(out)
    mid = y + (box[3] - box[1]) // 2
    gap = size
    for x0, x1 in ((x - gap - width // 6, x - gap), (x + tw + gap, x + tw + gap + width // 6)):
        draw.line((x0, mid, x1, mid), fill=INK, width=S * 7)
        draw.line((x0, mid, x1, mid), fill=PINK + (255,), width=S * 3)
        sparkle(draw, x1 if x0 < x else x0, mid, S * 12, (255, 255, 255, 255))
    return out


def main():
    logo = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    mark = emblem(int(H * 0.46))
    logo.alpha_composite(mark, ((W - mark.width) // 2, 0))
    groove, fist_word = title("GROOVE", int(H * 0.27)), title("FIST", int(H * 0.27))
    gap = -int(H * 0.245)  # The words' padding overlaps; this leaves about one letter-width of space.
    words = Image.new("RGBA", (groove.width + fist_word.width + gap, max(groove.height, fist_word.height)), (0, 0, 0, 0))
    words.alpha_composite(fist_word, (groove.width + gap, 0))
    words.alpha_composite(groove, (0, 0))
    top = int(H * 0.26)
    logo.alpha_composite(words, ((W - words.width) // 2, top))
    tag = tagline("TYPE. PUNCH. GROOVE.", int(H * 0.05), W)
    logo.alpha_composite(tag, (0, top + words.height - int(H * 0.19)))
    logo = logo.crop(logo.getbbox())
    logo = logo.resize((logo.width // S, logo.height // S), Image.LANCZOS)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    logo.save(OUT)
    print(f"{os.path.relpath(OUT, ROOT)}: {logo.width}x{logo.height}")


main()
