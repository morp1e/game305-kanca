# Sprint B: Kanca ve savaş

## B1: Fırlama vuruşu

Başarılı kanca çekişi, `Pulling -> Launch` geçişinde 0,45 saniyelik fırlama vuruşu fırsatı açar. Oyuncunun bırakıp fırlaması da aynı başarılı çıkış sayılır. Fırsat yere inmekle kapanmaz. İlk kılıç teması fırsatı tüketir; kalkanın engellediği temas da hakkı tüketir ve bonus üretmez. Yeni kanca atışı, iptal, oyuncu ölümü ve sürenin dolması fırsatı kapatır. Her çekiş bir fırsat, her savuruş bir hedefe tek temas üretir.

Fırsat içindeki kabul edilmiş ilk isabet bitirici geri bildirimi alır. Hasar 1,5 katına çıkar; hitstop'a 0,035 saniye ve sersemletmeye 0,08 saniye eklenir. Geri itme, kamera travması ve kamera itkisi 1,5 katına çıkar. Ayrı finisher isabet sesi ve turuncu kıvılcık kullanılır. Brute ve Kalkanlı Ağır düşmanın önden kalkanı bonusu engeller; fırlama kalkanı delmez.

### B1 başlangıç tuning değerleri

Tüm değerler **Ö: oynayarak ayarlanacak**. Ayarlar `SwordTuning` ScriptableObject'indedir.

| Ayar | Başlangıç | Birim |
|---|---:|---|
| Fırlama vuruşu penceresi | 0,45 | saniye |
| Hasar çarpanı | 1,5 | çarpan |
| Ek hitstop | 0,035 | saniye |
| Ek sersemletme | 0,08 | saniye |
| Geri itme çarpanı | 1,5 | çarpan |
| Kamera travması çarpanı | 1,5 | çarpan |
| Kamera itkisi çarpanı | 1,5 | çarpan |
| Kıvılcık rengi | turuncu `#FF7A29` | renk |

B2 ayrı lane'dir; kanca geri bildirimi ve kanca kodu bu B1 değişikliğinin kapsamında değildir.

## B2: Kanca nişan göstergesi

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
