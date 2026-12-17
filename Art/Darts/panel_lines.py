"""The Dart's panel lines as the hull shader draws them: how far each point of the hull's top, seen from above, lies
from the nearest line of the model's detail map (detail-map-model.json), kept in a texture.

The shader (Assets/Squadra/Visuals/Shaders/DartHull.shader) draws every line from it, at any size. Each line is a
thin dark gap between two plates, with each plate's edge bevelled down to it, so the edge on one side catches the
light and the one across turns from it. The lines stay crisp however close the camera comes, and where a line is
narrower than a pixel it fades out instead of flickering. This is how Valve magnifies distance fields (Green 2007)
and how Golus draws grid lines. Baked into the hull's maps instead, a line can be no finer than two of their texels,
about 1.6 mm: narrower, it steps from texel to texel and reads as a row of beads close up.

Plain Python with numpy, so the Blender build (build_dart.py) and the finish (dart_finish.py) both use it:

    python Art/Darts/panel_lines.py      writes Assets/Squadra/Visuals/Models/Dart/Textures/DartPanelLines.png
"""

import json
import os
import struct
import sys
import zlib

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
DETAIL_MAP = os.path.join(HERE, "detail-map-model.json")
TEXTURE = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Models", "Dart", "Textures",
                       "DartPanelLines.png")

# The texture covers the left half of the hull seen from above, from behind the tail to ahead of the nose and from the
# centre line out past the wing tip, in the hull's own units (one Dart length; left, bottom, width, height). The
# right half is its mirror, as every line of the map is. Its texels are square, about a quarter of a millimetre,
# three or four to each texel of the hull's maps, so a line's edges stay straight at the Showcase's closest view.
# The shader holds the same area (DartHull.shader, PanelLineArea).
FIELD_AREA = (-0.53, 0.0, 1.06, 0.33125)
FIELD_SIZE = (4096, 1280)   # columns, rows
# The distance white stands for, in the same units; farther away the shader draws nothing. Kept short, so its
# 256 steps are fine: each is under a hundredth of a millimetre.
FIELD_RANGE = 0.002


def read_detail_map():
    """The detail map's features, how to convert a point from the map picture's pixels to model units, and its
    pixels per unit (a screw's "size" is a diameter in pixels)."""
    with open(DETAIL_MAP, encoding="utf-8") as f:
        spec = json.load(f)
    scale, (col, row) = spec["px_per_unit"], spec["origin"]
    return spec["features"], (lambda p: ((p[0] - col) / scale, (row - p[1]) / scale)), scale


def segments():
    """Every line of the map as straight pieces (a, b) in model units, mirrored to the right side."""
    features, model, _ = read_detail_map()
    pieces = []
    for feature in features:
        for sign in ((1, -1) if feature.get("mirror", True) else (1,)):
            for path in feature.get("paths", []) + ([feature["path"]] if "path" in feature else []):
                points = [model(p) for p in path]
                pieces += [((a[0], sign * a[1]), (b[0], sign * b[1])) for a, b in zip(points, points[1:])]
    return pieces


def _distance(x, y, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]
    t = np.clip(((x - a[0]) * dx + (y - a[1]) * dy) / max(dx * dx + dy * dy, 1e-12), 0.0, 1.0)
    return np.hypot(x - a[0] - t * dx, y - a[1] - t * dy)


def distance_at(points, reach=FIELD_RANGE):
    """How far each point (N×2, x and y in model units, seen from above) lies from the nearest line; `reach` for
    every point farther than that."""
    x, y = points[:, 0], points[:, 1]
    nearest = np.full(len(points), reach, np.float64)
    for a, b in segments():
        near = np.nonzero((x >= min(a[0], b[0]) - reach) & (x <= max(a[0], b[0]) + reach)
                          & (y >= min(a[1], b[1]) - reach) & (y <= max(a[1], b[1]) + reach))[0]
        nearest[near] = np.minimum(nearest[near], _distance(x[near], y[near], a, b))
    return nearest


def field():
    """The distance to the nearest line at the centre of each texel, up to FIELD_RANGE, rows from the bottom."""
    left, bottom, width, height = FIELD_AREA
    columns, rows = FIELD_SIZE
    cell = width / columns
    nearest = np.full((rows, columns), FIELD_RANGE, np.float64)
    for a, b in segments():
        c0 = max(int((min(a[0], b[0]) - FIELD_RANGE - left) / cell) - 1, 0)
        c1 = min(int((max(a[0], b[0]) + FIELD_RANGE - left) / cell) + 2, columns)
        r0 = max(int((min(a[1], b[1]) - FIELD_RANGE - bottom) / cell) - 1, 0)
        r1 = min(int((max(a[1], b[1]) + FIELD_RANGE - bottom) / cell) + 2, rows)
        if c0 >= c1 or r0 >= r1:
            continue
        x, y = np.meshgrid(left + (np.arange(c0, c1) + 0.5) * cell, bottom + (np.arange(r0, r1) + 0.5) * cell)
        nearest[r0:r1, c0:c1] = np.minimum(nearest[r0:r1, c0:c1], _distance(x, y, a, b))
    return nearest


def write_png(path, grey):
    """An 8-bit greyscale PNG, rows from the top, with the standard library alone: Blender's Python has no
    imaging library."""
    rows, columns = grey.shape
    raw = b"".join(b"\x00" + grey[r].tobytes() for r in range(rows))

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", columns, rows, 8, 0, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def write(path=TEXTURE):
    """Writes the panel lines' texture: the distance as a share of FIELD_RANGE, rows from the top."""
    grey = np.round(np.clip(field() / FIELD_RANGE, 0.0, 1.0) * 255.0).astype(np.uint8)
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    write_png(path, np.ascontiguousarray(grey[::-1]))
    print("Squadra: wrote the panel lines in " + path)


if __name__ == "__main__":
    write(sys.argv[1] if len(sys.argv) > 1 else TEXTURE)
