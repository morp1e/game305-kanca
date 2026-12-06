#!/usr/bin/env python3
"""Build John's combat, hurt, and death frames from generated source strips."""

import collections
import json
import math
import os
import struct
import subprocess
import sys
import zlib


PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART_SOURCE = os.path.join(PROJECT, "tools", "art-source")
CHAR_DIR = os.path.join(PROJECT, "Assets", "_Project", "Art", "Characters", "John")
SHEET_PATH = os.path.join(CHAR_DIR, "john-sheet.png")
SIDECAR_PATH = SHEET_PATH + ".slice.json"
BASE_PATH = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ART_SOURCE, "john-sheet-base-25.png")
PALETTE_PATH = os.path.join(ART_SOURCE, "john-sheet.png")
FRAME = 64
BASE_FRAMES = 25
GRID = 8
TARGET_FRAME = 0
MAX_PALETTE = 24

STRIPS = (
    ("john-attack-combo.png", 3, 3, 9),
    ("john-air-attack.png", 2, 1, 2),
    ("john-hurt.png", 2, 1, 2),
    ("john-death.png", 3, 1, 3),
)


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
        raise RuntimeError("RGBA boyutu uyuşmuyor: " + path)
    return width, height, pixels


def read_palette(width, height, pixels):
    colors = collections.Counter()
    for offset in range(0, width * height * 4, 4):
        if pixels[offset + 3]:
            colors[tuple(pixels[offset:offset + 3])] += 1
    palette = [color for color, _ in colors.most_common(MAX_PALETTE)]
    if not palette:
        raise RuntimeError("John paleti boş")
    return palette


def is_chroma_green(red, green, blue):
    return green > 40 and green - max(red, blue) > 25


def nearest_palette(color, palette, cache):
    if color not in cache:
        cache[color] = min(
            palette,
            key=lambda item: sum((color[channel] - item[channel]) ** 2 for channel in range(3)),
        )
    return cache[color]


def bounds_of(points, width, height):
    locations = [(index % width, index // width) for index, color in enumerate(points) if color is not None]
    if not locations:
        raise RuntimeError("Boş John pozu")
    return (
        min(x for x, _ in locations),
        min(y for _, y in locations),
        max(x for x, _ in locations) + 1,
        max(y for _, y in locations) + 1,
    )


def sample_strip(path, columns, rows, frame_count, palette, palette_cache):
    width, height, pixels = rgba_image(path)
    cell_width, cell_height = width // columns, height // rows
    if cell_width <= 0 or cell_height <= 0 or frame_count > columns * rows:
        raise RuntimeError("Şerit hücre ölçüsü geçersiz: " + path)

    sampled_frames = []
    for frame_index in range(frame_count):
        column, row = frame_index % columns, frame_index // columns
        start_x, start_y = column * cell_width, row * cell_height
        grid_width, grid_height = math.ceil(cell_width / GRID), math.ceil(cell_height / GRID)
        sampled = [None] * (grid_width * grid_height)
        for gy in range(grid_height):
            source_y = min(cell_height - 1, gy * GRID + GRID // 2)
            for gx in range(grid_width):
                source_x = min(cell_width - 1, gx * GRID + GRID // 2)
                offset = ((start_y + source_y) * width + start_x + source_x) * 4
                red, green, blue, alpha = pixels[offset:offset + 4]
                if alpha == 0 or is_chroma_green(red, green, blue):
                    continue
                if green > max(red, blue):
                    green = max(red, blue)
                sampled[gy * grid_width + gx] = nearest_palette((red, green, blue), palette, palette_cache)
        bounds = bounds_of(sampled, grid_width, grid_height)
        sampled_frames.append((sampled, grid_width, grid_height, bounds))
    return sampled_frames


def opaque_bounds(pixels, width, height):
    points = []
    for y in range(height):
        for x in range(width):
            if pixels[(y * width + x) * 4 + 3]:
                points.append((x, y))
    if not points:
        raise RuntimeError("Referans kare saydam")
    return (
        min(x for x, _ in points),
        min(y for _, y in points),
        max(x for x, _ in points) + 1,
        max(y for _, y in points) + 1,
    )


def extract_existing_frame(pixels, width, frame_index):
    output = bytearray(FRAME * FRAME * 4)
    for y in range(FRAME):
        source_offset = (y * width + frame_index * FRAME) * 4
        target_offset = y * FRAME * 4
        output[target_offset:target_offset + FRAME * 4] = pixels[source_offset:source_offset + FRAME * 4]
    return output


def render_pose(source, scale):
    sampled, grid_width, grid_height, bounds = source
    x0, y0, x1, y1 = bounds
    center_x, bottom = (x0 + x1) * 0.5, y1
    output = bytearray(FRAME * FRAME * 4)
    for y in range(FRAME):
        source_y = math.floor(bottom + (y + 0.5 - FRAME) / scale)
        if source_y < 0 or source_y >= grid_height:
            continue
        for x in range(FRAME):
            source_x = math.floor(center_x + (x + 0.5 - FRAME * 0.5) / scale)
            if source_x < 0 or source_x >= grid_width:
                continue
            color = sampled[source_y * grid_width + source_x]
            if color is None:
                continue
            offset = (y * FRAME + x) * 4
            output[offset:offset + 4] = bytes((*color, 255))
    return output


def render_strip(path, columns, rows, count, target_height, palette, palette_cache,
                 keep_pose_scale=False):
    poses = sample_strip(path, columns, rows, count, palette, palette_cache)
    reference_height = poses[0][3][3] - poses[0][3][1]
    widest_pose = max(pose[3][2] - pose[3][0] for pose in poses)
    if reference_height <= 0:
        raise RuntimeError("Şerit referans pozu boş: " + path)
    scale = target_height / reference_height
    if widest_pose * scale > FRAME - 2:
        raise RuntimeError(
            "Poz mevcut 64px tuvale aynı ölçekte sığmıyor: "
            + path + " (genişlik " + str(round(widest_pose * scale, 1)) + "px)"
        )
    rendered = []
    scales = []
    for pose in poses:
        pose_height = pose[3][3] - pose[3][1]
        pose_width = pose[3][2] - pose[3][0]
        pose_scale = scale if keep_pose_scale else min(target_height / pose_height, (FRAME - 2) / pose_width)
        rendered.append(render_pose(pose, pose_scale))
        scales.append(pose_scale)
    return rendered, min(scales)


def scale_existing_frame(pixels, width, height, frame_index):
    output = bytearray(FRAME * FRAME * 4)
    for y in range(FRAME):
        for x in range(FRAME):
            source_offset = (y * width + frame_index * FRAME + x) * 4
            target_offset = (y * FRAME + x) * 4
            output[target_offset:target_offset + 4] = pixels[source_offset:source_offset + 4]
    return output


def png_chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)


def write_png(path, width, height, pixels):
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
    for filename, _, _, _ in STRIPS:
        path = os.path.join(ART_SOURCE, filename)
        if not os.path.isfile(path):
            raise FileNotFoundError(path)

    base_width, base_height, base_pixels = rgba_image(BASE_PATH)
    if (base_width, base_height) != (BASE_FRAMES * FRAME, FRAME):
        raise RuntimeError("John taban sheet ölçüsü beklenmiyor: %dx%d" % (base_width, base_height))
    palette_width, palette_height, palette_pixels = rgba_image(PALETTE_PATH)
    palette = read_palette(palette_width, palette_height, palette_pixels)
    target_bounds = opaque_bounds(extract_existing_frame(base_pixels, base_width, TARGET_FRAME), FRAME, FRAME)
    target_height = target_bounds[3] - target_bounds[1]
    palette_cache = {}

    frames = [scale_existing_frame(base_pixels, base_width, base_height, index) for index in range(BASE_FRAMES)]
    reports = []
    for filename, columns, rows, count in STRIPS:
        strip_path = os.path.join(ART_SOURCE, filename)
        new_frames, scale = render_strip(
            strip_path, columns, rows, count, target_height, palette, palette_cache,
            keep_pose_scale=filename == "john-death.png",
        )
        frames.extend(new_frames)
        reports.append("%s=%d scale=%.4f" % (filename, count, scale))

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

    print("frames=%d size=%dx%d PPU=16 pivot=0.5,0" % (len(frames), sheet_width, FRAME))
    print("target_height=%d palette=%d" % (target_height, len(palette)))
    print("strips=" + "; ".join(reports))


if __name__ == "__main__":
    main()
