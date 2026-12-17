"""The Dart's panel lines and screw heads as the hull shader draws them: how far each point of the hull's top, seen
from above, lies from the nearest line (R) and from the nearest screw head's centre (G) of the model's detail map
(detail-map-model.json), kept in a texture.

The shader (Assets/Squadra/Visuals/Shaders/DartHull.shader) draws every line and screw head from it, at any size.
Each line is a thin dark gap between two plates, with each plate's edge bevelled down to it, so the edge on one side
catches the light and the one across turns from it; each screw head a steel dome round a dark socket, in a thin
dark ring. They stay crisp however close the camera comes, and where one is narrower than a pixel it fades out
instead of flickering. This is how Valve magnifies distance fields (Green 2007) and how Golus draws grid lines.
Baked into the hull's maps instead, a line can be no finer than two of their texels, about 1.6 mm: narrower, it
steps from texel to texel and reads as a row of beads close up; and a screw head blurs into a soft dot.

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
# The same for the screw heads' centres: past a head's rim and its dark ring, with steps under two hundredths of a
# millimetre. The shader draws every head at one size (_ScrewSize, a diameter, as the map's "size" in pixels).
SCREW_RANGE = 0.004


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


def screws():
    """Every screw head's centre (x, y) in model units, mirrored to the right side."""
    features, model, _ = read_detail_map()
    centres = []
    for feature in features:
        for sign in ((1, -1) if feature.get("mirror", True) else (1,)):
            centres += [(model(p)[0], sign * model(p)[1]) for p in feature.get("points", [])]
    return centres


def screw_distance_at(points, reach=SCREW_RANGE):
    """How far each point (N×2, model units, seen from above) lies from the nearest screw head's centre; `reach`
    for every point farther than that."""
    nearest = np.full(len(points), reach, np.float64)
    for cx, cy in screws():
        near = np.nonzero((np.abs(points[:, 0] - cx) <= reach) & (np.abs(points[:, 1] - cy) <= reach))[0]
        nearest[near] = np.minimum(nearest[near], np.hypot(points[near, 0] - cx, points[near, 1] - cy))
    return nearest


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


def screw_field():
    """The distance to the nearest screw head's centre at the centre of each texel, up to SCREW_RANGE, rows from the
    bottom."""
    left, bottom, width, height = FIELD_AREA
    columns, rows = FIELD_SIZE
    cell = width / columns
    nearest = np.full((rows, columns), SCREW_RANGE, np.float64)
    for cx, cy in screws():
        if cy < bottom - SCREW_RANGE:
            continue
        c0 = max(int((cx - SCREW_RANGE - left) / cell) - 1, 0)
        c1 = min(int((cx + SCREW_RANGE - left) / cell) + 2, columns)
        r0 = max(int((cy - SCREW_RANGE - bottom) / cell) - 1, 0)
        r1 = min(int((cy + SCREW_RANGE - bottom) / cell) + 2, rows)
        if c0 >= c1 or r0 >= r1:
            continue
        x, y = np.meshgrid(left + (np.arange(c0, c1) + 0.5) * cell, bottom + (np.arange(r0, r1) + 0.5) * cell)
        nearest[r0:r1, c0:c1] = np.minimum(nearest[r0:r1, c0:c1], np.hypot(x - cx, y - cy))
    return nearest


def write_png(path, rgb):
    """An 8-bit RGB PNG, rows from the top, with the standard library alone: Blender's Python has no imaging
    library."""
    rows, columns, _ = rgb.shape
    raw = b"".join(b"\x00" + rgb[r].tobytes() for r in range(rows))

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", columns, rows, 8, 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def write(path=TEXTURE):
    """Writes the texture, rows from the top: R the distance to the nearest line as a share of FIELD_RANGE, G the
    distance to the nearest screw head's centre as a share of SCREW_RANGE, B unused."""
    rgb = np.zeros(FIELD_SIZE[::-1] + (3,), np.uint8)
    rgb[:, :, 0] = np.round(np.clip(field() / FIELD_RANGE, 0.0, 1.0) * 255.0)
    rgb[:, :, 1] = np.round(np.clip(screw_field() / SCREW_RANGE, 0.0, 1.0) * 255.0)
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    write_png(path, np.ascontiguousarray(rgb[::-1]))
    print("Squadra: wrote the panel lines and screw heads in " + path)


if __name__ == "__main__":
    write(sys.argv[1] if len(sys.argv) > 1 else TEXTURE)
