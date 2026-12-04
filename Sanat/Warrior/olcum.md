---
title: Warrior animasyon seti — ölçüm
created: 2026-12-04
modified: 2026-12-04
type: measurement
status: waiting
tags: [game305, aseprite, sanat, warrior, animasyon]
---

# Warrior animasyon seti: ölçüm (taban v2)

Taban: Özenç'in seçtiği **v2 anahtar pozu, olduğu gibi**. `idle` 1. kare v2 ile piksel piksel aynı (`idle1_v2_ile_esit: true`, `olc.py` `warrior-idle-v2-1x.png` ile karşılaştırır). v3 ve v3 üstüne başlanan taslak: `warrior-v3-keypose.aseprite`, `warrior-v3-anim-taslak.aseprite`. `olcum-v2.md`'ye dokunulmadı.

Koşum: `~/.local/share/aseprite-mcp/.venv/bin/python olc.py`. Kare üretici kaynakları: `anim-uretec/` (`rig.py`, `poses.py`).

## Özet

| Ölçü | Değer |
|---|---|
| Tuval / pivot | 96×96, alt-orta (0.5, 0), ayak satırı y=95 |
| Kare sayısı | 38 |
| Vuruş karesi | **15** (attack 2. kare) |
| Gürz ucu erişimi, vuruş karesi | **35 px** pivottan yatay (gürz katmanı sınır kutusu, dış çizgi dahil) |
| Döngü boy sınırı (idle, walk) | idle 48 px, sınır 50, ölçülen en büyük 48 → geçti |
| Ayak satırı her karede 95 | evet |
| Alfa yalnız 0/255 | evet |
| Set geneli renk | **15** (≤ 24) |

Set paleti: `#1a0c20` `#2d2c56` `#4f2743` `#6c4a77` `#6e1c2a` `#6e7088` `#78342c` `#8a5236` `#8f6a9b` `#b0303a` `#b4b6c4` `#c4434a` `#cdb995` `#df530f` `#f0e4c8`

## Tag'ler

| Tag | Kareler | Kare | ms/kare | Toplam ms | Not |
|---|---|---|---|---|---|
| idle | 1-6 | 6 | 125 | 750 | 8 fps seçildi (125 ms, brief'in izin verdiği seçenek): 6 karelik nefes 0,75 sn sürer, 12 fps'te 0,5 sn olurdu ve ağır bir düşman için aceleci kalırdı (seçim gerekçesi, test edilmedi) |
| windup | 7-13 | 7 | 83 | 581 | 12 fps, 0,58 sn telegraph (0,5-0,7 bandı) |
| attack | 14-16 | 3 | 83 | 249 | smear + vuruş + takip |
| recover | 17-21 | 5 | 83 | 415 | son kare v2 duruşuna döner |
| walk | 22-27 | 6 | 83 | 498 | 12 fps, ağır adım, kalkan önde |
| hurt | 28-30 | 3 | 83 | 249 | 12 fps |
| death | 31-38 | 8 | 83/500 | 1081 | son kare 500 ms tutulur; 34 ara kare (kalkan ve kafatası düşüşün yarısında) |

## Kare tablosu

Gövde boyu ve sınır kutusu `kalkan` ve `gurz` katmanları hariç (v2 ölçüsüyle aynı yöntem). Kalkan merkezi `kalkan` katmanının opak sınır kutusunun orta pikseli; pivota göre px piksel merkezidir (+x sağ, +y yukarı), birim = px/16.

| # | Tag | Tag içi | ms | Gövde boyu | Gövde bbox (x0,y0,x1,y1) | Ayak | Kalkan merkezi tuval | Pivota göre px | Birim | Olay | Gürz erişimi | Gürz yetim |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | idle | 1 | 125 | 48 | 32,48,59,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) |  |  | 9 |
| 2 | idle | 2 | 125 | 48 | 32,48,59,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) |  |  | 9 |
| 3 | idle | 3 | 125 | 48 | 32,48,59,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 9 |
| 4 | idle | 4 | 125 | 47 | 32,49,59,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 9 |
| 5 | idle | 5 | 125 | 47 | 32,49,59,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 9 |
| 6 | idle | 6 | 125 | 47 | 32,49,59,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) |  |  | 9 |
| 7 | windup | 1 | 83 | 47 | 30,49,59,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) | windup baslangici |  | 0 |
| 8 | windup | 2 | 83 | 47 | 28,49,59,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) |  |  | 0 |
| 9 | windup | 3 | 83 | 46 | 28,50,59,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 0 |
| 10 | windup | 4 | 83 | 46 | 30,50,59,96 | 95 | (58,72) | (+10.5, +23.5) | (+0.6562, +1.4688) |  |  | 0 |
| 11 | windup | 5 | 83 | 44 | 32,52,59,96 | 95 | (58,73) | (+10.5, +22.5) | (+0.6562, +1.4062) |  |  | 0 |
| 12 | windup | 6 | 83 | 44 | 32,52,59,96 | 95 | (58,74) | (+10.5, +21.5) | (+0.6562, +1.3438) |  |  | 0 |
| 13 | windup | 7 | 83 | 44 | 31,52,59,96 | 95 | (58,74) | (+10.5, +21.5) | (+0.6562, +1.3438) |  |  | 0 |
| 14 | attack | 1 | 83 | 45 | 34,51,60,96 | 95 | (58,73) | (+10.5, +22.5) | (+0.6562, +1.4062) |  | 22 px | 0 |
| 15 | attack | 2 | 83 | 43 | 34,53,63,96 | 95 | (59,72) | (+11.5, +23.5) | (+0.7188, +1.4688) | VURUS KARESI | 35 px | 0 |
| 16 | attack | 3 | 83 | 43 | 34,53,62,96 | 95 | (59,72) | (+11.5, +23.5) | (+0.7188, +1.4688) |  | 33 px | 0 |
| 17 | recover | 1 | 83 | 44 | 34,52,62,96 | 95 | (59,72) | (+11.5, +23.5) | (+0.7188, +1.4688) |  |  | 0 |
| 18 | recover | 2 | 83 | 45 | 34,51,61,96 | 95 | (58,72) | (+10.5, +23.5) | (+0.6562, +1.4688) |  |  | 0 |
| 19 | recover | 3 | 83 | 46 | 33,50,60,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 0 |
| 20 | recover | 4 | 83 | 47 | 32,49,59,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 0 |
| 21 | recover | 5 | 83 | 48 | 32,48,59,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) | recover sonu |  | 9 |
| 22 | walk | 1 | 83 | 48 | 31,48,62,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) |  |  | 0 |
| 23 | walk | 2 | 83 | 47 | 32,49,60,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 0 |
| 24 | walk | 3 | 83 | 48 | 31,48,58,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) |  |  | 0 |
| 25 | walk | 4 | 83 | 48 | 31,48,57,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) |  |  | 0 |
| 26 | walk | 5 | 83 | 47 | 32,49,58,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 0 |
| 27 | walk | 6 | 83 | 48 | 33,48,60,96 | 95 | (58,70) | (+10.5, +25.5) | (+0.6562, +1.5938) |  |  | 0 |
| 28 | hurt | 1 | 83 | 49 | 28,47,59,96 | 95 | (57,70) | (+9.5, +25.5) | (+0.5938, +1.5938) |  |  | 0 |
| 29 | hurt | 2 | 83 | 47 | 29,49,59,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 0 |
| 30 | hurt | 3 | 83 | 47 | 31,49,59,96 | 95 | (58,71) | (+10.5, +24.5) | (+0.6562, +1.5312) |  |  | 0 |
| 31 | death | 1 | 83 | 51 | 28,45,59,96 | 95 | (59,71) | (+11.5, +24.5) | (+0.7188, +1.5312) |  |  | 0 |
| 32 | death | 2 | 83 | 42 | 31,54,59,96 | 95 | (60,74) | (+12.5, +21.5) | (+0.7812, +1.3438) |  |  | 0 |
| 33 | death | 3 | 83 | 34 | 30,62,61,96 | 95 | (63,78) | (+15.5, +17.5) | (+0.9688, +1.0938) |  |  | 0 |
| 34 | death | 4 | 83 | 32 | 29,64,59,96 | 95 | (69,84) eğik | (+21.5, +11.5) | (+1.3438, +0.7188) | ara kare |  | 0 |
| 35 | death | 5 | 83 | 34 | 28,62,65,96 | 95 | (71,91) yatık | (+23.5, +4.5) | (+1.4688, +0.2812) |  |  | 0 |
| 36 | death | 6 | 83 | 24 | 26,72,69,96 | 95 | (71,91) yatık | (+23.5, +4.5) | (+1.4688, +0.2812) |  |  | 0 |
| 37 | death | 7 | 83 | 13 | 29,83,70,96 | 95 | (71,91) yatık | (+23.5, +4.5) | (+1.4688, +0.2812) |  |  | 0 |
| 38 | death | 8 | 500 | 13 | 29,83,70,96 | 95 | (71,91) yatık | (+23.5, +4.5) | (+1.4688, +0.2812) |  |  | 0 |

## Notlar

- **Zincir:** savuruş karelerinde (windup, attack, recover 1-4, walk, hurt, death) zincir 2 px'lik açık/orta halkalarla eğri bir yay üzerinde yeniden çizildi; bu karelerde gürz katmanında yetim piksel **0**. idle 1-6 ve recover 5 v2'nin kendi zincirini kullanır (v2 çizim dili korunur, brief gereği); oradaki 9 yetim v2'nin tek piksellik halkalarıdır. idle'da zincir ve top 1 px sallanır.
- **Bileşik yetim pikseller** kare başına 6-17; v2 anahtar pozunda da 13'tü. Katmanların (kol-gövde, kukuleta-gövde) üst üste geldiği sınırlardan ve göz parıltısından gelir.
- **Yöntem:** baş, kukuleta, gövde, kalkan, sabaton ve gürz topu v2'nin kendi pikselleridir, pozlara göre yer değiştirir; bacaklar, kollar, sap ve zincir her anahtar pozda eklem noktalarından hedef çözünürlükte yeniden çizildi (ölçekleme yok, ana hareket ara-kare/tween ile değil). Dış çizgi her katmana `outline_cel` kuralıyla (4 komşu, #1a0c20) eklendi. Kareler Aseprite'a Lua ile toplu yazıldı; kontrol MCP araçlarıyla (view_sprite, audit_animation) ve `olc.py` ile yapıldı.
- **Dosyalar:** `warrior.aseprite` (7 tag), `warrior-sheet.png`, `warrior-<tag>.png`, `warrior-<tag>-4x.gif`, `warrior-sheet-8x-onizleme.png` (kareler 1, 13, 15, 28, 38: idle 1, windup sonu, vuruş, hurt 1, death sonu). `warrior-idle-karsilastirma-8x.png` v3 turundan kalmadır, bu turda güncellenmedi.

- **Death ara karesi (2026-12-04, lider düzeltmesi):** 33 ile eski 34 arasına kare 34 eklendi: iskelet çökerken kalkan yaklaşık 45° eğik (merkez (69,84)), kafatası düşüşün yarısında. Eski death 4-7 artık 35-38; 1-30 arası kareler piksel olarak değişmedi (`olc.py` öncesi/sonrası şerit karşılaştırması), vuruş karesi 15.
