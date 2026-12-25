"""Command: the stepped citadel, its tower with the glazed bridge, and the giant horns that sweep in round it."""

import math

import numpy as np
from mathutils import Vector

from heart import heart, keel
from heraldry import monument, plates
from kit import (ACCENT, AMBER, ARMOR, ARMOR_SMALL, DARK, DARK_PLATES, DECK, DECK_SMALL, EDGE, LAMP, LIGHT, PAINT, PLAIN, PLAIN_LIGHT, SQUADRON, STEEL,
                 WINDOW, WORKS, WORKS_SMALL, YELLOW, YELLOW_HAZARD, Look, Part, crest_lamps, mark, outline, polygon, rectangle, trim)
from layout import COMMAND, DOCKS, openings
from traffic import figure
from wheel import ROAD_HALF, lamp_post, polar

FOOT = DOCKS["Command"][2]
SIDES = 12
# The steps: half their width and depth, how much of their corners is cut off, and how high their deck lies.
STEPS = [(3.20, 2.95, 1.45, 0.34), (2.90, 2.48, 0.95, 0.76), (2.50, 2.02, 0.75, 1.22), (2.05, 1.60, 0.60, 1.70), (1.55, 1.20, 0.45, 2.10)]
LIP = 0.16
FLOOR = 4.325  # of the bridge's room
RECESS_LAMP = 0.22
FRONT = -math.pi / 2
# What the steps are made of. Their shades differ little, and lie light over dark, so that a step reads as one band.
TIER_LIP = Look("Light", "Plating", 0.8, 0.7, 0.03)
TIER_DECK = Look("Light", "Deck", 0.6, 0.5, 0.03)
TIER_BLOCK = Look("Armor", "Plain", 1.0, 0.7, 0.04)
TIER_FOOT = Look("Dark", "Plain", 1.0, 0.4, 0.03)
TIER_WALLS = [Look("Dark", name, 1.0, 0.45, 0.03) for name in ("Cells", "Hatches", "Cells", "Vents", "Cells")]
CRESTED = 4  # the step whose middle bears the squadron's crest
RAMP_DECK = Look("Deck", "Deck", 0.6, 0.35, 0.02)
KERB = Look("Light", "Plain", 1.0, 0.9, 0.02)
ROOM_FLOOR = Look("Deck", "Room", 1.0, 0.0, 0.04)
ROOM_WALL = Look("Light", "Room", 1.0, 0.0, 0.03)
ROOM_BAND = Look("Squadron", "Room", 1.0, 0.0, 0.03)
# For every step, by its side (0 is the front, 7 and 1 the cut corners beside it, 6 and 2 the flanks): where along it a band
# of windows sits, and its districts: where, how wide, how many huts, the height of the tallest.
TIER_WINDOWS = [((7, 0.65), (1, 0.37)), ((0, 0.62),), ((7, 0.5), (1, 0.45)), ((0, 0.36),), ((1, 0.5),)]
DISTRICTS = [((7, 0.62, 0.9, 5, 0.30), (1, 0.28, 0.8, 4, 0.26)), ((0, 0.93, 0.5, 3, 0.20),), ((7, 0.45, 0.6, 3, 0.26), (0, 0.66, 0.24, 2, 0.13), (1, 0.6, 0.6, 3, 0.24)),
             ((0, 0.05, 0.4, 2, 0.20), (0, 0.95, 0.4, 2, 0.24)), ()]
# Clusters of masts on the steps' flanks: x, y and height of the deck they stand on, and the masts' heights.
SPIRES = [(-1.80, -0.42, 1.70, (0.50, 1.05, 1.50, 0.75)), (-2.27, -0.80, 1.22, (0.55, 0.90, 0.40)), (1.80, -0.36, 1.70, (0.70, 1.35, 0.95, 0.50)),
          (2.27, -0.78, 1.22, (0.40, 0.80, 0.55))]


def build_command():
    body = Part("Citadel", 7)
    foundation(body)
    keel(body)
    low = 0.0
    for i, step in enumerate(STEPS):
        terrace(body, i, step, low)
        low = step[3]
    for cluster in SPIRES:
        spires(body, *cluster)
    tower(body)
    bridge(body)
    entrance(body)
    monument(body)
    plates(body, -STEPS[0][1] - 0.001, 0.68, 0.215, 5)
    crest(body)
    marks = [pad(body, k, x, -1.75) for k, x in enumerate((-2.35, 2.35))] + campaign_marks()
    dish = radar()
    return [body, *horns(), dish, *heart(), *marks, mark("Table", (0, 0, FLOOR + 0.089))]


def foundation(part):
    """The round foot, which the roads run up to, and what hangs beneath it."""
    r, sides, full = FOOT, 72, 2 * math.pi
    part.revolve([(r - 0.55, -0.70), (r - 0.06, -0.38), (r - 0.10, -0.36)], [DARK_PLATES, DARK], 0, full, sides, 0.01, closed=False)
    part.revolve([(r - 0.10, -0.20), (r, -0.18)], DARK, 0, full, sides, 0.004, closed=False)
    part.revolve([(r, -0.18), (r, -0.01), (r - 0.03, 0.0), (2.75, 0.0)], [None, ARMOR, DECK], 0, full, sides, 0.01, closed=False)
    gaps = openings(COMMAND, r)
    bays = 36
    for k in range(bays):
        a, b = full * k / bays, full * (k + 1) / bays
        part.revolve([(r - 0.10, -0.36), (r - 0.10, -0.20)], trim("Windows" if k % 7 == 3 else part.rng.choice(("Cells", "Pipes", "Cells")), "Dark"),
                     a, b, 2, 0, closed=False)
        part.revolve([(r, -0.18), (r, -0.01)], trim(part.rng.choice(("Edge", "Hatches", "Bolted", "Vents"))), a, b, 2, 0, closed=False)
        if all(abs((a - g + math.pi) % full - math.pi) > (ROAD_HALF + 0.07) / r for g in gaps):
            part.revolve([(r - 0.16, -0.52), (r - 0.03, -0.40), (r + 0.04, -0.18), (r + 0.04, 0.02), (r - 0.02, 0.12), (r - 0.11, 0.12), (r - 0.11, 0.0)],
                         PLAIN_LIGHT if k % 3 == 0 else PLAIN, a - 0.011, a + 0.011, 1, 0.008, ends=PLAIN)
    with part.detail(0.5):
        part.stack((r - 0.55, 48), [(-0.15, -1.0), (-0.02, -0.70)], [WORKS])
        part.stack((r * 0.62, 32), [(-0.12, -1.40), (0, -0.95)], [WORKS])
        for _ in range(34):
            a, d, drop = part.rng.uniform(math.pi, full), part.rng.uniform(1.4, 2.8), part.rng.uniform(0.12, 0.4)
            with part.at(polar(d, a, -0.95 - drop - part.hair()), a):
                part.block((0, 0, 0), (part.rng.uniform(0.15, 0.4), part.rng.uniform(0.15, 0.4), drop + 0.03), part.rng.choice((WORKS_SMALL, DARK_PLATES)), taper=-0.03)
        for g in gaps:  # a gate where every road arrives
            for s in (-1, 1):
                with part.at(polar(r - 0.07, g + s * (ROAD_HALF + 0.06) / r, 0), g):
                    part.block((0, 0, 0), (0.16, 0.06, 0.24 - part.hair()), PLAIN_LIGHT, taper=0.01)
                    part.glow((0, 0, 0.226), (0.06, 0.025, 0.028), LAMP)
            part.lamp(polar(r + 0.05, g, 0.5), 1.0, "Lamp", 0.08)
            with part.at(polar(r - 0.24, g, 0.002), g):
                part.cap([(-0.022, -0.27, 0), (0.022, -0.27, 0), (0.022, 0.27, 0), (-0.022, 0.27, 0)], (0, 0, 1), YELLOW_HAZARD, (0, 1, 0))


def corners_of(step):
    """The corners of a step, anticlockwise from the left end of its front: long sides with their corners cut off."""
    w, d, cut, _ = step
    return [(-w + cut, -d), (w - cut, -d), (w, -d + cut), (w, d - cut), (w - cut, d), (-w + cut, d), (-w, d - cut), (-w, -d + cut)]


def on_side(corners, side, share, inset=0.0):
    """A point on one side of a step, <share> of the way along it and <inset> in from its edge; the side's yaw and length."""
    a, b = Vector(corners[side]), Vector(corners[(side + 1) % len(corners)])
    way = (b - a).normalized()
    x, y = a.lerp(b, share) + Vector((-way.y, way.x)) * inset
    return x, y, math.atan2(way.y, way.x), (b - a).length


def terrace(part, index, step, low):
    """One step: a deck with a deep light lip that overhangs a dark recess, so that each step reads as one bright band over
    one dark band from afar. The lowest has a broad bastion behind the door, on which the relief stands (heraldry.py)."""
    ground, top = corners_of(step), step[3]
    lip, tall = top - LIP, top - low
    part.stack(ground, [(-0.02, low), (-0.02, low + 0.05), (-0.10, low + 0.07), (-0.10, lip - 0.03), (0.0, lip), (0.0, top - 0.026), (-0.026, top)],
               [TIER_FOOT, TIER_FOOT, TIER_WALLS[index], TIER_FOOT, TIER_LIP, EDGE], TIER_DECK, 0.006, 0.05)
    rng = part.rng
    x, y, yaw, _ = on_side(ground, 0, 0.5, 0.03)
    if index == 0:
        with part.at((x, y, low), yaw):
            part.stack(rectangle(0.66, 0.34, 0.09),
                       [(0.02, 0), (0.0, 0.03), (0.0, tall * 0.40), (-0.022, tall * 0.46), (-0.022, tall * 0.56), (0.0, tall * 0.62), (0.0, tall + 0.026),
                        (-0.022, tall + 0.05)],
                       [TIER_FOOT, TIER_BLOCK, TIER_FOOT, TIER_FOOT, TIER_FOOT, TIER_LIP, EDGE], TIER_DECK, 0.007, 0.012)
    for side in (7, 0, 1, 2, 6):  # what can be seen: the front, its cut corners and the flanks
        length = on_side(ground, side, 0.5)[3]
        count = max(2, round(length / 0.36))
        for k in range(count):  # posts in the recess, which carry the lip, every third a pier that clasps it
            share = (k + 0.5) / count
            if side == 0 and abs(share - 0.5) * length < 0.44:
                continue
            pier = k % 3 == 1 and (index or side)  # plates hang along the front of the lowest
            x, y, yaw, _ = on_side(ground, side, share, 0.0 if pier else 0.075)
            with part.at((x, y, low), yaw):
                if pier:
                    part.stack(rectangle(0.11, 0.13, 0.02), [(0.01, 0), (0.0, tall * 0.3), (0.0, tall - 0.004), (-0.014, tall + 0.010)],
                               [TIER_BLOCK, TIER_BLOCK, EDGE], TIER_DECK, 0.004, 0.004)
                else:
                    with part.detail(0.45):
                        part.crate(0.045, 0.07, tall - LIP - 0.02, TIER_BLOCK, TIER_BLOCK)
                        if rng.random() < 0.4:
                            part.glow((0.10, 0.0, (tall - LIP) * 0.72), (0.022, 0.030, 0.014), AMBER)
    # The front lies in the shade, so lamps under the lip, which nobody sees, light the bays of its recess, and every second
    # one round the corner: from afar the steps are floors with people on them, not black slabs.
    for side, stride in ((0, 1), (1, 2), (7, 2)):
        length = on_side(ground, side, 0.5)[3]
        count = max(2, round(length / 0.36))
        for k in range(1, count, stride):
            if side or index == CRESTED or abs(k / count - 0.5) * length > 0.44:
                x, y, yaw, _ = on_side(ground, side, k / count, 0.045)
                part.lamp((x, y, lip - 0.035), RECESS_LAMP, "Lamp", 0.03, (-0.35 * math.sin(yaw), 0.35 * math.cos(yaw), -1))
    with part.detail(0.5):
        for side, share in TIER_WINDOWS[index]:  # a few rooms in the lips, long and gathered
            x, y, yaw, _ = on_side(ground, side, share)
            with part.at((x, y, top - LIP), yaw):
                loggia(part, rng, side == 0)
        for side, share, width, huts, tallest in DISTRICTS[index]:
            x, y, yaw, _ = on_side(ground, side, share, 0.23)
            with part.at((x, y, top), yaw):
                district(part, width, huts, tallest, rng)


def loggia(part, rng, front):
    """A room that stands out of a step's lip, behind glass: two desks with their screens and whoever sits there. -Y is out."""
    wide, deep, tall = 0.46, 0.135, 0.128
    part.block((0, -deep / 2 + 0.010, -0.014), (wide + 0.03, deep + 0.02, 0.018), PLAIN_LIGHT, 0, ROOM_FLOOR)
    part.block((0, -deep / 2 + 0.016, tall - 0.012), (wide + 0.03, deep + 0.008, 0.016), TIER_LIP, 0, TIER_DECK)
    with part.detail(1.6):
        for x in (-wide / 2, wide / 2):
            part.crate_at((x, -deep / 2 + 0.010, 0.004), (0.014, deep, tall - 0.016), PLAIN_LIGHT)
        part.crate_at((0, -0.0035, 0.004), (wide - 0.014, 0.006, tall - 0.016), ROOM_WALL)
        for k in range(5):  # the bars of the glass, and a rail
            part.crate_at(((k - 2) * wide / 4.6, -deep + 0.014, 0.004), (0.007, 0.007, tall - 0.016), STEEL)
        part.crate_at((0, -deep + 0.014, 0.036), (wide - 0.014, 0.005, 0.005), STEEL)
        part.crate_at((0, -0.0070, 0.072), (wide - 0.016, 0.002, 0.012), ROOM_BAND)
        split = rng.uniform(-0.06, 0.06)
        part.crate_at((split, -0.050, 0.004), (0.008, 0.090, tall - 0.016), ROOM_WALL)
        for s in (-1, 1):
            x = (split + s * wide / 2) / 2
            part.crate_at((x, -0.030, 0.004), (0.120, 0.034, 0.026), DARK)
            part.glow((x, -0.012, 0.034), (0.110, 0.006, 0.040), WINDOW)
            figure(part, (x + rng.uniform(-0.04, 0.04), -0.066, 0.004), rng.uniform(2.6, 3.7), rng.choice((ROOM_WALL, ROOM_BAND)))
            part.lamp((x, -0.070, tall - 0.026), 0.060 if front else 0.045, "Lamp", 0.03, (0, 0.1, -1))


def district(part, width, huts, tallest, rng):
    """A few buildings together on a step, one of them a landmark. Between the districts the decks stay bare."""
    x = -width / 2
    for k in range(huts):
        w = width / huts * rng.uniform(0.62, 0.92)
        h = tallest if k == huts // 2 else rng.uniform(0.07, 0.12)
        with part.at((x + w / 2, rng.uniform(-0.015, 0.02), 0)):
            hut(part, w, rng.uniform(0.13, 0.19), h, rng, k == huts // 2)
        x += width / huts


def hut(part, w, d, h, rng, landmark=False):
    """One of the small buildings, its front toward -Y."""
    if landmark:
        part.block((0, 0, 0), (w, d, h * 0.7), trim("Hatches"), 0, TIER_DECK, 0.0)
        part.block((0, 0.01, h * 0.7), (w * 0.6, d * 0.7, h * 0.3), TIER_BLOCK, 0, TIER_DECK)
        part.glow((0, -d / 2 - 0.001, h * 0.5), (w * 0.6, 0.006, 0.014), WINDOW)
        return
    kind = rng.random()
    if kind < 0.2:
        r = min(w, d) * 0.45
        part.drum((0, 0, 0), r, h * 0.7, STEEL, 12)
        part.dome((0, 0, h * 0.7 - 0.004), r - 0.008, STEEL, 2, 12, 0, math.pi / 2, 0.5)
    else:
        part.block((0, 0, 0), (w, d, h), rng.choice((trim("Bolted"), TIER_BLOCK, trim("Vents"))), 0, rng.choice((WORKS_SMALL, TIER_DECK)))
        if rng.random() < 0.6:
            part.block((rng.uniform(-0.2, 0.2) * w, 0, h), (w * 0.5, d * 0.6, h * 0.3), rng.choice((WORKS_SMALL, TIER_BLOCK)))


def spires(part, x, y, z, heights):
    """A cluster of masts on a heavy foot, each a few pieces that get thinner; the tallest stands in its middle."""
    with part.at((x, y, z)):
        w = 0.13 * len(heights)
        part.stack(rectangle(0.26, w, 0.05), [(0.0, 0), (0.0, 0.10), (-0.02, 0.13)], [TIER_BLOCK, EDGE], WORKS_SMALL, 0.007)
        for k, h in enumerate(heights):
            y, x = (k - (len(heights) - 1) / 2) * 0.125, 0.04 * (-1) ** k
            if h == max(heights):  # the tallest is a lattice mast, with what it is there to carry
                lattice(part, x, y, 0.12, h)
                continue
            part.block((x, y, 0.12), (0.10, 0.10, h * 0.22), TIER_BLOCK, taper=0.010)
            part.beam((x, y, 0.12 + h * 0.20), (x, y, 0.12 + h * 0.62), 0.050, 0.050, PLAIN, 0.006)
            part.beam((x, y, 0.12 + h * 0.60), (x, y, 0.12 + h), 0.024, 0.024, STEEL, 0)
            with part.detail(0.4):
                part.block((x, y, 0.12 + h * 0.58), (0.068, 0.068, 0.035), DARK)
                part.glow((x, y, 0.12 + h), (0.020, 0.020, 0.020), AMBER)


def lattice(part, x, y, z, h):
    """A lattice mast in three steps, with yards, two dishes and a ladder of small lights."""
    part.block((x, y, z), (0.13, 0.13, 0.10), TIER_BLOCK, taper=0.012)
    part.truss((x, y, z + 0.08), (x, y, z + h * 0.58), 0.076, PLAIN, 0.17, 0.09)
    part.block((x, y, z + h * 0.57), (0.105, 0.105, 0.022), PLAIN_LIGHT)
    part.truss((x, y, z + h * 0.58), (x, y, z + h * 0.88), 0.044, STEEL, 0.20, 0.12)
    part.beam((x, y, z + h * 0.87), (x, y, z + h * 1.10), 0.014, 0.014, STEEL, 0)
    with part.detail(0.4):
        for at, wide in ((0.40, 0.30), (0.70, 0.22), (0.80, 0.15)):  # yards, one over the other
            part.beam((x - wide / 2, y, z + h * at), (x + wide / 2, y, z + h * at), 0.014, 0.018, PLAIN, 0)
            for s in (-1, 1):
                part.beam((x + s * wide / 2, y, z + h * at - 0.03), (x + s * wide / 2, y, z + h * at + 0.05), 0.007, 0.007, STEEL, 0)
        for side, at in ((-1, 0.30), (1, 0.50)):  # dishes that look down to the front
            with part.at((x + side * 0.055, y - 0.062, z + h * at)):
                part.beam((0, 0.030, 0), (0, -0.006, 0), 0.016, 0.016, DARK, 0)
                part.beam((0, -0.004, 0), (0, -0.016, 0.002), 0.070, 0.070, PLAIN_LIGHT, 0.020)
        for at in (0.58, 1.10):
            part.glow((x, y, z + h * at + (0.024 if at < 1 else 0)), (0.018, 0.018, 0.018), AMBER)


def smooth_way(points, count):
    """A smooth curve through points, as <count> + 1 points evenly spaced by the length of their first three numbers."""
    p = np.array(points, float)
    p = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]])
    fine = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]
        fine.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    fine = np.concatenate([*fine, p[-2][None]])
    run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(fine[:, :3], axis=0), axis=1))])
    even = np.linspace(0, run[-1], count + 1)
    return np.stack([np.interp(even, run, fine[:, i]) for i in range(fine.shape[1])], 1), even


# The tower's ribs on the way up: how far out their front is, how high, and how deep they stand out from the core.
HEAVY_RIB = [(1.62, 1.68, 0.50), (1.34, 2.06, 0.50), (1.10, 2.48, 0.42), (0.92, 2.94, 0.36), (0.80, 3.40, 0.30), (0.76, 3.74, 0.28), (0.81, 3.96, 0.29), (0.90, 4.16, 0.28)]
LIGHT_RIB = [(1.24, 2.06, 0.32), (1.06, 2.44, 0.32), (0.88, 2.90, 0.28), (0.76, 3.36, 0.24), (0.71, 3.62, 0.22)]


def tower(part):
    """The tower: a dark core that steps back twice, a bundle of ribs that sweep down from under the bridge onto the
    terraces, and a gallery round its neck."""
    turn = math.pi / SIDES
    ground = polygon(1.0, SIDES, turn)

    def ring(points, looks, top=None):
        part.stack(ground, [(r - 1.0, z) for r, z in points], looks, top, 0.006, 0.02)

    ring([(1.00, 2.06), (0.98, 2.38), (1.04, 2.42), (1.04, 2.50), (1.018, 2.522)], [trim("TallWindows", "Dark"), TIER_FOOT, TIER_LIP, EDGE], TIER_DECK)
    ring([(0.80, 2.50), (0.76, 2.84), (0.82, 2.88), (0.82, 2.95), (0.80, 2.97)], [trim("Cells", "Dark"), TIER_FOOT, TIER_LIP, EDGE], TIER_DECK)
    ring([(0.60, 2.95), (0.53, 3.42)], [trim("TallWindows", "Dark")])
    ring([(0.53, 3.40), (0.70, 3.52), (0.74, 3.53), (0.74, 3.64), (0.72, 3.66)], [WORKS_SMALL, TIER_FOOT, trim("Windows", "Dark"), EDGE], TIER_DECK)
    ring([(0.52, 3.64), (0.52, 3.90), (0.60, 4.10)], [trim("Vents", "Dark"), DARK])
    for k in range(6):
        a = FRONT + 2 * math.pi * k / 6
        rib(part, a, HEAVY_RIB[1:] if k == 0 else HEAVY_RIB, 0.17 if k == 0 else 0.10, 0.10 if k == 0 else 0.055, TIER_LIP)
    for k in range(6):
        a = FRONT + 2 * math.pi * (k + 0.5) / 6
        if k in (0, 5):  # the ramps climb there
            continue
        rib(part, a, LIGHT_RIB, 0.060, 0.045, PLAIN)
    with part.detail(0.6):  # lit slots between the ribs
        for angle in (-138, -48, -132 + 180, -165, -15):
            for z in (2.62, 2.70, 3.04, 3.12, 3.20):
                r = np.interp(z, (2.50, 2.84, 2.95, 3.42), (0.80, 0.76, 0.60, 0.53)) * math.cos(turn)
                with part.at(polar(r + 0.004, math.radians(angle), z), math.radians(angle) + math.pi / 2):
                    part.glow((0, 0, 0), (0.07, 0.012, 0.030), WINDOW)


def rib(part, angle, shape, foot, head, face):
    """One rib: a blade that stands out from the core, <foot> and <head> its half widths."""
    ahead, across = Vector((math.cos(angle), math.sin(angle), 0)), Vector((-math.sin(angle), math.cos(angle), 0))
    way, run = smooth_way([(r, z, 0.0, deep) for r, z, deep in shape], 18)
    frames = []
    for i, (r, z, _, deep) in enumerate(way):
        before, after = way[max(i - 1, 0)], way[min(i + 1, len(way) - 1)]
        up = (ahead * (after[0] - before[0]) + Vector((0, 0, after[1] - before[1]))).normalized()
        out = across.cross(up)
        out = out if out.dot(ahead) > 0 else -out
        t = run[i] / run[-1]
        frames.append((ahead * r + Vector((0, 0, z)), -across, out, run[i], (foot + (head - foot) * min(t * 1.25, 1) ** 0.8, deep)))
    part.sweep(frames, outline([(-1, -1), (1, -1), (1, -0.10), (0.80, 0.0), (-0.80, 0.0), (-1, -0.10)], [None, ARMOR_SMALL, EDGE, face, EDGE, ARMOR_SMALL], 0.0), face)


def bridge(part):
    """The bridge: a room behind slanted glass under a heavy roof, with the hologram's projector in its middle."""
    r, sides = 0.95, 48
    floor, head = FLOOR, 4.495
    part.stack((r, sides), [(-0.36, 4.06), (-0.20, 4.14), (-0.03, 4.205), (0.03, 4.22), (0.03, 4.262), (0.006, 4.285)],
               [DARK_PLATES, ARMOR_SMALL, PLAIN, trim("Edge", "Light", 0.7), EDGE], None, 0.006)
    part.stack((r, sides), [(0.07, head), (0.13, head + 0.01), (0.14, 4.535), (0.10, 4.565), (-0.12, 4.592), (-0.30, 4.60)],
               [DARK, trim("Edge", "Light", 0.7), EDGE, ARMOR_SMALL, DECK_SMALL], WORKS_SMALL, 0.006)
    back = math.radians(28), math.radians(152)  # the side away from every view is a wall with plain windows
    room(part, r, floor, head, back)
    panes = 24
    for k in range(panes):
        a = 2 * math.pi * k / panes
        # The lit sill under the glass, by itself, so that some rooms are brighter than others.
        part.revolve([(r, 4.285), (r + 0.018, floor)], WINDOW, a, a + 2 * math.pi / panes, 2, 0, closed=False)
        if back[0] <= a + 0.01 < back[1]:
            part.revolve([(r + 0.018, floor), (r + 0.07, head)], WINDOW, a, a + 2 * math.pi / panes, 2, 0, closed=False)
        foot, top = Vector(polar(r + 0.006, a, 4.283)), Vector(polar(r + 0.080, a, head + 0.004))
        part.beam(foot, top, 0.016, 0.026, PLAIN_LIGHT, 0, False, (math.cos(a), math.sin(a), 0))
    part.stack((0.36, 28), [(0.02, 4.595), (0.0, 4.64), (-0.06, 4.66), (-0.10, 4.70), (-0.13, 4.70)], [ARMOR_SMALL, PLAIN_LIGHT, DARK, PLAIN], None, 0.005)
    part.stack((0.23, 24), [(0.0, 4.66), (0.0, 4.685)], [ACCENT], ACCENT, 0.002)
    with part.detail(0.6):
        for k in range(8):  # claws round the projector
            a = 2 * math.pi * (k + 0.5) / 8
            with part.at(polar(0.31, a, 4.63), a):
                part.block((0, 0, 0), (0.10, 0.035, 0.085), PLAIN_LIGHT, taper=0.008)
                part.glow((-0.052, 0, 0.03), (0.004, 0.020, 0.03), ACCENT)
        for k in range(24):  # the crown of masts and boxes along the roof's edge
            a = 2 * math.pi * k / 24
            with part.at(polar(0.93, a, 4.578), a):
                if k % 4 == 1:
                    part.block((0, 0, 0), (0.045, 0.045, 0.05), PLAIN)
                    part.beam((0, 0, 0.045), (0, 0, 0.12 + 0.06 * (k % 3)), 0.014, 0.014, STEEL, 0)
                    part.beam((0, 0, 0.11 + 0.06 * (k % 3)), (0, 0, 0.18 + 0.10 * (k % 3)), 0.007, 0.007, STEEL, 0, False)
                elif k % 2 == 0:
                    part.block((0, 0, 0), (0.05, 0.10, 0.030), DARK if k % 4 else PLAIN)
        for k in range(12):
            a = 2 * math.pi * (k + 0.5) / 12
            with part.at(polar(0.60, a, 4.596), a):
                part.block((0, 0, 0), (0.12, 0.09, 0.035), (WORKS_SMALL, PLAIN, DARK_PLATES)[k % 3])
    # The galaxy above lights the roof and the horns' tips, the sill what is right under it.
    part.lamp((0, 0, 5.55), 26.0, "Accent", 0.7)
    for k in range(10):
        a = 2 * math.pi * k / 10
        part.lamp(polar(1.22, a, 4.33), 0.9, "Window", 0.12, polar(-1, a, -0.9))


def room(part, r, floor, head, back):
    """Inside the bridge: desks along the glass, and the crew at work round a table, over which the game hangs a small galaxy
    (the mark "Table")."""
    full = 2 * math.pi
    part.cap([polar(r + 0.017, full * k / 48, floor) for k in range(48)], (0, 0, 1), PLAIN_LIGHT)
    part.cap([polar(r + 0.07, full * k / 48, head) for k in range(48)], (0, 0, -1), DARK)
    with part.detail(1.0):
        part.revolve([(r - 0.03, floor), (r - 0.03, head)][::-1], trim("Cells", "Dark"), *back, 16, 0, closed=False)
        for k in range(5):  # maps on the wall at the back
            a = back[0] + (back[1] - back[0]) * (k + 0.5) / 5
            with part.at(polar(r - 0.034, a, floor + 0.05), a):
                part.glow((0, 0, 0), (0.008, 0.26, 0.07), WINDOW)
        for k in range(14):  # desks along the glass, their screens toward the room
            a = back[1] + (full - back[1] + back[0]) * (k + 0.5) / 14
            with part.at(polar(r - 0.065, a, floor), a):
                part.crate(0.05, 0.19, 0.026, DARK, DARK)
                part.glow((-0.008, 0, 0.026), (0.026, 0.15, 0.004), WINDOW)
            if k % 2 == 0:
                figure(part, polar(r - 0.145, a, floor), a - math.pi / 2)
        part.drum((0, 0, floor), 0.20, 0.034, DARK_PLATES, 20, chamfer=0)
        part.revolve([(0.182, floor + 0.0345), (0.160, floor + 0.0345)], ACCENT, 0, full, 24, 0, closed=False)
        for k in range(9):
            a = full * k / 9 + 0.2
            figure(part, polar(0.24 + 0.02 * (k % 2), a, floor), a + math.pi / 2)
    for k in range(8):
        part.lamp(polar(0.52, full * k / 8 + 0.2, head - 0.015), 1.1, "Lamp", 0.10)
    part.lamp((0, 0, floor + 0.12), 0.05, "Accent", 0.05)


def entrance(part):
    """The great door at the front, lit from inside, at the head of the way between the ramps."""
    with part.at((0, -STEPS[0][1], 0)):
        part.stack(rectangle(1.04, 0.36, 0.09), [(0.03, 0), (0.0, 0.10), (0.0, 0.385), (0.018, 0.40), (0.018, 0.605), (-0.008, 0.64)],
                   [DARK_PLATES, TIER_BLOCK, EDGE, TIER_LIP, EDGE], TIER_DECK, 0.008)
        y = -0.186
        for k in range(CAMPAIGN):  # the campaign over the door: a dark seat for every mission's lamp, which the game lights
            with part.on_wall(campaign_seat(k) - Vector((0, -STEPS[0][1], 0)), (0, -1, 0)):
                part.stack((CAMPAIGN_LAMP / 2 + 0.012, 24), [(0, -0.004), (0, 0.006), (-0.012, 0.007), (-0.012, 0.0015)], [STEEL, STEEL, DARK], DARK, 0)
        for s in (-1, 1):
            part.block((s * 0.27, y - 0.02, 0), (0.10, 0.12, 0.43), PLAIN_LIGHT, taper=0.012)
            part.block((s * 0.41, y - 0.05, 0), (0.09, 0.12, 0.24), ARMOR_SMALL, taper=0.010)
            with part.detail():
                part.glow((s * 0.27, y - 0.079, 0.13), (0.014, 0.006, 0.20), LAMP)
                lamp_post(part, (s * 0.30, y - 0.36, 0), 0 if s < 0 else math.pi, 0.17, 0.5)
        part.block((0, y + 0.02, 0.31), (0.46, 0.08, 0.10), PLAIN_LIGHT)
        with part.detail(1.0):
            for k in range(6):  # the lit hall behind the door's bars
                part.glow((-0.175 + k * 0.07, y + 0.004, 0.02), (0.052, 0.008, 0.27), LAMP)
            part.glow((0, y - 0.022, 0.345), (0.26, 0.006, 0.022), WINDOW)
            for k in range(5):  # steps up to it
                part.block((0, y - 0.05 - k * 0.026, 0), (0.44, 0.028, 0.035 - k * 0.007), PLAIN)
        part.lamp((0, y - 0.22, 0.24), 1.5, "Lamp", 0.16, (0, -1, -0.8))


CAMPAIGN = 5  # missions so far; the block has room for six
CAMPAIGN_LAMP = 0.13


def campaign_seat(k):
    return Vector(((k - (CAMPAIGN - 1) / 2) * 0.17, -STEPS[0][1] - 0.199, 0.505))


def campaign_marks():
    return [mark(f"Campaign.{k}", campaign_seat(k) + Vector((0, -0.002, 0)), (0, -1, 0)) for k in range(CAMPAIGN)]


def crest(part):
    """The squadron's crest at the foot of the tower, over the door: its emblem on its blue, painted on a great plate."""
    z0, z1, front = STEPS[3][3], 2.40, -STEPS[4][1] - 0.20
    with part.at((0, front, z0)):
        part.stack(rectangle(0.84, 0.44, 0.11), [(0.03, 0), (0.0, 0.05), (0.0, z1 - z0 - 0.03), (-0.03, z1 - z0)], [TIER_FOOT, TIER_LIP, EDGE], TIER_DECK, 0.008, 0.012)
    with part.on_wall((0, front - 0.22, z0 + (z1 - z0) / 2 + 0.01), (0, -1, 0)), part.detail(1.0):
        w, h, cut = 0.29, 0.235, 0.07
        field = [(-w + cut, -h, 0), (w - cut, -h, 0), (w, -h + cut, 0), (w, h, 0), (-w, h, 0), (-w, -h + cut, 0)]
        with part.at((0, 0, 0.0025)):
            part.cap(field, (0, 0, 1), SQUADRON)
        with part.at((0, 0, 0.0045)):
            part.emblem(0, 0.045, 0.50, PAINT)
            part.lettering("SQD-07", 0, -0.135, 0.060, PAINT)
        crest_lamps(part, (-0.17, 0.17), 0.300, 0.55)


def pad(part, number, x, y):
    """A landing pad on the second step's shoulder, a little out over its edge, where shuttles set down."""
    z = STEPS[1][3] + 0.09
    with part.at((x, y, z)):
        part.stack((0.40, 28), [(-0.22, -0.20), (-0.06, -0.10), (0, -0.08), (0, 0.0), (-0.02, 0.012), (-0.045, 0.0)],
                   [DARK_PLATES, DARK, trim("Hazard", "Yellow", 0.9), PLAIN_LIGHT, PLAIN], DECK_SMALL, 0.005)
        with part.detail(0.8):
            for q, w, look in ((0.29, 0.016, PAINT), (0.12, 0.010, YELLOW)):
                part.revolve([(q + w / 2, 0.002), (q - w / 2, 0.002)], look, 0, 2 * math.pi, 28, 0, closed=False)
            for k in range(8):
                a = 2 * math.pi * k / 8
                part.glow(polar(0.365, a, 0.002), (0.018, 0.018, 0.008), LAMP)
                part.lamp(polar(0.34, a, 0.05), 0.04, "Lamp", 0.02)
    return mark(f"Pad.{number}", (x, y, z))


def radar():
    """The dish on the citadel's shoulder. Its own object, since it turns."""
    part = Part("Radar", 77)
    part.drum((0, 0, 0), 0.05, 0.10, DARK, 14)
    part.beam((0, 0, 0.08), (0, 0, 0.20), 0.035, 0.035, STEEL, 0.004)
    part.beam((-0.20, 0, 0.21), (0.20, 0, 0.21), 0.03, 0.05, PLAIN_LIGHT, 0.005)
    for k in range(9):
        x = -0.24 + k * 0.06
        part.beam((x, 0.03 - x * x * 0.8, 0.12), (x, 0.03 - x * x * 0.8, 0.36), 0.010, 0.012, PLAIN, 0)
    for z in (0.12, 0.20, 0.28, 0.36):
        for k in range(8):
            x0, x1 = -0.24 + k * 0.06, -0.18 + k * 0.06
            part.beam((x0, 0.03 - x0 * x0 * 0.8, z), (x1, 0.03 - x1 * x1 * 0.8, z), 0.008, 0.014, PLAIN_LIGHT, 0, False)
    part.beam((0, 0.02, 0.24), (0, -0.16, 0.24), 0.012, 0.012, STEEL, 0)
    part.block((0, -0.17, 0.225), (0.03, 0.03, 0.03), DARK)
    part.home = (-1.78, 0.45, STEPS[3][3])
    return part


# Angle at the foot and at the tip, reach at the foot and at the tip, height of the tip, half width, half depth.
HORNS = [
    (190, 173, 6.7, 1.80, 4.78, 0.44, 0.38), (-29, 7, 6.7, 1.80, 4.78, 0.44, 0.38),
    (128, 138, 6.2, 2.35, 3.3, 0.34, 0.30), (52, 42, 6.2, 2.35, 3.3, 0.34, 0.30),
]


def horns():
    """The four that crown the citadel, and the two ramps that climb the tower from the ring."""
    return [*(horn(k, *shape) for k, shape in enumerate(HORNS)), *(ramp(k, way) for k, way in enumerate(RAMPS))]


def horn(number, a0, a1, r0, r1, top, width, depth):
    """Rises from the rings as a broad blade, turns as it sweeps in toward the tower and ends as a spearhead beside the
    bridge."""
    part = Part(f"Horn.{number}", 30 + number)

    def station(t):
        """The frame at a share of the way up: its place, across, and how wide and deep the blade is."""
        a = math.radians(a0 + (a1 - a0) * t)
        out = Vector((math.cos(a), math.sin(a), 0))
        at = out * (r1 + (r0 - r1) * (1 - t) ** 1.45) + Vector((0, 0, -0.12 + (top + 0.12) * t ** 1.9))
        fade = 1 - t ** 3.4
        return at, Vector((-math.sin(a), math.cos(a), 0)), 0.006 + width * fade, 0.006 + depth * fade

    count = 120
    line, run = [], 0.0
    for i in range(count + 1):
        t = i / count
        at, across, w, d = station(t)
        ahead = (station(min(t + 0.004, 1))[0] - station(max(t - 0.004, 0))[0]).normalized()
        side = (across - ahead * across.dot(ahead)).normalized()
        out = side.cross(ahead)
        out = out if out.z > 0 or (abs(out.z) < 1e-3 and out.dot(at) > 0) else -out
        run += (at - line[-1][0]).length if line else 0.0
        line.append((at, side, out, run, w, d))

    def frames(first, last, stride, grow=0.0):
        picked = list(range(first, last, stride)) + [last]
        return [(line[i][0], -line[i][1], line[i][2], line[i][3], (line[i][4] + grow, line[i][5] + grow)) for i in picked]

    # The core, dark, seen between the plates that armor it.
    tip = 84  # from here on the spearhead, one piece with a ridge
    core = [(-0.86, -0.95), (0.86, -0.95), (0.95, -0.60), (0.95, 0.55), (0.58, 0.93), (-0.58, 0.93), (-0.95, 0.55), (-0.95, -0.60)]
    part.sweep(frames(0, tip, 4), outline(core, [None, DARK_PLATES, WORKS_SMALL, DARK, WORKS_SMALL, DARK, WORKS_SMALL, DARK_PLATES], 0.03))
    plate = [(1.0, -0.72), (1.0, 0.60), (0.90, 0.78), (0.62, 1.0), (0.22, 1.0)]
    looks = [ARMOR_SMALL, EDGE, TIER_LIP, trim("Edge", "Light", 0.6)]
    at = 0
    while at < tip - 1:  # long plates two abreast with a channel between them
        last = at
        while last < tip and line[last][3] - line[at][3] < 1.05 - 0.45 * at / count:
            last += 1
        for flip in (1, -1):
            pts = [(x * flip, y) for x, y in plate]
            pts = pts if flip > 0 else pts[::-1]
            part.sweep(frames(at, max(last - 1, at + 1), 3, 0.010), outline(pts, looks if flip > 0 else looks[::-1], 0.0, False), PLAIN)
        at = last
    spear = [(-1.0, -0.35), (0.0, -0.9), (1.0, -0.35), (0.92, 0.0), (0.05, 1.05), (-0.05, 1.05), (-0.92, 0.0)]
    part.sweep(frames(tip - 1, count, 3, 0.022), outline(spear, [DARK_PLATES, DARK_PLATES, EDGE, LIGHT, EDGE, LIGHT, EDGE], 0.0), DARK)
    with part.detail(0.6):  # the channel between them carries pipes, some with a small light on their clamps
        for x in (-0.09, 0.0, 0.09):
            way = [line[i][0] - line[i][1] * (x * line[i][4] / width) + line[i][2] * (line[i][5] * 0.95 + 0.008) for i in range(0, tip - 2, 4)]
            part.pipe(way, 0.016, STEEL if x else DARK, 6, 0.0)
        for i in range(10, int(count * 0.55), 13):
            p, side, out, _, w, d = line[i]
            part.beam(p + out * (d * 0.95 + 0.012) - side * (w * 0.20), p + out * (d * 0.95 + 0.012) + side * (w * 0.20), 0.05, 0.05, PLAIN, 0, False, out)
            if i % 2 == 0:
                part.glow(p + out * (d * 0.95 + 0.036), (0.022, 0.022, 0.012), AMBER)
    a = math.radians(a0)
    with part.at(polar(r0 + 0.02, a, -0.62), a):  # its foot: a collar bolted to the frame under it
        part.stack(rectangle(0.62, 1.06, 0.12), [(-0.06, 0), (0.0, 0.10), (0.0, 0.50), (-0.05, 0.60)], [DARK_PLATES, ARMOR, PLAIN_LIGHT], WORKS_SMALL, 0.012)
        with part.detail():
            for s in (-1, 1):
                part.block((0.0, s * 0.40, 0.56), (0.30, 0.10, 0.10), PLAIN_LIGHT)
                part.glow((0.20, s * 0.40, 0.605), (0.03, 0.03, 0.02), AMBER)
    return part


# The two roads from the ring up to the bridge: angle, reach and height of their deck, and half its width. They fly just
# over the edge of every step, so nothing ever hides them.
RAMPS = [
    [(-127, 4.86, 0.025, 0.33), (-125, 4.30, 0.09, 0.33), (-122, 3.62, 0.31, 0.32), (-119.5, 3.05, 0.66, 0.30), (-117, 2.55, 1.05, 0.28),
     (-115, 2.05, 1.48, 0.26), (-113.5, 1.62, 2.00, 0.235), (-112, 1.24, 2.64, 0.205), (-111, 0.98, 3.26, 0.18), (-111, 0.87, 3.68, 0.165), (-111, 0.85, 3.98, 0.16)],
    [(-59.8, 4.86, 0.025, 0.33), (-60, 4.30, 0.09, 0.33), (-61, 3.62, 0.31, 0.32), (-62.5, 3.05, 0.66, 0.30), (-64, 2.55, 1.05, 0.28),
     (-65.5, 2.05, 1.48, 0.26), (-67, 1.62, 2.00, 0.235), (-68, 1.24, 2.64, 0.205), (-69, 0.98, 3.26, 0.18), (-69, 0.87, 3.68, 0.165), (-69, 0.85, 3.98, 0.16)],
]


def ramp(number, points):
    """A road between two bright kerbs, a line of lamps down its middle, from the ring to a gatehouse under the bridge."""
    part = Part(f"Ramp.{number}", 60 + number)
    turned = [(*polar(r, math.radians(a), z), w) for a, r, z, w in points]
    count = 60
    way, run = smooth_way(turned, count)
    line = []
    for i in range(count + 1):
        at = Vector(way[i][:3])
        ahead = (Vector(way[min(i + 1, count)][:3]) - Vector(way[max(i - 1, 0)][:3])).normalized()
        side = ahead.cross(Vector((at.x, at.y, 0)).normalized() + Vector((0, 0, 1.0))).normalized()
        line.append((at, side, side.cross(ahead), run[i], (way[i][3], 1.0)))
    half = [(0.80, -0.36), (0.90, -0.14), (0.90, -0.055), (1.0, -0.045), (1.0, 0.030), (0.93, 0.055), (0.78, 0.055), (0.75, 0.0)]
    looks = [WORKS_SMALL, DARK, DARK, TIER_LIP, EDGE, KERB, KERB]
    section = [*half, *((-x, y) for x, y in half[::-1])]
    part.sweep(line, outline(section, [*looks, RAMP_DECK, *looks[::-1], None], 0.0))
    with part.detail(0.6):
        for i in range(3, count - 2, 3):  # brackets that carry the deck
            p, side, out, _, (w, _) = line[i]
            for s in (-1, 1):
                foot = p + side * (s * w * 0.90)
                part.beam(foot - out * 0.30, foot - out * 0.06, 0.05, 0.05, TIER_BLOCK, 0, False, side)
        at = 0.5
        step = 0
        while at < run[-1] - 0.35:  # the lamps
            a, b = (Vector([np.interp(at + shift, run, way[:, k]) for k in range(3)]) for shift in (0.0, 0.15))
            i = int(np.searchsorted(run, at))
            out = line[i][2]
            part.beam(a + out * 0.006, b + out * 0.006, 0.030, 0.010, ACCENT, 0, True, out)
            if step % 2 == 0:
                part.lamp(a + out * 0.12, 0.20, "Accent", 0.05, -out)
            at += 0.29
            step += 1
    a, r, z, w = points[-1]
    a = math.radians(a)
    with part.at(polar(r - 0.12, a, z - 0.16), a + math.pi / 2):  # the gatehouse it runs into
        part.stack(rectangle(2 * w + 0.10, 0.30, 0.04), [(0, 0), (0, 0.38)], [TIER_LIP], TIER_DECK, 0.007)
        part.glow((0, -0.152, 0.215), (2 * w - 0.12, 0.006, 0.018), WINDOW)
    return part
