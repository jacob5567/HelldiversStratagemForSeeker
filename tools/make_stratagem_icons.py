#!/usr/bin/env python3
"""Draws Meditate stratagem tile options in the style of Helldivers 2's yellow stratagem icons.

A tile is a square with a coloured border, a thin dark gap, a dark fill, small triangles in the corners, and a flat
cream pictogram with accents in the border colour. Shapes are given on a 100-unit tile, drawn supersampled, then
scaled down.

Usage: make_stratagem_icons.py OUT_DIR [SIZE] [OPTION]
With OPTION (e.g. 2-lotus), draws only that one. The mod uses 2-lotus, at 256 px, as textures/MeditateStratagem.png:
    make_stratagem_icons.py /tmp/tiles 256 2-lotus && cp /tmp/tiles/2-lotus.png textures/MeditateStratagem.png
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

SUPERSAMPLE = 8
GOLD = (222, 196, 120, 255)
CREAM = (236, 230, 214, 255)
FILL = (43, 39, 30, 255)
GAP = (20, 18, 14, 255)


class Canvas:
    def __init__(self, size):
        self.px = size * SUPERSAMPLE
        self.image = Image.new("RGBA", (self.px, self.px), (0, 0, 0, 0))
        self.draw = ImageDraw.Draw(self.image)

    def s(self, v):
        return v * self.px / 100.0

    def pts(self, points):
        return [(self.s(x), self.s(y)) for x, y in points]

    def poly(self, points, colour):
        self.draw.polygon(self.pts(points), fill=colour)

    def rect(self, x0, y0, x1, y1, colour, radius=0):
        box = [self.s(x0), self.s(y0), self.s(x1), self.s(y1)]
        if radius:
            self.draw.rounded_rectangle(box, radius=self.s(radius), fill=colour)
        else:
            self.draw.rectangle(box, fill=colour)

    def circle(self, cx, cy, r, colour):
        self.draw.ellipse([self.s(cx - r), self.s(cy - r), self.s(cx + r), self.s(cy + r)], fill=colour)

    def ring(self, cx, cy, r, width, colour, start=0, end=360):
        box = [self.s(cx - r), self.s(cy - r), self.s(cx + r), self.s(cy + r)]
        self.draw.arc(box, start, end, fill=colour, width=max(1, round(self.s(width))))

    def line(self, points, width, colour):
        self.draw.line(self.pts(points), fill=colour, width=max(1, round(self.s(width))), joint="curve")
        r = width / 2
        for x, y in (points[0], points[-1]):
            self.circle(x, y, r, colour)

    def finish(self, size):
        return self.image.resize((size, size), Image.LANCZOS)


def tile(c):
    c.rect(0, 0, 100, 100, GOLD)
    c.rect(5, 5, 95, 95, GAP)
    c.rect(7, 7, 93, 93, FILL)
    leg = 11
    for (x, y, dx, dy) in ((10, 10, 1, 1), (90, 10, -1, 1), (10, 90, 1, -1), (90, 90, -1, -1)):
        c.poly([(x, y), (x + dx * leg, y), (x, y + dy * leg)], GOLD)


def lens(cx, cy, length, width, angle_deg, steps=24):
    """A pointed petal from (cx, cy) outward along angle (0 = up), as a polygon."""
    a = math.radians(angle_deg)
    ux, uy = math.sin(a), -math.cos(a)
    vx, vy = -uy, ux
    pts = []
    for i in range(steps + 1):
        t = i / steps
        w = math.sin(math.pi * t) * width / 2
        pts.append((cx + ux * length * t + vx * w, cy + uy * length * t + vy * w))
    for i in range(steps, -1, -1):
        t = i / steps
        w = math.sin(math.pi * t) * width / 2
        pts.append((cx + ux * length * t - vx * w, cy + uy * length * t - vy * w))
    return pts


def meditator(c, cx=50, top=24, scale=1.0, colour=CREAM):
    """A seated, cross-legged figure, hands resting on the knees."""
    def p(x, y):
        return (cx + (x - 50) * scale, top + (y - 24) * scale)
    c.circle(*p(50, 31), 8.5 * scale, colour)
    c.poly([p(38, 43), p(62, 43), p(58, 64), p(42, 64)], colour)
    c.line([p(39, 45), p(29, 58), p(36, 66)], 7 * scale, colour)
    c.line([p(61, 45), p(71, 58), p(64, 66)], 7 * scale, colour)
    c.poly([p(22, 70), p(36, 63), p(64, 63), p(78, 70), p(72, 77), p(28, 77)], colour)


def seated(c):
    tile(c)
    meditator(c, top=27)
    c.ring(50, 34, 16.5, 4, GOLD, 200, 340)


def lotus(c):
    tile(c)
    base = (50, 70)
    for angle, length, width in ((-68, 26, 14), (68, 26, 14), (-34, 34, 16), (34, 34, 16), (0, 44, 18)):
        c.poly(lens(*base, length, width, angle), CREAM)
    c.rect(22, 74, 78, 79, GOLD, radius=2)
    c.circle(50, 18, 3.5, GOLD)


def gates(c):
    tile(c)
    meditator(c, top=34, scale=0.85)
    for i in range(7):
        a = math.radians(180 + 30 * i)
        c.circle(50 + 26 * math.cos(a), 45 + 26 * math.sin(a), 3.6, GOLD)


def palm(c):
    tile(c)
    c.rect(33, 46, 65, 80, CREAM, radius=8)
    for x, top in ((34, 26), (42, 20), (50, 18), (58, 24)):
        c.rect(x, top, x + 7, 52, CREAM, radius=3.5)
    c.line([(37, 62), (24, 47)], 8, CREAM)
    c.circle(50, 62, 8.5, GOLD)
    c.circle(50, 62, 4, FILL)


def third_eye(c):
    tile(c)
    eye = []
    for i in range(33):
        t = i / 32
        eye.append((20 + 60 * t, 56 - math.sin(math.pi * t) * 17))
    for i in range(32, -1, -1):
        t = i / 32
        eye.append((20 + 60 * t, 56 + math.sin(math.pi * t) * 17))
    c.poly(eye, CREAM)
    c.circle(50, 56, 11, FILL)
    c.circle(50, 56, 8, GOLD)
    c.circle(50, 56, 3.5, FILL)
    for angle in (-50, -25, 0, 25, 50):
        a = math.radians(angle)
        x, y = math.sin(a), -math.cos(a)
        c.line([(50 + x * 25, 56 + y * 25), (50 + x * 33, 56 + y * 33)], 4.5, CREAM)


def drop(c):
    tile(c)
    c.poly([(36, 15), (64, 15), (50, 29)], GOLD)
    base = (50, 72)
    for angle, length, width in ((-62, 22, 12), (62, 22, 12), (-30, 30, 14), (30, 30, 14), (0, 38, 16)):
        c.poly(lens(*base, length, width, angle), CREAM)
    c.poly([(42, 77), (58, 77), (50, 85)], GOLD)


OPTIONS = {
    "1-seated": seated,
    "2-lotus": lotus,
    "3-gates": gates,
    "4-palm": palm,
    "5-third-eye": third_eye,
    "6-drop": drop,
}


def main():
    out = Path(sys.argv[1])
    size = int(sys.argv[2]) if len(sys.argv) > 2 else 128
    only = sys.argv[3] if len(sys.argv) > 3 else None
    out.mkdir(parents=True, exist_ok=True)
    for name, draw in OPTIONS.items():
        if only and name != only:
            continue
        c = Canvas(size)
        draw(c)
        c.finish(size).save(out / f"{name}.png")
        print(out / f"{name}.png")


if __name__ == "__main__":
    main()
