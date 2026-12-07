# John run olcum (olc.py ciktisi)

Betik: `olc.py` (`~/.local/share/aseprite-mcp/.venv/bin/python -I olc.py`), girdi `john-run-strip.png`, kalca/el olcumu ortak `../kalca.py`. Tuval 96x96; ayak tabani y=95; pivot (48,95) piksel sinirinda.

## Kare basina

| # | etiket | kaynak (ham) | opak boy | bbox (x0,y0,x1,y1; x1,y1 dislayici) | en alt satir | dikey ofset (dy) | renk | palet disi | alfa | dis kontur | #0e071b | yetim | 2x2 | silinen px (ham-teslim) | bilesen |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 0 | run_start | run-ham f1 | 47 | (32, 49, 60, 96) | 95 | +0 | 13 | 0 | 0/255 | 160 | 160 | 0 | 0 | 0 | 1 |
| 1 | run_start | run-ham f2 | 46 | (28, 50, 66, 96) | 95 | +0 | 16 | 0 | 0/255 | 170 | 170 | 0 | 0 | 0 | 1 |
| 2 | run_start | run-ham f3 | 45 | (27, 51, 62, 96) | 95 | +0 | 15 | 0 | 0/255 | 162 | 162 | 0 | 0 | 0 | 1 |
| 3 | run_start | run-ham f4 | 46 | (28, 50, 58, 96) | 95 | +0 | 15 | 0 | 0/255 | 154 | 154 | 0 | 0 | 0 | 1 |
| 4 | run | run-ham f5 | 47 | (28, 49, 59, 96) | 95 | +0 | 16 | 0 | 0/255 | 136 | 136 | 0 | 0 | 0 | 1 |
| 5 | run | run-ham f6 | 47 | (27, 49, 63, 96) | 95 | +0 | 17 | 0 | 0/255 | 183 | 183 | 0 | 0 | 0 | 1 |
| 6 | run | run-ham f7 | 46 | (26, 50, 67, 96) | 95 | +0 | 15 | 0 | 0/255 | 187 | 187 | 0 | 0 | 1 | 1 |
| 7 | run | run-ham f8 | 45 | (27, 51, 61, 96) | 95 | +0 | 15 | 0 | 0/255 | 170 | 170 | 0 | 0 | 0 | 1 |

## Kalca sutunu (kalca.py tanimi, min kosu 2 px)

| # | etiket | bel bandi (once) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | not |
|---|---|---|---|---|---|---|
| 0 | run_start | bant yok | 50.50 (interp) | -2 / -2 | 48.50 (interp) | once: bant yok -> interpolasyon; sonra: interpolasyon + dx |
| 1 | run_start | y72-72 50-51 | 50.50 | -2 / -2 | 48.50 | bant gorsel kontrol: bel |
| 2 | run_start | y73-73 50-51 | 50.50 | -2 / -2 | 48.50 | bant gorsel kontrol: bel |
| 3 | run_start | bant yok | 50.12 (interp) | -2 / -2 | 48.12 (interp) | bant gorsel kontrolde REDDEDILDI (bant sarkan kusak ucunda (y77-78, belin altinda dikey sarkan uc)); interpolasyonda kaldi |
| 4 | run | y70-71 49-51 48-51 | 49.75 | -2 / -2 | 47.75 | bant gorsel kontrol: bel |
| 5 | run | y70-71 48-51 47-51 | 49.25 | -1 / -1 | 48.25 | bant gorsel kontrol: bel |
| 6 | run | y71-72 47-51 46-51 | 48.75 | -1 / -1 | 47.75 | bant gorsel kontrol: bel |
| 7 | run | y72-73 48-51 47-51 | 49.25 | -1 / -1 | 48.25 | bant gorsel kontrol: bel |

## Kilic eli merkezi (pivota gore: +x sag, +y yukari, piksel merkezleri; (x, y) alan px)

| # | etiket | kalca.py `el()` | yuz-yakini ten disarida (`el2`, bu klasorun olc.py'si) | ardisik kare adimi (el2, px) |
|---|---|---|---|---|
| 0 | run_start | (+4.9, +23.3) 10px | (+4.9, +23.3) 10px |  |
| 1 | run_start | (+2.5, +37.1) 11px | (+8.5, +27.0) 6px | 5.2 |
| 2 | run_start | (+5.9, +24.4) 11px | (+5.9, +24.4) 11px | 3.7 |
| 3 | run_start | (+0.7, +22.6) 10px | (+0.7, +22.6) 10px | 5.5 |
| 4 | run | (-5.5, +23.4) 11px | (-5.5, +23.4) 11px | 6.2 |
| 5 | run | (-8.5, +24.0) 10px | (-8.5, +24.0) 10px | 3.1 |
| 6 | run | (-9.6, +24.0) 11px | (-9.6, +24.0) 11px | 1.1 |
| 7 | run | (-6.8, +22.0) 10px | (-6.8, +22.0) 10px | 3.5 |

## Set toplami

- kare: 8; benzersiz renk: 18 (palet 18, set siniri 24); palet disi piksel: 0
- opak boy: 45-47; en alt satir: [95]
- dis kontur toplam 1322, #0e071b 1322 (oran 1.0000); yetim 0; 2x2 #0e071b blok 0; silinen efekt px 1
- kalca_x once: 48.75..50.50; sonra: 47.75..48.50

## Tanim

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

El olcumu: `el2` = `K.el` ile ayni tanim; tek fark yuz bilesenine yakin (bbox +2 px) ten parcalari el adayi saymaz (yuz iki parcaya bolundugunde `K.el` yuz parcasini el diye secebiliyor).
