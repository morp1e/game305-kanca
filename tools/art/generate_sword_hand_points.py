#!/usr/bin/env python3
"""Suggest painted wrist pixels from john-sheet.png and validate editable hand-point JSON.

Usage: python3 generate_sword_hand_points.py [--write]
The JSON points are intentionally editable and take precedence over the detector.
"""
import argparse
import json
import pathlib
import struct
import zlib

PROJECT = pathlib.Path(__file__).resolve().parents[2]
HERE = PROJECT / "Assets" / "_Project" / "Art" / "Characters" / "John"
SHEET = HERE / "john-sheet.png"
OUTPUT = HERE / "Resources" / "sword-hand-points.json"
RANGES = {"attack_1": range(25, 28), "attack_2": range(28, 31),
          "attack_3": range(31, 34), "air_attack": range(34, 36)}


def rgba_png(path):
    data = path.read_bytes(); offset = 8; compressed = bytearray()
    width = height = color_type = bit_depth = None
    while offset < len(data):
        length = struct.unpack(">I", data[offset:offset + 4])[0]
        kind = data[offset + 4:offset + 8]
        chunk = data[offset + 8:offset + 8 + length]; offset += length + 12
        if kind == b"IHDR":
            width, height, bit_depth, color_type, compression, filtering, interlace = struct.unpack(">IIBBBBB", chunk)
            if bit_depth != 8 or color_type not in (2, 6) or interlace:
                raise ValueError("PNG must be 8-bit RGB/RGBA and non-interlaced")
        elif kind == b"IDAT": compressed.extend(chunk)
        elif kind == b"IEND": break
    channels = 4 if color_type == 6 else 3
    raw = zlib.decompress(compressed); stride = width * channels; rows = []; pos = 0; prev = bytearray(stride)
    for _ in range(height):
        mode = raw[pos]; pos += 1; scan = bytearray(raw[pos:pos + stride]); pos += stride
        for i in range(stride):
            left = scan[i - channels] if i >= channels else 0; up = prev[i]
            upper_left = prev[i - channels] if i >= channels else 0
            if mode == 1: scan[i] = (scan[i] + left) & 255
            elif mode == 2: scan[i] = (scan[i] + up) & 255
            elif mode == 3: scan[i] = (scan[i] + (left + up) // 2) & 255
            elif mode == 4:
                p = left + up - upper_left
                pa, pb, pc = abs(p - left), abs(p - up), abs(p - upper_left)
                scan[i] = (scan[i] + (left if pa <= pb and pa <= pc else up if pb <= pc else upper_left)) & 255
            elif mode != 0: raise ValueError("unsupported PNG filter")
        rows.append(scan); prev = scan
    return width, height, channels, rows


def suggest(width, channels, rows, frame):
    # Warm, bright skin pixels are a useful starting point; manual JSON points
    # are the final authority because pixel art also uses skin colors on faces.
    found = []
    for y, row in enumerate(rows):
        for x in range(64):
            i = (frame * 64 + x) * channels
            r, g, b = row[i:i + 3]
            alpha = row[i + 3] if channels == 4 else 255
            if alpha and x >= 30 and r >= 150 and g >= 80 and r > g * 1.12 and b < 135:
                found.append((x, y))
    if not found: return None
    # Pick the warm pixel furthest forward, with a light top-to-bottom bias.
    return max(found, key=lambda p: p[0] - abs(p[1] - 24) * 0.08)


def main():
    parser = argparse.ArgumentParser(); parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    width, height, channels, rows = rgba_png(SHEET)
    if width != 64 * 41 or height != 64: raise SystemExit(f"Unexpected sheet size: {width}x{height}")
    existing = json.loads(OUTPUT.read_text()) if OUTPUT.exists() else {}
    by_key = {(clip["name"], point["frame"]): point
              for clip in existing.get("clips", []) for point in clip.get("frames", [])}
    output = {"source": "john-sheet.png", "ppu": 16, "frameSize": 64,
              "coordinateOrigin": "top-left-pixel-center", "clips": []}
    for clip_name, frames in RANGES.items():
        points = []
        for frame in frames:
            detected = suggest(width, channels, rows, frame)
            current = by_key.get((clip_name, frame))
            point = dict(current) if current else {"frame": frame, "x": detected[0] if detected else 32,
                                                    "y": detected[1] if detected else 32}
            point["frame"] = frame
            pixel = (frame * 64 + int(point["x"])) * channels
            alpha = rows[int(point["y"])][pixel + 3] if channels == 4 else 255
            if alpha == 0: raise ValueError(f"{clip_name} frame {frame} point is transparent: {point}")
            points.append(point)
            print(f"{clip_name} frame {frame}: JSON=({point['x']},{point['y']}) auto={detected}")
        output["clips"].append({"name": clip_name, "frames": points})
    if args.write:
        OUTPUT.parent.mkdir(parents=True, exist_ok=True)
        OUTPUT.write_text(json.dumps(output, indent=2) + "\n")
        print(f"Wrote {OUTPUT}")
    else:
        for clip in output["clips"]:
            if len(clip["frames"]) != len(RANGES[clip["name"]]): raise SystemExit("incomplete clip")
        print("Validated all attack poses; edit the JSON coordinates to correct detector suggestions.")


if __name__ == "__main__": main()
