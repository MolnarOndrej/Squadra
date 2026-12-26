"""The heart of the base: the long keel under the citadel with the reactor in it. The game looks down on it through the gap
between the Shield Lab and the Hangar, the reactor itself just under the road between them and over the ring's near side."""

import math

from kit import (ACCENT, AMBER, COPPER, DARK, DARK_PLATES, EDGE, LAMP, PLAIN, PLAIN_LIGHT, STEEL, WORKS, WORKS_SMALL, Look, Part, mark, outline, polygon,
                 trim)

FULL = 2 * math.pi
FRONT = -math.pi / 2
SIDES = 12
TOP, NECK, WAIST, TAIL, TIP = -1.90, -4.42, -4.98, -6.95, -7.60  # the heights at which its shape changes
RINGS = (-2.20, -2.68, -3.15, -3.61, -4.06)  # round the neck
CLAMPS = (-5.10, -5.92, -6.74)  # round the reactor
STAVES = 14
SLIT = 0.032  # half the width of the lit slit down its front
VANES = [FRONT + math.radians(a) for a in (52, 104, 156, 204, 256, 308)]
SHELL = Look("Armor", "Plating", 0.7, 0.7, 0.03)
DARK_SHELL = Look("Dark", "Plating", 0.6, 0.6, 0.03)


def polar(r, a, z=0.0):
    return (r * math.cos(a), r * math.sin(a), z)


def reach(z):
    """How far out the keel comes at a height: it narrows all the way down."""
    points = ((TOP, 1.60), (NECK, 1.06), (WAIST, 1.00), (TAIL, 0.80), (TIP, 0.28))
    for (z0, r0), (z1, r1) in zip(points, points[1:]):
        if z >= z1:
            return r0 + (r1 - r0) * (z0 - z) / (z0 - z1)
    return points[-1][1]


def keel(part):
    """Everything of it but the light in it. Nothing here is pointed at, so all of it is small parts of the citadel."""
    with part.detail(0.55):
        ground = polygon(1.0, SIDES, math.pi / SIDES)

        def barrel(points, looks, top=None):
            part.stack(ground, [(r - 1.0, z) for r, z in points], looks, top, 0.010, 0.012)

        # The collar it hangs from, the neck, the reactor's shoulder and hull, and the tail. Walls run upward.
        barrel([(1.30, -1.96), (1.62, -1.86), (1.68, -1.80), (1.68, -1.62), (1.60, -1.56), (1.72, -1.38)],
               [WORKS_SMALL, EDGE, trim("Edge", "Light", 0.7), DARK, WORKS])
        barrel([(0.50, NECK - 0.02), (0.60, TOP - 0.10)], [trim("Cells", "Dark", 0.6)])
        barrel([(reach(WAIST) - 0.10, WAIST - 0.02), (reach(WAIST) - 0.06, WAIST), (reach(WAIST) - 0.06, WAIST + 0.10), (0.62, NECK - 0.05), (0.56, NECK)],
               [DARK, trim("Bolted", "Light"), SHELL, EDGE], WORKS_SMALL)
        barrel([(reach(TAIL) - 0.17, TAIL), (reach(WAIST) - 0.15, WAIST)], [DARK_SHELL])
        barrel([(0.16, TIP - 0.10), (0.24, TIP), (0.60, TAIL - 0.10), (0.74, TAIL - 0.06), (0.74, TAIL + 0.02)],
               [DARK, SHELL, EDGE, DARK_PLATES], DARK)
        for k in range(SIDES):  # brackets that carry the collar
            a = FULL * (k + 0.5) / SIDES
            with part.at(polar(1.70, a, -1.90), a):
                part.block((0, 0, 0), (0.14, 0.10, 0.44), PLAIN_LIGHT if k % 3 == 0 else PLAIN, taper=0.012)
        neck(part)
        reactor(part)
        spine(part)
        tail(part)


def hoop(part, r, z, wide, tall, look=PLAIN, bevel=EDGE):
    """A ring round the keel, open where its lit slit runs down the front."""
    gap = (SLIT + 0.055) / r
    part.revolve([(r - wide, z - tall / 2), (r - 0.03, z - tall / 2), (r, z - tall / 4), (r, z + tall * 0.30), (r - 0.028, z + tall / 2), (r - wide, z + tall / 2)],
                 [DARK, look, trim("Bolted", "Armor", 0.7), bevel, look, DARK], FRONT + gap, FRONT + FULL - gap, 34, 0.0, ends=PLAIN)


def neck(part):
    """Six blades that hold five rings, and what runs down between them."""
    for a in VANES:
        c, s = math.cos(a), math.sin(a)
        levels = [TOP + 0.02, *RINGS, NECK - 0.10]
        for z0, z1 in zip(levels, levels[1:]):
            out0, out1, waist = reach(z0) - 0.10, reach(z1) - 0.10, (z0 + z1) / 2
            for side in (-1, 1):  # both faces of a blade, hollowed between two rings
                deep = [(0.48, z0), (0.48, z1), (out1, z1), (out1 - 0.16, waist), (out0, z0)]
                part.cap([(r * c - s * 0.024 * side, r * s + c * 0.024 * side, z) for r, z in deep], (-s * side, c * side, 0), DARK_SHELL)
            for (r0, h0), (r1, h1) in (((out0, z0), (out1 - 0.16, waist)), ((out1 - 0.16, waist), (out1, z1))):
                part.beam(polar(r0, a, h0), polar(r1, a, h1), 0.056, 0.020, PLAIN_LIGHT, 0, False, (c, s, 0))
    for k, z in enumerate(RINGS):
        hoop(part, reach(z), z, 0.20, 0.13 if k % 2 else 0.16, PLAIN if k % 2 else PLAIN_LIGHT)
        for a in VANES:  # shoes where a blade holds a ring
            with part.at(polar(reach(z) - 0.02, a, z - 0.11), a):
                part.block((0, 0, 0), (0.10, 0.13, 0.22), PLAIN, taper=0.010)
                if k % 2:
                    part.glow((0.052, 0, 0.13), (0.008, 0.030, 0.018), AMBER)


def reactor(part):
    """The reactor: a dark hull behind its staves, clasped by three clamps."""
    top, foot, half = WAIST + 0.015, TAIL + 0.01, 0.150
    stave = [(-half, 0.035), (-half + 0.035, 0.07), (half - 0.035, 0.07), (half, 0.035), (half, -0.06), (-half, -0.06)]
    for k in range(STAVES):
        a = FRONT + FULL * (k + 0.5) / STAVES
        side, out = (math.sin(a), -math.cos(a), 0), (math.cos(a), math.sin(a), 0)
        frames = [(polar(reach(z) - 0.10, a, z), side, out, top - z, (reach(z) / reach(WAIST), 1.0)) for z in (top, (top + foot) / 2, foot)]
        part.sweep(frames, outline(stave[::-1], [None, DARK, EDGE, SHELL, EDGE, DARK], 0.0), PLAIN)
        if k % 2:  # every second one carries fins to shed its heat
            for j in range(7):
                z = -5.30 - j * 0.066
                with part.at(polar(reach(z) - 0.035, a, z), a):
                    part.block((0, 0, 0), (0.030, 0.17, 0.028), DARK)
    for z in CLAMPS:
        hoop(part, reach(z) + 0.055, z, 0.16, 0.12, PLAIN_LIGHT)
        for k in range(1, STAVES):
            a = FRONT + FULL * k / STAVES
            with part.at(polar(reach(z) + 0.045, a, z - 0.045), a):
                part.block((0, 0, 0), (0.05, 0.06, 0.09), STEEL)
    # A walk round its shoulder, for whoever looks after it, with two lit rooms.
    r, z = reach(WAIST) + 0.13, WAIST + 0.085
    part.revolve([(r - 0.24, z - 0.02), (r, z - 0.02), (r, z), (r - 0.24, z)], [DARK, EDGE, PLAIN_LIGHT, None], FRONT + 0.14, FRONT + FULL - 0.14, 32, 0.0, ends=PLAIN)
    for sign in (-1, 1):
        part.rail([polar(r - 0.012, FRONT + sign * (0.15 + 0.13 * k), z) for k in range(9)], 0.055, 0.13)
        a = FRONT + sign * 0.62
        with part.at(polar(reach(WAIST) - 0.13, a, z), a + math.pi / 2):
            part.block((0, 0, 0), (0.30, 0.20, 0.15), PLAIN, taper=0.010)
            for x in (-0.09, 0.0, 0.09):
                part.glow((x, -0.099, 0.055), (0.055, 0.006, 0.045), LAMP)
            part.lamp((0, -0.17, 0.10), 0.16, "Lamp", 0.04, (0, -0.4, -1))


def spine(part):
    """Two fins down the front with the slit between them, and conduits that come down beside it."""
    levels = [TOP - 0.02, NECK, WAIST, TAIL + 0.02]
    for sign in (-1, 1):
        for z0, z1 in zip(levels, levels[1:]):
            r0, r1 = reach(z0) + 0.075, reach(z1) + 0.075
            x = sign * (SLIT + 0.030)
            part.beam((x, -r0 + 0.10, z0), (x, -r1 + 0.10, z1), 0.056, 0.24, PLAIN_LIGHT, 0.010, True, (0, -1, 0))
        for turn, radius, look in ((0.27, 0.036, COPPER), (0.40, 0.050, STEEL), (0.70, 0.060, DARK)):
            a = FRONT + sign * turn
            out = 0.02 + radius
            way = [polar(1.40, a, TOP + 0.14), polar(reach(TOP) + out, a, TOP - 0.06), polar(reach(NECK) + out, a, NECK + 0.10)]
            if turn < 0.3:  # the brass ones feed the reactor through its shoulder
                way += [polar(reach(NECK) + out, a, NECK - 0.14), polar(reach(WAIST) - 0.02, a, WAIST + 0.24), polar(reach(WAIST) - 0.02, a, WAIST + 0.02)]
            else:
                way += [polar(0.66, a, NECK - 0.02)]
            part.pipe(way, radius, look, 8, 0.10)
            for z in RINGS:  # held to every ring
                with part.at(polar(reach(z) + out * 0.7, a, z - 0.03), a):
                    part.block((0, 0, 0), (0.05 + radius * 1.6, radius * 2.7, 0.06), PLAIN)
    for z in (*RINGS, *CLAMPS):  # bars across the slit
        r = reach(z) + 0.115
        part.beam((-SLIT - 0.03, -r + 0.05, z), (SLIT + 0.03, -r + 0.05, z), 0.030, 0.030, STEEL, 0, False)
    for z in (-2.45, -3.40, -5.10, -5.55, -6.00, -6.45):  # what the slit throws on the fins and rings
        part.lamp((0, -reach(z) - 0.30, z), 0.42, "Accent", 0.05, (0, 1, 0))


def tail(part):
    """What hangs from the reactor: its last fins, and a mast with a light."""
    for k in range(6):
        a = FRONT + FULL * (k + 0.5) / 6
        c, s = math.cos(a), math.sin(a)
        blade = [(0.18, TIP - 0.08), (0.30, TIP - 0.34), (0.40, TIP - 0.02), (0.78, TAIL - 0.12), (0.62, TAIL - 0.06)]
        for side in (-1, 1):
            part.cap([(r * c - s * 0.020 * side, r * s + c * 0.020 * side, z) for r, z in blade], (-s * side, c * side, 0), SHELL)
        for (r0, z0), (r1, z1) in zip(blade[1:3], blade[2:4]):
            part.beam(polar(r0, a, z0), polar(r1, a, z1), 0.048, 0.018, EDGE, 0, False, (c, s, 0))
    part.beam((0, 0, TIP + 0.02), (0, 0, TIP - 0.55), 0.075, 0.075, STEEL, 0.008)
    part.beam((0, 0, TIP - 0.53), (0, 0, TIP - 0.95), 0.035, 0.035, STEEL, 0)
    part.drum((0, 0, TIP - 0.58), 0.085, 0.06, DARK, 12)
    part.glow((0, 0, TIP - 0.98), (0.034, 0.034, 0.034), AMBER)


def heart():
    """The light in it, by itself so that the game can let it breathe: the slit down the front, and a gleam between the
    staves beside it. Marks at both ends say where it runs."""
    part = Part("Heart", 90)
    with part.detail(0.2):
        levels = [TOP - 0.06, NECK, WAIST, TAIL + 0.06]
        for z0, z1 in zip(levels, levels[1:]):
            r0, r1, w = reach(z0) + 0.035, reach(z1) + 0.035, SLIT + 0.005
            part.cap([(-w, -r1, z1), (w, -r1, z1), (w, -r0, z0), (-w, -r0, z0)], (0, -1, 0.1), ACCENT, (1, 0, 0))
        for k in (2, 3, 11, 12):  # thin as a hair
            with part.at((0, 0, 0), FULL * k / STAVES):
                for z0, z1 in zip(CLAMPS, CLAMPS[1:]):
                    top, foot, w = z0 - 0.08, z1 + 0.08, 0.013
                    part.beam((0, 0.165 - reach(top), top), (0, 0.165 - reach(foot), foot), 2 * w, 0.080, ACCENT, 0, False, (0, -1, 0))
    return [part, mark("Heart.Top", (0, 0, TOP)), mark("Heart.Foot", (0, 0, TIP))]
