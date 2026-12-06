# John jump-fall-land olcum (olc.py ciktisi)

Betik: `olc.py` (`~/.local/share/aseprite-mcp/.venv/bin/python -I olc.py`), girdi `john-jump-fall-land-strip.png`, kalca/el olcumu ortak `../kalca.py`. Tuval 96x96; ayak tabani y=95; pivot (48,95) piksel sinirinda.

## Kare basina

| # | etiket | kaynak (ham) | opak boy | bbox (x0,y0,x1,y1; x1,y1 dislayici) | en alt satir | dikey ofset (dy) | renk | palet disi | alfa | dis kontur | #0e071b | yetim | 2x2 | silinen px (ham-teslim) | bilesen |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 0 | jump | jump-ham f1 | 37 | (31, 59, 59, 96) | 95 | +0 | 16 | 0 | 0/255 | 114 | 114 | 0 | 0 | 0 | 1 |
| 1 | jump | jump-ham f2 | 43 | (35, 51, 58, 94) | 93 | +11 | 16 | 0 | 0/255 | 110 | 110 | 0 | 0 | 0 | 1 |
| 2 | jump | jump-ham f3 | 36 | (31, 54, 58, 90) | 89 | +21 | 16 | 0 | 0/255 | 107 | 107 | 0 | 0 | 0 | 1 |
| 3 | fall | jump-ham f5 | 45 | (28, 49, 60, 94) | 93 | +14 | 16 | 0 | 0/255 | 143 | 143 | 0 | 0 | 0 | 1 |
| 4 | fall | jump-ham f6 | 48 | (26, 46, 58, 94) | 93 | +2 | 16 | 0 | 0/255 | 136 | 136 | 0 | 0 | 0 | 1 |
| 5 | land | jump-ham f7 | 36 | (24, 60, 55, 96) | 95 | +0 | 16 | 0 | 0/255 | 128 | 128 | 0 | 0 | 0 | 1 |
| 6 | land | jump-ham f8 | 38 | (21, 58, 53, 96) | 95 | +0 | 16 | 0 | 0/255 | 131 | 131 | 0 | 0 | 0 | 1 |

## Kalca sutunu (kalca.py tanimi, min kosu 2 px)

| # | etiket | bel bandi (once) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | not |
|---|---|---|---|---|---|---|
| 0 | jump | y79-79 52-53 | 52.50 | -4 / -4 | 48.50 | bant gorsel kontrol: bel |
| 1 | jump | bant yok | 52.00 (interp) | -4 / -4 | 48.00 (interp) | bant gorsel kontrolde REDDEDILDI (bant dikey sarkan kusak seridinin alt yarisinda (y75-77), bel dugumu degil); interpolasyonda kaldi |
| 2 | jump | y74-74 51-52 | 51.50 | -3 / -3 | 48.50 | bant gorsel kontrol: bel |
| 3 | fall | y70-71 48-52 50-52 | 50.50 | -2 / -2 | 48.50 | bant gorsel kontrol: bel |
| 4 | fall | y67-68 49-53 50-52 | 51.00 | -3 / -3 | 48.00 | bant gorsel kontrol: bel |
| 5 | land | y81-81 55-59 | 57.00 | -9 / -9 | 48.00 | bant gorsel kontrol: bel |
| 6 | land | bant yok | 57.00 (interp) | -9 / -9 | 48.00 (interp) | once: bant yok -> interpolasyon; sonra: interpolasyon + dx |

## Kilic eli merkezi (pivota gore: +x sag, +y yukari, piksel merkezleri; (x, y) alan px)

| # | etiket | kalca.py `el()` | yuz-yakini ten disarida (`el2`, bu klasorun olc.py'si) | ardisik kare adimi (el2, px) |
|---|---|---|---|---|
| 0 | jump | (-2.5, +19.7) 12px | (-2.5, +19.7) 12px |  |
| 1 | jump | (-3.5, +28.0) 8px | (-3.5, +28.0) 8px | 8.4 |
| 2 | jump | (-3.3, +25.1) 9px | (-3.3, +25.1) 9px | 2.9 |
| 3 | fall | (-4.2, +30.0) 10px | (-4.2, +30.0) 10px | 5.0 |
| 4 | fall | (-5.2, +33.0) 10px | (-5.2, +33.0) 10px | 3.2 |
| 5 | land | (-7.5, +18.7) 12px | (-7.5, +18.7) 12px | 14.5 |
| 6 | land | (-8.5, +20.7) 12px | (-8.5, +20.7) 12px | 2.2 |

## Set toplami

- kare: 7; benzersiz renk: 16 (palet 18, set siniri 24); palet disi piksel: 0
- opak boy: 36-48; en alt satir: [89, 93, 95]
- dis kontur toplam 869, #0e071b 869 (oran 1.0000); yetim 0; 2x2 #0e071b blok 0; silinen efekt px 0
- kalca_x once: 50.50..57.00; sonra: 48.00..48.50

## Tanim

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

El olcumu: `el2` = `K.el` ile ayni tanim; tek fark yuz bilesenine yakin (bbox +2 px) ten parcalari el adayi saymaz (yuz iki parcaya bolundugunde `K.el` yuz parcasini el diye secebiliyor).
