"""Arrange unscaled Sandbox crops and verify the lossless playback against the camera frames."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

source = Path("Temp/DartDrive")
output = Path("Art/Darts/renders/battlefield/drive")
output.mkdir(exist_ok=True, parents=True)
title = ImageFont.truetype("segoeuib.ttf", 25)
label = ImageFont.truetype("segoeui.ttf", 18)
board = Image.new("RGB", (1392, 1024), "#0a0e19")
draw = ImageDraw.Draw(board)
draw.text((24, 16), "Dart propulsion", "#f0f5ff", font=title)
draw.text((1368, 24), "Sandbox    /    0.24 units    /    Native pixels", "#97b8d3", font=label, anchor="ra")


def place(name, x, y):
    with Image.open(source / f"sandbox-{name}.png") as crop:
        board.paste(crop, (x, y))


place("states", 24, 100)
for i, text in enumerate(["Launch", "Hot coast", "Cooling", "Cold coast", "Pitch", "Brake", "Pitch back", "At rest"]):
    draw.text((134 + i * 160, 66), text, "#71cfff", font=label, anchor="ma")
draw.text((24, 692), "Closest zoom    /    Flight in three paints, then a roll and a descent viewed at 57°", "#96b6ce", font=label)
draw.text((24, 748), "Standard zoom    /    26 pixels per Dart", "#f0f5ff", font=label)
place("standard", 24, 788)
for i, (n, text) in enumerate([(0, "Launch"), (3, "Cold coast"), (5, "Tail-first brake")]):
    x = 520 + 284 * i
    draw.text((x, 748), text, "#71cfff", font=label)
    with Image.open(source / f"sandbox-small{n}.png") as crop:
        board.paste(crop.crop((28, 0, 302, 208)), (x, 788))
board.save(output / "drive.png")

frames = [Image.open(source / f"sandbox-step{i}.png") for i in range(192)]
times = [round(i * 1000 / 24) for i in range(len(frames) + 1)]
path = output / "drive.webp"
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
