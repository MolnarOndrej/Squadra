"""Pack the Showcase camera crops and check every decoded frame, including merged holds."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path("Temp/DartFlight")
samples = (root / "frames.txt").read_text().splitlines()
times = [round(i * 1000 / 24) for i in range(len(samples) + 1)]
frames = [Image.open(root / f"{i}.png") for i in range(len(samples))]
output = Path("Art/Darts/renders/flight")
output.mkdir(exist_ok=True)


def full_pose(move):
    # The return is the three-quarter view. Follow each pose if the tempo changes.
    for i in range(len(samples) // 2, len(samples)):
        name, amount = samples[i].split()[-2:]
        if name == move and float(amount.replace(",", ".")) == 1:
            return i
    raise ValueError(f"No full {move} pose in the return leg")


board = Image.new("RGB", (1728, 1316), "#0a0e19")
draw = ImageDraw.Draw(board)
title = ImageFont.truetype("segoeuib.ttf", 28)
label = ImageFont.truetype("segoeui.ttf", 21)
draw.text((24, 15), "Dart flight    /    Three positioning nozzles", "#f0f5ff", font=title)
draw.text((1704, 20), "Showcase     •     Unity", "#97b8d3", font=label, anchor="ra")

tiles = [(96, 0, 180, "Launch burn"), (124, 142, 180, "Dark coast"), (159, 280, 180, "Pitch into the flip"),
         (178, 412, 180, "Tail-first brake"), (194, 360, 180, "Continuous return pitch"),
         (215, 370, 180, "Nose-first arrival"), (full_pose("RollLeft"), 250, 280, "Roll and slide"),
         (full_pose("Lift"), 110, 30, "Lift"), (full_pose("Lower"), 110, 360, "Descent")]
for k, (frame, left, top, caption) in enumerate(tiles):
    x, y = 24 + 564 * (k % 3), 68 + 412 * (k // 3)
    draw.text((x, y), f"{times[frame] / 1000:05.2f} s", "#71cfff", font=label)
    draw.text((x + 110, y), caption, "#edf3ff", font=label)
    board.paste(frames[frame].crop((left, top, left + 552, top + 360)), (x, y + 36))
board.save(output / "flight.png")

path = output / "flight.webp"
frames[0].save(path, save_all=True, append_images=frames[1:], lossless=True, method=1,
               duration=[b - a for a, b in zip(times, times[1:])], loop=0)
with Image.open(path) as loop:
    i = 0
    for j in range(loop.n_frames):
        loop.seek(j)
        rgb = loop.convert("RGB").tobytes()
        until = loop.info["timestamp"] + loop.info["duration"]
        while i < len(frames) and times[i] < until:
            assert rgb == frames[i].convert("RGB").tobytes(), i
            frames[i].close()
            i += 1
    assert i == len(frames) and until == times[-1]
    print(f"{i} Unity frames verified, {until} ms")
