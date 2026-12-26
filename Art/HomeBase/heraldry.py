"""What tells of the squadron's past: the great relief of a Dart that leans back over Command's gate, and the plates along the
first terrace. Stone, a little brass, and the light of the star brushing across it from the side."""

import math

import numpy as np
from mathutils import Matrix, Vector

from kit import COPPER, DARK, EDGE, LAMP, PAINT, PLAIN, PLAIN_LIGHT, SQUADRON, STEEL, Look, rectangle

FIELD = Look("Dark", "Plain", 1.0, 0.30, 0.03)
STONE = Look("Light", "Plain", 1.0, 0.75, 0.02)
BODY = Look("Armor", "Plain", 1.0, 0.7, 0.03)
# The slab: from its foot behind the gate up to the crest, and half its width.
SLAB_FOOT, SLAB_TOP, SLAB_HALF = (-2.74, 0.60), (-1.66, 1.74), 0.40
GROUND = 0.30  # how low its sides reach into the terraces
# The Dart from above as it is modeled (Assets/Squadra/Visuals/Models/Dart), one side of it: half its width, and how far
# ahead of its middle. First its wing, then the ridge of its body.
WING = [(0.0, 0.509), (0.055, 0.286), (0.121, 0.0), (0.313, -0.424), (0.313, -0.484), (0.162, -0.433), (0.134, -0.475), (0.108, -0.380), (0.070, -0.366),
        (0.0, -0.366)]
RIDGE = [(0.0, 0.500), (0.024, 0.300), (0.040, 0.080), (0.046, -0.120), (0.046, -0.340), (0.0, -0.340)]


def monument(part):
    y0, z0 = SLAB_FOOT
    y1, z1 = SLAB_TOP
    way = Vector((0, y1 - y0, z1 - z0))
    long, up = way.length, way.normalized()
    right = Vector((1, 0, 0))
    lean = Matrix((right, up, right.cross(up))).transposed().to_4x4()
    lean.translation = Vector((0, y0, z0))
    for s in (-1, 1):  # what carries it, down into the terraces
        part.cap([(s * (SLAB_HALF - 0.02), y, z) for y, z in ((y0, GROUND), (y1 + 0.3, GROUND), (y1 + 0.3, z1), (y1, z1), (y0, z0))], (s, 0, 0), BODY)
    with part.at(None, matrix=lean):
        with part.at((0, long / 2, 0)):
            part.stack(rectangle(2 * SLAB_HALF, long, 0.05), [(0, -0.10), (0, 0.004), (-0.022, 0.026)], [BODY, EDGE], FIELD, 0.0, 0.0)
        with part.detail(1.2):
            inset, w = SLAB_HALF - 0.052, 0.012
            for a, b in (((-inset, 0.055), (inset, 0.055)), ((inset, 0.055), (inset, long - 0.055)), ((inset, long - 0.055), (-inset, long - 0.055)),
                         ((-inset, long - 0.055), (-inset, 0.055))):  # a thin line of brass round it
                part.beam((*a, 0.027), (*b, 0.027), w, 0.012, COPPER, 0, True, (0, 0, 1))
            for k in range(-3, 4):  # its trail: rays that open toward the gate
                a = k * 0.135
                foot = 0.105
                top = 0.40 - 0.012 * abs(k)
                part.beam((math.tan(a) * 0.10 + k * 0.012, top, 0.028), (math.tan(a) * (0.10 + top - foot) + k * 0.030, foot, 0.028), 0.016, 0.014,
                          COPPER if k % 2 == 0 else STONE, 0, True, (0, 0, 1))
            with part.at((0, 0.925, 0.026)):
                dart(part)
            for s in (-1, 1):  # lamps at its foot, which nobody notices
                part.block((s * 0.30, 0.030, 0.026), (0.070, 0.030, 0.030), DARK)
                part.glow((s * 0.30, 0.046, 0.040), (0.050, 0.004, 0.012), LAMP)
                part.lamp((s * 0.30, 0.075, 0.130), 0.24, "Lamp", 0.03, (-s * 0.25, 1, -0.45))


def dart(part):
    """The relief: wings that fall away from the body and a body with a sharp ridge, so that one side of each is lit."""
    size = 0.98

    def half(shape, side, middle, slope):
        points = [(side * x * size, y * size, middle - slope * x) for x, y in shape]
        part.cap(points, (side * slope, 0, 1), STONE, (1, 0, 0))
        for a, b in zip(points, points[1:]):  # its edge, down to the slab
            if a[0] == b[0] == 0:
                continue
            out = np.array([b[1] - a[1], a[0] - b[0], 0.0]) * -side
            part.cap([a, b, (b[0], b[1], -0.004), (a[0], a[1], -0.004)], out, EDGE)

    for side in (-1, 1):
        half(WING, side, 0.052, 0.120)
        half(RIDGE, side, 0.100, 1.05)
        part.drum((side * 0.140 * size, -0.290 * size, 0.030), 0.024, 0.012, STEEL, 12, chamfer=0)
        part.drum((side * 0.140 * size, -0.290 * size, 0.030), 0.012, 0.015, DARK, 10, chamfer=0)
    for y0, y1, w, h, look in ((-0.330, -0.395, 0.058, 0.060, PLAIN), (-0.393, -0.415, 0.046, 0.046, DARK), (-0.413, -0.450, 0.056, 0.056, PLAIN_LIGHT)):  # its engine
        part.block((0, (y0 + y1) / 2 * size, 0), (2 * w * size, (y0 - y1) * size, h), look, chamfer=0.010)


def plates(part, front, first, step, count):
    """Engraved plates in a row on both sides of the gate, one for everything the squadron does not want to forget."""
    for side in (-1, 1):
        for k in range(count):
            with part.on_wall((side * (first + k * step), front, 0.249), (0, -1, 0)), part.detail(1.2):
                wide, tall = 0.176, 0.106
                part.crate_at((0, 0, 0), (wide, tall, 0.007), COPPER)
                with part.at((0, 0, 0.0082)):
                    part.cap([(x, y, 0) for x, y in rectangle(wide - 0.014, tall - 0.014)], (0, 0, 1), SQUADRON if k == 0 else FIELD)
                with part.at((0, 0, 0.0094)):
                    if k == 0:
                        part.emblem(0, 0, 0.13, PAINT)
                        continue
                    part.emblem(0, 0.026, 0.060, COPPER)
                    for j, long in enumerate((0.120, 0.095 + 0.012 * (k % 3), 0.060 + 0.020 * (k % 2))):
                        y = 0.002 - j * 0.015
                        part.cap([(x, y + z, 0) for x, z in rectangle(long, 0.0055)], (0, 0, 1), PAINT)
