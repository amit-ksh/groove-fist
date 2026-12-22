"""Generates the street arena's pixel-art textures into assets/textures/ (ART_STYLE section 10).

Run from the repo root:  python tools/textures/build_textures.py

Everything is drawn pixel by pixel from a fixed seed, so reruns are identical. Textures are tiny (8 texels per
metre on the ground) and the game samples them with nearest filtering and no mipmaps.
"""

import math
import os
import random

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "assets", "textures")

INK = (30, 18, 40)


def save(image, name):
    os.makedirs(OUT, exist_ok=True)
    image.save(os.path.join(OUT, name))
    print(f"assets/textures/{name}: {image.width}x{image.height}")


def speckle(image, rng, colours, density):
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            if rng.random() < density:
                pixels[x, y] = rng.choice(colours)


def asphalt(rng):
    """32x32 = 4 m of road: blue-grey grain, a few tar seams. Tiles seamlessly."""
    image = Image.new("RGB", (32, 32), (80, 78, 96))
    speckle(image, rng, [(96, 94, 112), (66, 64, 80)], 0.22)
    speckle(image, rng, [(112, 110, 126)], 0.02)
    pixels = image.load()
    # A tar seam wandering across, wrapping at the edges.
    x = 5
    for y in range(32):
        pixels[x % 32, y] = (56, 54, 68)
        x += rng.choice((0, 0, 1, -1))
    for _ in range(3):  # Pebble clusters.
        cx, cy = rng.randrange(32), rng.randrange(32)
        for dx, dy in ((0, 0), (1, 0), (0, 1)):
            pixels[(cx + dx) % 32, (cy + dy) % 32] = (118, 114, 128)
    return image


def sidewalk(rng):
    """32x32 = 4 m: four 2 m concrete slabs with grout, light top-left edges and a little wear."""
    image = Image.new("RGB", (32, 32), (156, 144, 132))
    speckle(image, rng, [(166, 154, 142), (144, 132, 122)], 0.18)
    pixels = image.load()
    for i in range(32):
        for line in (0, 16):
            pixels[i, line] = (106, 96, 92)
            pixels[line, i] = (106, 96, 92)
            pixels[i, line + 1] = (174, 162, 150)
            pixels[line + 1, i] = (174, 162, 150)
    for _ in range(2):  # Gum spots and cracks.
        cx, cy = rng.randrange(3, 14), rng.randrange(3, 14)
        pixels[cx, cy] = (120, 110, 104)
        pixels[cx + 16, cy + 9] = (120, 110, 104)
    return image


def barrier():
    """32x8 strip for the arena's low walls: red and white hazard chevrons between dark rails."""
    image = Image.new("RGB", (32, 8), (226, 222, 214))
    pixels = image.load()
    for y in range(8):
        for x in range(32):
            if y in (0, 7):
                pixels[x, y] = INK
            elif y == 1:
                pixels[x, y] = (246, 242, 232)
            elif ((x + y) // 4) % 2 == 0:
                pixels[x, y] = (200, 40, 52)
    return image


def facade(rng, wall, trim, glow, awning):
    """32x64 = 4 m x 8 m storefront: shop window and awning below, two floors of windows above, a cornice."""
    image = Image.new("RGB", (32, 64), wall)
    draw = ImageDraw.Draw(image)
    pixels = image.load()
    shade = tuple(max(0, c - 22) for c in wall)
    for y in range(0, 64, 4):  # Brick or panel courses.
        for x in range(32):
            if (x + (y // 4) * 4) % 8 == 0:
                pixels[x, y] = shade
        for x in range(32):
            pixels[x, y] = shade if rng.random() < 0.5 else pixels[x, y]
    draw.rectangle((0, 0, 31, 2), fill=trim)  # Cornice.
    draw.line((0, 3, 31, 3), fill=INK)
    for row, top in enumerate((8, 24)):
        for left in (4, 18):
            lit = rng.random() < 0.6
            draw.rectangle((left - 1, top - 1, left + 10, top + 10), fill=trim)
            draw.rectangle((left, top, left + 9, top + 9), fill=glow if lit else (44, 48, 92))
            draw.line((left + 4, top, left + 4, top + 9), fill=trim)
            draw.line((left, top + 4, left + 9, top + 4), fill=trim)
            if lit:
                draw.point((left + 1, top + 1), fill=(255, 250, 220))
    draw.rectangle((0, 40, 31, 41), fill=trim)
    for x in range(32):  # Striped awning with a dark underside.
        colour = awning if (x // 4) % 2 == 0 else (236, 230, 220)
        for y in range(42, 46):
            pixels[x, y] = colour
        pixels[x, 46] = INK
    draw.rectangle((2, 48, 29, 61), fill=(60, 50, 80))  # Shop window.
    draw.rectangle((3, 49, 28, 60), fill=glow)
    draw.line((15, 49, 15, 60), fill=(60, 50, 80))
    for x in range(4, 14, 3):
        draw.point((x, 51), fill=(255, 250, 220))
    draw.rectangle((0, 62, 31, 63), fill=(70, 60, 70))  # Kerb line.
    return image


def roof(rng):
    image = Image.new("RGB", (16, 16), (70, 62, 78))
    speckle(image, rng, [(84, 76, 92), (58, 52, 66)], 0.3)
    return image


def palm():
    """32x48 billboard sprite (transparent): a leaning trunk and a crown of fronds."""
    image = Image.new("RGBA", (32, 48), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    for y in range(14, 48):
        x = 15 + round(2.5 * math.sin((48 - y) / 18))
        colour = (130, 84, 56, 255) if (y // 2) % 2 else (104, 64, 44, 255)
        draw.line((x - 1, y, x + 1, y), fill=colour)
        draw.point((x + 2, y), fill=(70, 42, 34, 255))
    top = (16, 13)
    for angle, length in ((-160, 14), (-130, 13), (-100, 9), (-60, 12), (-25, 14), (10, 11), (160, 11), (-200, 10)):
        for i in range(1, length):
            droop = (i / length) ** 2 * 5
            x = top[0] + math.cos(math.radians(angle)) * i
            y = top[1] + math.sin(math.radians(angle)) * i * 0.6 + droop
            draw.point((round(x), round(y)), fill=(40, 140, 70, 255))
            draw.point((round(x), round(y) + 1), fill=(24, 92, 56, 255))
    draw.rectangle((14, 12, 17, 14), fill=(90, 60, 40, 255))
    return image


def lamp():
    """16x48 street lamp sprite: pole, arm and a warm head."""
    image = Image.new("RGBA", (16, 48), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rectangle((6, 6, 7, 47), fill=(54, 58, 76, 255))
    draw.point((8, 8), fill=(90, 96, 120, 255))
    draw.line((7, 5, 12, 5), fill=(54, 58, 76, 255))
    draw.rectangle((10, 6, 14, 7), fill=(255, 220, 140, 255))
    draw.point((12, 8), fill=(255, 190, 100, 255))
    draw.rectangle((5, 44, 8, 47), fill=(40, 42, 58, 255))
    return image


SKY = [  # Top to bottom: dusk violet to a hot horizon, in hard bands.
    (0.00, (44, 30, 96)), (0.16, (70, 38, 118)), (0.30, (112, 48, 136)), (0.43, (166, 60, 132)),
    (0.54, (214, 78, 118)), (0.64, (242, 112, 96)), (0.73, (252, 150, 86)), (0.80, (255, 190, 102)),
]


def sky(rng):
    """320x120 backdrop: banded sunset with dithered band edges, a striped sun, mountains and a skyline."""
    width, height = 320, 120
    horizon = 96
    image = Image.new("RGB", (width, height), SKY[0][1])
    pixels = image.load()
    for y in range(horizon):
        t = y / horizon
        index = max(i for i, (edge, _) in enumerate(SKY) if t >= edge)
        colour = SKY[index][1]
        # Checker-dither the two rows above each band edge into the band above, the classic gradient trick.
        if index > 0:
            edge_row = round(SKY[index][0] * horizon)
            if y - edge_row < 2:
                for x in range(width):
                    pixels[x, y] = SKY[index - 1][1] if (x + y) % 2 == 0 else colour
                continue
        for x in range(width):
            pixels[x, y] = colour
    # Sun: a disc sitting on the horizon, cut by thinning horizontal gaps towards its base.
    cx, cy, radius = 214, 60, 28
    for y in range(cy - radius, horizon):
        for x in range(cx - radius, cx + radius + 1):
            if (x - cx) ** 2 + (y - cy) ** 2 <= radius * radius:
                below = y - (cy + 2)
                if below > 0 and below % 6 < max(1, below // 7):
                    continue
                t = (y - (cy - radius)) / (2 * radius)
                pixels[x, y] = (255, 236, 140) if t < 0.45 else (255, 196, 96) if t < 0.7 else (255, 150, 88)
    # Far mountains.
    for x in range(width):
        ridge = horizon - 14 - round(8 * math.sin(x / 23) + 5 * math.sin(x / 9 + 1.3) + 3 * math.sin(x / 4.1))
        for y in range(ridge, horizon):
            pixels[x, y] = (112, 54, 112) if y > ridge + 1 else (150, 76, 130)
    # Skyline: blocks of towers with lit windows.
    x = 0
    while x < width:
        w = rng.randrange(8, 22)
        h = rng.randrange(10, 34)
        for yy in range(horizon - h, height):
            for xx in range(x, min(width, x + w)):
                pixels[xx, yy] = (46, 28, 70) if yy > horizon - h else (70, 44, 96)
        for yy in range(horizon - h + 3, horizon, 3):
            for xx in range(x + 2, min(width, x + w) - 1, 3):
                if rng.random() < 0.35:
                    pixels[xx, yy] = (255, 206, 110)
        if rng.random() < 0.3 and h > 24:  # Antenna.
            for yy in range(horizon - h - 5, horizon - h):
                pixels[x + w // 2, yy] = (70, 44, 96)
            pixels[x + w // 2, horizon - h - 6] = (255, 80, 110)
        x += w + rng.randrange(0, 3)
    for y in range(horizon, height):  # Ground haze under the skyline.
        for x in range(width):
            if pixels[x, y] == (46, 28, 70) and (x + y) % 2 == 0 and y > horizon + 6:
                pixels[x, y] = (38, 22, 58)
    return image


def main():
    rng = random.Random(1991)
    save(asphalt(rng), "asphalt.png")
    save(sidewalk(rng), "sidewalk.png")
    save(barrier(), "barrier.png")
    save(facade(rng, (150, 62, 52), (96, 40, 44), (255, 200, 110), (40, 120, 160)), "facade_brick.png")
    save(facade(rng, (64, 132, 146), (36, 80, 96), (255, 170, 90), (200, 50, 70)), "facade_teal.png")
    save(facade(rng, (176, 150, 112), (110, 88, 70), (250, 220, 130), (60, 150, 80)), "facade_sand.png")
    save(roof(rng), "roof.png")
    save(palm(), "palm.png")
    save(lamp(), "lamp.png")
    save(sky(rng), "sky.png")


main()
