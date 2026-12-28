"""The places: seven building sites, the finished Evasion Field, and the small drone that builds.

A site is what already stands (a solid part), the plan of what is to come (plan.py) and the builder drones' marks:
<Stock.0> on top of the pile of armor plates, and <Work.N> where on the plan's skin the plates go, each turned as its
plate lies there, in the order they are welded in. Each place brings its own floor, so that what stands on it darkens and
lights it in the baked map.
"""

import math

from mathutils import Matrix, Vector

from kit import (ACCENT, AMBER, ARMOR, ARMOR_SMALL, COPPER, DARK, DARK_PLATES, DECK, DECK_SMALL, EDGE, LAMP, LIGHT, PAINT, PLAIN, PLAIN_LIGHT, RIBBED,
                 STEEL, WINDOW, WORKS, WORKS_SMALL, YELLOW, YELLOW_HAZARD, Part, mark, outline, rectangle, trim)
from layout import DOCKS, FLOOR_HEIGHT, RIM
from plan import BOLD, FINE, LINE, Plan
from wheel import polar

FULL = 2 * math.pi
Z = FLOOR_HEIGHT


# ---------------------------------------------------------------------------------- what every site has


def floor(part, name, rings=None):
    """The place's floor: plates in rings round a round middle, inside the platform's kerb."""
    r = DOCKS[name][2] - RIM - 0.004
    sides = 40 if r < 1.3 else 56 if r < 2.2 else 80
    rings = [r, *(rings or ([r * 0.6] if r < 1.4 else [r * 0.72, r * 0.42])), 0.0]
    for outer, inner in zip(rings, rings[1:]):
        if inner > 0:
            part.revolve([(outer, Z), (inner, Z)], DECK, 0, FULL, sides, 0, closed=False)
        else:
            part.cap([polar(outer, FULL * k / sides, Z) for k in range(sides)], (0, 0, 1), DECK)
    return r


def painted_ring(part, centre, radius, width=0.016, look=PAINT, a0=0.0, a1=FULL, steps=40):
    z = Z + 0.002 + part.hair()
    part.revolve([(radius + width / 2, z), (radius - width / 2, z)], look, a0, a1, steps, 0, closed=False, centre=(*centre, 0))


def painted_line(part, a, b, width=0.016, look=PAINT, lift=0.002):
    z = Z + lift + part.hair()
    a, b = Vector((*a, z)), Vector((*b, z))
    side = (b - a).normalized().cross(Vector((0, 0, 1))) * (width / 2)
    part.cap([a + side, b + side, b - side, a - side], (0, 0, 1), look, (b - a).normalized())


def floodlight(part, x, y, toward, height=0.42, power=2.2):
    """A tripod with a pair of work lamps, turned to a point of the site."""
    yaw = math.atan2(toward[1] - y, toward[0] - x)
    with part.detail(0.6), part.at((x, y, Z), yaw):
        for k in range(3):
            a = FULL * k / 3 + 0.5
            part.beam((0.075 * math.cos(a), 0.075 * math.sin(a), 0), (0, 0, height * 0.42), 0.010, 0.010, STEEL, 0, False)
        part.beam((0, 0, height * 0.3), (0, 0, height), 0.014, 0.014, STEEL, 0, False)
        part.beam((0, -0.075, height), (0, 0.075, height), 0.012, 0.012, STEEL, 0, False)
        for s in (-1, 1):
            m = Matrix.Translation((0.008, s * 0.045, height + 0.030)) @ Matrix.Rotation(math.radians(38), 4, "Y")
            with part.at(None, matrix=m):
                part.block((-0.006, 0, -0.030), (0.034, 0.072, 0.060), YELLOW)
                part.glow((0.013, 0, -0.024), (0.006, 0.060, 0.048), LAMP)
        part.block((-0.10, 0, 0), (0.07, 0.10, 0.055), DARK)
        part.lamp((0.05, 0, height), power, "Lamp", 0.06, (1, 0, -0.85))


CARGO = (RIBBED, RIBBED, RIBBED, trim("Hatches"), YELLOW, DARK_PLATES)


def container(part, x, y, yaw=0.0, z=0.0, look=None, size=(0.25, 0.105, 0.11)):
    """A cargo container with a post at each corner."""
    w, d, h = size
    with part.at((x, y, Z + z), yaw):
        part.block((0, 0, 0.004), (w - 0.008, d - 0.008, h - 0.008), look or part.rng.choice(CARGO))
        with part.detail(0.35):
            for sx in (-1, 1):
                for sy in (-1, 1):
                    part.block((sx * (w / 2 - 0.006), sy * (d / 2 - 0.006), 0), (0.014, 0.014, h), PLAIN_LIGHT)


def containers(part, x, y, yaw, count, across=2):
    """Containers side by side and stacked, not quite in line."""
    for k in range(count):
        with part.at((x, y, 0), yaw):
            container(part, part.rng.uniform(-0.012, 0.012), (k % across) * 0.118, part.rng.uniform(-0.03, 0.03), (k // across) * 0.112)


def build_container():
    """The one yellow container that is delivered: its foot's middle the origin, lying along Y, the squadron's code on it."""
    part = Part("Container", 56)
    container(part, 0, 0, math.pi / 2, -Z, YELLOW)
    with part.detail(1.0):
        for side in (-1, 1):
            with part.on_wall((side * 0.0490, 0, 0.058), (side, 0, 0)):
                part.lettering("SQD-07", 0, 0, 0.032, DARK)
    return [part]


PLATE = (0.34, 0.22, 0.013)  # of armor: as it lies in the piles, as the drones carry it and as it is welded in


def armor_plate(name):
    """The plate the builder drones carry and weld in: its middle the origin, its outer face along Y, its short side upright."""
    part = Part(name, 32)
    w, h, t = PLATE
    with part.on_wall((0, -t / 2, 0), (0, 1, 0)):
        part.stack(rectangle(w, h, 0.022), [(0, 0), (0, t * 0.55), (-0.006, t)], [PLAIN, EDGE], ARMOR_SMALL, 0.0, 0.0)
        part.cap([(x, y, 0) for x, y in rectangle(w, h, 0.022)], (0, 0, -1), DARK)
    return part


def plates(part, x, y, yaw, count=5):
    """Armor plates in a pile, with battens between them. Returns the top of the pile, where a drone takes the next one."""
    size = PLATE[:2]
    with part.at((x, y, Z), yaw), part.detail(0.6):
        for k in range(count):
            for s in (-1, 1):
                part.block((s * size[0] * 0.3, 0, k * 0.026), (0.02, size[1] * 0.9, 0.012), YELLOW)
            part.block((part.rng.uniform(-0.015, 0.015), part.rng.uniform(-0.01, 0.01), k * 0.026 + 0.012), PLATE, ARMOR_SMALL if k % 2 else PLAIN_LIGHT)
    return Vector((x, y, Z + count * 0.026))


def girders(part, x, y, yaw, count=5, length=0.55):
    """Bars and pipes lying ready."""
    with part.at((x, y, Z), yaw), part.detail(0.5):
        for s in (-0.34, 0.34):
            part.block((s * length, 0, 0), (0.025, count * 0.034, 0.020), DARK)
        for k in range(count):
            at = (k - (count - 1) / 2) * 0.034
            if k % 3 == 2:
                part.pipe([(-length / 2, at, 0.034), (length / 2, at, 0.034)], 0.014, COPPER, 8, ends=DARK)
            else:
                part.beam((-length / 2, at, 0.033), (length / 2, at, 0.033), 0.026, 0.026, STEEL)
        for k in range(count - 2):
            at = (k - (count - 3) / 2) * 0.034
            part.beam((-length * 0.45, at, 0.060), (length * 0.45, at, 0.060), 0.026, 0.026, STEEL)


def cable_drum(part, x, y, yaw=0.0):
    m = Matrix.Translation((x, y, Z + 0.075)) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X")
    with part.detail(0.5), part.at(None, matrix=m):
        for z in (-0.045, 0.033):
            part.stack((0.075, 18), [(0, z), (0, z + 0.012)], [YELLOW], YELLOW, 0)
        part.stack((0.055, 14), [(0, -0.04), (0, 0.036)], [COPPER], None, 0)


def cable(part, points, look=DARK, radius=0.007):
    """A cable or hose along the floor."""
    with part.detail(0.3):
        part.pipe([(x, y, Z + radius) for x, y in points], radius, look, 6, 0.12)


def tool_cart(part, x, y, yaw=0.0):
    with part.detail(0.6), part.at((x, y, Z), yaw):
        part.block((0, 0, 0.018), (0.13, 0.075, 0.055), YELLOW)
        part.block((0.02, 0, 0.073), (0.06, 0.06, 0.022), WORKS_SMALL)
        for sx in (-0.045, 0.045):
            part.block((sx, 0, 0), (0.022, 0.08, 0.02), DARK)
        part.glow((-0.055, 0, 0.074), (0.010, 0.04, 0.008), AMBER)


def generator(part, x, y, yaw=0.0):
    """The site's power, with a stack of vents."""
    with part.at((x, y, Z), yaw):
        part.block((0, 0, 0.012), (0.30, 0.15, 0.13), trim("Vents", "Yellow", 0.8))
        with part.detail(0.6):
            part.block((0, 0, 0), (0.32, 0.17, 0.014), DARK)
            part.drum((0.08, 0, 0.142), 0.032, 0.05, DARK, 12)
            part.block((-0.07, 0, 0.142), (0.10, 0.10, 0.025), WORKS_SMALL)
            part.glow((-0.12, -0.0765, 0.10), (0.03, 0.004, 0.012), AMBER)


def half_done_wall(part, foot, facing, width, height, columns, rows, filled):
    """A frame of posts and rails with armor plates on part of it: <filled> says which cells have theirs."""
    with part.on_wall(foot, facing):
        for k in range(columns + 1):
            x = -width / 2 + width * k / columns
            part.beam((x, 0, 0), (x, height, 0), 0.030, 0.045, STEEL, 0, False, (0, 0, 1))
        for k in range(rows + 1):
            y = height * k / rows
            part.beam((-width / 2, y, -0.002), (width / 2, y, -0.002), 0.026, 0.036, STEEL, 0, False, (0, 0, 1))
        w, h = width / columns, height / rows
        for i, j in filled:
            with part.at((-width / 2 + (i + 0.5) * w, (j + 0.5) * h, 0.018)):
                part.stack(rectangle(w - 0.014, h - 0.014, 0.02), [(0, 0), (0, 0.016), (-0.008, 0.026)], PLAIN, ARMOR_SMALL, 0.004, 0.004)



def site(part, plan, stock, work, extra=()):
    """What a building site is made of. <work> are points on the plan's skin or near it, some with the way that is up along
    the plate there."""
    faces, edges = plan.objects()
    marks = [mark("Stock.0", stock), *extra]
    for i, point in enumerate(work):
        point, up = point if isinstance(point[0], (tuple, Vector)) else (point, (0, 0, 1))
        at, out = plan.skin(faces, point)
        up = up if abs(out.dot(Vector(up))) < 0.95 else (0, 1, 0)
        marks.append(mark(f"Work.{i}", at + out * (PLATE[2] / 2 + 0.001), out, up))
    return [part, faces, edges, *marks]


def grid(corner, right, up, columns, rows):
    """Points for plates side by side: from the middle of the first, one step right and one up at a time, row by row."""
    corner, right, up = Vector(corner), Vector(right).normalized() * (PLATE[0] + 0.012), Vector(up).normalized() * (PLATE[1] + 0.012)
    return [(tuple(corner + right * i + up * j), tuple(up)) for j in range(rows) for i in range(columns)]


# ---------------------------------------------------------------------------------- the Hangar

ARCH_HALF, ARCH_HEIGHT = 2.05, 1.95
ARCH = [(-ARCH_HALF, Z), (-ARCH_HALF, 1.05), (-ARCH_HALF * 0.62, 1.68), (-ARCH_HALF * 0.2, ARCH_HEIGHT), (ARCH_HALF * 0.2, ARCH_HEIGHT),
        (ARCH_HALF * 0.62, 1.68), (ARCH_HALF, 1.05), (ARCH_HALF, Z)]
ARCH_AT = (0.15, 0.75, 1.35, 1.95)
BAYS, BAY_AT = (-0.80, 0.0, 0.80), 1.05  # where the Darts are parked, their noses toward the turntable
TURNTABLE = (0.15, -1.15)
CRADLE = 0.205  # how high the stands on the turntable hold a Dart's belly
LEAD_HEADING = (-0.6, -0.8, 0)


def build_hangar_site():
    """The great arch as ribs over an empty floor with the first of its armor on, and the cradle's turntable."""
    part = Part("HangarSite", 21)
    r = floor(part, "Hangar", (2.05, 1.15))
    for k, y in enumerate(ARCH_AT):
        width = 0.20 if k == 0 else 0.15
        for (x0, z0), (x1, z1) in zip(ARCH, ARCH[1:]):
            part.truss((x0, y, z0), (x1, y, z1), width, STEEL, 0.17, 0.10)
        for x, z in ARCH[1:-1]:  # the plates that join them
            m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.pi / 2, 4, "X")
            with part.at(None, matrix=m):
                for s in (-width / 2 - 0.012, width / 2 - 0.004):
                    part.stack((width * 0.72, 8), [(0, s), (0, s + 0.016)], [PLAIN_LIGHT], PLAIN_LIGHT, 0.004, smooth=math.pi / 8)
        for x in (-ARCH_HALF, ARCH_HALF):  # its feet
            part.block((x, y, Z), (0.36, 0.32, 0.13), ARMOR_SMALL, taper=0.03, chamfer=0.012)
            part.block((x, y, Z + 0.12), (0.24, 0.24, 0.07), DARK, taper=0.02)
            with part.detail():
                for sx in (-1, 1):
                    for sy in (-1, 1):
                        part.drum((x + sx * 0.145, y + sy * 0.125, Z + 0.10), 0.014, 0.03, STEEL, 6)
    for x, z in ARCH[1:-1]:
        part.beam((x, ARCH_AT[0], z), (x, ARCH_AT[-1], z), 0.07, 0.07, STEEL, 0.008)
    for x in (-ARCH_HALF, ARCH_HALF):
        for y0, y1 in zip(ARCH_AT, ARCH_AT[1:]):
            with part.detail():
                part.beam((x, y0, 0.55), (x, y1, 0.55), 0.045, 0.045, STEEL, 0, False)
                part.beam((x, y0, 0.60), (x, y1, 1.02), 0.030, 0.030, STEEL, 0, False)
                part.beam((x, y1, 0.60), (x, y0, 1.02), 0.030, 0.030, STEEL, 0, False)
    # The first armor: the lower walls at the back, and two plates of the shoulder.
    half_done_wall(part, (-ARCH_HALF - 0.12, 1.35, Z), (-1, 0, 0), 1.2, 1.02, 4, 3, [(0, 0), (1, 0), (2, 0), (3, 0), (0, 1), (1, 1), (0, 2)])
    half_done_wall(part, (-ARCH_HALF + 0.12, 1.35, Z), (1, 0, 0), 1.2, 1.02, 4, 3, [(3, 0), (2, 0), (1, 0), (3, 1), (2, 1), (3, 2)])
    half_done_wall(part, (ARCH_HALF - 0.12, 1.65, Z), (-1, 0, 0), 0.6, 1.02, 2, 3, [(0, 0), (1, 0), (0, 1), (0, 2)])
    half_done_wall(part, (ARCH_HALF + 0.12, 1.35, Z), (1, 0, 0), 1.2, 1.02, 4, 3, [(0, 0), (1, 0), (2, 0), (3, 0), (2, 1), (3, 1), (3, 2)])
    half_done_wall(part, (0.0, 2.08, Z), (0, -1, 0), 3.7, 1.0, 8, 3, [(0, 0), (1, 0), (2, 0), (5, 0), (6, 0), (7, 0), (0, 1), (1, 1), (6, 1), (7, 1), (0, 2), (7, 2)])
    slope = Vector((ARCH[2][0] - ARCH[1][0], 0, ARCH[2][1] - ARCH[1][1]))
    middle = Vector(((ARCH[1][0] + ARCH[2][0]) / 2, 1.65, (ARCH[1][1] + ARCH[2][1]) / 2))
    out = Vector((-slope.z, 0, slope.x)).normalized()
    with part.on_wall(middle + out * 0.10, out):
        for x in (-0.15, 0.15):
            with part.at((x, 0, 0)):
                part.stack(rectangle(0.285, slope.length * 0.9, 0.03), [(0, 0), (0, 0.03), (-0.012, 0.045)], PLAIN_LIGHT, ARMOR_SMALL, 0.008, 0.006)

    turning = turntable(part, TURNTABLE, 1.02)
    # The way in, and the edges of the floor to be.
    for s in (-1, 1):
        painted_line(part, (0.15 + s * 0.52, -2.72), (0.15 + s * 0.52, -2.16), 0.022, YELLOW)
        painted_line(part, (s * 1.72, -0.05), (s * 1.72, 1.9), 0.016)
        for k in range(5):
            painted_line(part, (0.15 + s * 1.12, -0.30 + k * 0.42), (0.15 + s * 1.12, -0.10 + k * 0.42), 0.014)
    painted_line(part, (-1.72, -0.05), (1.72, -0.05), 0.05, YELLOW_HAZARD)
    painted_ring(part, (0.15, -1.15), 1.20, 0.02)
    painted_ring(part, (0, 0), r - 0.10, 0.05, YELLOW_HAZARD, steps=72)
    for k, x in enumerate(BAYS):  # bays for the Darts it holds, open toward the turntable, each with its number
        for s in (-1, 1):
            painted_line(part, (x + s * 0.36, BAY_AT - 0.60), (x + s * 0.36, BAY_AT + 0.60), 0.014)
            painted_line(part, (x + s * 0.36, BAY_AT - 0.60), (x + s * 0.26, BAY_AT - 0.60), 0.014)
        painted_line(part, (x - 0.36, BAY_AT + 0.60), (x + 0.36, BAY_AT + 0.60), 0.014)
        painted_line(part, (x, BAY_AT - 0.56), (x, BAY_AT + 0.10), 0.010, YELLOW)
        with part.detail(), part.at((x, BAY_AT - 0.72, Z + 0.004)):
            part.lettering(f"0{k + 1}", 0, 0, 0.11, PAINT)

    containers(part, -1.85, -0.95, 0.35, 6, 3)
    containers(part, -1.35, -1.78, 0.75, 3)
    containers(part, 1.55, -1.72, -0.7, 5)
    containers(part, 1.45, 0.78, 1.4, 4)
    containers(part, -1.45, 1.30, 1.5, 5)
    plates(part, -0.95, -2.18, 0.42, 6)
    stock = plates(part, 1.02, -2.32, -0.30, 5)
    girders(part, 1.98, -0.95, 1.2, 6, 0.7)
    girders(part, -1.50, 0.45, 1.35, 5, 0.6)
    generator(part, -2.28, -0.42, 1.35)
    generator(part, 2.42, -0.35, -1.35)
    cable_drum(part, -1.52, -0.32, 0.7)
    cable_drum(part, 1.48, 0.26, 0.2)
    tool_cart(part, -0.92, -0.38, 0.4)
    tool_cart(part, 1.34, -0.42, -0.5)
    tool_cart(part, 1.38, -1.18, 1.1)
    cable(part, [(-2.18, -0.30), (-1.7, -0.12), (-1.1, -0.55), (-0.82, -0.92)])
    cable(part, [(2.32, -0.42), (1.75, -0.45), (1.35, -0.7), (1.14, -0.98)])
    cable(part, [(2.30, -0.25), (1.78, 0.10), (1.72, 0.9), (1.62, 1.7)], COPPER)
    floodlight(part, -1.45, -0.25, (-0.2, -0.9), 0.62, 5.0)
    floodlight(part, 1.42, -0.18, (0.4, -1.0), 0.62, 5.0)
    floodlight(part, -2.30, -1.22, (-0.9, -1.6), 0.55, 3.5)
    floodlight(part, 0.95, -2.62, (0.4, -1.6), 0.45, 2.5)
    for x in (-1.0, 0.0, 1.0):  # work lamps under the ribs
        with part.detail():
            z = ARCH_HEIGHT - 0.42 + (0.0 if x else 0.27)
            part.glow((x, ARCH_AT[1], z), (0.26, 0.05, 0.016), LAMP)
            part.block((x, ARCH_AT[1], z + 0.014), (0.29, 0.07, 0.022), DARK)
            for s in (-0.10, 0.10):  # what it hangs on
                part.beam((x + s, ARCH_AT[1], z + 0.03), (x + s, ARCH_AT[1], ARCH_HEIGHT - 0.05 - abs(x + s) * 0.10), 0.010, 0.010, STEEL, 0, False)
        part.lamp((x, ARCH_AT[1], ARCH_HEIGHT - 0.46 + (0.0 if x else 0.27)), 5.0, "Lamp", 0.16)

    plan = Plan()
    shell = [(x * 1.09, z + (0.17 if z > 0.1 else 0.02)) for x, z in ARCH]

    def grown(k):
        return [(x * k, z * (k if z > 0.1 else 1)) for x, z in shell]

    # The shell in three sections, one behind the other, as its armor will be.
    plan.shell(grown(1.03), 0.10, 0.03, 0.62, BOLD, FINE)
    plan.shell(grown(1.0), 0.10, 0.66, 1.36, 0, 0)
    plan.shell(grown(0.985), 0.10, 1.40, ARCH_AT[-1] + 0.12, 0, LINE)
    for side in (-1, 1):
        x = 0.15 + side * 1.3
        plan.prism((x, -1.0, 0), 10, 0.22, 0.17, 0.05, 0.20)
        plan.prism((x, -1.0, 0), 10, 0.13, 0.12, 0.20, 0.32)
        plan.beam((x, -1.0, 0.32), (x - side * 0.10, -1.0, 0.92), 0.12, 0.14)
        plan.beam((x - side * 0.10, -1.0, 0.95), (x - side * 0.62, -1.05, 0.80), 0.09, 0.11)
        plan.beam((x - side * 0.62, -1.05, 0.80), (x - side * 0.70, -1.06, 0.52), 0.06, 0.06)
    # The drones lay a strip of armor up the front of the shell, from its left shoulder to the top.
    work = []
    front = grown(1.03)
    for (x0, z0), (x1, z1) in (front[1:3], front[2:4], front[3:5]):
        along = Vector((x1 - x0, 0, z1 - z0))
        count = 3 if x1 < 0 else 1
        for k in range(count):
            share = ((k + 0.5) - count / 2) * (PLATE[1] + 0.012) / along.length + (0.5 if x1 < 0 else 0.16)
            work.append(((x0 + along.x * share, 0.32, z0 + along.z * share), tuple(along)))
    extra = [mark(f"Bay.{k}", (x, BAY_AT, Z), (0, -1, 0)) for k, x in enumerate(BAYS)]
    extra += [mark("Bay.Lead", (*TURNTABLE, CRADLE), LEAD_HEADING), turning]
    return site(part, plan, stock, work, extra)


def turntable(part, centre, radius):
    """The round bed the commander's Dart turns on: the rim, the pit and the collar in it stand still. Returns what turns, the
    disc with its cradle, as a part of its own: its origin lies on the axis, and round as it is it fits the collar at any turn."""
    x, y = centre
    disc = radius * 0.52
    collar = disc + 0.012
    with part.at((x, y, 0)):
        part.revolve([(radius, Z), (radius - 0.02, 0.15), (radius - 0.06, 0.165), (radius - 0.16, 0.165), (radius - 0.19, 0.145), (radius - 0.19, Z)],
                     [trim("Bolted"), PLAIN_LIGHT, DECK_SMALL, PLAIN, DARK], 0, FULL, 64, 0.008, closed=False)
        part.revolve([(radius - 0.19, Z + 0.002), (disc - 0.03, Z + 0.002)], WORKS, 0, FULL, 64, 0, closed=False)
        part.revolve([(collar + 0.052, Z), (collar + 0.046, 0.092), (collar + 0.036, 0.102), (collar + 0.004, 0.102), (collar, 0.098), (collar, Z)],
                     [trim("Vents", "Dark"), EDGE, PLAIN, None, DARK], 0, FULL, 64, 0, closed=False)
        for k in range(16):
            a = FULL * (k + 0.5) / 16
            with part.at(polar(radius - 0.075, a, Z), a), part.detail(0.6):
                part.block((0.03, 0, 0), (0.24, 0.055, 0.155), PLAIN if k % 2 else PLAIN_LIGHT, taper=0.006)
                if k % 2 == 0:
                    part.glow((0.140, 0, 0.055), (0.010, 0.035, 0.018), AMBER)
        for k in range(8):  # spokes in the pit
            a = FULL * k / 8
            part.beam(polar(collar + 0.03, a, 0.070), polar(radius - 0.17, a, 0.10), 0.06, 0.05, STEEL, 0.006)

    turning = Part("Turntable", 34)
    turning.home = (x, y, 0)
    turning.stack((disc, 64), [(0, Z), (0, 0.100), (-0.012, 0.115)], [DARK, EDGE], DECK_SMALL, 0.0)
    turning.stack((radius * 0.20, 24), [(0, 0.11), (-0.01, 0.16)], [DARK], WORKS_SMALL, 0.005)
    with turning.at((0, 0, 0), math.atan2(LEAD_HEADING[1], LEAD_HEADING[0])):
        for ahead, aside in ((0.22, 0.05), (-0.26, 0.15)):  # the cradle: four stands
            for s in (-1, 1):
                turning.block((ahead, s * aside, 0.11), (0.10, 0.08, 0.030), DARK)
                turning.beam((ahead, s * aside, 0.135), (ahead, s * aside, CRADLE - 0.010), 0.030, 0.030, STEEL)
                turning.block((ahead, s * aside, CRADLE - 0.018), (0.085, 0.055, 0.016), YELLOW)
        with turning.at((0, 0, 0.115 - Z)):
            painted_line(turning, (0.30, 0), (disc - 0.04, 0), 0.030, YELLOW)  # where the nose points
            for k in range(1, 12):  # and a scale round the edge, by which the turning shows
                a = FULL * k / 12
                painted_line(turning, polar(disc - 0.075, a)[:2], polar(disc - 0.035, a)[:2], 0.012)
    return turning


# ---------------------------------------------------------------------------------- the other sites


# The course's other gates, from the dock: x, y, height and radius. They keep clear of the patrol that passes behind them.
COURSE = [(1.4, 4.5, 2.2, 0.80), (2.2, 8.5, 2.3, 0.75), (2.9, 13.0, 1.9, 0.70), (3.6, 18.0, 1.2, 0.65)]


def build_flight_range_site():
    """One gate of the course on its pier, not closed yet."""
    part = Part("FlightRangeSite", 22)
    r = floor(part, "FlightRange")
    painted_ring(part, (0, 0), r - 0.08, 0.04, YELLOW_HAZARD)
    facing = (-0.35, -1, 0)  # its axle: the course leads off to the back, a little to the right
    centre = (0, 0.2, 1.22)
    section = [(-0.05, -0.075), (0.05, -0.075), (0.075, -0.04), (0.075, 0.04), (0.05, 0.075), (-0.05, 0.075), (-0.05, 0.02), (-0.05, -0.02)]
    looks = [ARMOR_SMALL, PLAIN_LIGHT, trim("Edge", "Light", 0.7), PLAIN_LIGHT, ARMOR_SMALL, PLAIN, ACCENT, PLAIN]
    a0, a1 = math.radians(-90), math.radians(140)
    part.hoop(centre, 0.98, section, facing, looks, 72, a0, a1, 0.008)
    collar = [(-0.062, -0.09), (0.062, -0.09), (0.092, -0.045), (0.092, 0.045), (0.062, 0.09), (-0.062, 0.09)]
    for k in range(12):
        a = a0 + (a1 - a0) * k / 11
        part.hoop(centre, 0.98, collar, facing, PLAIN if k % 3 else PLAIN_LIGHT, 1, a - 0.03, a + 0.03, 0.008)
    # Bare ribs where the next pieces go.
    for a in (a1 + 0.06, a1 + 0.14, a1 + 0.22):
        part.hoop(centre, 0.98, [(-0.03, -0.05), (0.05, -0.05), (0.05, 0.05), (-0.03, 0.05)], facing, STEEL, 1, a - 0.012, a + 0.012, 0.0)
    for x in (-0.028, 0.046):
        for y in (-0.045, 0.045):
            part.hoop(centre, 0.98, [(x - 0.006, y - 0.006), (x + 0.006, y - 0.006), (x + 0.006, y + 0.006), (x - 0.006, y + 0.006)],
                      facing, STEEL, 6, a1 - 0.02, a1 + 0.24, 0.0)
    # The pier it stands on.
    with part.at((0, 0.2, Z), math.atan2(facing[1], facing[0]) + math.pi / 2):
        part.stack(rectangle(0.86, 0.46, 0.10), [(0.03, 0), (0.0, 0.09), (-0.03, 0.12)], [ARMOR_SMALL, PLAIN_LIGHT], DECK_SMALL, 0.010)
        for s in (-1, 1):
            part.stack([(s * 0.24 + dx, dy) for dx, dy in rectangle(0.16, 0.34, 0.03)], [(0, 0.12), (-0.01, 0.30), (-0.03, 0.34)], [trim("Hatches"), PLAIN_LIGHT],
                       WORKS_SMALL, 0.008)
            with part.detail():
                part.pipe([(s * 0.36, -0.12, 0.10), (s * 0.36, -0.12, 0.26), (s * 0.31, -0.12, 0.26)], 0.018, COPPER)
                part.glow((s * 0.24, -0.171, 0.22), (0.05, 0.004, 0.014), ACCENT)
    # The floor frame of the timekeeper's hut, beside the gate and clear of the way through it.
    hut, turn, w = (-0.94, -0.33), 0.25, 0.19
    with part.at((*hut, Z), turn):
        part.block((0, 0, 0), (0.44, 0.44, 0.05), DARK_PLATES)
        for sx in (-w, w):
            for sy in (-w, w):
                part.beam((sx, sy, 0.05), (sx, sy, 0.62), 0.032, 0.032, STEEL)
        for a, b in (((-w, -w), (w, -w)), ((-w, w), (w, w)), ((-w, -w), (-w, w)), ((w, -w), (w, w))):
            part.beam((*a, 0.61), (*b, 0.61), 0.028, 0.028, STEEL, 0, False)
        half_done_wall(part, (0, w + 0.012, 0.05), (0, -1, 0), 0.38, 0.5, 2, 2, [(0, 0), (1, 0), (0, 1)])
    containers(part, 0.42, -0.95, 0.5, 4)
    containers(part, -0.86, 0.52, 0.8, 3)
    stock = plates(part, -0.25, -0.92, 0.2, 5)
    girders(part, 0.86, -0.18, 1.35, 5, 0.5)
    generator(part, 0.72, 0.72, -0.6)
    cable_drum(part, 0.02, -0.55, 0.5)
    tool_cart(part, -0.45, -0.38, 0.9)
    cable(part, [(0.62, 0.62), (0.42, 0.30), (0.38, 0.05), (0.2, 0.0)])
    floodlight(part, -0.55, -0.62, (0, 0.2), 0.42, 2.2)
    floodlight(part, 0.86, 0.30, (0.1, 0.1), 0.42, 2.2)

    plan = Plan()
    plan.hoop(centre, 0.98, 0.11, facing, 24, a1 + 0.02, a0 + FULL)
    plan.box((*hut, Z + 0.04), (0.46, 0.46, 0.60), turn, 0.94)
    plan.prism((*hut, 0), 10, 0.20, 0.27, 0.68, 0.82)
    # The rest of the course, far out behind the base. Only lines, so the place's own area stays round its platform.
    course = [Vector(centre), *(Vector((x, y, z)) for x, y, z, _ in COURSE)]
    for k, (x, y, z, radius) in enumerate(COURSE):
        way = course[min(k + 2, len(COURSE))] - course[k]
        plan.ring((x, y, z), radius, (way.x, way.y, 0), 0.045, 40)
        plan.ring((x, y, z), radius - 0.085, (way.x, way.y, 0), 0.016, 40)
    turned = Matrix.Rotation(turn, 3, "Z")
    work = []
    for face, heights in (((0, -1), (0.20, 0.43)), ((1, 0), (0.20, 0.43)), ((-1, 0), (0.20, 0.43))):
        side = turned @ Vector((*face, 0)) * 0.25
        work += [((hut[0] + side.x, hut[1] + side.y, z), (0, 0, 1)) for z in heights]
    return site(part, plan, stock, work)


def build_gunnery_range_site():
    """An empty pier with the foot of the firing point, and the first target waiting on the floor."""
    part = Part("GunneryRangeSite", 23)
    r = floor(part, "GunneryRange")
    painted_ring(part, (0, 0), r - 0.07, 0.035, YELLOW_HAZARD)
    with part.at((0.1, 0, 0)):  # the turret's ring
        part.revolve([(0.54, Z), (0.52, 0.10), (0.49, 0.115), (0.42, 0.115), (0.40, 0.10), (0.40, Z)], [trim("Bolted"), PLAIN_LIGHT, DECK_SMALL, PLAIN, DARK],
                     0, FULL, 40, 0.007, closed=False)
        part.revolve([(0.40, Z + 0.002), (0.13, Z + 0.002)], WORKS, 0, FULL, 32, 0, closed=False)
        part.stack((0.13, 20), [(0, Z), (-0.01, 0.12), (-0.03, 0.14)], [DARK_PLATES, PLAIN_LIGHT], WORKS_SMALL, 0.005)
        for k in range(12):
            a = FULL * k / 12
            with part.at(polar(0.47, a, 0.10), a), part.detail():
                part.block((0, 0, 0), (0.09, 0.04, 0.035), PLAIN if k % 3 else YELLOW)
    # The long pier out toward the targets: a deck on a girder.
    a, b = Vector((0.95, 0.11, -0.06)), Vector((2.15, 0.36, -0.06))
    part.beam(a, b, 0.36, 0.09, DECK_SMALL, 0.012)
    part.truss(a + Vector((-0.1, 0, -0.17)), b + Vector((0, 0, -0.17)), 0.20, STEEL)
    way = (b - a).normalized()
    side = way.cross(Vector((0, 0, 1)))
    for s in (-1, 1):
        end = b + way * 0.004
        part.beam(a + side * s * 0.165 + Vector((0, 0, 0.055)), end + side * s * 0.165 + Vector((0, 0, 0.055)), 0.030, 0.035, YELLOW, 0.004)
    with part.detail():
        for k in range(6):
            p = a + (b - a) * ((k + 0.5) / 6) + Vector((0, 0, 0.074))
            part.glow(p + side * 0.165, (0.018, 0.018, 0.010), AMBER)
    painted_line(part, (0.62, 0.04), (0.98, 0.115), 0.05, YELLOW_HAZARD)
    # The magazine, its walls half up.
    with part.at((-0.45, 0.45, Z), 0.2):
        part.block((0, 0, 0), (0.56, 0.40, 0.06), DARK_PLATES)
        part.block((-0.12, 0.02, 0.06), (0.26, 0.30, 0.26), trim("Hatches"), chamfer=0.012)
        for x in (0.08, 0.25):
            for y in (-0.15, 0.17):
                part.beam((x, y, 0.06), (x, y, 0.32), 0.028, 0.028, STEEL)
        part.beam((0.08, -0.15, 0.31), (0.25, -0.15, 0.31), 0.026, 0.026, STEEL)
        part.beam((0.08, 0.17, 0.31), (0.25, 0.17, 0.31), 0.026, 0.026, STEEL)
    # A target, lying on trestles.
    with part.at((-0.62, -0.42, Z)):
        with part.detail(0.8):
            for s in (-0.12, 0.12):
                part.block((s, 0, 0), (0.03, 0.26, 0.06), YELLOW)
        part.revolve([(0.20, 0.062), (0.20, 0.085), (0.16, 0.085), (0.16, 0.062)], [PLAIN_LIGHT, PLAIN, PLAIN_LIGHT, None], 0, FULL, 28, 0.004)
        part.revolve([(0.085, 0.062), (0.085, 0.085), (0.05, 0.085), (0.05, 0.062)], [ACCENT, PLAIN, ACCENT, None], 0, FULL, 20, 0.003)
        for k in range(4):
            a = FULL * k / 4
            part.beam(polar(0.08, a, 0.074), polar(0.165, a, 0.074), 0.014, 0.014, STEEL)
    containers(part, 0.18, -0.90, 0.1, 3)
    stock = plates(part, 0.62, -0.62, -0.7, 5)
    cable_drum(part, -0.18, -0.68, 1.1)
    tool_cart(part, 0.58, 0.52, 0.4)
    generator(part, 0.05, 0.82, 0.1)
    cable(part, [(-0.02, 0.72), (-0.05, 0.55), (0.05, 0.42)])
    floodlight(part, -0.86, 0.02, (0.0, 0.0), 0.40, 1.8)
    floodlight(part, 0.80, 0.42, (0.2, 0.0), 0.40, 1.8)

    plan = Plan()
    plan.prism((0.1, 0, 0), 8, 0.16, 0.08, 0.14, 0.84, edges=FINE)  # the stand that holds it, high enough to be seen whole
    nose = dart(plan, (0.18, 0.0, 0.92), math.atan2(0.18, 1.0), 1.0)
    for x, y, z, q in ((1.95, 0.30, 0.55, 0.30), (2.45, 0.55, 1.06, 0.26), (2.70, 0.28, 0.40, 0.22)):  # three bull's-eyes
        toward = Vector((-0.55, -1.0, 0))
        plan.hoop((x, y, z), q, 0.045, toward, 32)
        plan.hoop((x, y, z), q * 0.60, 0.020, toward, 24, edges=0)
        plan.disc((x, y, z), q * 0.26, toward)
        plan.ring((x, y, z), q * 0.26, toward, LINE, 20)
        shot = Vector((x, y, z)) - nose  # the line of fire: a few dashes
        for k in range(4):
            plan.line([nose + shot * (0.10 + 0.22 * k), nose + shot * (0.22 + 0.22 * k)], LINE)
    store, turn = Vector((-0.45, 0.45, Z + 0.05)), 0.2
    plan.box(store, (0.60, 0.44, 0.34), turn, 0.96)
    turned = Matrix.Rotation(turn, 3, "Z")
    work = [(tuple(store + turned @ Vector(p)), (0, 0, 1)) for p in ((0, -0.24, 0.115), (0, -0.23, 0.23), (0.31, 0, 0.17), (-0.31, 0, 0.17))]
    work += [(tuple(store + turned @ Vector((0, y, 0.35))), tuple(turned @ Vector((0, 1, 0)))) for y in (-0.10, 0.10)]
    return site(part, plan, stock, work)


def dart(plan, at, yaw, length):
    """A Dart as a hologram: its outline in a few flat faces. Returns the point of its nose."""
    turned = Matrix.Translation(Vector(at)) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Scale(length, 4)
    nose, left, right, top, foot, back = [turned @ Vector(p) for p in ((0.50, 0, -0.01), (-0.46, 0.313, -0.02), (-0.46, -0.313, -0.02), (-0.30, 0, 0.085),
                                                                      (-0.30, 0, -0.055), (-0.40, 0, 0.01))]
    plan.add([nose, left, right, top, foot, back], [(0, 3, 1), (0, 2, 3), (0, 1, 4), (0, 4, 2), (1, 3, 5), (3, 2, 5), (4, 1, 5), (2, 4, 5)])
    plan.line([left, nose, right], BOLD)
    return nose


def build_shield_lab_site():
    """Two of the four pylons, the feet of the other two, and the ring on the floor the dome will stand on."""
    part = Part("ShieldLabSite", 24)
    r = floor(part, "ShieldLab", (1.05, 0.70))
    painted_ring(part, (0, 0), r - 0.07, 0.035, YELLOW_HAZARD, steps=56)
    part.revolve([(0.84, Z), (0.82, 0.075), (0.80, 0.085), (0.73, 0.085), (0.71, 0.075), (0.70, Z)], [trim("Vents", "Dark"), PLAIN_LIGHT, PLAIN, PLAIN_LIGHT, DARK],
                 0, FULL, 56, 0.006, closed=False)
    part.revolve([(0.775, 0.0865), (0.755, 0.0865)], ACCENT, 0, FULL, 56, 0, closed=False)
    for k in range(24):
        a = FULL * k / 24
        with part.at(polar(0.765, a, 0.08), a), part.detail():
            part.block((0, 0, 0), (0.13, 0.026, 0.026), COPPER if k % 2 else PLAIN)
    part.stack((0.30, 32), [(0, Z), (-0.015, 0.075), (-0.03, 0.085)], [trim("Bolted"), PLAIN_LIGHT], DECK_SMALL, 0.005)
    part.stack((0.16, 20), [(0, 0.08), (-0.01, 0.12)], [COPPER], WORKS_SMALL, 0.004)
    for k in range(4):
        a = FULL * k / 4 + math.pi / 4
        part.beam(polar(0.29, a, 0.055), polar(0.71, a, 0.055), 0.05, 0.04, DARK, 0.005)

    plan = Plan()
    work = {k: [] for k in range(4)}
    for k, angle in enumerate((45, 135, 225, 315)):
        x, y = polar(1.08, math.radians(angle))[:2]
        yaw = math.radians(angle)
        with part.at((x, y, Z), yaw):
            part.stack(rectangle(0.50, 0.50, 0.09), [(0.02, 0), (0.0, 0.09), (-0.03, 0.12)], [ARMOR_SMALL, PLAIN_LIGHT], DARK_PLATES, 0.010)
            if k == 1:
                shield_pylon(part, 0.12, 0.90, True)
            elif k == 2:
                shield_pylon(part, 0.12, 0.52, False)
            else:
                for sx in (-0.11, 0.11):
                    for sy in (-0.11, 0.11):
                        part.beam((sx, sy, 0.12), (sx, sy, 0.24), 0.022, 0.022, STEEL)
        if k != 1:
            foot = 0.66 if k == 2 else 0.17
            plan.pylon((x, y, foot), 0.27 if k == 2 else 0.36, 0.98, yaw)
            for turn in (-1, 1):  # its two sides toward the camera; the plates stand upright on them
                out = Vector((math.cos(-math.pi / 2 + turn * math.pi / 4), math.sin(-math.pi / 2 + turn * math.pi / 4), 0))
                heights = (0.80,) if k == 2 else (0.36, 0.72)
                work[k] += [((x + out.x * 0.16, y + out.y * 0.16, z), (-out.y, out.x, 0)) for z in heights]
    for k in (0, 3):  # banks of cells that will feed it
        with part.at(polar(1.12, FULL * k / 4 - math.pi / 2 + 0.05, Z), FULL * k / 4 + 0.05):
            for j in range(3):
                part.block((-0.13 + j * 0.13, 0, 0), (0.115, 0.15, 0.20), trim("Fins", "Dark"), chamfer=0.006)
                with part.detail():
                    part.glow((-0.13 + j * 0.13, -0.077, 0.16), (0.05, 0.004, 0.010), ACCENT)
    containers(part, 1.10, -0.42, 1.3, 3)
    containers(part, -0.42, 1.12, 0.1, 2)
    stock = plates(part, 0.42, 0.98, 0.3, 5)
    girders(part, -1.28, -0.10, 1.5, 5, 0.42)
    cable_drum(part, 1.02, 0.12, 0.3)
    tool_cart(part, -0.45, -0.30, 0.8)
    cable(part, [(-0.70, 0.62), (-0.55, 0.42), (-0.30, 0.18)], COPPER)
    cable(part, [(-0.66, -0.66), (-0.40, -0.55), (-0.18, -0.2)], COPPER)
    cable(part, [(0.95, 0.12), (0.72, 0.18), (0.52, 0.06), (0.28, 0.02)])
    floodlight(part, 0.40, -0.98, (0.0, -0.1), 0.40, 2.2)
    floodlight(part, -1.32, 0.35, (-0.4, 0.2), 0.42, 2.2)
    floodlight(part, 1.25, 0.55, (0.3, 0.1), 0.40, 1.8)
    plan.dome((0, 0, 0.09), 0.92, 5, 14)
    return site(part, plan, stock, work[3] + work[2] + work[0])


def shield_pylon(part, z, top, done):
    """A pylon of the shield: a leaning tower with the emitter's coil at its head."""
    h = top - z
    part.stack(rectangle(0.34, 0.34, 0.07), [(0, z), (-0.025, z + h * 0.45), (-0.075, z + h)] if done else [(0, z), (-0.03, z + h)],
               [trim("Hatches"), ARMOR_SMALL] if done else [trim("Hatches")], WORKS_SMALL, 0.008, 0.008)
    for a in range(4):
        with part.at((0, 0, z), a * math.pi / 2):
            part.beam((0.175, 0, 0), (0.175 - h * 0.09, 0, h * 0.96), 0.055, 0.03, PLAIN_LIGHT, 0.005, True, (1, 0, 0))
    if done:
        for k in range(3):
            part.drum((0, 0, top + 0.012 + k * 0.038), 0.092 - k * 0.012, 0.020, COPPER, 20)
            part.drum((0, 0, top + 0.030 + k * 0.038), 0.055, 0.020, DARK, 14)
        with part.detail():
            part.glow((0, 0, top + 0.126), (0.045, 0.045, 0.022), ACCENT)
        part.lamp((0, 0, top + 0.20), 0.8, "Accent", 0.05, (0, 0, -1))
    else:
        with part.detail():
            for sx in (-0.10, 0.10):
                for sy in (-0.10, 0.10):
                    part.beam((sx, sy, top), (sx * 0.9, sy * 0.9, top + 0.14), 0.020, 0.020, STEEL)


TANK = 0.66


TANK_RIBS = (-126, -90, -54)  # where the ribs of the depot's second tank stand, in degrees round it


def build_fuel_depot_site():
    """One of the three tanks in its cradle, the cradles of the other two, and the pumps."""
    part = Part("FuelDepotSite", 25)
    r = floor(part, "FuelDepot")
    painted_ring(part, (0, 0), r - 0.08, 0.04, YELLOW_HAZARD, steps=64)
    plan = Plan()
    x, y = -0.55, 0.45
    cradle(part, x, y, 0.56, True)
    with part.at((x, y, 0.80)):
        part.dome((0, 0, 0), TANK, trim("Edge", "Light", 0.6), 2, 40, -0.17, 0.17)
        part.dome((0, 0, 0), TANK, ARMOR, 8, 40, 0.17, 1.32)
        part.dome((0, 0, 0), TANK, ARMOR, 6, 40, -1.05, -0.17)
        for a in range(8):  # its seams, raised
            b = FULL * a / 8
            way = [Vector((math.cos(b) * math.cos(t), math.sin(b) * math.cos(t), math.sin(t))) * (TANK + 0.006) for t in [k * 0.145 - 1.0 for k in range(16)]]
            across = Vector((-math.sin(b), math.cos(b), 0))
            frames, run = [], 0.0
            for i, p in enumerate(way):
                run += (p - way[i - 1]).length if i else 0
                frames.append((p, across, p.normalized(), run))
            part.sweep(frames, outline(rectangle(0.034, 0.016), PLAIN_LIGHT, 0.003))
        part.revolve([(TANK - 0.01, -0.055), (TANK + 0.035, -0.055), (TANK + 0.05, -0.03), (TANK + 0.05, 0.03), (TANK + 0.035, 0.055), (TANK - 0.01, 0.055)],
                     [PLAIN, PLAIN, trim("Bolted", "Light"), PLAIN, PLAIN, None], 0, FULL, 56, 0.006)
        part.revolve([(TANK + 0.05, -0.012), (TANK + 0.17, -0.012), (TANK + 0.17, 0.004), (TANK + 0.05, 0.004)], [None, PLAIN, DECK_SMALL, None],
                     math.radians(180), math.radians(380), 40, 0.003, ends=PLAIN)
        part.rail([polar(TANK + 0.165, math.radians(180 + 10 * k), 0.004) for k in range(21)], 0.06, 0.13, YELLOW)
        part.stack((0.17, 24), [(0.03, TANK - 0.055), (0.03, TANK - 0.01), (0, TANK), (0, TANK + 0.05), (-0.03, TANK + 0.06)], [DARK, PLAIN_LIGHT, PLAIN, PLAIN], WORKS_SMALL, 0.005)
        with part.detail():
            part.glow((0, 0, TANK + 0.06), (0.03, 0.03, 0.05), AMBER)
            for s in (-0.03, 0.03):  # the ladder up to the walk
                part.beam((s + 0.12, -TANK - 0.10, -0.77), (s + 0.12, -TANK - 0.10, 0.05), 0.010, 0.010, YELLOW, 0, False)
            for k in range(18):
                part.beam((0.09, -TANK - 0.10, -0.74 + k * 0.043), (0.15, -TANK - 0.10, -0.74 + k * 0.043), 0.007, 0.007, YELLOW, 0, False)
    for x, y, posts in ((0.95, 0.30, True), (0.2, -0.85, False)):
        cradle(part, x, y, 0.50, posts)
        plan.ball((x, y, 0.80), 0.60)
    with part.at((0.2, -0.85, 0.80)):  # the nearer tank's first ribs, on their foot, which its plates are welded to
        part.drum((0, 0, Z - 0.80), 0.20, 0.235 - Z, trim("Bolted", "Light"), 24)
        for a in TANK_RIBS:
            b = math.radians(a)
            across, frames, run = Vector((-math.sin(b), math.cos(b), 0)), [], 0.0
            for k in range(21):
                t = math.radians(-75 + 7.5 * k)
                out = Vector((math.cos(b) * math.cos(t), math.sin(b) * math.cos(t), math.sin(t)))
                frames.append((out * 0.585, across, out, run))
                run += 0.585 * math.radians(7.5)
            part.sweep(frames, outline(rectangle(0.05, 0.03), STEEL, 0.004), ends=True)
        part.drum((0, 0, 0.545), 0.19, 0.03, PLAIN_LIGHT, 24)  # the collar that holds them together
    with part.at((1.28, -0.62, Z), -0.55):  # the pumps
        part.block((0, 0, 0), (0.46, 0.26, 0.05), DARK_PLATES)
        for k in range(3):
            part.drum((-0.14 + k * 0.14, 0, 0.05), 0.05, 0.13, trim("Fins", "Dark"), 16)
            part.drum((-0.14 + k * 0.14, 0, 0.18), 0.035, 0.03, PLAIN_LIGHT, 12)
            with part.detail():
                part.glow((-0.14 + k * 0.14, -0.130, 0.022), (0.05, 0.004, 0.012), ACCENT)
    for shift, look in ((0.0, PLAIN_LIGHT), (0.075, COPPER)):  # the pipes that are in already
        part.pipe([(-0.10 + shift, 0.20 - shift, 0.10), (0.28 + shift, -0.02 - shift, 0.10), (0.62, -0.14 - shift, 0.10), (1.12, -0.52 - shift, 0.10)], 0.030, look, 12, 0.10)
    with part.detail():
        for px, py in ((0.12, 0.08), (0.45, -0.10), (0.85, -0.33)):
            part.block((px, py, Z), (0.07, 0.10, 0.045), DARK)
    painted_line(part, (-1.30, -0.98), (-0.40, -1.42), 0.016)
    containers(part, -1.38, -0.55, 0.9, 4)
    containers(part, 0.95, -1.18, 0.6, 2)
    stock = plates(part, -0.78, -0.92, -0.45, 6)
    girders(part, -0.52, -1.32, -0.42, 6, 0.55)
    girders(part, 1.42, 0.62, 1.2, 4, 0.40)
    generator(part, 0.25, 1.32, 0.15)
    cable_drum(part, 0.42, 0.62, 0.4)
    tool_cart(part, -0.25, -0.42, 0.3)
    cable(part, [(0.15, 1.22), (0.10, 0.95), (0.05, 0.75), (-0.05, 0.6)])
    floodlight(part, 0.62, -0.30, (0.3, -0.8), 0.45, 2.6)
    floodlight(part, -1.42, 0.10, (-0.6, -0.4), 0.48, 3.0)
    floodlight(part, 1.50, 0.02, (0.9, 0.2), 0.45, 2.2)
    work = []  # up the front of the nearer tank, ring by ring
    for height, around in ((-8, TANK_RIBS), (15, TANK_RIBS), (38, (-126, -54)), (60, (-90,))):
        for a in around:
            t, b = math.radians(height), math.radians(a)
            work.append((0.2 + 0.61 * math.cos(t) * math.cos(b), -0.85 + 0.61 * math.cos(t) * math.sin(b), 0.80 + 0.61 * math.sin(t)))
    return site(part, plan, stock, work)


def cradle(part, x, y, radius, posts):
    """The stand a tank rests in."""
    with part.at((x, y, 0)):
        part.revolve([(radius + 0.07, Z), (radius + 0.04, 0.10), (radius + 0.01, 0.12), (radius - 0.05, 0.12), (radius - 0.08, Z)],
                     [ARMOR_SMALL, PLAIN_LIGHT, PLAIN, DARK], 0, FULL, 40, 0.007, closed=False)
        for k in range(8):
            a = FULL * (k + 0.5) / 8
            with part.at(polar(radius - 0.01, a, Z), a):
                part.block((0, 0, 0), (0.20, 0.10, 0.12), PLAIN, taper=0.012)
                if posts:
                    part.beam((0.0, 0, 0.10), (0.02, 0, 0.40), 0.05, 0.045, STEEL, 0.005)
                    part.block((-0.02, 0, 0.36), (0.09, 0.10, 0.05), PLAIN_LIGHT, taper=0.006)
        part.stack((0.16, 20), [(0, Z), (-0.01, 0.16), (-0.03, 0.18)], [trim("Vents", "Dark"), PLAIN_LIGHT], WORKS_SMALL, 0.005)


def build_repair_dock_site():
    """The bare gantry over an empty cradle."""
    part = Part("RepairDockSite", 26)
    r = floor(part, "RepairDock")
    painted_ring(part, (0, 0), r - 0.08, 0.04, YELLOW_HAZARD, steps=64)
    half, height, ways = 1.3, 1.15, (-0.25, 0.75)
    for y in ways:
        for x in (-half, half):
            part.block((x, y, Z), (0.34, 0.32, 0.12), ARMOR_SMALL, taper=0.03, chamfer=0.012)
            part.truss((x, y, 0.12), (x, y, height), 0.18, STEEL, 0.18, 0.11)
            part.block((x, y, height - 0.10), (0.25, 0.25, 0.214), PLAIN_LIGHT, chamfer=0.012, cut=0.03)
        part.truss((-half, y, height), (half, y, height), 0.18, STEEL, 0.18, 0.11)
    for x in (-half, -half / 3, half / 3, half):
        part.truss((x, ways[0], height), (x, ways[1], height), 0.13, STEEL, 0.18, 0.12)
    for x in (-half, half):
        with part.detail():
            part.beam((x, ways[0], 0.25), (x, ways[1], 0.95), 0.032, 0.032, STEEL, 0, False)
            part.beam((x, ways[1], 0.25), (x, ways[0], 0.95), 0.032, 0.032, STEEL, 0, False)
    # A walk along the back of the gantry, and the first of its roof.
    part.block((0, ways[1] + 0.17, height - 0.03), (2 * half + 0.2, 0.16, 0.025), DECK_SMALL)
    part.rail([(-half - 0.1, ways[1] + 0.24, height - 0.005), (half + 0.1, ways[1] + 0.24, height - 0.005)], 0.07, 0.13, YELLOW)
    for x in (-1.08, -0.72):
        part.block((x, 0.25, height + 0.10), (0.34, 1.15, 0.045), ARMOR_SMALL, chamfer=0.010)
    for x in (-0.45, 0.45):
        with part.detail():
            part.glow((x, 0.25, height - 0.115), (0.40, 0.05, 0.016), LAMP)
            part.block((x, 0.25, height - 0.101), (0.44, 0.07, 0.040), DARK)
        part.lamp((x, 0.25, height - 0.14), 3.4, "Lamp", 0.16)
    with part.at((0, 0.2, 0)):  # the cradle: a sunk ring with four empty claws
        part.revolve([(0.66, Z), (0.64, 0.085), (0.61, 0.10), (0.53, 0.10), (0.50, 0.085), (0.50, Z)], [trim("Bolted"), PLAIN_LIGHT, DECK_SMALL, PLAIN, DARK],
                     0, FULL, 48, 0.007, closed=False)
        part.revolve([(0.50, Z + 0.002), (0.18, Z + 0.002)], WORKS, 0, FULL, 40, 0, closed=False)
        part.stack((0.18, 24), [(0, Z), (-0.01, 0.12), (-0.03, 0.135)], [DARK_PLATES, PLAIN_LIGHT], WORKS_SMALL, 0.005)
        for k in range(4):
            a = FULL * k / 4 + math.pi / 4
            with part.at(polar(0.42, a, Z), a):
                part.block((0, 0, 0), (0.16, 0.10, 0.10), PLAIN_LIGHT, taper=0.01)
                part.beam((0, 0, 0.09), (-0.13, 0, 0.21), 0.05, 0.05, YELLOW, 0.006)
                part.block((-0.14, 0, 0.20), (0.06, 0.08, 0.025), DARK)
        for k in range(12):
            a = FULL * k / 12
            with part.detail():
                part.glow(polar(0.57, a, 0.101), (0.022, 0.022, 0.006), ACCENT)
    for s in (-1, 1):
        painted_line(part, (s * 0.36, -1.72), (s * 0.36, -0.52), 0.018, YELLOW)
    # Racks of parts along both sides.
    for x, yaw in ((-1.45, 0.25), (1.50, -0.2)):
        with part.at((x, -0.72, Z), math.pi / 2 + yaw):
            for sx in (-0.26, 0.0, 0.26):
                for sy in (-0.07, 0.07):
                    part.beam((sx, sy, 0), (sx, sy, 0.36), 0.016, 0.016, STEEL)
            for z in (0.05, 0.18, 0.31):
                part.block((0, 0, z), (0.56, 0.17, 0.012), DARK)
                with part.detail(0.6):
                    for k in range(5):
                        if part.rng.random() < 0.8:
                            part.block((-0.21 + k * 0.105, 0, z + 0.012), (part.rng.uniform(0.05, 0.09), 0.11, part.rng.uniform(0.03, 0.09)),
                                       part.rng.choice((WORKS_SMALL, YELLOW, PLAIN_LIGHT, COPPER, RIBBED)))
    containers(part, -0.92, -1.22, 0.35, 4)
    containers(part, 0.95, -1.28, -0.4, 3)
    containers(part, 0.55, 1.42, 0.1, 3)
    stock = plates(part, -0.55, 1.40, -0.1, 6)
    girders(part, 1.55, 0.35, 1.5, 6, 0.55)
    generator(part, -1.62, 0.55, 1.5)
    cable_drum(part, 0.88, -0.48, 0.9)
    tool_cart(part, -0.72, -0.42, 0.6)
    tool_cart(part, 0.62, -0.92, -0.4)
    cable(part, [(-1.52, 0.42), (-1.15, 0.30), (-0.85, 0.42), (-0.66, 0.30)])
    cable(part, [(0.86, -0.42), (0.78, -0.15), (0.55, -0.18)], COPPER)
    floodlight(part, -0.95, -0.68, (-0.1, 0.1), 0.45, 2.8)
    floodlight(part, 1.05, -0.62, (0.1, 0.1), 0.45, 2.8)

    plan = Plan()
    plan.box((0, 0.25, height + 0.16), (2.95, 1.3, 0.12), 0, 0.94)
    for side in (-1, 1):
        plan.box((side * (half + 0.19), 0.25, 0.17), (0.12, 1.25, height - 0.05))
        x = side * 0.82
        plan.prism((x, 0.2, 0), 10, 0.17, 0.13, 0.04, 0.24)
        plan.beam((x, 0.2, 0.24), (x - side * 0.08, 0.2, 0.72), 0.10, 0.12)
        plan.beam((x - side * 0.08, 0.2, 0.75), (x - side * 0.46, 0.16, 0.62), 0.08, 0.09)
        plan.beam((x - side * 0.46, 0.16, 0.62), (x - side * 0.50, 0.15, 0.42), 0.05, 0.05)
    # The roof grows on from the two plates that are in, along its front.
    return site(part, plan, stock, grid((-0.36, -0.20, height + 0.29), (1, 0, 0), (0, 1, 0), 5, 2))


# ---------------------------------------------------------------------------------- the Evasion Field

BUNKER = (-2.5, -0.35)


def lane_lamp(part, x, y, height, done=True):
    """One of the two lamps whose beams mark the lane, or only its foot."""
    with part.at((x, y, 0)):
        part.stack((0.17, 20), [(0.02, Z), (0, 0.10), (-0.03, 0.12)], [trim("Bolted"), PLAIN_LIGHT], DARK, 0.005)
        if height > 0.15:
            part.stack((0.115, 20), [(0, 0.115), (-0.015, height * 0.7), (0.0, height)], [trim("Fins", "Dark"), ARMOR_SMALL], WORKS_SMALL, 0.005)
            for k in range(3):
                a = FULL * k / 3 + 0.4
                part.beam(polar(0.15, a, 0.11), polar(0.105, a, height), 0.030, 0.030, PLAIN_LIGHT, 0.004)
        if done:
            part.stack((0.085, 20), [(0, height), (0, height + 0.126)], [ACCENT], None, 0)
            part.stack((0.125, 20), [(0, height + 0.09), (0.01, height + 0.10), (0, height + 0.13)], [DARK, PLAIN_LIGHT], PLAIN_LIGHT, 0.004)
            part.lamp((0, -0.25, height + 0.10), 1.0, "Accent", 0.06, (0, -0.4, -1))


def bunker_floor(part):
    """The arm out to the drones' bunker, and the slab it stands on."""
    x, y = BUNKER
    part.beam((-0.80, -0.10, -0.075), (x + 1.10, y + 0.06, -0.075), 0.44, 0.15, DECK_SMALL, 0.014)
    part.beam((-0.80, -0.10, -0.23), (x + 1.10, y + 0.06, -0.23), 0.24, 0.16, WORKS_SMALL, 0.010)
    with part.at((x, y, 0)):
        part.stack(rectangle(2.36, 1.30, 0.14), [(-0.22, -0.66), (-0.05, -0.36), (-0.05, -0.20), (0.0, -0.18), (0.0, 0.0), (-0.02, Z)],
                   [WORKS, trim("Cells", "Dark"), DARK, trim("Edge"), PLAIN_LIGHT], DECK, 0.010)
        for k in range(9):
            for s in (-1,):
                part.block((-1.04 + k * 0.26, s * 0.655, -0.20), (0.05, 0.05, 0.25), PLAIN if k % 2 else PLAIN_LIGHT)
        for k in range(4):  # a mark before every bay
            painted_line(part, (-0.735 + k * 0.49, -0.56), (-0.735 + k * 0.49, -0.24), 0.014, YELLOW)
        painted_line(part, (-1.02, -0.22), (1.02, -0.22), 0.045, YELLOW_HAZARD, 0.003)


def build_evasion_field_site():
    """The launch platform with one of its lamps' posts up, and the floor and first walls of the drones' bunker."""
    part = Part("EvasionFieldSite", 27)
    r = floor(part, "EvasionField", (0.45,))
    painted_ring(part, (0, 0), r - 0.05, 0.03, YELLOW_HAZARD)
    lane_lamp(part, -0.42, 0.35, 0.42, False)
    lane_lamp(part, 0.42, 0.35, 0.12, False)
    containers(part, 0.36, -0.52, 0.5, 2)
    girders(part, -0.45, -0.42, 0.7, 4, 0.36)
    tool_cart(part, 0.05, 0.10, 0.4)
    floodlight(part, -0.02, -0.55, (0.0, 0.2), 0.34, 1.6)
    bunker_floor(part)
    x, y = BUNKER
    with part.at((x, y, 0)):
        for k in range(5):
            tall = (0.50, 0.50, 0.32, 0.14, 0.14)[k]
            part.stack([(-0.98 + k * 0.49 + dx, -0.02 + dy) for dx, dy in rectangle(0.10, 0.36, 0.02)], [(0, Z), (0, Z + tall)], [PLAIN_LIGHT if k < 2 else PLAIN],
                       DARK, 0.007)
        part.stack([(-0.735 + dx, 0.34 + dy) for dx, dy in rectangle(0.62, 0.48, 0.05)], [(0, Z), (-0.01, 0.40), (-0.04, 0.46)], [trim("Hatches"), PLAIN_LIGHT], ARMOR_SMALL, 0.010)
        half_done_wall(part, (0.32, 0.56, Z), (0, 1, 0), 1.45, 0.46, 5, 2, [(4, 0), (3, 0), (2, 0), (4, 1)])
        containers(part, 0.62, -0.50, 0.05, 3)
        stock = plates(part, 0.10, 0.18, 0.1, 5) + Vector((x, y, 0))
        generator(part, 0.92, 0.22, 1.5)
        cable(part, [(0.86, 0.10), (0.6, -0.02), (0.3, 0.0), (0.15, 0.08)])
        floodlight(part, 0.32, -0.42, (-0.2, 0.2), 0.42, 2.4)
        floodlight(part, -0.98, -0.46, (-0.6, 0.1), 0.42, 2.0)

    plan = Plan()
    plan.prism((-0.42, 0.35, 0), 12, 0.10, 0.12, 0.43, 0.58)
    plan.prism((0.42, 0.35, 0), 12, 0.13, 0.12, 0.13, 0.58)
    for lamp in (-0.42, 0.42):  # the beams that will mark the lane
        plan.prism((lamp, 0.35, 0), 16, 0.055, 0.115, 0.60, 1.75, smooth=True, edges=0)
    for k in range(4):  # the drones' bays, under one long roof
        bay = Vector((x - 0.735 + k * 0.49, y - 0.10, 0.05))
        for s in (-1, 1):
            plan.box(bay + Vector((s * 0.19, 0, 0)), (0.05, 0.06, 0.44))
        plan.box(bay + Vector((0, 0, 0.44)), (0.43, 0.06, 0.06))
    plan.box((x, y + 0.18, 0.60), (2.24, 0.94, 0.13), 0, 0.92, BOLD)
    return site(part, plan, stock, grid((x - 0.70, y - 0.02, 0.74), (1, 0, 0), (0, 1, 0), 5, 2))


def build_evasion_field():
    """The launch platform with the two lamps that mark the lane, and the drones' low bunker on its own arm."""
    part = Part("EvasionField", 11)
    r = floor(part, "EvasionField", (0.45,))
    painted_ring(part, (0, 0), r - 0.05, 0.03)
    painted_ring(part, (0, -0.12), 0.32, 0.014, YELLOW)
    for x in (-0.42, 0.42):
        lane_lamp(part, x, 0.35, 0.42)
    part.block((-0.12, -0.52, Z), (0.40, 0.22, 0.17), trim("Hatches"), 0.05, WORKS_SMALL, 0.01, 0.010)
    with part.detail():
        part.glow((-0.12, -0.633, 0.14), (0.22, 0.004, 0.022), ACCENT, 0.05)
    containers(part, 0.42, -0.50, 0.4, 2)
    bunker_floor(part)
    x, y = BUNKER
    with part.at((x, y, 0)):
        part.stack([(dx, 0.32 + dy) for dx, dy in rectangle(2.10, 0.56, 0.08)], [(0, Z), (-0.01, 0.42), (-0.05, 0.50)], [trim("Hatches"), PLAIN_LIGHT], ARMOR, 0.010)
        # The roof, heavy and slanted toward the bays.
        slope = [(-0.30, 0.50), (-0.22, 0.44), (0.62, 0.44), (0.62, 0.60), (0.10, 0.66), (-0.22, 0.60)]
        frames = [((-1.10, 0, 0), (0, 1, 0), (0, 0, 1), 0.0), ((1.10, 0, 0), (0, 1, 0), (0, 0, 1), 2.2)]
        part.sweep(frames, outline(slope, [DARK, DARK, trim("Edge"), ARMOR, ARMOR, trim("Edge", "Light", 0.7)], 0.010), PLAIN)
        for k in range(5):
            part.stack([(-0.98 + k * 0.49 + dx, -0.04 + dy) for dx, dy in rectangle(0.10, 0.40, 0.02)], [(0, Z), (0, 0.45)], [PLAIN_LIGHT if k % 2 else PLAIN], None, 0.007)
        for k in range(4):
            bay = -0.735 + k * 0.49
            part.block((bay, 0.12, Z), (0.36, 0.05, 0.38), DARK_PLATES)
            with part.detail(1.0):
                part.glow((bay, 0.085, 0.36), (0.30, 0.012, 0.018), ACCENT)
                part.block((bay, 0.06, Z), (0.20, 0.14, 0.05), DARK)
            part.lamp((bay, -0.02, 0.36), 0.8, "Accent", 0.10, (0, -0.4, -1))
        with part.detail():
            for k in range(6):
                part.block((-0.9 + k * 0.36, 0.42, 0.62), (part.rng.uniform(0.10, 0.22), 0.16, part.rng.uniform(0.03, 0.08)), part.rng.choice((WORKS_SMALL, PLAIN, DARK_PLATES)))
    return [part]


# ---------------------------------------------------------------------------------- the builder drone


def build_builder_drone():
    """The small drone that puts the building sites together, its front along Y, and the part it carries before it."""
    drone = Part("Drone", 31)
    drone.stack(rectangle(0.15, 0.20, 0.035), [(-0.02, -0.055), (0.0, -0.035), (0.0, 0.015), (-0.03, 0.045)], [DARK, YELLOW, YELLOW], YELLOW_HAZARD, 0.006)
    drone.block((0, 0.075, 0.035), (0.075, 0.06, 0.030), DARK, chamfer=0.005)
    drone.glow((0, 0.107, 0.045), (0.050, 0.004, 0.012), WINDOW)
    for side in (-1, 1):
        with drone.at((side * 0.125, -0.02, 0)):  # a nozzle pod at each side
            drone.stack((0.045, 14), [(-0.012, -0.05), (0, -0.03), (0, 0.03), (-0.012, 0.045)], [DARK, PLAIN_LIGHT, PLAIN], DARK, 0.004)
            drone.beam((-side * 0.06, 0, 0), (0, 0, 0), 0.022, 0.03, STEEL)
        drone.beam((side * 0.055, 0.09, -0.02), (side * 0.075, 0.15, -0.045), 0.016, 0.016, STEEL)
        drone.beam((side * 0.075, 0.15, -0.045), (side * 0.060, 0.205, -0.03), 0.014, 0.014, DARK)
    drone.glow((0, -0.098, 0.0), (0.05, 0.008, 0.02), LAMP)
    drone.beam((0.03, -0.05, 0.04), (0.03, -0.05, 0.13), 0.007, 0.007, STEEL)
    drone.glow((0.03, -0.05, 0.13), (0.012, 0.012, 0.012), AMBER)
    return [drone, armor_plate("Part")]  # BuilderDrone.prefab finds the plate by this name
