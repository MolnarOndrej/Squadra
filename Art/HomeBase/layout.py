"""Where everything of the base stands: the wheel's rings, its docks and the roads between them, and the game's view.

X runs right and Y away from the camera, as they arrive in Unity (its X and Z). One unit is about 25 meters: a Dart is
one unit long and a crew member 0.07 tall. The outer ring's middle is the origin and its deck lies at height 0.
"""

import math

RING_OUTER = 10.0
RING_INNER = 8.75
RING_SECTORS = 12

COMMAND = (-1.2, 3.0)
CITADEL_RING = 4.55  # the inner ring's middle, round the citadel
CITADEL_RING_HALF = 0.33

# Where platforms stand: x, y and the platform's radius. Command's platform is the citadel's own foot.
DOCKS = {
    "Command": (COMMAND[0], COMMAND[1], 3.5),
    "EvasionField": (5.2, 11.1, 0.95),
    "Hangar": (3.1, -4.4, 3.0),
    "FlightRange": (-11.8, 4.0, 1.45),
    "GunneryRange": (12.3, 3.6, 1.2),
    "ShieldLab": (-2.6, -5.6, 1.65),
    "FuelDepot": (6.45, 1.7, 1.95),
    "RepairDock": (-6.2, 0.1, 1.95),
    "Free.1": (-6.05, -4.35, 1.05),
    "Free.2": (11.7, -1.5, 1.1),
}

# Straight roads between two docks or points, each stopping at the platforms and rings it meets.
SPOKES = [
    ("Command", "RepairDock"), ("Command", "ShieldLab"), ("Command", "Hangar"), ("Command", "FuelDepot"),
    ("Command", (-9.3, 3.1)), ("Command", (-6.6, 6.6)), ("Command", (4.6, 8.1)), ("Command", (-1.9, 9.2)),
    ("RepairDock", (-9.4, -0.3)), ("ShieldLab", (-4.3, -8.3)), ("ShieldLab", "Hangar"), ("FuelDepot", (9.3, 1.4)),
    ("Hangar", (4.9, -7.9)), ("Free.1", (-7.7, -5.2)), ("Free.1", "ShieldLab"), ("RepairDock", "FuelDepot"),
    ((-9.3, 3.2), "FlightRange"), ((9.3, 2.8), "GunneryRange"), ((9.4, -1.2), "Free.2"), ((4.4, 9.0), "EvasionField"),
]

DECK_HEIGHT = 0.03   # of a platform's floor, which a place's own floor lies on
FLOOR_HEIGHT = 0.034
RIM = 0.13           # how wide a platform's kerb is

# The game's wide view (HomeBaseCamera): where it looks from and at, and its vertical field of view in degrees.
VIEW_AT = (-0.1, 0.0, 0.8)
VIEW_PITCH = 20.0
VIEW_DISTANCE = 26.5
VIEW_FOV = 34.0

# Where the star's light comes from, as the scene's Star Light (SquadraHomeBaseBuilder): the way it shines.
STAR_LIGHT = (0.90, -0.06, -0.42)


def point_of(place):
    return DOCKS[place][:2] if isinstance(place, str) else place


def crossings(a, b, centre, radius):
    """How far along the way from a to b (0 to 1) a circle is entered and left; None when it is missed."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    fx, fy = a[0] - centre[0], a[1] - centre[1]
    p, q = dx * dx + dy * dy, 2 * (fx * dx + fy * dy)
    under = q * q - 4 * p * (fx * fx + fy * fy - radius * radius)
    if under <= 0:
        return None
    root = math.sqrt(under)
    return (-q - root) / (2 * p), (-q + root) / (2 * p)


def road_pieces():
    """The roads cut at everything they run into: (start, end) pairs of points on the ground."""
    for start, end in SPOKES:
        a, b = point_of(start), point_of(end)
        closed = []
        for x, y, r in DOCKS.values():
            closed.append(crossings(a, b, (x, y), r - 0.02))
        # A ring is its outer circle without its inner one.
        for centre, inner, outer in ((COMMAND, CITADEL_RING - CITADEL_RING_HALF, CITADEL_RING + CITADEL_RING_HALF),
                                     ((0, 0), RING_INNER, RING_OUTER)):
            out, into = crossings(a, b, centre, outer - 0.02), crossings(a, b, centre, inner + 0.02)
            if out and into:
                closed += [(out[0], into[0]), (into[1], out[1])]
            else:
                closed.append(out)
        closed = sorted(c for c in closed if c is not None and c[1] > 0 and c[0] < 1)
        at = 0.0
        length = math.dist(a, b)
        for low, high in closed + [(1.0, 1.0)]:
            if (low - at) * length > 0.12:
                yield ((a[0] + (b[0] - a[0]) * at, a[1] + (b[1] - a[1]) * at),
                       (a[0] + (b[0] - a[0]) * low, a[1] + (b[1] - a[1]) * low))
            at = max(at, high)


def openings(centre, radius):
    """The angles at which roads meet a circle, where its kerb leaves a gap."""
    found = []
    for a, b in road_pieces():
        for p in (a, b):
            if abs(math.dist(p, centre) - radius) < 0.06:
                found.append(math.atan2(p[1] - centre[1], p[0] - centre[0]) % (2 * math.pi))
    # Where the citadel's ring runs into a platform it is a road like any other.
    if centre != COMMAND:
        found += meetings(centre, radius, COMMAND, CITADEL_RING)
    return sorted(found)


def meetings(centre, radius, other, reach):
    """The angles on a circle at which another circle crosses it."""
    apart = math.dist(centre, other)
    if not abs(radius - reach) < apart < radius + reach:
        return []
    middle = math.atan2(other[1] - centre[1], other[0] - centre[0])
    half = math.acos((radius ** 2 + apart ** 2 - reach ** 2) / (2 * radius * apart))
    return [(middle - half) % (2 * math.pi), (middle + half) % (2 * math.pi)]


def under_platforms(radius, inside):
    """The arcs of a circle round the citadel that lie under other platforms, <inside> their edge: (middle, half)."""
    found = []
    for name, (x, y, r) in DOCKS.items():
        ends = [] if name == "Command" else meetings(COMMAND, radius, (x, y), r - inside)
        if ends:
            half = abs((ends[1] - ends[0] + math.pi) % (2 * math.pi) - math.pi) / 2
            found.append((math.atan2(y - COMMAND[1], x - COMMAND[0]) % (2 * math.pi), half))
    return found


def arcs_between(gaps, half, a0, a1):
    """What is left of an arc once a gap of <half> to each side is taken out at every angle of <gaps>."""
    left = [(a0, a1)]
    for gap in gaps:
        for turn in (-2 * math.pi, 0.0, 2 * math.pi):
            low, high = gap + turn - half, gap + turn + half
            left = [piece for p, q in left for piece in ((p, min(q, low)), (max(p, high), q)) if piece[1] - piece[0] > 1e-3]
    return left
