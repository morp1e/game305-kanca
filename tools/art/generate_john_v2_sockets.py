#!/usr/bin/env python3
"""Build and validate John's v2 per-atlas-frame socket measurements."""
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2] / "Assets/_Project/Art/Characters/John/v2"
OUT = ROOT / "sockets-v2.json"

# Coordinates are top-left pixel indices. Hand coordinates start with the
# measured values in each olcum.md; shoulder and far-hand points are aligned
# to the visible arm pixels in the corresponding source pose.
clips = [
    ("idle/john-idle-strip.png", 0, [(41,74)]*6, [(38,74)]*6, [(51,55)]*6),
    ("run/john-run-strip.png", 0, [(46,78),(52,78)], [(38,75),(39,75)], [(50,56),(50,56)]),
    ("run/john-run-strip.png", 2, [(56,72),(57,68),(57,69),(55,72),(51,75),(53,73)], [(38,75)]*6, [(50,56)]*6),
    ("jump-fall-land/john-jump-fall-land-strip.png", 0, [(41,74),(41,74),(41,74),(41,74),(41,74),(41,74),(41,74)], [(38,75)]*7, [(50,56)]*7),
    ("wall_slide/john-wallslide-strip.png", 0, [(54,59)]*4, [(39,74)]*4, [(49,55)]*4),
    ("hurt/john-hurt-strip.png", 0, [(43,73),(42,74),(40,74)], [(39,74)]*3, [(50,55)]*3),
    ("death/john-death-strip.png", 0, [(37,71),(37,69),(36,70),(35,78),(24,88),(40,92)], [(39,74)]*6, [(49,56)]*6),
    ("attack_1/john-attack_1-strip.png", 0, [(38,72),(37,58),(56,59),(58,71),(58,73),(54,67),(43,73)], [(38,74)]*7, [(50,55)]*7),
    ("kanca/john-kanca-strip.png", 0, [(39,72)]*3+[(39,72)]*2, [(60,62)]*3+[(56,67)]*2, [(50,55)]*5),
]

def opaque_near(image, x, y, hand=False):
    candidates=[]
    for radius in range(0, 97):
        for yy in range(max(0,y-radius), min(96,y+radius+1)):
            for xx in range(max(0,x-radius), min(96,x+radius+1)):
                r,g,b,a=image.getpixel((xx,yy))
                if a == 0: continue
                # Skin palette samples are preferred for hand sockets.
                skin = r >= 130 and g >= 65 and r > g * 1.12 and b < 125
                candidates.append((0 if (skin or not hand) else 1000, (xx-x)**2+(yy-y)**2, xx, yy))
        if candidates:
            best=min(candidates)
            if best[0] < 1000 or not hand: return [best[2],best[3]]
    if candidates:
        best=min(candidates,key=lambda item:(item[1],item[2],item[3]))
        return [best[2],best[3]]
    raise ValueError(f"No opaque {'hand' if hand else 'body'} pixel near {(x,y)}")

records=[]
for path, offset, sword, hook, shoulder in clips:
    strip=Image.open(ROOT/"source"/path).convert("RGBA")
    count=len(sword)
    for i in range(count):
        frame=strip.crop(((offset+i)*96,0,(offset+i+1)*96,96))
        records.append({"frame":len(records),
            "shoulder":dict(zip(("x","y"),opaque_near(frame,*shoulder[i]))),
            "hook_hand":dict(zip(("x","y"),opaque_near(frame,*hook[i],hand=True))),
            "sword_grip":dict(zip(("x","y"),opaque_near(frame,*sword[i],hand=True)))})

assert len(records)==46, len(records)
OUT.write_text(json.dumps({"source":"john-v2-sheet.png","ppu":16,"frameSize":96,"coordinateOrigin":"top-left-pixel-center","frames":records},indent=2)+"\n")
print(f"Validated {sum(3 for _ in records)} opaque socket points across {len(records)} authored frames: {OUT}")
