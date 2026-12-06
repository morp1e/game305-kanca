# john-death olcum (olc.py ciktisi, elle duzenlenmez)

kaynak: `john-death-strip.png`, 6 kare, hucre 96x96; ham kareler: `death-ham/f<N>.png` (64x64, olcekleme yok, yalniz kaydirma: ham kare 96 tuvale x ofseti kalca ile, dikey ofset dy=32).

| kare | kaynak kare | opak boy | bbox (x0,y0,x1,y1; x1/y1 haric) | genislik | ayak (en alt satir y) | dikey ofset (dy) | kalca_x once / sonra | renk | palet disi | alfa | dis kontur (toplam/#0e071b/diger) | yetim | 2x2 | parca | silinen efekt px (palet disi/kopuk) | kilic eli pivota gore |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | f3 | 46 | (28, 49, 56, 95) | 28 | 94 | 32 | 55.75 / 47.75 | 15 | 0 | [0, 255] | 121/121/0 | 0 | 0 | 1 | 44 (44/0) | (-11.2, +24.4) 14px |
| 2 | f4 | 42 | (27, 51, 57, 93) | 30 | 92 | 32 | 52.50 / 44.00 | 17 | 0 | [0, 255] | 132/132/0 | 0 | 0 | 1 | 0 (0/0) | (-11.1, +25.9) 12px |
| 3 | f5 | 35 | (23, 55, 62, 90) | 39 | 89 | 32 | 49.50 (interp) / 41.50 (interp) | 14 | 0 | [0, 255] | 128/128/0 | 0 | 0 | 1 | 0 (0/0) | (-11.6, +24.6) 11px |
| 4 | f6 | 23 | (19, 69, 61, 92) | 42 | 91 | 32 | 46.50 / 38.50 | 14 | 0 | [0, 255] | 119/119/0 | 0 | 0 | 1 | 0 (0/0) | (-13.1, +16.7) 17px |
| 5 | f7 | 14 | (16, 82, 60, 96) | 44 | 95 | 32 | 46.50 (interp) / 38.50 (interp) | 15 | 0 | [0, 255] | 112/112/0 | 0 | 0 | 1 | 0 (0/0) | (-24.3, +7.4) 17px |
| 6 | f8 | 12 | (16, 84, 60, 96) | 44 | 95 | 32 | 46.50 (interp) / 38.50 (interp) | 15 | 0 | [0, 255] | 101/101/0 | 0 | 0 | 1 | 0 (0/0) | (-7.5, +2.2) 13px |

## Set toplami

- kare sayisi: 6
- set renk sayisi (birlesim): 17 (sinir 24)
- palet disi renk (set): 0
- opak boy: [46, 42, 35, 23, 14, 12] (aralik 12-46)
- ayak (en alt satir) degerleri: [94, 92, 89, 91, 95, 95]
- bbox genislikleri: [28, 30, 39, 42, 44, 44]
- kalca_x sonra (kalca.py): [47.75, 44.0, None, 38.5, None, None]
- alfa degerleri (set): [0, 255]
- dis kontur pikseli toplam/#0e071b/diger: 713/713/0
- yetim piksel toplam: 0
- 2x2 #0e071b blogu toplam: 0
- govdeden kopuk parca (kare basina bilesen sayisi): [1, 1, 1, 1, 1, 1]
- silinen efekt piksel toplam (ham karelerde): 44
- dikey kutle merkezi y (opak piksel ortalamasi): [71.7, 71.9, 73.3, 81.7, 89.6, 90.4]; idle/taban referansi (ayak y=95): 72.9

## Olum testi (oyun)

- idle genisligi 18 px (taban bbox x 14..31) -> sinir 2.5x = 45 px; opak genislik kare basina:

| kare | kaynak | opak genislik | sinir | ayak/zemin satiri (en alt y) |
|---|---|---|---|---|
| 1 | f3 | 28 | GECER | 94 |
| 2 | f4 | 30 | GECER | 92 |
| 3 | f5 | 39 | GECER | 89 |
| 4 | f6 | 42 | GECER | 91 |
| 5 | f7 | 44 | GECER | 95 |
| 6 | f8 | 44 | GECER | 95 |

- son iki kare (yatan) zemin satiri: [95, 95] (hedef 95), genislikler [44, 44]; en genis kare 44 px

## Hizalama (kalca.py, once -> sonra)

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

Death kurali: ilk karenin ofseti tum karelere uygulanir (ceset hareketi); bu yuzden `UYUSMAZ` isareti beklenir. Ilk karenin dx'i kendi kalca_x'inden gelir.

| kare | bel bandi (once; satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | kilic eli pivota gore (sonra) | tuvalden tasan px | kaydirilmis onceki kareden farkli px |
|---|---|---|---|---|---|---|---|
| 1 (f3) | y72-73 52-57 57-57 | 55.75 | -8 / -8 | 47.75 | (-11.2, +24.4) 14px | 0 | 122 |
| 2 (f4) | y71-71 52-53 | 52.50 | -4 / -8 UYUSMAZ | 44.00 | (-11.1, +25.9) 12px | 0 | 142 |
| 3 (f5) | bant yok -> interp | 49.50 (interp) | -1 / -8 UYUSMAZ | 41.50 (interp) | (-11.6, +24.6) 11px | 0 | 150 |
| 4 (f6) | y82-82 46-47 | 46.50 | +2 / -8 UYUSMAZ | 38.50 | (-13.1, +16.7) 17px | 0 | 130 |
| 5 (f7) | bant yok -> interp | 46.50 (interp) | +2 / -8 UYUSMAZ | 38.50 (interp) | (-24.3, +7.4) 17px | 0 | 315 |
| 6 (f8) | bant yok -> interp | 46.50 (interp) | +2 / -8 UYUSMAZ | 38.50 (interp) | (-7.5, +2.2) 13px | 0 | 176 |

## Set renk listesi (adet, tum kareler)

- `#0e071b` 1077
- `#64513c` 756
- `#4e332f` 288
- `#e5a478` 178
- `#311e25` 168
- `#422929` 131
- `#160b19` 130
- `#766043` 101
- `#2e2736` 91
- `#0e0811` 89
- `#1c1323` 49
- `#ae734f` 37
- `#8c1f31` 37
- `#3a384d` 15
- `#781d32` 15
- `#d5875d` 8
- `#be735e` 5

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 blogu = dort pikseli de #0e071b olan 2x2 pencere; ayak = en alt opak satir; duvar_x = en sag opak sutun; kilic eli = ortak betik tanimi (yuz disindaki en buyuk ten bileseni; pivota gore (x-48, 95-y)).

## Duzeltmeler (build betigi ciktisi + el duzeltmeleri)

- Secilen kareler: f3, f4, f5, f6, f7, f8 (6 kare; son kare tutulur, dongu yok; tag `death` 1-6 forward, oyunda tek oynatim). f0 kullanilmadi.
- f1 ve f2 SECILMEDI: kan yuzu ve gogsu ortuyor, kan kenarinda 30+ blend piksel (#281922 #e39869 #8a583f #010006 #211017 vb.) govdenin kendi piksellerini degistirmis; yuz ve gogus geri kurulacak kaynak yok (f0 ile en iyi kaydirma eslesmesi f1 icin bas bolgesinde 58/106). Yeniden uretim ya da elle yeniden cizim gerekir; 6 kareyle kalindi (sinir 6-8).
- Efekt: yalniz f3 (secilen ilk kare): 44 px (kirmizi #d90101 41, #c50203 2, #928f77 1 blend; blend px komsu cogunlugundan dolduruldu). f4-f8 temiz.
- Genislik: f7 46 ve f8 47 px idi (sinir 45); komsusuyla birebir ayni olan sutunlar silindi (f7: 2, f8: 3 sutun, palto/govde ortasi, gorunur degisiklik yok) -> 44 px. Olcekleme degil, sutun silme.
- Yuz: yatan karelerde goz isareti yetim duzeltmesinde silindi; goz hizasinda #0e071b bant (golge) kaldi. Ek hair/golge boyamasi yapilmadi.
- El duzeltmeleri: f3'te sac ucunda 2x2 #0e071b blogu kirmak icin 1 px (43,51) silindi; f7'de kusak ucunda tamamen kontur olan 2 px genis 2 satirlik sivri uc (41-42, 81-82) silindi (dis kontur sabit renk oldugundan 2x2 blogu kirmanin tek yolu).
- Hizalama: ilk karenin ofseti (dx -8, kalca_x 55.75 -> 47.75) tum karelere uygulandi (death kurali; diger karelerin kendi kalca_x'i ceset hareketidir, tablodaki UYUSMAZ beklenen); dikey: ham kare 96 tuvale dy=32 ile, havadaki kareler ham y'de birakildi (ayak f3 94, f4 92, f5 89, f6 91; f7-f8 yerde 95).
- Kalca: kalca.py (ortak varsayilan, MIN_RUN=2) ile olculdu, yerel ayar yok. Secilen bant satirlarinin boya gore konumu taban karedeki kusak seridinin ust satiriyla ayni yukseklikte (taban: satir 21/48 = 0.44 H); yani bant sarkan uc ya da dugumun altindaki kuyruk degil, seridin belden cikan ust kismi. Bu yuzden hicbir karede interpolasyona dusulmedi (ilk karede band y72-73, x52-57 yatay kusak (6 px genis); dx yalniz bu kareden alindi).

Kare basina otomatik duzeltme (ham kare 96 tuvale tasindiktan sonra; sayilar build betiginden):

| kare | kaynak | dx | efekt px silinen | dis kontur #0e071b'ye cekilen (3 koyu ton) | yetim duzeltmesi (komsu en yakin renk, tekrarli gecis toplami) | 2x2 kirma |
|---|---|---|---|---|---|---|
| 1 | f3 | -8 | 44 | 88 | 38 | 1 |
| 2 | f4 | -8 | 0 | 100 | 42 | 3 |
| 3 | f5 | -8 | 0 | 100 | 53 | 3 |
| 4 | f6 | -8 | 0 | 85 | 51 | 4 |
| 5 | f7 | -8 | 0 | 86 | 43 | 4 |
| 6 | f8 | -8 | 0 | 84 | 30 | 2 |

Otomatik kurallar: `#0c020f` -> `#0e071b`; dis kontur pikselleri tek renk `#0e071b`; yetim piksel = 8 komsunun hicbiriyle ayni renkte olmayan piksel, rengi komsu renklerden kendisine en yakin olana cekilir; 2x2 #0e071b blogunun ic pikseli komsu koyu ic tonuna cekilir. Yetim sayilari ham kareden gelen tek piksellik detaylari (goz, ten ve golge noktalari) da kapsar: standardin pahasi (yetim 0).
