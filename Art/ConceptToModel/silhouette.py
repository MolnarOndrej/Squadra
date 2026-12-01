"""Compares the model's silhouette with the concept's in two pictures of the same size and framing: how much
they overlap, and how wide each is band by band along the object.

    python Art/ConceptToModel/silhouette.py <reference.png> <model.png> [options]
    python Art/ConceptToModel/silhouette.py <stacked.png> --stacked [options]

--stacked takes one picture with the reference above the model, as the look scripts' concept comparisons are
saved. Options:
    --bands N         bands along the object (default 10)
    --along columns   bands run left to right and each band's size is its height: for a top or side view
                      with the nose to the right (default)
    --along rows      bands run top to bottom and each band's size is its width
    --threshold T     how far from the background a pixel must be to count, 0..765 (default 30)
    --overlay <png>   save the two silhouettes laid over each other: the reference alone red, the model alone
                      cyan, both white

Prints the overlap (intersection over union; 1.0 is identical) and, per band, the reference's and the model's
size in pixels and their difference in percent.

As a gate: the blockout should reach an overlap of about 0.90 in the view the concept shows best, and no band
should differ by more than about 10% without a reason the author agreed to.
"""

import argparse

import numpy as np
from PIL import Image


def mask(image, threshold):
    rgb = np.asarray(image.convert("RGB"), dtype=np.int32)
    border = np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]])
    return np.abs(rgb - np.median(border, axis=0)).sum(axis=2) > threshold


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("reference")
    parser.add_argument("model", nargs="?")
    parser.add_argument("--stacked", action="store_true")
    parser.add_argument("--bands", type=int, default=10)
    parser.add_argument("--along", choices=("rows", "columns"), default="columns")
    parser.add_argument("--threshold", type=int, default=30)
    parser.add_argument("--overlay")
    args = parser.parse_args()

    if args.stacked:
        both = Image.open(args.reference)
        half = both.height // 2
        reference, model = both.crop((0, 0, both.width, half)), both.crop((0, half, both.width, 2 * half))
    else:
        if not args.model:
            raise SystemExit("Give the model's picture too, or --stacked.")
        reference, model = Image.open(args.reference), Image.open(args.model)
        if reference.size != model.size:
            raise SystemExit("The pictures differ in size: %s and %s" % (reference.size, model.size))
    a, b = mask(reference, args.threshold), mask(model, args.threshold)
    union = (a | b).sum()
    print("overlap (IoU) %.3f" % ((a & b).sum() / union if union else 0.0))

    axis = 0 if args.along == "columns" else 1          # sum across the other axis to get each slice's size
    size_a, size_b = a.sum(axis=axis), b.sum(axis=axis)
    occupied = np.flatnonzero(size_a)
    if occupied.size:
        edges = np.linspace(occupied[0], occupied[-1] + 1, args.bands + 1).astype(int)
        print("band  reference  model  difference")
        for k in range(args.bands):
            lo, hi = edges[k], max(edges[k + 1], edges[k] + 1)
            ra, rb = int(size_a[lo:hi].max()), int(size_b[lo:hi].max())
            print("%4d  %9d  %5d  %+9.1f%%" % (k + 1, ra, rb, (rb - ra) / ra * 100 if ra else 0.0))

    if args.overlay:
        out = np.full(a.shape + (3,), (10, 12, 20), dtype=np.uint8)
        out[a & ~b] = (230, 60, 60)
        out[b & ~a] = (60, 220, 230)
        out[a & b] = (255, 255, 255)
        Image.fromarray(out).save(args.overlay)
        print(args.overlay)


if __name__ == "__main__":
    main()
