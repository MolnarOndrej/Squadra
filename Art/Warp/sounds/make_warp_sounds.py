"""Makes the sounds of the Darts' warp.

    python Art/Warp/sounds/make_warp_sounds.py [folder]

Writes them to the folder, or to Assets/Squadra/Warp/Sounds without one:

    WarpGather      a Dart about to leave: ends at the jump, with the hush in it
    WarpJump        starts at the jump: the pierce, the echo that crumbles, the ring that snaps shut, the wake
    WarpHerald      one about to arrive: ends at the arrival, with the hush in it
    WarpArrive      starts at the arrival: the line of light lands as a hull, which cools
    WarpPass1 to 4  each further Dart of a squadron that leaves
    WarpFall1 to 3  each further Dart of one that arrives

They come from nothing but oscillators and noise, and share what the shield's sounds are measured and written by
(Art/DodgePractice/shield-sounds). Every note is a D, an A or an E, which stack in fifths: whatever is heard at once, up
to a whole squadron, stays one open chord. The same script always gives the same files. Needs numpy.
"""
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Art/DodgePractice/shield-sounds"))
sys.dont_write_bytecode = True  # or the import leaves a folder beside the shield's script

from make_shield_sounds import (RATE, band, drop, eased, filtered, high_pass, leveled, norm, phase, stereo, times, wire,
                                write)

SOUNDS = ROOT / "Assets/Squadra/Warp/Sounds"

# The key: the lowest D, E and A, in Hz. Doubling one goes up an octave.
D, E, A = 36.708, 41.203, 55.0

# When things happen, in seconds, as the look has them (WarpLook.asset, Warp.hlsl).
GATHER, HERALD, HUSH = 2.6, 1.3, .42
RING_CLOSES, GLINT = .8, .86
LANDS = .06


# ------------------------------------------------------------------ building blocks

def key(low, high):
    """Every note of the key from low to high."""
    notes = np.sort(np.concatenate([root * 2.0 ** np.arange(9) for root in (D, E, A)]))
    return notes[(notes >= low * .99) & (notes <= high * 1.01)]


def smooth(share):
    x = np.clip(share, 0, 1)
    return x * x * (3 - 2 * x)


def hump(f, centre, octaves):
    """1 at the centre, fading over so many octaves to both sides."""
    return np.exp(-.5 * (np.log2(np.maximum(f, 1) / centre) / octaves) ** 2)


def placed(sound, side):
    """A sound with one channel set between the ears: -1 is left, 1 is right. The side may move."""
    turn = (np.clip(side, -1, 1) + 1) * np.pi / 4
    return np.stack([sound * np.cos(turn), sound * np.sin(turn)], 1) * np.sqrt(2)


def wander(rng, seconds, rate):
    """Something unsteady between about -1 and 1 that changes its mind so many times a second."""
    t = times(seconds)
    steps = np.arange(0, seconds + 2 / rate, 1 / rate)
    return np.interp(t, steps, rng.uniform(-1, 1, len(steps)))


def coloured(sound, shape, window=1024):
    """The sound with its colour moving: shape(t, f) says how much of each frequency is let through at each moment."""
    hop = window // 4
    frames = len(sound) // hop + 5
    fade = np.sqrt(np.hanning(window + 1)[:-1])
    t = ((np.arange(frames) - 1) * hop / RATE)[:, None]
    gain = shape(np.clip(t, 0, len(sound) / RATE), np.fft.rfftfreq(window, 1 / RATE)[None, :]) / 2
    padded = np.pad(sound, ((window // 2 + hop, 2 * window + hop), (0, 0)))
    out = np.zeros_like(padded)
    for c in (0, 1):
        cut = padded[np.arange(frames)[:, None] * hop + np.arange(window), c] * fade
        cut = np.fft.irfft(np.fft.rfft(cut, axis=1) * gain, window, axis=1) * fade
        for i in range(frames):
            out[i * hop:i * hop + window, c] += cut[i]
    return out[window // 2 + hop:][:len(sound)]


def air(rng, seconds, shape, window=1024, alike=.35):
    """Noise whose colour moves. The ears hear it a little alike, so that it is wide but not split."""
    noise = rng.standard_normal((len(times(seconds)), 2))
    noise[:, 1] = alike * noise[:, 0] + np.sqrt(1 - alike ** 2) * noise[:, 1]
    return coloured(noise, shape, window)


@lru_cache
def emptiness(seconds):
    """The answer of a wide, dark place that is not a room: it builds softly, and its brightness goes first."""
    def fading(t, f):
        lasts = seconds / (1 + (f / 3200) ** 1.1)
        return 10 ** (-3 * t / lasts) * (1 - np.exp(-(t + .004) / .018)) * band(220, 7000)(f)
    answer = air(np.random.default_rng(3), seconds * 1.3, fading, window=512, alike=0)
    return answer / np.sqrt((answer ** 2).sum(0))


def space(sound, seconds, backward=False):
    """Only the answer of the emptiness round a sound. Backward, it swells up to the sound instead of trailing it."""
    answer = emptiness(seconds)
    if backward:
        answer = answer[::-1]
    n = len(sound) + len(answer)
    whole = np.fft.irfft(np.fft.rfft(sound, n, axis=0) * np.fft.rfft(answer, n, axis=0), n, axis=0)
    return whole[len(answer):] if backward else whole


# A thin glass rung at its rim: where its higher tones lie over its note, none of them in tune with it.
GLASS = np.array([1, 2.32, 4.25, 6.63, 9.38])

# The tones a whole Dart has as light, over its note: the same glass, with a fifth and another fifth on top of it.
HULL = [1, 1.5, 2.25, 2.98, 4.25, 5.4, 6.63, 9.38]


def glass(rng, note, decay, seconds=None, dull=.55, beat=1.5, attack=.0015):
    """A piece of glass struck once. Each of its tones is a pair a hair apart, so they beat, and the ears hear them
    beat a little differently, but not so differently that they cancel on a single speaker."""
    t = times(seconds or decay * 6)
    ears = np.zeros((len(t), 2))
    for i, ratio in enumerate(GLASS[note * GLASS < 13000]):
        fade = np.exp(-t / (decay / ratio ** .7)) * dull ** i
        p, q = rng.uniform(0, 6.28, 2)
        for c in (0, 1):
            apart = beat * rng.uniform(.6, 1.4) * ratio ** .5
            below, above = (2 * np.pi * (note * ratio + side * apart / 2) * t for side in (-1, 1))
            ears[:, c] += fade * (np.sin(below + p + .5 * c) + .7 * np.sin(above + q - .5 * c))
    return ears * np.clip(t / attack, 0, 1)[:, None]


def grains(rng, seconds, at, low, high, longest, thin=0.0, backward=False):
    """Dust of glass: one tiny note for every moment in at. low and high, the pitches it is drawn from, may follow the
    share of the sound that has passed. The larger thin is, the sooner they grow faint. Backward, each grain swells and
    stops short."""
    out = np.zeros((len(times(seconds + .5)), 2))
    for moment in at:
        share = moment / seconds
        notes = key(low(share), high(share))
        note = rng.choice(notes) * rng.uniform(.997, 1.003)
        lasts = longest * rng.uniform(.15, 1) * (600 / note) ** .3
        t = times(lasts * 5)
        turn = 2 * np.pi * note * t
        fade = np.exp(-t / lasts)
        grain = np.sin(turn + rng.uniform(0, 6.28)) + .35 * np.sin(2.32 * turn) * fade + .15 * np.sin(4.25 * turn) * fade ** 2
        grain *= fade * np.clip(t / .0012, 0, 1) * (1 - t / t[-1])
        if backward:
            grain = grain[::-1]
        i = int(moment * RATE) - (len(t) if backward else 0)
        if i < 0:
            continue
        end = min(len(out), i + len(t))
        level = 10 ** (rng.uniform(-16, 0) / 20) * (700 / max(note, 700)) ** .6 * (1 - share) ** thin
        out[i:end] += placed(grain, rng.uniform(-1, 1))[:end - i] * level
    return out[:len(times(seconds))]


def moments(rng, count, seconds, crowd):
    """So many moments in a stretch of time, crowding toward its end where crowd is above 1 and toward its start where
    it is below."""
    return np.sort(rng.uniform(0, 1, count)) ** (1 / crowd) * seconds


def drawn(rng, seconds, note, near, far, tones, coming=False, grip=.5):
    """A thread of glass drawn out toward the vanishing point. As it shrinks with the distance, every tone of it rises
    and fades by the one law of perspective, and the tones spread apart, because no two of them hold together. near is
    how many seconds it takes to be twice as far. Coming, the same runs the other way: out of the distance, down to its
    note.

    grip mixes in the hiss of the glass itself, noise that rings with the same tones."""
    t = times(seconds)
    away = (seconds - t if coming else t) / near
    shown = np.clip(t / .01 if coming else (seconds - t) / (.4 * seconds), 0, 1)
    ears = np.zeros((len(t), 2))
    tracks = []
    for tone in tones:
        shiver = 1 + .004 * wander(rng, seconds, 70)
        f = note * tone * (1 + away) ** rng.uniform(.88, 1.12) * shiver
        level = tone ** -.5 / (1 + away) ** far * dimmed(f) * shown
        tracks.append((f, level))
        p = rng.uniform(0, 6.28)
        for c, apart in ((0, .9988), (1, 1.0012)):
            ears[:, c] += level * np.sin(phase(f * apart) + p + .5 * c)
    ears = norm(ears)
    if grip:
        def ring(moment, f):
            i = np.minimum((moment[:, 0] * RATE).astype(int), len(t) - 1)
            return sum(level[i][:, None] * hump(f, track[i][:, None], .05) for track, level in tracks)
        ears = ears + grip * norm(air(rng, seconds, ring, window=512))
    return ears


def dimmed(f):
    """What rises into the range where ears are sharpest gets softer there, and what leaves their range fades out before
    it would fold back."""
    return np.clip((15000 - f) / 6000, 0, 1) ** 1.5 / np.sqrt(1 + (f / 2600) ** 2)


def needle(length, low, high):
    """The skin letting go. It is the shield's struck wire heard backward: there a blow falls in pitch as it runs along
    the wire, here the point goes in and the ripple races up and away from it."""
    heard = int(length / np.sqrt(low) * RATE)
    return eased(wire(length, .4, echoes=1, back=0, low=low, high=high, damp=30000, tilt=.35)[:heard][::-1], .002, .002)


def weight(start, end, glide, decay):
    """The weight under a blow, let go before it is cut off."""
    seconds = decay * 7
    return eased(drop(start, end, glide, decay, seconds), .0005, seconds / 3)


def cracks(rng, count, seconds, low, high, crowd=.45):
    """The skin of space tearing: tiny snaps, thick at first, each with a pitch of its own."""
    out = np.zeros((int((seconds + .06) * RATE), 2))
    for moment in moments(rng, count, seconds, crowd):
        decay = rng.uniform(.0006, .0035)
        t = times(decay * 7)
        note = np.exp(rng.uniform(np.log(low), np.log(high)))
        snap = rng.standard_normal(len(t)) * .5 + np.sin(2 * np.pi * note * t)
        snap *= np.exp(-t / decay) * np.clip(t / .0003, 0, 1)
        i = int(moment * RATE)
        out[i:i + len(t)] += placed(snap, .8 * rng.uniform(-1, 1)) * 10 ** (rng.uniform(-14, 0) / 20)
    return filtered(out, band(low * .8, high * 1.3))


def bowed(rng, seconds, notes, bend=None, rate=5):
    """Glass rims under a wet finger, a soft chord that never quite holds still."""
    t = times(seconds)
    ears = np.zeros((len(t), 2))
    for note in notes:
        start, shiver = rng.uniform(0, 6.28), wander(rng, seconds, rate)
        for c in (0, 1):
            f = note * (1 + .0013 * shiver + .0004 * wander(rng, seconds, rate)) * (1 if bend is None else bend)
            sway = .7 + .3 * wander(rng, seconds, rate * .7)
            turn = phase(f) + start + .6 * c
            tone = np.sin(turn) + .22 * np.sin(2.32 * turn) + .1 * np.sin(3 * turn)
            ears[:, c] += sway * tone * (notes[0] / note) ** .5
    return norm(ears)


# ------------------------------------------------------------------ mixing

def together(seconds, layers):
    """Layers of (level, sound) or (level, sound, start), added up and cut to length."""
    n = len(times(seconds))
    mix = np.zeros((n, 2))
    for level, sound, at in ((layer + (0,))[:3] for layer in layers):
        i = int(round(at * RATE))
        end = min(n, i + len(sound))
        mix[i:end] += norm(sound, level)[:end - i]
    return mix


def finished(mix, target, start, end, lowest=30):
    """Brought to its loudness the way the shield's sounds are, with both ears equally loud and no click at either end."""
    mix = eased(filtered(mix, high_pass(lowest)), start, end)
    ears = np.sqrt((mix ** 2).mean(0))
    return leveled(mix * ears.mean() / ears, target)


def ridden(mix, share, swell):
    """A hand on the fader: the mix grows by so many dB as the share goes from 0 to 1, whatever happens in it. It is
    only pushed most of the way there, so what happens in it is still heard."""
    n = RATE // 4
    window = np.hanning(n)
    level = np.sqrt(np.convolve((mix ** 2).mean(1), window / window.sum(), "same")) + 1e-6
    wanted = 10 ** (swell / 20 * (share - 1))
    return mix * np.clip((wanted / level) ** .75, 0, 60)[:, None]


# ------------------------------------------------------------------ the sounds

def approach(rng, seconds, threads, dust, low, high, swell, target):
    """Threads of light on their way, faster and faster, until the hush. Nothing in it is struck: every thread and
    every grain swells up and stops short, as if time ran backward into the jump. swell is by how many dB it grows."""
    t = times(seconds)
    tight = seconds - HUSH
    share = np.clip(t / tight, 0, 1)

    strokes = np.zeros((len(t), 2))
    for number, moment in enumerate(moments(rng, threads, tight - .15, 2.3) + .15):
        gone = moment / tight
        note = rng.choice(key(low * 2 ** gone, high * 2 ** (.6 * gone)))
        lasts = min(moment, (.8 - .5 * gone) * rng.uniform(.7, 1.2))
        s = times(lasts)
        u = s / lasts
        f = note * 2 ** (-(.4 + .5 * rng.uniform()) * (1 - u) ** 2) * (1 + .004 * wander(rng, lasts, 45))
        # Light runs along the thread, faster toward the point.
        runs = 1 - .55 * (.5 + .5 * np.cos(phase(7 + 22 * gone + 10 * u) + rng.uniform(0, 6.28)))
        turn = phase(f)
        stroke = sum(level * u ** power * np.sin(ratio * turn + p) for level, power, ratio, p in (
            (1, 2.2, 1, 0), (.5, 2.8, 1.004, 1), (.42, 3, 2.32, 2), (.26, 3.6, 4.25, 3), (.12, 4, 6.63, 4)))
        stroke *= runs * np.clip((lasts - s) / .02, 0, 1) ** 1.5
        side = (-1) ** number * rng.uniform(.4, 1) * (1 - u ** 1.5)
        i = int((moment - lasts) * RATE)
        strokes[i:i + len(s)] += (placed(stroke, side) * (low / note) ** .4 * rng.uniform(.5, 1))[:len(t) - i]

    # The bow wave is a film of soap: light meets its own echo in it, and as the film thins the bands spread and climb.
    def film(moment, f):
        u = np.clip(moment / tight, 0, 1)
        thin = .0052 * (1 - u) ** 1.3 + .00035
        bands = (.5 + .5 * np.cos(2 * np.pi * f * thin)) ** 2
        return u * bands * hump(f, 480 * 2 ** (1.9 * u ** 1.5), .95)

    # What holds the skin tightens: a low fifth that beats faster and is pulled up a tone just before the hush.
    pull = 2 ** (2 / 12 * smooth((share - .72) / .28))
    beat = 1 - .5 * (.5 - .5 * np.cos(phase(1.6 + 9 * share ** 2.2)))
    strain = sum(level * share ** power * np.sin(phase(f * pull) + p) for level, power, f, p in (
        (.8, .6, 2 * D, 0), (.7, .8, 2 * A, 1), (.6, 1.2, 4 * D, 2), (.4, 2, 4 * A, 3), (.2, 3, 8 * E, 4)))
    strain = stereo(strain * beat)

    glitter = grains(rng, seconds, moments(rng, dust, tight - .05, 2.8) + .04, lambda u: 700 * 2 ** (.9 * u),
                     lambda u: 2400 * 2 ** (.9 * u), .05, backward=True)
    mix = together(seconds, [
        (1, strokes),
        (.5, air(rng, seconds, film)),
        (.3, strain),
        (.36, glitter),
        (.5, space(strokes + .4 * glitter, .9, backward=True)),
        (.2, space(strokes, 1.2)),
    ])
    mix = norm(ridden(norm(mix), share, swell) * smooth(t / .15)[:, None])

    # The hush: all of it is sucked through the point, the low first and the finest last, and only a rim of glass and a
    # breath are left, held tight.
    def point(moment, f):
        u = np.clip((moment - tight + .07) / .13, 0, 1)
        return 1 / np.sqrt(1 + (40 * 2 ** (7.5 * u) / np.maximum(f, 1)) ** 6)
    mix = coloured(mix, point) * np.exp(-np.maximum(0, t - tight + .01) / .017)[:, None]
    held = smooth((t - tight + .06) / .1) * smooth((seconds - t) / .05)
    rim = bowed(rng, seconds, [16 * A, 32 * D], bend=2 ** (np.clip((t - tight) / HUSH, 0, 1) ** 2 * .7 / 12))
    breath = norm(air(rng, seconds, lambda moment, f: hump(f, 4200, .5)))
    mix += (.016 * rim + .012 * breath) * held[:, None]
    return finished(mix, target, .02, .004)


def warp_gather():
    """Leaving: threads that brush past from all around, over a low fifth drawn tight."""
    return approach(np.random.default_rng(41), GATHER, threads=46, dust=240, low=6 * D, high=16 * D, swell=44, target=-16)


def warp_herald():
    """Arriving: fewer threads, higher and lighter."""
    return approach(np.random.default_rng(52), HERALD, threads=20, dust=90, low=8 * D, high=16 * A, swell=30, target=-19)


def warp_jump():
    """The needle through the skin: a short tear, a weight that drops away under it, the glass drawn out to the
    vanishing point. What stays behind crumbles, the ring snaps shut with a glint, and the wake thins out."""
    seconds = 3.0
    rng = np.random.default_rng(7)
    t = times(seconds)

    line = drawn(rng, .6, 8 * D, near=.05, far=.6, tones=HULL)
    tear = cracks(rng, 34, .16, 900, 5200)
    skin = air(rng, .4, lambda moment, f: np.exp(-moment / .035) * hump(f, 1500 * 2 ** (-moment / .09), 1.1), window=256)
    plate = sum(level * glass(rng, note, decay, seconds=1) for level, note, decay in (
        (1, 8 * A, .11), (.8, 16 * D, .09), (.5, 16 * E, .16)))
    pressure = air(rng, .9, lambda moment, f: (
        np.minimum(1, moment / .02) * np.exp(-moment / .16) * hump(f, 340 * 2 ** (-moment / .25), .9)))

    # The hull's ghost sounds as a chord of rims, eaten away in smaller and smaller pieces.
    whole = 1 - smooth((t - .15) / .85)
    left = np.clip(1.6 * whole - .3 + .5 * wander(rng, seconds, 36), 0, 1)
    ghost = bowed(rng, seconds, [8 * A, 16 * D, 16 * E, 16 * A]) * (smooth(t / .12) * left * np.exp(-t / .42))[:, None]
    dust = grains(rng, 1.6, .05 + moments(rng, 280, 1.35, .55), lambda u: 1100 - 300 * u, lambda u: 4600 - 2600 * u, .06,
                  thin=1.3)

    # The ring closes like a noose: its tone climbs an octave and stops.
    noose = times(.34)
    u = noose / .34
    turn = phase(16 * D * 2 ** (u ** 3))
    closing = stereo((np.sin(turn) + .4 * np.sin(2.32 * turn)) * u ** 2.5 * np.clip((.34 - noose) / .006, 0, 1))
    snap = together(.25, [(1, glass(rng, 32 * D, .035)), (.6, cracks(rng, 7, .012, 1400, 5200))])
    knock = drop(8 * A, 4 * D, .012, .04, seconds=.3)
    glint = glass(rng, 64 * D, .2, dull=.35, beat=7, attack=.004)

    # Braided filaments: three breaths that wind round each other, from ear to ear and up and down.
    braid = np.zeros((len(t), 2))
    for strand in range(3):
        winding = lambda moment: 2 * np.pi * (.55 * moment + .1 * moment ** 2 + strand / 3)
        def breath(moment, f):
            sway = 2 ** (.45 * np.sin(winding(moment)))
            return hump(f, 16 * A * sway, .07) + .5 * hump(f, 32 * D * sway, .06)
        braid += placed(air(rng, seconds, breath).mean(1), .8 * np.cos(winding(t)))
    braid *= (smooth((t - .1) / .7) * np.exp(-t / .75))[:, None]
    ripple = air(rng, seconds, lambda moment, f: (
        moment / .3 * np.exp(1 - moment / .3) * hump(f, 420 * 2 ** (-moment / .9), .5)), window=2048, alike=0)

    struck = together(seconds, [(.8, needle(1.3, 420, 8000)), (.85, line), (.6, tear), (.5, plate), (.35, skin)])
    shut = together(seconds, [(.32, closing, RING_CLOSES - .34), (.9, snap, RING_CLOSES), (.3, glint, GLINT)])
    return finished(together(seconds, [
        (1, struck),
        (.62, weight(8 * D, 2 * D, .04, .13)),
        (.34, weight(4 * D, D, .06, .2)),
        (.34, pressure),
        (.17, ghost, .03),
        (.22, dust),
        (.26, shut),
        (.16, knock, RING_CLOSES),
        (.12, braid),
        (.12, ripple),
        (.34, space(struck, 2.2)),
        (.14, space(together(seconds, [(1, dust), (.5, ghost), (.8, shut)]), 1.8)),
    ]), target=-10.5, start=.001, end=.5)


def warp_arrive():
    """The jump the other way round: the line comes out of the distance and lands as a hull, which springs once, pushes
    a soft wave ahead of it and cools, ticking."""
    seconds = 2.6
    rng = np.random.default_rng(19)
    t = times(seconds)

    line = drawn(rng, LANDS + .02, 8 * D, near=.012, far=.7, tones=HULL, coming=True)
    # It is stopped as by a spring: the tone swings round its note and settles.
    s = times(.9)
    swing = 1 + .16 * np.exp(-s / .06) * np.cos(2 * np.pi * 11 * s)
    body = sum(level * np.sin(phase(f * swing) + p) * np.exp(-s / decay) for level, f, decay, p in (
        (1, 2 * D, .1, 0), (.7, 2 * A, .09, 1), (.6, 4 * D * 1.01, .09, 2), (.45, 4 * A * 1.06, .07, 3),
        (.3, 8 * E * 1.09, .06, 4)))
    body = stereo(body * np.clip(s / .003, 0, 1))
    shell = sum(level * glass(rng, note, decay, seconds=1) for level, note, decay in (
        (1, 8 * D, .13), (.7, 8 * A, .1), (.5, 16 * E, .07)))
    touch = cracks(rng, 12, .03, 700, 3600)
    wave = air(rng, 1.4, lambda moment, f: (
        moment / .11 * np.exp(1 - moment / .11) * hump(f, 520 * 2 ** (-moment / .22), .9)), alike=0)

    # The hull gives its heat away: a hiss whose tone sinks, and ticks as the metal shrinks, rarer and rarer.
    hiss = air(rng, seconds, lambda moment, f: np.minimum(1, moment / .08) * np.exp(-moment / .42) * (
        hump(f, 5200 * 2 ** (-moment / 1.1), .35) + .5 * hump(f, 2300 * 2 ** (-moment / 1.6), .12)))
    hiss *= (.8 + .2 * wander(rng, seconds, 24))[:, None]
    ticks = np.zeros((len(t), 2))
    moment, gap = .2, .035
    while moment < 1.9:
        note = rng.choice(key(1100, 3000)) * rng.uniform(.96, 1.04)
        tick = glass(rng, note, rng.uniform(.006, .02), dull=.7, attack=.0004)
        tick = norm(tick, 10 ** (rng.uniform(-14, 0) / 20) * np.exp(-moment / .75))
        i = int(moment * RATE)
        ticks[i:i + len(tick)] += tick * [1 + .6 * rng.uniform(-1, 1), 1]
        moment += gap * rng.uniform(.3, 1.8)
        gap *= 1.13
    ticks = filtered(ticks, high_pass(800))
    glow = bowed(rng, seconds, [4 * A, 8 * D, 8 * A, 16 * E], bend=2 ** (-.35 / 12 * np.minimum(1, t / 1.5)))
    glow *= (smooth(t / .15) * np.exp(-t / .45))[:, None]
    dust = grains(rng, seconds, moments(rng, 90, 1.3, .45), lambda u: 900, lambda u: 4200 - 2400 * u, .05, thin=1.3)

    struck = together(seconds, [(.75, line), (.8, shell, LANDS), (.4, touch, LANDS)])
    return finished(together(seconds, [
        (1, struck),
        (.8, body, LANDS),
        (.35, weight(4 * A, 2 * D, .03, .1), LANDS),
        (.5, wave, LANDS),
        (.1, hiss, LANDS),
        (.24, ticks),
        (.07, glow, LANDS),
        (.12, dust, LANDS),
        (.28, space(struck, 1.8)),
        (.05, space(ticks + dust, 1.4)),
    ]), target=-12, start=.001, end=.5)


def warp_pass(number):
    """One more Dart through the skin: only the light of it, and nothing low, so that dozens can follow the first."""
    note, near, seconds, tones = (
        (8 * A, .060, .62, [1, 1.5, 2.32, 4.25, 6.63]),
        (16 * D, .075, .55, [1, 1.5, 2.25, 4.25]),
        (8 * D, .042, .70, [1, 2.25, 2.98, 4.25, 6.63]),
        (16 * E, .090, .50, [1, 1.34, 2.32, 3.98]),
    )[number - 1]
    rng = np.random.default_rng(60 + number)
    line = drawn(rng, seconds * .8, note, near, far=1.15, tones=tones, grip=.6)
    # It leaves a little to one side, the next one to the other.
    line = .5 * line + .5 * placed(line.mean(1), (-1) ** number * np.linspace(.1, .45, len(line)))
    tear = cracks(rng, 7, .04, 1200, 4800)
    dust = grains(rng, seconds, .04 + moments(rng, 16, seconds * .6, .6), lambda u: 1100, lambda u: 4600, .035)
    struck = together(seconds, [
        (1, line), (.4, needle(.7, 700, 6500)), (.35, tear), (.22, glass(rng, note, .06))])
    return finished(together(seconds, [(1, struck), (.12, dust), (.3, space(struck, .8))]), target=-18, start=.0015,
                    end=.22, lowest=230)


def warp_fall(number):
    """One more Dart out of the distance: down to its note, and a light touch as it lands."""
    note, near, seconds, tones = (
        (8 * A, .014, .50, [1, 1.5, 2.32, 4.25, 6.63]),
        (16 * D, .018, .42, [1, 1.5, 2.25, 4.25]),
        (16 * E, .011, .60, [1, 1.34, 2.32, 2.98, 3.98]),
    )[number - 1]
    rng = np.random.default_rng(80 + number)
    line = drawn(rng, LANDS + .01, note, near, far=.8, tones=tones, coming=True, grip=.6)
    knock = drop(note * 2.5, note, .009, .025, seconds=.2)
    touch = cracks(rng, 5, .012, 1000, 3800)
    dust = grains(rng, seconds, LANDS + moments(rng, 14, seconds - LANDS - .1, .6), lambda u: 1100, lambda u: 3800, .03)
    struck = together(seconds, [
        (.8, line), (.6, glass(rng, note, .055), LANDS), (.45, knock, LANDS), (.3, touch, LANDS)])
    return finished(together(seconds, [(1, struck), (.1, dust), (.3, space(struck, .7))]), target=-18, start=.0015,
                    end=.2, lowest=210)


if __name__ == "__main__":
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else SOUNDS
    folder.mkdir(parents=True, exist_ok=True)
    for name, sound in (
        ("WarpGather", warp_gather()),
        ("WarpJump", warp_jump()),
        ("WarpHerald", warp_herald()),
        ("WarpArrive", warp_arrive()),
        *((f"WarpPass{number}", warp_pass(number)) for number in (1, 2, 3, 4)),
        *((f"WarpFall{number}", warp_fall(number)) for number in (1, 2, 3)),
    ):
        write(folder / f"{name}.wav", sound)
        print(f"{name}.wav  {len(sound) / RATE:.2f} s")
