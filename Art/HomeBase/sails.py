"""What makes power without the reactor and what sheds its heat: two solar wings, turned to the star so that its light runs
along them in glints, two pale radiators, edge on to it so that they stay cool, and more solar wings folded away under the
ring's near side."""

import math

from mathutils import Matrix, Vector

from kit import AMBER, COPPER, DARK, DARK_PLATES, PLAIN, PLAIN_LIGHT, STEEL, Look, Part
from layout import STAR_LIGHT, VIEW_AT, VIEW_DISTANCE, VIEW_PITCH

CELLS = Look("Squadron", "Solar", 1.0, 1.0, 0.36)  # the squadron's blue, far down in its shade (Part.tint)
BACK = Look("Dark", "Room", 1.0, 0.0, 0.05)
CERAMIC = Look("Light", "Room", 1.0, 0.0, 0.17)
FRAME = Look("Light", "Room", 1.0, 0.0, 0.02)
# Where they leave the ring: the angle and their size. Clear of the free platforms and their ways, of the Flight Range and of
# the card at the lower left.
SOLAR = [(-30.5, 0.85), (-39.0, 0.80)]
RADIATORS = [(187.0, 0.92), (178.5, 0.80)]
WINGS = [(8, 0), (8, 2), (9, 3), (10, 1)]  # the sectors and bays of the ring under which the folded wings hang


def polar(r, a, z=0.0):
    return (r * math.cos(a), r * math.sin(a), z)


def sails():
    part = Part("Sails", 95)
    part.weight = 0.35
    for degrees, size in SOLAR:
        solar_wing(part, math.radians(degrees), size)
    for degrees, size in RADIATORS:
        radiator(part, math.radians(degrees), size)
    for sector, bay in WINGS:
        folded_wing(part, math.radians(30 * sector + 7.5 * (bay + 0.5)))
    return part


def flat(part, corners, out, look, axis=(1, 0, 0)):
    part.cap(corners, out, look, axis)


# ---------------------------------------------------------------------------------- the solar wings

SPAN, SEGMENTS = 2.45, 8
HEADING, DROP = math.radians(-62), math.radians(-5)  # where they point: past the ring's near side, and a little down
BOW = math.radians(17)  # so far each end is bent away from the middle, so that the glint holds a few segments, not the wing
ASIDE = math.radians(14)  # and so far the whole wing is turned from throwing the light at the player: it has to stay blue


def glancing(point, span):
    """The way a face along <span> must look to throw the star's light at the player, as near as it can."""
    pitch = math.radians(VIEW_PITCH)
    eye = Vector(VIEW_AT) + Vector((0, -math.cos(pitch), math.sin(pitch))) * VIEW_DISTANCE
    half = -Vector(STAR_LIGHT).normalized() + (eye - Vector(point)).normalized()
    return Matrix.Rotation(ASIDE, 3, span) @ (half - span * half.dot(span)).normalized()


def reach(t):
    """How far the cells reach from the truss, above and below it alike."""
    return 0.56 - 0.20 * t ** 1.6


def solar_wing(part, angle, size):
    """One wing. In its own space X runs out along the truss, -Y is the side with the cells and Z lies in their plane."""
    joint = Vector(polar(9.97, angle, -0.36))
    foot = Vector(polar(10.84, angle, -0.76))
    span = Vector((math.cos(HEADING) * math.cos(DROP), math.sin(HEADING) * math.cos(DROP), math.sin(DROP)))
    out = glancing(foot + span * 1.5, span)
    # The arm: a joint on the ring's wall, a knee, and the drum the whole wing turns on.
    with part.at(joint, angle):
        part.block((0.02, 0, -0.13), (0.30, 0.34, 0.28), PLAIN, taper=0.02, cut=0.05)
    part.beam(joint, foot, 0.13, 0.12, PLAIN_LIGHT, 0.012)
    with part.detail(0.4):
        side = Vector((-math.sin(angle), math.cos(angle), 0))
        for s in (-1, 1):
            part.beam(joint + side * (s * 0.12) + Vector((0, 0, -0.12)), foot + side * (s * 0.05) - Vector((0, 0, 0.06)), 0.032, 0.032, STEEL, 0)
    turned = Matrix((span, -out, span.cross(-out))).transposed().to_4x4()
    turned.translation = foot
    with part.at(None, matrix=turned @ Matrix.Scale(size, 4)):
        part.beam((-0.13, 0.0, 0), (0.16, 0.0, 0), 0.17, 0.17, PLAIN, 0.02)
        part.beam((0.155, 0.0, 0), (0.20, 0.0, 0), 0.21, 0.21, STEEL, 0.02)
        start = 0.30
        part.truss((0.19, 0.055, 0), (start + SPAN + 0.02, 0.055, 0), 0.085, FRAME, 0.17, 0.11)
        part.beam((start - 0.045, 0.0, -reach(0) - 0.02), (start - 0.045, 0.0, reach(0) + 0.02), 0.070, 0.055, PLAIN_LIGHT, 0.008, True, (1, 0, 0))  # where the cells fold into
        x, y, long, gap = start, 0.0, SPAN / SEGMENTS, 0.013
        for k in range(SEGMENTS):
            t0, t1 = k / SEGMENTS, (k + 1) / SEGMENTS
            bend = BOW * (2 * (k + 0.5) / SEGMENTS - 1) + part.rng.uniform(-0.014, 0.014)
            with part.at((x, y - 0.012, 0), bend):
                for up in (-1, 1):
                    segment(part, gap, long - gap, up, reach(t0), reach(t1))
            with part.detail(0.3):  # the hinge arms, from the truss out to both edges
                for up in (-1, 1):
                    part.beam((x, 0.040, up * 0.03), (x, y + 0.016, up * (reach(t0) - 0.02)), 0.014, 0.018, STEEL, 0, False, (1, 0, 0))
            x, y = x + long * math.cos(bend), y + long * math.sin(bend)
        part.beam((x + 0.012, y, -reach(1) - 0.015), (x + 0.012, y, reach(1) + 0.015), 0.032, 0.028, PLAIN_LIGHT, 0, True, (1, 0, 0))
        part.glow((x + 0.034, y - 0.007, -0.012), (0.018, 0.024, 0.024), AMBER)
        with part.detail(0.3):
            part.glow((start - 0.045, -0.034, reach(0) + 0.006), (0.024, 0.012, 0.018), AMBER)


def segment(part, x0, x1, up, tall0, tall1):
    """One stiff panel of cells on one side of the truss, in a thin pale frame."""
    low = 0.062
    corner = [(x0, up * low), (x1, up * low), (x1, up * tall1), (x0, up * tall0)]
    middle = [(x0, up * (low + tall0) / 2), (x1, up * (low + tall1) / 2)]
    shade = part.rng.uniform(-0.06, 0.06)
    with part.detail(0.35):
        for lower, upper in ((corner[:2], middle), (middle, corner[3:1:-1])):
            part.tint = -0.93 + shade + part.rng.uniform(-0.05, 0.05)
            flat(part, [(x, -0.006, z) for x, z in (*lower, *upper[::-1])], (0, -1, 0), CELLS)
        part.tint = None
        flat(part, [(x, 0.006, z) for x, z in corner], (0, 1, 0), BACK)
        for i, ((xa, za), (xb, zb)) in enumerate(zip(corner, corner[1:] + corner[:1])):  # the ends a hair thinner, for they cross
            part.beam((xa, 0, za), (xb, 0, zb), 0.016, 0.022 - 0.0016 * (i % 2), FRAME, 0, False, (0, 1, 0))
        part.beam((x0, -0.004, middle[0][1]), (x1, -0.004, middle[1][1]), 0.009, 0.010, FRAME, 0, False, (0, 1, 0))


# ---------------------------------------------------------------------------------- the radiators

TURN = math.radians(37)  # so far from edge on to the star that it still brushes over them and shows them pale
LONG, PANELS, SLATS = 2.05, 6, 7


def upper(t):
    return -0.12 - 1.10 * t ** 1.35


def lower(t):
    return -1.26 - 0.62 * t ** 0.9


def radiator(part, angle, size):
    """One radiator on its arm. In its own space X runs out along it, Y through it and Z up."""
    root = Vector(polar(9.93, angle, -0.34))
    with part.at(None, matrix=Matrix.Translation(root) @ Matrix.Rotation(math.pi - TURN, 4, "Z") @ Matrix.Scale(size, 4)):
        start = 0.86
        for k in range(PANELS):
            t0, t1 = k / PANELS, (k + 1) / PANELS
            x0, x1 = start + LONG * t0 + 0.018, start + LONG * t1 - 0.018
            lean = math.radians(1.3) * (1 if k % 2 else -1)
            with part.at(((x0 + x1) / 2, 0, 0), lean), part.detail(0.35):
                h = (x1 - x0) / 2
                for j in range(SLATS):  # slats of ceramic, each a pipe's breadth from the next
                    s0, s1 = (j + 0.06) / SLATS, (j + 0.94) / SLATS
                    a0, a1 = (upper(t0) + (lower(t0) - upper(t0)) * s for s in (s0, s1))
                    b0, b1 = (upper(t1) + (lower(t1) - upper(t1)) * s for s in (s0, s1))
                    part.tint = part.rng.uniform(0.55, 1.0)
                    for y in (-0.012, 0.012):
                        flat(part, [(-h, y, a1), (h, y, b1), (h, y, b0), (-h, y, a0)], (0, y, 0), CERAMIC)
                    part.tint = None
                    part.beam((-h, 0, a0), (h, 0, b0), 0.018, 0.010, CERAMIC, 0, False)
                for x, t in ((-h, t0), (h, t1)):
                    part.beam((x, 0, upper(t) + 0.012), (x, 0, lower(t) - 0.012), 0.018, 0.034, FRAME, 0, True, (1, 0, 0))
        # The arm: a turning joint on the ring, a spar down the radiator's root and two struts.
        part.block((0.02, 0, -0.14), (0.30, 0.34, 0.30), PLAIN, taper=0.02, cut=0.05)
        part.beam((0.0, 0, 0.02), (start - 0.10, 0, upper(0) - 0.10), 0.14, 0.12, PLAIN_LIGHT, 0.012)
        part.beam((start - 0.125, 0, upper(0) + 0.06), (start - 0.125, 0, lower(0) - 0.06), 0.105, 0.085, PLAIN_LIGHT, 0.010, True, (1, 0, 0))
        with part.detail(0.4):
            part.beam((-0.16, 0, -0.46), (start - 0.14, 0, lower(0) + 0.16), 0.055, 0.055, STEEL, 0)
            for x, y, r, look in ((-0.090, 0.085, 0.034, COPPER), (-0.010, 0.060, 0.028, FRAME)):  # hot coolant comes down one pipe, cool goes back up the other
                part.pipe([(0.05, 0.10, -0.12 + x), (start + x, y, upper(0) - 0.05), (start + x, y, lower(0) - 0.02)], r, look, 8, 0.08)
            for j in range(SLATS):  # and a branch goes to every slat, through a valve
                z = upper(0) + (lower(0) - upper(0)) * (j + 0.5) / SLATS
                part.beam((start - 0.040, 0, z), (start + 0.03, 0, z), 0.030, 0.024, STEEL, 0, False)
                part.block((start - 0.050, 0.055, z - 0.022), (0.130, 0.075, 0.034), PLAIN_LIGHT)
            for s, look in ((2 / SLATS, COPPER), (5 / SLATS, FRAME)):  # the pipes on along the panels
                way = [(start + LONG * t, 0.034, upper(t) + (lower(t) - upper(t)) * s) for t in (0, 0.33, 0.66, 0.985)]
                part.pipe([(start - 0.045, 0.050, way[0][2]), *way], 0.015, look, 6, 0.0)
            part.glow((start - 0.125, 0, upper(0) + 0.06), (0.030, 0.030, 0.022), AMBER)
            part.glow((start + LONG + 0.010, 0, (upper(1) + lower(1)) / 2), (0.022, 0.030, 0.030), AMBER)


# ---------------------------------------------------------------------------------- the folded wings


def folded_wing(part, angle):
    """A solar wing folded up under the ring: a rail along it, and its leaves hanging from it like the pages of a fan."""
    leaves, page, deep, drop = 11, 0.088, 0.46, 0.40
    long = leaves * page
    with part.at(polar(9.50, angle, -0.86), angle + math.pi / 2):
        part.block((0, 0, 0.0), (long + 0.22, 0.30, 0.10), PLAIN, chamfer=0.012)
        part.block((0, 0, -0.045), (long + 0.10, 0.10, 0.05), DARK_PLATES)
        for sign in (-1, 1):
            part.block((sign * (long / 2 + 0.055), 0, -drop - 0.02), (0.055, deep + 0.06, drop + 0.03), PLAIN_LIGHT, taper=-0.004)
        with part.detail(0.35):
            for k in range(leaves):  # pages, in turn from the front of the rail to its back
                x0, x1 = -long / 2 + k * page, -long / 2 + (k + 1) * page
                x0, x1 = (x0, x1) if k % 2 == 0 else (x1, x0)
                part.tint = -0.72 + part.rng.uniform(-0.10, 0.10)
                for flip in (-1, 1):
                    n = Vector((deep, -(x1 - x0), 0)).normalized() * flip
                    shift = n * 0.004
                    page_of = [(x0, -deep / 2, -drop), (x1, deep / 2, -drop), (x1, deep / 2, -0.04), (x0, -deep / 2, -0.04)]
                    part.cap([Vector(p) + shift for p in page_of], n, CELLS)
                part.tint = None
                if k % 2 == 0:  # the pale spine between two pages, at the front
                    part.beam((x0, -deep / 2 - 0.004, -drop - 0.012), (x0, -deep / 2 - 0.004, -0.03), 0.016, 0.016, FRAME, 0, True, (0, 1, 0))
            part.beam((-long / 2, -deep / 2 - 0.004, -drop - 0.012), (long / 2, -deep / 2 - 0.004, -drop - 0.012), 0.012, 0.012, FRAME, 0, False)
            for sign in (-1, 1):
                part.glow((sign * (long / 2 + 0.055), -deep / 2 - 0.032, -0.08), (0.022, 0.006, 0.022), AMBER)
