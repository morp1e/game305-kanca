# UI ve UX

## Görsel dil

Menülerde gece laciverti, kemik beyazı ve amber vurgu kullanılır. Başlık sahnesi `GothicVania/church/environment/derived/backgrounds-cathedral-base.png` görselini arka plan olarak kullanır; karartma katmanı yazı kontrastını korur. Taş tablet paneller, mum alevi can ikonları ve kanca seçim imleci `Art/UI/Menu/` altındaki nokta filtreli PNG'lerdir. Can kaybında mum kısa bir kırılma parlaması ve sarsıntı oynatır. Boss çubuğunda taş çerçeve ve karşılaşma adı bulunur. Metinler ortak TMP fontuyla çizilir, koyu kenar gölgesi okunurluğu artırır.

Duraklatma ekranı oyunu durdurur ve sahneyi bulanıklaştırmadan koyu bir katmanla örter. Menü ve sahne geçişleri kısa, zaman ölçeğinden bağımsız fade kullanır. Nero replikleri GameHud alt-orta konumundaki portresiz, yarı saydam altyazı şeridinde görünür. Pixelify Sans Bitmap 16pt atlası 48 referans pikselinde çizilir; bar tek satırdan başlayıp gerekirse iki satıra sarar. Ön ek amber, metin kemik beyazıdır. Gösterim ve 0,12 saniyelik fade oyun zamanına bağlıdır ve pause sırasında donar. Eski, kullanılmayan `NeroDialogue` portre prefabı anlatı akışına bağlı değildir.

## Akış ve kontroller

- Başlık: Başla, Ayarlar, Çıkış. Seçim klavye okları/D-pad ile, onay Enter/gamepad A ile yapılır.
- Duraklatma: Devam, Ayarlar, Bölümü yeniden başlat, Ana menü. Escape veya gamepad Start menüyü açıp kapatır.
- Tuşlar Ayarlar sayfasında gösterilir. Oyuncu aksiyonları şu anda `PlayerInputReader` içinde doğrudan kodla tanımlı; Input System action asset'i olmadığı için yeniden eşleme sunulmaz.
- Ölümde mevcut `RespawnController` yaklaşık 0,6 saniye sonra checkpoint'te otomatik yeniden doğar.

## Ayar sözleşmesi

Ses kaydırıcıları sırasıyla `audio.master`, `audio.music`, `audio.sfx` PlayerPrefs anahtarlarını 0-1 aralığında yazar. UI ses sistemine doğrudan bağlanmaz. Sarsıntı şiddeti `fx.shake` anahtarına 0-1 aralığında, azaltılmış efekt `fx.reduced` anahtarına 0/1 olarak yazılır. Kamera lane'i bu iki anahtarı okuyabilir. Tam ekran tercihi `display.fullscreen` olarak saklanır ve `Screen.fullScreen` ile uygulanır.

## Kurulum

`Tools/Kanca/Arayuzu Kur` menüsü Title/End sahnelerini, oyun HUD prefab'ını (NeroSubtitleBar dahil) ve akış verisini yeniden üretir. `SwordLines.asset` subtitle ayarları fontu, ölçüleri, ekran genişliği sınırını ve zamanlamayı taşır.

## Test kapsamı

EditMode'da ses değeri sınırlandırma/kaydetme/yükleme ve menü seçim indeksinin sarımı sınanır. PlayMode'da can ikonlarının sayısı/doluluğu, boss çubuğu akışı, Title → Level_01 akışı, duraklatıp devam etme ve slider değişince PlayerPrefs yazılması sınanır.
