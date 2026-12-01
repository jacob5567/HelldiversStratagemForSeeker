#!/usr/bin/env python3
"""Renders the HelldiversStratagemForSeeker icon (256x256): the panel's stratagem arrows and yellow, with Seeker's lotus.

Usage: make_icon.py [--option <id>] [out.png]
With no output path it overwrites thunderstore/icon.png. DEFAULT_OPTION is Jacob's pick: option 1, chosen 2026-12-01.
"""
import math
import os
import sys
from PIL import Image, ImageDraw

SIZE = 256
SS = 4  # supersampling factor
W = SIZE * SS

BACKGROUND = (16, 14, 8, 255)
YELLOW = (255, 233, 124, 255)  # the panel's entered-arrow colour, the game's own
TEXT = (236, 233, 220, 255)
IDLE = (150, 148, 138, 255)
ICON_FILL = (59, 53, 32, 255)
PLATE = (34, 38, 42, 255)

DEFAULT_OPTION = "1"
DEFAULT_OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "thunderstore", "icon.png")

# The panel's arrow on its 24-unit grid, pointing up.
ARROW = [(12, 2.5), (21, 12), (15.5, 12), (15.5, 21.5), (8.5, 21.5), (8.5, 12), (3, 12)]


def s(v):
    return v * SS


def arrow(draw, cx, cy, size, angle, color):
    """An arrow `size` wide centred at (cx, cy), turned clockwise by `angle` degrees from up."""
    a = math.radians(angle)
    points = []
    for x, y in ARROW:
        dx, dy = (x - 12) / 24 * size, (y - 12) / 24 * size
        points.append((s(cx + dx * math.cos(a) - dy * math.sin(a)), s(cy + dx * math.sin(a) + dy * math.cos(a))))
    draw.polygon(points, fill=color)


def petal(draw, bx, by, length, width, angle, color):
    """A lens-shaped petal from its base (bx, by), pointing `angle` degrees clockwise from up."""
    a = math.radians(angle)
    ux, uy = math.sin(a), -math.cos(a)
    nx, ny = -uy, ux
    points = []
    steps = 40
    for side in (1, -1):
        for i in range(steps + 1):
            t = i / steps if side == 1 else 1 - i / steps
            half = math.sin(math.pi * t) * width / 2 * side
            points.append((s(bx + ux * t * length + nx * half), s(by + uy * t * length + ny * half)))
    draw.polygon(points, fill=color)


def lotus(draw, cx, base_y, scale, color):
    petal(draw, cx, base_y, 70 * scale, 30 * scale, 0, color)
    petal(draw, cx, base_y, 60 * scale, 24 * scale, -48, color)
    petal(draw, cx, base_y, 60 * scale, 24 * scale, 48, color)


def framed_square(draw, x, y, size, border, color, fill):
    draw.rectangle([s(x), s(y), s(x + size), s(y + size)], fill=color)
    draw.rectangle([s(x + border), s(y + border), s(x + size - border), s(y + size - border)], fill=fill)


def option_1(draw):
    """The panel's icon square: lotus in a yellow frame, three arrows under it."""
    framed_square(draw, 48, 22, 160, 12, YELLOW, ICON_FILL)
    lotus(draw, 128, 150, 1.25, YELLOW)
    for i, angle in enumerate((0, 90, 180)):
        arrow(draw, 78 + i * 50, 218, 46, angle, YELLOW if i < 2 else TEXT)


def option_2(draw):
    """A d-pad of four arrows round a lotus."""
    lotus(draw, 128, 150, 0.62, YELLOW)
    for angle, (dx, dy) in ((0, (0, -80)), (90, (80, 0)), (180, (0, 80)), (270, (-80, 0))):
        arrow(draw, 128 + dx, 128 + dy, 76, angle, YELLOW if angle in (0, 90) else TEXT)


def option_3(draw):
    """One big stratagem arrow, with lotus petals fanned behind it."""
    petal(draw, 128, 214, 150, 70, -52, ICON_FILL)
    petal(draw, 128, 214, 150, 70, 52, ICON_FILL)
    petal(draw, 128, 214, 130, 56, -28, PLATE)
    petal(draw, 128, 214, 130, 56, 28, PLATE)
    arrow(draw, 128, 124, 190, 0, YELLOW)


def option_4(draw):
    """The code itself: five arrows on a plate, two entered (yellow)."""
    draw.rectangle([s(10), s(84), s(246), s(172)], fill=PLATE)
    for i, angle in enumerate((0, 90, 180, 180, 270)):
        arrow(draw, 34 + i * 47, 128, 46, angle, YELLOW if i < 2 else TEXT)


def option_5(draw):
    """A header-tab look: lotus over two stacked arrows, like a stratagem row turned upright."""
    lotus(draw, 128, 112, 1.05, YELLOW)
    arrow(draw, 92, 186, 64, 0, YELLOW)
    arrow(draw, 164, 186, 64, 90, TEXT)


def option_6(draw):
    """A yellow frame holding an up and a down arrow, the stratagem icon read as a key prompt."""
    framed_square(draw, 28, 28, 200, 14, YELLOW, ICON_FILL)
    arrow(draw, 88, 128, 78, 0, YELLOW)
    arrow(draw, 168, 128, 78, 180, TEXT)


OPTIONS = {
    "1": option_1,
    "2": option_2,
    "3": option_3,
    "4": option_4,
    "5": option_5,
    "6": option_6,
}


def render(option):
    layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    OPTIONS[option](ImageDraw.Draw(layer))
    # Centred by the drawing's bounding box, not by where the option placed it.
    left, top, right, bottom = layer.getbbox()
    offset = ((W - (right - left)) // 2 - left, (W - (bottom - top)) // 2 - top)
    art = Image.new("RGBA", (W, W), BACKGROUND)
    art.alpha_composite(layer, offset)
    return art.resize((SIZE, SIZE), Image.LANCZOS)


def main(argv):
    option = DEFAULT_OPTION
    out = None
    args = list(argv)
    while args:
        arg = args.pop(0)
        if arg == "--option":
            option = args.pop(0)
        else:
            out = arg
    if option not in OPTIONS:
        sys.exit(f"unknown option {option}; choose from {', '.join(OPTIONS)}")
    render(option).save(out or DEFAULT_OUT)


if __name__ == "__main__":
    main(sys.argv[1:])
