---
title: Warrior idle karesi — ölçüm (v3)
created: 2026-12-04
modified: 2026-12-04
type: measurement
status: waiting
tags: [game305, aseprite, sanat, warrior]
---

# Warrior idle karesi: ölçüm v3 (onay kapısı, tek kare)

Bütün sayılar `olc.py` çıktısıdır (`olcum.json`). Koşum: `~/.local/share/aseprite-mcp/.venv/bin/python olc.py`. Önceki sürümler: `warrior-v1/v2.aseprite`, `warrior-idle-v1/v2-1x.png`, `olcum-v1/v2.md`.

| Ölçü | Değer |
|---|---|
| Tuval | **96×96** |
| Pivot | alt-orta (0.5, 0): piksel sınırı x=48, ayak satırı y=95 |
| Ayak satırı (ölçülen) | y=95 |
| Opak gövde boyu (kukuleta dahil, kalkan/silah hariç) | **49 px** (y 47-95), bant 46-50 |
| Genişlik, kalkanla (silah hariç) | **38 px** (x 27-64). **Bant (~28-34) 4 px aşıldı**; neden aşağıda |
| Genişlik, silah dahil | 41 px (x 24-64) |
| Kafatası (kemik pikselleri) | **10×10 px** (x 40-49, y 54-63) |
| Kafa ile kalkan arası (aynı satırda en dar) | **1 px** |
| Flail bbox | x 24-40, y 70-94 (dış çizgi dahil); alt satır 94 < ayak satırı 95, tuval içinde |
| Flail pivottan en uzak yatay erişim (idle) | 24 px |
| Kalkan bbox | x 52-64, y 55-86 (v2 ile aynı) |
| Renk sayısı | **15** (≤ 24) |
| Alfa | yalnız {0, 255} |
| Yetim piksel, bileşik | **1**: (47,56) `#df530f` göz parıltısı, bilinçli |
| Yetim piksel, zincir/flail katmanı | **0** |

## Kalkan merkez pikseli (v2'den değişmedi)

| Sistem | Değer |
|---|---|
| Tuval (sol-üst 0,0) | **(58, 70)** |
| Pivot'a göre px (piksel merkezi; +x sağ, +y yukarı) | **(+10.5, +25.5)** |
| Pivot'a göre birim (16 PPU) | **(+0.6562, +1.5938)** |

## Genişlik aşımı

Kalkanla genişlik 38 px. Fazlanın kaynağı kukuletanın arka ucu: sivri uç x=28-30'a uzanıyor (dış çizgi x=27). Ucun gövdenin arka çizgisinden 2 px taşması ve pelerin arkasının x=31'e oturması da genişliği en az 35-36 px'te tutuyor. Gövdenin kemik ve kol kısmı x 31-64 aralığında kalıyor. Bant oyunda collider genişliğini bağlamıyorsa (collider 21 px, değişmez) bu kabul edilebilir. Bağlıyorsa ucu kısaltmak ucun okunurluğunu düşürür. Karar liderin.

## Ölçüm yöntemi

- **Katmanlar** (alttan üste): `gurz, arka_bacak, govde, arka_kol, on_bacak, on_kol, kafa, kalkan`.
- **Gövde boyu:** Aseprite CLI ile `kalkan` ve `gurz` dışarıda bırakılarak bileşimin opak sınır kutusundan alındı.
- **Kafatası:** `kafa` katmanındaki kemik ve göz tonlarının sınır kutusu.
- **Kafa-kalkan boşluğu:** iki katmanın aynı satırdaki en yakın opak pikselleri arasındaki saydam piksel sayısı.
- **Yetim piksel:** `lint_sprite` ile aynı kural (8 komşudan hiçbiriyle aynı renkte değil), `olc.py` içinde yeniden uygulandı.

## Palet (15, v2 ile aynı)

`#1a0c20` dış çizgi · `#f0e4c8 #cdb995 #8f6a9b #6c4a77` kemik · `#b4b6c4 #6e7088 #2d2c56` demir · `#8a5236 #78342c #4f2743` ahşap · `#c4434a #b0303a #6e1c2a` kukuleta, bel bezi, haç · `#df530f` göz. Kaynaklar `olcum-v2.md` tablosunda; bu turda renk eklenmedi.

## v2 → v3 değişiklikleri

1. **Kukuleta yeniden çizildi.**
   - Kafatasının tepesini ve alnını örtüyor. Alın kenarı göz çukuruna gölge düşürüyor: alın satırı y=54 tümüyle `#8f6a9b`.
   - Arkada sivri bir uç var. Uç omuz hizasında (y≈57) geriye uzanıyor ve sırta yatıyor; aşağı sarkmıyor.
   - Yüzün arkasını koyu iç kenar (`#6e1c2a`) çerçeveliyor.
   - İki kumaş kıvrımı var. Biri tepeden uca giden 2-2-2 adımlı çizgi (y 51-56). Diğeri pelerin altında 1-1 çizgi (y 60-63).
2. **Zincir:** 2 px'lik dikey halkalar, açık `#b4b6c4` ve orta `#6e7088` dönüşümlü, 4 halka. Sap ucu 2 px koyu başlık. Zincirde ve flail katmanında yetim piksel 0 (lint ve `olc.py`).
3. **Kafatası:** yükseklik 8 → 10 px, genişlik 10 px. Göz çukuru 2×2: 3 koyu piksel ve 1 turuncu parıltı. Burun 1×2, dişler alt-üst iki satır.
4. **Duruş:** üst kaburgalar 1 px öne (sağa), pelvis, kemer ve bel bezi 1 px geriye (sola) alındı. Gövde ekseni v2'ye göre 2 px öne eğik. Kukuletanın arka ucu ve pelerin sırtta kambur kütlesi veriyor.
   - Kafa ileri gitmedi: kalkanla 1 px boşluk kuralı ve sabit kalkan kenarı buna izin vermiyor. Eğim gövdeden ve sırttan okunuyor.
   - Kafatası 2 px uzayınca bacaklar 20 → 18 satıra kısaldı. Gövde boyu 48 → 49 px.
5. **Değişmeyenler:** kalkan (konum ve merkez), sabatonlar, 96×96 tuval, ayak satırı y=95, palet.
