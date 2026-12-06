# john-wall_slide olcum (olc.py ciktisi, elle duzenlenmez)

Kaynak: PixelLab ham kareleri f1-f4 (48x48, f0 kullanilmadi) -> 96x96 tuval, olcekleme yok. Ham kare tuvale yerlestirilir: dx kalca kuralindan (kalca_x -> 48, yarim deger yukari), dy en alt satiri y=93'e oturtur (standart siniri; havada klip). Koordinatlar hucre icidir; bbox x1/y1 haric. duvar_x = figurun duvara degen en sag opak sutunu (dis kontur dahil). 12 fps = 83 ms/kare, tag wall_slide.

| kare | kaynak | opak boy | bbox | en alt satir | dy | dx | kalca_x | duvar_x | kutle cy | renk | palet disi | alfa | dis kontur (toplam / #1a0c20) | yetim | 2x2 | duzeltilen piksel |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | f1 | 42 | (32, 52, 58, 94) | 93 | +49 | +20 | 48.5 | 57 | 72.5 | 19 | 0 | [0, 255] | 111 / 111 | 0 | 0 | 22 |
| 2 | f2 | 42 | (31, 52, 58, 94) | 93 | +49 | +20 | 48.5 | 57 | 72.5 | 19 | 0 | [0, 255] | 115 / 115 | 0 | 0 | 20 |
| 3 | f3 | 42 | (30, 52, 58, 94) | 93 | +48 | +20 | 48.5 | 57 | 72.4 | 19 | 0 | [0, 255] | 118 / 118 | 0 | 0 | 18 |
| 4 | f4 | 42 | (32, 52, 58, 94) | 93 | +48 | +20 | 48.5 | 57 | 72.4 | 19 | 0 | [0, 255] | 119 / 119 | 0 | 0 | 18 |

## Set toplami

- kare sayisi: 4 (tag wall_slide 1-4), 12 fps (Aseprite 83 ms/kare)
- set renk sayisi (birlesim): 19 (sinir 24), palet disi: 0
- en alt satir: [93, 93, 93, 93] (sinir <= 93)
- opak boy araligi: 42-42 (sinir 42)
- kalca_x: ['48.5', '48.5', '48.5', '48.5'] (hedef 48; yarim piksel: ham kalca bandi 2 sutunluk, dx=20 ile 48.5, dx=19 ile 47.5; kuraldaki yarim-yukari yuvarlama dx=20 verir)
- duvar_x: [57, 57, 57, 57], oynama 0 px
- kutle cy: ['72.5', '72.5', '72.4', '72.4'] (idle hedefi 76.7; y<=93 siniri nedeniyle altinda)
- alfa degerleri (set): [0, 255]
- dis kontur pikseli toplam/#1a0c20: 463/463
- yetim toplam: 0; 2x2 #1a0c20 blogu toplam: 0
- ham kareye gore (kaydirilmis) degistirilen piksel toplam: 78
- GIF kare sureleri (ms): [80, 80, 90, 80], ortalama 82.5 ms (GIF 10 ms cozunurluklu; .aseprite 83 ms)

## Dongu gecis farki (siluet XOR piksel / ayni yerde renk degisen piksel)

- 1 -> 2: 31 / 35
- 2 -> 3: 35 / 38
- 3 -> 4: 21 / 33
- 4 -> 1: 39 / 43 (dongu kapanisi)

## Set renk listesi (adet, tum kareler)

- `#1a0c20` 539
- `#6a563e` 394
- `#2a2230` 216
- `#54432f` 187
- `#422929` 184
- `#33221e` 175
- `#4a3228` 146
- `#857050` 104
- `#5c3c32` 60
- `#d5875d` 52
- `#e5a478` 52
- `#2e1d22` 40
- `#403a4c` 35
- `#8c1f31` 32
- `#ae734f` 28
- `#7a1c30` 20
- `#3e3024` 18
- `#403e54` 12
- `#d8c79a` 8

Tanimlar: dis kontur = saydam piksele ya da tuval kenarina 4-komsu opak piksel; yetim = rengi 8 komsusunun hicbiriyle eslesmeyen opak piksel; 2x2 = dort pikseli de #1a0c20 olan pencere; kutle cy = opak piksellerin ortalama y'si; kalca_x = ../kalca.py; duvar_x = en sag opak sutun.
