"""The rooms in the outer ring's front, nearest to the player: people at work behind glass, five meters to a storey. The game
looks down on them, so what counts is their floors and what stands there. Between them the ring's wall stays plain armor."""

import contextlib
import math

from mathutils import Matrix

from kit import (ACCENT, AMBER, ARMOR_SMALL, COPPER, DARK, DARK_PLATES, EDGE, LAMP, PAINT, PLAIN, PLAIN_LIGHT, RIBBED, SQUADRON, STEEL, WINDOW, YELLOW,
                 YELLOW_HAZARD, Look, trim)
from traffic import draw_cart, figure

FACE, GLASS, BACK = 10.0, 9.972, 9.56  # how far out the ring's wall, the rooms' glass and their back walls lie
LOW, MIDDLE, HIGH = -0.505, -0.286, -0.066  # the lower floor, the upper one, and the ceiling
SLAB = 0.016
# Everything inside is smooth, clean and even: at a storey of 0.22 the armor's own surfaces would look like rough stone.
WALL = Look("Light", "Room", 1.0, 0.0, 0.03)
FLOOR = Look("Deck", "Room", 1.0, 0.0, 0.04)
FRAME = Look("Steel", "Room", 1.0, 0.0, 0.03)
DESK = Look("Dark", "Room", 1.0, 0.0, 0.05)
LINEN = Look("Light", "Room", 1.0, 0.0, 0.02)
BLUE = Look("Squadron", "Room", 1.0, 0.0, 0.03)
BRASS = Look("Copper", "Room", 1.0, 0.0, 0.03)
SUIT = Look("Yellow", "Room", 1.0, 0.0, 0.05)


def polar(r, a, z=0.0):
    return (r * math.cos(a), r * math.sin(a), z)


@contextlib.contextmanager
def inside(part, r, a, z):
    """Builds from a point of a room: X to the right as seen from outside, Y into the ring, Z up."""
    with part.at(polar(r, a, z), a + math.pi / 2):
        yield


def shell(part, b0, b1, floors, band, steps=4):
    """A room's back, its ends, floors and ceiling. <floors> are the heights of its floors, from the lowest; one line of
    color, <band>, runs round its pale walls."""
    def strip(points, look):
        part.revolve(points, look, b0, b1, steps, 0.0, closed=False)

    storeys = list(zip(floors, [z - SLAB for z in floors[1:]] + [HIGH]))
    if floors[0] > LOW:
        strip([(BACK, LOW), (BACK, floors[0] - SLAB)], WALL)
    for z, top in storeys:
        strip([(BACK, z), (BACK, top)], WALL)
    strip([(BACK, HIGH), (FACE, HIGH)], WALL)
    for z in floors:
        strip([(GLASS, z), (BACK, z)], FLOOR)
        strip([(FACE + 0.004, z - SLAB - 0.012), (FACE + 0.004, z + 0.010), (GLASS, z + 0.010), (GLASS, z)], [PLAIN_LIGHT, FRAME, DESK])
        if z > LOW:
            strip([(BACK, z - SLAB), (FACE + 0.004, z - SLAB - 0.012)], WALL)

    def ends(z0, z1, inset, look):
        for a, way in ((b0 + inset, 1), (b1 - inset, -1)):
            part.cap([polar(r, a, z) for r, z in ((BACK, z0), (FACE, z0), (FACE, z1), (BACK, z1))], (-math.sin(a) * way, math.cos(a) * way, 0), look)

    ends(LOW, HIGH, 0.0008, WALL)  # a hair inside the ribs
    with part.detail(1.0):
        for z in floors:
            strip([(BACK + 0.0015, z + 0.092), (BACK + 0.0015, z + 0.108)], band)
            ends(z + 0.092, z + 0.108, 0.0010, band)


def glazing(part, b0, b1, panes, floors):
    """The bars between the panes, and a rail before every floor."""
    for k in range(panes + 1):
        a = b0 + (b1 - b0) * k / panes
        part.beam(polar(GLASS + 0.010, a, LOW), polar(GLASS + 0.010, a, HIGH), 0.018 if k % 3 == 0 else 0.010, 0.022, FRAME,
                  0, False, polar(1, a))
    for z in floors:
        for k in range(4):
            a, b = (b0 + (b1 - b0) * j / 4 for j in (k, k + 1))
            part.beam(polar(GLASS - 0.012, a, z + 0.048), polar(GLASS - 0.012, b, z + 0.048), 0.006, 0.006, FRAME, 0, False)


def lit(part, b0, b1, z, count, power=0.20, kind="Lamp"):
    """Lamps under a ceiling at a height."""
    for k in range(count):
        a = b0 + (b1 - b0) * (k + 0.5) / count
        part.lamp(polar(9.80, a, z - 0.030), power, kind, 0.05)
        with inside(part, 9.80, a, z - 0.010):
            part.glow((0, 0, 0), (0.10, 0.020, 0.008), LAMP)


def desk(part, x, y, wide=0.12, screens=2):
    part.crate_at((x, y, 0), (wide, 0.045, 0.030), DESK)
    for k in range(screens):
        part.glow((x + (k - (screens - 1) / 2) * wide / screens, y + 0.012, 0.030), (wide / screens * 0.8, 0.018, 0.012), WINDOW)


def hall(part, b0, b1, rng, second):
    """The long hall: above, the watch at its desks and people passing; below, tables to sit at, and the squadron's blue."""
    shell(part, b0, b1, (LOW, MIDDLE), BLUE)
    with part.detail(1.6):
        glazing(part, b0, b1, 9, (LOW, MIDDLE))
        lit(part, b0, b1, HIGH, 3, 0.20)
        lit(part, b0, b1, MIDDLE - SLAB, 3, 0.16)
        part.revolve([(9.905, MIDDLE + 0.0015), (9.845, MIDDLE + 0.0015)], BLUE, b0, b1, 4, 0, closed=False)  # the way along the glass
        at = [b0 + (b1 - b0) * s for s in (0.10, 0.30, 0.50, 0.70, 0.90)]
        for k, a in enumerate(at):  # upstairs
            with inside(part, 9.74, a, MIDDLE):
                if k % 2 == int(second):
                    desk(part, 0, 0, 0.13, 3 if k == 2 else 2)
                    figure(part, (0.02, 0.055, 0), math.pi)
                    figure(part, (-0.035, 0.060, 0), math.pi + 0.3, BLUE)
                else:
                    figure(part, (rng.uniform(-0.05, 0.05), -0.13, 0), rng.uniform(0, 6))
                    if k == 2 or second:
                        figure(part, (0.055, -0.115, 0), rng.uniform(0, 6), SUIT)
            if k in (1, 3):  # a wall of screens at the back
                with inside(part, BACK + 0.006, a, MIDDLE + 0.045):
                    part.glow((0, 0, 0), (0.15, 0.006, 0.060), WINDOW)
        for k, a in enumerate(at):  # downstairs
            with inside(part, 9.78, a, LOW):
                if k % 2 != int(second):
                    part.drum((0, 0, 0), 0.040, 0.028, LINEN, 12, chamfer=0)
                    for turn in (0.6, 2.4, 4.4)[:2 + k % 2]:
                        figure(part, (0.066 * math.cos(turn), 0.066 * math.sin(turn), -0.008), turn + math.pi / 2, (SUIT, BLUE, LINEN)[int(turn / 1.9)])
                else:
                    part.crate_at((0, 0.10, 0), (0.17, 0.040, 0.020), BLUE)
                    if k == 2:
                        figure(part, (0.0, -0.05, 0), 0.4)
        for z, a in ((MIDDLE, b0 + (b1 - b0) * 0.2), (LOW, b0 + (b1 - b0) * (0.8 if second else 0.2)), (LOW, b0 + (b1 - b0) * 0.60)):  # partitions
            with inside(part, 9.67, a, z):
                part.crate_at((0, 0, 0), (0.010, 0.20, 0.150), WALL)


def cabins(part, b0, b1, rng):
    """Eight rooms of the crew, some of them dark because somebody sleeps there."""
    shell(part, b0, b1, (LOW, MIDDLE), BRASS)
    with part.detail(1.6):
        glazing(part, b0, b1, 8, (LOW, MIDDLE))
        asleep = {(0, 2), (1, 0), (1, 3)}
        for level, (z, top) in enumerate(((LOW, MIDDLE - SLAB), (MIDDLE, HIGH))):
            for k in range(4):
                c0, c1 = b0 + (b1 - b0) * k / 4, b0 + (b1 - b0) * (k + 1) / 4
                if k:
                    with inside(part, (BACK + GLASS) / 2, c0, z):
                        part.crate_at((0, 0, 0), (0.012, GLASS - BACK - 0.01, top - z - 0.001), WALL)
                with inside(part, 9.76, (c0 + c1) / 2, z):
                    side = -1 if (k + level) % 2 else 1
                    part.crate_at((side * 0.085, 0.06, 0), (0.060, 0.170, 0.026), BLUE if (k + level) % 3 else SUIT)  # a bunk
                    part.crate_at((side * 0.085, 0.13, 0.026), (0.050, 0.030, 0.008), LINEN)
                    part.crate_at((-side * 0.095, 0.10, 0), (0.050, 0.060, 0.090), DESK)
                    if (level, k) in asleep:
                        part.glow((-side * 0.095, 0.065, 0.060), (0.020, 0.006, 0.010), AMBER)
                        continue
                    part.lamp((0, -0.04, top - z - 0.035), 0.13, "Lamp", 0.05)
                    if rng.random() < 0.7:
                        figure(part, (rng.uniform(-0.03, 0.03), rng.uniform(-0.12, 0.0), 0), rng.uniform(0, 6), rng.choice((BLUE, SUIT, LINEN)))


def garage(part, b0, b1, rng):
    """Where carts are looked after: one high hall with a gallery at its back."""
    shell(part, b0, b1, (LOW,), SUIT)
    middle = (b0 + b1) / 2
    with part.detail(1.4):
        part.revolve([(9.70, MIDDLE), (BACK, MIDDLE)], FLOOR, b0, b1, 4, 0, closed=False)
        part.revolve([(BACK, MIDDLE - SLAB), (9.70, MIDDLE - SLAB), (9.70, MIDDLE)], [WALL, LINEN], b0, b1, 4, 0, closed=False)
        part.revolve([(GLASS - 0.012, LOW + 0.0015), (GLASS - 0.050, LOW + 0.0015)], YELLOW_HAZARD, b0, b1, 4, 0, closed=False)
        for a in (b0 + 0.004, b0 + (b1 - b0) * 0.36, b0 + (b1 - b0) * 0.68, b1 - 0.004):  # the frames of its gates
            part.beam(polar(GLASS + 0.008, a, LOW), polar(GLASS + 0.008, a, HIGH), 0.030, 0.034, PLAIN_LIGHT, 0, False, polar(1, a))
        lit(part, b0, b1, HIGH, 4, 0.30)
        for share, yaw, loaded in ((0.17, 0.22, True), (0.50, -0.16, False)):
            with inside(part, 9.82, b0 + (b1 - b0) * share, LOW + 0.001), part.at((0, 0, 0), yaw):
                draw_cart(part, loaded)
        for share, y, yaw in ((0.29, 0.02, 1.2), (0.40, -0.06, 2.0), (0.62, 0.03, -1.0), (0.90, -0.05, 0.3)):
            with inside(part, 9.82, b0 + (b1 - b0) * share, LOW):
                figure(part, (0, y, 0), yaw, SUIT)
        with inside(part, 9.72, b0 + (b1 - b0) * 0.82, LOW):  # what waits to be loaded, and a bench of tools
            for k, look in enumerate((YELLOW, RIBBED, ARMOR_SMALL)):
                part.crate_at((-0.08 + 0.08 * k, 0.02, 0), (0.070, 0.090, 0.055 + 0.010 * k), look)
            part.crate_at((-0.075, 0.02, 0.056), (0.065, 0.080, 0.050), RIBBED)
        for share in (0.2, 0.55, 0.8):
            with inside(part, 9.63, b0 + (b1 - b0) * share, MIDDLE):
                desk(part, 0, 0.02, 0.10, 2)
                figure(part, (0.07, -0.01, 0), share * 9)
        with inside(part, 9.703, middle, MIDDLE):
            for x in (-0.5, -0.17, 0.17, 0.5):
                part.crate_at((x, 0, 0), (0.007, 0.007, 0.050), FRAME)
        part.revolve([(9.698, MIDDLE + 0.050), (9.706, MIDDLE + 0.050), (9.706, MIDDLE + 0.056), (9.698, MIDDLE + 0.056)], FRAME, b0, b1, 4, 0)


def lookout(part, b0, b1, rng):
    """The observation bay: a blister of glass that stands out from the wall, a big telescope in it, and somebody who has
    come only for the view."""
    shell(part, b0, b1, (MIDDLE,), BLUE)
    middle, r = (b0 + b1) / 2, 0.40
    part.revolve([(FACE - 0.03, LOW), (FACE, LOW), (FACE, MIDDLE - SLAB - 0.012)], [DARK, trim("Bolted")], b0, b1, 4, 0, closed=False)
    for low, high in ((b0, middle - r / FACE), (middle + r / FACE, b1)):  # the wall goes on beside it
        part.revolve([(FACE, MIDDLE), (FACE, HIGH)], trim("Edge"), low, high, 1, 0, closed=False)
    with inside(part, FACE - 0.03, middle, 0):
        half = [(math.pi + math.pi * k / 14) for k in range(15)]
        def arc(q, z):
            return [(q * math.cos(t), q * math.sin(t), z) for t in half]
        # Its floor, the lip round it, and the bowl that carries it.
        part.cap(arc(r, MIDDLE + 0.001), (0, 0, 1), FLOOR)
        rings = [(0.10, MIDDLE - 0.27, DARK_PLATES), (0.30, MIDDLE - 0.14, PLAIN), (r + 0.012, MIDDLE - 0.035, EDGE), (r + 0.020, MIDDLE - 0.015, PLAIN_LIGHT),
                 (r + 0.020, MIDDLE + 0.018, EDGE), (r, MIDDLE + 0.026, None)]
        for (q0, z0, look), (q1, z1, _) in zip(rings, rings[1:]):
            for t0, t1 in zip(half, half[1:]):
                t = (t0 + t1) / 2
                part.cap([(q0 * math.cos(t0), q0 * math.sin(t0), z0), (q0 * math.cos(t1), q0 * math.sin(t1), z0),
                          (q1 * math.cos(t1), q1 * math.sin(t1), z1), (q1 * math.cos(t0), q1 * math.sin(t0), z1)],
                         (math.cos(t) * (z1 - z0), math.sin(t) * (z1 - z0), q0 - q1), look)
        with part.detail(1.6):
            top = 0.235
            for k in range(8):  # its ribs, a quarter of a circle each, up to the wall
                t = math.pi + math.pi * k / 7
                way = [(r * math.cos(u) * math.cos(t), r * math.cos(u) * math.sin(t), MIDDLE + 0.02 + top * math.sin(u)) for u in (0, 0.42, 0.84, 1.22, math.pi / 2)]
                for a, b in zip(way, way[1:]):
                    part.beam(a, b, 0.012, 0.012, FRAME, 0, False)
            for u in (0.42, 0.98):
                ring = arc(r * math.cos(u), MIDDLE + 0.02 + top * math.sin(u))
                for a, b in zip(ring[::2], ring[2::2]):
                    part.beam(a, b, 0.008, 0.008, FRAME, 0, False)
            part.glow((0, -0.004, MIDDLE + top + 0.006), (0.05, 0.03, 0.012), AMBER)
            # The telescope on its fork, looking out and up.
            with part.at((0.015, -0.17, MIDDLE), 1.05):
                part.drum((0, 0, 0), 0.045, 0.016, DESK, 12, chamfer=0)
                for x in (-0.030, 0.030):
                    part.crate_at((x, 0, 0.012), (0.010, 0.022, 0.075), FRAME)
                with part.at(None, matrix=Matrix.Translation((0, 0.090, 0.054)) @ Matrix.Rotation(math.radians(70), 4, "X")):  # along its tube
                    for z, long, r0, look in ((0, 0.100, 0.016, FRAME), (0.095, 0.115, 0.027, LINEN), (0.198, 0.016, 0.033, BRASS)):
                        part.drum((0, 0, z), r0, long, look, 14, top=DESK, chamfer=0.003)
                figure(part, (0, 0.130, 0), 0, BLUE)
            figure(part, (-0.17, -0.22, MIDDLE), 0.5, SUIT)
            figure(part, (-0.125, -0.235, MIDDLE), 0.2)
            part.crate_at((-0.17, 0.01, MIDDLE), (0.16, 0.040, 0.020), BLUE)
            part.lamp((-0.10, -0.10, MIDDLE + 0.20), 0.20, "Lamp", 0.05)
            part.lamp((0.14, -0.08, MIDDLE + 0.20), 0.14, "Lamp", 0.05)
    with part.detail(1.2):
        lit(part, b0 + 0.02, b1 - 0.02, HIGH, 2, 0.14)
        with inside(part, 9.70, middle, MIDDLE):
            desk(part, -0.12, 0.04, 0.16, 3)
            figure(part, (-0.12, 0.10, 0), math.pi)
            part.crate_at((0.16, 0.06, 0), (0.10, 0.05, 0.09), DESK)


def landing(part, b0, b1, number):
    """A way out: a numbered hatch under a lamp, a landing before it, and stairs along the wall up to the deck."""
    a0 = b0 + (b1 - b0) * 0.24
    wide, deep, z = 0.42, 0.115, -0.300
    with inside(part, FACE, a0, z), part.detail(1.3):  # -Y is out here
        part.block((0, -deep / 2 + 0.004, -0.022), (wide, deep, 0.022), PLAIN_LIGHT)
        for x in (-0.15, 0.15):
            part.beam((x, -deep + 0.02, -0.018), (x, 0.0, -0.130), 0.018, 0.018, STEEL, 0, False)
        part.block((0, 0.006, 0), (0.190, 0.050, 0.205), PLAIN_LIGHT, taper=0.006)  # the frame, and the door in it
        part.crate_at((0, -0.018, 0.004), (0.110, 0.008, 0.160), SQUADRON)
        part.crate_at((-0.028, -0.0225, 0.100), (0.030, 0.003, 0.036), DARK)
        part.glow((-0.028, -0.0245, 0.104), (0.022, 0.002, 0.028), LAMP)
        with part.on_wall((0.022, -0.0225, 0.118), (0, -1, 0)):
            part.lettering(number, 0, 0, 0.034, PAINT)
        part.crate_at((0, -0.040, 0.208), (0.130, 0.060, 0.010), DARK)
        part.glow((0, -0.050, 0.200), (0.070, 0.016, 0.008), LAMP)
        part.lamp((0, -0.070, 0.190), 0.10, "Lamp", 0.04, (0, -0.25, -1))
        figure(part, (0.12, -0.070, 0), 2.6, SUIT)
        part.rail([(-wide / 2 + 0.008, -0.01, 0), (-wide / 2 + 0.008, -deep + 0.010, 0), (wide / 2, -deep + 0.010, 0)], 0.050, 0.10)
        steps, rise, run = 14, 0.412, 0.60  # up over the kerb
        for k in range(steps):
            part.crate_at((wide / 2 + (k + 0.5) * run / steps, -deep / 2 - 0.004, (k + 1) * rise / steps - 0.012), (run / steps * 1.05, 0.080, 0.012), PLAIN_LIGHT if k % 2 else PLAIN)
        for y in (-deep / 2 + 0.034, -deep / 2 - 0.042):
            part.beam((wide / 2, y, -0.004), (wide / 2 + run, y, rise - 0.010), 0.008, 0.030, PLAIN, 0, True)
        part.rail([(wide / 2, -deep + 0.010, 0), (wide / 2 + run, -deep + 0.010, rise)], 0.050, 0.11)
        part.crate_at((wide / 2 + run + 0.06, -0.030, rise - 0.014), (0.14, 0.130, 0.012), PLAIN_LIGHT)
        part.glow((wide / 2 + run + 0.12, -0.085, rise), (0.018, 0.018, 0.018), AMBER)


def cart_shelter(part, angle, stand):
    """A roof on the inner side of the ring's deck with two carts parked under it, charging."""
    with inside(part, stand, angle, 0.0):
        part.block((0, 0.012, 0), (0.62, 0.130, 0.0086), PLAIN_LIGHT)
        part.block((0, 0.066, 0.008), (0.60, 0.012, 0.115), trim("Fins", "Dark"))
        part.block((0, 0.012, 0.123), (0.64, 0.140, 0.014), PLAIN)
        with part.detail(0.8):
            for x in (-0.29, 0.0, 0.29):
                part.crate_at((x, -0.045, 0.008), (0.012, 0.012, 0.116), STEEL)
            for x, loaded in ((-0.15, False), (0.14, True)):
                with part.at((x, 0.006, 0.009), math.pi / 2):
                    draw_cart(part, loaded)
                part.glow((x, 0.057, 0.070), (0.030, 0.006, 0.016), ACCENT)
            part.glow((0, -0.030, 0.116), (0.50, 0.012, 0.006), LAMP)
            part.lamp((0, -0.035, 0.100), 0.12, "Lamp", 0.05, (0, -0.3, -1))


# What the bays of the front hold, by sector and bay from the left of the picture to its right. The others stay armor.
ROOMS = {(8, 1): "lookout", (8, 3): "hall", (9, 0): "hall", (9, 1): "landing", (9, 3): "garage", (10, 1): "cabins"}
OPEN = {bay for bay, kind in ROOMS.items() if kind != "landing"}  # those cut into the ring's body
SHELTER = (math.radians(-81.5), 8.995)


def room(part, bay, b0, b1, rng):
    kind = ROOMS[bay]
    if kind == "hall":
        hall(part, b0, b1, rng, bay == (9, 0))
    elif kind == "landing":
        landing(part, b0, b1, f"{bay[0] * 4 + bay[1] + 1:02d}")
    else:
        {"lookout": lookout, "garage": garage, "cabins": cabins}[kind](part, b0, b1, rng)
