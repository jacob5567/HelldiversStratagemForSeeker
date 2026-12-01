#!/usr/bin/env python3
"""Lays the panel from a test run's screenshots beside Helldivers 2 reference screenshots, at the same scale.

The screenshots suite (mod_test --mod HelldiversStratagemForSeeker --suite screenshots) photographs each look of the
panel. This crops the panel from each shot, scales it so the panel is drawn at the reference's size (it draws at
BaseScale of a 1920x1080 layout), and writes one sheet: the references along the top, then each shot, labelled.

References are other people's game footage, so they stay out of the repo: put them in tests/reference/ (gitignored),
cropped to the stratagem list, at 1920x1080 scale.

Usage: compare_screenshots.py [--run DIR] [--refs DIR] [--out PNG] [--scale S]
  --run    a run's screenshot folder (default: the newest one with this mod's shots)
  --refs   reference PNGs (default: tests/reference)
  --out    the sheet (default: compare.png in the run folder)
  --scale  the Scale setting the run used (default 1; the tests set it to 1)
"""
import argparse
import sys
from pathlib import Path

from PIL import Image, ImageDraw

MOD = "HelldiversStratagemForSeeker"
PROFILE = Path.home() / ".config/r2modmanPlus-local/RiskOfRain2/profiles/Default"
SCREENSHOTS = PROFILE / "BepInEx/ModTestRunner/Screenshots"
REPO = Path(__file__).resolve().parent.parent
# StratagemPanel.BaseScale: the panel draws at this times the reference's size, at Scale 1.
BASE_SCALE = 0.79
# The panel's region on a 1920x1080 HUD (under the money counter), with room for a long row.
CROP = (0, 60, 525, 240)
GAP = 16
LABEL = 18
BACKGROUND = (24, 24, 28)
INK = (230, 230, 230)


def newest_run():
    runs = sorted((d for d in SCREENSHOTS.iterdir() if d.is_dir() and any(d.glob(f"{MOD}.*.png"))),
                  key=lambda d: d.name)
    if not runs:
        sys.exit(f"No screenshots of {MOD} in {SCREENSHOTS}")
    return runs[-1]


def panel(shot, scale):
    image = Image.open(shot).convert("RGB")
    hud = image.width / 1920.0
    box = tuple(round(v * hud) for v in CROP)
    crop = image.crop(box)
    factor = 1.0 / (hud * BASE_SCALE * scale)
    return crop.resize((round(crop.width * factor), round(crop.height * factor)), Image.LANCZOS)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--run", type=Path)
    parser.add_argument("--refs", type=Path, default=REPO / "tests/reference")
    parser.add_argument("--out", type=Path)
    parser.add_argument("--scale", type=float, default=1.0)
    args = parser.parse_args()

    run = args.run or newest_run()
    shots = sorted(run.glob(f"{MOD}.*.png"))
    if not shots:
        sys.exit(f"No screenshots of {MOD} in {run}")
    refs = sorted(args.refs.glob("*.png")) if args.refs.is_dir() else []

    tiles = [(f"reference: {r.stem}", Image.open(r).convert("RGB")) for r in refs]
    tiles += [(s.name[len(MOD) + 1:-4], panel(s, args.scale)) for s in shots]

    width = max(t.width for _, t in tiles) + 2 * GAP
    height = sum(t.height + LABEL + GAP for _, t in tiles) + GAP
    sheet = Image.new("RGB", (width, height), BACKGROUND)
    draw = ImageDraw.Draw(sheet)
    y = GAP
    for label, tile in tiles:
        draw.text((GAP, y), label, fill=INK)
        sheet.paste(tile, (GAP, y + LABEL))
        y += tile.height + LABEL + GAP

    out = args.out or run / "compare.png"
    sheet.save(out)
    print(out)


if __name__ == "__main__":
    main()
