---
title: Warrior idle karesi — ölçüm (v2)
created: 2026-12-04
modified: 2026-12-04
type: measurement
status: waiting
tags: [game305, aseprite, sanat, warrior]
---

# Warrior idle karesi: ölçüm v2 (onay kapısı, tek kare)

Bütün sayılar `olc.py` çıktısıdır (`olcum.json`). Yeniden koşmak için:
`~/.local/share/aseprite-mcp/.venv/bin/python olc.py` (Pillow + Aseprite CLI). v1 kayıtları: `warrior-v1.aseprite`, `warrior-idle-v1-1x.png`, `olcum-v1.md`.

| Ölçü | Değer |
|---|---|
| Tuval | **96×96** (v0.6) |
| Pivot | alt-orta, normalize (0.5, 0): piksel sınırı x=48, ayak satırı y=95 |
| Ayak satırı (ölçülen) | y=95 |
| Opak gövde boyu (kukuleta dahil, kalkan/silah hariç) | **48 px** (y 48-95), bant 46-50 |
| Genişlik, kalkanla (silah hariç) | **33 px** (x 32-64), bant 28-34 |
| Genişlik, silah dahil | 42 px (x 23-64) |
| Kafatası (kemik pikselleri) | **10×8 px** (x 40-49, y 53-60) |
| Kafa katmanı ile kalkan arası (aynı satırda en dar) | **1 px** boşluk |
| Gürz (flail) bbox | x 23-39, y 69-92; alt satır 92 < ayak satırı 95, tuval içinde |
| Gürzün pivottan en uzak yatay erişimi (idle) | 25 px |
| Kalkan bbox (dış çizgi dahil) | x 52-64, y 55-86 |
| Renk sayısı | **15** (≤ 24) |
| Alfa | yalnız {0, 255} |

## Kalkan merkez pikseli (değişti: kalkan 1 px sağa kaydı)

| Sistem | Değer |
|---|---|
| Tuval (sol-üst 0,0) | **(58, 70)** (v1: 57, 70) |
| Pivot'a göre, px (piksel merkezi; +x sağ, +y yukarı) | **(+10.5, +25.5)** |
| Pivot'a göre, birim (16 PPU) | **(+0.6562, +1.5938)** |

Merkez, `kalkan` katmanının opak sınır kutusunun (dış çizgi dahil) orta pikselidir. Haçın dikey kolu x=58-59, yatay kolu y=69-70 üzerindedir.

## Gövde boyu nasıl ayrıldı

Katmanlar (alttan üste): `gurz, arka_bacak, govde, arka_kol, on_bacak, on_kol, kafa, kalkan`. Gövde boyu, Aseprite CLI ile `kalkan` ve `gurz` katmanları dışarıda bırakılarak alınan bileşimin opak sınır kutusudur (kukuleta tepesindeki ve sabaton tabanındaki dış çizgi dahil). Kafatası ölçüsü `kafa` katmanında yalnız kemik/göz tonlarından alındı; kafa-kalkan boşluğu iki katmanın aynı satırdaki en yakın opak pikselleri arasındaki saydam piksel sayısıdır.

## Palet (15)

| Hex | Rol | Kaynak |
|---|---|---|
| `#1a0c20` | ortak dış çizgi (v0.6 kararı) | Kalkanlı Ağır sheet'inin baskın kenar tonu |
| `#f0e4c8` | kemik ışık | kendi |
| `#cdb995` | kemik orta | kendi |
| `#8f6a9b` | kemik gölge | tileset.png |
| `#6c4a77` | kemik derin gölge, göz çukuru, göğüs boşluğu | tileset.png |
| `#b4b6c4` | demir ışık (kalkan kenarı, flail topu) | kendi |
| `#6e7088` | demir orta (sabaton, zincir, top) | kendi |
| `#2d2c56` | demir gölge (sabaton, top) | tileset.png |
| `#8a5236` | ahşap ışık (kalkan, sap, kemer) | kendi |
| `#78342c` | ahşap orta | tileset.png |
| `#4f2743` | ahşap gölge, tahta arası | tileset.png |
| `#c4434a` | kukuleta ışık (yalnız sol-üst kenar, 9 px) | kendi (yeni) |
| `#b0303a` | kilise kırmızısı: kukuleta, bel bezi, haç | kendi |
| `#6e1c2a` | kırmızı gölge | kendi |
| `#df530f` | göz parıltısı (tek piksel) | tileset.png (mum alevi) |

## v1 → v2 değişiklikleri

1. **Miğfer çıktı**; yerine 3 tonlu (`#c4434a / #b0303a / #6e1c2a`) kırmızı kukuleta geldi: arkaya çekik uç, kafatasını çevreleyen koyu iç kenar, omuzlara dökülen yırtık pelerin uçları.
2. **Kafatası** 8 px görünür genişlikten 10×8 px'e çıktı. Göz çukuru 2×2 (3 koyu + 1 turuncu parıltı `#df530f`), burun 1×2 koyu. Kalkan 1 px sağa kaydırıldı; kafa ile kalkan dış çizgisi arasında en dar yerde 1 px boşluk var.
3. **Silah flail oldu**: 8 px kısa sap, 3 halka (açık/koyu dönüşümlü 1-2 px halkalar), 4 dikenli top (üst, alt, sol, sağ). Top y=92'de bitiyor, ayak satırının 3 px üstünde, tuval içinde.
4. **Gövde**: göğüs kafesi 7-8 px'ten 11 px'e genişledi (kaburga satırları 11/10/9 px), kemikler her yerde 3 px oldu (ışık/orta/gölge). Not: v1'de arka kol ve arka bacak 2 px'ti, bunlar 1 px kalınlaştı; ön bacak ve ön kolun alt kısmı v1'de zaten 3 px'ti, onlar aynı kaldı. Pelvis, kemer ve kırmızı yırtık bel bezi korundu; bel bezi bir satır uzadı.
5. **Ayaklar**: gri düz çizmeler yerine koyu demir sabaton (`#6e7088` + `#2d2c56`, kalkan demiriyle aynı rampa, yeni renk eklenmedi), ileri sivri burun.
6. Omuzdaki demir omuzluklar çıktı (kukuleta pelerini omzu örtüyor). Yeni renk yalnız `#c4434a` (14 → 15).

## Lint

`lint_sprite`: tek parça, kopuk 0, yalnız piksel 0, yetim 13. Hepsi bilinçli 1 px detay: göz parıltısı (47,56), diş arası (45,59) ve diş ucu (49,59), ön kol eklemi (47,67), zincir halkaları (x 28-29, y 78-84; halka dokusu açık/koyu dönüşümlü olduğu için her piksel yetim sayılıyor).
