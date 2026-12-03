"""Makes the Dart hull's grain map: a tileable surface pattern that gives the paint and the bare metal the feel of a
real material, where one even gloss and tone per surface read as plastic. The hull's shader projects it from the
model's three axes, so it needs no UVs and stays sharp at any zoom, and its mipmaps even it out from afar.

    python Art/Darts/make_grain.py

Made from filtered noise with a fixed seed, so a rerun gives the same map, and its normals come from the noise's
own height, not from a generated image. Channels, all linear:
    r, g  the grain's normal (x, y), 0.5 for flat: a fine cast grain with a faint brushed streak along x
    b     speckle: a fine variation in tone and smoothness with soft smudges in it, 0.5 for none
    a     mottling: a broad variation in tone and smoothness, 0.5 for none, read at its own larger scale
"""

import os

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Models", "Dart", "Textures", "DartGrain.png")
SIZE = 512
SEED = 7

GRAIN_SIGMA = 0.9                  # px: the cast grain, about two screen pixels at the closest zoom
BRUSH_SIGMA = (14.0, 0.7)          # px along x and y: the faint brushed streak
BRUSH_SHARE = 0.35
SPECKLE_SIGMA = 0.7
SMUDGE_SIGMA = 9.0
SMUDGE_SHARE = 0.6
MOTTLE_SIGMA = 38.0
SLOPE_AT_P99 = 0.5                 # the steepest grain (99th percentile) as a normal's x or y


def filtered(rng, sigma):
    """White noise blurred by a Gaussian of sigma (px, or (x, y)) through the FFT, so it tiles; mean 0, std 1."""
    sx, sy = (sigma, sigma) if np.isscalar(sigma) else sigma
    fy = np.fft.fftfreq(SIZE)[:, None]
    fx = np.fft.fftfreq(SIZE)[None, :]
    gain = np.exp(-2 * np.pi ** 2 * ((fx * sx) ** 2 + (fy * sy) ** 2))
    noise = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((SIZE, SIZE))) * gain))
    return (noise - noise.mean()) / noise.std()


def centred(values, spread):
    """Values of mean 0 and std 1 as 0.5 ± spread per std, clipped to 0..1."""
    return np.clip(0.5 + values * spread, 0, 1)


def main():
    rng = np.random.default_rng(SEED)
    height = filtered(rng, GRAIN_SIGMA) + BRUSH_SHARE * filtered(rng, BRUSH_SIGMA)
    # Slopes by central differences, which wrap round, so the normals tile too.
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) / 2
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) / 2
    gain = SLOPE_AT_P99 / np.percentile(np.abs(np.concatenate([dx, dy])), 99)
    nx, ny = np.clip(-dx * gain, -1, 1), np.clip(dy * gain, -1, 1)

    speckle = filtered(rng, SPECKLE_SIGMA) + SMUDGE_SHARE * filtered(rng, SMUDGE_SIGMA)
    speckle /= speckle.std()
    rgba = np.stack([nx * 0.5 + 0.5, ny * 0.5 + 0.5,
                     centred(speckle, 0.18),
                     centred(filtered(rng, MOTTLE_SIGMA), 0.18)], axis=-1)
    Image.fromarray(np.round(rgba * 255).astype(np.uint8), "RGBA").save(OUT)
    print(os.path.normpath(OUT))


if __name__ == "__main__":
    main()
