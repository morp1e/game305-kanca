# john-kanca olcum

Betik: `olc.py` (sayilar betikten). Kalca tanimi `../kalca.py`. Seritten 5 kare, 96x96, 12 fps (83 ms).
Kaynak kare: hepsi elle cizim; baslangic `../taban-48/john-east-48.png` (bas ve govde ustu korunur, kol/bacak/palto ucu yeniden cizildi).
El koordinati (STANDART-48): pivot (48,96) piksel siniri, piksel merkezi, +x sag, +y yukari. Parantez icinde kalca.py bicimi (x-48, 95-y).
Idle dikey kutle merkezi (taban kare, ayak y=95): y=72.93.

| # | tag | opak boy | bbox | en alt satir | kutle merkezi y (idle farki) | kalca_x (bant satirlari) | dx | hook_hand | sword_grip | renk | palet disi | alfa | dis kontur (#0e071b) | yetim | renk-yetim | 2x2 | parca |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | pull_hold | 46 | (34, 50, 63, 96) | 95 | 74.39 (+1.46) | 48.00 (y71-73) | +0 | (+12.5, +32.5) 9px [(+12.0, +32.0)] | (-8.5, +23.0) 6px [(-9.0, +22.5)] | 18 | 0 | 0/255 | 157 (157) | 0 | 26 | 0 | 1 |
| 2 | pull | 46 | (32, 50, 63, 96) | 95 | 74.57 (+1.64) | 48.00 (y71-73) | +0 | (+12.5, +32.5) 9px [(+12.0, +32.0)] | (-8.5, +23.0) 6px [(-9.0, +22.5)] | 18 | 0 | 0/255 | 156 (156) | 0 | 30 | 0 | 1 |
| 3 | pull | 46 | (31, 50, 63, 96) | 95 | 74.55 (+1.62) | 48.00 (y71-73) | +0 | (+12.5, +32.5) 9px [(+12.0, +32.0)] | (-8.5, +23.0) 6px [(-9.0, +22.5)] | 18 | 0 | 0/255 | 154 (154) | 0 | 29 | 0 | 1 |
| 4 | air | 43 | (33, 50, 59, 93) | 92 | 73.80 (+0.87) | 48.00 (y71-73) | +0 | (+8.5, +27.5) 9px [(+8.0, +27.0)] | (-8.5, +23.0) 6px [(-9.0, +22.5)] | 18 | 0 | 0/255 | 138 (138) | 0 | 31 | 0 | 1 |
| 5 | air | 44 | (32, 50, 59, 94) | 93 | 73.79 (+0.86) | 48.00 (y71-73) | +0 | (+8.5, +27.5) 9px [(+8.0, +27.0)] | (-8.5, +23.0) 6px [(-9.0, +22.5)] | 18 | 0 | 0/255 | 132 (132) | 0 | 31 | 0 | 1 |

Set toplami: 5 kare, renk (set) 18, palet disi 0, dis kontur 737 (#0e071b: 737), yetim 0, 2x2 #0e071b 0, silinen efekt pikseli 0 (efekt cizilmedi).

Tanimlar: yetim = 8 komsusunda opak piksel olmayan piksel; renk-yetim = 8 komsusunda ayni renk olmayan piksel (lint_sprite orphan; bilgi icin, tabandan gelen bas/yuz detayi dahil). parca = 8-komsu bagli opak bilesen sayisi.

Kalca sutunu (ortak betik `../kalca.py`): kirmizi kusak ailesi #5c1428 #7a1c30 #8c1f31 #b0303a. Arama penceresi govdenin orta yuksekligi (opak bbox ust siniri y0, boy H: y0+0.40H..y0+0.85H; yaka ici kirmizi pencerenin ustunde kalir). Bel bandinin ilk satiri = pencerede en uzun kesintisiz yatay kirmizi kosusu >= 3 px olan en ust satir; bant = o satir + alttaki 2 satir. Her satirda tek kosu alinir (ilk satirda en uzun, sonra ustteki kosuyla ortusen en uzun); kopuk sarkan uc ve yaka disarida kalir. kalca_x = 3 kosunun orta noktalarinin ortalamasi (piksel indeksi). dx = floor(48 - kalca_x + 0.5), kare basina. Bant yoksa (kosu < 3 px, palto ortuyor) kalca komsu olculen karelerden dogrusal interpolasyonla doldurulur ve tabloda `interp` diye isaretlenir. Kilic eli = yuz disindaki en buyuk ten bileseninin agirlik merkezi; pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle.

Notlar (elle yazildi, olcu degil):
- Bel bandi bilerek cizildi: taban karede ve PixelLab idle karelerinde kalca.py bant bulamiyor (kirmizi kosu < 3 px). Burada kusak bel hizasinda x45-51 (#8c1f31, 3 satir) acik cizildi; kalca_x=48 bu bantla olculur. Idle ile yatay hizanin tutarliligi idle tarafindaki interpolasyona baglidir, kontrol edilmedi.
- Bas ve govde ustu (tuval y50-63) bes karede ayni piksel; tabandan gelen renk-yetim pikselleri (yuz, yaka) korunmustur.
- Ip, kanca, kilic, efekt cizilmedi.
