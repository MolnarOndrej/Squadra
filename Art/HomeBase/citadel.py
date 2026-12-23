"""Command: the stepped citadel, its tower with the glazed bridge, and the giant horns that sweep in round it."""

import math

import bpy
from mathutils import Vector

from kit import (ACCENT, AMBER, ARMOR, ARMOR_SMALL, COPPER, DARK, DARK_PLATES, DECK, DECK_SMALL, LAMP, LIGHT, PAINT, PLAIN, PLAIN_LIGHT, STEEL,
                 WINDOW, WORKS, WORKS_SMALL, YELLOW, YELLOW_HAZARD, Part, outline, polygon, rectangle, trim)
from layout import COMMAND, DOCKS, openings
from wheel import ROAD_HALF, lamp_post, mast, polar

FOOT = DOCKS["Command"][2]
SIDES = 12
# The steps: how wide each is across its corners, and how high its roof lies.
STEPS = [(3.05, 0.30), (2.62, 0.62), (2.20, 0.96), (1.82, 1.32), (1.48, 1.70), (1.20, 2.10)]
FRONT = -math.pi / 2


def build_command():
    body = Part("Citadel", 7)
    foundation(body)
    low = 0.0
    for i, (radius, top) in enumerate(STEPS):
        after = STEPS[i + 1][0] if i + 1 < len(STEPS) else 1.02
        terrace(body, i, radius, low, top, after)
        low = top
    tower(body)
    bridge(body)
    entrance(body)
    marks = [pad(body, k, angle) for k, angle in enumerate((math.radians(203), math.radians(-29)))]
    dish = radar()
    return [body, *horns(), dish, *marks]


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
        part.stack((r * 0.40, 24), [(-0.10, -1.85), (0, -1.35)], [DARK_PLATES])
        part.stack((r * 0.22, 16), [(-0.08, -2.35), (0, -1.80)], [WORKS])
        for _ in range(34):
            a, d, drop = part.rng.uniform(math.pi, full), part.rng.uniform(1.4, 2.8), part.rng.uniform(0.12, 0.4)
            with part.at(polar(d, a, -0.95 - drop - part.hair()), a):
                part.block((0, 0, 0), (part.rng.uniform(0.15, 0.4), part.rng.uniform(0.15, 0.4), drop + 0.03), part.rng.choice((WORKS_SMALL, DARK_PLATES)), taper=-0.03)
        mast(part, (0, 0, -2.3), 1.6, part.rng)
        for g in gaps:  # a gate where every road arrives
            for s in (-1, 1):
                with part.at(polar(r - 0.07, g + s * (ROAD_HALF + 0.06) / r, 0), g):
                    part.block((0, 0, 0), (0.16, 0.06, 0.24), PLAIN_LIGHT, taper=0.01)
                    part.glow((0, 0, 0.24), (0.06, 0.025, 0.014), LAMP)
            part.lamp(polar(r + 0.05, g, 0.5), 1.0, "Lamp", 0.08)
            with part.at(polar(r - 0.24, g, 0.002), g):
                part.cap([(-0.022, -0.27, 0), (0.022, -0.27, 0), (0.022, 0.27, 0), (-0.022, 0.27, 0)], (0, 0, 1), YELLOW_HAZARD, (0, 1, 0))


def terrace(part, index, radius, low, top, after):
    """One step: a wall with its plinth, bays and lip, a deck on it, and a small town along that deck."""
    turn = math.pi / SIDES * (index % 2) + math.pi / SIDES
    ground = polygon(radius, SIDES, turn)
    tall = top - low
    band = low + tall * 0.42
    walls = {0: ("Hatches", "Windows"), 1: ("Cells", "Hatches"), 2: ("Hatches", "TallWindows"), 3: ("Vents", "Cells"), 4: ("Hatches", "Windows"),
             5: ("Fins", "Cells")}[index]
    part.stack(ground, [(0.035, low), (0.030, low + 0.045), (0.0, low + 0.055), (0.0, band), (0.018, band + 0.008), (0.018, band + 0.030),
                        (-0.012, band + 0.038), (-0.012, top - 0.085), (0.030, top - 0.075), (0.030, top + 0.012), (0.012, top + 0.035),
                        (-0.022, top + 0.035), (-0.028, top)],
               [DARK, DARK, trim(walls[0]), PLAIN, PLAIN_LIGHT, PLAIN, trim(walls[1], "Dark" if walls[1] == "Cells" else "Armor"), DARK,
                trim("Edge", "Light", 0.7), PLAIN_LIGHT, PLAIN, PLAIN], DECK, 0.006, 0.02)
    apothem = math.cos(math.pi / SIDES)
    side = 2 * radius * math.sin(math.pi / SIDES)
    rng = part.rng
    for k in range(SIDES):  # a bastion at every corner
        a = turn + 2 * math.pi * k / SIDES
        with part.at(polar(radius - 0.02, a, low), a + math.pi / 2):
            w = 0.20 - index * 0.014
            grown = tall + rng.choice((0.05, 0.05, 0.12, 0.18))
            part.stack(rectangle(w, 0.16, 0.035), [(0.02, 0), (0.0, tall * 0.35), (0.0, grown - 0.05), (-0.02, grown)],
                       [DARK_PLATES, ARMOR_SMALL, PLAIN_LIGHT], WORKS_SMALL, 0.007, 0.007)
            with part.detail(0.4):
                if rng.random() < 0.5:
                    part.glow((0, -0.082, tall * 0.62), (0.05, 0.006, 0.018), WINDOW)
                if rng.random() < 0.45:
                    antenna(part, (0, 0, grown), rng.uniform(0.18, 0.5), rng)
        with part.detail(0.5):  # and buttresses up the middle of every wall
            b = a + math.pi / SIDES
            for s in (-0.30, 0.0, 0.30):
                foot = Vector(polar(radius * apothem, b, low)) + Vector((-math.sin(b), math.cos(b), 0)) * (s * side)
                with part.at(foot, b + math.pi / 2):
                    part.block((0, -0.012, 0), (0.045, 0.055, tall - 0.06), PLAIN if s else PLAIN_LIGHT, taper=0.006)
    with part.detail(0.55):
        town(part, index, after, radius * apothem - 0.05, top, rng)


def town(part, index, inner, outer, z, rng):
    """Huts, tanks, vents and masts along a deck between two radii, thinner toward the edge so that people can pass."""
    if index == len(STEPS) - 1:
        inner = 0.98
    width = outer - inner
    around = 2 * math.pi * (inner + 0.1)
    a = 0.0
    while a < 2 * math.pi:
        w = rng.uniform(0.09, 0.26)
        middle = a + w / around * math.pi
        behind = math.sin(middle) > 0.45  # out of sight behind the citadel: fewer, and plain
        ahead = abs((middle - FRONT + math.pi) % (2 * math.pi) - math.pi) < 0.16 and index < 2  # the way to the entrance
        if not ahead and rng.random() < (0.35 if behind else 0.92):
            d = min(rng.uniform(0.10, 0.20), width * 0.62)
            h = rng.uniform(0.07, 0.25) * (1.0 if index < 4 else 0.7)
            with part.at(polar(inner + d / 2 + 0.01, middle, z), middle + math.pi / 2):
                hut(part, w, d, h, rng)
        a += (w + rng.uniform(0.01, 0.08)) / around * 2 * math.pi
    # Lamps low along the parapet, facing in.
    count = 12 if index < 3 else 8
    for k in range(count):
        a = 2 * math.pi * (k + 0.5) / count
        if math.sin(a) > 0.5:
            continue
        with part.at(polar(outer - 0.02, a, z), a + math.pi):
            part.block((0, 0, 0), (0.02, 0.05, 0.03), DARK)
            part.glow((0.011, 0, 0.010), (0.004, 0.036, 0.010), AMBER)
            part.lamp((0.06, 0, 0.06), 0.10, "Lamp", 0.03, (1, 0, -0.6))


def hut(part, w, d, h, rng):
    """One of the small buildings, its front toward -Y."""
    kind = rng.random()
    if kind < 0.12:
        r = min(w, d) * 0.45
        part.drum((0, 0, 0), r, h * 0.7, rng.choice((STEEL, PLAIN, COPPER)), 14)
        part.dome((0, 0, h * 0.7 - 0.004), r - 0.008, STEEL, 3, 14, 0, math.pi / 2, 0.5)
    elif kind < 0.22:
        part.block((0, 0, 0), (w, d, h * 0.5), DARK_PLATES)
        for k in range(max(2, int(w / 0.05))):
            part.block((-w / 2 + (k + 0.5) * 0.05, 0, h * 0.5), (0.022, d * 0.8, h * 0.4), PLAIN)
    else:
        look = rng.choice((trim("Hatches"), trim("Bolted"), ARMOR_SMALL, ARMOR_SMALL, trim("Vents")))
        part.block((0, 0, 0), (w, d, h), look, 0, rng.choice((WORKS_SMALL, DECK_SMALL, PLAIN)), rng.choice((0.0, 0.0, 0.01)))
        if rng.random() < 0.5:
            part.block((rng.uniform(-0.2, 0.2) * w, 0, h), (w * 0.5, d * 0.6, h * rng.uniform(0.2, 0.7)), rng.choice((WORKS_SMALL, PLAIN, DARK_PLATES)))
        if rng.random() < 0.17 and w > 0.12:  # few windows
            part.glow((0, -d / 2 - 0.001, h * 0.55), (w * 0.6, 0.006, 0.014), WINDOW)
        if rng.random() < 0.16:
            antenna(part, (rng.uniform(-0.3, 0.3) * w, 0, h), rng.uniform(0.15, 0.55), rng)


def antenna(part, foot, height, rng):
    x, y, z = foot
    part.beam((x, y, z), (x, y, z + height), 0.012, 0.012, STEEL, 0, False)
    part.block((x, y, z), (0.035, 0.035, height * 0.25), DARK)
    for k in range(rng.choice((1, 2, 3))):
        at, w = z + height * (0.45 + 0.2 * k), 0.035 - k * 0.008
        part.beam((x - w, y, at), (x + w, y, at), 0.006, 0.006, STEEL, 0, False)
    if rng.random() < 0.35:
        part.glow((x, y, z + height), (0.013, 0.013, 0.013), AMBER)


def tower(part):
    """The tower, drawn in at its waist and flaring to carry the bridge, with ribs up its corners."""
    curve = [(1.03, 2.08), (0.88, 2.35), (0.74, 2.70), (0.62, 3.10), (0.545, 3.50), (0.525, 3.80), (0.56, 4.02), (0.62, 4.14)]
    ground = polygon(1.0, SIDES, math.pi / SIDES)
    part.stack(ground, [(r - 1.0, z) for r, z in curve], [ARMOR, ARMOR_SMALL, ARMOR_SMALL, trim("TallWindows"), ARMOR_SMALL, trim("Cells", "Dark"), DARK], None, 0.004, 0.03)
    for z, out in ((2.72, 0.755), (3.14, 0.635), (3.78, 0.545)):  # collars round it
        part.stack(polygon(1.0, SIDES, math.pi / SIDES), [(out - 1.0 - 0.02, z), (out - 0.985, z + 0.008), (out - 0.99, z + 0.05), (out - 1.02, z + 0.06)],
                   [DARK, PLAIN_LIGHT, PLAIN], None, 0.004, 0.02)
    for k in range(SIDES):
        a = math.pi / SIDES + 2 * math.pi * k / SIDES
        heavy = k % 2 == 0
        ahead = Vector((math.cos(a), math.sin(a), 0))
        across = Vector((-math.sin(a), math.cos(a), 0))
        reach = 0.17 if heavy else 0.05
        frames, run, last = [], 0.0, None
        way = [(1.16 if heavy else 1.04, 2.02)] + curve[1:]
        for i in range(len(way)):
            r, z = way[i]
            t = i / (len(way) - 1)
            p = ahead * (r - 0.02) + Vector((0, 0, z))
            before, after = way[max(i - 1, 0)], way[min(i + 1, len(way) - 1)]
            up = (ahead * (after[0] - before[0]) + Vector((0, 0, after[1] - before[1]))).normalized()
            out = across.cross(up)
            out = out if out.dot(ahead) > 0 else -out
            run += (p - last).length if last else 0.0
            last = p
            wide = (0.085 if heavy else 0.040) * (1 - 0.45 * t)
            frames.append((p, -across, out, run, (wide, reach * (1 - 0.6 * t) + 0.02)))
        side = [(-1, -0.4), (1, -0.4), (1, 0.7), (0.55, 1.0), (-0.55, 1.0), (-1, 0.7)]
        part.sweep(frames, outline(side, [None, PLAIN, PLAIN, trim("Edge", "Light", 0.7) if heavy else PLAIN_LIGHT, PLAIN, PLAIN], 0.08))
    with part.detail(0.6):  # a line of windows up the faces toward the front
        for k in range(SIDES):
            a = 2 * math.pi * k / SIDES + 2 * math.pi / SIDES
            if math.sin(a) > 0.3:
                continue
            for (r0, z0), (r1, z1), count in ((curve[1], curve[2], 3), (curve[2], curve[3], 3), (curve[4], curve[5], 2)):
                flat = math.cos(math.pi / SIDES)
                for j in range(count):
                    t = (j + 0.5) / count
                    r, z = (r0 + (r1 - r0) * t) * flat, z0 + (z1 - z0) * t
                    lean = Vector((math.cos(a) * (z1 - z0), math.sin(a) * (z1 - z0), r0 - r1))
                    with part.on_wall(polar(r + 0.001, a, z), lean):
                        part.block((0, -0.032, 0), (0.060, 0.064, 0.010), DARK)
                        for s in (-0.014, 0.014):
                            part.glow((s, -0.0, 0.008), (0.016, 0.046, 0.005), WINDOW)


def bridge(part):
    """The bridge: a ring of slanted windows under a heavy roof, with the hologram's projector in its middle."""
    r, sides = 0.95, 48
    part.stack((r, sides), [(-0.36, 4.06), (-0.20, 4.16), (-0.03, 4.235), (0.03, 4.25), (0.03, 4.285), (0.0, 4.30)],
               [DARK_PLATES, ARMOR_SMALL, PLAIN, trim("Edge", "Light", 0.7), PLAIN_LIGHT], None, 0.006)
    part.stack((r, sides), [(0.07, 4.445), (0.13, 4.455), (0.14, 4.50), (0.08, 4.55), (-0.12, 4.585), (-0.30, 4.60)],
               [DARK, trim("Edge", "Light", 0.7), ARMOR_SMALL, ARMOR_SMALL, DECK_SMALL], WORKS_SMALL, 0.006)
    panes = 24
    for k in range(panes):  # each pane by itself, so that some rooms are brighter than others
        a, b = 2 * math.pi * k / panes, 2 * math.pi * (k + 1) / panes
        part.revolve([(r - 0.02, 4.295), (r + 0.055, 4.45)], WINDOW, a, b, 2, 0, closed=False)
        foot, head = Vector(polar(r + 0.0, a, 4.295)), Vector(polar(r + 0.075, a, 4.455))
        part.beam(foot, head, 0.018, 0.026, PLAIN_LIGHT, 0, False, (math.cos(a), math.sin(a), 0))
    part.revolve([(r - 0.02, 4.365), (r + 0.040, 4.365), (r + 0.045, 4.376), (r - 0.02, 4.376)], [DARK, DARK, DARK, None], 0, 2 * math.pi, sides, 0)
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
            with part.at(polar(0.93, a, 4.563), a):
                if k % 3 == 0:
                    antenna(part, (0, 0, 0), part.rng.uniform(0.16, 0.34), part.rng)
                else:
                    part.block((0, 0, 0), (0.05, 0.07, 0.035), part.rng.choice((WORKS_SMALL, DARK, PLAIN)))
        for k in range(12):
            a = 2 * math.pi * (k + 0.5) / 12
            with part.at(polar(0.60, a, 4.592), a):
                part.block((0, 0, 0), (0.12, 0.09, 0.04), part.rng.choice((WORKS_SMALL, PLAIN, DARK_PLATES)))
    # The galaxy above lights the roof and the horns' tips, the windows what is right under them.
    part.lamp((0, 0, 5.55), 26.0, "Accent", 0.7)
    for k in range(10):
        a = 2 * math.pi * k / 10
        part.lamp(polar(1.22, a, 4.33), 0.9, "Window", 0.12, polar(-1, a, -0.9))


def entrance(part):
    """The great door at the front, lit from inside, at the head of the way between the ramps."""
    apothem = STEPS[0][0] * math.cos(math.pi / SIDES)
    with part.at(polar(apothem, FRONT, 0.0), 0.0):
        part.stack(rectangle(0.98, 0.34, 0.09), [(0.03, 0), (0.0, 0.10), (-0.01, 0.40), (-0.05, 0.47)], [DARK_PLATES, ARMOR_SMALL, PLAIN_LIGHT], DECK_SMALL, 0.008)
        y = -0.176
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


def pad(part, number, angle):
    """A landing pad out over the side on an arm, where shuttles set down."""
    z, reach = 0.66, 3.05
    x, y, _ = polar(reach, angle)
    ahead = Vector((math.cos(angle), math.sin(angle), 0))
    part.beam(Vector((0, 0, z - 0.07)) + ahead * 2.3, Vector((0, 0, z - 0.07)) + ahead * (reach - 0.2), 0.20, 0.11, ARMOR_SMALL, 0.012)
    part.beam(Vector((0, 0, 0.42)) + ahead * 2.55, Vector((0, 0, z - 0.10)) + ahead * (reach - 0.1), 0.07, 0.07, STEEL, 0.008)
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
    mark = bpy.data.objects.new(f"Pad.{number}", None)
    mark.location = (x, y, z)
    bpy.context.scene.collection.objects.link(mark)
    return mark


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
    part.home = polar(1.30, math.radians(-35), STEPS[4][1])
    return part


# Angle at the foot and at the tip, reach at the foot and at the tip, height of the tip, half width, half depth, a ramp?
HORNS = [
    (188, 172, 6.7, 1.75, 4.75, 0.42, 0.40, False), (-27, 8, 6.7, 1.75, 4.75, 0.42, 0.40, False),
    (118, 128, 5.9, 1.9, 3.9, 0.36, 0.34, False), (62, 52, 5.9, 1.9, 3.9, 0.36, 0.34, False),
    (-113, -109, 4.9, 0.72, 4.0, 0.34, 0.16, True), (-62, -67, 4.9, 0.72, 4.0, 0.34, 0.16, True),
]


def horns():
    """Each rises from the rings as a broad blade, turns as it sweeps in toward the tower and ends in a point beside the
    bridge. The front pair climbs the tower itself, as ramps with a line of lamps."""
    return [horn(k, *shape) for k, shape in enumerate(HORNS)]


def horn(number, a0, a1, r0, r1, top, width, depth, ramp):
    part = Part(f"Horn.{number}", 30 + number)

    def station(t):
        """The frame at a share of the way up: its place, across, outward, and how wide and deep the blade is."""
        a = math.radians(a0 + (a1 - a0) * t)
        out = Vector((math.cos(a), math.sin(a), 0))
        reach = r0 - (r0 - r1) * (1 - (1 - t) ** 2.0)
        at = out * reach + Vector((0, 0, -0.12 + (top + 0.12) * t ** 1.9))
        fade = 1 - 0.55 * t if ramp else 1 - t ** 1.7
        return at, Vector((-math.sin(a), math.cos(a), 0)), 0.010 + width * fade, 0.010 + depth * fade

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

    def frames(first, last, stride, grow=0.0, share=1.0):
        picked = list(range(first, last, stride)) + [last]
        return [(line[i][0], -line[i][1], line[i][2], line[i][3], (line[i][4] * share + grow, line[i][5] + grow)) for i in picked]

    # The core, dark, seen between the plates that armor it.
    core = [(-0.86, -0.95), (0.86, -0.95), (0.95, -0.60), (0.95, 0.55), (0.58, 0.93), (-0.58, 0.93), (-0.95, 0.55), (-0.95, -0.60)]
    part.sweep(frames(0, count, 4), outline(core, [None, DARK_PLATES, WORKS_SMALL, DARK, WORKS_SMALL, DARK, WORKS_SMALL, DARK_PLATES], 0.03))
    plate = [(1.0, -0.72), (1.0, 0.60), (0.62, 1.0), (0.24, 1.0)]
    end = count if not ramp else count - 6
    at = 0
    number_of = 0
    total = line[-1][3]
    while at < end - 1:  # plates two abreast with a channel between them, shorter toward the tip
        length = 0.30 + 0.42 * (1 - at / count)
        last = at
        while last < end and line[last][3] - line[at][3] < length:
            last += 1
        light = number_of % 4 == 2
        for flip in (1, -1):
            pts = [(x * flip, y) for x, y in plate]
            pts = pts if flip > 0 else pts[::-1]
            looks = [ARMOR_SMALL, PLAIN_LIGHT if light else PLAIN, trim("Edge", "Light" if light else "Armor", 0.6)]
            part.sweep(frames(at, max(last - 1, at + 1), 2, 0.010), outline(pts, looks if flip > 0 else looks[::-1], 0.035, False), PLAIN)
        at = last
        number_of += 1
    # The channel between them carries pipes, or on a ramp the road with its lamps.
    with part.detail(0.6):
        if ramp:
            part.sweep(frames(0, end, 3, 0.0), outline([(0.20, 0.97), (-0.20, 0.97)], DECK_SMALL, 0, False))
            step = 0
            for i in range(6, end - 4, 4):
                p, side, out, _, w, d = line[i]
                q = line[i + 2][0]
                lift = out * (d * 0.97 + 0.004)
                part.beam(p + lift, q + lift, 0.028, 0.010, WINDOW, 0, True, out)
                if step % 2 == 0:
                    part.lamp(p + out * (d + 0.10), 0.22, "Window", 0.05, -out)
                step += 1
        else:
            for x in (-0.09, 0.0, 0.09):
                way = [line[i][0] - line[i][1] * (x * line[i][4] / width) + line[i][2] * (line[i][5] * 0.95 + 0.008) for i in range(0, count - 14, 4)]
                part.pipe(way, 0.016, STEEL if x else DARK, 6, 0.0)
            for i in range(10, count - 24, 13):  # clamps over the pipes, some with a small light
                p, side, out, _, w, d = line[i]
                ahead = line[i + 1][0] - p
                part.beam(p + out * (d * 0.95 + 0.012) - side * (w * 0.27), p + out * (d * 0.95 + 0.012) + side * (w * 0.27), 0.05, 0.05, PLAIN, 0, False, out)
                if i % 2 == 0:
                    part.glow(p + out * (d * 0.95 + 0.036), (0.022, 0.022, 0.012), AMBER)
    if not ramp:  # its foot: a collar bolted to the frame under it
        a = math.radians(a0)
        with part.at(polar(r0 + 0.02, a, -0.62), a):
            part.stack(rectangle(0.62, 1.06, 0.12), [(-0.06, 0), (0.0, 0.10), (0.0, 0.50), (-0.05, 0.60)], [DARK_PLATES, ARMOR, PLAIN_LIGHT], WORKS_SMALL, 0.012)
            with part.detail():
                for s in (-1, 1):
                    part.block((0.0, s * 0.40, 0.56), (0.30, 0.10, 0.10), PLAIN_LIGHT)
                    part.glow((0.20, s * 0.40, 0.60), (0.03, 0.03, 0.02), AMBER)
    return part
