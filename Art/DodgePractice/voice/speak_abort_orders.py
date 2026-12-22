"""Has a voice on elevenlabs.io speak the ten orders to abort Dodge Practice, one recording each.

Each run speaks them anew, a little differently, and uses about 500 characters of the ElevenLabs plan. The recordings go
to Assets/Squadra/DodgePractice/Sounds/AbortOrder01.wav and so on, mono, ready to play: without the silence around the
words or the rumble below the voice, and each as loud as the others. The words shown with each are
DodgeSoundBuilder.AbortOrders, in the same order.

It needs `python -m pip install elevenlabs numpy` and a key: `npx -y @elevenlabs/cli@latest onboard init`, run in the
repository's root, signs in and puts one into .env there, which Git ignores. Only this script reads it, never the game.

    python Art/DodgePractice/voice/speak_abort_orders.py                     all ten, into the project
    python Art/DodgePractice/voice/speak_abort_orders.py --only 3 7          new takes of the third and the seventh
    python Art/DodgePractice/voice/speak_abort_orders.py --voice ID --out F  another voice, into the folder F
"""

import argparse
import concurrent.futures
import io
import os
import pathlib
import wave

import numpy as np
from elevenlabs import ElevenLabs, VoiceSettings

ROOT = pathlib.Path(__file__).resolve().parents[3]
SOUNDS = ROOT / "Assets/Squadra/DodgePractice/Sounds"
VOICE = "qQ6yw8h6WDUGtFoZPHRq"  # "Jacob L. - Military & Tactical Commander" in the voice library

RATE = 44100
RUMBLE = 70  # Hz: what lies below is cut
LOUDNESS = 0.158  # about -16 dB on average
PEAK = 0.89  # about -1 dB, the most a loud consonant may reach

# What is said, each with how it is said in brackets, which isn't spoken.
LINES = [
    "[urgent] Shield's down! Abort and recharge.",
    "[urgent] Shield's gone. Break off, now!",
    "[confident] That's a wrap, pilot. Get back to base.",
    "[urgent] We're out of shield. Pull out!",
    "[commanding] Disengage! Return to base.",
    "[urgent] Shield at zero. Get out of there!",
    "[firm] No shield, no fight. Fall back and recharge.",
    "[commanding] Cease fire! Dart, punch it for home.",
    "[energetic] Run's over. Hit the thrusters and go!",
    "[wry] You took a beating, pilot. Go recharge.",
]


def main():
    options = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    options.add_argument("--voice", default=VOICE, help="the voice's id on elevenlabs.io")
    options.add_argument("--out", type=pathlib.Path, default=SOUNDS, help="the folder the recordings go to")
    options.add_argument("--only", type=int, nargs="+", default=range(1, len(LINES) + 1), help="the lines to speak")
    chosen = options.parse_args()

    client = ElevenLabs(api_key=key())
    chosen.out.mkdir(parents=True, exist_ok=True)

    def record(number):
        write(chosen.out / f"AbortOrder{number:02}.wav", speak(client, chosen.voice, LINES[number - 1]))

    # The first use of a library voice adds it to the account's own, which fails when several lines ask for it at once.
    # The rest go three at a time, as many as a small plan allows.
    first, *rest = chosen.only
    record(first)
    with concurrent.futures.ThreadPoolExecutor(3) as pool:
        list(pool.map(record, rest))


def key():
    """The environment's key, or the one in .env."""
    if "ELEVENLABS_API_KEY" in os.environ:
        return os.environ["ELEVENLABS_API_KEY"]
    env = ROOT / ".env"
    for line in env.read_text("utf-8-sig").splitlines() if env.exists() else []:
        name, _, value = line.partition("=")
        if name.strip() == "ELEVENLABS_API_KEY":
            return value.strip().strip("\"'")
    raise SystemExit("No ElevenLabs key: run `npx -y @elevenlabs/cli@latest onboard init` in the repository's root.")


def speak(client, voice, line):
    """One line's samples, ready to play."""
    spoken = client.text_to_speech.convert(
        text=line,
        voice_id=voice,
        model_id="eleven_v4",
        output_format="wav_32000",  # the best without a Pro plan
        voice_settings=VoiceSettings(stability=0.35, similarity_boost=0.8),
    )
    with wave.open(io.BytesIO(b"".join(spoken))) as source:
        rate, channels = source.getframerate(), source.getnchannels()
        samples = np.frombuffer(source.readframes(source.getnframes()), "<i2").reshape(-1, channels).mean(1) / 32768
    return cleaned(samples, rate)


def cleaned(samples, rate):
    """The words from the first to the last, without the rumble below the voice and as loud as every other order."""
    # Straight lines between the samples take a little off the highs. The takes in the game were made this way, so a
    # new one keeps to it to sound like the rest.
    samples = np.interp(np.arange(len(samples) * RATE // rate) * rate / RATE, np.arange(len(samples)), samples)

    # A two-pole high-pass.
    n = len(samples) + RATE // 2
    s = 1j * np.fft.rfftfreq(n, 1 / RATE) / RUMBLE
    samples = np.fft.irfft(np.fft.rfft(samples, n) * s * s / (s * s + s / 0.7 + 1), n)[:len(samples)]

    heard = np.flatnonzero(np.abs(samples) > 0.01 * np.abs(samples).max())
    start, end = max(0, heard[0] - int(0.03 * RATE)), min(len(samples), heard[-1] + int(0.1 * RATE))
    samples = samples[start:end]

    # Eased in and out over a few milliseconds so the cut doesn't click.
    rise, fall = int(0.003 * RATE), int(0.02 * RATE)
    samples[:rise] *= np.linspace(0, 1, rise)
    samples[-fall:] *= np.linspace(1, 0, fall)

    # Leveled by its loudness rather than its peak, which one hard consonant can set.
    return samples * min(LOUDNESS / np.sqrt(np.mean(samples ** 2)), PEAK / np.abs(samples).max())


def write(path, samples):
    with wave.open(str(path), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes((np.clip(samples, -1, 1) * 32767).astype("<i2").tobytes())
    print(f"{path.name}  {len(samples) / RATE:.2f} s, peak {np.abs(samples).max():.2f}")


if __name__ == "__main__":
    main()
