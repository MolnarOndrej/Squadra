"""Makes the sounds of the Dart's shield.

    python Art/DodgePractice/shield-sounds/make_shield_sounds.py [folder]

Writes them to the folder, or to Assets/Squadra/DodgePractice/Sounds without one:

    ShieldImpact  a shot striking the shield
    ShieldRay     a wide ray striking it
    ShieldBreak   the shield breaking
    ShieldHum     the shield answering whatever struck it; the game fades it out, sooner after a weaker hit
    ShieldLow     the shield running low
    ShieldDust    a cloud of dust striking the shield, all of its grains in one sound

ShieldHum and ShieldLow are shaped from the takes beside this script, which ElevenLabs generated from the words in their names. The
others come from nothing but oscillators, noise and a model of a struck wire. The same script always gives the same
files. Needs numpy.
"""
import sys
import wave
from pathlib import Path

import numpy as np

RATE = 48000
TAKES = Path(__file__).resolve().parent / "takes"
SOUNDS = Path(__file__).resolve().parents[3] / "Assets/Squadra/DodgePractice/Sounds"


# ------------------------------------------------------------------ building blocks

def times(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def phase(frequency):
    return 2 * np.pi * np.cumsum(frequency) / RATE


def stereo(left, right=None):
    return np.stack([left, left if right is None else right], 1)


def norm(sound, level=1):
    return sound / np.abs(sound).max() * level


def envelope(t, attack, decay):
    return np.clip(t / attack, 0, 1) * np.exp(-np.maximum(0, t) / decay)


def high_pass(cutoff):
    return lambda f: 1 / np.sqrt(1 + (cutoff / np.maximum(f, 1e-3)) ** 4)


def low_pass(cutoff):
    return lambda f: 1 / np.sqrt(1 + (f / cutoff) ** 4)


def band(low, high):
    return lambda f: high_pass(low)(f) * low_pass(high)(f)


def filtered(sound, response):
    n = len(sound) + RATE // 2
    spectrum = np.fft.rfft(sound, n, axis=0) * response(np.fft.rfftfreq(n, 1 / RATE))[:, None]
    return np.fft.irfft(spectrum, n, axis=0)[:len(sound)]


def wire(length, seconds, echoes, back, low, high, damp=16000, tilt=.2, wide=.012):
    """A struck steel wire. High notes run along it faster than low ones, so the blow arrives as a falling chirp and
    comes back from the wire's ends, longer drawn each time. That is the ricochet in every sound here."""
    n = int(seconds * RATE) * 2
    f = np.fft.rfftfreq(n, 1 / RATE)
    ears = []
    for a in (length * (1 - wide), length * (1 + wide)):
        h = sum(back ** k * (-1) ** k * np.exp(-4j * np.pi * a * (2 * k + 1) * np.sqrt(f) - (2 * k + 1) * f / damp)
                for k in range(echoes))
        ears.append(np.fft.irfft(h * band(low, high)(f) * np.maximum(f, 40) ** -tilt, n)[:n // 2])
    return norm(np.stack(ears, 1))


def drop(start, end, glide, decay, seconds=.6):
    """A low sine that falls fast to its note: the weight of a blow."""
    t = times(seconds)
    return stereo(np.sin(phase(end + (start - end) * np.exp(-t / glide))) * envelope(t, .002, decay))


def ping(carrier, ratio, index, index_decay, decay, bend, bend_time, seconds=.8):
    """A short electronic tone, bright at first, that falls to its note."""
    t = times(seconds)
    f = carrier * (1 + bend * np.exp(-t / bend_time))
    m = index * np.exp(-t / index_decay)
    left = np.sin(phase(f) + m * np.sin(phase(f * ratio)))
    right = np.sin(phase(f * 1.003) + m * np.sin(phase(f * ratio) + .6))
    return stereo(left, right) * envelope(t, .001, decay)[:, None]


def burst(rng, low, high, decay, seconds=.3):
    noise = rng.standard_normal((int(seconds * RATE), 2))
    noise[:, 1] = .6 * noise[:, 0] + .8 * noise[:, 1]
    return norm(filtered(noise * envelope(times(seconds), .0005, decay)[:, None], band(low, high)))


def glints(rng, low, high, count, decay, rate, depth, seconds=.9):
    """Quiet glassy notes that beat against each other, each ear a little apart."""
    t = times(seconds)
    left = right = 0
    for f in np.geomspace(low, high, count) * rng.uniform(.97, 1.03, count):
        level = (low / f) ** .6
        fade = np.exp(-t / (decay * rng.uniform(.6, 1.15) * (low / f) ** .25))
        p, q = rng.uniform(0, 6.28, 2)
        beat = 2 * np.pi * rate * rng.uniform(.85, 1.15) * t + q
        turn = phase(f * np.ones(len(t)))
        left = left + level * np.sin(turn + p) * fade * (1 - depth * .5 * (1 + np.sin(beat)))
        right = right + level * np.sin(turn * 1.0012 + p) * fade * (1 - depth * .5 * (1 + np.sin(beat + 1.3)))
    return norm(np.stack([left, right], 1) * np.clip(t / .006, 0, 1)[:, None])


def sliding_comb(sound, start, end, glide, level):
    """The sound against a copy of itself whose delay slides, which gives energy its moving, hollow tone."""
    at = np.arange(len(sound))
    back = at - (end + (start - end) * np.exp(-at / RATE / glide)) * RATE
    return sound + level * np.stack([np.interp(back, at, sound[:, c], left=0) for c in (0, 1)], 1)


def flow(rng, seconds, low, high, decay):
    """Plasma running on over the shield: air through a sliding comb, one long breath without a break."""
    t = times(seconds)
    air = filtered(rng.standard_normal((len(t), 2)), band(low, high))
    return norm(sliding_comb(air, .0012, .0075, seconds * .4, .8) * (np.clip(t / .03, 0, 1) * np.exp(-t / decay))[:, None])


def room(sound, level, seconds):
    rng = np.random.default_rng(3)
    n = int(seconds * 3 * RATE)
    tail = filtered(rng.standard_normal((n, 2)) * np.exp(-np.arange(n) / RATE / seconds * 3)[:, None], band(300, 6000))
    tail /= np.sqrt((tail ** 2).sum(0))
    m = len(sound) + n
    echo = np.fft.irfft(np.fft.rfft(sound, m, axis=0) * np.fft.rfft(tail, m, axis=0), m, axis=0)
    return np.pad(sound, ((0, n), (0, 0))) + level * echo


# ------------------------------------------------------------------ mixing

def loudness(sound, window=.2):
    """The loudest fifth of a second in dB, weighted roughly as ears weigh it."""
    ear = lambda f: high_pass(60)(f) * (1 + .58 * (f ** 2 / (f ** 2 + 1700 ** 2)))
    power = (filtered(sound, ear) ** 2).mean(1)
    n = int(window * RATE)
    total = np.cumsum(np.pad(power, (0, n)))
    return 10 * np.log10((total[n:] - total[:-n]).max() / n + 1e-12)


def limited(sound, top=.89):
    level = np.abs(sound)
    knee = .6 * top
    return np.sign(sound) * np.where(level < knee, level, knee + (top - knee) * np.tanh((level - knee) / (top - knee)))


def mixed(layers, echo, echo_seconds, seconds, target, drive=0):
    """Layers of (level, sound) or (level, sound, start), brought to the target loudness by one gain and one soft
    limit, so nothing is squeezed to be loud."""
    layers = [(layer + (0,))[:3] for layer in layers]
    mix = np.zeros((max(len(sound) + int(at * RATE) for _, sound, at in layers), 2))
    for level, sound, at in layers:
        i = int(at * RATE)
        out = min(len(sound) // 3, RATE // 6)
        fade = np.concatenate([np.ones(len(sound) - out), .5 + .5 * np.cos(np.linspace(0, np.pi, out))])
        mix[i:i + len(sound)] += norm(sound, level) * fade[:, None]
    mix = norm(filtered(mix, high_pass(32)))
    if drive:
        mix = np.tanh(mix * drive) / np.tanh(drive)
    mix = room(mix, echo, echo_seconds)[:int(seconds * RATE)]
    out = int(min(.25, seconds * .35) * RATE)
    mix[-out:] *= (np.cos(np.linspace(0, np.pi, out))[:, None] + 1) / 2

    low, high = -30, 4.5
    for _ in range(12):
        gain = (low + high) / 2
        if loudness(limited(norm(mix) * 10 ** (gain / 20))) < target:
            low = gain
        else:
            high = gain
    return limited(norm(mix) * 10 ** (gain / 20))


# ------------------------------------------------------------------ the sounds

def shield_impact():
    """A shot glancing off the shield: a fast falling chirp that comes back twice, fainter, a short ping and a little
    weight."""
    rng = np.random.default_rng(8)
    return mixed([
        (1, wire(1.0, .8, echoes=4, back=.55, low=300, high=6500)),
        (.42, drop(300, 84, .024, .06)),
        (.62, ping(720, 1.5, 1.6, .05, .07, bend=1.3, bend_time=.045)),
        (.3, burst(rng, 1800, 9000, .005)),
        (.12, glints(rng, 1400, 5200, 7, .12, rate=22, depth=.3), .01),
    ], echo=.13, echo_seconds=.25, seconds=.75, target=-12)


def shield_ray():
    """A wide ray striking the whole shield: the shot's ricochet, larger and deeper, and its energy flowing on over the
    shield until it runs out."""
    seconds = 1.5
    rng = np.random.default_rng(22)
    return mixed([
        (1, wire(1.9, seconds, echoes=4, back=.58, low=170, high=6000)),
        (.45, drop(260, 66, .035, .12)),
        (.5, ping(360, 1.5, 1.9, .09, .13, bend=1.3, bend_time=.08)),
        (.26, burst(rng, 1200, 8000, .008)),
        (.55, flow(np.random.default_rng(22), seconds, 350, 3800, .42), .01),
        (.12, glints(rng, 1100, 4600, 9, .24, rate=20, depth=.3, seconds=seconds), .01),
    ], echo=.16, echo_seconds=.35, seconds=seconds, target=-10.5)


def shield_break():
    """The shield losing its power: a jolt, then its hum sliding down as its brightness closes, flickering and
    spitting sparks, until nothing is left."""
    note, fall, curve, seconds, flicker, sparks = 130, .26, 1.1, 2.8, .65, 16
    rng = np.random.default_rng(16)
    t = times(seconds)
    gone = t / seconds
    slide = fall + (1 - fall) * (1 - np.clip(gone, 0, 1)) ** curve

    left = right = 0
    for h in range(1, 26):
        level = h ** -.62 * (1.25 if h % 2 else .8) * np.exp(-(h * note * slide) / (420 + 4200 * (1 - gone) ** 1.8))
        p = rng.uniform(0, 6.28)
        left = left + level * np.sin(phase(note * h * slide * 1.004) + p)
        right = right + level * np.sin(phase(note * h * slide * .996) + p * 1.1)
    buzz = 1 - .35 * (.5 + .5 * np.sin(phase(31 * slide + 4)))
    steps = np.arange(0, seconds + .1, .045)
    dips = np.clip(rng.uniform(-.8, 1, len(steps)), 0, 1) * np.interp(steps, [0, .25 * seconds, .8 * seconds], [0, 1, .6])
    steady = np.interp(t, steps, 1 - flicker * dips)
    hum = np.stack([left, right], 1) * (buzz * steady * np.clip(t / .004, 0, 1) * (1 - gone) ** 1.1)[:, None]
    hum = sliding_comb(hum, .0018, .0095, seconds * .5, .6)

    spits = np.zeros((len(t), 2))
    for at in np.sort(rng.uniform(.04, .62, sparks)) * seconds:
        spit = burst(rng, 1200, 8000, rng.uniform(.004, .014), seconds=.09) * rng.uniform(.3, 1)
        i = int(at * RATE)
        n = min(len(spit), len(spits) - i)
        spits[i:i + n] += spit[:n]
    air = filtered(rng.standard_normal((len(t), 2)), band(500, 3500)) * np.exp(-t / (seconds * .22))[:, None]

    return mixed([
        (1, filtered(hum, high_pass(70))),
        (.65, wire(.95, .7, echoes=3, back=.4, low=150, high=8000)),
        (.45, drop(240, 58, .05, .14)),
        (.14, air),
        (.3, burst(rng, 800, 7000, .02)),
        (.2, spits),
    ], echo=.16, echo_seconds=.5, seconds=3.1, target=-12.5, drive=1.2)


def shield_hum():
    """The field's hum, breaking up as the shield's light does when it flares. It holds its level to the end, because
    the game fades it out by how hard the shield was struck."""
    seconds, join = 1.2, .1
    take = filtered(filtered(read(TAKES / "unstable-energy-shield.wav"), high_pass(45)), high_pass(90))[int(.25 * RATE):]
    # The take is too short for the longest hum, so it runs on into itself.
    n = int(join * RATE)
    blend = np.sqrt(np.linspace(0, 1, n))[:, None]
    hum = np.concatenate([take[:-n], take[-n:] * blend[::-1] + take[:n] * blend, take[n:]])[:int(seconds * RATE)]

    # Each step of the flicker is as bright as ShieldWear.Sputter makes it 2.7 seconds in.
    caught = np.sin(np.floor((times(seconds) + 2.7) * 26) * 12.9898) * 43758.5453
    steps = .35 + .65 * (caught - np.floor(caught))
    soft = np.hanning(int(.006 * RATE))
    steps = np.convolve(steps, soft / soft.sum(), "same")
    hum = room(hum * steps[:, None], .12, .2)[:int(seconds * RATE)]
    return leveled(eased(hum, .012, .05), -10)


def shield_low():
    """The shield running low: one unsteady flicker of the field."""
    return leveled(eased(filtered(read(TAKES / "energy-shield-flicker.wav"), high_pass(45)), .004, .12), -15)


def shield_dust():
    """A cloud of dust striking the shield. There is no blow in it, only electricity: it catches, buzzes unevenly for a
    moment, lets go and catches again, more and more rarely."""
    seconds = 1.3
    rng = np.random.default_rng(4)
    sparks, at = [], 0
    while at < .95:
        count, gap = rng.integers(5, 16), rng.uniform(.0045, .009)
        sparks += [at + k * gap * rng.uniform(.8, 1.2) + rng.uniform(0, .0012) for k in range(count) for _ in range(3)]
        at += count * gap + rng.uniform(.015, .05) + at * .09

    crackle = np.zeros((int((seconds + .2) * RATE), 2))
    for at in sparks:
        if at >= 1.2:
            continue
        decay = rng.uniform(.0006, .002)
        t = np.arange(int(decay * 7 * RATE)) / RATE
        spark = rng.standard_normal(len(t)) * np.exp(-t / decay) * np.clip(t / .0004, 0, 1)
        side = .5 + .7 * rng.uniform(-.5, .5)
        i = int(at * RATE)
        crackle[i:i + len(t)] += spark[:, None] * np.sqrt([1 - side, side]) * 10 ** (rng.uniform(-8, 0) / 20)
    crackle = filtered(crackle, band(1500, 8500))[:int(seconds * RATE)]

    t = times(seconds)
    fade = np.where(t < .3, 1, np.exp(-np.maximum(0, t - .3) / .32))
    crackle = room(crackle * fade[:, None], .1, .2)[:len(t)]
    return leveled(eased(crackle, .004, .3), -19)


def eased(sound, start, end):
    """The sound without a click at its start or its end."""
    sound = sound.copy()
    n = int(start * RATE)
    sound[:n] *= (.5 - .5 * np.cos(np.linspace(0, np.pi, n)))[:, None]
    n = int(end * RATE)
    sound[-n:] *= (.5 + .5 * np.cos(np.linspace(0, np.pi, n)))[:, None]
    return sound


def leveled(sound, target):
    return limited(sound * 10 ** ((target - loudness(sound)) / 20))


def read(path):
    with wave.open(str(path)) as file:
        sound = np.frombuffer(file.readframes(file.getnframes()), "<i2").reshape(-1, file.getnchannels()) / 32768
    return np.repeat(sound, 2, 1) if sound.shape[1] == 1 else sound


def write(path, sound):
    with wave.open(str(path), "wb") as file:
        file.setnchannels(2)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((np.clip(sound, -1, 1) * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else SOUNDS
    for name, sound in (
        ("ShieldImpact", shield_impact()),
        ("ShieldRay", shield_ray()),
        ("ShieldBreak", shield_break()),
        ("ShieldHum", shield_hum()),
        ("ShieldLow", shield_low()),
        ("ShieldDust", shield_dust()),
    ):
        write(folder / f"{name}.wav", sound)
        print(f"{name}.wav  {len(sound) / RATE:.2f} s")
