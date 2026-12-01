"""Measures a shape in a concept image: where the object (or one paint color) is, row by row or column by
column, in pixels and in model units.

    python Art/ConceptToModel/measure.py <image> --region left,top,width,height [options]

Options:
    --step N          measure every Nth row or column (default 4)
    --columns         measure columns (heights in a side view) instead of rows (widths in a top view)
    --threshold T     how far from the background a pixel must be to count, 0..765 (default 30)
    --color R,G,B     count only pixels near this color, such as the paint, instead of everything that is
                      not background
    --tolerance T     how near to --color, 0..765 (default 90)
    --origin X,Y      the pixel of the model's reference point, such as the nose tip
    --scale P         pixels per model unit; with --origin, positions are printed in model units too
    --mask <png>      also save what was counted, white on black, to check the measurement

The background is the median color of the region's border. Runs shorter than 3 pixels are ignored. In model
units x grows to the right and y (or z, for columns) grows upward, so a top view with the nose to the right
gives x along the length and y across the span.
"""

import argparse

import numpy as np
from PIL import Image


def background(rgb):
    border = np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]])
    return np.median(border, axis=0)


def runs(flags):
    padded = np.concatenate([[False], flags, [False]]).astype(np.int8)
    edges = np.flatnonzero(np.diff(padded))
    return [(int(a), int(b) - 1) for a, b in zip(edges[::2], edges[1::2]) if b - a >= 3]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("image")
    parser.add_argument("--region", required=True)
    parser.add_argument("--step", type=int, default=4)
    parser.add_argument("--columns", action="store_true")
    parser.add_argument("--threshold", type=int, default=30)
    parser.add_argument("--color")
    parser.add_argument("--tolerance", type=int, default=90)
    parser.add_argument("--origin")
    parser.add_argument("--scale", type=float)
    parser.add_argument("--mask")
    args = parser.parse_args()

    left, top, width, height = (int(v) for v in args.region.split(","))
    rgb = np.asarray(Image.open(args.image).convert("RGB"), dtype=np.int32)[top:top + height, left:left + width]
    if args.color:
        target = np.array([int(v) for v in args.color.split(",")])
        counted = np.abs(rgb - target).sum(axis=2) <= args.tolerance
    else:
        counted = np.abs(rgb - background(rgb)).sum(axis=2) > args.threshold
    if args.mask:
        Image.fromarray((counted * 255).astype(np.uint8)).save(args.mask)

    origin = tuple(float(v) for v in args.origin.split(",")) if args.origin else None
    print("background", background(rgb).astype(int).tolist(), "color " + args.color if args.color else "")
    for i in range(0, width if args.columns else height, args.step):
        if args.columns:
            found = [(top + a, top + b) for a, b in runs(counted[:, i])]
            where = left + i
        else:
            found = [(left + a, left + b) for a, b in runs(counted[i])]
            where = top + i
        line = "%s %d %s" % ("col" if args.columns else "row", where, found)
        if origin and args.scale:
            if args.columns:
                spans = [(round((origin[1] - a) / args.scale, 4), round((origin[1] - b) / args.scale, 4)) for a, b in found]
                line += "  x=%.4f z=%s" % ((where - origin[0]) / args.scale, spans)
            else:
                spans = [(round((a - origin[0]) / args.scale, 4), round((b - origin[0]) / args.scale, 4)) for a, b in found]
                line += "  y=%.4f x=%s" % ((origin[1] - where) / args.scale, spans)
        print(line)


if __name__ == "__main__":
    main()
