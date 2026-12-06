# john-hurt olcum (olc.py ciktisi, elle duzenlenmez)

kaynak: `john-hurt-strip.png`, 3 kare, hucre 96x96; ham kareler: `hurt-ham/f<N>.png` (64x64, olcekleme yok, yalniz kaydirma: ham kare 96 tuvale x ofseti kalca ile, dikey ofset dy=32).

| kare | kaynak kare | opak boy | bbox (x0,y0,x1,y1; x1/y1 haric) | genislik | ayak (en alt satir y) | dikey ofset (dy) | kalca_x once / sonra | renk | palet disi | alfa | dis kontur (toplam/#0e071b/diger) | yetim | 2x2 | parca | silinen efekt px (palet disi/kopuk) | kilic eli pivota gore |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | f1 | 48 | (35, 48, 56, 96) | 21 | 95 | 32 | 49.67 / 47.67 | 16 | 0 | [0, 255] | 128/128/0 | 0 | 0 | 1 | 58 (58/0) | (-4.8, +21.7) 12px |
| 2 | f2 | 48 | (35, 48, 60, 96) | 25 | 95 | 32 | 46.25 / 48.25 | 15 | 0 | [0, 255] | 142/142/0 | 0 | 0 | 1 | 8 (8/0) | (-6.3, +21.0) 9px |
| 3 | f3 | 48 | (33, 48, 57, 96) | 24 | 95 | 32 | 47.50 / 48.50 | 15 | 0 | [0, 255] | 139/139/0 | 0 | 0 | 1 | 0 (0/0) | (-7.8, +20.7) 12px |

## Set toplami

- kare sayisi: 3
- set renk sayisi (birlesim): 16 (sinir 24)
- palet disi renk (set): 0
- opak boy: [48, 48, 48] (aralik 48-48)
- ayak (en alt satir) degerleri: [95, 95, 95]
- bbox genislikleri: [21, 25, 24]
- kalca_x sonra (kalca.py): [47.67, 48.25, 48.5]
- alfa degerleri (set): [0, 255]
- dis kontur pikseli toplam/#0e071b/diger: 409/409/0
- yetim piksel toplam: 0
- 2x2 #0e071b blogu toplam: 0
- govdeden kopuk parca (kare basina bilesen sayisi): [1, 1, 1]
- silinen efekt piksel toplam (ham karelerde): 66
- dikey kutle merkezi y (opak piksel ortalamasi): [73.1, 73.4, 73.5]; idle/taban referansi (ayak y=95): 72.9

## Hizalama (kalca.py, once -> sonra)

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

| kare | bel bandi (once; satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | kilic eli pivota gore (sonra) | tuvalden tasan px | kaydirilmis onceki kareden farkli px |
|---|---|---|---|---|---|---|---|
| 1 (f1) | y69-71 49-50 49-50 49-51 | 49.67 | -2 / -2 | 47.67 | (-4.8, +21.7) 12px | 0 | 128 |
| 2 (f2) | y70-71 45-47 45-48 | 46.25 | +2 / +2 | 48.25 | (-6.3, +21.0) 9px | 0 | 131 |
| 3 (f3) | y69-71 46-49 46-49 46-49 | 47.50 | +1 / +1 | 48.50 | (-7.8, +20.7) 12px | 0 | 137 |

## Set renk listesi (adet, tum kareler)

- `#0e071b` 665
- `#64513c` 380
- `#4e332f` 236
- `#2e2736` 102
- `#766043` 89
- `#e5a478` 76
- `#422929` 71
- `#1c1323` 60
- `#311e25` 51
- `#8c1f31` 42
- `#160b19` 28
- `#781d32` 14
- `#3a384d` 13
- `#ae734f` 11
- `#0e0811` 9
- `#d5875d` 7

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 blogu = dort pikseli de #0e071b olan 2x2 pencere; ayak = en alt opak satir; duvar_x = en sag opak sutun; kilic eli = ortak betik tanimi (yuz disindaki en buyuk ten bileseni; pivota gore (x-48, 95-y)).

## Duzeltmeler (build betigi ciktisi + el duzeltmeleri)

- Secilen kareler: f1, f2, f3 (f0 taban girdisi kullanilmadi; f4 elendi: f3 ile ayni toparlanma pozu). 12 fps, tag `hurt` 1-3.
- Efekt: f1'de 58 px (kirmizi #bb060a 49, beyaz #faf9f8 7, govdeye degen 2 blend px #fec995 ve #7d4c37: komsu cogunlugundan dolduruldu), f2'de 8 px (kirmizi #b10a0d 7, beyaz 1). Hepsi palet disi renk oldugu icin renge gore ayrildi; govdeden kopuk palet-ici parca kalmadi.
- Yuz: f1'de goz altinda 1 px kirmizi (#781d32, efekt izi) yetim olarak komsu ten tonuna cekildi; tek piksellik goz isaretleri yetim duzeltmesiyle kapandi.
- Kalca: kalca.py (ortak varsayilan, MIN_RUN=2) ile olculdu, yerel ayar yok. Secilen bant satirlarinin boya gore konumu taban karedeki kusak seridinin ust satiriyla ayni yukseklikte (taban: satir 21/48 = 0.44 H); yani bant sarkan uc ya da dugumun altindaki kuyruk degil, seridin belden cikan ust kismi. Bu yuzden hicbir karede interpolasyona dusulmedi (bant satirlari f1 y69-71 (0.44 H), f2 y70-71 (0.46 H), f3 y69-71 (0.44 H); f1 ve f2 bandi 2-3 px genis, kuyruk bantin altindan baslar).

Kare basina otomatik duzeltme (ham kare 96 tuvale tasindiktan sonra; sayilar build betiginden):

| kare | kaynak | dx | efekt px silinen | dis kontur #0e071b'ye cekilen (3 koyu ton) | yetim duzeltmesi (komsu en yakin renk, tekrarli gecis toplami) | 2x2 kirma |
|---|---|---|---|---|---|---|
| 1 | f1 | -2 | 58 | 101 | 27 | 4 |
| 2 | f2 | +2 | 8 | 97 | 37 | 2 |
| 3 | f3 | +1 | 0 | 96 | 46 | 4 |

Otomatik kurallar: `#0c020f` -> `#0e071b`; dis kontur pikselleri tek renk `#0e071b`; yetim piksel = 8 komsunun hicbiriyle ayni renkte olmayan piksel, rengi komsu renklerden kendisine en yakin olana cekilir; 2x2 #0e071b blogunun ic pikseli komsu koyu ic tonuna cekilir. Yetim sayilari ham kareden gelen tek piksellik detaylari (goz, ten ve golge noktalari) da kapsar: standardin pahasi (yetim 0).
