"""The wheel: the outer ring, the ring round the citadel, the roads between them and the platforms the places stand on.

The parts share their sizes, so a platform fits any ring or road: a road is 0.62 wide, its deck at height 0, and every
kerb leaves a gap where a road comes in (layout.openings).
"""

import math

from mathutils import Vector

import galleries

from kit import (ACCENT, AMBER, ARMOR, ARMOR_SMALL, DARK, DARK_PLATES, DECK, DECK_SMALL, EDGE, LAMP, LIGHT, PAINT, PLAIN, PLAIN_LIGHT, RIBBED,
                 SQUADRON, STEEL, WINDOW, WORKS, WORKS_SMALL, YELLOW, YELLOW_HAZARD, Look, Part, crest_lamps, mark, outline, rectangle, trim)
from sails import WINGS, sails
from layout import (CITADEL_RING, CITADEL_RING_HALF, COMMAND, DECK_HEIGHT, DOCKS, FLOOR_HEIGHT, RIM, RING_INNER, RING_SECTORS, arcs_between,
                    openings, road_pieces, under_platforms)

WORN = Look("Deck", "Deck", 0.6, 0.2, 0.42)
BAYS = 4  # of a sector of the outer ring, between its ribs
ROAD_HALF = 0.31
TRACK = 9.375  # the middle of the tram's channel in the ring's deck
TRACK_HEIGHT = -0.02


def build_wheel():
    parts = [ring_sector(i) for i in range(RING_SECTORS)]
    parts += [citadel_ring(), roads(), sails()]
    parts += [platform(name) for name in DOCKS if name != "Command"]
    return parts


def docks():
    made = []
    for name, (x, y, r) in DOCKS.items():
        made.append(mark("Dock." + name, (x, y, 0)))
        # And a point of the circle the crew walks there, clear of what stands on the platform.
        walk = (CITADEL_RING + 0.19, 0.0) if name == "Command" else (r - RIM - 0.10, FLOOR_HEIGHT if not name.startswith("Free") else DECK_HEIGHT)
        made.append(mark("Walk." + name, (x + walk[0], y, walk[1])))
    # What the traffic follows: both ends of every road, at the height of the floor there, and the middle of the track.
    for k, ends in enumerate(road_pieces()):
        for end, point in zip("AB", ends):
            made.append(mark(f"Road.{k:02d}.{end}", (*point, floor_at(point))))
    made.append(mark("Track", (TRACK, 0, TRACK_HEIGHT)))
    for k, road in enumerate(openings((0, 0), RING_INNER)):  # where the tram stops: at every road's end
        made.append(mark(f"Stop.{k}", polar(TRACK, road, TRACK_HEIGHT)))
    return made


def floor_at(point):
    """The height a road's end meets: a platform's floor, or a ring's deck."""
    for name, (x, y, r) in DOCKS.items():
        if name != "Command" and abs(math.dist(point, (x, y)) - r) < 0.06:
            return DECK_HEIGHT if name.startswith("Free") else FLOOR_HEIGHT
    return 0.0



def polar(r, a, z=0.0):
    return (r * math.cos(a), r * math.sin(a), z)


# ---------------------------------------------------------------------------------- the outer ring

# The ring's body across, from under its keel outward and over the deck. The walls between the ribs are left open: the
# bays fill them.
RING_BODY = [
    ((9.12, -0.80), None), ((9.70, -0.80), DARK_PLATES), ((9.95, -0.53), DARK), ((9.82, -0.50), None), ((9.82, -0.32), DARK),
    ((10.0, -0.29), None), ((10.0, -0.06), EDGE), ((9.93, 0.0), DECK), ((9.49, 0.0), DARK), ((9.48, -0.035), WORKS_SMALL),
    ((9.27, -0.035), DARK), ((9.26, 0.0), DECK), ((8.82, 0.0), EDGE), ((8.75, -0.06), None), ((8.75, -0.29), DARK),
    ((8.93, -0.32), None), ((8.93, -0.50), DARK), ((8.80, -0.53), DARK_PLATES),
]
RECESS_OUTER, RECESS_INNER = 9.82, 8.93  # how deep the shadow line under the walls goes in
# The kerbs and the ribs carry a bevel along their outer edge, which catches the star and draws the ring's outline.
KERB_OUTER = [(9.80, -0.01), (9.985, -0.01), (9.985, 0.080), (9.953, 0.112), (9.84, 0.112)]
KERB_INNER = [(8.765, -0.01), (8.94, -0.01), (8.91, 0.100), (8.797, 0.100), (8.765, 0.068)]
RIB_OUTER = [(9.70, -0.86), (9.80, -0.86), (10.035, -0.56), (10.06, -0.30), (10.06, 0.06), (9.97, 0.15), (9.79, 0.15), (9.77, 0.0)]
RIB_INNER = [(8.99, 0.0), (8.97, 0.13), (8.78, 0.13), (8.69, 0.04), (8.69, -0.30), (8.76, -0.56), (9.02, -0.86), (9.12, -0.86)]
CREST_BAY = (9, 2)  # the sector and bay of the ring that bears the squadron's name, at the front


def ring_sector(index):
    step = 2 * math.pi / RING_SECTORS
    a0, a1 = index * step, (index + 1) * step
    part = Part(f"Ring.{index:02d}", 100 + index)
    rng = part.rng
    corners = [c for c, _ in RING_BODY]
    part.weight = 0.9
    looks = [look for _, look in RING_BODY]
    cut = [None if i in (2, 4) else look for i, look in enumerate(looks)]  # where rooms go into the wall and the recess under it
    for k in range(BAYS):
        part.revolve(corners, cut if (index, k) in galleries.OPEN else looks, a0 + k * step / BAYS, a0 + (k + 1) * step / BAYS, 4, 0.012)
    outer_gaps, inner_gaps = openings((0, 0), 10.0), openings((0, 0), 8.75)
    half = (ROAD_HALF + 0.05) / 9.3
    face = trim("Edge", "Light", 0.7)
    for gaps, kerb, looks in ((outer_gaps, KERB_OUTER, [None, face, EDGE, PLAIN_LIGHT, PLAIN]), (inner_gaps, KERB_INNER, [None, PLAIN, PLAIN_LIGHT, EDGE, face])):
        for b0, b1 in arcs_between(gaps, half, a0, a1):
            part.revolve(kerb, looks, b0, b1, max(2, round((b1 - b0) * 32)), 0.0, ends=PLAIN)
    for r in (9.305, 9.425):  # the tram's rails
        part.revolve([(r, -0.035), (r + 0.016, -0.035), (r + 0.016, -0.014), (r, -0.014)], [None, STEEL, STEEL, STEEL], a0, a1, 16, 0.002)

    bay = step / BAYS
    rib = 0.058 / 10.0
    for k in range(BAYS):  # ribs that clasp the ring; a sector owns the one at its start
        a = a0 + k * bay
        big = k == 0
        w = rib * (1.7 if big else 1.0)
        lift = 0.035 if big else 0.0
        stands = False
        for profile, gaps, sign, bevel in ((RIB_INNER, inner_gaps, -1, 2), (RIB_OUTER, outer_gaps, 1, 4)):
            stands = all(abs((a - g + math.pi) % (2 * math.pi) - math.pi) >= half + 2 * w for g in gaps)
            if not stands:
                continue
            grown = [(r + sign * (lift if z < 0.1 else 0), z) for r, z in profile]
            looks = [PLAIN_LIGHT if big else PLAIN] * len(grown)
            looks[bevel] = EDGE
            part.revolve(grown, looks, a - w, a + w, 1, 0.006, ends=PLAIN)
        if k % 2 == 0 and stands:  # a light on the outer one
            with part.at(polar(9.885, a, 0.115 if not big else 0.15), a):
                part.glow((0, 0, 0), (0.026, 0.026, 0.02), AMBER)

    for k in range(BAYS):
        b0, b1 = a0 + k * bay + rib, a0 + (k + 1) * bay - rib
        middle = (b0 + b1) / 2
        if (index, k) in galleries.ROOMS:
            galleries.room(part, (index, k), b0, b1, rng)
        if (index, k) not in galleries.OPEN:
            wall_bay(part, b0, b1, middle, 1, rng, index, k)
        wall_bay(part, b0, b1, middle, -1, rng, index, k)
        with part.detail(0.5):
            underside(part, b0, b1, rng, index, k)
    with part.detail(0.6):
        deck_furniture(part, a0, a1, outer_gaps, inner_gaps, rng, index)
    return part


def wall_bay(part, b0, b1, middle, side, rng, index, k):
    """One bay of the ring's wall, outside (side 1) or inside (-1): armor, vents, hatches or a band of windows."""
    steps = 4
    face = 10.0 if side > 0 else 8.75
    back = RECESS_OUTER if side > 0 else RECESS_INNER

    def strip(points, look):
        pts = points if side > 0 else points[::-1]
        part.revolve(pts, look, b0, b1, steps, 0.006, closed=False)

    strip([(back, -0.50), (back, -0.32)], trim("Cells", "Dark", 0.6))
    if side > 0 and (index, k) == CREST_BAY:
        crest(part, middle, face)
        return
    windows = (index * BAYS + k) % (4 if side > 0 else 5) == 1
    kind = "Windows" if windows else rng.choice(("Hatches", "Edge", "Edge", "Vents", "Bolted", "Hatches"))
    if windows:  # few, and gathered: a sunk band between two lips
        inner = face - side * 0.022
        strip([(face, -0.29), (face, -0.245)], trim("Bolted"))
        strip([(inner, -0.245), (inner, -0.105)], trim("Windows", "Dark"))
        strip([(face, -0.105), (face, -0.06)], trim("Bolted"))
        strip([(inner, -0.105), (face, -0.105)], DARK)
        strip([(face, -0.245), (inner, -0.245)], DARK)
        part.lamp(polar(face + side * 0.10, middle, -0.17), 0.35, "Window", 0.25, polar(side, middle))
        return
    strip([(face, -0.29), (face, -0.06)], trim(kind, "Armor"))
    out, sign_at = face + side * 0.0022, b0 + 0.016
    if rng.random() < 0.6:  # an armor plate bolted over a part of it
        w = (b1 - b0) * rng.uniform(0.25, 0.42)
        a = rng.uniform(b0 + 0.004, b1 - w - 0.004)
        r0, r1 = (face - 0.01, face + 0.028) if side > 0 else (face - 0.028, face + 0.01)
        if a < sign_at + 0.012:
            out, sign_at = r1 + side * 0.0022, a + w / 2
        part.revolve([(r0, -0.265), (r1, -0.265), (r1, -0.085), (r0, -0.085)], trim("Edge", "Light" if rng.random() < 0.3 else "Armor", 0.7),
                     a, a + w, 2, 0.008, ends=PLAIN)
    if side > 0 and math.sin(middle) < 0.2:  # the bay's number, where the player can see it
        with part.detail(1.0), part.on_wall(polar(out, sign_at, -0.175), polar(1, sign_at)):
            part.lettering(f"{index * BAYS + k + 1:02d}", 0, 0, 0.075, PAINT)
    with part.detail(0.5):
        for j in range(rng.choice((1, 2, 3))):  # boxes and pipes in the recess under it, no two as tall or as deep
            a = rng.uniform(b0 + 0.01, b1 - 0.02)
            with part.on_wall(polar(back, a, -0.41), polar(side, a)):
                rank = j * 2 + (index * BAYS + k) % 2
                part.block((0, -0.06, 0), (rng.uniform(0.06, 0.20), 0.07 + (rank + rng.uniform(0, 0.9)) * 0.010, 0.05 + (rank + rng.uniform(0, 0.9)) * 0.0085),
                           rng.choice((WORKS_SMALL, PLAIN, DARK_PLATES)))
        r = back + side * 0.045
        z = rng.choice((-0.47, -0.45, -0.36))
        part.pipe([polar(r, b0 + (b1 - b0) * t / 4, z) for t in range(5)], 0.014, STEEL, 6)


def crest(part, middle, face):
    """The squadron's name on the ring: its emblem and code on a plate in its blue."""
    with part.on_wall(polar(face, middle, -0.175), polar(1, middle)):
        part.stack(rectangle(1.20, 0.222, 0.05), [(0, -0.03), (0, 0.022), (-0.010, 0.032)], [PLAIN, EDGE], PLAIN_LIGHT, 0.0, 0.0)
        with part.detail(1.5), part.at((0, 0, 0.0345)):
            part.cap([(x, y, 0) for x, y in rectangle(1.15, 0.178, 0.04)], (0, 0, 1), SQUADRON)
            with part.at((0, 0, 0.002)):
                part.emblem(-0.31, 0, 0.43, PAINT)
                part.lettering("SQD-07", 0.22, 0, 0.098, PAINT)
        crest_lamps(part, (-0.31, 0.22), 0.118, 0.50)


def underside(part, b0, b1, rng, index, k):
    """What hangs under the ring: its keel's machinery, cooling fins and masts."""
    middle = (b0 + b1) / 2
    front = math.sin(middle) < 0.35  # hidden behind the ring otherwise
    if not front or (index, k) in WINGS:
        return
    for j in range(3):  # no two neighbors as tall, nor their fronts as far out
        a, wide = b0 + (b1 - b0) * (j + rng.uniform(0.2, 0.8)) / 3, 0.20 + 0.08 * j + rng.uniform(0, 0.05)
        r = 9.71 - wide / 2 - j * 0.07 - rng.uniform(0, 0.05)
        drop = rng.uniform(0.10, 0.34)
        with part.at(polar(r, a, -0.80 - drop - part.hair()), a + j * 0.004):
            part.block((0, 0, 0), (wide, rng.uniform(0.18, 0.55), drop + 0.03), rng.choice((WORKS, WORKS_SMALL, DARK_PLATES)), taper=-0.012 * (j + 1))
    for _ in range(rng.choice((0, 1, 1))):
        a = rng.uniform(b0, b1)
        mast(part, polar(rng.uniform(9.3, 9.6), a, -0.80), rng.uniform(0.7, 1.7), rng)
    # One heavy keel, where the picture shows all of it, and shallow ones under the front, whose feet it would cut off.
    keel = {(10, 0): ((1.15, -0.763, 0.317), (0.84, -1.06, 0.34), (0.54, -1.38, 0.34), (0.28, -1.70, 0.40)),
            (8, 3): ((1.00, -0.763, 0.237), (0.66, -0.98, 0.27)), (9, 1): ((1.00, -0.763, 0.237), (0.66, -0.98, 0.27))}.get((index, k), ())
    for size, top, drop in keel:
        with part.at(polar(9.4, middle, top - drop), middle):
            part.block((0, 0, 0), (min(size, 0.7), size, drop), WORKS, taper=-0.05, cut=0.06)
    if keel:
        mast(part, polar(9.4, middle, keel[-1][1] - keel[-1][2] + 0.05), 0.9 if len(keel) > 2 else 0.4, rng)


def mast(part, top, length, rng):
    """A mast hanging down, with its crossbars and a light at its foot."""
    x, y, z = top
    for a, b, w in ((0.0, 0.40, 0.060), (0.38, 0.74, 0.036), (0.72, 1.0, 0.020)):  # thinner step by step
        part.beam((x, y, z - length * a), (x, y, z - length * b), w, w, STEEL, 0)
    part.block((x, y, z - 0.08), (0.11, 0.11, 0.09), DARK)
    at = 0.42
    while at < 0.9:
        w = rng.uniform(0.05, 0.13)
        a = rng.uniform(0, math.pi)
        c, s = math.cos(a) * w, math.sin(a) * w
        h = z - length * at
        if rng.random() < 0.5:
            part.beam((x - c, y - s, h), (x + c, y + s, h), 0.020, 0.020, STEEL, 0)
        else:
            part.drum((x, y, h), w * 0.8, 0.022, STEEL, 10, chamfer=0)
        at += rng.uniform(0.12, 0.3)
    part.glow((x, y, z - length - 0.02), (0.022, 0.022, 0.022), AMBER)


def deck_furniture(part, a0, a1, outer_gaps, inner_gaps, rng, index):
    """What stands on the ring's deck, all of it small: lane marks, lamp posts, cargo, huts and hatches."""
    count = 24
    for r in (9.13, 9.625):  # dashes down the middle of each lane
        for k in range(count):
            a = a0 + (k + 0.25) * (a1 - a0) / count
            part.revolve([(r - 0.006, 0.0025), (r + 0.006, 0.0025)][::-1], PAINT, a, a + (a1 - a0) / count * 0.45, 1, 0.0, closed=False)
    part.tint = -0.75
    for r in (9.161, 9.205, 9.543, 9.587):  # what the carts have worn into their lanes
        part.revolve([(r - 0.011, 0.0012), (r + 0.011, 0.0012)][::-1], WORN, a0, a1, 16, 0.0, closed=False)
    part.tint = None
    for r in (9.235, 9.505):  # and a line along the tram's bed
        part.revolve([(r - 0.007, 0.0025), (r + 0.007, 0.0025)][::-1], YELLOW, a0, a1, 16, 0.0, closed=False)

    def clear(a, r):
        gaps = inner_gaps if r < 9.4 else outer_gaps
        return all(abs((a - g + math.pi) % (2 * math.pi) - math.pi) > 0.055 for g in gaps)

    for k in range(4):
        a = a0 + (k + 0.5) * (a1 - a0) / 4
        inside = k % 2 == 0
        r = 8.865 if inside else 9.89
        if clear(a, r):
            lamp_post(part, polar(r, a, 0.10), a + (0 if inside else math.pi), 0.24, 0.40)
    for g in inner_gaps + outer_gaps:  # a gate post at each side of a road, with the stop line between them
        if not a0 <= g < a1:
            continue
        r = 8.87 if g in inner_gaps else 9.89
        for s in (-1, 1):
            with part.at(polar(r, g + s * 0.041, -0.01), g):
                part.block((0, 0, 0), (0.17, 0.05, 0.19), PLAIN_LIGHT, taper=0.008)
                part.glow((0, 0, 0.19), (0.05, 0.02, 0.012), LAMP)
        with part.at(polar(r + (0.13 if r < 9.4 else -0.13), g, 0.0025), g):
            part.cap([(-0.02, -0.27, 0), (0.02, -0.27, 0), (0.02, 0.27, 0), (-0.02, 0.27, 0)], (0, 0, 1), YELLOW_HAZARD, (0, 1, 0))
        part.lamp(polar(r, g, 0.42), 0.8, "Lamp", 0.08)
    taken = []
    if a0 <= galleries.SHELTER[0] % (2 * math.pi) < a1:
        galleries.cart_shelter(part, *galleries.SHELTER)
        taken.append((9.03, galleries.SHELTER[0] % (2 * math.pi)))
    for g in inner_gaps:
        if a0 <= g < a1:
            stop(part, g)
            taken.append((9.03, g + STOP_BESIDE))
    for _ in range(3):  # cargo and huts along the kerbs
        a = rng.uniform(a0 + 0.03, a1 - 0.03)
        r = rng.choice((9.03, 9.72))
        if not clear(a, r) or any(r == other and abs(a - there) < (0.060 if r < 9.4 else 0.035) for other, there in taken):
            continue
        taken.append((r, a))
        with part.at(polar(r, a, 0.0), a + math.pi / 2):
            if rng.random() < 0.4:
                part.block((0, 0, 0), (0.24, 0.10, 0.10), ARMOR_SMALL, taper=0.004)
                part.block((0.05, 0, 0.10), (0.08, 0.06, 0.03), WORKS_SMALL)
                part.glow((-0.06, 0.052 if r < 9.4 else -0.052, 0.045), (0.05, 0.004, 0.022), WINDOW)
            else:
                cargo(part, rng, rng.choice((2, 3, 4)))
    for k in range(5):  # hatches in the deck, no two of a height, for some overlap
        a = rng.uniform(a0, a1)
        with part.at(polar(rng.choice((9.06, 9.70)) + k * 0.004, a, -k * 0.0012), a):
            part.block((0, 0, 0), (0.09, rng.uniform(0.09, 0.18), 0.008), rng.choice((DARK_PLATES, PLAIN)))


STOP_BESIDE = 0.092  # how far round the ring from its road a tram stop stands, in radians


def stop(part, road):
    """The tram's stop where a road comes in: a low shelter on the inner side of the lane, open toward the track."""
    with part.at(polar(8.99, road + STOP_BESIDE, 0.0), road + STOP_BESIDE - math.pi / 2):
        part.block((0, 0.012, 0), (0.72, 0.13, 0.012), PLAIN_LIGHT)
        part.block((0, -0.045, 0.012), (0.70, 0.012, 0.13), trim("Fins", "Dark"))
        part.block((0, 0.010, 0.142), (0.74, 0.150, 0.018), PLAIN_LIGHT)
        for x in (-0.34, 0.0, 0.34):
            part.block((x, 0.055, 0.012), (0.014, 0.014, 0.130), STEEL)
        part.block((0.0, -0.022, 0.012), (0.56, 0.030, 0.022), YELLOW)
        part.glow((0, 0.045, 0.134), (0.60, 0.018, 0.008), LAMP)
        part.lamp((0, 0.05, 0.12), 0.16, "Lamp", 0.06, (0, 0.5, -1))


def lamp_post(part, foot, yaw, height=0.22, power=0.4, look=LAMP):
    """A post whose lamp hangs far out to its front (X), over the deck and clear of the kerb it stands on."""
    with part.at(foot, yaw):
        part.beam((0, 0, 0), (0, 0, height), 0.012, 0.012, STEEL, 0, False)
        part.beam((-0.005, 0, height - 0.004), (0.20, 0, height + 0.016), 0.010, 0.010, STEEL, 0, False)
        part.block((0.19, 0, height + 0.006), (0.055, 0.022, 0.010), DARK)
        part.glow((0.19, 0, height - 0.002), (0.044, 0.016, 0.009), look)
        part.lamp((0.20, 0, height - 0.012), power, "Lamp", 0.04, (0.1, 0, -1))


def cargo(part, rng, count, size=(0.115, 0.055, 0.05)):
    """A few containers, stacked."""
    looks = (RIBBED, RIBBED, RIBBED, YELLOW, DARK_PLATES, ARMOR_SMALL)
    for k in range(count):
        across, level = (k % 2) * (size[1] + 0.008), k // 2 * (size[2] + 0.002)
        part.block((rng.uniform(-0.006, 0.006), across - size[1] / 2, level), size, rng.choice(looks))


# ---------------------------------------------------------------------------------- the ring round the citadel


def citadel_ring():
    """Command's platform, though it goes round the citadel instead of under it: pointing at it means Command."""
    part = Part("Platform.Command", 200)
    for index in range(6):
        citadel_sector(part, index)
    return part


def citadel_sector(part, index):
    step = 2 * math.pi / 6
    a0, a1 = index * step, (index + 1) * step
    rng = part.rng
    m, h = CITADEL_RING, CITADEL_RING_HALF
    body = [((m - 0.16, -0.50), DARK_PLATES), ((m + 0.16, -0.50), WORKS), ((m + h - 0.05, -0.33), None), ((m + h - 0.05, -0.18), None),
            ((m + h, -0.17), trim("Edge")), ((m + h, -0.03), ARMOR), ((m + h - 0.03, 0.0), DECK_SMALL), ((m - h + 0.03, 0.0), ARMOR),
            ((m - h, -0.03), trim("Edge")), ((m - h, -0.17), None), ((m - h + 0.05, -0.18), None), ((m - h + 0.05, -0.33), WORKS)]
    # Where the ring runs through a platform, that platform's floor covers its deck; what stands on it would poke through.
    covered = under_platforms(m, -0.10)

    def hidden(a):
        return any(abs((a - middle + math.pi) % (2 * math.pi) - math.pi) < half for middle, half in covered)

    with part.at((*COMMAND, 0.0)):
        part.revolve([c for c, _ in body], [look for _, look in body], a0, a1, 24, 0.010)
        inner, outer = openings(COMMAND, m - h), openings(COMMAND, m + h)
        for gaps, r0, r1 in ((outer, m + h - 0.085, m + h - 0.01), (inner, m - h + 0.01, m - h + 0.085)):
            arcs = arcs_between(gaps, (ROAD_HALF + 0.03) / m, a0, a1)
            for middle, half in under_platforms((r0 + r1) / 2, 0.0):
                arcs = [left for arc in arcs for left in arcs_between([middle], half, *arc)]
            for b0, b1 in arcs:
                part.revolve([(r0, -0.01), (r1, -0.01), (r1 - 0.012, 0.07), (r0 + 0.012, 0.07)], [None, PLAIN, PLAIN_LIGHT, PLAIN], b0, b1,
                             max(2, round((b1 - b0) * 22)), 0.008, ends=PLAIN)
        bays = 6
        for k in range(bays):
            b0, b1 = a0 + k * step / bays, a0 + (k + 1) * step / bays
            for r, side in ((m + h - 0.05, 1), (m - h + 0.05, -1)):
                pts = [(r, -0.33), (r, -0.18)]
                lit = side > 0 and (index + k) % 4 == 1
                part.revolve(pts if side > 0 else pts[::-1], trim("Windows" if lit else rng.choice(("Cells", "Pipes", "Cells")), "Dark"), b0, b1, 4, 0, closed=False)
            for side in (1, -1):
                w = 0.035 / m
                r = m + side * h
                out = [(r - 0.10, -0.40), (r - 0.02, -0.36), (r + 0.035, -0.17), (r + 0.035, 0.0), (r - 0.01, 0.09), (r - 0.10, 0.09)]
                if side < 0:
                    out = [(2 * r - x, z) for x, z in out][::-1]
                if not hidden(b0) and all(abs((b0 - g + math.pi) % (2 * math.pi) - math.pi) > 0.1 for g in inner + outer):
                    part.revolve(out, PLAIN, b0 - w, b0 + w, 1, 0.007, ends=PLAIN)
        with part.detail(0.5):
            for _ in range(5):
                a, drop = rng.uniform(a0, a1), rng.uniform(0.08, 0.24)
                if hidden(a):
                    continue
                with part.at(polar(m + part.hair(), a, -0.50 - drop - part.hair()), a):
                    part.block((0, 0, 0), (rng.uniform(0.15, 0.3), rng.uniform(0.15, 0.4), drop + 0.03), WORKS_SMALL, taper=-0.03)
            for k in range(2):
                a = a0 + (k + 0.5) * step / 2
                if not hidden(a) and all(abs((a - g + math.pi) % (2 * math.pi) - math.pi) > 0.12 for g in inner + outer):
                    lamp_post(part, polar(m + h - 0.05, a, 0.07), a + math.pi, 0.16, 0.4)
            for r in (m - 0.004,):
                for k in range(30):
                    a = a0 + (k + 0.25) * step / 30
                    part.revolve([(r + 0.008, 0.0025), (r - 0.002, 0.0025)], PAINT, a, a + step / 66, 1, 0, closed=False)


# ---------------------------------------------------------------------------------- the roads


def roads():
    part = Part("Roads", 300)
    for start, end in road_pieces():
        road(part, start, end)
    return part


def road(part, start, end):
    """A road on a girder, its deck at height 0, running along X in its own space."""
    rng = part.rng
    length = math.dist(start, end)
    yaw = math.atan2(end[1] - start[1], end[0] - start[0])
    h = ROAD_HALF
    with part.at((*start, 0.0), yaw):
        frames = [((-0.05, 0, 0), (0, -1, 0), (0, 0, 1), 0.0), ((length + 0.05, 0, 0), (0, -1, 0), (0, 0, 1), length + 0.1)]
        # Seen along the road: the deck between its kerbs, the side of the box under it, and the keel.
        corners = [(-0.14, -0.40), (0.14, -0.40), (h - 0.06, -0.20), (h - 0.06, -0.165), (h, -0.15), (h, 0.03), (h - 0.012, 0.055), (h - 0.05, 0.055),
                   (h - 0.058, -0.003), (-h + 0.058, -0.003), (-h + 0.05, 0.055), (-h + 0.012, 0.055), (-h, 0.03), (-h, -0.15), (-h + 0.06, -0.165),
                   (-h + 0.06, -0.20)]
        side = trim(rng.choice(("Edge", "Hatches", "Bolted")))
        looks = [None, WORKS_SMALL, DARK, DARK, side, EDGE, PLAIN_LIGHT, PLAIN, DECK_SMALL, PLAIN, PLAIN_LIGHT, EDGE, side, DARK, DARK, WORKS_SMALL]
        part.sweep(frames, outline(corners, looks, 0.005), False)
        count = max(1, round(length / 0.42))
        for k in range(count + 1):  # frames across it
            x = min(max(k * length / count, 0.03), length - 0.03)
            wide = 0.030 if k % 3 else 0.045
            hoop = [(-h - 0.026, -0.17), (-h - 0.026, 0.045), (-h + 0.02, 0.075), (-h + 0.056, 0.075), (-h + 0.056, -0.17)]
            for flip in (1, -1):
                pts = [(p * flip, z) for p, z in hoop]
                pts = pts if flip < 0 else pts[::-1]
                part.sweep([((x - wide / 2, 0, 0), (0, -1, 0), (0, 0, 1), 0), ((x + wide / 2, 0, 0), (0, -1, 0), (0, 0, 1), wide)],
                           outline(pts, PLAIN_LIGHT if k % 3 == 0 else PLAIN, 0.005), PLAIN)
        with part.detail(0.45):
            for s in (-1, 1):  # pipes and cables along its sides
                z = -0.125 - part.hair()
                part.pipe([(0, s * (h + 0.010), z), (length, s * (h + 0.010), z)], 0.012, STEEL if s < 0 else DARK, 6)
                part.pipe([(0, s * (h - 0.068), z - 0.112), (length, s * (h - 0.068), z - 0.112)], 0.016, DARK, 6)
            lower = -0.62
            if length > 1.0:  # the girder under a longer road
                steps = max(2, round(length / 0.42))
                part.beam((0.1, 0, lower), (length - 0.1, 0, lower), 0.05, 0.05, STEEL, 0, False)
                for k in range(steps):
                    x0, x1 = 0.1 + (length - 0.2) * k / steps, 0.1 + (length - 0.2) * (k + 1) / steps
                    for s in (-0.12, 0.12):
                        part.beam((x0, s, -0.40), ((x0 + x1) / 2, 0, lower), 0.022, 0.022, STEEL, 0, False)
                        part.beam(((x0 + x1) / 2, 0, lower), (x1, s, -0.40), 0.022, 0.022, STEEL, 0, False)
            boxes = int(length / 0.9)
            for k in range(boxes):  # each in a stretch of its own, so that no two run into each other
                x, drop = (k + rng.uniform(0.3, 0.7)) * length / boxes, rng.uniform(0.06, 0.16)
                part.block((x, 0, -0.40 - drop - part.hair()), (rng.uniform(0.14, 0.3), rng.uniform(0.29, 0.33), drop + 0.02), WORKS_SMALL, taper=-0.02)
            for k in range(int(length / 0.14)):  # the line down its middle
                x = (k + 0.3) * 0.14
                part.cap([(x, -0.007, 0.0012), (x + 0.07, -0.007, 0.0012), (x + 0.07, 0.007, 0.0012), (x, 0.007, 0.0012)], (0, 0, 1), PAINT)
            part.tint = -0.75
            for y in (-0.152, -0.108, 0.108, 0.152):  # what years of carts have worn into both lanes
                part.cap([(0, y - 0.011, -0.0022), (length, y - 0.011, -0.0022), (length, y + 0.011, -0.0022), (0, y + 0.011, -0.0022)], (0, 0, 1), WORN)
            part.tint = None
            if length > 1.2:
                for k in range(max(1, round(length / 1.7))):
                    x = (k + 0.5) * length / max(1, round(length / 1.7))
                    s = 1 if k % 2 else -1
                    lamp_post(part, (x, s * (h - 0.03), 0.055), -s * math.pi / 2, 0.15, 0.35)


# ---------------------------------------------------------------------------------- the platforms


def platform(name):
    """A round platform: its deck in rings, a kerb with gaps for the roads, armored sides and the works beneath it."""
    x, y, radius = DOCKS[name]
    part = Part("Platform." + name, sum(map(ord, name)))
    rng = part.rng
    sides = 32 if radius < 1.3 else 48 if radius < 2.5 else 72
    free = name.startswith("Free")
    gaps = openings((x, y), radius)
    top = DECK_HEIGHT
    full = 2 * math.pi
    r = radius
    # The body, from under it outward and up.
    keel = 0.30 + r * 0.06
    recess = r - 0.16
    part.revolve([(r - keel, -0.62), (r - 0.06, -0.36), (recess, -0.345)], [DARK_PLATES, DARK], 0, full, sides, 0.01, closed=False)
    part.revolve([(recess, -0.19), (r, -0.175)], DARK, 0, full, sides, 0.004, closed=False)
    part.revolve([(r, -0.175), (r, 0.0), (r - 0.03, top), (r - RIM, top)], [None, EDGE, ARMOR], 0, full, sides, 0.0, closed=False)
    # The deck: a ring of plates round a round middle, more rings on a larger one.
    rings = [r - RIM + 0.01, r * 0.62, 0.0] if r < 1.4 else [r - RIM + 0.01, r * 0.74, r * 0.44, 0.0]
    for outer, inner in zip(rings, rings[1:]):
        if inner > 0:
            part.revolve([(outer, top), (inner, top)], DECK if r > 1.4 else DECK_SMALL, 0, full, sides, 0, closed=False)
        else:
            part.cap([polar(outer, full * k / sides, top) for k in range(sides)], (0, 0, 1), DECK_SMALL)
    for b0, b1 in arcs_between(gaps, (ROAD_HALF + 0.03) / r, 0, full):
        part.revolve([(r - RIM, top - 0.01), (r - 0.012, top - 0.01), (r - 0.012, 0.084), (r - 0.043, 0.115), (r - RIM + 0.02, 0.115)],
                     [None, trim("Edge", "Light", 0.7), EDGE, PLAIN_LIGHT, PLAIN], b0, b1, max(2, round((b1 - b0) / full * sides)), 0.0, ends=PLAIN)

    bays = max(8, round(full * r / 0.62))
    for k in range(bays):
        a, b = full * k / bays, full * (k + 1) / bays
        steps = max(1, round(sides / bays))
        lit = (k + len(name)) % 5 == 0
        part.revolve([(recess, -0.345), (recess, -0.19)], trim("Windows" if lit and not free else rng.choice(("Cells", "Cells", "Pipes")), "Dark"),
                     a, b, steps, 0, closed=False)
        part.revolve([(r, -0.175), (r, 0.0)], trim(rng.choice(("Hatches", "Edge", "Bolted", "Vents"))), a, b, steps, 0, closed=False)
        w = 0.032 / r
        if all(abs((a - g + math.pi) % full - math.pi) > (ROAD_HALF + 0.07) / r for g in gaps):
            part.revolve([(r - 0.16, -0.50), (r - 0.03, -0.38), (r + 0.035, -0.17), (r + 0.035, 0.02), (r - 0.03, 0.14), (r - RIM, 0.14), (r - RIM, 0.03)],
                         PLAIN_LIGHT if k % 3 == 0 else PLAIN, a - w, a + w, 1, 0.007, ends=PLAIN)
            if k % 2 == 0:
                with part.at(polar(r - 0.075, a, 0.14), a):
                    part.glow((0, 0, 0), (0.024, 0.024, 0.014), AMBER)
        if lit:
            part.lamp(polar(r + 0.05, (a + b) / 2, -0.28), 0.25, "Window", 0.2, polar(1, (a + b) / 2))

    with part.detail(0.5):
        # The works under it, stepping in to the mast.
        part.stack((r - keel, sides), [(-0.10, -0.86), (-0.02, -0.62)], [WORKS])
        part.stack((r * 0.52, 24), [(-0.08, -1.10 - r * 0.05), (0, -0.80)], [WORKS])
        part.stack((r * 0.26, 16), [(-0.05, -1.36 - r * 0.12), (0, -1.0)], [DARK_PLATES])
        for _ in range(int(9 * r)):
            # Well in from the edge, so that none sticks out of the keel's outline as a loose box.
            a, d, drop = rng.uniform(math.pi, full), min(r * rng.uniform(0.40, 0.74), r - keel - 0.25), rng.uniform(0.08, 0.24)
            with part.at(polar(d, a, -0.82 - drop - part.hair()), a):
                part.block((0, 0, 0), (rng.uniform(0.12, 0.3), rng.uniform(0.12, 0.3), drop + 0.05), rng.choice((WORKS_SMALL, DARK_PLATES)), taper=-0.02)
        mast(part, (0, 0, -1.30 - r * 0.12), 0.6 + r * 0.35, rng)
        if free:
            landing_pad(part, r, top)
    part.home = (x, y, 0)
    return part


def landing_pad(part, r, top):
    """A free platform waits as a landing pad: rings of paint, and lights round it."""
    z = top + 0.002
    full = 2 * math.pi
    for q, w, look in ((r * 0.60, 0.022, PAINT), (r * 0.30, 0.012, YELLOW)):
        part.revolve([(q + w / 2, z), (q - w / 2, z)], look, 0, full, 40, 0, closed=False)
    for k in range(4):
        a = full * k / 4 + full / 8
        with part.at(polar(r * 0.45, a, z), a):
            part.cap([(-r * 0.11, -0.012, 0), (r * 0.11, -0.012, 0), (r * 0.11, 0.012, 0), (-r * 0.11, 0.012, 0)], (0, 0, 1), PAINT)
    for k in range(12):
        a = full * k / 12
        with part.at(polar(r * 0.72, a, top), a):
            part.drum((0, 0, 0), 0.020, 0.010, DARK, 8)
            part.glow((0, 0, 0.008), (0.018, 0.018, 0.008), LAMP)
            part.lamp((0, 0, 0.09), 0.05, "Lamp", 0.02)
