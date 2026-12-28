"""The clouds of Aureole as they are seen from orbit, drawn by simulated weather.

    python Art/HomeBase/clouds.py [--draft] [--only <picture> ...] [--preview <folder>]

One steady wind blows over the part of the planet that can be seen: jets that alternate across the bands, and the Great
Storm, a calm oval that the jets bend round (`wind`). OrbitSky.shader moves the clouds along the same wind, by the same
formula, so what is drawn here as streaks along it stays so in motion. Small eddies live on the wind (`Weather`). Every
point is followed back to where its cloud came from: what is large has been carried for long and is drawn out into
streaks and folds, what is small is young and still has its own shape. The low star's light and the shadows of high
clouds are worked out here as well, since they always come from the same side.

Writes the pictures OrbitSky.shader reads, with v upward:

| Picture | r | g | b | a |
| --- | --- | --- | --- | --- |
| Clouds.png, the bands without the storm, tiling | tone, dark to bright | which color: gray gap, rose, amber | light of the star | height |
| Storm.png, the storm and what lies close to it, drawn four times, no two alike | the same | the same | the same | the same |
| CloudsFine.png, tiling much smaller | tone | height | light of the star | - |

The shader never shows a cloud twice in a row: each time clouds form anew it takes the bands from another place along
them, and another of the storms. X runs along the bands, Y across them. A full run takes about two minutes. --draft makes
the pictures a quarter as large in some seconds, --only just the named ones, and --preview puts them in another folder, so
that the game keeps its own.
"""

import os
import sys
from concurrent.futures import ProcessPoolExecutor, ThreadPoolExecutor

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
TARGET = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Models", "HomeBase", "Textures")

# One tile of Clouds.png on the planet, in radians (_CloudTile in OrbitSky.shader), and where in a tile the storm is
# worked out, in tiles.
TILE = 0.24
STORM = np.array((0.5, 0.5))
# The wind, as _Wind and _StormPlace say it in the shader: half the width of a jet and the storm's reach, in tiles, and
# how much faster than the jets it blows round the storm.
JET = 0.06 / TILE
REACH = np.array((0.021, 0.0135)) / TILE
COLLAR = 1.6
# How far Storm.png goes to each side of the storm's middle, in reaches (CloudAt in OrbitSky.shader).
STORM_REACHES = 2.2
# How long the clouds have been carried when they are drawn, the large ones first, in the time a jet takes for a tile.
AGES = (0.30, 0.14, 0.055)
# Toward the star, along the bands and across them: _SunDirection in OrbitSky.shader, seen from the bands. The light is
# worked out here, so a change there needs these pictures made again.
TO_STAR = np.array((0.955, -0.298))

rng = np.random.default_rng(20261228)
pool = ThreadPoolExecutor(16)


# ---------------------------------------------------------------------------------------------- fields that tile

def smooth(low, high, x):
    t = np.clip((x - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def noise(size, across, along, slope, finest=0.33):
    """Tiling noise of all scales down from <across>, drawn out along the bands: a random spectrum."""
    fy = np.fft.fftfreq(size, 1 / size)[:, None]
    fx = np.fft.rfftfreq(size, 1 / size)[None, :]
    f = np.sqrt((fy / across) ** 2 + (fx / along) ** 2)
    power = np.where(f > 0.6, np.maximum(f, 1e-6) ** -slope, 0) * np.exp(-((fy ** 2 + fx ** 2) / (size * finest) ** 2))
    made = np.fft.irfft2(power * np.exp(2j * np.pi * rng.random(power.shape)), (size, size))
    return (made / made.std()).astype(np.float32)


def samples(fields, x, y):
    """Tiling fields of one size at points given in tiles, between their texels."""
    n = fields[0].shape[0]
    flat = [field.ravel() for field in fields]

    def part(rows):
        px, py = x[rows] * n - 0.5, y[rows] * n - 0.5
        x0, y0 = np.floor(px), np.floor(py)
        fx, fy = (px - x0).astype(np.float32), (py - y0).astype(np.float32)
        x0, y0 = x0.astype(np.int32) % n, y0.astype(np.int32) % n
        x1, y1 = (x0 + 1) % n, (y0 + 1) % n * n
        y0 *= n
        corners = y0 + x0, y0 + x1, y1 + x0, y1 + x1
        both = fx * fy
        shares = 1 - fx - fy + both, fx - both, fy - both, both
        return [sum(field.take(corner) * share for corner, share in zip(corners, shares)) for field in flat]

    parts = list(pool.map(part, np.array_split(np.arange(x.shape[0]), 24)))
    return [np.concatenate(made) for made in zip(*parts)]


def sample(field, x, y):
    return samples([field], x, y)[0]


def grid(size):
    line = (np.arange(size, dtype=np.float32) + 0.5) / size
    return np.meshgrid(line, line)


def grown(field, size):
    """A field brought to another size."""
    return field if field.shape[0] == size else sample(field, *grid(size))


def even(field):
    return (field - field.mean()) / field.std()


def billows(size, across, along, slope):
    """Heaped clouds: round heads with sharp creases between them."""
    return even(np.sqrt(np.abs(noise(size, across, along, slope)) + 0.02))


def softened(field, texels):
    """A field without anything smaller than so many texels."""
    size = field.shape[0]
    fy = np.fft.fftfreq(size)[:, None]
    fx = np.fft.rfftfreq(size)[None, :]
    return np.fft.irfft2(np.fft.rfft2(field) * np.exp(-2 * (np.pi * texels * 0.6) ** 2 * (fx ** 2 + fy ** 2)).astype(np.float32), field.shape).astype(np.float32)


def starlight(height, scales, towers=None):
    """How the low star lights a field of clouds, 0 to 1 with a flat one at a half. Each scale is (texels, strength): the
    slopes of forms as large as that, brighter toward the star and darker away from it, each to its own strength, so that
    neither the grain nor the great forms drown the other. <towers> stand up out of the clouds and throw soft shadows
    that grow fainter the further they fall."""
    size = height.shape[0]
    x, y = grid(size)
    way = TO_STAR / np.hypot(*TO_STAR)
    light = np.full_like(height, 0.5)
    for texels, strength in scales:
        form = softened(height, texels) if texels > 1 else height
        step = max(texels, 1) * 0.8 / size
        slope = sample(form, x - way[0] * step, y - way[1] * step) - sample(form, x + way[0] * step, y + way[1] * step)
        light += strength * np.tanh(slope / (2.4 * slope.std()))
    if towers is not None:
        shade = np.zeros_like(height)
        for i in range(1, 18):
            shade = np.maximum(shade, sample(towers, x + way[0] * 2.2 * i / size, y + way[1] * 2.2 * i / size) * (1 - i / 18) ** 1.3)
        light -= 0.34 * np.clip(shade - towers, 0, 1)
        light += 0.12 * towers
    return np.clip(light, 0, 1)


# ---------------------------------------------------------------------------------------------- the winds

def apart(d):
    """The short way between two places of a tile."""
    return (d + 0.5) % 1 - 0.5


def from_storm(x, y):
    """Where a place lies from the middle of the storm: along, across, and how far out, in reaches."""
    dx, dy = apart(x - STORM[0]), apart(y - STORM[1])
    return dx, dy, np.hypot(dx / REACH[0], dy / REACH[1])


def wind(x, y, storm):
    """The steady wind, the jets at their fastest being 1: Wind() in OrbitSky.shader. Nowhere does it pile up or tear, for
    the storm turns as the jets on both its sides push it and has died away where they are fastest."""
    dx, dy, out = from_storm(x, y)
    turning = COLLAR * out ** 2 * np.exp(1 - out ** 3) if storm else 0 * out
    return np.sin(np.pi * dy / JET) + turning * dy / REACH[1], -turning * REACH[1] / REACH[0] * dx / REACH[0]


def stream_line(x, y):
    """Which line of the steady wind a place lies on: as many reaches as that line passes across the bands from the
    storm's middle. A form drawn by it, such as the storm's rim, is not changed by the wind that turns it."""
    steps = np.linspace(0, 6, 3000)
    round_storm = COLLAR * REACH[1] * np.cumsum(steps ** 3 * np.exp(1 - steps ** 3)) * (steps[1] - steps[0])
    lines = np.linspace(0, 1.4, 1400)
    passed = np.interp(lines, steps, round_storm) - JET / np.pi * np.cos(np.pi * lines * REACH[1] / JET)
    dx, dy, out = from_storm(x, y)
    return np.interp(np.interp(out, steps, round_storm) - JET / np.pi * np.cos(np.pi * dy / JET), passed, lines).astype(np.float32)


class Weather:
    """Small eddies that live on the steady wind: what spins is carried along by the winds it makes itself."""

    def __init__(self, size, storm):
        self.size = size
        self.fy = (np.fft.fftfreq(size, 1 / size)[:, None] * 2 * np.pi).astype(np.float32)
        self.fx = (np.fft.rfftfreq(size, 1 / size)[None, :] * 2 * np.pi).astype(np.float32)
        square = self.fx ** 2 + self.fy ** 2
        square[0, 0] = 1
        self.inverse = 1 / square
        self.inverse[0, 0] = 0
        # Eddies grow as they merge. Large ones are held back, or the bands would break up into a few great whorls.
        self.calm = np.exp(-(square / (2 * np.pi * size * 0.34) ** 2) ** 4)
        self.calm = (self.calm * (1 - 0.3 * np.exp(-(square / (2 * np.pi * 12) ** 2) ** 2))).astype(np.float32)
        self.x, self.y = grid(size)
        self.steady = [w.astype(np.float32) for w in wind(self.x, self.y, storm)]
        u, v = (np.fft.rfft2(w) for w in self.steady)
        self.steady_spin = np.fft.irfft2(1j * self.fx * v - 1j * self.fy * u, (size, size)).astype(np.float32)
        # The dark belts are the restless ones; the bright zones are calmer, and the storm is calmest.
        dy = apart(self.y - STORM[1]) / JET
        self.restless = 0.42 + 0.8 * (0.5 - 0.5 * np.cos(np.pi * dy))
        if storm: self.restless = self.restless * smooth(0.8, 1.6, from_storm(self.x, self.y)[2])
        self.spin = self.stir() * 4
        self.steps = 0
        self.blow()

    def stir(self):
        """Heat from below, which keeps the eddies alive: many small ones and some larger."""
        return (4.2 * noise(self.size, 34, 24, 0.9) + 4.2 * noise(self.size, 80, 60, 0.9)) * self.restless

    def blow(self):
        """The winds that go with what spins."""
        waves = np.fft.rfft2(self.spin) * self.calm
        self.spin = np.fft.irfft2(waves, (self.size, self.size)).astype(np.float32)
        stream = waves * self.inverse
        made = pool.map(lambda w: np.fft.irfft2(w, (self.size, self.size)).astype(np.float32), (1j * self.fy * stream, -1j * self.fx * stream))
        self.u, self.v = (own + steady for own, steady in zip(made, self.steady))

    def pass_time(self, seconds, carried):
        """Moves everything on, the <carried> fields too: how far the air at each point has come so far, in tiles, across
        and up in turn."""
        u, v = samples([self.u, self.v], self.x - 0.5 * seconds * self.u, self.y - 0.5 * seconds * self.v)
        dx, dy = -seconds * u, -seconds * v
        self.spin, brought, *moved = samples([self.spin, self.steady_spin, *carried], self.x + dx, self.y + dy)
        # Air that is pushed into another part of the steady wind keeps some of its spin: this is what folds the belts.
        self.spin = (self.spin + 0.35 * (brought - self.steady_spin)) * 0.992
        self.steps += 1
        if self.steps % 5 == 0: self.spin += self.stir()
        self.blow()
        return [field + (dy if i % 2 else dx) for i, field in enumerate(moved)]


def follow(size, ages, storm):
    """How far the air at each point came during the last <ages>, the longest first, in the time a jet takes for a tile."""
    weather = Weather(size, storm)
    pace = 2.4 / size / np.percentile(np.hypot(weather.u, weather.v)[::4, ::4], 99.8)
    left = [round(age / pace) for age in ages]
    ways = []
    for step in range(left[0] + 40, 0, -1):
        while len(ways) < 2 * len(ages) and step <= left[len(ways) // 2]: ways += [np.zeros((size, size), np.float32)] * 2
        ways = weather.pass_time(pace, ways)
    return [(ways[i], ways[i + 1]) for i in range(0, len(ways), 2)]


# ---------------------------------------------------------------------------------------------- the pictures

def make_clouds(size, ways, storm):
    """The bands, or with <storm> the bands with the storm in them."""
    x, y = grid(size)
    came = [(x + grown(dx, size), y + grown(dy, size)) for dx, dy in ways]
    old = came[0]
    line = (np.arange(size) + 0.5) / size

    # The bands as they were before the weather: bright zones where the storm lies and every second jet pair further on,
    # dark belts between them, no two alike, with fine lines in them. They have dice of their own, for they have to be the
    # same with the storm and without it.
    dice = np.random.default_rng(20261228)
    across = apart(line - STORM[1]) / JET
    bands = np.cos(np.pi * across) + 0.70 * np.cos(3 * np.pi * across) + 0.28 * np.sin(np.pi * across / 2 + 0.6)
    for k in range(6, 60):
        bands = bands + 0.30 * np.sin(2 * np.pi * (k * line + dice.random())) * dice.normal() * (k / 6) ** -0.45
    bands = even(sample(np.repeat(even(bands)[:, None], size, 1).astype(np.float32), *old))
    streaks = even(sample(noise(size, 26, 5, 1.8), *old))
    folds = even(sample(noise(size, 44, 13, 1.5), *came[1]))
    grain = even(sample(noise(size, 120, 80, 1.25), *came[2]))
    tone = 0.92 * bands + 0.50 * streaks + 0.42 * folds + 0.14 * grain

    # Which color: amber or rose by the band, carried along like the tone, and gray where the deck opens. The storm is rose.
    walk = np.zeros(size)
    for k in range(1, 12): walk += np.sin(2 * np.pi * (k * line + dice.random())) * dice.normal() * k ** -0.4
    hue = sample(np.repeat(even(walk)[:, None], size, 1).astype(np.float32), *old)
    hue = 0.62 + 0.30 * np.tanh(0.8 * hue + 0.35 * streaks + 0.2 * folds)
    opened = 0.45 * smooth(1.5, 3.6, -0.8 * folds - 0.5 * streaks - 0.7 * grain)

    if storm:
        # A pale oval without an eye, faintly laminated along its own wind, in a thin dark collar.
        dx, dy, out = from_storm(x, y)
        ring = stream_line(x, y)
        inside = smooth(1.07, 0.99, ring + 0.012 * folds)
        turned = np.arctan2(dy / REACH[1], dx / REACH[0])
        laminae = 0.10 * np.sin(2 * turned + 15 * np.log(ring + 0.25) + 0.8 * streaks) + 0.10 * np.sin(30 * ring + 0.9 * streaks)
        oval = 0.25 + 1.5 * laminae * smooth(0.1, 0.5, ring) + 0.07 * folds + 0.07 * grain - 0.28 * smooth(0.5, 0.95, ring)
        collar = np.exp(-((ring - 1.09) / 0.035) ** 2) * smooth(1.9, 1.3, out) * (0.75 + 0.25 * folds)
        tone = tone * (1 - inside) + oval * inside - 1.0 * collar
        hue = hue * (1 - inside) + (0.34 + 0.03 * folds) * inside
        opened = opened * (1 - inside)

    tone = 0.5 + 0.5 * np.tanh(0.62 * tone)
    hue = hue * (1 - opened * smooth(0.5, 0.2, tone))
    height = 0.55 * tone + 0.03 * folds + 0.022 * grain
    light = starlight(height, ((1, 0.09), (5, 0.13), (18, 0.12)))
    return np.stack([tone, hue, light, 0.5 + 0.5 * np.tanh(0.45 * even(0.5 * folds + 0.6 * grain + 0.5 * streaks))], -1)


def cut_storm(clouds, size):
    """What lies within STORM_REACHES of the storm's middle, brought to <size> texels along and across."""
    middle, half = STORM * clouds.shape[0], STORM_REACHES * REACH * clouds.shape[0]
    box = tuple(np.concatenate([middle - half, middle + half]))
    return np.stack([np.asarray(Image.fromarray(clouds[..., i].astype(np.float32)).resize(size, Image.LANCZOS, box)) for i in range(4)], -1)


def make_fine(size):
    """What the clouds are made of up close: threads and cells, and here and there a cluster of little towers that throw
    shadows. It lies on all of the planet, so it has eddies of its own and nothing of the bands or the storm."""
    x, y = grid(size)
    old_x, old_y, young_x, young_y = x, y, x, y
    for turn in range(6):
        stream = softened(noise(size, 13, 10, 1.4), 6 * size / 2048)
        dx, dy = (0.5 * (np.roll(stream, -1, axis) - np.roll(stream, 1, axis)) for axis in (0, 1))
        much = 0.0045 / np.hypot(dx, dy).std()
        dx, dy = sample(dx, old_x, old_y) * much, -sample(dy, old_x, old_y) * much
        old_x, old_y = old_x + dx, old_y + dy
        if turn == 1: young_x, young_y = old_x, old_y
    threads = even(sample(noise(size, 70, 13, 1.25), old_x, old_y))
    cells = even(sample(billows(size, 52, 19, 1.25), young_x, young_y))
    small = even(sample(noise(size, 170, 60, 1.1), young_x, young_y))
    where = smooth(-0.6, 1.0, sample(noise(size, 5, 4, 2.0), old_x, old_y))
    tone = threads + (0.15 + 0.30 * where) * cells + 0.12 * small

    # Towers stand in clusters, along the edges of what is bright.
    towers = np.zeros((size, size), np.float32)
    crowds = smooth(1.15, 2.2, even(sample(noise(size, 9, 7, 1.6), old_x, old_y)))
    for _ in range(5200):
        px, py = rng.random(2)
        if rng.random() > crowds[int(py * size), int(px * size)]: continue
        reach = rng.uniform(4, 13) * size / 2048
        half = int(reach) + 2
        rows, columns = (np.arange(int(c * size) - half, int(c * size) + half + 1) for c in (py, px))
        far = np.hypot((rows[:, None] - py * size) * 1.1, columns[None, :] - px * size) / reach
        spot = np.ix_(rows % size, columns % size)
        towers[spot] = np.maximum(towers[spot], np.sqrt(np.clip(1 - far ** 2, 0, 1)) * reach / (13 * size / 2048))
    towers = softened(towers * (0.8 + 0.2 * small), 1.5)

    tone = 0.5 + 0.5 * np.tanh(0.62 * even(tone)) + 0.16 * towers
    height = 0.5 + 0.5 * np.tanh(0.6 * even(threads * 0.6 + cells * where + 0.5 * small)) * 0.8 + 0.2 * towers
    light = starlight(even(threads + 0.45 * cells * where + 0.12 * small), ((1.5, 0.12), (5, 0.12)), towers)
    return np.stack([tone, height, light, np.ones_like(tone)], -1)


def save(folder, name, picture):
    # The first row of a picture is its top, that of the fields the bottom.
    made = Image.fromarray((np.clip(picture[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
    os.makedirs(folder, exist_ok=True)
    made.save(os.path.join(folder, name + ".png"), optimize=False)


def drawn(job):
    """One of the drawings the pictures are put together from: Clouds, CloudsFine or Storm 0 to 3."""
    global rng
    name, scale, ways = job
    # Each has its own dice, so that a change of one leaves the others as they were.
    rng = np.random.default_rng([20261228, *name.encode()])
    if name == "CloudsFine": return make_fine(2048 // scale)
    clouds = make_clouds(4096 // scale, ways, name != "Clouds")
    return clouds if name == "Clouds" else cut_storm(clouds, (2048 // scale, 1024 // scale))


def followed(job):
    global rng
    size, storm = job
    rng = np.random.default_rng([20261228, storm])
    return follow(size, AGES, storm)


def main():
    options = sys.argv[1:]
    draft = "--draft" in options
    folder = options[options.index("--preview") + 1] if "--preview" in options else TARGET
    names = ["Clouds", "Storm", "CloudsFine"]
    if "--only" in options: names = [name for name in names if name in options[options.index("--only") + 1:]]

    with ProcessPoolExecutor(3) as makers:
        plain, stormy = makers.map(followed, [(512 if draft else 1024, storm) for storm in (False, True)])
        parts = [part for name in names for part in ([f"Storm {i}" for i in range(4)] if name == "Storm" else [name])]
        made = dict(zip(parts, makers.map(drawn, [(part, 4 if draft else 1, stormy if part.startswith("Storm") else plain) for part in parts])))
    if "Storm" in names:
        storms = [made.pop(f"Storm {i}") for i in range(4)]
        made["Storm"] = np.concatenate([np.concatenate(storms[:2], 1), np.concatenate(storms[2:], 1)], 0)
    for name, picture in made.items(): save(folder, name, picture)


if __name__ == "__main__":
    main()
