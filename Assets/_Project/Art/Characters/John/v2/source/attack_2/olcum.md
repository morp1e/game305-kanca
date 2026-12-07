# attack_2 ölçümü

Kaynak sıra: f3, f4, f7, f8; çıktı sıra yeniden numaralandırıldı. Kalça/yatay ve dikey hizası önceki üretimden korunur.

| kare | kaynak | HIT | opak | bbox | ayak y | kalça x önce/sonra | renk | palet dışı | alfa | kontur toplam/#0e071b | yetim | 2x2 | bileşen | silinen kılıç px | kilic_aci_derece | sword_grip | hook_hand |
|---|---:|:---:|---:|---|---:|---|---:|---:|---|---:|---:|---:|---:|---:|---|---|---|
| f1 | f3 | HIT | 541 | (30, 47, 53, 95) | 94 | 47.50* / 48.50 | 13 | 0 | [0, 255] | 126/126 | 0 | 0 | 1 | 0 | yok (interp +9.5°) | (+3.2, +29.2) | yok |
| f2 | f4 |  | 617 | (33, 51, 59, 96) | 95 | 47.50 / 48.50 | 13 | 0 | [0, 255] | 131/131 | 0 | 0 | 1 | 11 | +9.5° | (+0.5, +29.0) | yok |
| f3 | f7 |  | 585 | (34, 49, 56, 96) | 95 | 44.75 / 47.75 | 15 | 0 | [0, 255] | 132/132 | 0 | 0 | 1 | 0 | yok (interp +9.5°) | (-0.8, +31.2) | (-6.1, +20.0) |
| f4 | f8 |  | 550 | (35, 47, 53, 95) | 94 | 43.50 / 48.50 | 15 | 0 | [0, 255] | 117/117 | 0 | 0 | 1 | 0 | yok (interp +9.5°) | (+0.5, +32.5) | (-6.3, +22.5) |

HIT: f1 (83 ms).

Kısaltma: idle şeridinin en benzer siluetiyle, ±10 px yatay ve ±3 px dikey hizalama sonrası değişim oranı eşiği <%15. Kaynak f1 %10.5 ve f2 %13.7 olduğu için çıkarıldı (f3 %18.5 kaldı); önden/3⁄4 dönen f5–f6 da çıkarıldı. Kaynak f3, f4, f7, f8 → çıktı f1–f4.

Açı: ham karede belirlenen kılıç maskesi piksellerinin PCA ana ekseni; el ucundan bıçak ucuna, matematik y ekseni yukarı. Görünmeyen kılıçta komşu açılardan doğrusal (açı farkı en kısa yay) interpolasyon belirtilir. Soketler piksel merkezlerinin (x+0.5−48, 96−(y+0.5)) koordinatıdır.
