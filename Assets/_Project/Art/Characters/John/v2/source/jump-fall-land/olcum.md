# john-jump-fall-land olcum (olc.py ciktisi, elle duzenlenmez)

kaynak: `john-jump-strip.png`, 7 kare, hucre 96x96, 10 fps (100 ms/kare)

Dikey hizalama kurali: yerdeki kareler (kaynak 1, 2, 7, 8) ayak tabanini (son opak satir) y=95'e oturtur: dy = 96 - ham bbox alt siniri (kaynak 2 icin 49, digerleri 48). Havadaki kareler (kaynak 3, 5, 6): dy = round(idle kutle merkezi - kare kutle merkezi); idle kutle merkezi 96 tuvalde 76.7. Ayak y<=93 siniri (y=95'in en az 2 px ustu) kaynak 5 ve 6'da devrede. Yatay hizalama (2026-12-06 lider karari, tek pivot): eski sabit +22 ofset yerine kare basina kalca sutunu x=48; ham kareden toplam yatay ofset = 22 + dx (tabloda `ham dx`). Dikey ofsetler aynen korundu.

## Pivot hizalamasi (tek pivot: kalca sutunu x=48, ayak y=95; havadaki kare dikey ofsetleri korunur)

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

| kare | bel bandi (once; satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | kilic eli pivota gore (sonra) | tuvalden tasan px | kaydirilmis onceki kareden farkli px |
|---|---|---|---|---|---|---|---|
| 1 jump | y81-83 48-50 48-53 49-54 | 50.33 | -2 / -2 | 48.33 | (+1.5, +16.5) 14px | 0 | 0 |
| 2 jump | y75-77 48-50 48-50 49-50 | 49.17 | -1 / -1 | 48.17 | (+2.7, +22.5) 14px | 0 | 0 |
| 3 jump | y77-79 46-50 46-50 50-51 | 48.83 | -1 / -1 | 47.83 | (+1.0, +26.5) 2px | 0 | 0 |
| 4 fall | y74-76 45-50 46-50 49-50 | 48.33 | +0 / +0 | 48.33 | (-1.1, +24.7) 15px | 0 | 0 |
| 5 fall | y71-73 46-51 48-51 51-54 | 50.17 | -2 / -2 | 48.17 | (-4.4, +28.6) 13px | 0 | 0 |
| 6 land | y81-83 47-50 46-51 50-54 | 49.67 | -2 / -2 | 47.67 | (+1.6, +16.4) 15px | 0 | 0 |
| 7 land | bant yok -> interp | 49.67 (interp) | -2 / -2 | 47.67 (interp) | (-1.2, +15.4) 13px | 0 | 0 |

## Kare olcumleri (hizali serit)

| kare | tag | kaynak | ham dx | dy | bbox (x0,y0,x1,y1; x1/y1 haric) | opak boy | ayak y | alt-orta x | kutle cy | renk | palet disi | alfa | dis kontur (toplam/#1a0c20/diger) | #1a0c20 toplam | yetim | 2x2 blok | duzeltilen piksel |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | jump | f1 | 20 | 48 | (30, 65, 58, 96) | 31 | 95 | 46.0 | 81.0 | 17 | 0 | [0, 255] | 97/97/0 | 115 | 0 | 0 | 22 |
| 2 | jump | f2 | 21 | 49 | (36, 59, 59, 96) | 37 | 95 | 44.5 | 76.0 | 17 | 0 | [0, 255] | 89/89/0 | 111 | 0 | 0 | 28 |
| 3 | jump | f3 | 21 | 58 | (35, 61, 58, 92) | 31 | 91 | 44.5 | 76.7 | 18 | 0 | [0, 255] | 76/76/0 | 107 | 0 | 0 | 25 |
| 4 | fall | f5 | 22 | 57 | (32, 57, 58, 94) | 37 | 93 | 47.0 | 73.7 | 22 | 0 | [0, 255] | 107/107/0 | 130 | 0 | 0 | 29 |
| 5 | fall | f6 | 20 | 49 | (29, 52, 56, 94) | 42 | 93 | 50.0 | 70.2 | 21 | 0 | [0, 255] | 119/119/0 | 144 | 0 | 0 | 32 |
| 6 | land | f7 | 20 | 48 | (31, 65, 58, 96) | 31 | 95 | 46.0 | 79.3 | 20 | 0 | [0, 255] | 98/98/0 | 118 | 0 | 0 | 28 |
| 7 | land | f8 | 20 | 48 | (32, 61, 56, 96) | 35 | 95 | 46.0 | 79.3 | 21 | 0 | [0, 255] | 94/94/0 | 115 | 0 | 0 | 20 |

## Set toplami

- kare sayisi: 7 (jump 3, fall 2, land 2)
- uygulanan dx: [-2, -1, -1, 0, -2, -2, -2] (beklenenle uyusmayan: 0)
- kalca_x once: 48.33-50.33; sonra: 47.67-48.33
- tuvalden tasan piksel toplam: 0
- set renk sayisi (birlesim): 22 (sinir 24)
- palet disi renk (set): 0
- ayak satiri degerleri: [95, 95, 91, 93, 93, 95, 95]
- opak boy araligi: 31-42 (sinir 42)
- alfa degerleri (set): [0, 255]
- dis kontur pikseli toplam/#1a0c20/diger: 680/680/0
- yetim piksel toplam: 0
- 2x2 #1a0c20 blogu toplam: 0
- ham kareye gore degistirilen piksel toplam: 184

## Set renk listesi (adet, tum kareler)

- `#1a0c20` 840
- `#6a563e` 472
- `#2a2230` 300
- `#422929` 286
- `#4a3228` 215
- `#54432f` 170
- `#33221e` 161
- `#3e3024` 142
- `#857050` 120
- `#ae734f` 113
- `#2e1d22` 108
- `#5c3c32` 99
- `#d5875d` 90
- `#8c1f31` 71
- `#e5a478` 65
- `#403e54` 36
- `#403a4c` 23
- `#7a1c30` 23
- `#2c2a3c` 21
- `#5c1428` 20
- `#b0303a` 11
- `#d8c79a` 6

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 blogu = dort pikseli de #1a0c20 olan 2x2 pencere; alt-orta x = son opak satirin x araliginin ortasi; kutle cy = opak piksellerin ortalama y'si; duzeltilen piksel = kaydirilmis ham kareden farkli piksel sayisi (yetim/kontur/2x2 duzeltmeleri).
