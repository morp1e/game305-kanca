# UI ve UX

## Görsel dil

Menülerde gece laciverti, kemik beyazı ve amber vurgu kullanılır. Başlık sahnesi `GothicVania/church/environment/derived/backgrounds-cathedral-base.png` görselini arka plan olarak kullanır; karartma katmanı yazı kontrastını korur. Taş tablet paneller, mum alevi can ikonları ve kanca seçim imleci `Art/UI/Menu/` altındaki nokta filtreli PNG'lerdir. Can kaybında mum kısa bir kırılma parlaması ve sarsıntı oynatır. Boss adı GameHud'da x=112 sanal px'ten başlar; oyuncu can alanı x=108'de biter ve arada en az 4 px kalır. Metinler ortak TMP fontuyla çizilir, koyu kenar gölgesi okunurluğu artırır.

Duraklatma ekranı oyunu durdurur ve sahneyi bulanıklaştırmadan koyu bir katmanla örter. Menü ve sahne geçişleri kısa, zaman ölçeğinden bağımsız fade kullanır. Nero replikleri GameHud alt-orta konumundaki portresiz, koyu yarı saydam altyazı plakasında görünür. Oyun arayüzü 480x270 sanal piksel referansında çizilir; 4x çıktı 1920x1080'e nokta filtreyle büyütülür. Jacquard 24 başlıklarda 43 tasarım pikseli, Jersey 10 diğer metinlerde 18,667 tasarım pikseli kullanır. Başlık büyük harf yüksekliği 31, gövde büyük harf yüksekliği 10 oyun pikselidir. Ortalı metin satırının ilk kalem konumu bir sanal piksele oturtulur; harf aralıkları korunur. Nero plakası ekranın en fazla yüzde 90'ını kaplar; iki satır yüksekliği 36 piksel, tek satır yüksekliği 22 pikseldir. Ön ek amber, metin kemik beyazıdır. Konumlar sanal tam piksele yuvarlanır. Gösterim ve 0,12 saniyelik fade oyun zamanına bağlıdır ve pause sırasında donar. Eski, kullanılmayan `NeroDialogue` portre prefabı anlatı akışına bağlı değildir.

## Akış ve kontroller

- Başlık: Başla, Ayarlar, Çıkış. Seçim klavye okları/D-pad ile, onay Enter/gamepad A ile yapılır.
- Duraklatma: Devam, Ayarlar, Bölümü yeniden başlat, Ana menü. Escape veya gamepad Start menüyü açıp kapatır.
- Başlık ve tutorial kontrolleri son kullanılan klavye/fare veya gamepad'e ve güncel binding'lere göre gösterilir. Ayarlar'da hareket, zıplama, saldırı, kanca ve duraklat bağları yeniden atanabilir; Escape iptal eder, çakışma bildirilir, varsayılanlar geri yüklenebilir. Binding override'ları `input.bindingOverrides` PlayerPrefs anahtarında JSON olarak saklanır.
- Ölümde mevcut `RespawnController` yaklaşık 0,6 saniye sonra checkpoint'te otomatik yeniden doğar.

## Hikâye kartı diyaloğu

- Hikâye giriş kartı açıkken `Gameplay` action map'i kapanır, `UI-Dialogue` action map'i etkin kalır. Onay Space, Enter, E, sol tık veya gamepad South basışında çalışır. İlk basış typewriter satırını tamamlar, sonraki basış sonraki karta geçer. Kart kapanırken basılı tutulan onay bırakılana dek oynanış girdileri etkinleşmez.
- Kart sonunda güncel binding'lerden oluşturulan onay ve atlama ipucu görünür. Escape veya gamepad East/Start basışı kartların tamamını atlar. Kart açıkken Gameplay ve Pause girdileri kapalıdır; menü açılamaz.
- Satır geçişleri `StorySequence.advanceRepeatLockSeconds` ile korunur. Typewriter unscaled zaman kullanır.
- `NeroSubtitleBar` kısa, oynanışı durdurmayan savaş altyazısıdır; zaman ölçeği sıfırken görünümü donar. Eski `NeroDialogue` portre prefabı akışa bağlı değildir.

## Ayar sözleşmesi

Ses kaydırıcıları sırasıyla `audio.master`, `audio.music`, `audio.sfx` PlayerPrefs anahtarlarını 0-1 aralığında yazar. UI ses sistemine doğrudan bağlanmaz. Sarsıntı şiddeti `fx.shake` anahtarına 0-1 aralığında, azaltılmış efekt `fx.reduced` anahtarına 0/1 olarak yazılır. Kamera lane'i bu iki anahtarı okuyabilir. Yanıp sönmeyi azalt `a11y.reduceFlashing` anahtarını yazar. Tam ekran tercihi `display.fullscreen`, 480x270 görüntüye tam sayı ölçek tercihi `display.pixelScale` olarak saklanır. Ölçek listesi kullanılabilir ekrana sığan 1x, 2x ve sonraki tam sayı katlarıyla sınırlıdır; Upscale Render Texture ve letterbox korunur.

## Kurulum

`Tools/Necrosword/Content/Arayuzu Kur` menüsü Title/End sahnelerini, oyun HUD prefab'ını (NeroSubtitleBar dahil) ve akış verisini yeniden üretir. `SwordLines.asset` subtitle ayarları fontu, ölçüleri, ekran genişliği sınırını ve zamanlamayı taşır.

## Test kapsamı

EditMode'da ses değeri sınırlandırma/kaydetme/yükleme ve menü seçim indeksinin sarımı sınanır. PlayMode'da can ikonlarının sayısı/doluluğu, boss çubuğu akışı, Title → Level_01 akışı, duraklatıp devam etme ve slider değişince PlayerPrefs yazılması sınanır.
