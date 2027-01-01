#!/usr/bin/env python3
"""Generate a transparent, multi-resolution Windows ICO for True Discord."""

from __future__ import annotations

import argparse
import sys
from pathlib import Path
from PIL import Image

SIZES = (16, 24, 32, 48, 64, 128, 256)


def make_icon(source: Path, output: Path, padding_ratio: float = 0.055) -> None:
    if not source.is_file():
        raise FileNotFoundError(f"Source PNG not found: {source}")

    with Image.open(source) as opened:
        image = opened.convert("RGBA")

    alpha = image.getchannel("A")
    if alpha.getextrema() == (255, 255):
        raise ValueError(
            "The source image has no transparent pixels. Provide the transparent PNG, "
            "not an image with a baked background."
        )

    # Ignore near-transparent fringe noise when trimming, but retain the original alpha
    # values in the cropped artwork so soft glows remain smooth.
    trim_mask = alpha.point(lambda value: 255 if value > 4 else 0)
    bounds = trim_mask.getbbox()
    if bounds is None:
        raise ValueError("The source image appears to be fully transparent.")

    artwork = image.crop(bounds)
    width, height = artwork.size
    side = max(width, height)
    padding = max(2, round(side * padding_ratio))
    canvas_side = side + padding * 2

    canvas = Image.new("RGBA", (canvas_side, canvas_side), (0, 0, 0, 0))
    position = ((canvas_side - width) // 2, (canvas_side - height) // 2)
    canvas.alpha_composite(artwork, position)

    output.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(output, format="ICO", sizes=[(size, size) for size in SIZES])

    # Verify that Pillow wrote every requested representation.
    with Image.open(output) as icon:
        actual = set(icon.ico.sizes())
    missing = {(size, size) for size in SIZES} - actual
    if missing:
        raise RuntimeError(f"ICO is missing expected sizes: {sorted(missing)}; found {sorted(actual)}")

    print(f"Created: {output}")
    print(f"Source:  {source} ({image.width}x{image.height}, RGBA)")
    print(f"Trimmed artwork: {width}x{height}; transparent square canvas: {canvas_side}x{canvas_side}")
    print("ICO sizes: " + ", ".join(f"{size}x{size}" for size in sorted(actual)))


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=Path, required=True, help="Transparent source PNG")
    parser.add_argument("--output", type=Path, required=True, help="Destination .ico")
    parser.add_argument("--padding", type=float, default=0.055, help="Transparent edge padding ratio (default: 0.055)")
    args = parser.parse_args()

    if not 0.0 <= args.padding <= 0.25:
        parser.error("--padding must be between 0 and 0.25")

    try:
        make_icon(args.input, args.output, args.padding)
    except Exception as exc:  # Provide a readable CLI error on Windows as well.
        print(f"Icon generation failed: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
