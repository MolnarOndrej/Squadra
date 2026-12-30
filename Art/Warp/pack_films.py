"""Lays the pictures ReviewWarp.cs takes out as contact sheets and packs them as films.

    python Art/Warp/pack_films.py sheet Logs/Warp/films/rear-leaving --columns 4 --seconds="-1.5,-0.5,-0.1,0,0.1,0.3,0.8,1.5"
    python Art/Warp/pack_films.py film  Logs/Warp/films/rear-leaving --fps 30

A sheet takes the picture nearest to each of the given seconds round the first jump, or all of them. Needs Pillow.
"""
import argparse
from pathlib import Path

from PIL import Image, ImageDraw


def pictures(folder):
    return sorted((float(path.stem), path) for path in Path(folder).glob("*.jpg"))


def sheet(folder, seconds, columns, width, output):
    shown = pictures(folder)
    if seconds:
        shown = [min(shown, key=lambda one: abs(one[0] - wanted)) for wanted in seconds]
    cells = []
    for second, path in shown:
        image = Image.open(path).convert("RGB")
        image = image.resize((width, round(width * image.height / image.width)), Image.LANCZOS)
        ImageDraw.Draw(image).text((8, 6), f"{second:+.2f} s", fill=(255, 255, 255))
        cells.append(image)
    rows = -(-len(cells) // columns)
    high = cells[0].height
    whole = Image.new("RGB", (columns * width + 4 * (columns - 1), rows * high + 4 * (rows - 1)), (60, 60, 60))
    for i, cell in enumerate(cells):
        whole.paste(cell, (i % columns * (width + 4), i // columns * (high + 4)))
    whole.save(output, quality=92)


def film(folder, fps, width, output):
    frames = []
    for _, path in pictures(folder):
        image = Image.open(path).convert("RGB")
        frames.append(image.resize((width, round(width * image.height / image.width)), Image.LANCZOS))
    frames[0].save(output, save_all=True, append_images=frames[1:], duration=round(1000 / fps), loop=0, quality=80, method=2)


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("what", choices=["sheet", "film"])
    parser.add_argument("folder")
    parser.add_argument("--seconds", default="")
    parser.add_argument("--columns", type=int, default=4)
    parser.add_argument("--width", type=int, default=640)
    parser.add_argument("--fps", type=float, default=30)
    parser.add_argument("--output")
    args = parser.parse_args()
    folder = Path(args.folder)
    if args.what == "sheet":
        seconds = [float(second) for second in args.seconds.split(",") if second]
        sheet(folder, seconds, args.columns, args.width, args.output or f"{folder}.jpg")
    else:
        film(folder, args.fps, args.width, args.output or f"{folder}.webp")


if __name__ == "__main__":
    main()
