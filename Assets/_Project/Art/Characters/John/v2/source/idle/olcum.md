# John idle olcum (olc.py ciktisi)

Betik: `olc.py` (`~/.local/share/aseprite-mcp/.venv/bin/python -I olc.py`), girdi `john-idle-strip.png`, kalca/el olcumu ortak `../kalca.py`. Tuval 96x96; ayak tabani y=95; pivot (48,95) piksel sinirinda.

## Kare basina

| # | etiket | kaynak (ham) | opak boy | bbox (x0,y0,x1,y1; x1,y1 dislayici) | en alt satir | dikey ofset (dy) | renk | palet disi | alfa | dis kontur | #0e071b | yetim | 2x2 | silinen px (ham-teslim) | bilesen |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 0 | idle | idle-ham f8 | 48 | (35, 48, 53, 96) | 95 | +0 | 16 | 0 | 0/255 | 117 | 117 | 0 | 0 | 0 | 1 |
| 1 | idle | idle-ham f2 | 48 | (35, 48, 53, 96) | 95 | +0 | 16 | 0 | 0/255 | 117 | 117 | 0 | 0 | 0 | 1 |
| 2 | idle | idle-ham f3 | 48 | (35, 48, 53, 96) | 95 | +0 | 16 | 0 | 0/255 | 116 | 116 | 0 | 0 | 0 | 1 |
| 3 | idle | idle-ham f4 | 48 | (36, 48, 53, 96) | 95 | +0 | 16 | 0 | 0/255 | 116 | 116 | 0 | 0 | 0 | 1 |
| 4 | idle | idle-ham f5 | 48 | (37, 48, 53, 96) | 95 | +0 | 16 | 0 | 0/255 | 115 | 115 | 0 | 0 | 0 | 1 |
| 5 | idle | idle-ham f7 | 48 | (36, 48, 53, 96) | 95 | +0 | 16 | 0 | 0/255 | 117 | 117 | 0 | 0 | 0 | 1 |

## Kalca sutunu (kalca.py tanimi, min kosu 2 px)

| # | etiket | bel bandi (once) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | not |
|---|---|---|---|---|---|---|
| 0 | idle | y69-71 51-52 51-52 51-51 | 51.33 | -3 / -3 | 48.33 | bant gorsel kontrol: bel |
| 1 | idle | y69-71 51-52 51-52 51-51 | 51.33 | -3 / -3 | 48.33 | bant gorsel kontrol: bel |
| 2 | idle | y69-71 51-52 51-52 51-51 | 51.33 | -3 / -3 | 48.33 | bant gorsel kontrol: bel |
| 3 | idle | y69-71 51-52 51-52 51-51 | 51.33 | -3 / -3 | 48.33 | bant gorsel kontrol: bel |
| 4 | idle | y69-71 51-52 51-52 51-51 | 51.33 | -3 / -3 | 48.33 | bant gorsel kontrol: bel |
| 5 | idle | y69-71 51-52 51-52 51-51 | 51.33 | -3 / -3 | 48.33 | bant gorsel kontrol: bel |

## Kilic eli merkezi (pivota gore: +x sag, +y yukari, piksel merkezleri; (x, y) alan px)

| # | etiket | kalca.py `el()` | yuz-yakini ten disarida (`el2`, bu klasorun olc.py'si) | ardisik kare adimi (el2, px) |
|---|---|---|---|---|
| 0 | idle | (-6.7, +21.0) 9px | (-6.7, +21.0) 9px |  |
| 1 | idle | (-6.7, +21.0) 9px | (-6.7, +21.0) 9px | 0.0 |
| 2 | idle | (-6.7, +21.0) 9px | (-6.7, +21.0) 9px | 0.0 |
| 3 | idle | (-6.7, +21.0) 9px | (-6.7, +21.0) 9px | 0.0 |
| 4 | idle | (-0.6, +39.0) 10px | (-6.7, +21.0) 9px | 0.0 |
| 5 | idle | (-6.7, +21.0) 9px | (-6.7, +21.0) 9px | 0.0 |

## Set toplami

- kare: 6; benzersiz renk: 16 (palet 18, set siniri 24); palet disi piksel: 0
- opak boy: 48-48; en alt satir: [95]
- dis kontur toplam 698, #0e071b 698 (oran 1.0000); yetim 0; 2x2 #0e071b blok 0; silinen efekt px 0
- kalca_x once: 51.33..51.33; sonra: 48.33..48.33

## Tanim

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

El olcumu: `el2` = `K.el` ile ayni tanim; tek fark yuz bilesenine yakin (bbox +2 px) ten parcalari el adayi saymaz (yuz iki parcaya bolundugunde `K.el` yuz parcasini el diye secebiliyor).
