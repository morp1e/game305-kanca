# john-run olcum (olc.py ciktisi, elle duzenlenmez)

Kaynak: john-run.aseprite -> Aseprite seritleri (96x96 hucre). Koordinatlar hucre icidir; bbox x1/y1 haric. Hedef: ayak tabani y=95 (yere basan), opak boy <= 42, palet disi 0, dis kontur tamami #1a0c20, yetim 0, 2x2 kontur blogu 0, alfa yalniz 0/255.

## Pivot hizalamasi (tek pivot: kalca sutunu x=48, ayak y=95; havadaki kare y=92 korunur)

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

Tag `run_start` (kare no tag icinde; ham sprite karesi run_start 1-2, run 3-8):

| kare | bel bandi (once; satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | kilic eli pivota gore (sonra) | tuvalden tasan px | kaydirilmis onceki kareden farkli px |
|---|---|---|---|---|---|---|---|
| run_start 1 | y73-75 49-52 50-52 50-52 | 50.83 | -3 / -3 | 47.83 | (-2.5, +17.4) 11px | 0 | 0 |
| run_start 2 | y80-82 50-52 51-52 51-51 | 51.17 | -3 / -3 | 48.17 | (+3.8, +17.5) 11px | 0 | 0 |

Tag `run` (kare no tag icinde; ham sprite karesi run_start 1-2, run 3-8):

| kare | bel bandi (once; satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | kilic eli pivota gore (sonra) | tuvalden tasan px | kaydirilmis onceki kareden farkli px |
|---|---|---|---|---|---|---|---|
| run 1 | y75-77 50-52 49-52 51-52 | 51.00 | -3 / -3 | 48.00 | (+8.0, +22.5) 12px | 0 | 0 |
| run 2 | y73-75 51-53 50-53 49-53 | 51.50 | -3 / -3 | 48.50 | (+9.3, +27.3) 6px | 0 | 0 |
| run 3 | y74-76 50-53 49-53 48-53 | 51.00 | -3 / -3 | 48.00 | (+9.3, +26.3) 6px | 0 | 0 |
| run 4 | y76-78 50-53 49-53 52-54 | 51.83 | -4 / -4 | 47.83 | (+7.3, +23.1) 7px | 0 | 0 |
| run 5 | y77-79 50-52 51-52 52-53 | 51.67 | -4 / -4 | 47.67 | (+2.9, +20.4) 11px | 0 | 0 |
| run 6 | bant yok -> interp | 51.33 (interp) | -3 / -3 | 48.33 (interp) | (+5.0, +22.5) 12px | 0 | 22 |

Kilic eli sicramasi (run dongusu, hizali serit; Oklid px, merkezden merkeze):

| gecis | el once (x,y) | el sonra (x,y) | sicrama px |
|---|---|---|---|
| run 1 -> 2 | (56.0, 72.5) | (57.3, 67.7) | 5.01 |
| run 2 -> 3 | (57.3, 67.7) | (57.3, 68.7) | 1.00 |
| run 3 -> 4 | (57.3, 68.7) | (55.3, 71.9) | 3.79 |
| run 4 -> 5 | (55.3, 71.9) | (50.9, 74.6) | 5.18 |
| run 5 -> 6 | (50.9, 74.6) | (53.0, 72.5) | 2.99 |
| run 6 -> 1 | (53.0, 72.5) | (56.0, 72.5) | 3.00 |

## Kare olcumleri (hizali seritler)

| tag | kare | opak boy | bbox | bbox orta x | ayak satiri | renk | palet disi | alfa | dis kontur (toplam / #1a0c20) | yetim | 2x2 | kirmizi px | el soketi (merkez, alan, bbox) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| run_start | 1 | 40 | (34, 56, 53, 96) | 43.5 | 95 | 21 | 0 | [0, 255] | 94 / 94 | 0 | 0 | 32 | (45.5,77.6) 11px bbox(44,76,48,80) |
| run_start | 2 | 38 | (31, 58, 55, 96) | 43.0 | 95 | 18 | 0 | [0, 255] | 93 / 93 | 0 | 0 | 15 | (51.8,77.5) 11px bbox(50,76,54,80) |
| run | 1 | 39 | (30, 57, 59, 96) | 44.5 | 95 | 18 | 0 | [0, 255] | 126 / 126 | 0 | 0 | 18 | (56.0,72.5) 12px bbox(55,71,58,75) |
| run | 2 | 37 | (28, 56, 63, 93) | 45.5 | 92 | 19 | 0 | [0, 255] | 136 / 136 | 0 | 0 | 22 | (57.3,67.7) 6px bbox(56,67,59,70) |
| run | 3 | 39 | (27, 57, 62, 96) | 44.5 | 95 | 18 | 0 | [0, 255] | 140 / 140 | 0 | 0 | 23 | (57.3,68.7) 6px bbox(56,68,59,71) |
| run | 4 | 38 | (26, 58, 58, 96) | 42.0 | 95 | 17 | 0 | [0, 255] | 144 / 144 | 0 | 0 | 20 | (55.3,71.9) 7px bbox(54,71,57,74) |
| run | 5 | 38 | (26, 58, 56, 96) | 41.0 | 95 | 19 | 0 | [0, 255] | 122 / 122 | 0 | 0 | 17 | (50.9,74.6) 11px bbox(50,73,53,77) |
| run | 6 | 39 | (28, 57, 56, 96) | 42.0 | 95 | 20 | 0 | [0, 255] | 111 / 111 | 0 | 0 | 15 | (53.0,72.5) 12px bbox(52,71,55,75) |

## Set toplami

- run_start uygulanan dx: [-3, -3] (beklenenle uyusmayan: 0); kalca_x once 50.83-51.17, sonra 47.83-48.17; tuvalden tasan px: 0
- run uygulanan dx: [-3, -3, -3, -4, -4, -3] (beklenenle uyusmayan: 0); kalca_x once 51.00-51.83, sonra 47.67-48.50; tuvalden tasan px: 0
- set toplam renk: 22 (palet disi: 0)
- GIF kare sureleri (ms): [80, 80, 90, 80, 80, 90], ortalama 83.3 ms

## Dongu gecis farki (run; siluet XOR piksel / ayni yerde renk degisen piksel)

- run 1 -> 2: 302 / 280
- run 2 -> 3: 239 / 306
- run 3 -> 4: 273 / 260
- run 4 -> 5: 246 / 215
- run 5 -> 6: 179 / 258
- run 6 -> 1: 245 / 216 (dongu kapanisi)
- run 6 -> 2: 391 / 256 (alternatif: 2. kareden donmek)

## Set renk listesi (adet, tum kareler)

- `#1a0c20` 1079
- `#6a563e` 856
- `#2a2230` 410
- `#33221e` 383
- `#4a3228` 375
- `#422929` 329
- `#54432f` 263
- `#857050` 181
- `#5c3c32` 120
- `#2e1d22` 104
- `#ae734f` 81
- `#d5875d` 65
- `#e5a478` 65
- `#5c1428` 59
- `#8c1f31` 46
- `#3e3024` 45
- `#7a1c30` 41
- `#403a4c` 41
- `#b0303a` 16
- `#2c2a3c` 9
- `#d8c79a` 4
- `#403e54` 4

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 = dort pikseli de #1a0c20 olan pencere; el soketi = kalca.el: yuz bileseni disindaki en buyuk ten rengi (#e5a478/#d5875d/#ae734f) bileseninin agirlik merkezi (tuval koordinati); farkli px = onceki kare uygulanan dx ile kaydirildiginda hizali kareden farkli piksel (run 6 = ham f8 el yeniden cizimi); kirmizi px = kusak/atki kirmizilari.
