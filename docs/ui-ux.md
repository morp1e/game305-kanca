# UI ve UX

## Görsel dil

Menülerde gece laciverti, kemik beyazı ve amber vurgu kullanılır. Başlık sahnesi `GothicVania/church/environment/derived/backgrounds-cathedral-base.png` görselini ekran arka planı olarak kullanır; karartma katmanı yazı kontrastını korur. Tekrarlanabilir menü panelleri ve can ikonları `Art/UI/Menu/` altındaki 16×16 piksel PNG'lerdir. Başlık ve metinler projedeki Liberation Sans SDF TMP fontuyla çizilir; bu depoda ayrı piksel fontu bulunmadığı için küçük yazıda okunurluk korunur.

## Akış ve kontroller

- Başlık: Başla, Ayarlar, Çıkış. Seçim klavye okları/D-pad ile, onay Enter/gamepad A ile yapılır.
- Duraklatma: Devam, Ayarlar, Bölümü yeniden başlat, Ana menü. Escape veya gamepad Start menüyü açıp kapatır.
- Tuşlar Ayarlar sayfasında gösterilir. Oyuncu aksiyonları şu anda `PlayerInputReader` içinde doğrudan kodla tanımlı; Input System action asset'i olmadığı için yeniden eşleme sunulmaz.
- Ölümde mevcut `RespawnController` yaklaşık 0,6 saniye sonra checkpoint'te otomatik yeniden doğar.

## Ayar sözleşmesi

Ses kaydırıcıları sırasıyla `audio.master`, `audio.music`, `audio.sfx` PlayerPrefs anahtarlarını 0-1 aralığında yazar. UI ses sistemine doğrudan bağlanmaz. Sarsıntı şiddeti `fx.shake` anahtarına 0-1 aralığında, azaltılmış efekt `fx.reduced` anahtarına 0/1 olarak yazılır. Kamera lane'i bu iki anahtarı okuyabilir. Tam ekran tercihi `display.fullscreen` olarak saklanır ve `Screen.fullScreen` ile uygulanır.

## Kurulum

`Tools/Kanca/Arayuzu Kur` menüsü Title/End sahnelerini, oyun HUD prefab'ını ve akış verisini yeniden üretir. `Editor/Build/ContentPipeline.cs` içinde bu menünün fabrikasına mevcut `UiFactory.BuildAll` çağrısı zaten bağlıdır; entegrasyon için yeni çağrı gerekmez.

## Test kapsamı

EditMode'da ses değeri sınırlandırma/kaydetme/yükleme ve menü seçim indeksinin sarımı sınanır. PlayMode'da Title → Level_01 akışı, duraklatıp devam etme ve slider değişince PlayerPrefs yazılması sınanır.
