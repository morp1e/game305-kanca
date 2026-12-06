# john-attack_1 olcum (olc.py ciktisi, elle duzenlenmez)

Kaynak: john-attack_1.aseprite (tag `attack_1` kare 1-7, tag `hit` kare 4) -> Aseprite seridi john-attack_1-strip.png (96x96 hucre). Butun kareler el cizimi: taban-48/john-east-48.png'nin yan profilinden (bas, yaka, palto, bot pikselleri tabandan; kol, yumruk, bacak durusu ve palto savrulmasi elle). PixelLab, tween ya da kaydirma ile uretilen kare yok. Kilic ve kesik efekti cizilmedi; silinen efekt pikseli 0. 12 fps, her kare 83 ms.

## Kareler

| kare | faz | kaynak | poz |
|---|---|---|---|
| 1 | kurulma 1 | el cizimi | bas/yaka 1 px geri; duz kol geriye savrulur, kapali yumruk kalcanin arkasinda (y 71-74) |
| 2 | kurulma 2 | el cizimi | bas 2 px, omuz 1 px geri; dirsek arkada asagi, yumruk basin arkasinda omuz-bas hizasinda; agirlik arka ayakta |
| 3 | vurus 1 (savurma) | el cizimi | bas 1 px one; kol bas hizasinda one uzanir, yumruk yuzun onunde; on ayak 3 px yerden kalkik, one adimda |
| 4 **HIT** | vurus 2 (HIT) | el cizimi | bas 2 px, omuz 1 px one, govde 1 px coker; kol one-asagi capraz uzanir; on ayak onde basili, arka bacak geride |
| 5 | takip | el cizimi | HIT durusu korunur; kol 2 px daha asagi; paltonun arka etegi geriye savrulur (arka kenar 4 px daha geride) |
| 6 | toparlanma 1 | el cizimi | bas 1 px one; dirsek bukulur, yumruk gogus onunde (y 65-68); durus genis, palto toplanir |
| 7 | toparlanma 2 | el cizimi | govde dik (idle); kol asagi, kapali yumruk kalca yaninda; ayaklar yari kapanmis |

## Kare basina olcum

Koordinatlar hucre icidir; bbox x1/y1 haric. Kilic eli pivota gore (x-48, 95-y), +x sag, +y yukari, piksel merkezleriyle. Dikey ofset: hicbir kareye uygulanmadi (0); kare 4-5'teki 1 px cokme cizimin parcasi.

| kare | bbox | opak boy | ayak (son satir) | dikey ofset | bel bandi (satirlar, kosular) | kalca_x once | dx (beklenen / uygulanan) | kalca_x sonra | renk | palet disi | alfa | dis kontur toplam / #0e071b | yetim (komsusuz) | renk-yetimi | 2x2 #0e071b | kilic eli (pivota gore, alan) | vurus |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | (35, 48, 52, 96) | 48 | 95 | 0 | y69-71 48-49 48-49 48-48 | 48.33 | +0 / +0 | 48.33 | 17 | 0 | [0, 255] | 120 / 120 | 0 | 35 | 0 | (-10.5, +23.0) 12px |  |
| 2 | (35, 48, 52, 96) | 48 | 95 | 0 | y69-71 48-49 48-49 48-48 | 48.33 | +0 / +0 | 48.33 | 17 | 0 | [0, 255] | 121 / 121 | 0 | 34 | 0 | (-11.0, +37.5) 12px |  |
| 3 | (35, 48, 59, 96) | 48 | 95 | 0 | y69-71 48-49 48-49 48-48 | 48.33 | +0 / +0 | 48.33 | 17 | 0 | [0, 255] | 134 / 134 | 0 | 26 | 0 | (+8.0, +36.5) 12px |  |
| 4 | (33, 49, 61, 96) | 47 | 95 | 0 | y70-72 48-49 48-49 48-48 | 48.33 | +0 / +0 | 48.33 | 17 | 0 | [0, 255] | 148 / 148 | 0 | 28 | 0 | (+10.0, +24.5) 12px | HIT |
| 5 | (31, 49, 61, 96) | 47 | 95 | 0 | y70-72 48-49 48-49 48-48 | 48.33 | +0 / +0 | 48.33 | 17 | 0 | [0, 255] | 154 / 154 | 0 | 31 | 0 | (+10.0, +22.5) 12px |  |
| 6 | (33, 48, 57, 96) | 48 | 95 | 0 | y69-71 48-49 48-49 48-48 | 48.33 | +0 / +0 | 48.33 | 17 | 0 | [0, 255] | 143 / 143 | 0 | 30 | 0 | (+6.0, +28.5) 12px |  |
| 7 | (35, 48, 54, 96) | 48 | 95 | 0 | y69-71 48-49 48-49 48-48 | 48.33 | +0 / +0 | 48.33 | 17 | 0 | [0, 255] | 122 / 122 | 0 | 41 | 0 | (-5.5, +22.0) 12px |  |

## Kilic eli yolu (sword_grip; Oklid px, merkezden merkeze)

| gecis | el once (x,y) | el sonra (x,y) | sicrama px |
|---|---|---|---|
| taban -> 1 | (41.2, 74.3) | (37.5, 72.0) | 4.3 |
| 1 -> 2 | (37.5, 72.0) | (37.0, 57.5) | 14.5 |
| 2 -> 3 | (37.0, 57.5) | (56.0, 58.5) | 19.0 |
| 3 -> 4 | (56.0, 58.5) | (58.0, 70.5) | 12.2 |
| 4 -> 5 | (58.0, 70.5) | (58.0, 72.5) | 2.0 |
| 5 -> 6 | (58.0, 72.5) | (54.0, 66.5) | 7.2 |
| 6 -> 7 | (54.0, 66.5) | (42.5, 73.0) | 13.2 |
| 7 -> taban | (42.5, 73.0) | (41.2, 74.3) | 1.8 |

## Set toplami

- kare: 7, sure: 7 x 83 ms (GIF: [80, 90, 80, 80, 90, 80, 80] ms)
- opak boy min/max: 47/48 (siniri <= 50)
- ayak satiri: [95] (hepsi yere basan kare; kare 3'te on ayak havada, arka ayak y=95)
- kullanilan renk: 17 (#0e071b #0e0811 #160b19 #1c1323 #2e2736 #311e25 #3a384d #422929 #4e332f #64513c #766043 #781d32 #8c1f31 #ae734f #be735e #d5875d #e5a478); palet disi: 0
- alfa: [0, 255]
- dis kontur toplam/#0e071b: 942/942
- 2x2 #0e071b blogu: 0; yetim (8 komsusu bos piksel, idle olc.py tanimi): 0
- renk-yetimi (8 komsusunda ayni renk olmayan piksel; lint `orphan` tanimi): kare basina [35, 34, 26, 28, 31, 30, 41]. Karsilastirma: onayli taban kare ayni tanimla 66 (yuz, sac ve palto detayi).
- kalca (kalca.py, MIN_RUN=2): taban kare bu yerlesimde 48.33; butun karelerde [48.33] -> beklenen dx [0], uygulanan kaydirma yok (bel el ciziminde sabit tutuldu; idle ile ayni yerlesim).
- kilic eli sicramasi (taban -> 1 ... 7 -> taban): 4.3, 14.5, 19.0, 12.2, 2.0, 7.2, 13.2, 1.8; en buyuk 19.0 px
- vurus karesi: 4 (tag `hit`); kilic eli pivota gore (+10.0, +24.5)
