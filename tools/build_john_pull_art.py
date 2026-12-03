#!/usr/bin/env python3
"""Build John's 16 PPU gameplay sheet from the supplied pull and air strips."""

import collections
import json
import math
import os
import struct
import subprocess
import tempfile
import zlib


PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CHAR_DIR = os.path.join(PROJECT, "Assets/_Project/Art/Characters/John")
SHEET_PATH = os.path.join(CHAR_DIR, "john-sheet.png")
BASE_SHEET_PATH = os.path.join(PROJECT, "tools/art-source/john-sheet.png")
COMBAT_BUILDER_PATH = os.path.join(PROJECT, "tools/build_john_combat_art.py")
SIDECAR_PATH = SHEET_PATH + ".slice.json"
INBOX = "/Users/morp1e/Documents/Morp1eOS/📥 000-Inbox/Dump/kilise-duzeltme-2026-11-27/ekip-sprite/ham"
PULL_PATH = os.path.join(INBOX, "john_pull.png")
AIR_PATH = os.path.join(INBOX, "john_air.png")
FRAME = 64
OLD_FRAMES = 20
GRID = 8
TARGET_HEIGHT = 40


def rgba_image(path):
    info = json.loads(subprocess.check_output([
        "ffprobe", "-v", "error", "-select_streams", "v:0",
        "-show_entries", "stream=width,height", "-of", "json", path,
    ]))["streams"][0]
    width, height = info["width"], info["height"]
    pixels = subprocess.check_output([
        "ffmpeg", "-v", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgba", "-",
    ])
    if len(pixels) != width * height * 4:
        raise RuntimeError(f"RGBA boyutu uyuşmuyor: {path}")
    return width, height, pixels


def read_palette(width, height, pixels):
    colors = collections.Counter()
    for i in range(0, width * height * 4, 4):
        if pixels[i + 3]:
            colors[tuple(pixels[i:i + 3])] += 1
    palette = list(colors)
    if len(palette) > 24:
        palette = [color for color, _ in colors.most_common(24)]
    if not palette:
        raise RuntimeError("John paleti boş")
    return palette


def nearest_palette(color, palette, cache):
    if color in cache:
        return cache[color]
    selected = min(palette, key=lambda item: sum((color[i] - item[i]) ** 2 for i in range(3)))
    cache[color] = selected
    return selected


def is_chroma_green(r, g, b):
    return g > 40 and g - max(r, b) > 25


def sample_strip(path, palette, palette_cache, frame_count=4):
    width, height, pixels = rgba_image(path)
    if width % frame_count or width // frame_count % GRID or height % GRID:
        raise RuntimeError(f"Kaynak 8 px örnekleme ızgarasına oturmuyor: {path} ({width}x{height})")
    frame_width = width // frame_count
    sampled_frames = []
    bounds_list = []
    for frame_index in range(frame_count):
        grid_width = frame_width // GRID
        grid_height = height // GRID
        sampled = [None] * (grid_width * grid_height)
        for gy in range(grid_height):
            sy = gy * GRID + GRID // 2
            for gx in range(grid_width):
                sx = frame_index * frame_width + gx * GRID + GRID // 2
                offset = (sy * width + sx) * 4
                r, g, b, alpha = pixels[offset:offset + 4]
                if alpha == 0 or is_chroma_green(r, g, b):
                    continue
                # Remove green spill around antialiased source edges before palette mapping.
                if g > max(r, b):
                    g = max(r, b)
                sampled[gy * grid_width + gx] = nearest_palette((r, g, b), palette, palette_cache)
        points = [(x, y) for y in range(grid_height) for x in range(grid_width)
                  if sampled[y * grid_width + x] is not None]
        if not points:
            raise RuntimeError(f"Kare {frame_index} içinde karakter bulunamadı: {path}")
        bounds = (min(x for x, _ in points), min(y for _, y in points),
                  max(x for x, _ in points) + 1, max(y for _, y in points) + 1)
        sampled_frames.append((sampled, grid_width, grid_height, bounds))
        bounds_list.append(bounds)
    return sampled_frames, bounds_list


def render_sampled_frame(source, scale, palette, palette_cache):
    sampled, grid_width, grid_height, bounds = source
    x0, y0, x1, y1 = bounds
    center_x = (x0 + x1) * 0.5
    bottom = y1
    output = bytearray(FRAME * FRAME * 4)
    for y in range(FRAME):
        sy = math.floor(bottom + (y + 0.5 - FRAME) / scale)
        if sy < 0 or sy >= grid_height:
            continue
        for x in range(FRAME):
            sx = math.floor(center_x + (x + 0.5 - FRAME * 0.5) / scale)
            if sx < 0 or sx >= grid_width:
                continue
            color = sampled[sy * grid_width + sx]
            if color is None:
                continue
            color = nearest_palette(color, palette, palette_cache)
            offset = (y * FRAME + x) * 4
            output[offset:offset + 4] = bytes((*color, 255))
    return output


def extract_existing_frame(pixels, width, frame_index):
    output = bytearray(FRAME * FRAME * 4)
    for y in range(FRAME):
        source_offset = (y * width + frame_index * FRAME) * 4
        target_offset = y * FRAME * 4
        output[target_offset:target_offset + FRAME * 4] = pixels[source_offset:source_offset + FRAME * 4]
    return output


def png_chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)


def write_png(path, width, height, pixels):
    if len(pixels) != width * height * 4:
        raise RuntimeError("bad RGBA buffer size")
    stride = width * 4
    raw = bytearray()
    for y in range(height):
        raw.append(0)
        raw.extend(pixels[y * stride:(y + 1) * stride])
    content = b"\x89PNG\r\n\x1a\n"
    content += png_chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
    content += png_chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    content += png_chunk(b"IEND", b"")
    with open(path, "wb") as stream:
        stream.write(content)


def main():
    for path in (BASE_SHEET_PATH, PULL_PATH, AIR_PATH):
        if not os.path.isfile(path):
            raise FileNotFoundError(path)

    old_width, old_height, old_pixels = rgba_image(BASE_SHEET_PATH)
    if (old_width, old_height) != (OLD_FRAMES * FRAME, FRAME):
        raise RuntimeError(f"Eski John sheet beklenen ölçüde değil: {old_width}x{old_height}")
    palette = read_palette(old_width, old_height, old_pixels)
    if len(palette) > 24:
        raise RuntimeError(f"John paleti 24 rengi aşıyor: {len(palette)}")
    palette_cache = {}

    pull_frames, pull_bounds = sample_strip(PULL_PATH, palette, palette_cache)
    air_frames, air_bounds = sample_strip(AIR_PATH, palette, palette_cache)
    pull_height = pull_bounds[0][3] - pull_bounds[0][1]
    scale = TARGET_HEIGHT / pull_height

    frames = [extract_existing_frame(old_pixels, old_width, index) for index in range(OLD_FRAMES)]
    frames.extend(render_sampled_frame(frame, TARGET_HEIGHT / (frame[3][3] - frame[3][1]), palette, palette_cache)
                  for frame in pull_frames)
    # The requested third air pose is the second fall frame.
    frames.append(render_sampled_frame(air_frames[2], TARGET_HEIGHT / (air_frames[2][3][3] - air_frames[2][3][1]),
                                       palette, palette_cache))

    sheet_width = len(frames) * FRAME
    sheet = bytearray(sheet_width * FRAME * 4)
    for frame_index, frame in enumerate(frames):
        for y in range(FRAME):
            source_offset = y * FRAME * 4
            target_offset = (y * sheet_width + frame_index * FRAME) * 4
            sheet[target_offset:target_offset + FRAME * 4] = frame[source_offset:source_offset + FRAME * 4]
    os.makedirs(CHAR_DIR, exist_ok=True)
    write_png(SHEET_PATH, sheet_width, FRAME, sheet)

    sidecar = {
        "ppu": 16,
        "frameWidth": FRAME,
        "frameHeight": FRAME,
        "frames": len(frames),
        "columns": len(frames),
        "pivot": [0.5, 0.0],
    }
    with open(SIDECAR_PATH, "w", encoding="utf-8") as stream:
        json.dump(sidecar, stream, indent=2)
        stream.write("\n")

    print(f"frames={len(frames)} size={len(frames) * FRAME}x{FRAME} PPU=16 pivot=0.5,0")
    print(f"palette={len(palette)} pull_scale={scale:.4f} sampled_pull_bounds={pull_bounds}")
    print(f"air_third_bounds={air_bounds[2]} new_frame_indices=20-24 (fall second=24)")

    # Pass a temporary 25-frame baseline to the combat builder. Raw art-source PNGs are immutable.
    with tempfile.TemporaryDirectory(prefix="john-art-") as temp_dir:
        base_path = os.path.join(temp_dir, "john-sheet-base-25.png")
        base_sheet = bytearray(25 * FRAME * FRAME * 4)
        for index, frame in enumerate(frames[:25]):
            for y in range(FRAME):
                source_offset = y * FRAME * 4
                target_offset = (y * 25 * FRAME + index * FRAME) * 4
                base_sheet[target_offset:target_offset + FRAME * 4] = frame[source_offset:source_offset + FRAME * 4]
        write_png(base_path, 25 * FRAME, FRAME, base_sheet)
        subprocess.check_call(["python3", "-I", COMBAT_BUILDER_PATH, base_path])


if __name__ == "__main__":
    main()
