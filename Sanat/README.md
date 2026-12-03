# Sanat

Oyunun bütün karakter, düşman ve boss sanatının çalışma klasörü. Unity bu klasörü görmez; oyuna giren dosyalar `Assets/_Project/Art/` altındadır ve içerik hattı (`ContentPipeline`) onları üretir. Burada düzenle, hazır olunca oyuna bağlanır.

## Düzen

| Klasör | İçerik |
|---|---|
| `<Karakter>/eski/` | Oyunda şu an kullanılan sheet'lerin kopyası (dokunma, referans) |
| `<Karakter>/yeni/` | Aseprite çalışma dosyaları (`.aseprite`) ve dışa aktarılan şeritler |
| `Warrior/` | Brute'un yerine geçen özgün kalkanlı iskelet (v1, v2, v3; taban v2) |
| `Brute-eski/` | Kaldırılacak eski Brute sanatı |
| `_Referans/ekip-cizimleri/` | Ekibin ham çizimleri (John bible, düşmanlar) |
| `_Referans/kilise-palet/` | GothicVania kilise tileset'i (palet kaynağı) |

## Standart (v0.6, ayrıntı `docs/sanat-standartlari.md`)

- 16 PPU, Point; tuval 96×96 (boss 128×128); alt-orta pivot, ayak tabanı her karede aynı satır.
- Gövde boyu: John 40 px; insan boyutlu düşman 34-46; iri düşman 44-64; boss 64-120. Büyütme yok.
- 12 fps (idle 8): idle 4-6, walk/run 6-8, windup 6-8, saldırı toplam 6-10 (vuruş karesi işaretli), hurt 2-3, death 6-8.
- En çok 24 renk, dış çizgi `#1a0c20`, ışık üst-sol, alfa yalnız 0 ya da 255.
- Hareket döngüsünde bir karenin boyu idle'ı 2 px'den fazla geçmez.

## Oyuna bağlama

Bir set `yeni/` altında bitince (şerit PNG + tag'ler + olay karesi tablosu), lider oturum onu `Assets/_Project/Art/` altına alır, dilimler, testleri koşar.
