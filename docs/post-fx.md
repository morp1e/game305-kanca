# Post FX ve renk

`Tools/Necrosword/Content/Post FX Profilini Kur` menüsü `Assets/_Project/Data/Rendering/Resources` altında tuning asset'i ve URP `VolumeProfile` üretir. `PostFxRuntimeInstaller`, sahne açılınca `MainCamera` nesnesine global `Volume` ekler ve bu profile bağlar. Böylece mevcut kamera üreten fabrikalar ve sahneler değişmeden kalır.

## Görsel ayarlar

- Bloom eşiği 1,35'tir, sıcak amber tint ve düşük yoğunlukla yalnız parlak ışık piksellerinin çevresinde yumuşak bir hale hedefler. Bloom'un belirginliği gerçek ışıkların HDR parlaklığına bağlıdır.
- Vignette hafif tutulur. Color Adjustments kontrastı biraz yükseltip doygunluğu azaltır. Lift Gamma Gain gölgeleri mor-maviye, ışıkları sıcak tarafa iter.
- Film Grain çok azdır. `fx.reduced` PlayerPrefs değeri 1 olduğunda bloom azalır ve grain kapanır. Değer 0 veya tanımsız olduğunda tuning değerleri kullanılır. Değişim oyun sırasında da izlenir.
- Chromatic Aberration kapalıdır.

## Piksel sanat uyumu

Pixel Perfect Camera'nın Upscale Render Texture ayarı değiştirilmez ve kapalı kalır. Kamera 480×270'e kilitlenmediği için PPU 64 boyalı parallax katmanları ek bir küçültme/büyütme geçişi almaz. URP post işlemleri kameranın son görüntüsüne uygulanır; vignette ve renk derecelendirmesi piksel sınırlarını yeniden örneklemez. Bloom ışık çevresine kasıtlı, yumuşak pikselli olmayan bir halo ekleyebilir. İçerik çekimlerinde karakter silueti, karolar ve sıcak ışıkların okunaklı kaldığı doğrulanmalıdır.

## Bağlama

İçerik hattına eklenecek çağrı: `Game.Editor.Rendering.PostFxFactory.Build();`. Profilin `Resources` altında üretilmesi runtime kurucunun sahne açılışında profile erişmesini sağlar. `PostFxRuntimeInstaller` global `Volume` bileşenini kamera nesnesine idempotent biçimde ekler; ayrı kamera prefab'ı üretilirse `PostFxFactory` adımı prefab'ın kök kamerasına ayrıca uygulanabilir.

Üretim altı Level_01 çekim noktasıyla karşılaştırılmalıdır: başlangıç, nef, kripta, kule üstü, boss arenası ve Brute karşılaşması. Görsel hedef, okunur siluetler korunurken sıcak lambaların hafifçe ayrışmasıdır.
