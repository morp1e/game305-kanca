#!/usr/bin/env python3
"""Verify seeded Aseprite slices round-trip to axis-aligned combat JSON."""
import json
import math
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import build_attacks as pipeline

for name, (source, tag, asset_name) in pipeline.CLIPS.items():
    pipeline.build_source(name)
    document = pipeline.export(name)
    seed = pipeline.asset_config(asset_name)
    width, _ = pipeline.png_size(source)
    frame_count = width // 96
    expected_frame = pipeline.HIT_FRAMES[name]
    active = [frame for frame in document['frames'] if frame['boxes']]
    assert [frame['frame'] for frame in active] == [expected_frame], (name, active)
    assert document['activeFrameStart'] == expected_frame
    assert document['activeFrameEnd'] == expected_frame
    assert document['startupFrames'] == expected_frame
    assert document['recoveryFrames'] == frame_count - expected_frame - 1
    boxes = active[0]['boxes']
    assert 1 <= len(boxes) <= 3, (name, len(boxes))
    assert all(box['angle'] == 0 and box['shape'] == 'box' for box in boxes), name
    assert all(box['offsetPx']['x'] > 0 for box in boxes), (name, boxes)

    # The three rectangles approximate the former capsule. Compare their total
    # area with the old capsule area and verify both end-box centers remain at
    # its two centerline tips within two source pixels.
    length = seed['size'][0] * pipeline.PPU
    thickness = seed['size'][1] * pipeline.PPU
    capsule_area = (length - thickness) * thickness + math.pi * (thickness / 2) ** 2
    box_area = sum(box['sizePx']['x'] * box['sizePx']['y'] for box in boxes)
    assert 0.85 <= box_area / capsule_area <= 1.15, (name, box_area, capsule_area)
    theta = math.radians(seed['angle'])
    expected_offset = (length - thickness) / 2
    center_x = 48 + seed['offset'][0] * 16
    center_y = 96 - seed['offset'][1] * 16
    ux, uy = math.cos(theta), -math.sin(theta)
    center_projection = seed['offset'][0] * 16 * math.cos(theta) + seed['offset'][1] * 16 * math.sin(theta)
    centers = sorted((box['pixelCenter'] for box in boxes),
                     key=lambda p: (p['x'] - 48) * math.cos(theta) - (p['y'] - 96) * math.sin(theta))
    projected = [(p['x'] - 48) * math.cos(theta) - (p['y'] - 96) * math.sin(theta) for p in centers]
    assert abs(projected[0] - (center_projection - expected_offset)) <= 2, (name, projected)
    assert abs(projected[-1] - (center_projection + expected_offset)) <= 2, (name, projected)
    capsule_half = max(0, (length - thickness) / 2)
    capsule_radius = thickness / 2
    sampled = covered = 0
    for y in range(128):
        for x in range(96):
            px, py = x + 0.5, y + 0.5
            along = max(-capsule_half, min(capsule_half, (px-center_x)*ux + (py-center_y)*uy))
            dx = px - (center_x + along*ux)
            dy = py - (center_y + along*uy)
            if dx*dx + dy*dy > capsule_radius*capsule_radius:
                continue
            sampled += 1
            if any(abs(px-box['pixelCenter']['x']) <= box['sizePx']['x']/2 and
                   abs(py-box['pixelCenter']['y']) <= box['sizePx']['y']/2 for box in boxes):
                covered += 1
    coverage = covered / sampled
    assert coverage >= 0.85, (name, covered, sampled, coverage)

    ase = pipeline.ART_SOURCE/f'john-{name}.aseprite'
    layers = subprocess.run([pipeline.ASEPRITE, '--batch', '--list-layers', str(ase)],
                             check=True, text=True, capture_output=True).stdout.splitlines()
    assert layers == ['body'], (name, layers)
    raw_path = Path(tempfile.gettempdir())/f'john-{name}-test-slices.json'
    pipeline.run([pipeline.ASEPRITE, '--batch', str(ase), '--list-slices', '--data', str(raw_path), '--format', 'json-array'])
    slices = json.loads(raw_path.read_text())['meta']['slices']
    hit_slices = [item for item in slices if item['name'].startswith('hitbox')]
    assert len(hit_slices) == len(boxes), (name, len(hit_slices), len(boxes))
    assert all(item['color'].lower() == '#ff0000ff' for item in hit_slices), name
    print(f'PASS {name}: HIT frame {expected_frame}, {len(boxes)} red slices, area {box_area/capsule_area:.1%}, sampled coverage {coverage:.1%}')
