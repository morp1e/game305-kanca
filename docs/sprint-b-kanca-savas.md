## B2

Nişan göstergesi, kanca atışının kullandığı aynı `CircleCast`, katman maskesi, trigger filtresi ve ilk geçerli collider seçimini paylaşır. Öndeki engel arkadaki hedefi geçersiz kılar. Kanca davranışı değişmeden kalır. Nişan çizgisi sarıdır; durumu çizgi deseni, renkli uç simgesi ve durum rengiyle birlikte bildirir. Simge dokuları 8×8 piksel, 16 PPU ve Point filtre ayarlıdır.

| Durum | Anlamı | Renk | Çizgi | Uç simgesi |
|---|---|---|---|---|
| Hookable | Taşa tutunur, oyuncu hedefe çekilir | Yeşil | Düz | Halka |
| NonHookable | Demir veya ahşaba çarpar, kanca seker | Turuncu | Kesik | Çarpı |
| Heavy | Ağır hedef oyuncuyu kendine çeker | Camgöbeği | Noktalı | İçe ok |
| Light | Hafif hedef oyuncuya çekilir | Sarı | Kesik | Dışa ok |
| Yok | Menzil içinde hedef bulunamadı | Beyaz | Noktalı | Boş halka |
| MenzilDışı | Nişan noktası azami menzilin ötesinde | Gri | Kesik | Kesik halka |

Durum renkleri tek başına kullanılmaz; desen ve pikselli simgeler renk körlüğü için ikinci ayırt etme yoludur. Saf seçim ve menzil mantığı EditMode testleriyle, gösterge-atış eşleşmesi taş, demir, Brute, Walker, boşluk ve menzil dışı senaryolarında PlayMode ile doğrulanır.
