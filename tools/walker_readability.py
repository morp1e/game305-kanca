#!/usr/bin/env python3
"""Walker sheet'inde okunurluk ayarı (yeniden çizim yok): değer basamaklarını açar,
iç siyah lekeleri temizler, 1 px koyu dış çizgi ekler. Yalnız standart kütüphane.
Kullanım: python3 -I tools/walker_readability.py Assets/_Project/Art/Enemies/Walker/walker-sheet.png
İdempotent: dış çizgi rengi zaten varsa dosyaya dokunmaz."""
import struct, sys, zlib

OUTLINE = (10, 6, 9, 255)
REMAP = {
    # koyu gölgeler: iki en koyu ton birleşir (renk sayısı 20'de kalır, dış çizgi dahil)
    "0C0704": "1A1214", "121012": "1A1214", "120C09": "1E1517", "14120C": "221A19",
    "1B1411": "291E1F", "261C1A": "332628",
    # orta-koyu: bir basamak açılır
    "2F2823": "4A3B3A", "3D302E": "564444", "483937": "604D4B", "51423E": "6A5552",
    # orta: gövde ana tonu, belirgin açılır
    "5B4B48": "7C6662", "695754": "8A726D", "74635C": "957D76", "7D6964": "9C847D",
    "826D69": "A28A83", "887570": "A88F88",
    # ışık
    "B19F98": "D4C0B6", "D6CBA7": "F0E4C0",
    # göz parıltısı korunur (test ve tasarım rengi), koyu yeşil bir basamak açılır
    "B7C689": "B7C689", "687548": "8FA352",
}

def load(path):
    data = open(path, "rb").read()
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    i, idat = 8, b""
    while i < len(data):
        n, = struct.unpack(">I", data[i:i + 4]); kind = data[i + 4:i + 8]; body = data[i + 8:i + 8 + n]; i += 12 + n
        if kind == b"IHDR":
            w, h, depth, color = struct.unpack(">IIBB", body[:10])
            assert depth == 8 and color == 6, "RGBA 8 bit bekleniyor"
        elif kind == b"IDAT":
            idat += body
    raw = zlib.decompress(idat); stride = w * 4; rows = []; prev = bytearray(stride); o = 0
    for _ in range(h):
        f = raw[o]; line = bytearray(raw[o + 1:o + 1 + stride]); o += 1 + stride
        for x in range(stride):
            a = line[x - 4] if x >= 4 else 0; b = prev[x]; c = prev[x - 4] if x >= 4 else 0
            if f == 1: line[x] = (line[x] + a) & 255
            elif f == 2: line[x] = (line[x] + b) & 255
            elif f == 3: line[x] = (line[x] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c; pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        rows.append(line); prev = line
    return w, h, rows

def save(path, w, h, rows):
    raw = b"".join(b"\x00" + bytes(r) for r in rows)
    def chunk(kind, body):
        return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body) & 0xFFFFFFFF)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    open(path, "wb").write(png)

def main(path):
    w, h, rows = load(path)
    px = lambda x, y: tuple(rows[y][x * 4:x * 4 + 4])
    if any(px(x, y) == OUTLINE for y in range(h) for x in range(w)):
        print("zaten uygulanmış, dokunulmadı"); return
    remap = {tuple(int(k[i:i + 2], 16) for i in (0, 2, 4)): tuple(int(v[i:i + 2], 16) for i in (0, 2, 4)) for k, v in REMAP.items()}
    unknown = set()
    out = [bytearray(r) for r in rows]
    for y in range(h):
        for x in range(w):
            r, g, b, a = px(x, y)
            if a == 0: continue
            if (r, g, b) in remap: out[y][x * 4:x * 4 + 3] = bytes(remap[(r, g, b)])
            else: unknown.add((r, g, b))
    # iç leke temizliği: dört komşusu da opak ve daha açık olan tek koyu piksel, en koyu komşusunun tonunu alır
    lum = lambda c: c[0] * 0.3 + c[1] * 0.59 + c[2] * 0.11
    snapshot = [bytearray(r) for r in out]
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if snapshot[y][x * 4 + 3] == 0: continue
            here = tuple(snapshot[y][x * 4:x * 4 + 3])
            if lum(here) > 60: continue
            neigh = [tuple(snapshot[y + dy][(x + dx) * 4:(x + dx) * 4 + 4]) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
                     if (x + dx) // 48 == x // 48]
            if len(neigh) < 4 or any(n[3] == 0 for n in neigh): continue
            darkest = min(neigh, key=lambda n: lum(n))
            if lum(darkest) - lum(here) > 40: out[y][x * 4:x * 4 + 3] = bytes(darkest[:3])
    # dış çizgi: saydam ve 4-komşusu opak olan pikseller (kare sınırı aşılmaz, 48 px kareler)
    frame = 48
    # kare boyu (gövde yüksekliği) değişmesin: her karenin en üst opak satırının üstüne çizgi konmaz
    top = {}
    for y in range(h):
        for x in range(w):
            if rows[y][x * 4 + 3] != 0: top.setdefault(x // frame, y)
    for y in range(h):
        for x in range(w):
            if rows[y][x * 4 + 3] != 0: continue
            if y < top.get(x // frame, 0): continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and nx // frame == x // frame and rows[ny][nx * 4 + 3] != 0:
                    out[y][x * 4:x * 4 + 4] = bytes(OUTLINE); break
    save(path, w, h, out)
    print("uygulandı; tabloda olmayan renk:", len(unknown))

if __name__ == "__main__":
    main(sys.argv[1])
