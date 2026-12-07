#!/usr/bin/env python3
"""Seed editable Aseprite attack clips and export slice hitboxes as JSON."""
import argparse
import json
import math
import re
import struct
import subprocess
import tempfile
from pathlib import Path

ASEPRITE = "/Users/morp1e/Library/Application Support/Steam/steamapps/common/Aseprite/Aseprite.app/Contents/MacOS/aseprite"
ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "tools" / "aseprite"
SOURCE = ROOT / "Assets/_Project/Art/Characters/John/v2/source"
ART_SOURCE = ROOT / "tools/art-source/john-attacks"
ATTACKS = ROOT / "Assets/_Project/Data/Combat/Attacks"
OUT = ROOT / "Assets/_Project/Data/Combat/Hitboxes"
PPU = 16
PIVOT = (48, 96)
HIT_FRAMES = {'attack_1': 3, 'attack_2': 0, 'attack_3': 4, 'air_attack': 3}
CLIPS = {
    'attack_1': (SOURCE/'attack_1/john-attack_1-strip.png', 'attack_1', 'attack_1'),
    'attack_2': (SOURCE/'attack_2/john-attack_2-strip.png', 'attack_2', 'attack_2'),
    'attack_3': (SOURCE/'attack_3/john-attack_3-strip.png', 'attack_3', 'attack_3'),
    'air_attack': (SOURCE/'attack_1-temp-v1/john-attack_1-strip.png', 'air_attack', 'attack_air'),
}


def run(command):
    result = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
    if result.returncode:
        raise RuntimeError(result.stderr or result.stdout or f'command failed: {command[0]}')
    return result.stdout


def png_size(path):
    data = Path(path).read_bytes()
    if data[:8] != b'\x89PNG\r\n\x1a\n' or data[12:16] != b'IHDR':
        raise ValueError(f'not a PNG: {path}')
    return struct.unpack('>II', data[16:24])


def asset_config(asset_name):
    """Read existing authored geometry only for one-time source seeding."""
    text = (ATTACKS/f'{asset_name}.asset').read_text()
    entries = []
    for block in re.findall(r'  - activeFrame:.*?(?=\n  - activeFrame:|\Z)', text, re.S):
        def val(key):
            found = re.search(r'\b'+key+r':\s*([^\n]+)', block)
            if not found:
                raise ValueError(f'{asset_name}: missing {key}')
            return found.group(1).strip()
        offset = re.search(r'offset: \{x: ([^,]+), y: ([^}]+)\}', block)
        size = re.search(r'size: \{x: ([^,]+), y: ([^}]+)\}', block)
        entries.append({'offset': [float(offset.group(1)), float(offset.group(2))],
                        'size': [float(size.group(1)), float(size.group(2))],
                        'angle': float(val('angle'))})
    if not entries:
        raise ValueError(f'{asset_name} has no authored hitbox')
    return entries[0]


def seeded_boxes(name):
    """Approximate the existing capsule with three axis-aligned source boxes."""
    _, _, asset_name = CLIPS[name]
    base = asset_config(asset_name)
    length = base['size'][0] * PPU
    thickness = base['size'][1] * PPU
    angle = math.radians(base['angle'])
    straight = max(0, length - thickness)
    # Three overlapping pixel boxes follow the old capsule centerline.  The
    # endpoint boxes include the round ends; total box area stays near capsule area.
    span = length / 3
    endpoint = max(0, straight / 2 - 1)
    spans = [(-endpoint, span + 1), (0, span), (endpoint, span + 1)]
    boxes = []
    cx = PIVOT[0] + base['offset'][0] * PPU
    cy = PIVOT[1] - base['offset'][1] * PPU
    for along, span in spans:
        px = cx + along * math.cos(angle)
        py = cy - along * math.sin(angle)
        # Axis-aligned bounds around each sampled old capsule segment.
        side = thickness
        horizontal = abs(math.cos(angle)) >= abs(math.sin(angle))
        width = max(1, round(span if horizontal else side))
        height = max(1, round(side if horizontal else span))
        left = round(px - width / 2)
        top = round(py - height / 2)
        boxes.append({'x': left, 'y': top, 'w': width, 'h': height})
    return boxes


def chunk(kind, payload):
    return struct.pack('<IH', 6 + len(payload), kind) + payload


def slice_chunk(name, keys):
    # Slice chunk flags: pivot info.  Slice color follows it as User Data.
    name_bytes = name.encode('utf-8')
    payload = bytearray(struct.pack('<IIIH', len(keys), 2, 0, len(name_bytes)) + name_bytes)
    for frame, rect in keys:
        x, y, w, h = rect
        payload += struct.pack('<IiiIIii', frame, x, y, w, h, 0, 0)
    return chunk(0x2022, payload) + chunk(0x2020, struct.pack('<I4B', 2, 255, 0, 0, 255))


def add_seed_slices(path, name, frame_count):
    """Inject standard Aseprite slice chunks into the first frame."""
    data = bytearray(Path(path).read_bytes())
    if struct.unpack_from('<H', data, 4)[0] != 0xA5E0:
        raise ValueError(f'not an Aseprite file: {path}')
    frame_offset = 128
    frame_size, magic, old_chunks = struct.unpack_from('<IHH', data, frame_offset)
    if magic != 0xF1FA:
        raise ValueError(f'invalid first frame in {path}')
    chunk_count = struct.unpack_from('<I', data, frame_offset + 12)[0] or old_chunks
    offset = frame_offset + 16
    for _ in range(chunk_count):
        size = struct.unpack_from('<I', data, offset)[0]
        offset += size
    all_boxes = [seeded_boxes(name) if i == HIT_FRAMES[name] else [] for i in range(frame_count)]
    max_boxes = max(map(len, all_boxes), default=0)
    additions = bytearray()
    for box_index in range(max_boxes):
        keys = []
        for frame, boxes in enumerate(all_boxes):
            if box_index < len(boxes):
                b = boxes[box_index]
                rect = (b['x'], b['y'], b['w'], b['h'])
            else:
                rect = (0, 0, 0, 0)
            keys.append((frame, rect))
        label = 'hitbox' if box_index == 0 else f'hitbox_{box_index+1}'
        additions += slice_chunk(label, keys)
    data[offset:offset] = additions
    struct.pack_into('<I', data, frame_offset, frame_size + len(additions))
    if old_chunks == 0xFFFF:
        struct.pack_into('<I', data, frame_offset + 12, chunk_count + max_boxes * 2)
    else:
        struct.pack_into('<H', data, frame_offset + 6, chunk_count + max_boxes * 2)
        struct.pack_into('<I', data, frame_offset + 12, chunk_count + max_boxes * 2)
    struct.pack_into('<I', data, 0, len(data))
    Path(path).write_bytes(data)


def build_source(name):
    source, tag, _ = CLIPS[name]
    width, height = png_size(source)
    if height != 96 or width % 96:
        raise ValueError(f'{source}: expected 96px strip cells, got {width}x{height}')
    count = width // 96
    ART_SOURCE.mkdir(parents=True, exist_ok=True)
    source_copy = ART_SOURCE/f'john-{name}-strip.png'
    source_copy.write_bytes(source.read_bytes())
    output = ART_SOURCE/f'john-{name}.aseprite'
    run([ASEPRITE, '--batch', '--script-param', f'source={source_copy}',
         '--script-param', f'output={output}', '--script-param', f'clip={tag}',
         '--script', str(TOOLS/'build_attack_sources.lua')])
    add_seed_slices(output, name, count)


def export(name, build=False):
    source, tag, _ = CLIPS[name]
    width, height = png_size(source)
    count = width // 96
    if build:
        build_source(name)
    ase = ART_SOURCE/f'john-{name}.aseprite'
    output = Path(tempfile.gettempdir())/f'john-{name}-slices.json'
    run([ASEPRITE, '--batch', str(ase), '--list-slices', '--data', str(output), '--format', 'json-array'])
    exported = json.loads(output.read_text())
    slices = exported.get('meta', {}).get('slices', [])
    hit_slices = [item for item in slices if item.get('name', '').startswith('hitbox')]
    if not hit_slices:
        raise ValueError(f'{ase}: no slices named hitbox* found')
    for item in hit_slices:
        if item.get('color', '').lower() != '#ff0000ff':
            raise ValueError(f"{ase}: slice {item.get('name')} must be red #ff0000")
    frame_boxes = [[] for _ in range(count)]
    for item in hit_slices:
        for key in item.get('keys', []):
            frame = int(key['frame'])
            bounds = key['bounds']
            if 0 <= frame < count and bounds['w'] > 0 and bounds['h'] > 0:
                x, y, w, h = (bounds[k] for k in ('x', 'y', 'w', 'h'))
                px_cx, px_cy = x + w/2, y + h/2
                frame_boxes[frame].append({
                    'pixelCenter': {'x': px_cx, 'y': px_cy},
                    'offsetPx': {'x': px_cx-PIVOT[0], 'y': PIVOT[1]-px_cy},
                    'offsetUnits': {'x': (px_cx-PIVOT[0])/PPU, 'y': (PIVOT[1]-px_cy)/PPU},
                    'sizePx': {'x': w, 'y': h},
                    'sizeUnits': {'x': w/PPU, 'y': h/PPU},
                    'angle': 0, 'shape': 'box', 'slice': item['name']})
    active = [i for i, boxes in enumerate(frame_boxes) if boxes]
    if not active:
        raise ValueError(f'{ase}: no hitbox slice keys have non-zero bounds')
    first, last = min(active), max(active)
    doc = {'clip': name, 'tag': tag, 'frameDurationMs': 83,
           'pivotPx': {'x': PIVOT[0], 'y': PIVOT[1]}, 'pixelsPerUnit': PPU,
           'startupFrames': first, 'recoveryFrames': count-last-1,
           'activeFrameStart': first, 'activeFrameEnd': last,
           'activeFrameCount': len(active),
           'frames': [{'frame': i, 'boxes': boxes} for i, boxes in enumerate(frame_boxes)]}
    (OUT/f'{name}.hitbox.json').parent.mkdir(parents=True, exist_ok=True)
    (OUT/f'{name}.hitbox.json').write_text(json.dumps(doc, indent=2)+'\n')
    return doc


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--build-sources', action='store_true')
    parser.add_argument('--name', choices=list(CLIPS))
    args = parser.parse_args()
    for name in ([args.name] if args.name else CLIPS):
        doc = export(name, args.build_sources)
        print(f"{name}: {len(doc['frames'])} frames, active {doc['activeFrameStart']}..{doc['activeFrameEnd']}")


if __name__ == '__main__':
    main()
