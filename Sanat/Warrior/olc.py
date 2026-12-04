#!/usr/bin/env python3
"""Warrior animasyon olcumu (taban: onayli v2 anahtar pozu). Deterministik; tekrar kosulabilir.

Kosu:  ~/.local/share/aseprite-mcp/.venv/bin/python olc.py
Gerekli: Pillow, Aseprite CLI (ASEPRITE_PATH ya da Steam varsayilani).
Uretir:
  warrior-sheet.png                 butun kareler, tag sirasiyla tek yatay serit (96x96)
  warrior-<tag>.png                 tag basina yatay serit
  warrior-sheet-8x-onizleme.png     anahtar kareler 8x, koyu mor fon
  warrior-idle-1x.png / -8x.png     idle 1. kare (v2 ile piksel esitligi dogrulanir)
  olcum.json                        kare tablosu + set geneli palet
Repoya yazmaz; ~/game305-kanca yalniz okunur.
"""
import json, os, subprocess, tempfile
from collections import Counter
from pathlib import Path
from PIL import Image, ImageChops

HERE = Path(__file__).resolve().parent
ASE = os.environ.get("ASEPRITE_PATH",
    str(Path.home() / "Library/Application Support/Steam/steamapps/common/Aseprite/Aseprite.app/Contents/MacOS/aseprite"))
SRC = HERE / "warrior.aseprite"
V2_PNG = HERE / "warrior-idle-v2-1x.png"
BG = (34, 24, 44, 255)  # kilise zemininin koyu moruna yakin onizleme fonu
FW = FH = 96
PIVOT_X = FW / 2
HIT_FRAME_OFFSET_IN_ATTACK = 2  # attack tag'inin 2. karesi vurus karesi


def hx(c): return "#%02x%02x%02x" % c[:3]


def sheet(args, out=None):
    """Aseprite CLI ile yatay serit al; out verilirse oraya yazar."""
    tmp = out or tempfile.mkstemp(suffix=".png")[1]
    subprocess.run([ASE, "-b", *args, str(SRC), "--sheet", str(tmp), "--sheet-type", "horizontal"],
                   check=True, capture_output=True)
    im = Image.open(tmp).convert("RGBA")
    if not out: os.remove(tmp)
    return im


def frames_of(im):
    return [im.crop((i * FW, 0, (i + 1) * FW, FH)) for i in range(im.width // FW)]


def bbox(im):
    return im.getchannel("A").point(lambda v: 255 if v else 0).getbbox()


def orphans(im):
    W, H = im.size; p = im.load(); out = []
    for y in range(H):
        for x in range(W):
            if not p[x, y][3]: continue
            if not any(0 <= x + dx < W and 0 <= y + dy < H and p[x + dx, y + dy][3] and p[x + dx, y + dy][:3] == p[x, y][:3]
                       for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy):
                out.append([x, y, hx(p[x, y])])
    return out


def meta():
    td = tempfile.mkdtemp()
    subprocess.run([ASE, "-b", str(SRC), "--list-tags", "--data", f"{td}/m.json", "--format", "json-array",
                    "--sheet", f"{td}/m.png"], check=True, capture_output=True)
    d = json.loads(Path(f"{td}/m.json").read_text())
    durs = [f["duration"] for f in d["frames"]]
    tags = [(t["name"], t["from"] + 1, t["to"] + 1) for t in d["meta"]["frameTags"]]
    return durs, tags


def main():
    durs, tags = meta()
    full = frames_of(sheet([], HERE / "warrior-sheet.png"))
    body = frames_of(sheet(["--ignore-layer", "kalkan", "--ignore-layer", "gurz"]))
    shield = frames_of(sheet(["--layer", "kalkan"]))
    mace = frames_of(sheet(["--layer", "gurz"]))
    for name, a, b in tags:
        sheet(["--tag", name], HERE / f"warrior-{name}.png")

    tag_of = {}
    for name, a, b in tags:
        for i in range(a, b + 1): tag_of[i] = (name, i - a + 1)
    attack = next(t for t in tags if t[0] == "attack")
    windup = next(t for t in tags if t[0] == "windup")
    recover = next(t for t in tags if t[0] == "recover")
    hit = attack[1] + HIT_FRAME_OFFSET_IN_ATTACK - 1
    events = {windup[1]: "windup baslangici", hit: "VURUS KARESI", recover[2]: "recover sonu"}

    rows = []
    for i, im in enumerate(full, start=1):
        fb = bbox(im); bb = bbox(body[i - 1]); sb = bbox(shield[i - 1]); mb = bbox(mace[i - 1])
        tag, k = tag_of[i]
        if sb:
            sx, sy = (sb[0] + sb[2] - 1) // 2, (sb[1] + sb[3] - 1) // 2
            ppx = [sx + 0.5 - PIVOT_X, FH - (sy + 0.5)]
            sc = {"tuval_px": [sx, sy], "pivot_gore_px": ppx, "pivot_gore_birim": [round(v / 16, 4) for v in ppx]}
            if tag == "death" and (sb[3] - sb[1]) < 8: sc["not"] = "kalkan yere yatik"
        else:
            sc = "yok"
        row = {
            "kare": i, "tag": tag, "tag_ici": k, "ms": durs[i - 1],
            "govde_boyu_px": bb[3] - bb[1], "govde_bbox": list(bb),
            "tum_boy_px": fb[3] - fb[1], "tum_bbox": list(fb),
            "ayak_satiri": bb[3] - 1, "tum_alt_satir": fb[3] - 1,
            "kalkan_merkez": sc, "olay": events.get(i, ""),
            "yetim_bilesik": orphans(im), "yetim_gurz_katmani": orphans(mace[i - 1]),
            "alfa": sorted(set(p[3] for p in im.getdata())),
        }
        if tag == "attack" and mb:
            row["gurz_erisim_px"] = max(abs(mb[0] - PIVOT_X), abs(mb[2] - PIVOT_X))
        rows.append(row)

    pal = Counter()
    for im in full:
        pal.update(p[:3] for p in im.getdata() if p[3] == 255)
    idle_h = rows[0]["govde_boyu_px"]
    loop = [r for r in rows if r["tag"] in ("idle", "walk")]
    res = {
        "tuval": [FW, FH], "pivot": {"normalize": [0.5, 0.0], "piksel_siniri_x": PIVOT_X, "ayak_satiri_y": FH - 1},
        "kare_sayisi": len(rows), "tags": [{"ad": n, "ilk": a, "son": b, "kare": b - a + 1,
                                           "sure_ms": sum(durs[a - 1:b])} for n, a, b in tags],
        "vurus_karesi": hit, "vurus_gurz_erisim_px": rows[hit - 1].get("gurz_erisim_px"),
        "idle_govde_boyu": idle_h, "dongu_siniri": idle_h + 2,
        "dongu_max_govde_boyu": max(r["govde_boyu_px"] for r in loop),
        "dongu_sinir_icinde": all(r["govde_boyu_px"] <= idle_h + 2 for r in loop),
        "ayak_satiri_hep_95": all(r["tum_alt_satir"] <= 95 and r["ayak_satiri"] == 95 for r in rows),
        "alfa_yalniz_0_255": all(set(r["alfa"]) <= {0, 255} for r in rows),
        "set_renk_sayisi": len(pal), "set_palet": sorted(hx(c) for c in pal),
        "idle1_v2_ile_esit": ImageChops.difference(full[0], Image.open(V2_PNG).convert("RGBA")).getbbox() is None,
        "kareler": rows,
    }

    # idle 1x/8x
    full[0].save(HERE / "warrior-idle-1x.png")
    bg = Image.new("RGBA", (FW, FH), BG); bg.alpha_composite(full[0])
    bg.resize((FW * 8, FH * 8), Image.NEAREST).save(HERE / "warrior-idle-8x.png")
    # anahtar kareler 8x
    keys = [1, windup[2], hit, next(t for t in tags if t[0] == "hurt")[1], len(rows)]
    pv = Image.new("RGBA", (FW * len(keys), FH), BG)
    for j, k in enumerate(keys): pv.alpha_composite(full[k - 1], (j * FW, 0))
    pv.resize((pv.width * 8, pv.height * 8), Image.NEAREST).save(HERE / "warrior-sheet-8x-onizleme.png")
    res["onizleme_kareleri"] = keys

    (HERE / "olcum.json").write_text(json.dumps(res, indent=1, ensure_ascii=False))
    short = {k: v for k, v in res.items() if k != "kareler"}
    print(json.dumps(short, indent=1, ensure_ascii=False))
    for r in rows:
        sc = r["kalkan_merkez"]
        print(r["kare"], r["tag"], r["tag_ici"], r["ms"], r["govde_boyu_px"], r["govde_bbox"], r["ayak_satiri"],
              sc if sc == "yok" else (sc["tuval_px"], sc["pivot_gore_px"]), r["olay"], r.get("gurz_erisim_px", ""),
              "yetim:", len(r["yetim_bilesik"]), "gurz_yetim:", len(r["yetim_gurz_katmani"]))


if __name__ == "__main__":
    main()
