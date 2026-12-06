# john-death olcum (olc.py ciktisi, elle duzenlenmez)

kaynak: `john-death-strip.png`, 7 kare, hucre 96x96; ham kareler: `death-ham/f<N>.png` (48x48, olcekleme yok, yalniz tasima).

| kare | kaynak kare | opak boy | bbox (x0,y0,x1,y1; x1/y1 haric) | ayak (en alt satir y) | ayak orta x | kalca_x | renk | palet disi | alfa | dis kontur (toplam/#1a0c20/diger) | yetim | 2x2 | parca | silinen efekt px (kan/kopuk) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | f1 | 40 | (35, 56, 54, 96) | 95 | 45.5 | 48.00 | 22 | 0 | [0, 255] | 97/97/0 | 0 | 0 | 1 | 0 (0/0) |
| 2 | f2 | 39 | (27, 57, 57, 96) | 95 | 43.0 | 43.17 | 22 | 0 | [0, 255] | 138/138/0 | 0 | 0 | 1 | 126 (123/3) |
| 3 | f3 | 37 | (26, 59, 59, 96) | 95 | 46.5 | 45.17 | 20 | 0 | [0, 255] | 130/130/0 | 0 | 0 | 1 | 63 (62/1) |
| 4 | f4 | 32 | (26, 61, 61, 93) | 92 | 49.0 | 42.83 | 20 | 0 | [0, 255] | 132/132/0 | 0 | 0 | 1 | 0 (0/0) |
| 5 | f5 | 28 | (23, 67, 64, 95) | 94 | 37.5 | 41.17 | 19 | 0 | [0, 255] | 114/114/0 | 0 | 0 | 1 | 0 (0/0) |
| 6 | f6 | 17 | (22, 79, 63, 96) | 95 | 41.0 | 42.00 | 19 | 0 | [0, 255] | 106/106/0 | 0 | 0 | 1 | 0 (0/0) |
| 7 | f7 | 12 | (22, 84, 65, 96) | 95 | 44.5 | bant yok | 21 | 0 | [0, 255] | 97/97/0 | 0 | 0 | 1 | 0 (0/0) |

## Set toplami

- kare sayisi: 7
- set renk sayisi (birlesim): 22 (sinir 24)
- palet disi renk (set): 0
- ayak (en alt satir) degerleri: [95, 95, 95, 92, 94, 95, 95]
- kalca_x degerleri (kalca.py): [48.0, 43.17, 45.17, 42.83, 41.17, 42.0, None]
- opak boy araligi: 12-40 (death icin boy siniri yok; yatan kareler dusuktur)
- alfa degerleri (set): [0, 255]
- dis kontur pikseli toplam/#1a0c20/diger: 814/814/0
- yetim piksel toplam: 0
- 2x2 #1a0c20 blogu toplam: 0
- govdeden kopuk parca (kare basina bilesen sayisi): [1, 1, 1, 1, 1, 1, 1]
- silinen efekt piksel toplam (ham karelerde): 189

## Set renk listesi (adet, tum kareler)

- `#1a0c20` 928
- `#6a563e` 542
- `#422929` 321
- `#54432f` 320
- `#2a2230` 303
- `#4a3228` 253
- `#33221e` 236
- `#3e3024` 119
- `#857050` 109
- `#d5875d` 100
- `#ae734f` 94
- `#5c3c32` 80
- `#8c1f31` 75
- `#e5a478` 70
- `#5c1428` 64
- `#2e1d22` 50
- `#2c2a3c` 34
- `#403e54` 29
- `#7a1c30` 27
- `#b0303a` 27
- `#403a4c` 27
- `#d8c79a` 11

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 blogu = dort pikseli de #1a0c20 olan 2x2 pencere; ayak = en alt opak satir, ayak orta x = o satirdaki opak piksellerin orta noktasi (bilgi); kalca_x = ortak betik `../kalca.py` (tanimi orada).
