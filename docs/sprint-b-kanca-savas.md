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

Nişan göstergesi, yalnız oyuncu nişan alırken görünür: kanca tuşu basılıyken veya imleç son 0,6 saniye içinde hareket etmişken. Etkinlik bitince çizgi ve simge tuning'deki süre boyunca yumuşakça söner. `PlayerPrefs` içindeki `ui.aimAlways` değeri `1` ise gösterge erişilebilirlik için sürekli görünür. Atıştan sonra nişan göstergesi kapanır.

Görünür gösterge, kancanın atışla aynı `CircleCast`, katman maskesi, trigger filtresi ve ilk geçerli collider seçimini kullanır. Öndeki engel arkadaki hedefi geçersiz kılar. İz ince, düşük opaklıklı ve hedefe yaklaşırken incelir; kesik desen kullanılmaz. Kanca saplandığında hedef noktasında tuning ile ayarlanan kısa kilit flaşı görünür. Kanca atış/çekiş davranışı değişmez.

| Durum | Anlamı | Renk | Simge |
|---|---|---|---|
| Hookable | Taşa tutunur, oyuncu hedefe çekilir | Yeşil | Kilit |
| NonHookable | Demir veya ahşaba çarpar, kanca seker | Turuncu | Çarpı |
| Heavy | Ağır hedef oyuncuyu kendine çeker | Camgöbeği | İçe ok |
| Light | Hafif hedef oyuncuya çekilir | Sarı | Dışa ok |
| None | Menzil içinde hedef bulunamadı | Beyaz | Boş halka |
| OutOfRange | Nişan noktası azami menzilin ötesinde | Gri | Kesik halka |

Durum anlamları ve renkleri atış sorgusuyla eşleşmeye devam eder. Her simge 8×8 pikseldir ve koyu konturuyla arka plandan ayrılır.

### B2 başlangıç tuning değerleri

Tüm değerler **Ö: oynayarak ayarlanacak**. `HookFeedbackTuning` içindeki gösterge ayarları düzenlenebilir; `ui.aimAlways` kullanıcı tercihi `PlayerPrefs` anahtarıdır.

| Ayar | Başlangıç | Birim |
|---|---:|---|
| İmleç etkinlik belleği | 0,6 | saniye |
| Sönme süresi | 0,16 | saniye |
| İz opaklığı | 0,42 | alfa |
| İz başlangıç kalınlığı | 1/16 | dünya birimi |
| Hedefte iz kalınlığı | 0,25 | çarpan |
| Kilit flaşı | 0,12 | saniye |
| Kilit flaşı rengi | beyaz | renk |
| Her zaman göster | `ui.aimAlways = 1` | PlayerPrefs |

Durum anlamları korunur; renk tek ayırt etme yolu değildir. İkon dokuları 8×8 piksel, 16 PPU ve Point filtre ayarlıdır. Saf görünürlük/zamanlama mantığı EditMode ile, gösterge-atış eşleşmesi taş, demir, Heavy, Light, boşluk ve menzil dışı senaryolarında PlayMode ile doğrulanır. Görünürlük testi, nişan etkinliği yokken alfa değerinin sıfır olduğunu da doğrular.
