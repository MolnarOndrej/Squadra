"""The clouds of Aureole as they are seen from orbit: colored bands stirred by the winds between them.

    python Art/HomeBase/clouds.py [--draft] [--preview <file>]

Noise alone looks like marble. Here the bands start out straight, and every point is followed back along the winds to
where its cloud came from, as gas giants are painted for films: streams running against each other draw the clouds out
into threads, eddies along their edges wind them up, and a few storms turn whole bands round themselves.

Writes one tiling texture for OrbitSky.shader: tone from dark to bright (r), height for the low star's relief (g), and
the wind itself (ba), by which the shader keeps the clouds slowly moving. X runs along the bands, Y across them.
"""

import os
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
TARGET = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Models", "HomeBase", "Textures", "Clouds.png")

rng = np.random.default_rng(20261223)
pool = ThreadPoolExecutor(12)


def noise(size, across, along, slope):
    """Tiling noise of all scales down from <across>, drawn out along the bands: a random spectrum."""
    fy = np.fft.fftfreq(size, 1 / size)[:, None]
    fx = np.fft.rfftfreq(size, 1 / size)[None, :]
    f = np.sqrt((fy / across) ** 2 + (fx / along) ** 2)
    power = np.where(f > 0.6, np.maximum(f, 1e-6) ** -slope, 0) * np.exp(-((fy ** 2 + fx ** 2) / (size * 0.33) ** 2))
    spectrum = power * np.exp(2j * np.pi * rng.random(power.shape))
    made = np.fft.irfft2(spectrum, (size, size))
    return (made / made.std()).astype(np.float32)


def sample(field, x, y):
    """A tiling field at points given in tiles, between its texels."""
    n = field.shape[0]

    def part(rows):
        px, py = x[rows] * n - 0.5, y[rows] * n - 0.5
        x0, y0 = np.floor(px).astype(np.int32), np.floor(py).astype(np.int32)
        fx, fy = px - x0, py - y0
        x0 %= n
        y0 %= n
        x1, y1 = (x0 + 1) % n, (y0 + 1) % n
        top = field[y0, x0] * (1 - fx) + field[y0, x1] * fx
        return top * (1 - fy) + (field[y1, x0] * (1 - fx) + field[y1, x1] * fx) * fy

    rows = np.array_split(np.arange(x.shape[0]), 24)
    return np.concatenate(list(pool.map(part, rows)))


def streams(size):
    """The stream function of the winds: they blow along its contours. Jets, eddies where they meet, and storms."""
    y = (np.arange(size) + 0.5) / size
    x = y[None, :]
    y = y[:, None]
    jets = np.zeros((size, 1))
    for k, strength in ((2, 0.40), (3, 0.62), (5, 0.55), (8, 0.36), (13, 0.18)):
        jets += strength * np.sin(2 * np.pi * (k * y + rng.random())) / k
    slope = np.abs(np.gradient(np.gradient(jets, axis=0), axis=0))
    edges = slope / slope.max()
    psi = 0.044 * jets + 0.0021 * noise(size, 9, 4.0, 2.5) * (0.35 + 0.9 * edges)
    psi = psi + 0.00045 * noise(size, 30, 15, 2.4)
    # Storms: (x, y, size, strength), longer than they are tall.
    for sx, sy, reach, turn in ((0.27, 0.36, 0.062, 1.0), (0.62, 0.62, 0.045, -0.75), (0.86, 0.22, 0.034, 0.6), (0.44, 0.83, 0.030, -0.5), (0.08, 0.72, 0.026, 0.42)):
        dx = (x - sx + 0.5) % 1 - 0.5
        dy = (y - sy + 0.5) % 1 - 0.5
        psi = psi + turn * 0.020 * np.exp(-((dx / 1.7) ** 2 + dy ** 2) / reach ** 2) * (reach / 0.045)
    return psi.astype(np.float32)


def main():
    draft = "--draft" in sys.argv
    size = 1024 if draft else 4096
    steps = 90
    coarse = size // 2

    psi = streams(coarse)
    step = 1.0 / coarse
    wind_x = (np.roll(psi, -1, 0) - np.roll(psi, 1, 0)) / (2 * step)
    wind_y = -(np.roll(psi, -1, 1) - np.roll(psi, 1, 1)) / (2 * step)

    # Back along the winds, in steps short enough to follow the smallest eddy.
    grid = (np.arange(coarse, dtype=np.float32) + 0.5) / coarse
    x0, y0 = np.meshgrid(grid, grid)
    x, y = x0.copy(), y0.copy()
    reach = 0.0050
    for _ in range(steps):
        mx, my = x - 0.5 * reach * sample(wind_x, x, y), y - 0.5 * reach * sample(wind_y, x, y)
        x, y = x - reach * sample(wind_x, mx, my), y - reach * sample(wind_y, mx, my)

    # How far each point came, brought to the full size, where the clouds themselves are looked up.
    full = (np.arange(size, dtype=np.float32) + 0.5) / size
    fx, fy = np.meshgrid(full, full)
    from_x, from_y = fx + sample(x - x0, fx, fy), fy + sample(y - y0, fx, fy)

    # The clouds as they were: bands of every width, a little uneven along their length.
    bands = np.zeros(size)
    line = (np.arange(size) + 0.5) / size
    for k in range(1, 90):
        bands += np.sin(2 * np.pi * (k * line + rng.random())) * rng.normal() * k ** -0.62 * np.exp(-(k / 60) ** 2)
    bands = np.tanh(bands / bands.std() * 0.9)
    start = np.repeat(bands[:, None], size, 1).astype(np.float32)
    start += 0.34 * noise(size, 24, 4, 1.5) + 0.16 * noise(size, 110, 20, 1.3)
    tone = sample(start, from_x, from_y)
    # Young clouds, that the winds have not drawn out for as long, over the old ones.
    halfway_x, halfway_y = fx + 0.35 * (from_x - fx), fy + 0.35 * (from_y - fy)
    puffs = sample(noise(size, 80, 30, 1.35), halfway_x, halfway_y)
    tone = tone + 0.10 * puffs
    tone = (tone - tone.mean()) / tone.std()
    tone = 0.5 + 0.5 * np.tanh(tone * 0.72)

    # The bright clouds stand higher; the finest unevenness is the height's alone.
    height = tone + 0.05 * puffs
    height = (height - height.min()) / (height.max() - height.min())

    fastest = np.percentile(np.hypot(wind_x, wind_y), 99.5)
    flow = [0.5 + 0.5 * np.clip(sample(w, fx, fy) / fastest, -1, 1) for w in (wind_x, wind_y)]
    out = np.stack([tone, height, *flow], -1)
    image = Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
    if "--preview" in sys.argv:
        c = tone[..., None]
        umber, tan, cream = (np.array(v) for v in ((0.30, 0.19, 0.14), (0.68, 0.49, 0.38), (0.95, 0.83, 0.71)))
        s = np.clip((c - 0.05) / 0.5, 0, 1)
        t = np.clip((c - 0.5) / 0.45, 0, 1)
        seen = umber + (tan - umber) * s
        seen = seen + (cream - seen) * t
        relief = np.roll(height, 2, 1) - np.roll(height, -2, 1)
        seen = seen * (1 + 2.5 * relief[..., None] * size / 4096)
        Image.fromarray((np.clip(seen, 0, 1) * 255).astype(np.uint8)).save(sys.argv[sys.argv.index("--preview") + 1])
    if not draft:
        os.makedirs(os.path.dirname(TARGET), exist_ok=True)
        image.save(TARGET, optimize=False)


if __name__ == "__main__":
    main()
