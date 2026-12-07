#!/usr/bin/env python3
"""Targeted pixel round-trip check for the four seeded John attack definitions."""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
import build_attacks as pipeline

def near(actual, expected, label):
    if abs(actual-expected) > 1.0:
        raise AssertionError(f'{label}: got {actual:.3f}px, expected {expected:.3f}px (tolerance 1px)')

for name in pipeline.CLIPS:
    document = pipeline.export(name)
    seed = pipeline.asset_config(pipeline.ASSETS[name])
    active = [frame for frame in document['frames'] if frame['boxes']]
    assert len(active) == 1, (name, len(active))
    expected_frame = pipeline.HIT_FRAMES[name]
    assert document['activeFrameStart'] == expected_frame
    assert document['activeFrameEnd'] == expected_frame
    assert document['startupFrames'] == expected_frame
    assert document['recoveryFrames'] == len(document['frames'])-expected_frame-1
    source = seed['hitboxes'][0]
    box = active[0]['boxes'][0]
    near(box['offsetPx']['x'], source['offset'][0]*16, name+' offset x')
    near(box['offsetPx']['y'], source['offset'][1]*16, name+' offset y')
    near(box['sizePx']['x'], source['size'][0]*16, name+' width')
    near(box['sizePx']['y'], source['size'][1]*16, name+' height')
    angle_delta = abs((box['angle']-source['angle']+90)%180-90)
    near(angle_delta, 0, name+' angle')
    print(f"PASS {name}: {len(active)} active frames, seed geometry within 1 px")
