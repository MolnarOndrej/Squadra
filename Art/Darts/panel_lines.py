"""The Dart's panel lines and screw heads as the hull shader draws them: how far each point of the hull's top, seen
from above, lies from the nearest line (R) and from the nearest screw head's centre (G) of the model's detail map
(detail-map-model.json), kept in a texture. Above the top view the texture holds a strip for the blue body's steep
sides, seen from the side, with the lines and heads below (SIDE_LINES, SIDE_SCREWS).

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
# Above it lies the strip for the body's sides, on the same texels: x along the hull and, up from the strip's foot,
# the height above the hull's own middle. Both sides take the same strip, as they do the same half of the top. The
# shader holds the same height (PanelLineSide).
SIDE_ROWS = 400
# The body's sides, as the finish concept draws them: one long seam low on each, just above the crease where the side
# turns out to the wing, stepping up past the gun bay and running on to the nose, with a screw under the step, one near
# the nose and one at the tail. (x, z) in model units.
SIDE_LINES = [[(-0.330, 0.0412), (-0.150, 0.0405), (0.068, 0.0392), (0.098, 0.0492), (0.180, 0.0462), (0.260, 0.0392),
               (0.340, 0.0320), (0.410, 0.0262), (0.440, 0.0238)]]
SIDE_SCREWS = [(-0.318, 0.0475), (0.104, 0.0425), (0.330, 0.0282)]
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


def side_segments():
    """The lines on the body's sides as straight pieces (a, b), (x, z) in model units."""
    return [piece for line in SIDE_LINES for piece in zip(line, line[1:])]


def screw_distance_at(points, reach=SCREW_RANGE, centres=None):
    """How far each point (N×2, model units, seen from above) lies from the nearest screw head's centre; `reach`
    for every point farther than that. For the body's sides, the points as (x, z) and the centres SIDE_SCREWS."""
    nearest = np.full(len(points), reach, np.float64)
    for cx, cy in (screws() if centres is None else centres):
        near = np.nonzero((np.abs(points[:, 0] - cx) <= reach) & (np.abs(points[:, 1] - cy) <= reach))[0]
        nearest[near] = np.minimum(nearest[near], np.hypot(points[near, 0] - cx, points[near, 1] - cy))
    return nearest


def _distance(x, y, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]
    t = np.clip(((x - a[0]) * dx + (y - a[1]) * dy) / max(dx * dx + dy * dy, 1e-12), 0.0, 1.0)
    return np.hypot(x - a[0] - t * dx, y - a[1] - t * dy)


def distance_at(points, reach=FIELD_RANGE, pieces=None):
    """How far each point (N×2, x and y in model units, seen from above) lies from the nearest line; `reach` for
    every point farther than that. For the body's sides, the points as (x, z) and the pieces side_segments()."""
    x, y = points[:, 0], points[:, 1]
    nearest = np.full(len(points), reach, np.float64)
    for a, b in (segments() if pieces is None else pieces):
        near = np.nonzero((x >= min(a[0], b[0]) - reach) & (x <= max(a[0], b[0]) + reach)
                          & (y >= min(a[1], b[1]) - reach) & (y <= max(a[1], b[1]) + reach))[0]
        nearest[near] = np.minimum(nearest[near], _distance(x[near], y[near], a, b))
    return nearest


def field(pieces, rows):
    """The distance to the nearest of the pieces at the centre of each texel, up to FIELD_RANGE, this many rows from
    the bottom."""
    left, bottom, width, _ = FIELD_AREA
    columns = FIELD_SIZE[0]
    cell = width / columns
    nearest = np.full((rows, columns), FIELD_RANGE, np.float64)
    for a, b in pieces:
        c0 = max(int((min(a[0], b[0]) - FIELD_RANGE - left) / cell) - 1, 0)
        c1 = min(int((max(a[0], b[0]) + FIELD_RANGE - left) / cell) + 2, columns)
        r0 = max(int((min(a[1], b[1]) - FIELD_RANGE - bottom) / cell) - 1, 0)
        r1 = min(int((max(a[1], b[1]) + FIELD_RANGE - bottom) / cell) + 2, rows)
        if c0 >= c1 or r0 >= r1:
            continue
        x, y = np.meshgrid(left + (np.arange(c0, c1) + 0.5) * cell, bottom + (np.arange(r0, r1) + 0.5) * cell)
        nearest[r0:r1, c0:c1] = np.minimum(nearest[r0:r1, c0:c1], _distance(x, y, a, b))
    return nearest


def screw_field(centres, rows):
    """The distance to the nearest of the screw heads' centres at the centre of each texel, up to SCREW_RANGE, this
    many rows from the bottom."""
    left, bottom, width, _ = FIELD_AREA
    columns = FIELD_SIZE[0]
    cell = width / columns
    nearest = np.full((rows, columns), SCREW_RANGE, np.float64)
    for cx, cy in centres:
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
    distance to the nearest screw head's centre as a share of SCREW_RANGE, B unused. The top view at the bottom, the
    sides' strip above it."""
    columns, rows = FIELD_SIZE
    lines = np.concatenate([field(segments(), rows), field(side_segments(), SIDE_ROWS)])
    heads = np.concatenate([screw_field(screws(), rows), screw_field(SIDE_SCREWS, SIDE_ROWS)])
    rgb = np.zeros((rows + SIDE_ROWS, columns, 3), np.uint8)
    rgb[:, :, 0] = np.round(np.clip(lines / FIELD_RANGE, 0.0, 1.0) * 255.0)
    rgb[:, :, 1] = np.round(np.clip(heads / SCREW_RANGE, 0.0, 1.0) * 255.0)
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    write_png(path, np.ascontiguousarray(rgb[::-1]))
    print("Squadra: wrote the panel lines and screw heads in " + path)


if __name__ == "__main__":
    write(sys.argv[1] if len(sys.argv) > 1 else TEXTURE)
