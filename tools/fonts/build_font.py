"""Builds assets/fonts/RoninPixel.ttf: Press Start 2P plus pixel glyphs for the combo symbols.

Run from the repo root:  python tools/fonts/build_font.py

Press Start 2P (SIL OFL 1.1, tools/fonts/OFL.txt) draws on an 8 px grid of 125 font units, capitals filling
the top 7x7 pixels of the cell above the baseline. It has the arrows, x, heart and play glyphs but not the
pad-style shapes the combo tags use, so they are drawn here on the same grid. "Press Start 2P" is a Reserved
Font Name, so the modified font is renamed.
"""

import os

from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SOURCE = os.path.join(HERE, "PressStart2P-Regular.ttf")
OUT = os.path.join(ROOT, "assets", "fonts", "RoninPixel.ttf")
UNIT = 125
FAMILY = "Ronin Pixel"

# 7x7 pixel art, top row first; '#' is ink. Bold strokes match the weight of the font's capitals.
GLYPHS = {
    0x25CB: [  # ○ white circle
        "..###..",
        ".#####.",
        "##...##",
        "##...##",
        "##...##",
        ".#####.",
        "..###..",
    ],
    0x25B3: [  # △ white up-pointing triangle
        "...#...",
        "..###..",
        "..#.#..",
        ".##.##.",
        ".#...#.",
        "##...##",
        "#######",
    ],
    0x25A1: [  # □ white square
        "#######",
        "#######",
        "##...##",
        "##...##",
        "##...##",
        "#######",
        "#######",
    ],
    0x25C7: [  # ◇ white diamond
        "...#...",
        "..###..",
        ".##.##.",
        "##...##",
        ".##.##.",
        "..###..",
        "...#...",
    ],
    0x2715: [  # ✕ multiplication x (bold)
        "##...##",
        "###.###",
        ".#####.",
        "..###..",
        ".#####.",
        "###.###",
        "##...##",
    ],
    0x21BA: [  # ↺ anticlockwise open circle arrow
        ".#.###.",
        "####..#",
        ".#....#",
        "......#",
        "#.....#",
        ".#...#.",
        "..###..",
    ],
    0x21C4: [  # ⇄ right arrow over left arrow
        "....#..",
        "#######",
        "....#..",
        ".......",
        "..#....",
        "#######",
        "..#....",
    ],
}


def draw(rows):
    pen = TTGlyphPen(None)
    for row_index, row in enumerate(rows):
        top = (7 - row_index + 1) * UNIT  # The top row spans 875..1000, like the capitals.
        x = 0
        while x < len(row):
            if row[x] != "#":
                x += 1
                continue
            start = x
            while x < len(row) and row[x] == "#":
                x += 1
            # One clockwise rectangle per horizontal run.
            pen.moveTo((start * UNIT, top - UNIT))
            pen.lineTo((start * UNIT, top))
            pen.lineTo((x * UNIT, top))
            pen.lineTo((x * UNIT, top - UNIT))
            pen.closePath()
    return pen.glyph()


def main():
    font = TTFont(SOURCE)
    order = list(font.getGlyphOrder())
    for code, rows in GLYPHS.items():
        assert len(rows) == 7 and all(len(r) == 7 for r in rows), hex(code)
        name = f"uni{code:04X}"
        assert code not in font.getBestCmap(), f"{name} already exists"
        font["glyf"][name] = draw(rows)
        order.append(name)
        lsb = min(r.index("#") for r in rows if "#" in r) * UNIT
        font["hmtx"][name] = (1000, lsb)
        for table in font["cmap"].tables:
            if table.isUnicode():
                table.cmap[code] = name
    # The source cell is exactly 8 px tall (ascent 1000, descent 0), so wrapped lines touch. One pixel above and
    # below gives 10 px lines; Godot's text server reads the hhea metrics, the others are kept in step.
    font["hhea"].ascent, font["hhea"].descent, font["hhea"].lineGap = 1000 + UNIT, -UNIT, 0
    os2 = font["OS/2"]
    os2.sTypoAscender, os2.sTypoDescender, os2.sTypoLineGap = 1000 + UNIT, -UNIT, 0
    os2.usWinAscent, os2.usWinDescent = 1000 + UNIT, UNIT
    font.setGlyphOrder(order)
    font["glyf"].glyphOrder = order
    for record in font["name"].names:
        if record.nameID in (1, 3, 4, 16):
            record.string = FAMILY if record.nameID != 3 else f"{FAMILY} Regular"
        elif record.nameID == 6:
            record.string = "RoninPixel-Regular"
        elif record.nameID == 5:
            record.string = f"{record.toUnicode()}; Ronin Rumble pad glyphs"
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    font.save(OUT)
    check = TTFont(OUT).getBestCmap()
    assert all(code in check for code in GLYPHS), "glyphs missing after save"
    print(f"{os.path.relpath(OUT, ROOT)}: {len(GLYPHS)} glyphs added")


main()
