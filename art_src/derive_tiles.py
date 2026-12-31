#!/usr/bin/env python3
"""Adds rows of tiles to the block sheet, recolored or lightly edited from Kenney's Voxel Pack.

Usage: python3 art_src/derive_tiles.py   (needs Pillow)
Kenney's own tiles (rows 0 to 9) are never changed, so it can be run again after an edit here.
Then set slices/vertical in spritesheet_tiles.png.import to the number of rows it prints.
"""
import colorsys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).parent.parent
SHEET = ROOT / "blocks/textures/spritesheet_tiles.png"
ICON_SHEET = ROOT / "items/icons/block_tiles.png"
TILE = 128
COLUMNS = 9
KENNEY_ROWS = 10

source = Image.open(SHEET).convert("RGBA").crop((0, 0, COLUMNS * TILE, KENNEY_ROWS * TILE))


def tile(layer):
    x, y = layer % COLUMNS * TILE, layer // COLUMNS * TILE
    return source.crop((x, y, x + TILE, y + TILE))


def recolor(image, hue=None, saturation=1.0, value=1.0, only=lambda hue: True):
    """hue: the new hue, 0..1. Hues for which only(hue) is false keep their color."""
    result = image.copy()
    pixels = result.load()
    for y in range(TILE):
        for x in range(TILE):
            red, green, blue, alpha = pixels[x, y]
            if alpha == 0:
                continue
            old_hue, old_saturation, old_value = colorsys.rgb_to_hsv(red / 255, green / 255, blue / 255)
            if not only(old_hue):
                continue
            rgb = colorsys.hsv_to_rgb(
                old_hue if hue is None else hue,
                min(old_saturation * saturation, 1.0),
                min(old_value * value, 1.0))
            pixels[x, y] = tuple(round(channel * 255) for channel in rgb) + (alpha,)
    return result


def is_green(hue):
    return 0.25 < hue < 0.5


def snow_on(image, base):
    """Turns the top half of a leaf tile white, keeping its holes."""
    snow = tile(base)
    result = image.copy()
    pixels, snow_pixels = result.load(), snow.load()
    for y in range(TILE):
        for x in range(TILE):
            # A wavy edge, 1 step per 8 pixels like the pack's own shapes.
            edge = TILE * 0.42 + 10 * ((x // 16) % 3 - 1)
            if pixels[x, y][3] and y < edge:
                pixels[x, y] = snow_pixels[x, y][:3] + (pixels[x, y][3],)
    return result


def flower(petals, heart):
    """The pack's two-blade grass with square flowers on its tips."""
    result = tile(51)
    pixels = result.load()
    for center_x, center_y in ((50, 40), (82, 58)):
        for y in range(TILE):
            for x in range(TILE):
                across, down = abs(x - center_x), abs(y - center_y)
                if across <= 6 and down <= 6:
                    pixels[x, y] = heart + (255,)
                elif max(across, down) <= 18 and min(across, down) <= 8:
                    pixels[x, y] = petals + (255,)
    return result


def apples_on(image):
    """Large square apples with a dark edge and a light corner, to be seen from far away in the leaves."""
    size, edge = 30, 3
    result = image.copy()
    pixels = result.load()
    for left, top in ((8, 14), (72, 4), (42, 50), (92, 62), (10, 88), (62, 94)):
        for y in range(size):
            for x in range(size):
                to_side, to_end = min(x, size - 1 - x), min(y, size - 1 - y)
                if to_side < edge and to_end < edge:
                    continue
                is_edge = to_side < edge or to_end < edge
                is_light = 7 <= x < 14 and 7 <= y < 14
                color = (150, 30, 30) if is_edge else (255, 170, 140) if is_light else (236, 48, 40)
                pixels[left + x, top + y] = color + (255,)
    return result


def blossoms_on(image):
    """Small white flowers in the leaves, where apples will grow."""
    result = image.copy()
    pixels = result.load()
    for center_x, center_y in ((22, 28), (86, 18), (56, 64), (106, 76), (24, 102), (76, 108)):
        for y in range(-7, 8):
            for x in range(-7, 8):
                if min(abs(x), abs(y)) <= 2:
                    is_heart = max(abs(x), abs(y)) <= 2
                    pixels[center_x + x, center_y + y] = ((250, 205, 70) if is_heart else (250, 235, 240)) + (255,)
    return result


def add_moss(image, seed_layer):
    """Green patches where another tile has its light spots."""
    result = image.copy()
    pixels, spots = result.load(), tile(seed_layer).load()
    for y in range(TILE):
        for x in range(TILE):
            if spots[x, y][3] == 0:
                green = (39, 174, 96) if (x // 16 + y // 16) % 3 else (36, 161, 89)
                pixels[x, y] = green + (255,)
    return result


def framed(plaster, wood_layer, has_brace=False):
    """Beams of the pack's dark wood around a wall of plaster or planks."""
    result = plaster.copy()
    wood = tile(wood_layer)
    beam, brace = 12, 9
    for y in range(TILE):
        for x in range(TILE):
            is_beam = min(x, y, TILE - 1 - x, TILE - 1 - y) < beam
            is_brace = has_brace and abs(x + y - TILE) < brace
            if is_beam or is_brace:
                # The middle of the tile: its left and right edges are see-through.
                result.putpixel((x, y), wood.getpixel((20 + x * 88 // TILE, y)))
    return result


def furrowed(image):
    """Dark furrows between ridges of soil. They run from left to right, so that they meet on the next tile."""
    result = image.copy()
    pixels = result.load()
    for y in range(TILE):
        # Four ridges per tile, each with a light top and a dark furrow below.
        value = 0.52 if y % 32 >= 22 else 0.92 if y % 32 < 6 else 0.76
        for x in range(TILE):
            red, green, blue, alpha = pixels[x, y]
            pixels[x, y] = (round(red * value), round(green * value), round(blue * value), alpha)
    return result


# Layer 90 and up, in order. Only add at the end: blocks refer to layers by number.
DERIVED = [
    recolor(tile(76), hue=0.42, value=0.62),  # 90 pine leaves
    recolor(tile(76), hue=0.27, saturation=0.75, value=1.12),  # 91 birch leaves
    recolor(tile(76), hue=0.93, saturation=0.45, value=1.4),  # 92 blossom leaves
    snow_on(recolor(tile(76), hue=0.42, value=0.62), 48),  # 93 snowy pine leaves, side
    recolor(tile(15), hue=0.135, saturation=0.72, value=1.02),  # 94 dry grass, top
    recolor(tile(43), hue=0.135, saturation=0.72, value=1.02, only=is_green),  # 95 dry grass, side
    recolor(tile(15), hue=0.40, saturation=0.72, value=0.68),  # 96 moss, top
    recolor(tile(43), hue=0.40, saturation=0.72, value=0.68, only=is_green),  # 97 moss, side
    flower((235, 80, 70), (255, 205, 80)),  # 98 red flower
    flower((250, 205, 70), (230, 126, 34)),  # 99 yellow flower
    flower((90, 140, 240), (250, 230, 120)),  # 100 blue flower
    flower((245, 245, 250), (250, 205, 70)),  # 101 white flower
    recolor(tile(57), hue=0.58, saturation=0.9, value=0.80),  # 102 clay
    recolor(tile(52), hue=0.07, saturation=0.75, value=0.52),  # 103 mud
    recolor(tile(39), hue=0.11, saturation=0.45, value=1.42),  # 104 limestone
    recolor(tile(57), hue=0.045, saturation=3.6, value=0.93),  # 105 red sand
    add_moss(tile(22), 76),  # 106 mossy stone bricks
    recolor(tile(42), hue=0.125, saturation=0.62, value=1.15),  # 107 dry tall grass
    recolor(tile(76), hue=0.17, saturation=0.72, value=1.10),  # 108 acacia leaves
    recolor(tile(68), hue=0.0, saturation=0.0, value=0.45),  # 109 basalt
    recolor(tile(36), hue=0.30, saturation=0.9, value=0.72),  # 110 reeds
    recolor(tile(57), hue=0.075, saturation=2.6, value=0.86),  # 111 terracotta
    apples_on(tile(76)),  # 112 apple tree leaves
    recolor(tile(54), hue=0.47, saturation=2.2, value=0.97),  # 113 glow crystal
    framed(recolor(tile(57), value=1.05), 1),  # 114 timber-framed wall
    framed(recolor(tile(57), value=1.05), 1, has_brace=True),  # 115 timber-framed wall with a brace
    blossoms_on(tile(76)),  # 116 picked apple tree leaves
    framed(recolor(tile(9), saturation=0.55, value=1.18), 1),  # 117 framed planks
    framed(recolor(tile(9), saturation=0.55, value=1.18), 1, has_brace=True),  # 118 framed planks with a brace
    furrowed(tile(52)),  # 119 farmland, top
    recolor(tile(57), hue=0.055, saturation=3.1, value=0.92),  # 120 copper
    recolor(tile(57), hue=0.45, saturation=2.1, value=0.76),  # 121 weathered copper
]

row_count = KENNEY_ROWS + -(-len(DERIVED) // COLUMNS)
sheet = Image.new("RGBA", (COLUMNS * TILE, row_count * TILE))
sheet.paste(source, (0, 0))
for index, image in enumerate(DERIVED):
    sheet.paste(image, (index % COLUMNS * TILE, (KENNEY_ROWS + index // COLUMNS) * TILE))
sheet.save(SHEET)
sheet.save(ICON_SHEET)
print(f"{row_count} rows, layers up to {KENNEY_ROWS * COLUMNS + len(DERIVED) - 1}")
