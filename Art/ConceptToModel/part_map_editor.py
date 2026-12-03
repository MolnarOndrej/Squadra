"""Opens a part map in the browser for the author to draw or correct, number by number: lines (seams,
breaks), points (fasteners) and where each number's ring sits, over the concept, mirrored across the model's
centre line. Saving writes the same map file `part_map.py` draws (see its docstring for the format).

    python Art/ConceptToModel/part_map_editor.py <map.json> [--port 8765] [--no-browser]

Run it from the repository root, since the map names its image from there. It serves only on this computer
(127.0.0.1) and writes only the map file it was given, atomically, and not over a copy changed meanwhile by
someone else: reload the page to pick that up. Stop it with Ctrl+C.
"""

import argparse
import json
import os
import tempfile
import webbrowser
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from threading import Lock

PAGE = Path(__file__).resolve().with_name("part_map_editor.html")
TYPES = {".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".webp": "image/webp"}
FIRST_KEYS = ("n", "name", "note")


def format_map(spec):
    """One top-level setting per line and one feature per line, so a change reads as a small diff."""
    lines = ["{"]
    for key, value in spec.items():
        if key != "features":
            lines.append("  %s: %s," % (json.dumps(key), json.dumps(value, ensure_ascii=False)))
    features = []
    for feature in spec.get("features", []):
        ordered = {k: feature[k] for k in FIRST_KEYS if k in feature}
        ordered.update((k, v) for k, v in feature.items() if k not in FIRST_KEYS)
        features.append("    " + json.dumps(ordered, ensure_ascii=False))
    lines.append('  "features": [')
    lines.append(",\n".join(features))
    lines.append("  ]")
    lines.append("}")
    return "\n".join(lines) + "\n"


def check(spec):
    if not isinstance(spec, dict) or not isinstance(spec.get("image"), str):
        raise ValueError("the map needs an image")
    if not isinstance(spec.get("features"), list):
        raise ValueError("the map needs a list of features")
    for feature in spec["features"]:
        if not isinstance(feature, dict) or not isinstance(feature.get("n"), int):
            raise ValueError("every feature needs a whole number n")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("map")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--no-browser", action="store_true")
    args = parser.parse_args()
    map_path = Path(args.map).resolve()
    check(json.loads(map_path.read_text(encoding="utf-8")))
    map_lock = Lock()

    def stamp():
        # As text: nanoseconds overflow the browser's numbers, and a rounded stamp never matches.
        return str(map_path.stat().st_mtime_ns)

    def save_map(spec, expected_stamp):
        # A second tab must check its stamp against the result of the entire save.
        with map_lock:
            if expected_stamp != stamp():
                return None
            handle, temp = tempfile.mkstemp(dir=map_path.parent, prefix=map_path.name, suffix=".tmp")
            try:
                with os.fdopen(handle, "w", encoding="utf-8", newline="\n") as out:
                    out.write(format_map(spec))
                os.replace(temp, map_path)
            except OSError:
                os.unlink(temp)
                raise
            return stamp()

    class Handler(BaseHTTPRequestHandler):
        def send(self, status, body, content_type):
            self.send_response(status)
            self.send_header("Content-Type", content_type)
            self.send_header("Content-Length", str(len(body)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            self.wfile.write(body)

        def send_json(self, status, value):
            self.send(status, json.dumps(value).encode("utf-8"), "application/json; charset=utf-8")

        def do_GET(self):
            if self.path == "/":
                self.send(200, PAGE.read_bytes(), "text/html; charset=utf-8")
            elif self.path == "/map":
                with map_lock:
                    loaded_stamp = stamp()
                    spec = json.loads(map_path.read_text(encoding="utf-8"))
                self.send_json(200, {"spec": spec, "stamp": loaded_stamp, "file": str(map_path)})
            elif self.path == "/image":
                with map_lock:
                    spec = json.loads(map_path.read_text(encoding="utf-8"))
                image = Path(spec["image"])
                if not image.is_file():
                    self.send_json(404, {"error": "no image at %s (run from the repository root)" % image})
                    return
                self.send(200, image.read_bytes(), TYPES.get(image.suffix.lower(), "application/octet-stream"))
            else:
                self.send_json(404, {"error": "not found"})

        def do_POST(self):
            if self.path != "/map":
                self.send_json(404, {"error": "not found"})
                return
            try:
                body = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))).decode("utf-8"))
                spec = body["spec"]
                check(spec)
            except (ValueError, KeyError, TypeError) as error:
                self.send_json(400, {"error": str(error)})
                return
            saved_stamp = save_map(spec, body.get("stamp"))
            if saved_stamp is None:
                self.send_json(409, {"error": "the map file changed on disk since it was loaded; reload the page"})
                return
            self.send_json(200, {"stamp": saved_stamp})

        def log_message(self, *_):
            pass

    server = ThreadingHTTPServer(("127.0.0.1", args.port), Handler)
    url = "http://127.0.0.1:%d/" % args.port
    print("Editing %s at %s (Ctrl+C to stop)" % (map_path, url))
    if not args.no_browser:
        webbrowser.open(url)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
