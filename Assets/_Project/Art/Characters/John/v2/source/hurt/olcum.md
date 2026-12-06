# john-hurt olcum (olc.py ciktisi, elle duzenlenmez)

kaynak: `john-hurt-strip.png`, 3 kare, hucre 96x96; ham kareler: `hurt-ham/f<N>.png` (48x48, olcekleme yok, yalniz tasima).

| kare | kaynak kare | opak boy | bbox (x0,y0,x1,y1; x1/y1 haric) | ayak (en alt satir y) | ayak orta x | kalca_x | renk | palet disi | alfa | dis kontur (toplam/#1a0c20/diger) | yetim | 2x2 | parca | silinen efekt px (kan/kopuk) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | f1 | 41 | (34, 55, 53, 96) | 95 | 46.0 | 47.83 | 19 | 0 | [0, 255] | 100/100/0 | 0 | 0 | 1 | 26 (0/26) |
| 2 | f2 | 41 | (34, 55, 54, 96) | 95 | 46.0 | 48.50 | 19 | 0 | [0, 255] | 100/100/0 | 0 | 0 | 1 | 5 (0/5) |
| 3 | f3 | 40 | (36, 56, 56, 96) | 95 | 49.0 | 48.50 | 22 | 0 | [0, 255] | 102/102/0 | 0 | 0 | 1 | 0 (0/0) |

## Set toplami

- kare sayisi: 3
- set renk sayisi (birlesim): 22 (sinir 24)
- palet disi renk (set): 0
- ayak (en alt satir) degerleri: [95, 95, 95]
- kalca_x degerleri (kalca.py): [47.83, 48.5, 48.5]
- opak boy araligi: 40-41 (hurt siniri 42)
- alfa degerleri (set): [0, 255]
- dis kontur pikseli toplam/#1a0c20/diger: 302/302/0
- yetim piksel toplam: 0
- 2x2 #1a0c20 blogu toplam: 0
- govdeden kopuk parca (kare basina bilesen sayisi): [1, 1, 1]
- silinen efekt piksel toplam (ham karelerde): 31

## Set renk listesi (adet, tum kareler)

- `#1a0c20` 331
- `#6a563e` 237
- `#54432f` 173
- `#422929` 143
- `#2a2230` 119
- `#33221e` 86
- `#857050` 61
- `#d5875d` 48
- `#3e3024` 45
- `#5c3c32` 41
- `#7a1c30` 32
- `#403a4c` 30
- `#5c1428` 28
- `#e5a478` 26
- `#4a3228` 23
- `#2e1d22` 23
- `#8c1f31` 16
- `#ae734f` 12
- `#d8c79a` 6
- `#2c2a3c` 5
- `#403e54` 3
- `#b0303a` 3

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 blogu = dort pikseli de #1a0c20 olan 2x2 pencere; ayak = en alt opak satir, ayak orta x = o satirdaki opak piksellerin orta noktasi (bilgi); kalca_x = ortak betik `../kalca.py` (tanimi orada).

## Hizalama (kalca.py, once -> sonra)

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

| kare | bel bandi (once; satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | kilic eli pivota gore (sonra) | tuvalden tasan px | kaydirilmis onceki kareden farkli px |
|---|---|---|---|---|---|---|---|
| 1 (f1) | y76-78 48-50 49-51 50-51 | 49.83 | -2 / -2 | 47.83 | (-7.6, +17.6) 13px | 0 | 0 |
| 2 (f2) | y76-78 48-50 48-54 49-54 | 50.50 | -2 / -2 | 48.50 | (-7.6, +17.6) 13px | 0 | 0 |
| 3 (f3) | y73-75 47-49 48-50 47-50 | 48.50 | +0 / +0 | 48.50 | (-5.6, +17.6) 13px | 0 | 0 |
