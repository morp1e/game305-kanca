# attack_1 ölçümü

Kaynak sıra: f1, f2, f3, f4, f5, f6, f7, f8; çıktı sıra yeniden numaralandırıldı. Kalça/yatay ve dikey hizası önceki üretimden korunur.

| kare | kaynak | HIT | opak | bbox | ayak y | kalça x önce/sonra | renk | palet dışı | alfa | kontur toplam/#0e071b | yetim | 2x2 | bileşen | silinen kılıç px | kilic_aci_derece | sword_grip | hook_hand |
|---|---:|:---:|---:|---|---:|---|---:|---:|---|---:|---:|---:|---:|---:|---|---|---|
| f1 | f1 |  | 600 | (35, 47, 55, 95) | 94 | 41.75 / 47.75 | 15 | 0 | [0, 255] | 122/122 | 0 | 0 | 1 | 43 | -150.3° | (-11.0, +44.5) | (-0.5, +33.0) |
| f2 | f2 |  | 607 | (31, 46, 57, 95) | 94 | 41.00 / 48.00 | 15 | 0 | [0, 255] | 125/125 | 0 | 0 | 1 | 63 | -148.0° | (-12.0, +48.5) | (-1.3, +33.1) |
| f3 | f3 |  | 621 | (32, 44, 57, 95) | 94 | 40.83 / 47.83 | 16 | 0 | [0, 255] | 129/129 | 0 | 0 | 1 | 41 | -153.4° | (-11.5, +48.5) | (-1.0, +33.0) |
| f4 | f4 | HIT | 684 | (34, 53, 70, 96) | 95 | 41.37* / 48.37 | 10 | 0 | [0, 255] | 157/157 | 0 | 0 | 1 | 0 | yok (interp +123.6°) | (+19.3, +30.1) | yok |
| f5 | f5 |  | 698 | (34, 58, 72, 96) | 95 | 41.90* / 47.90 | 11 | 0 | [0, 255] | 187/187 | 0 | 0 | 1 | 20 | +40.6° | (+18.9, +17.8) | yok |
| f6 | f6 |  | 694 | (34, 57, 69, 96) | 95 | 42.43* / 48.43 | 11 | 0 | [0, 255] | 181/181 | 0 | 0 | 1 | 23 | +53.1° | (+18.3, +18.4) | yok |
| f7 | f7 |  | 605 | (32, 50, 58, 96) | 95 | 42.97* / 47.97 | 13 | 0 | [0, 255] | 132/132 | 0 | 0 | 1 | 0 | yok (interp +53.1°) | (+2.2, +30.2) | (-2.5, +18.7) |
| f8 | f8 |  | 550 | (35, 47, 53, 95) | 94 | 43.50 / 48.50 | 13 | 0 | [0, 255] | 117/117 | 0 | 0 | 1 | 0 | yok (interp +53.1°) | (+0.5, +32.5) | (-6.2, +21.9) |

HIT: f4 (83 ms).


Açı: ham karede belirlenen kılıç maskesi piksellerinin PCA ana ekseni; el ucundan bıçak ucuna, matematik y ekseni yukarı. Görünmeyen kılıçta komşu açılardan doğrusal (açı farkı en kısa yay) interpolasyon belirtilir. Soketler piksel merkezlerinin (x+0.5−48, 96−(y+0.5)) koordinatıdır.
