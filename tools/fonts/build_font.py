"""Builds assets/fonts/GrooveSans.ttf and GrooveDisplay.ttf. GrooveSans is Alegreya Sans Bold plus bold pad glyphs for the combo tags and legend.

Run from the repo root:  python tools/fonts/build_font.py

Alegreya Sans (SIL OFL 1.1, tools/fonts/OFL-AlegreyaSans.txt) is the UI's body face. The combo symbols must read
as one family at a glance, at the same weight and size, so every pad glyph (arrows, the four action shapes, and
the modifier and UI marks) is drawn here as a bold vector shape and replaces whatever the source font had. The
modified font is renamed Groove Sans so it is never confused with the original.
"""

import math
import os

from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SOURCE = os.path.join(HERE, "AlegreyaSans-Bold.ttf")
OUT = os.path.join(ROOT, "assets", "fonts", "GrooveSans.ttf")
FAMILY = "Groove Sans"

# Glyph box in font units (1000 per em; capitals are 644 tall): a 700-unit square centred a little above the
# middle of the capitals, with 70 units of side bearing.
SIZE = 700
CX, CY = 70 + SIZE / 2, 300
ADVANCE = SIZE + 140
STROKE = 118


def contour(pen, points, clockwise=True):
    """One closed polygon. TrueType fills by winding: solid shapes clockwise, holes anticlockwise (y up)."""
    area = sum(x0 * y1 - x1 * y0 for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]))
    if (area < 0) != clockwise:
        points = points[::-1]
    pen.moveTo(tuple(round(v) for v in points[0]))
    for point in points[1:]:
        pen.lineTo(tuple(round(v) for v in point))
    pen.closePath()


def circle(radius, steps=40, start=0.0, end=360.0):
    return [(CX + radius * math.cos(math.radians(a)), CY + radius * math.sin(math.radians(a)))
            for a in (start + (end - start) * i / steps for i in range(steps + (0 if end - start >= 360 else 1)))]


def regular(sides, radius, rotation):
    return [(CX + radius * math.cos(math.radians(rotation + 360 * i / sides)),
             CY + radius * math.sin(math.radians(rotation + 360 * i / sides))) for i in range(sides)]


def rotate(points, degrees):
    a = math.radians(degrees)
    return [(CX + (x - CX) * math.cos(a) - (y - CY) * math.sin(a),
             CY + (x - CX) * math.sin(a) + (y - CY) * math.cos(a)) for x, y in points]


def ring(pen, outer, inner):
    contour(pen, outer, clockwise=True)
    contour(pen, inner, clockwise=False)


def arrow_up(scale=1.0, dy=0.0, shaft=170):
    """An upward arrow filling the glyph box: a broad head over a thick shaft."""
    h = SIZE * scale
    top, bottom = CY + h / 2 + dy, CY - h / 2 + dy
    head_w, head_h = 600 * scale, 330 * scale
    s = shaft * scale / 2
    neck = top - head_h
    return [(CX, top), (CX + head_w / 2, neck), (CX + s, neck), (CX + s, bottom), (CX - s, bottom), (CX - s, neck),
            (CX - head_w / 2, neck)]


def draw_shapes():
    glyphs = {}

    def glyph(code, build):
        pen = TTGlyphPen(None)
        build(pen)
        glyphs[code] = pen.glyph()

    for code, degrees in ((0x2191, 0), (0x2192, -90), (0x2193, 180), (0x2190, 90)):  # ↑ → ↓ ←
        glyph(code, lambda pen, d=degrees: contour(pen, rotate(arrow_up(), d)))
    glyph(0x25CB, lambda pen: ring(pen, circle(SIZE / 2), circle(SIZE / 2 - STROKE)))  # ○
    # △: the inner triangle's inradius is the outer one's minus the stroke.
    glyph(0x25B3, lambda pen: ring(pen, regular(3, SIZE * 0.58, 90),
                                   regular(3, SIZE * 0.58 - 2 * STROKE, 90)))
    half = SIZE * 0.44
    glyph(0x25A1, lambda pen: ring(pen, regular(4, half * math.sqrt(2), 45),
                                   regular(4, (half - STROKE) * math.sqrt(2), 45)))  # □
    glyph(0x25C7, lambda pen: ring(pen, regular(4, SIZE / 2, 90),
                                   regular(4, SIZE / 2 - STROKE * math.sqrt(2), 90)))  # ◇

    def cross(pen):
        bar = [(CX - SIZE / 2, CY - 75), (CX + SIZE / 2, CY - 75), (CX + SIZE / 2, CY + 75), (CX - SIZE / 2, CY + 75)]
        contour(pen, rotate(bar, 45))
        contour(pen, rotate(bar, -45))
    glyph(0x2715, cross)  # ✕

    def anticlockwise(pen):
        r = SIZE / 2 - 20
        arc = circle(r, 32, 70, 380) + circle(r - STROKE, 32, 70, 380)[::-1]
        contour(pen, arc)
        tip = (CX + (r - STROKE / 2) * math.cos(math.radians(70)), CY + (r - STROKE / 2) * math.sin(math.radians(70)))
        contour(pen, [(tip[0] - 150, tip[1] + 30), (tip[0] + 150, tip[1] + 180), (tip[0] + 130, tip[1] - 170)])
    glyph(0x21BA, anticlockwise)  # ↺

    def exchange(pen):
        arrow = arrow_up(0.62, shaft=130)
        contour(pen, [(x, y + 170) for x, y in rotate(arrow, -90)])
        contour(pen, [(x, y - 170) for x, y in rotate(arrow, 90)])
    glyph(0x21C4, exchange)  # ⇄

    def heart(pen):
        points = []
        for i in range(48):
            t = 2 * math.pi * i / 48
            x = 16 * math.sin(t) ** 3
            y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
            points.append((CX + x * SIZE / 34, CY + 30 + y * SIZE / 34))
        contour(pen, points)
    glyph(0x2665, heart)  # ♥
    glyph(0x25B6, lambda pen: contour(pen, regular(3, SIZE * 0.5, 0)))  # ▶
    return glyphs


def build_display():
    """Groove Display: Shrikhand (SIL OFL 1.1, tools/fonts/OFL-Shrikhand.txt), a fat 70s italic for the logo,
    titles and big numbers, renamed so it is never confused with the original."""
    font = TTFont(os.path.join(HERE, "Shrikhand-Regular.ttf"))
    if "DSIG" in font:
        del font["DSIG"]  # The signature no longer matches once the names change.
    for record in font["name"].names:
        if record.nameID in (1, 4, 16):
            record.string = "Groove Display"
        elif record.nameID in (2, 17):
            record.string = "Regular"
        elif record.nameID == 3:
            record.string = "Groove Display Regular"
        elif record.nameID == 6:
            record.string = "GrooveDisplay-Regular"
    path = os.path.join(ROOT, "assets", "fonts", "GrooveDisplay.ttf")
    font.save(path)
    print(f"{os.path.relpath(path, ROOT)}: Shrikhand renamed")


def main():
    build_display()
    font = TTFont(SOURCE)
    order = list(font.getGlyphOrder())
    cmap = font.getBestCmap()
    for code, shape in draw_shapes().items():
        name = cmap.get(code, f"uni{code:04X}")
        if name not in font["glyf"]:
            order.append(name)
        font["glyf"][name] = shape
        shape.recalcBounds(font["glyf"])
        font["hmtx"][name] = (ADVANCE, shape.xMin if hasattr(shape, "xMin") else 0)
        for table in font["cmap"].tables:
            if table.isUnicode():
                table.cmap[code] = name
    # Alegreya defaults to old-style figures; scores and counters read better as tabular lining figures, which
    # also keep a rolling score from jittering.
    lining = {code: f"{cmap[code]}.tf" for code in range(ord("0"), ord("9") + 1)}
    for table in font["cmap"].tables:
        if table.isUnicode():
            table.cmap.update({code: name for code, name in lining.items() if code in table.cmap})
    font.setGlyphOrder(order)
    font["glyf"].glyphOrder = order
    for record in font["name"].names:
        if record.nameID in (1, 4, 16):
            record.string = FAMILY
        elif record.nameID == 3:
            record.string = f"{FAMILY} Bold"
        elif record.nameID == 6:
            record.string = "GrooveSans-Bold"
        elif record.nameID == 5:
            record.string = f"{record.toUnicode()}; Groove Fist pad glyphs"
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    font.save(OUT)
    check = TTFont(OUT).getBestCmap()
    assert all(code in check for code in draw_shapes()), "glyphs missing after save"
    print(f"{os.path.relpath(OUT, ROOT)}: {len(draw_shapes())} pad glyphs")


main()
