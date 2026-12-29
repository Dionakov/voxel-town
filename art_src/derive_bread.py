#!/usr/bin/env python3
"""Makes the bread icon from two items of Kenney's Voxel Pack: the bowl, upside down, and the cuts of the cooked fish.

Usage: python3 art_src/derive_bread.py   (needs Pillow)
"""
from pathlib import Path

from PIL import Image, ImageChops

ICONS = Path(__file__).parent.parent / "items/icons"
TILE = 128
BOWL = (640, 640)
FISH = (640, 256)
# Where the largest cut is on the fish, how far it leans to the right from top to bottom, and its color.
CUT = (64, 40, 87, 74)
CUT_LEAN = 17
CUT_WIDTH = 13
CUT_COLOR = (160, 109, 61)

CRUST = (222, 154, 82, 255)
SIDE = (189, 122, 62, 255)
CRUMB = (247, 222, 172, 255)

sheet = Image.open(ICONS / "spritesheet_items.png").convert("RGBA")


def item(corner):
    x, y = corner
    return sheet.crop((x, y, x + TILE, y + TILE))


loaf = item(BOWL).getchannel("A").transpose(Image.Transpose.FLIP_TOP_BOTTOM)
bread = Image.new("RGBA", (TILE, TILE))
bread.paste(SIDE, mask=loaf)
# What is left of the loaf after moving it up is its top. The rest is the side.
bread.paste(CRUST, mask=ImageChops.multiply(loaf, ImageChops.offset(loaf, 0, -8)))

cut = item(FISH).crop(CUT)
shape = Image.new("L", cut.size)
for x in range(cut.width):
    for y in range(cut.height):
        # The eye and the next cut are beside it.
        if abs(x - 3 - CUT_LEAN * y / cut.height) > CUT_WIDTH / 2:
            continue
        distance = sum(abs(a - b) for a, b in zip(cut.getpixel((x, y)), CUT_COLOR))
        shape.putpixel((x, y), max(0, 255 - 5 * distance))
for x, y in [(33, 48), (52, 43), (72, 46)]:
    bread.paste(CRUMB, (x, y), shape)
# The empty space around it would make it small in the bag.
bread.crop((17, 17, 113, 113)).save(ICONS / "bread.png")
