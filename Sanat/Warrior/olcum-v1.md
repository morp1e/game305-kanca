---
title: Warrior idle karesi — ölçüm
created: 2026-12-04
modified: 2026-12-04
type: measurement
status: waiting
tags: [game305, aseprite, sanat, warrior]
---

# Warrior idle karesi: ölçüm (onay kapısı, tek kare)

Bütün sayılar `olc.py` çıktısıdır (`olcum.json`). Yeniden koşmak için:
`~/.local/share/aseprite-mcp/.venv/bin/python olc.py` (Pillow + Aseprite CLI).

| Ölçü | Değer |
|---|---|
| Tuval | **96×96** (v0.6 standardı: bütün klipler bu tuvalde) |
| Pivot | alt-orta, normalize (0.5, 0): piksel sınırı x=48, ayak satırı y=95 |
| Ayak satırı (ölçülen) | y=95 (son opak satır, her iki ayak) |
| Opak gövde boyu | **48 px** (y 48-95), bant 46-50 |
| Genişlik, kalkanla (gürz hariç) | **31 px** (gürzsüz bbox x 33-63), bant 28-34 |
| Genişlik, gürz dahil | 39 px (x 25-63) |
| Gürz bbox | x 25-42, y 68-86; pivot'tan en uzak yatay erişim 23 px (idle) |
| Kalkan bbox (dış çizgi dahil) | x 51-63, y 55-86 |
| Renk sayısı | **14** (≤ 24) |
| Alfa | yalnız {0, 255} |

## Kalkan merkez pikseli

| Sistem | Değer |
|---|---|
| Tuval (sol-üst 0,0) | **(57, 70)** |
| Pivot'a göre, px (piksel merkezi; +x sağ, +y yukarı) | **(+9.5, +25.5)** |
| Pivot'a göre, birim (16 PPU) | **(+0.5938, +1.5938)** |

Merkez, `kalkan` katmanının opak sınır kutusunun (dış çizgi dahil) orta pikselidir; kalkandaki haç kolları bu piksel üzerinde kesişir (yatay kol y=69-70).

## Gövde boyu nasıl ayrıldı

`.aseprite` katmanlıdır: `gurz, arka_bacak, govde, arka_kol, on_bacak, on_kol, kafa, kalkan` (alttan üste).
Gövde boyu, `olc.py` içinde Aseprite CLI ile `kalkan` ve `gurz` katmanları dışarıda bırakılarak alınan bileşimin opak sınır kutusundan ölçüldü (miğfer tepesindeki dış çizgi dahil, ayak tabanındaki dış çizgi dahil). Kalkan ve gürz yalnız kendi katmanlarından ölçüldü.

## Palet (14)

| Hex | Rol | Kaynak |
|---|---|---|
| `#1a0c20` | dış çizgi | Kalkanlı Ağır sheet'inin baskın kenar tonu (`Art/Bosses/ShieldedHeavy/ShieldedHeavySheet.png`, kenar piksellerinin %33'ü) |
| `#f0e4c8` | kemik ışık | kendi (açık sıcak beyaz) |
| `#cdb995` | kemik orta | kendi |
| `#8f6a9b` | kemik gölge | tileset.png |
| `#6c4a77` | kemik derin gölge / göğüs boşluğu | tileset.png |
| `#b4b6c4` | demir ışık | kendi |
| `#6e7088` | demir orta | kendi |
| `#2d2c56` | demir gölge | tileset.png |
| `#8a5236` | ahşap ışık (kalkan, sap) | kendi |
| `#78342c` | ahşap orta | tileset.png |
| `#4f2743` | ahşap gölge / tahta arası | tileset.png |
| `#b0303a` | vurgu: kilise kırmızısı (peştamal, kalkan haçı) | kendi |
| `#6e1c2a` | vurgu gölge | kendi |
| `#df530f` | göz közü (tek piksel) | tileset.png (mum alevi) |

Referans dış çizgi taraması (kenar piksellerinde en sık ton): Banshee `#06080e`, Kan Müridi `#150a10`, Kalkanlı Ağır `#1a0c20`. Üç sheet ortak tek hex taşımıyor; en büyük ve en tutarlı olan Kalkanlı Ağır'ınki seçildi.

## Tuval seçimi ve gerekçe

Görev 64×64'ü tercih ediyordu, gürz sığmazsa 96×64 ya da 96×96. Lider oturum v0.6'da 96×96'yı kesinleştirdi; çizim baştan 96×96'da yapıldı, ölçeklenmedi. Gerekçe de bunu destekliyor: omuz y≈62'de, kol + gürz yaklaşık 30 px. Windup'ta gürz geriye-yukarı kalkınca tepe y≈34'e kadar çıkar (64 px yükseklik yetmez), attack'ta ileri savuruşta pivot'tan ≈30 px yatay erişim gerekir (64 genişlikte yarı genişlik 32; dış çizgi ve kıvılcım payıyla sınırda).

## Lint

`lint_sprite`: tek parça, kopuk 0, yalnız piksel 0, yetim 2: (49,55) göz közü ve (46,58) diş arası, ikisi de bilinçli 1 px detay.
