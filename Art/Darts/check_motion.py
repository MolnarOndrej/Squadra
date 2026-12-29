"""Measures the flight that ReviewMotion.cs recorded, and makes the boards to judge it by.

    python Art/Darts/check_motion.py Logs/DartMotion/<run> [scenario ...]
    python Art/Darts/check_motion.py Logs/DartMotion/<run> --sheet skirmish 330 450 10 [x y height]
    python Art/Darts/check_motion.py Logs/DartMotion/<run> --strobe skirmish 330 400 [x y height]
    python Art/Darts/check_motion.py Logs/DartMotion/<run> --clip skirmish 0 1260 out.webp [x y height]
    python Art/Darts/check_motion.py Logs/DartMotion/<run> --against Logs/DartMotion/<earlier run>

The first writes report.txt and paths.png beside each scenario's pictures. The last lays the few numbers that decide
whether flight is smooth beside those of an earlier run. A sheet lays out pictures between two frames
so many frames apart, a strobe puts them on top of each other, so that every Dart leaves its way behind it, and a clip
plays them. The last three numbers cut out a part of the picture, in world units. Frames are steps of 1/60 s.
"""
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw

DT = 1 / 60
COLUMNS = ["frame", "id", "side", "x", "y", "nx", "ny", "nz", "tz", "size", "behind", "main", "lift", "roll", "heat", "state"]
SIDES = {"Blue": (90, 170, 255), "Red": (255, 95, 110)}


def wrapped(angle):
    return (angle + np.pi) % (2 * np.pi) - np.pi


def load(folder):
    """Every Dart's way from its first frame to its last, also where it is handed on under another number."""
    rows = [line.split(",") for line in (folder / "darts.csv").read_text().splitlines()[1:]]
    ways = {}
    for r in rows:
        ways.setdefault(r[1], []).append(r)
    tracks = []
    for rs in ways.values():
        t = {c: np.array([float(r[i]) for r in rs]) for i, c in enumerate(COLUMNS) if c not in ("id", "side", "state")}
        t["frame"] = t["frame"].astype(int)
        t["state"] = [r[15] for r in rs]
        t["side"] = next((r[2] for r in rs if r[2] != "?"), "?")
        t["id"] = rs[0][1]
        tracks.append(t)
    # One that ends goes on as the nearest one that begins in the next frame.
    begins = {}
    for t in tracks:
        begins.setdefault(t["frame"][0], []).append(t)
    last = max(t["frame"][-1] for t in tracks)
    for frame in sorted(begins)[1:]:
        ends = [t for t in tracks if t["frame"][-1] == frame - 1 and t["state"][-1] != "gone"]
        pairs = []
        for i, e in enumerate(ends):
            k = min(len(e["x"]) - 1, 1)
            ahead = np.array([2 * e["x"][-1] - e["x"][-1 - k], 2 * e["y"][-1] - e["y"][-1 - k]])
            for j, b in enumerate(begins[frame]):
                pairs.append((np.hypot(*(ahead - [b["x"][0], b["y"][0]])), i, j))
        used_e, used_b = set(), set()
        for d, i, j in sorted(pairs):
            if d > 0.2 or i in used_e or j in used_b:
                continue
            used_e.add(i), used_b.add(j)
            e, b = ends[i], begins[frame][j]
            for c in COLUMNS:
                if c in ("id", "side"):
                    continue
                e[c] = e[c] + b[c] if c == "state" else np.concatenate([e[c], b[c]])
            e.setdefault("joins", []).append(frame)
            if e["side"] == "?":
                e["side"] = b["side"]
            b["dead"] = True
        tracks = [t for t in tracks if not t.get("dead")]
    return tracks, last


def derive(t):
    """Speed, acceleration, the way it faces and how fast that turns, in every frame."""
    p = np.stack([t["x"], t["y"]], 1)
    n = len(p)
    v = np.gradient(p, DT, axis=0) if n > 2 else np.zeros_like(p)
    a = np.zeros_like(p)
    if n > 2:
        a[1:-1] = (p[2:] - 2 * p[1:-1] + p[:-2]) / DT ** 2
    t["speed"] = np.hypot(*v.T)
    t["accel"] = np.hypot(*a.T)
    j = np.zeros(n)
    if n > 3:
        j[2:-1] = np.hypot(*(np.diff(a[1:-1], axis=0) / DT).T)
    t["jerk"] = j
    nose = np.unwrap(np.arctan2(t["ny"], t["nx"]))
    turn = np.gradient(nose, DT) if n > 2 else np.zeros(n)
    flat = np.hypot(t["nx"], t["ny"])
    turn[flat < 0.5] = 0  # it is flipping over
    t["turn"] = np.degrees(turn)
    t["spin"] = np.abs(np.gradient(t["turn"], DT)) if n > 2 else np.zeros(n)
    way = np.arctan2(v[:, 1], v[:, 0])
    t["slip"] = np.where((t["speed"] > 0.3) & (flat > 0.5), np.degrees(np.abs(wrapped(nose - way))), 0)
    t["way"] = np.unwrap(way)
    t["bank"] = np.degrees(np.arccos(np.clip(np.abs(t["tz"]), 0, 1)))
    t["path"] = p
    return t


GROUPS = [("orbit", ("orbit",)), ("into orbit", ("carry",)), ("circles", ("circles",)), ("trip", ("tripTurn", "tripBurn", "tripCoast", "tripFlip", "tripBrake", "tripFaceForward", "tripHop")),
          ("coming", ("comes",)), ("joining battle", ("joins",)), ("battle", ("fights",)), ("going home", ("home",))]


def pct(values, q):
    return np.percentile(values, q) if len(values) else 0


def report(folder):
    folder = Path(folder)
    tracks, last = load(folder)
    tracks = [derive(t) for t in tracks if len(t["frame"]) > 5]
    out = [f"{folder.name}: {len(tracks)} Darts, {last + 1} frames", ""]
    known = {s for _, g in GROUPS for s in g}
    other = sorted({s for t in tracks for s in t["state"]} - known - {"gone"})
    groups = GROUPS + [(s, (s,)) for s in other]
    out.append(f"{'':16}{'Dart-s':>7}{'speed':>13}{'accel p50/95/99/max':>27}{'jerk p95/99':>14}{'turn p95/99/max':>18}{'spin p99':>9}{'slip p50/95':>12}{'bank p95':>9}{'main':>6}{'wiggle':>7}")
    for name, states in groups:
        parts = {k: [] for k in ("speed", "accel", "jerk", "turn", "spin", "slip", "bank", "main")}
        wiggles = 0
        for t in tracks:
            m = np.array([s in states for s in t["state"]]) & (t["behind"] == 0) & (t["size"] > 0.2)
            m[:2] = m[-2:] = False
            for k in parts:
                parts[k].append(t[k][m])
            # How often the nose starts to turn the other way.
            s = np.sign(np.where(np.abs(t["turn"][m]) > 15, t["turn"][m], 0))
            s = s[s != 0]
            wiggles += int(np.sum(s[1:] != s[:-1])) if len(s) else 0
        q = {k: np.concatenate(v) for k, v in parts.items()}
        n = len(q["speed"])
        if not n:
            continue
        turn = np.abs(q["turn"])
        out.append(f"{name:16}{n * DT:7.0f}{pct(q['speed'], 5):5.2f}-{pct(q['speed'], 50):.2f}-{pct(q['speed'], 95):.2f}"
                   f"{pct(q['accel'], 50):7.1f}{pct(q['accel'], 95):6.1f}{pct(q['accel'], 99):6.1f}{q['accel'].max():8.0f}"
                   f"{pct(q['jerk'], 95):8.0f}{pct(q['jerk'], 99):6.0f}{pct(turn, 95):7.0f}{pct(turn, 99):5.0f}{turn.max():6.0f}{pct(q['spin'], 99):9.0f}"
                   f"{pct(q['slip'], 50):7.0f}{pct(q['slip'], 95):5.0f}{pct(q['bank'], 95):9.0f}{q['main'].mean():6.2f}{wiggles / (n * DT):7.2f}")

    # What happens right where one kind of motion becomes another.
    out += ["", "where one motion becomes another, within 0.1 s: most of   accel     jerk     turn     spin     (median Dart, worst Dart)"]
    changes = {}
    for t in tracks:
        kind = [next((g for g, ss in groups if s in ss), s) for s in t["state"]]
        for i in range(1, len(kind)):
            if kind[i] == kind[i - 1] or "gone" in (kind[i], kind[i - 1]):
                continue
            span = slice(max(0, i - 6), i + 7)
            if t["behind"][span].any():
                continue
            changes.setdefault(f"{kind[i - 1]} > {kind[i]}", []).append(
                [t["accel"][span].max(), t["jerk"][span].max(), np.abs(t["turn"][span]).max(), t["spin"][span].max(), t["frame"][i]])
    for name, rows in sorted(changes.items(), key=lambda c: -len(c[1])):
        r = np.array(rows)
        out.append(f"{name:34}{len(r):4}x" + "".join(f"  {np.median(r[:, k]):5.0f},{r[:, k].max():6.0f}" for k in range(4))
                   + f"   worst accel at frame {int(r[r[:, 0].argmax(), 4])}")

    # The roughest moments, one for each Dart.
    out += ["", "roughest moments: frame, Dart, state, value, place"]
    for k in ("accel", "spin"):
        worst = []
        for t in tracks:
            seen = np.where((t["behind"] == 0) & (t["size"] > 0.2), t[k], 0)
            seen[:2] = seen[-2:] = 0
            i = int(seen.argmax())
            worst.append((seen[i], t["frame"][i], t["id"], t["state"][i], t["x"][i], t["y"][i]))
        for w in sorted(worst, reverse=True)[:8]:
            out.append(f"  {k:6}{w[1]:6} {w[2]:>7} {w[3]:16}{w[0]:8.0f}   ({w[4]:.2f}, {w[5]:.2f})")

    # Hulls on top of each other, and how a Dart comes and goes.
    frames = {}
    for t in tracks:
        for i, f in enumerate(t["frame"]):
            if t["behind"][i] == 0 and t["size"][i] > 0.2:
                frames.setdefault(f, []).append((t["x"][i], t["y"][i], t["side"] == "Red", t["state"][i] == "orbit"))
    touching = clash = darts = 0
    for v in frames.values():
        v = np.array(v, float)
        d = np.hypot(v[:, None, 0] - v[None, :, 0], v[:, None, 1] - v[None, :, 1]) + 9 * np.eye(len(v))
        near = d < 0.13
        same = v[:, None, 2] == v[None, :, 2]
        touching += int((near & same).any(1).sum())
        clash += int((near & ~same).any(1).sum())
        darts += len(v)
    out += ["", f"share of the time a hull lies over a mate {touching / darts:.1%}, over an enemy {clash / darts:.1%}"]
    (folder / "report.txt").write_text("\n".join(out) + "\n")
    paths(folder, tracks)
    return "\n".join(out)


TRIP = GROUPS[3][1]
BATTLE = ("joins", "fights")


def spans(t, states):
    """Where a Dart's way goes through these states without a break: first and one past the last."""
    m = np.concatenate([[False], np.array([s in states for s in t["state"]]), [False]])
    edge = np.flatnonzero(m[1:] != m[:-1])
    return list(zip(edge[::2], edge[1::2]))


def seen(t, a, b):
    return bool(((t["behind"][a:b] == 0) & (t["size"][a:b] > 0.2)).all())


def card(folder):
    """The few numbers that decide whether flight is smooth, by name."""
    tracks, _ = load(folder)
    tracks = [derive(t) for t in tracks if len(t["frame"]) > 5]
    out = {}
    slowest, corners, fleets = [], [], {}
    for t in tracks:
        for a, b in spans(t, TRIP):
            if a > 4 and t["state"][a - 1] == "orbit" and b - a > 60:
                e = min(a + 130, b - 4)
                slowest.append(t["speed"][a:e].min() / max(t["speed"][a - 3], 0.1))
                w = t["way"]
                corners.append(max(np.degrees(abs(w[i + 3] - w[i - 3])) for i in range(a, e)))
                fleets.setdefault((t["frame"][a] // 90, t["side"]), []).append((t, a, b))
    if slowest:
        out["launch: slowest, share of the orbit's speed (median Dart)"] = np.median(slowest)
        out["launch: Darts whose way breaks over 45 deg in 0.1 s"] = np.mean(np.array(corners) > 45)
    falls, edges, touches = [], [], []
    for group in fleets.values():
        if len(group) < 4:
            continue
        first = max(t["frame"][a] for t, a, _ in group) + 48
        last = min(t["frame"][b - 1] for t, _, b in group) - 2
        speeds = []
        for f in range(first, last):
            at = [(t, f - t["frame"][0]) for t, _, _ in group]
            speeds.append(np.mean([t["speed"][i] for t, i in at]))
            edges.append(np.mean([abs(t["tz"][i]) < 0.35 or np.hypot(t["nx"][i], t["ny"][i]) < 0.7 for t, i in at]))
            place = np.array([[t["x"][i], t["y"][i]] for t, i in at])
            d = np.hypot(*(place[:, None] - place[None]).transpose(2, 0, 1)) + 9 * np.eye(len(at))
            touches.append((d < 0.13).any(1).mean())
        if len(speeds) > 10:
            top = np.maximum.accumulate(speeds)
            falls.append(((top - speeds) / top).max())
    if falls:
        out["trip: greatest fall of a fleet's speed on the way"] = max(falls)
        out["trip: greatest share of a fleet edge-on at once"] = max(edges)
        out["trip: share of the time over a mate"] = np.mean(touches)
    hand = [t["accel"][max(0, a - 6):a + 18].max() for t in tracks for a, b in spans(t, BATTLE + ("comes",))
            if a > 6 and t["state"][a - 1] in TRIP and b - a > 24 and seen(t, a - 6, a + 18)]
    if hand:
        out["hand-over: most acceleration within 0.3 s (median Dart)"] = np.median(hand)
    fight = {k: [] for k in ("turn", "spin", "accel", "speed")}
    again = flown = 0
    for t in tracks:
        for a, b in spans(t, BATTLE):
            if b - a < 30:
                continue
            for k in fight:
                fight[k].append(np.abs(t[k][a + 2:b - 2]))
            # Along its own earlier way, the same way round: a racetrack.
            for i in range(a, b, 4):
                old = slice(max(a, i - 480), max(a, i - 48))
                near = np.hypot(t["x"][old] - t["x"][i], t["y"][old] - t["y"][i]) < 0.12
                same = np.abs(wrapped(t["way"][old] - t["way"][i])) < 0.5
                again += bool((near & same).any())
                flown += 1
    if flown:
        q = {k: np.concatenate(v) for k, v in fight.items()}
        out["battle: turn rate p95, deg/s"] = pct(q["turn"], 95)
        out["battle: share of the time at the hardest turn"] = np.mean(q["turn"] > 0.95 * q["turn"].max())
        out["battle: spin p99, deg/s2"] = pct(q["spin"], 99)
        out["battle: acceleration p95"] = pct(q["accel"], 95)
        out["battle: speed p50"] = pct(q["speed"], 50)
        out["battle: share of the time on its own old track"] = again / flown
    spins, shares, slips = [], [], []
    for t in tracks:
        for a, b in spans(t, ("carry",)):
            # The first two seconds, less what the globe hides.
            b = min(b, a + 120)
            shown = (t["behind"][a:b] == 0) & (t["size"][a:b] > 0.2)
            shown[:2] = False
            if shown.sum() > 12:
                spins.append(t["spin"][a:b][shown].max())
                slips.append(t["slip"][a:b][shown])
                shares.append(bool(((np.abs(t["turn"][a:b]) > 90) & (t["speed"][a:b] < 0.35))[shown].any()))
    if spins:
        out["into orbit: hardest spin, deg/s2 (median Dart)"] = np.median(spins)
        out["into orbit: Darts that pivot in place"] = np.mean(shares)
        out["into orbit: slip p95, deg"] = pct(np.concatenate(slips), 95)
    return out


def against(run, earlier):
    names = sorted(p.parent.name for p in run.glob("*/darts.csv") if (earlier / p.parent.name / "darts.csv").exists())
    with ProcessPoolExecutor() as pool:
        cards = list(pool.map(card, [earlier / n for n in names] + [run / n for n in names]))
    was, now = cards[:len(names)], cards[len(names):]
    out = [f"{'earlier > now':58}" + "".join(f"{n:>16}" for n in names)]
    for key in dict.fromkeys(k for c in cards for k in c):
        cells = []
        for w, n in zip(was, now):
            cells.append(" > ".join(f"{c[key]:.4g}" if abs(c.get(key, 0)) >= 10 else f"{c[key]:.2f}" if key in c else "-" for c in (w, n)))
        out.append(f"{key:58}" + "".join(f"{c:>16}" for c in cells))
    return "\n".join(out)


def view(folder):
    x, y, height, wide, high, every = (folder / "view.txt").read_text().split()
    return float(x), float(y), float(height), int(wide), int(high), int(every)


def paths(folder, tracks):
    """Where everyone flew, brighter the later, on one picture for each three seconds."""
    x, y, height, wide, high, _ = view(folder)
    scale = high / height / 2
    size = (wide // 2, high // 2)
    last = max(t["frame"][-1] for t in tracks)
    boards = []
    for start in range(0, last, 180):
        board = Image.new("RGB", size, (8, 10, 18))
        draw = ImageDraw.Draw(board)
        for t in tracks:
            m = (t["frame"] >= start) & (t["frame"] <= start + 180) & (t["behind"] == 0)
            if m.sum() < 2:
                continue
            px = (t["x"][m] - x) * scale + size[0] / 2
            py = size[1] / 2 - (t["y"][m] - y) * scale
            color = SIDES.get(t["side"], (200, 200, 200))
            f = t["frame"][m]
            for i in range(0, len(px) - 1, 3):
                k = min(i + 3, len(px) - 1)
                if f[k] - f[i] > 6:
                    continue
                share = 0.25 + 0.75 * (f[i] - start) / 180
                draw.line([px[i], py[i], px[k], py[k]], fill=tuple(int(c * share) for c in color))
            draw.ellipse([px[-1] - 2, py[-1] - 2, px[-1] + 2, py[-1] + 2], fill=color)
        draw.text((8, 8), f"{folder.name} {start}-{start + 180}", fill=(230, 230, 230))
        boards.append(board)
    across = 3
    sheet = Image.new("RGB", (size[0] * across, size[1] * ((len(boards) + across - 1) // across)))
    for i, b in enumerate(boards):
        sheet.paste(b, (i % across * size[0], i // across * size[1]))
    sheet.save(folder / "paths.png")


def pictures(folder, first, last, step, crop):
    x, y, height, wide, high, every = view(folder)
    box = None
    if crop:
        cx, cy, h = crop
        scale = high / height
        w = h * 4 / 3
        left, top = (cx - w / 2 - x) * scale + wide / 2, high / 2 - (cy + h / 2 - y) * scale
        box = (int(left), int(top), int(left + w * scale), int(top + h * scale))
    for f in range(first, last + 1, step):
        file = folder / f"{f // every:04}.jpg"
        if file.exists():
            image = Image.open(file).convert("RGB")
            yield f, image.crop(box) if box else image


def sheet(folder, first, last, step, crop):
    cells = []
    for f, image in pictures(folder, first, last, step, crop):
        image = image.resize((640, 480), Image.LANCZOS)
        ImageDraw.Draw(image).text((8, 6), f"{f}  {f * DT:.2f}s", fill=(255, 255, 255))
        cells.append(image)
    across = 3 if len(cells) <= 12 else 4
    board = Image.new("RGB", (640 * across, 480 * ((len(cells) + across - 1) // across)))
    for i, c in enumerate(cells):
        board.paste(c, (i % across * 640, i // across * 480))
    out = folder / f"sheet-{first}-{last}.jpg"
    board.save(out, quality=88)
    return out


def strobe(folder, first, last, crop):
    board = None
    for _, image in pictures(folder, first, last, 4, crop):
        board = image if board is None else ImageChops.lighter(board, image)
    if board.width < 1200:
        board = board.resize((1200, 900), Image.LANCZOS)
    out = folder / f"strobe-{first}-{last}.jpg"
    board.save(out, quality=90)
    return out


def clip(folder, first, last, out, crop):
    every = view(folder)[5]
    images = [i.resize((960, 720), Image.LANCZOS) for _, i in pictures(folder, first, last, every, crop)]
    images[0].save(out, save_all=True, append_images=images[1:], duration=round(1000 * every * DT), loop=0, quality=72, method=2)
    return out


if __name__ == "__main__":
    base = Path(sys.argv[1])
    args = sys.argv[2:]
    if args and args[0].startswith("--"):
        if args[0] == "--against":
            print(against(base, Path(args[1])))
            sys.exit()
        kind, name, first, last = args[0], args[1], int(args[2]), int(args[3])
        rest = args[4:]
        if kind == "--sheet":
            print(sheet(base / name, first, last, int(rest[0]), [float(v) for v in rest[1:4]]))
        elif kind == "--strobe":
            print(strobe(base / name, first, last, [float(v) for v in rest[:3]]))
        else:
            print(clip(base / name, first, last, rest[0], [float(v) for v in rest[1:4]]))
        sys.exit()
    folders = [base / n for n in args] or sorted(p.parent for p in base.glob("*/darts.csv"))
    with ProcessPoolExecutor() as pool:
        for text in pool.map(report, folders):
            print(text, "\n")
