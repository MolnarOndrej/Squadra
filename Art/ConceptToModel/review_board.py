"""Composes a review board: for each numbered feature, the concept's crop beside the model's crop at the same
height, with the number and name, so the author can answer by number ("3: thinner, 7: should be gray").

    python Art/ConceptToModel/review_board.py <board.json> <out.png>

board.json:
    {
      "title": "Dart A, round 4",
      "height": 220,                            each row's picture height in pixels (default 220)
      "reference": "Art/Darts/reference/dart-concept-a2-interceptor.png",
      "model": {"image": "Art/Darts/renders/a/concept-top.png", "offset": [-40, 350]},
      "rows": [
        {"n": 3, "name": "gun", "box": [585, 380, 130, 45], "note": "rear now under the ledge"},
        {"n": 2, "name": "sensor vent", "reference": {"image": "...", "box": [740, 420, 130, 50]},
         "model": {"image": "...", "box": [700, 590, 130, 50]}},
        ...
      ]
    }

A box is [left, top, width, height] in an image's pixels. A row's "box" is in the reference image; the model's
crop is the same box moved by the model's "offset" (for a look script's concept comparison, where the model
sits under the reference: minus the compared region's left, plus its height minus its top). A row can give
its own "reference" and "model" instead. Each crop is scaled to the row height, so give both the same aspect
ratio to compare at one scale.
"""

import argparse
import json

from PIL import Image, ImageDraw, ImageFont

ACCENT = (255, 209, 102)
TEXT = (230, 236, 255)
DIM = (135, 145, 176)
PANEL = (17, 24, 35)


def font(size):
    try:
        return ImageFont.truetype("arial.ttf", size)
    except OSError:
        return ImageFont.load_default(size=size)


def sources(spec, row):
    """The reference and model crops for a row: its own, or the board's images with the row's box."""
    if "box" not in row:
        return row["reference"], row["model"]
    left, top, width, height = row["box"]
    model = spec["model"]
    dx, dy = model.get("offset", (0, 0))
    return ({"image": spec["reference"], "box": row["box"]},
            {"image": model["image"], "box": [left + dx, top + dy, width, height]})


def crop(source, height):
    left, top, width, h = source["box"]
    piece = Image.open(source["image"]).convert("RGB").crop((left, top, left + width, top + h))
    return piece.resize((max(1, round(width * height / h)), height), Image.LANCZOS)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("board")
    parser.add_argument("out")
    args = parser.parse_args()
    spec = json.load(open(args.board, encoding="utf-8"))
    height = spec.get("height", 220)
    big, small = font(26), font(18)

    rows = []
    for row in spec["rows"]:
        reference, model = sources(spec, row)
        rows.append((row, crop(reference, height), crop(model, height)))
    label_width, gap = 240, 16
    width = label_width + max(r.width + m.width for _, r, m in rows) + 3 * gap
    title_height = 56
    sheet = Image.new("RGB", (width, title_height + len(rows) * (height + gap) + gap), PANEL)
    draw = ImageDraw.Draw(sheet)
    draw.text((gap, 14), spec.get("title", "Review"), fill=TEXT, font=big)
    y = title_height
    for row, reference, model in rows:
        draw.text((gap, y + 8), str(row["n"]), fill=ACCENT, font=font(40))
        draw.text((gap, y + 62), row["name"], fill=TEXT, font=small)
        x = gap
        words, line = row.get("note", "").split(), ""
        note_y = y + 92
        for word in words:
            if len(line) + len(word) > 22:
                draw.text((x, note_y), line, fill=DIM, font=small)
                note_y += 22
                line = ""
            line += word + " "
        if line:
            draw.text((x, note_y), line, fill=DIM, font=small)
        sheet.paste(reference, (label_width + gap, y))
        sheet.paste(model, (label_width + 2 * gap + reference.width, y))
        draw.text((label_width + gap + 6, y + 4), "concept", fill=DIM, font=small)
        draw.text((label_width + 2 * gap + reference.width + 6, y + 4), "model", fill=DIM, font=small)
        y += height + gap
    sheet.save(args.out)
    print(args.out)


if __name__ == "__main__":
    main()
