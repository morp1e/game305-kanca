# attack_3 ölçümü

Kaynak sıra: f1, f2, f3, f4, f5, f6, f7, f8; çıktı sıra yeniden numaralandırıldı. Kalça/yatay ve dikey hizası önceki üretimden korunur.

| kare | kaynak | HIT | opak | bbox | ayak y | kalça x önce/sonra | renk | palet dışı | alfa | kontur toplam/#0e071b | yetim | 2x2 | bileşen | silinen kılıç px | kilic_aci_derece | sword_grip | hook_hand |
|---|---:|:---:|---:|---|---:|---|---:|---:|---|---:|---:|---:|---:|---:|---|---|---|
| f1 | f1 |  | 687 | (34, 46, 56, 94) | 93 | 40.17 / 48.17 | 15 | 0 | [0, 255] | 129/129 | 0 | 0 | 1 | 41 | -154.7° | (-9.2, +45.4) | (+0.2, +33.5) |
| f2 | f2 |  | 737 | (33, 44, 58, 94) | 93 | 39.17 / 48.17 | 16 | 0 | [0, 255] | 127/127 | 0 | 0 | 1 | 46 | -149.7° | (-10.4, +49.1) | (-0.8, +33.5) |
| f3 | f3 |  | 724 | (30, 43, 56, 94) | 93 | 39.33 / 48.33 | 16 | 0 | [0, 255] | 135/135 | 0 | 0 | 1 | 50 | -161.6° | (-8.6, +50.4) | yok |
| f4 | f4 |  | 742 | (34, 53, 73, 96) | 95 | 40.17* / 48.17 | 13 | 0 | [0, 255] | 175/175 | 0 | 0 | 1 | 53 | +54.5° | (+11.5, +34.5) | yok |
| f5 | f5 | HIT | 645 | (41, 56, 74, 96) | 95 | 41.00* / 48.00 | 13 | 0 | [0, 255] | 166/166 | 0 | 0 | 1 | 2 | +90.0° | (+21.0, +21.5) | (+23.3, +24.1) |
| f6 | f6 |  | 618 | (39, 54, 67, 96) | 95 | 41.83* / 47.83 | 10 | 0 | [0, 255] | 137/137 | 0 | 0 | 1 | 10 | +104.0° | yok | yok |
| f7 | f7 |  | 579 | (34, 48, 57, 95) | 94 | 42.67* / 47.67 | 14 | 0 | [0, 255] | 141/141 | 0 | 0 | 1 | 54 | -27.8° | (-3.8, +21.0) | yok |
| f8 | f8 |  | 536 | (35, 46, 54, 94) | 93 | 43.50 / 48.50 | 16 | 0 | [0, 255] | 128/128 | 0 | 0 | 1 | 61 | -10.8° | (-6.0, +23.1) | (+0.5, +34.0) |

HIT: f5 (83 ms).


Açı: ham karede belirlenen kılıç maskesi piksellerinin PCA ana ekseni; el ucundan bıçak ucuna, matematik y ekseni yukarı. Görünmeyen kılıçta komşu açılardan doğrusal (açı farkı en kısa yay) interpolasyon belirtilir. Soketler piksel merkezlerinin (x+0.5−48, 96−(y+0.5)) koordinatıdır.
