# Necrosword marka varlıkları

## Logo

Kelime işareti tam olarak `NECROSWORD` yazılır. Gotik kemik renkli harfler, koyu kırmızı zemin ve Nero'nun gözlü kabzasını taşıyan kılıç motifi kullanılır.

| Dosya | Boyut | Kullanım |
|---|---:|---|
| `necrosword-logo-title.png` | 256×75 | Title sahnesi ana logo |
| `necrosword-logo-small.png` | 96×28 | Dar alan veya küçük ekran |

İki logo PNG'si de şeffaf arka planlıdır. Alfa 0 veya 255'tir; kromadan kalan RGB değeri saydam piksellerden temizlenmiştir.

## Title anahtar görseli

Başlık çizimi 480×270 pikseldir. John arkadan, Nero sağ elinde, kilise nefinin ortasında ve karşı vitrayın önünde durur. Kıyafet ve kılıç tasarımı ekip çizimlerine; karakter piksel dili John sprite'ına; taş tonu GothicVania kilise karolarına dayanır.

| Katman | Dosya | İçerik |
|---|---|---|
| Arka | `title-background.png` | Tonozlar, kolonlar, vitray ve açık nef |
| Orta | `title-character.png` | John ve Nero, saydam zemin |
| Ön | `title-foreground.png` | Alt köşelerde koyu sıra ve taş silueti, saydam zemin |
| Birleşik | `title-composite.png` | Üç katmanın örnek birleşimi, logo içermez |

Paralaks için katmanları aynı 480×270 tuvale, aynı merkez ve ölçekle yerleştir. Arka katman en az, ön katman en fazla hareket edecek şekilde küçük yatay kaymalar kullan. Hareketsiz başlıkta `title-composite.png` yeterlidir. Logo ayrı bir `Image` olarak çizimin üstüne yerleşir.

## itch.io kapakları

| Dosya | Boyut | Not |
|---|---:|---|
| `itch-cover.png` | 630×500 | Ana kapak |
| `itch-cover-small.png` | 315×250 | Küçük kapak |

Kapaklarda logo görsele işlenmiştir. Başlık sahnesindeki ayrı logo ile tekrar üst üste bindirilmez.

## Unity ve UI bağlantısı

PNG'ler tek Sprite olarak içe aktarılır. `.meta` ayarları 16 PPU, Point filtre, mipmap kapalı ve sıkıştırmasızdır. 480×270 arka plan veya birleşik görsel oyun sanal çözünürlüğünü tam kaplar.

Title Canvas'ta `title-background`, `title-character` ve `title-foreground` görsellerini aynı tam ekran ankrajına sırayla koy: arka plan, karakter, ön plan. `NECROSWORD` logosunu bunların üstünde, menü seçeneklerinin üstünde kalacak ayrı Sprite olarak kullan. Küçük logo yalnız daha dar düzen gerektiğinde seçilir. itch.io PNG'leri mağaza kapağıdır; Title Canvas'a bağlanmaz.
