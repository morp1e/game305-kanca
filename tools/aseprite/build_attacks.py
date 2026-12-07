#!/usr/bin/env python3
"""Build layered John attack sources and import hitbox pixels as JSON."""
import argparse, json, math, os, re, struct, subprocess, sys, zlib, tempfile
from pathlib import Path

ASEPRITE = "/Users/morp1e/Library/Application Support/Steam/steamapps/common/Aseprite/Aseprite.app/Contents/MacOS/aseprite"
ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "tools" / "aseprite"
SOURCE = ROOT / "Assets/_Project/Art/Characters/John/v2/source"
ART_SOURCE = ROOT / "tools/art-source/john-attacks"
ATTACKS = ROOT / "Assets/_Project/Data/Combat/Attacks"
OUT = ROOT / "Assets/_Project/Data/Combat/Hitboxes"

def png(path):
    raw = Path(path).read_bytes(); assert raw[:8] == b'\x89PNG\r\n\x1a\n'
    pos=8; chunks=[]
    while pos < len(raw):
        n=struct.unpack('>I',raw[pos:pos+4])[0]; typ=raw[pos+4:pos+8]; data=raw[pos+8:pos+8+n]; pos += 12+n
        if typ == b'IHDR': w,h,depth,color,_,_,interlace=struct.unpack('>IIBBBBB',data)
        if typ == b'IDAT': chunks.append(data)
        if typ == b'IEND': break
    bpp={6:4,2:3,0:1}.get(color); assert depth==8 and bpp and interlace==0, (depth,color,interlace)
    packed=zlib.decompress(b''.join(chunks)); stride=w*bpp; rows=[]; p=0; prev=bytearray(stride)
    for y in range(h):
        f=packed[p]; p+=1; scan=bytearray(packed[p:p+stride]); p+=stride
        for i in range(stride):
            a=scan[i-bpp] if i>=bpp else 0; b=prev[i]; c=prev[i-bpp] if i>=bpp else 0
            if f==1: scan[i]=(scan[i]+a)&255
            elif f==2: scan[i]=(scan[i]+b)&255
            elif f==3: scan[i]=(scan[i]+((a+b)//2))&255
            elif f==4:
                q=a+b-c; pa=abs(q-a); pb=abs(q-b); pc=abs(q-c); scan[i]=(scan[i]+(a if pa<=pb and pa<=pc else b if pb<=pc else c))&255
        rows.append(scan); prev=scan
    return w,h,bpp,rows

def asset_config(name):
    text=(ATTACKS/(name+'.asset')).read_text();
    def scalar(key, default=None):
        m=re.search(r'^  '+key+r':\s*([^\n]+)',text,re.M); return m.group(1).strip() if m else default
    frames=int(scalar('activeFrames','1')); start=int(scalar('startupFrames','0')); recovery=int(scalar('recoveryFrames','0'))
    m=re.search(r'  hitboxes:\n((?:  - .*\n(?:    .*\n)*)+)',text)
    if not m: raise ValueError(f'{name} has no hitbox list')
    entries=[]
    for block in re.findall(r'  - activeFrame:.*?(?=\n  - activeFrame:|\Z)',m.group(1),re.S):
        def val(key): return re.search(r'\b'+key+r':\s*([^\n]+)',block).group(1).strip()
        off=re.search(r'offset: \{x: ([^,]+), y: ([^}]+)\}',block); size=re.search(r'size: \{x: ([^,]+), y: ([^}]+)\}',block)
        entries.append(dict(activeFrame=int(val('activeFrame')), shape=int(val('shape')), offset=[float(off.group(1)),float(off.group(2))],size=[float(size.group(1)),float(size.group(2))],angle=float(val('angle'))))
    return dict(startupFrames=start, activeFrames=frames, recoveryFrames=recovery, hitboxes=entries)

CLIPS={
 'attack_1': (SOURCE/'attack_1/john-attack_1-strip.png', 'attack_1'),
 'attack_2': (SOURCE/'attack_2/john-attack_2-strip.png', 'attack_2'),
 'attack_3': (SOURCE/'attack_3/john-attack_3-strip.png', 'attack_3'),
 'air_attack': (SOURCE/'attack_1-temp-v1/john-attack_1-strip.png', 'air_attack'),
}
ASSETS={'attack_1':'attack_1','attack_2':'attack_2','attack_3':'attack_3','air_attack':'attack_air'}
HIT_FRAMES={'attack_1':3,'attack_2':0,'attack_3':4,'air_attack':3}

def run(command):
    result=subprocess.run(command,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
    if result.returncode: raise RuntimeError(result.stderr or result.stdout or f'command failed: {command[0]}')

def connected(mask,w,h):
    seen=set(); comps=[]
    for y in range(h):
      for x in range(w):
        if not mask[y][x] or (x,y) in seen: continue
        stack=[(x,y)]; seen.add((x,y)); pts=[]
        while stack:
          px,py=stack.pop(); pts.append((px+.5,py+.5))
          for ny in range(max(0,py-1),min(h,py+2)):
            for nx in range(max(0,px-1),min(w,px+2)):
              if mask[ny][nx] and (nx,ny) not in seen: seen.add((nx,ny)); stack.append((nx,ny))
        comps.append(pts)
    return comps

def minimum_rect(points):
    best=None
    for d in range(1800):
      a=math.radians(d/10); c=math.cos(a); s=math.sin(a)
      xs=[x*c+y*s for x,y in points]; ys=[-x*s+y*c for x,y in points]
      loX,hiX=min(xs),max(xs); loY,hiY=min(ys),max(ys); area=(hiX-loX)*(hiY-loY)
      if best is None or area<best[0]: best=(area,(loX,hiX,loY,hiY,a,c,s))
    _,(lx,hx,ly,hy,a,c,s)=best
    cx=((lx+hx)/2)*c-((ly+hy)/2)*s; cy=((lx+hx)/2)*s+((ly+hy)/2)*c
    bw,bh=hx-lx+1,hy-ly+1; degrees=math.degrees(a)
    if bw < bh:
      bw,bh=bh,bw; degrees=(degrees+90)%180
    return cx,cy,bw,bh,degrees

def export(name, build=False):
    source,tag=CLIPS[name]; cfg=asset_config(ASSETS[name]); w,h,_,_=png(source); count=w//96
    if w%96 or h!=96: raise ValueError(f'{source}: expected 96px strip cells, got {w}x{h}')
    if build:
      ART_SOURCE.mkdir(parents=True,exist_ok=True); (OUT).mkdir(parents=True,exist_ok=True)
      src=ART_SOURCE/f'john-{name}-strip.png'; src.write_bytes(source.read_bytes())
      config={'frameCount':count,'frames':[{'boxes':[]} for _ in range(count)]}
      base=cfg['hitboxes'][0]
      # Use the measured HIT frame and seed it with the current AttackDefinition geometry.
      active=HIT_FRAMES[name]
      if active >= count: raise ValueError(f'{name}: HIT frame {active} is outside {count}-frame source')
      config['frames'][active]['boxes']=[{'offsetX':base['offset'][0]*16,'offsetY':base['offset'][1]*16,'width':base['size'][0]*16,'height':base['size'][1]*16,'angle':base['angle']}]
      seed=Path(tempfile.gettempdir())/f'john-{name}.seed.json'; seed.write_text(json.dumps(config))
      out=ART_SOURCE/f'john-{name}.aseprite'
      run([ASEPRITE,'--batch','--script-param',f'source={src}','--script-param',f'output={out}','--script-param',f'seed={seed}','--script-param',f'clip={tag}','--script',str(TOOLS/'build_attack_sources.lua')])
    ase=ART_SOURCE/f'john-{name}.aseprite'; sheet=Path(tempfile.gettempdir())/f'john-{name}-hitbox-export.png'; isolated=Path(tempfile.gettempdir())/f'john-{name}-hitbox-only.aseprite'
    run([ASEPRITE,'--batch','--script-param',f'input={ase}','--script-param',f'output={isolated}','--script',str(TOOLS/'export_hitbox_layer.lua')])
    run([ASEPRITE,'--batch',str(isolated),'--sheet',str(sheet),'--sheet-type','horizontal','--sheet-width',str(count*96)])
    sw,sh,bpp,rows=png(sheet); ifail=sw != count*96 or sh != 128
    if ifail: raise ValueError(f'Unexpected layer export size: {sw}x{sh}')
    result=[]
    for f in range(count):
      mask=[[False]*96 for _ in range(sh)]
      for y in range(sh):
        row=rows[y]
        for x in range(96):
          px=row[(f*96+x)*bpp:(f*96+x+1)*bpp]
          mask[y][x]=px[-1]>0 if bpp in (2,4) else any(px)
      boxes=[]
      for comp in connected(mask,96,sh):
        cx,cy,bw,bh,angle=minimum_rect(comp)
        shape='capsule' if len(comp)/(bw*bh) < .92 else 'box'
        boxes.append(dict(pixelCenter={'x':cx,'y':cy},offsetPx={'x':cx-48,'y':96-cy},offsetUnits={'x':(cx-48)/16,'y':(96-cy)/16},sizePx={'x':bw,'y':bh},sizeUnits={'x':bw/16,'y':bh/16},angle=angle,shape=shape))
      result.append(boxes)
    active=[i for i,b in enumerate(result) if b]
    first=min(active) if active else -1; last=max(active) if active else -1
    doc={'clip':name,'tag':tag,'frameDurationMs':83,'pivotPx':{'x':48,'y':96},'pixelsPerUnit':16,'startupFrames':first,'recoveryFrames':count-last-1 if last>=0 else 0,'activeFrameStart':first,'activeFrameEnd':last,'activeFrameCount':len(active),'frames':[{'frame':i,'boxes':b} for i,b in enumerate(result)]}
    (OUT/f'{name}.hitbox.json').write_text(json.dumps(doc,indent=2)+'\n')
    return doc

def main():
    p=argparse.ArgumentParser(); p.add_argument('--build-sources',action='store_true'); p.add_argument('--name',choices=list(CLIPS)); a=p.parse_args()
    for name in ([a.name] if a.name else CLIPS):
      d=export(name,a.build_sources); print(f"{name}: {len(d['frames'])} frames, active {d['activeFrameStart']}..{d['activeFrameEnd']}")
if __name__=='__main__': main()
