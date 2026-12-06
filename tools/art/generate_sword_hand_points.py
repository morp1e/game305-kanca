#!/usr/bin/env python3
"""Validate the measured per-frame sockets against John's source PNG.

Run with the project's Pillow interpreter and python3 -I. Coordinates are
maintained in sockets.json so measurement review stays separate from code.
"""
import json
import pathlib
from PIL import Image

PROJECT = pathlib.Path(__file__).resolve().parents[2]
ROOT = PROJECT / "Assets" / "_Project" / "Art" / "Characters" / "John"
PNG = ROOT / "john-sheet.png"
SOCKETS = ROOT / "sockets.json"


def is_hand_color(pixel):
    r, g, b, a = pixel
    return a > 0 and r >= 130 and g >= 65 and r > g * 1.12 and b < 125


def main():
    image = Image.open(PNG).convert("RGBA")
    data = json.loads(SOCKETS.read_text())
    if image.size != (64 * 41, 64):
        raise SystemExit(f"Unexpected source size: {image.size}")
    if len(data.get("frames", [])) != 41:
        raise SystemExit("Expected 41 socket frames")
    checked = 0
    for frame in data["frames"]:
        index = frame["frame"]
        for socket in ("shoulder", "hook_hand", "sword_grip"):
            point = frame[socket]
            x, y = int(point["x"]), int(point["y"])
            pixel = image.getpixel((index * 64 + x, y))
            if not is_hand_color(pixel):
                raise SystemExit(f"{socket} frame {index} at ({x},{y}) misses hand/arm palette: {pixel}")
            checked += 1
    print(f"Validated {checked} opaque hand/arm palette socket pixels from {PNG}")


if __name__ == "__main__":
    main()
