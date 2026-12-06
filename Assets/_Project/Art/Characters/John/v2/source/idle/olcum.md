# john-idle olcum (olc.py ciktisi, elle duzenlenmez)

kaynak: `john-idle-strip.png` (hizali) ve `onceki/john-idle-strip.png` (hizalama oncesi), 6 kare, hucre 96x96, 125 ms/kare

## Pivot hizalamasi (tek pivot: kalca sutunu x=48, ayak y=95)

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

| kare | bel bandi (once; satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | kilic eli pivota gore (sonra) | tuvalden tasan px | kaydirilmis onceki kareden farkli px |
|---|---|---|---|---|---|---|---|
| 1 | y73-75 48-52 48-52 48-52 | 50.00 | -2 / -2 | 48.00 | (-4.6, +17.6) 13px | 0 | 0 |
| 2 | y73-75 48-52 48-52 48-52 | 50.00 | -2 / -2 | 48.00 | (-4.6, +17.6) 13px | 0 | 0 |
| 3 | y73-75 49-52 48-52 49-52 | 50.33 | -2 / -2 | 48.33 | (-4.6, +17.6) 13px | 0 | 0 |
| 4 | y73-75 49-52 48-52 49-52 | 50.33 | -2 / -2 | 48.33 | (-4.6, +17.6) 13px | 0 | 0 |
| 5 | y73-75 48-52 48-52 48-52 | 50.00 | -2 / -2 | 48.00 | (-4.6, +17.6) 13px | 0 | 0 |
| 6 | y73-75 48-52 48-52 48-52 | 50.00 | -2 / -2 | 48.00 | (-4.6, +17.6) 13px | 0 | 0 |

Eski pivot ile karsilastirma (hizalama oncesi): ayak alt-orta x (son opak satirin x araliginin ortasi) ve kalca_x farki.

| kare | eski ayak alt-orta x | eski kalca_x | kalca - ayak |
|---|---|---|---|
| 1 | 47.5 | 50.00 | +2.50 |
| 2 | 47.5 | 50.00 | +2.50 |
| 3 | 47.5 | 50.33 | +2.83 |
| 4 | 47.5 | 50.33 | +2.83 |
| 5 | 47.5 | 50.00 | +2.50 |
| 6 | 47.5 | 50.00 | +2.50 |

## Kare olcumleri (hizali serit)

| kare | bbox (x0,y0,x1,y1; x1/y1 haric) | opak boy | ayak y | ayak alt-orta x | renk | palet disi | alfa | dis kontur (toplam/#1a0c20/diger) | yetim | 2x2 blok |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | (35, 56, 54, 96) | 40 | 95 | 45.5 | 22 | 0 | [0, 255] | 97/97/0 | 0 | 0 |
| 2 | (35, 56, 53, 96) | 40 | 95 | 45.5 | 22 | 0 | [0, 255] | 97/97/0 | 0 | 0 |
| 3 | (34, 55, 53, 96) | 41 | 95 | 45.5 | 22 | 0 | [0, 255] | 101/101/0 | 0 | 0 |
| 4 | (33, 55, 53, 96) | 41 | 95 | 45.5 | 22 | 0 | [0, 255] | 102/102/0 | 0 | 0 |
| 5 | (33, 55, 54, 96) | 41 | 95 | 45.5 | 22 | 0 | [0, 255] | 101/101/0 | 0 | 0 |
| 6 | (34, 56, 54, 96) | 40 | 95 | 45.5 | 22 | 0 | [0, 255] | 99/99/0 | 0 | 0 |

## Set toplami

- kare sayisi: 6
- uygulanan dx: [-2, -2, -2, -2, -2, -2] (beklenenle uyusmayan kare: 0)
- kalca_x once: 50.00-50.33; sonra: 48.00-48.33
- tuvalden tasan piksel toplam: 0
- set renk sayisi (birlesim): 22 (sinir 24)
- palet disi renk (set): 0
- ayak satiri degerleri: [95]
- opak boy araligi: 40-41 (sinir 42)
- alfa degerleri (set): [0, 255]
- dis kontur pikseli toplam/#1a0c20/diger: 597/597/0
- yetim piksel toplam: 0
- 2x2 #1a0c20 blogu toplam: 0
- GIF kare sureleri (ms): [120, 130, 120, 130, 120, 130]

## Set renk listesi (adet, tum kareler)

- `#1a0c20` 652
- `#6a563e` 449
- `#422929` 276
- `#2a2230` 266
- `#54432f` 256
- `#857050` 157
- `#33221e` 155
- `#4a3228` 138
- `#3e3024` 110
- `#5c3c32` 89
- `#ae734f` 77
- `#5c1428` 76
- `#8c1f31` 76
- `#2e1d22` 51
- `#7a1c30` 51
- `#d5875d` 50
- `#e5a478` 38
- `#403a4c` 37
- `#403e54` 33
- `#2c2a3c` 33
- `#b0303a` 18
- `#d8c79a` 12

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 blogu = dort pikseli de #1a0c20 olan 2x2 pencere; tuvalden tasan = onceki karenin uygulanan dx ile 0..95 disina dusen opak pikseli; farkli px = onceki kare uygulanan dx ile kaydirildiginda hizali kareden farkli piksel (0 = saf kaydirma).
