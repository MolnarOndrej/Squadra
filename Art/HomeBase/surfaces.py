"""The base's surfaces: tiling plates, decks, machinery and strips of trim, each modeled as a height and turned into maps.

    python Art/HomeBase/surfaces.py [--preview <folder>]

Every surface is a height field in the base's units, drawn part by part: panels with their seams and fasteners, vents,
pipes, boxes, windows. The maps follow from the height alone (normal, cavity, worn edges), so nothing is painted or
generated. Written as sheets that Unity cuts into texture arrays (HomeBaseHull.shader reads them):

    HullShape.png   RG normal, B cavity, A worn edges
    HullTone.png    R tone of the panel, G gloss, B grime, A light (windows)

The kit (kit.py) lays its parts out in units, so one tile is TILE units wide everywhere, and a strip of trim is found by
its name in TRIMS.
"""

import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
TEXTURES = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Models", "HomeBase", "Textures")

TILE = 2.0        # units one tile covers
SHAPE_SIZE = 2048  # pixels of a tile in HullShape
TONE_SIZE = 1024   # and in HullTone
SHEET = (3, 2)     # tiles across and down a sheet

# The surfaces, in the order of the texture array.
SURFACES = ["Plating", "Deck", "Machinery", "Trim", "Ribbed", "Plain"]

# The strips of the Trim surface, from its foot up: name and height in units.
_STRIPS = [("Vents", 0.16), ("Pipes", 0.22), ("Windows", 0.10), ("Bolted", 0.12), ("Hazard", 0.08), ("Hatches", 0.30),
           ("Cells", 0.30), ("Fins", 0.20), ("TallWindows", 0.20), ("Solar", 0.09), ("Room", 0.05), ("Edge", 0.18)]
TRIMS = {}
_at = 0.0
for _name, _height in _STRIPS:
    TRIMS[_name] = (_at, _height)
    _at += _height
assert abs(_at - TILE) < 1e-6, _at


class Surface:
    """One tile: its height in units and what comes with it, on a grid that wraps round at the edges."""

    def __init__(self, seed, size=SHAPE_SIZE):
        self.size = size
        self.unit = size / TILE  # pixels a unit
        self.rng = np.random.default_rng(seed)
        self.height = np.zeros((size, size), np.float32)
        self.tone = np.full((size, size), 0.5, np.float32)
        self.gloss = np.full((size, size), 0.5, np.float32)
        self.light = np.zeros((size, size), np.float32)

    # ------------------------------------------------------------------ drawing, in units, x across and y up

    def window(self, x0, y0, x1, y1):
        """The pixels of a rectangle as slices, and their middles in units."""
        a, b = int(round(x0 * self.unit)), int(round(x1 * self.unit))
        c, d = int(round(y0 * self.unit)), int(round(y1 * self.unit))
        a, c = max(a, 0), max(c, 0)
        b, d = min(b, self.size), min(d, self.size)
        xs = (np.arange(a, b) + 0.5) / self.unit
        ys = (np.arange(c, d) + 0.5) / self.unit
        return (slice(c, d), slice(a, b)), xs[None, :], ys[:, None]

    def inside(self, x0, y0, x1, y1, cut=0.0):
        """How deep each pixel lies inside a rectangle whose corners are cut off at 45 degrees, in units."""
        where, xs, ys = self.window(x0, y0, x1, y1)
        dx = np.minimum(xs - x0, x1 - xs)
        dy = np.minimum(ys - y0, y1 - ys)
        depth = np.minimum(dx, dy)
        if cut > 0:
            depth = np.minimum(depth, (dx + dy - cut) * 0.7071)
        return where, depth

    def panel(self, x0, y0, x1, y1, seam=0.010, depth=0.010, bevel=0.005, lift=0.0, cut=0.0, tone=None):
        """A plate with a seam all round it, half of the seam on this side."""
        where, d = self.inside(x0, y0, x1, y1, cut)
        rise = smooth(d, seam * 0.5, seam * 0.5 + bevel)
        self.height[where] += (lift + depth) * rise - depth
        if tone is not None:
            self.tone[where] = np.where(d > seam * 0.5, tone, self.tone[where])
            self.gloss[where] = np.where(d > seam * 0.5, self.rng.uniform(0.35, 0.65), 0.25)

    def step(self, x0, y0, x1, y1, lift, bevel=0.005, cut=0.0, tone=None):
        """Raises (or sinks) a rectangle by <lift>, with sloped sides."""
        where, d = self.inside(x0, y0, x1, y1, cut)
        rise = smooth(d, 0.0, bevel)
        self.height[where] += lift * rise
        if tone is not None:
            self.tone[where] += (tone - self.tone[where]) * rise

    def disc(self, x, y, r, lift, bevel=0.003, tone=None):
        m = r + 0.01
        where, xs, ys = self.window(x - m, y - m, x + m, y + m)
        d = r - np.sqrt((xs - x) ** 2 + (ys - y) ** 2)
        rise = smooth(d, 0.0, bevel)
        self.height[where] += lift * rise
        if tone is not None:
            self.tone[where] += (tone - self.tone[where]) * rise

    def screw(self, x, y, r=0.0075):
        self.disc(x, y, r * 1.5, -0.003)
        self.disc(x, y, r, 0.006, 0.0025, 0.62)

    def slots(self, x0, y0, x1, y1, count, share=0.5, depth=0.014, across=True):
        """A row of slots cut into a rectangle, lying across it or standing."""
        length = (y1 - y0) if across else (x1 - x0)
        pitch = length / count
        for i in range(count):
            a = (i + 0.5 - share * 0.5) * pitch
            b = (i + 0.5 + share * 0.5) * pitch
            if across:
                self.step(x0, y0 + a, x1, y0 + b, -depth, min(0.004, pitch * share * 0.3), 0.0, 0.18)
            else:
                self.step(x0 + a, y0, x0 + b, y1, -depth, min(0.004, pitch * share * 0.3), 0.0, 0.18)

    def tube(self, x0, y0, x1, y1, r, base=0.0):
        """A half round pipe lying along x or y."""
        along_x = (x1 - x0) >= (y1 - y0)
        where, xs, ys = self.window(x0, y0, x1, y1)
        off = (ys - (y0 + y1) / 2) if along_x else (xs - (x0 + x1) / 2)
        off = np.broadcast_to(off, (ys.shape[0], xs.shape[1]))
        h = base + np.sqrt(np.maximum(r * r - off * off, 0.0))
        self.height[where] = np.where(np.abs(off) < r, np.maximum(self.height[where], h), self.height[where])

    def pane(self, x0, y0, x1, y1, brightness, depth=0.008):
        """A window: a sunk pane that may be lit."""
        self.step(x0 - 0.004, y0 - 0.004, x1 + 0.004, y1 + 0.004, -depth, 0.004, 0.0, 0.1)
        where, d = self.inside(x0, y0, x1, y1)
        lit = smooth(d, 0.0, 0.003)
        self.light[where] = np.maximum(self.light[where], brightness * lit)
        self.gloss[where] = np.where(d > 0, 0.95, self.gloss[where])

    # ------------------------------------------------------------------ the maps

    def maps(self, wear=1.0, grime=1.0, stretch=(0.16, 1.0)):
        h = self.height
        px = 1.0 / self.unit
        gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * px)
        gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * px)
        length = np.sqrt(gx * gx + gy * gy + 1.0)
        nx, ny = -gx / length, -gy / length

        near, wide = blur(h, 0.008 * self.unit), blur(h, 0.030 * self.unit)
        cavity = 1.0 - np.clip((near - h) / 0.006, 0, 1) * 0.55 - np.clip((wide - h) / 0.014, 0, 1) * 0.45
        patches = noise(self.size, 2.2, self.rng)
        ragged = noise(self.size, 0.9, self.rng)
        edge = np.clip((h - near) / 0.0028, 0, 1)
        edge = np.clip(edge * (0.55 + 0.9 * patches) * wear, 0, 1)
        # A few scuffs away from the edges, where the plates are touched most.
        scuffs = np.clip((ragged - 0.70) * 5.0, 0, 1) * np.clip((patches - 0.52) * 4.0, 0, 1) * 0.5 * wear
        edge = np.maximum(edge, scuffs)

        # Streaks run down a wall; on a deck there is no down, only stains.
        streaks = noise(self.size, 1.7, self.rng, stretch)
        dirt = np.clip((1.0 - cavity) * 0.55 + (streaks - 0.45) * 1.0 + (patches - 0.5) * 0.6, 0, 1) * grime
        gloss = np.clip(self.gloss + (ragged - 0.5) * 0.22 - dirt * 0.25, 0, 1)
        shape = np.stack([nx * 0.5 + 0.5, ny * 0.5 + 0.5, cavity, edge], -1)
        tone = np.stack([np.clip(self.tone, 0, 1), gloss, dirt, np.clip(self.light, 0, 1)], -1)
        return shape, tone


def smooth(x, a, b):
    t = np.clip((x - a) / max(b - a, 1e-6), 0, 1)
    return t * t * (3 - 2 * t)


def blur(a, sigma):
    """A Gaussian blur that wraps round."""
    fy = np.fft.fftfreq(a.shape[0])[:, None]
    fx = np.fft.rfftfreq(a.shape[1])[None, :]
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (np.pi * sigma) ** 2 * (fx * fx + fy * fy)), a.shape).astype(np.float32)


def noise(size, power, rng, stretch=(1.0, 1.0)):
    """Cloudy noise that wraps round, 0 to 1 with its middle at a half: the higher <power>, the softer."""
    fy = np.fft.fftfreq(size)[:, None] * size * stretch[1]
    fx = np.fft.rfftfreq(size)[None, :] * size * stretch[0]
    f = np.sqrt(fx * fx + fy * fy)
    f[0, 0] = 1.0
    amplitude = 1.0 / np.maximum(f, 2.0) ** power
    amplitude[0, 0] = 0.0
    phase = rng.uniform(0, 2 * np.pi, amplitude.shape)
    field = np.fft.irfft2(amplitude * np.exp(1j * phase), (size, size))
    field = field / field.std()
    return (0.5 + 0.5 * np.tanh(field * 0.62)).astype(np.float32)


def divide(rng, x0, y0, x1, y1, least, most, square=0.55):
    """Cuts a rectangle again and again into panels no wider than <most> and no narrower than <least>."""
    w, h = x1 - x0, y1 - y0
    stop = w <= most and h <= most and rng.random() < 0.72
    can_x, can_y = w >= 2 * least, h >= 2 * least
    if stop or not (can_x or can_y):
        yield x0, y0, x1, y1
        return
    across = can_x and (not can_y or w / h > 1 / square or (h / w <= 1 / square and rng.random() < 0.5))
    length = w if across else h
    grid = least / 2
    cut = np.clip(round(length * rng.choice((0.33, 0.5, 0.5, 0.62)) / grid) * grid, least, length - least)
    if across:
        yield from divide(rng, x0, y0, x0 + cut, y1, least, most, square)
        yield from divide(rng, x0 + cut, y0, x1, y1, least, most, square)
    else:
        yield from divide(rng, x0, y0, x1, y0 + cut, least, most, square)
        yield from divide(rng, x0, y0 + cut, x1, y1, least, most, square)


# ---------------------------------------------------------------------------------- the surfaces


def plating():
    """Armor: large calm plates, some with a second plate, a hatch or a vent, fastened at their corners."""
    s = Surface(11)
    rng = s.rng
    for x0, y0, x1, y1 in divide(rng, 0, 0, TILE, TILE, 0.25, 0.75):
        w, h = x1 - x0, y1 - y0
        cut = rng.choice((0.0, 0.0, 0.05)) if min(w, h) > 0.3 else 0.0
        s.panel(x0, y0, x1, y1, 0.011, 0.011, 0.005, rng.uniform(-0.002, 0.004), cut, rng.uniform(0.25, 0.75))
        kind = rng.random()
        m = 0.03
        if min(w, h) > 0.2:
            for x in (x0 + m, x1 - m):
                for y in (y0 + m, y1 - m):
                    if cut == 0:
                        s.screw(x, y)
        if kind < 0.24 and min(w, h) > 0.24:  # a second plate on it
            i = rng.uniform(0.05, 0.08)
            s.step(x0 + i, y0 + i, x1 - i, y1 - i, 0.005, 0.004, 0.04)
        elif kind < 0.36 and w > 0.3:  # a vent
            cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
            a, b = min(w * 0.3, 0.16), min(h * 0.22, 0.07)
            s.step(cx - a - 0.012, cy - b - 0.012, cx + a + 0.012, cy + b + 0.012, 0.004, 0.003)
            s.slots(cx - a, cy - b, cx + a, cy + b, max(2, int(b * 2 / 0.026)))
        elif kind < 0.46 and min(w, h) > 0.24:  # a round hatch
            cx, cy = x0 + w * rng.uniform(0.35, 0.65), y0 + h * rng.uniform(0.35, 0.65)
            r = min(0.07, min(w, h) * 0.25)
            s.disc(cx, cy, r, -0.006, 0.003)
            s.disc(cx, cy, r - 0.009, 0.007, 0.003, rng.uniform(0.35, 0.7))
        elif kind < 0.62:  # a fine line dividing it
            if w > h:
                s.step(x0 + w * 0.5 - 0.003, y0 + 0.02, x0 + w * 0.5 + 0.003, y1 - 0.02, -0.006, 0.002)
            else:
                s.step(x0 + 0.02, y0 + h * 0.5 - 0.003, x1 - 0.02, y0 + h * 0.5 + 0.003, -0.006, 0.002)
    return s.maps(1.0, 0.9)


def deck():
    """A deck to walk and drive on: even plates, some ribbed for grip, some grating, with rings to tie things down."""
    s = Surface(12)
    rng = s.rng
    step = 0.25
    count = int(TILE / step)
    taken = np.zeros((count, count), bool)
    for j in range(count):
        for i in range(count):
            if taken[j, i]:
                continue
            w = 2 if i + 1 < count and not taken[j, i + 1] and rng.random() < 0.6 else 1
            h = 2 if j + 1 < count and not taken[j + 1, i:i + w].any() and rng.random() < 0.5 else 1
            taken[j:j + h, i:i + w] = True
            x0, y0, x1, y1 = i * step, j * step, (i + w) * step, (j + h) * step
            s.panel(x0, y0, x1, y1, 0.010, 0.009, 0.004, rng.uniform(-0.0015, 0.0015), 0.0, rng.uniform(0.32, 0.68))
            kind = rng.random()
            if kind < 0.09:  # grating
                s.slots(x0 + 0.03, y0 + 0.03, x1 - 0.03, y1 - 0.03, int((h * step - 0.06) / 0.022), 0.55, 0.012)
            elif kind < 0.30:  # ribbed for grip
                rows = int((h * step - 0.06) / 0.031)
                for k in range(rows):
                    y = y0 + 0.03 + (k + 0.5) * (h * step - 0.06) / rows
                    s.step(x0 + 0.03, y - 0.005, x1 - 0.03, y + 0.005, 0.003, 0.004)
            elif kind < 0.42:  # somewhere to tie down
                cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
                s.disc(cx, cy, 0.022, -0.010, 0.003, 0.2)
                s.step(cx - 0.018, cy - 0.004, cx + 0.018, cy + 0.004, 0.010, 0.003)
            for x in (x0 + 0.018, x1 - 0.018):
                for y in (y0 + 0.018, y1 - 0.018):
                    s.disc(x, y, 0.005, -0.004, 0.002, 0.3)
    return s.maps(0.9, 1.0, (1.0, 1.0))


def box_of(s, rng, x0, y0, x1, y1, lift):
    """One piece of machinery filling a rectangle."""
    w, h = x1 - x0, y1 - y0
    g = 0.006
    x0, y0, x1, y1 = x0 + g, y0 + g, x1 - g, y1 - g
    tone = rng.uniform(0.2, 0.8)
    kind = rng.random()
    if kind < 0.20 and max(w, h) > 0.1:  # pipes
        s.step(x0, y0, x1, y1, lift * 0.3, 0.006, 0.0, tone * 0.6)
        across = w >= h
        width = (h if across else w) - 2 * g
        count = max(1, int(width / 0.034))
        r = width / count * 0.42
        for k in range(count):
            c = (k + 0.5) * width / count
            if across:
                s.tube(x0, y0 + c - r, x1, y0 + c + r, r, lift * 0.3)
            else:
                s.tube(x0 + c - r, y0, x0 + c + r, y1, r, lift * 0.3)
        for k in range(1, 3):  # clamps round them
            if across:
                c = x0 + (x1 - x0) * k / 3
                s.step(c - 0.008, y0, c + 0.008, y1, 0.008, 0.003, 0.0, 0.7)
            else:
                c = y0 + (y1 - y0) * k / 3
                s.step(x0, c - 0.008, x1, c + 0.008, 0.008, 0.003, 0.0, 0.7)
        return
    s.step(x0, y0, x1, y1, lift, 0.010, min(w, h) * rng.choice((0.0, 0.18)), tone)
    m = 0.014
    if kind < 0.45 and min(w, h) > 0.07:
        length = h - 2 * g - 2 * m
        s.slots(x0 + m, y0 + m, x1 - m, y1 - m, max(2, int(length / 0.02)), 0.5, 0.010)
    elif kind < 0.62 and min(w, h) > 0.09:
        s.step(x0 + m, y0 + m, x1 - m, y1 - m, -0.012, 0.005, 0.02, 0.25)
        s.disc((x0 + x1) / 2, (y0 + y1) / 2, min(w, h) * 0.22, 0.014, 0.006, 0.6)
    elif kind < 0.8 and min(w, h) > 0.07:
        s.step(x0 + m, y0 + m, x1 - m, y1 - m, 0.007, 0.004, 0.012, tone * 0.8 + 0.15)
        s.screw(x0 + m * 0.8, y0 + m * 0.8, 0.005)
        s.screw(x1 - m * 0.8, y1 - m * 0.8, 0.005)


def machinery():
    """The works under the armor: boxes, pipes, vents and tanks packed close, deep and high."""
    s = Surface(13)
    rng = s.rng
    s.tone[:] = 0.15
    for x0, y0, x1, y1 in divide(rng, 0, 0, TILE, TILE, 0.09, 0.34, 0.4):
        box_of(s, rng, x0, y0, x1, y1, rng.choice((0.008, 0.018, 0.028, 0.04)))
        if rng.random() < 0.04:
            cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
            s.pane(cx - 0.012, cy - 0.006, cx + 0.012, cy + 0.006, rng.uniform(0.5, 1.0), 0.003)
    return s.maps(1.0, 1.2)


def trim():
    """Strips that run along edges, walls and rims, one above the other (TRIMS)."""
    s = Surface(14)
    rng = s.rng

    def rows(name):
        low, height = TRIMS[name]
        s.panel(0, low, TILE, low + height, 0.008, 0.008, 0.004, 0.0, 0.0, 0.5)
        return low, low + height

    def spans(widths, gap=0.0):
        """Cuts the strip's length into pieces picked from <widths>."""
        x, cuts = 0.0, []
        while x < TILE - 1e-6:
            w = float(rng.choice(widths))
            if TILE - x - w < min(widths):
                w = TILE - x
            cuts.append((x + gap, x + w - gap))
            x += w
        return cuts

    a, b = rows("Vents")
    for x0, x1 in spans((0.25, 0.5)):
        s.panel(x0, a, x1, b, 0.008, 0.008, 0.004, 0.0, 0.0, rng.uniform(0.35, 0.65))
        s.slots(x0 + 0.02, a + 0.028, x1 - 0.02, b - 0.028, int((x1 - x0 - 0.04) / 0.024), 0.5, 0.016, False)

    a, b = rows("Pipes")
    s.step(0, a + 0.012, TILE, b - 0.012, -0.026, 0.006, 0.0, 0.15)
    for at, r in ((0.045, 0.020), (0.095, 0.026), (0.140, 0.014), (0.176, 0.016)):
        s.tube(0, a + at - r, TILE, a + at + r, r, -0.022)
    for x0, x1 in spans((0.25, 0.25, 0.5)):
        s.step(x0, a + 0.010, x0 + 0.030, b - 0.010, 0.030, 0.004, 0.0, rng.uniform(0.5, 0.8))
        if rng.random() < 0.4:
            s.step(x0 + 0.07, a + 0.03, x0 + 0.07 + rng.uniform(0.06, 0.12), a + 0.12, 0.026, 0.006, 0.01, rng.uniform(0.3, 0.7))

    a, b = rows("Windows")
    for x0, x1 in spans((0.25, 0.5, 0.75)):
        lit = rng.random() < 0.62
        if not lit:
            s.step(x0 + 0.02, a + 0.025, x1 - 0.02, b - 0.025, 0.005, 0.004, 0.012, rng.uniform(0.35, 0.6))
            continue
        count = int((x1 - x0 - 0.04) / 0.05)
        for k in range(count):
            x = x0 + 0.02 + (k + 0.5) * (x1 - x0 - 0.04) / count
            s.pane(x - 0.017, a + 0.034, x + 0.017, b - 0.034, rng.uniform(0.55, 1.0) if rng.random() < 0.85 else 0.05)

    a, b = rows("Bolted")
    for x0, x1 in spans((0.5, 0.25, 0.375)):
        s.panel(x0, a, x1, b, 0.008, 0.009, 0.004, rng.uniform(0, 0.003), 0.0, rng.uniform(0.35, 0.7))
        for x in np.arange(x0 + 0.03, x1 - 0.02, 0.0625):
            s.screw(x, a + 0.022, 0.006)
            s.screw(x, b - 0.022, 0.006)

    a, b = rows("Hazard")
    where, xs, ys = s.window(0, a + 0.010, TILE, b - 0.010)
    stripes = np.mod(xs + ys, 0.0625) < 0.031
    s.tone[where] = np.where(stripes, 1.0, 0.0)

    a, b = rows("Hatches")
    for x0, x1 in spans((0.25, 0.5, 0.375)):
        s.panel(x0, a, x1, b, 0.010, 0.012, 0.005, rng.uniform(0, 0.004), 0.03, rng.uniform(0.25, 0.75))
        kind = rng.random()
        if kind < 0.35:
            s.step(x0 + 0.045, a + 0.045, x1 - 0.045, b - 0.045, 0.010, 0.005, 0.03, rng.uniform(0.4, 0.8))
            s.step(x0 + 0.07, a + 0.135, x0 + 0.085, b - 0.135 + 0.03, 0.008, 0.003, 0.0, 0.8)
        elif kind < 0.65:
            s.slots(x0 + 0.045, a + 0.06, x1 - 0.045, a + 0.15, 4, 0.5, 0.014)
        elif kind < 0.8:
            box_of(s, rng, x0 + 0.05, a + 0.05, x1 - 0.05, b - 0.05, 0.02)

    a, b = rows("Cells")
    for x0, x1 in spans((0.25, 0.25, 0.375)):  # recesses with machinery in them, between ribs
        s.step(x0 + 0.022, a + 0.022, x1 - 0.022, b - 0.022, -0.045, 0.010, 0.03, 0.1)
        for box in divide(rng, x0 + 0.035, a + 0.035, x1 - 0.035, b - 0.035, 0.05, 0.12, 0.4):
            if rng.random() < 0.8:
                box_of(s, rng, *box, rng.uniform(0.008, 0.03))
        if rng.random() < 0.35:
            s.pane(x0 + 0.06, b - 0.07, x0 + 0.1, b - 0.058, 0.9, 0.003)

    a, b = rows("Fins")
    for x0, x1 in spans((0.5, 0.75)):
        s.slots(x0 + 0.02, a + 0.016, x1 - 0.02, b - 0.016, int((x1 - x0 - 0.04) / 0.018), 0.55, 0.022, False)

    a, b = rows("TallWindows")
    for x0, x1 in spans((0.375, 0.5, 0.25)):
        count = max(1, int((x1 - x0 - 0.05) / 0.042))
        lit = rng.random() < 0.7
        for k in range(count):
            x = x0 + 0.025 + (k + 0.5) * (x1 - x0 - 0.05) / count
            for low, high in ((a + 0.026, a + 0.092), (a + 0.108, b - 0.026)):
                s.pane(x - 0.014, low, x + 0.014, high, rng.uniform(0.4, 1.0) if lit and rng.random() < 0.75 else 0.03)

    # Two strips drawn further down took the place of one that is gone. What it drew from the dice is still drawn, so that
    # the strips after it stay as they were.
    rows("Solar")
    spans((0.25, 0.375))
    a, b = rows("Edge")  # a plain armored lip, its plates long
    for x0, x1 in spans((0.5, 1.0)):
        s.panel(x0, a, x1, b, 0.010, 0.011, 0.005, 0.0, 0.0, rng.uniform(0.4, 0.65))
        s.step(x0 + 0.03, a + 0.055, x1 - 0.03, a + 0.063, -0.006, 0.002)
    solar(s)
    room(s)
    shape, tone = s.maps(1.0, 0.9)
    for name in ("Solar", "Room"):  # nobody's boots and no dust get to these two
        where, xs, _ = s.window(0, TRIMS[name][0], TILE, sum(TRIMS[name]))
        tone[where + (1,)] = s.gloss[where]
        tone[where + (2,)] = 0.0
        shape[where + (3,)] = 0.0
        if name == "Solar":  # the pale leads between the cells, broader between strings of eight
            down = np.arange(xs.shape[1]) % (CELL * 8)
            up = np.arange(shape[where].shape[0])[:, None] % CELL
            shape[where + (3,)] = np.maximum(np.where((down % CELL == 0) | (up == 0), 0.22, 0.0), np.where(down < 2, 0.42, 0.0))
    return shape, tone


CELL = 16  # pixels of HullShape a solar cell is wide


def solar(s):
    """Solar cells, six in a row across the strip. No two shine quite alike, and every string of eight lies a little
    differently, so a low light runs along them in glints."""
    rng = np.random.default_rng(21)
    (rows, _), _, _ = s.window(0, TRIMS["Solar"][0], TILE, sum(TRIMS["Solar"]))
    for i in range(s.size // CELL):
        if i % 8 == 0:
            string = rng.uniform(-0.035, 0.035, 2)
        for low in range(rows.start, rows.stop, CELL):
            high = min(low + CELL, rows.stop)
            where = slice(low, high), slice(i * CELL, (i + 1) * CELL)
            lean = string + rng.uniform(-0.018, 0.018, 2)
            across, up = np.arange(CELL)[None, :] - CELL / 2, np.arange(high - low)[:, None] - CELL / 2
            s.height[where] = (across * lean[0] + up * lean[1]) / s.unit
            s.tone[where] = rng.uniform(0.30, 0.70)
            s.gloss[where] = rng.uniform(0.80, 1.0)


def room(s):
    """The smooth panels inside a room, for walls and floors alike: a joint now and then, and a line along both edges."""
    rng = np.random.default_rng(22)
    low, height = TRIMS["Room"]
    where, _, _ = s.window(0, low, TILE, low + height)
    s.height[where], s.gloss[where] = 0.0, 0.55
    for x in np.arange(0, TILE, 0.0625):
        s.panel(x, low, x + 0.0625, low + height, 0.0020, 0.0005, 0.0010)
        panel = s.window(x, low, x + 0.0625, low + height)[0]
        s.tone[panel], s.gloss[panel] = rng.uniform(0.46, 0.54), rng.uniform(0.50, 0.62)
    for y in (low + height * 0.13, low + height * 0.87):
        s.step(0, y - 0.0010, TILE, y + 0.0010, -0.0004, 0.0008)


def ribbed():
    """Close ribs standing up, for cargo, radiators and tanks' skirts, with a frame every half unit."""
    s = Surface(15)
    rng = s.rng
    for i in range(4):
        x0, x1 = i * 0.5, (i + 1) * 0.5
        for j in range(4):
            y0, y1 = j * 0.5, (j + 1) * 0.5
            s.panel(x0, y0, x1, y1, 0.010, 0.010, 0.005, 0.0, 0.0, rng.uniform(0.3, 0.7))
            s.slots(x0 + 0.03, y0 + 0.035, x1 - 0.03, y1 - 0.035, 11, 0.45, 0.012, False)
    return s.maps(1.0, 1.0)


def plain():
    """Bare structure and small parts: cast metal with a seam here and there."""
    s = Surface(16)
    rng = s.rng
    for x0, y0, x1, y1 in divide(rng, 0, 0, TILE, TILE, 0.5, 1.0):
        s.panel(x0, y0, x1, y1, 0.006, 0.005, 0.004, 0.0, 0.0, rng.uniform(0.42, 0.58))
    s.height += (noise(s.size, 1.2, rng) - 0.5) * 0.0012
    return s.maps(1.1, 1.0)


BUILDERS = {"Plating": plating, "Deck": deck, "Machinery": machinery, "Trim": trim, "Ribbed": ribbed, "Plain": plain}


def save(path, pixels):
    from PIL import Image
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(pixels, "RGBA" if pixels.shape[-1] == 4 else "RGB").save(path, compress_level=6)


def to_bytes(a):
    return (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)


def halve(a):
    return (a[0::2, 0::2] + a[1::2, 0::2] + a[0::2, 1::2] + a[1::2, 1::2]) / 4


def main():
    columns, rows = SHEET
    shape_sheet = np.zeros((rows * SHAPE_SIZE, columns * SHAPE_SIZE, 4), np.uint8)
    tone_sheet = np.zeros((rows * TONE_SIZE, columns * TONE_SIZE, 4), np.uint8)
    preview = os.path.abspath(sys.argv[sys.argv.index("--preview") + 1]) if "--preview" in sys.argv else None
    for index, name in enumerate(SURFACES):
        shape, tone = BUILDERS[name]()
        # A picture's rows run down, a surface's heights up; Unity counts a sheet's tiles from its top left.
        shape, tone = to_bytes(shape[::-1]), to_bytes(halve(tone)[::-1])
        column, row = index % columns, index // columns
        shape_sheet[row * SHAPE_SIZE:(row + 1) * SHAPE_SIZE, column * SHAPE_SIZE:(column + 1) * SHAPE_SIZE] = shape
        tone_sheet[row * TONE_SIZE:(row + 1) * TONE_SIZE, column * TONE_SIZE:(column + 1) * TONE_SIZE] = tone
        if preview:
            n = shape[..., :2].astype(np.float32) / 127.5 - 1
            up = np.sqrt(np.clip(1 - (n ** 2).sum(-1), 0, 1))
            lit = np.clip(n[..., 0] * -0.45 + n[..., 1] * 0.55 + up * 0.7, 0, 1)
            wide = np.repeat(np.repeat(tone, 2, 0), 2, 1).astype(np.float32) / 255
            base = np.array([0.42, 0.42, 0.46])[None, None] * (0.7 + 0.6 * wide[..., :1])
            base = base * (1 - 0.45 * wide[..., 2:3]) * (shape[..., 2:3] / 255.0)
            base = base + (np.array([0.62, 0.55, 0.48]) - base) * (shape[..., 3:4] / 255.0) * 0.7
            color = base * lit[..., None] * 1.5 + wide[..., 3:4] * np.array([0.35, 0.65, 1.0])
            save(os.path.join(preview, f"surface-{index}-{name}.png"), to_bytes(color))
        print(name, "done")
    save(os.path.join(TEXTURES, "HullShape.png"), shape_sheet)
    save(os.path.join(TEXTURES, "HullTone.png"), tone_sheet)


if __name__ == "__main__":
    main()
