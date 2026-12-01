"""Crops regions of an image and enlarges them pixel for pixel, for looking closely at a concept's details or
at a render beside it.

    python Art/ConceptToModel/crop.py <image> <out folder> name=left,top,width,height[,scale] ...

Each crop is saved as <out folder>/<name>.png; scale (default 3) enlarges it with nearest-neighbor, so each
source pixel stays a sharp square.
"""

import argparse
import os

from PIL import Image


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("image")
    parser.add_argument("out")
    parser.add_argument("crops", nargs="+", help="name=left,top,width,height[,scale]")
    args = parser.parse_args()
    os.makedirs(args.out, exist_ok=True)
    image = Image.open(args.image).convert("RGB")
    for crop in args.crops:
        name, box = crop.split("=")
        values = [int(v) for v in box.split(",")]
        left, top, width, height = values[:4]
        scale = values[4] if len(values) > 4 else 3
        piece = image.crop((left, top, left + width, top + height))
        piece = piece.resize((width * scale, height * scale), Image.NEAREST)
        path = os.path.join(args.out, name + ".png")
        piece.save(path)
        print(path)


if __name__ == "__main__":
    main()
