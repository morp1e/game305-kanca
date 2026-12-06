# john-wallslide olcum (olc.py ciktisi, elle duzenlenmez)

kaynak: `john-wallslide-strip.png`, 4 kare, hucre 96x96; ham kareler: `wallslide-ham/f<N>.png` (64x64, olcekleme yok, yalniz kaydirma: ham kare 96 tuvale x ofseti kalca ile, dikey ofset dy=35).

| kare | kaynak kare | opak boy | bbox (x0,y0,x1,y1; x1/y1 haric) | genislik | ayak (en alt satir y) | dikey ofset (dy) | kalca_x once / sonra | renk | palet disi | alfa | dis kontur (toplam/#0e071b/diger) | yetim | 2x2 | parca | silinen efekt px (palet disi/kopuk) | kilic eli pivota gore |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | f1 | 47 | (29, 45, 56, 92) | 27 | 91 | 35 | 55.50 / 48.50 | 13 | 0 | [0, 255] | 122/122/0 | 0 | 0 | 1 | 0 (0/0) | (+5.5, +36.5) 12px |
| 2 | f2 | 47 | (28, 46, 56, 93) | 28 | 92 | 35 | 55.33 / 48.33 | 12 | 0 | [0, 255] | 133/133/0 | 0 | 0 | 1 | 0 (0/0) | (+5.4, +36.5) 13px |
| 3 | f3 | 47 | (28, 46, 56, 93) | 28 | 92 | 35 | 55.25 / 48.25 | 14 | 0 | [0, 255] | 134/134/0 | 0 | 0 | 1 | 0 (0/0) | (+5.6, +36.2) 9px |
| 4 | f4 | 47 | (29, 47, 56, 94) | 27 | 93 | 35 | 55.33 / 48.33 | 12 | 0 | [0, 255] | 136/136/0 | 0 | 0 | 1 | 0 (0/0) | (+5.4, +35.5) 13px |

## Set toplami

- kare sayisi: 4
- set renk sayisi (birlesim): 15 (sinir 24)
- palet disi renk (set): 0
- opak boy: [47, 47, 47, 47] (aralik 47-47)
- ayak (en alt satir) degerleri: [91, 92, 92, 93]
- bbox genislikleri: [27, 28, 28, 27]
- kalca_x sonra (kalca.py): [48.5, 48.33, 48.25, 48.33]
- alfa degerleri (set): [0, 255]
- dis kontur pikseli toplam/#0e071b/diger: 525/525/0
- yetim piksel toplam: 0
- 2x2 #0e071b blogu toplam: 0
- govdeden kopuk parca (kare basina bilesen sayisi): [1, 1, 1, 1]
- silinen efekt piksel toplam (ham karelerde): 0
- dikey kutle merkezi y (opak piksel ortalamasi): [67.8, 68.0, 68.0, 68.4]; idle/taban referansi (ayak y=95): 72.9

## Duvar (duvar_x) ve havada olcum

- duvar karakterin sagindadir; duvar_x = figurun en sag opak sutunu (piksel indeksi), kare basina:

| kare | kaynak | duvar_x | en alt satir y |
|---|---|---|---|
| 1 | f1 | 55 | 91 |
| 2 | f2 | 55 | 92 |
| 3 | f3 | 55 | 92 |
| 4 | f4 | 55 | 93 |

- duvar_x degerleri [55, 55, 55, 55]; dongude SABIT
- en alt satir en fazla 93 (sinir 93); kutle merkezi ort. 68.0 (idle 72.9, fark -4.9)

## Hizalama (kalca.py, once -> sonra)

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

| kare | bel bandi (once; satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | kilic eli pivota gore (sonra) | tuvalden tasan px | kaydirilmis onceki kareden farkli px |
|---|---|---|---|---|---|---|---|
| 1 (f1) | y65-66 55-56 55-56 | 55.50 | -7 / -7 | 48.50 | (+5.5, +36.5) 12px | 0 | 98 |
| 2 (f2) | y65-67 55-56 55-56 54-56 | 55.33 | -7 / -7 | 48.33 | (+5.4, +36.5) 13px | 0 | 88 |
| 3 (f3) | y66-67 55-56 54-56 | 55.25 | -7 / -7 | 48.25 | (+5.6, +36.2) 9px | 0 | 89 |
| 4 (f4) | y66-68 55-56 55-56 54-56 | 55.33 | -7 / -7 | 48.33 | (+5.4, +35.5) 13px | 0 | 90 |

## Set renk listesi (adet, tum kareler)

- `#0e071b` 835
- `#64513c` 642
- `#4e332f` 246
- `#422929` 142
- `#311e25` 142
- `#2e2736` 141
- `#766043` 82
- `#e5a478` 65
- `#1c1323` 44
- `#ae734f` 32
- `#8c1f31` 23
- `#3a384d` 10
- `#160b19` 3
- `#d5875d` 2
- `#be735e` 2

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 blogu = dort pikseli de #0e071b olan 2x2 pencere; ayak = en alt opak satir; duvar_x = en sag opak sutun; kilic eli = ortak betik tanimi (yuz disindaki en buyuk ten bileseni; pivota gore (x-48, 95-y)).

## Duzeltmeler (build betigi ciktisi + el duzeltmeleri)

- Secilen kareler: f1, f2, f3, f4 (dongu; f0 taban girdisi kullanilmadi). 12 fps, tag `wall_slide` 1-4 forward.
- Efekt: yok (ham kareler temiz, palet disi 0).
- Dikey: dy=35 (ham kare 96 tuvale x ofseti kalca ile, y +35); en alt satir 91-93 (sinir 93). Kutle merkezi idle'dan yaklasik 5 px yukarda kaldi: en alt satir sinirina (<=93) dayandi, daha asagi indirmek siniri asar.
- duvar_x: kalca hizasi (dx -7, tum karelerde ayni) sonrasi en sag opak sutun 55, kare basina sabit (ham karede de 46 sabitti).
- Kalca: kalca.py (ortak varsayilan, MIN_RUN=2) ile olculdu, yerel ayar yok. Secilen bant satirlarinin boya gore konumu taban karedeki kusak seridinin ust satiriyla ayni yukseklikte (taban: satir 21/48 = 0.44 H); yani bant sarkan uc ya da dugumun altindaki kuyruk degil, seridin belden cikan ust kismi. Bu yuzden hicbir karede interpolasyona dusulmedi (4 karede de band y65-68, x54-56 kusak blogu (0.40-0.43 H); f1 de bant buldu, interpolasyon yok).

Kare basina otomatik duzeltme (ham kare 96 tuvale tasindiktan sonra; sayilar build betiginden):

| kare | kaynak | dx | efekt px silinen | dis kontur #0e071b'ye cekilen (3 koyu ton) | yetim duzeltmesi (komsu en yakin renk, tekrarli gecis toplami) | 2x2 kirma |
|---|---|---|---|---|---|---|
| 1 | f1 | -7 | 0 | 74 | 23 | 4 |
| 2 | f2 | -7 | 0 | 66 | 23 | 3 |
| 3 | f3 | -7 | 0 | 64 | 26 | 5 |
| 4 | f4 | -7 | 0 | 68 | 25 | 2 |

Otomatik kurallar: `#0c020f` -> `#0e071b`; dis kontur pikselleri tek renk `#0e071b`; yetim piksel = 8 komsunun hicbiriyle ayni renkte olmayan piksel, rengi komsu renklerden kendisine en yakin olana cekilir; 2x2 #0e071b blogunun ic pikseli komsu koyu ic tonuna cekilir. Yetim sayilari ham kareden gelen tek piksellik detaylari (goz, ten ve golge noktalari) da kapsar: standardin pahasi (yetim 0).
