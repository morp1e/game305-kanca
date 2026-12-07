#!/usr/bin/env python3
"""Convert the generated Brute reference sheets into crisp 16 PPU sprite sheets."""

import collections
import json
import math
import os
import struct
import subprocess
import zlib


PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), "../.."))
ART = os.path.join(PROJECT, "Assets/_Project/Art/Enemies/Brute")
SOURCE = os.path.join(ART, "source")
FRAME = 64
GRID = 8
BODY_HEIGHT = 44
FRAME_COUNTS = (4, 6, 2, 3, 2, 2, 4)
TOTAL_FRAMES = sum(FRAME_COUNTS)
MODEL_VIEWS = 5


def image_size(path):
    result = subprocess.check_output([
        "ffprobe", "-v", "error", "-select_streams", "v:0",
        "-show_entries", "stream=width,height", "-of", "json", path,
    ])
    stream = json.loads(result)["streams"][0]
    return stream["width"], stream["height"]


def read_rgb(path):
    width, height = image_size(path)
    pixels = subprocess.check_output([
        "ffmpeg", "-v", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgb24", "-",
    ], stderr=subprocess.PIPE)
    if len(pixels) != width * height * 3:
        raise RuntimeError("RGB boyutu uyuşmuyor: " + path)
    return width, height, pixels


def read_rgba(path):
    width, height = image_size(path)
    pixels = subprocess.check_output([
        "ffmpeg", "-v", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgba", "-",
    ], stderr=subprocess.PIPE)
    if len(pixels) != width * height * 4:
        raise RuntimeError("RGBA boyutu uyuşmuyor: " + path)
    return width, height, pixels


def chroma_green(red, green, blue):
    return green > 40 and green - max(red, blue) > 25


def sample_region(image, box):
    width, height, rgb = image
    x0, y0, x1, y1 = box
    grid_width = (x1 - x0) // GRID
    grid_height = (y1 - y0) // GRID
    pixels = [None] * (grid_width * grid_height)
    for gy in range(grid_height):
        sy = y0 + gy * GRID + GRID // 2
        for gx in range(grid_width):
            sx = x0 + gx * GRID + GRID // 2
            offset = (sy * width + sx) * 3
            red, green, blue = rgb[offset:offset + 3]
            if chroma_green(red, green, blue):
                continue
            if green > max(red, blue):
                green = max(red, blue)
            pixels[gy * grid_width + gx] = (red, green, blue)
    points = [(x, y) for y in range(grid_height) for x in range(grid_width)
              if pixels[y * grid_width + x] is not None]
    if not points:
        return None
    bounds = (min(x for x, _ in points), min(y for _, y in points),
              max(x for x, _ in points) + 1, max(y for _, y in points) + 1)
    return grid_width, grid_height, pixels, bounds


def median_palette(histogram, limit):
    boxes = [list(histogram.items())]
    while len(boxes) < limit:
        choice = None
        choice_score = -1
        for index, box in enumerate(boxes):
            if len(box) < 2:
                continue
            ranges = [max(color[axis] for color, _ in box) - min(color[axis] for color, _ in box)
                      for axis in range(3)]
            axis = max(range(3), key=lambda item: ranges[item])
            score = ranges[axis] * sum(count for _, count in box)
            if score > choice_score:
                choice, choice_score = (index, axis), score
        if choice is None or choice_score <= 0:
            break
        index, axis = choice
        box = sorted(boxes.pop(index), key=lambda item: item[0][axis])
        halfway = sum(count for _, count in box) / 2
        running = 0
        split = 1
        for split, (_, count) in enumerate(box, 1):
            running += count
            if running >= halfway:
                break
        split = max(1, min(len(box) - 1, split))
        boxes.extend((box[:split], box[split:]))
    palette = []
    for box in boxes:
        count = sum(amount for _, amount in box)
        color = tuple(int(round(sum(rgb[axis] * amount for rgb, amount in box) / count))
                      for axis in range(3))
        if color not in palette:
            palette.append(color)
    return palette


def build_palette(regions):
    histogram = collections.Counter()
    darkest = None
    for grid_width, grid_height, pixels, _ in regions:
        histogram.update(pixel for pixel in pixels if pixel is not None)
    if not histogram:
        raise RuntimeError("Brute paleti boş")
    darkest = min(histogram, key=lambda color: color[0] * 299 + color[1] * 587 + color[2] * 114)
    remainder = histogram.copy()
    remainder.pop(darkest, None)
    palette = [darkest] + median_palette(remainder, 23)
    return palette[:24]


def palette_color(color, palette, cache):
    if color not in cache:
        cache[color] = min(palette, key=lambda candidate: sum(
            (color[axis] - candidate[axis]) ** 2 for axis in range(3)))
    return cache[color]


def render_frame(source, scale, palette, cache):
    grid_width, grid_height, sampled, bounds = source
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
            color = palette_color(color, palette, cache)
            offset = (y * FRAME + x) * 4
            output[offset:offset + 4] = bytes((*color, 255))
    return output


def chunk(kind, data):
    return (struct.pack(">I", len(data)) + kind + data
            + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF))


def write_png(path, width, height, pixels):
    if len(pixels) != width * height * 4:
        raise RuntimeError("PNG piksel tamponu hatalı: " + path)
    stride = width * 4
    raw = bytearray()
    for y in range(height):
        raw.append(0)
        raw.extend(pixels[y * stride:(y + 1) * stride])
    output = b"\x89PNG\r\n\x1a\n"
    output += chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
    output += chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    output += chunk(b"IEND", b"")
    with open(path, "wb") as stream:
        stream.write(output)


def write_sidecar(path, frames):
    sidecar = {
        "ppu": 16,
        "frameWidth": FRAME,
        "frameHeight": FRAME,
        "frames": frames,
        "columns": frames,
        "pivot": [0.5, 0.0],
    }
    with open(path, "w", encoding="utf-8") as stream:
        json.dump(sidecar, stream, indent=2)
        stream.write("\n")


def sheet_bytes(frames):
    width = len(frames) * FRAME
    sheet = bytearray(width * FRAME * 4)
    for frame_index, frame in enumerate(frames):
        for y in range(FRAME):
            source = y * FRAME * 4
            target = (y * width + frame_index * FRAME) * 4
            sheet[target:target + FRAME * 4] = frame[source:source + FRAME * 4]
    return width, sheet


def nearest_scale(src, width, height, factor):
    scaled_width, scaled_height = width * factor, height * factor
    output = bytearray(scaled_width * scaled_height * 4)
    for y in range(scaled_height):
        for x in range(scaled_width):
            source = ((y // factor) * width + x // factor) * 4
            target = (y * scaled_width + x) * 4
            output[target:target + 4] = src[source:source + 4]
    return scaled_width, scaled_height, output


def crop_rgba(src, image_width, x0, y0, crop_width, crop_height):
    output = bytearray(crop_width * crop_height * 4)
    for y in range(crop_height):
        source = ((y0 + y) * image_width + x0) * 4
        target = y * crop_width * 4
        output[target:target + crop_width * 4] = src[source:source + crop_width * 4]
    return output


def paste_rgba(source, source_width, source_height, dest, dest_width, dest_height, x0, y0):
    for y in range(source_height):
        dy = y0 + y
        if dy < 0 or dy >= dest_height:
            continue
        for x in range(source_width):
            dx = x0 + x
            if dx < 0 or dx >= dest_width:
                continue
            source_offset = (y * source_width + x) * 4
            if source[source_offset + 3] == 0:
                continue
            dest_offset = (dy * dest_width + dx) * 4
            dest[dest_offset:dest_offset + 4] = source[source_offset:source_offset + 4]


def write_scale_preview(brute_frame):
    factor = 3
    john_path = os.path.join(PROJECT, "Assets/_Project/Art/Characters/John/john-sheet.png")
    boss_path = os.path.join(PROJECT, "Assets/_Project/Art/Bosses/ShieldedHeavy/ShieldedHeavySheet.png")
    john_width, john_height, john_pixels = read_rgba(john_path)
    boss_width, boss_height, boss_pixels = read_rgba(boss_path)
    john_frame = crop_rgba(john_pixels, john_width, 0, 0, FRAME, FRAME)
    boss_frame_width, boss_frame_height = 128, 112
    boss_frame = crop_rgba(boss_pixels, boss_width, 0, 0, boss_frame_width, boss_frame_height)
    scaled_brute = nearest_scale(brute_frame, FRAME, FRAME, factor)
    scaled_john = nearest_scale(john_frame, FRAME, FRAME, factor)
    scaled_boss = nearest_scale(boss_frame, boss_frame_width, boss_frame_height, factor)

    width, height = 928, 368
    background = (24, 21, 28, 255)
    canvas = bytearray(background * (width * height))
    baseline = height - 16
    paste_rgba(scaled_brute[2], scaled_brute[0], scaled_brute[1], canvas, width, height,
               32, baseline - scaled_brute[1])
    paste_rgba(scaled_john[2], scaled_john[0], scaled_john[1], canvas, width, height,
               288, baseline - scaled_john[1])
    paste_rgba(scaled_boss[2], scaled_boss[0], scaled_boss[1], canvas, width, height,
               520, baseline - scaled_boss[1])
    write_png(os.path.join(ART, "brute-scale-preview.png"), width, height, canvas)


def main():
    model_path = os.path.join(SOURCE, "brute-model-reference.png")
    atlas_path = os.path.join(SOURCE, "brute-animation-reference.png")
    for path in (model_path, atlas_path):
        if not os.path.isfile(path):
            raise FileNotFoundError(path)

    atlas_image = read_rgb(atlas_path)
    atlas_width, atlas_height, _ = atlas_image
    cell_width, cell_height = atlas_width / 6, atlas_height / 7
    if abs(cell_width - cell_height) > 2:
        raise RuntimeError("Animasyon atlası 6x7 kare hücre değil: %dx%d" % (atlas_width, atlas_height))

    atlas_regions = []
    for row, count in enumerate(FRAME_COUNTS):
        for column in range(6):
            box = (round(column * cell_width), round(row * cell_height),
                   round((column + 1) * cell_width), round((row + 1) * cell_height))
            region = sample_region(atlas_image, box)
            if column < count:
                if region is None:
                    raise RuntimeError("Beklenen kare boş: row=%d column=%d" % (row, column))
                atlas_regions.append((row, column, region))
            elif region is not None:
                raise RuntimeError("Boş kalması gereken hücre dolu: row=%d column=%d" % (row, column))

    model_image = read_rgb(model_path)
    model_width, model_height, _ = model_image
    model_regions = []
    for column in range(MODEL_VIEWS):
        box = (round(column * model_width / MODEL_VIEWS), 0,
               round((column + 1) * model_width / MODEL_VIEWS), model_height)
        region = sample_region(model_image, box)
        if region is None:
            raise RuntimeError("Model görünümü boş: column=%d" % column)
        model_regions.append(region)

    palette = build_palette([region for _, _, region in atlas_regions] + model_regions)
    cache = {}
    idle_height = atlas_regions[0][2][3][3] - atlas_regions[0][2][3][1]
    scale = BODY_HEIGHT / idle_height
    model_height = model_regions[2][3][3] - model_regions[2][3][1]
    model_scale = BODY_HEIGHT / model_height

    animation_frames = []
    for _, _, region in atlas_regions:
        animation_frames.append(render_frame(region, scale, palette, cache))
    model_frames = [render_frame(region, model_scale, palette, cache) for region in model_regions]

    sheet_width, sheet = sheet_bytes(animation_frames)
    sheet_path = os.path.join(ART, "brute-sheet.png")
    write_png(sheet_path, sheet_width, FRAME, sheet)
    write_sidecar(sheet_path + ".slice.json", TOTAL_FRAMES)

    model_sheet_width, model_sheet = sheet_bytes(model_frames)
    model_sheet_path = os.path.join(ART, "brute-model-sheet.png")
    write_png(model_sheet_path, model_sheet_width, FRAME, model_sheet)
    write_sidecar(model_sheet_path + ".slice.json", MODEL_VIEWS)

    write_scale_preview(animation_frames[0])
    print("frames=%s size=%dx%d PPU=16 pivot=0.5,0" % (TOTAL_FRAMES, sheet_width, FRAME))
    print("clips=idle:0-3,walk:4-9,windup:10-11,attack:12-14,recover:15-16,hurt:17-18,death:19-22")
    print("palette=%d idle_height=%d animation_scale=%.4f model_scale=%.4f model_views=%d" % (
        len(palette), BODY_HEIGHT, scale, model_scale, len(model_frames)))
    print("preview=brute-scale-preview.png order=Brute,John,ShieldedHeavy at shared 16 PPU")


if __name__ == "__main__":
    main()
