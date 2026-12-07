# Kanca, kılıç ve portre görselleri

Bu belge `Art/Props` ve `Art/UI/Portraits` altındaki piksel varlıklarının ölçülerini, kaynak dönüşümünü ve oyun prefab'larına bağlanma sonucunu kaydeder. Unity `.meta` dosyaları editör tarafından üretilir.

## Kaynak ve dönüşüm

Kaynaklar `ekip-sprite/ham/kanca_bible.png` ve `ekip-sprite/ham/nero_bible.png` sayfalarıdır. İkisi de 1536x1024 piksel ve parlak yeşil chroma fonludur. Dönüşüm, `araclar/build_kalkanli_agir_art.py` yaklaşımını izler:

- Her 8x8 kaynak bloğunun merkezi örneklenir.
- Yeşil anahtarı `g > 40` ve `g - max(r, b) > 25` koşuludur. Örnekleme sonrası yeşil kanal sızıntısı üst kanala kırpılır.
- İki kaynak sayfasından ağırlıklı medyan kesme ile ortak 32 renk paleti çıkarılır. En yakın palet rengi seçilir.
- Alfa yalnız 0 veya 255'tir. Yumuşatma ve yarı saydam kenar yoktur.
- Doku importu Sprite, PPU 16, Point, sıkıştırmasız, mipmapsiz ve Full Rect olmalıdır. Zincir dokusunda ayrıca Wrap Repeat kullanılır.

`.slice.json` dosyaları `game305-slice-v1` biçimindedir. `rect` koordinatları sol-alt köşeyi başlangıç alır. Çok kareli şeritlerde her kare kendi adı, dikdörtgeni ve pivotuyla listelenir. `PixelSpriteImporter` bu verilerden Unity Sprite dilimlerini oluşturur.

## Üretilen varlıklar

| Varlık | Boyut | Dilim ve pivot | Kullanım |
|---|---:|---|---|
| `Assets/_Project/Art/Props/Hook/hook_head.png` | 24x24 | tek sprite, pivot `[0, 0.5]` | Sağ yönlü kanca ucu. Sprite'ın +X yönü uçuş yönüdür, pivot zincir bağlantısı tarafındadır. |
| `Assets/_Project/Art/Props/Hook/chain_link.png` | 8x6 | tek sprite, yatay 8 px periyot | İki iç içe halka motifi. Sürekli yatay döşemeye uygundur. |
| `Assets/_Project/Art/Props/Hook/impact_dust.png` | 48x16 | 3 kare, her biri 16x16, merkez pivot | Taşın çevresindeki gri-mor parçacıkların kompakt başlayıp dışa açıldığı saplanma tozu. |
| `Assets/_Project/Art/Props/Sword/nero_sword.png` | 72x24 | tek sprite, pivot `[0.13, 0.5]` | 48 px referans bıçak uzunluğu ve kabzadan dönüş noktası. |
| `Assets/_Project/Art/Props/Sword/slash_arc.png` | 144x48 | 3 kare, her biri 48x48, sol-orta pivot | Koyu kırmızı `#701422` ve turuncu `#FF8430` savuruş yayı. |
| `Assets/_Project/Art/UI/Portraits/nero_eye_32.png` | 32x32 | tek sprite, merkez pivot | Diyalog için küçük göz portresi. |
| `Assets/_Project/Art/UI/Portraits/nero_eye_48.png` | 48x48 | tek sprite, merkez pivot | Diyalog için büyük göz portresi. |

## Kılıç ölçüsü

`SwordTuning` kılıç görünüm ölçeğini `bladeVisualScale` ile taşır. Hasar kapsülünün uzunluğu bağımsız elle girilmez; `nero_sword` pivotundan başlayıp opak alfa sınırındaki uca kadar ölçülür, PPU ve görünüm ölçeği uygulanır, `bladeHitboxMarginFraction` tasarım payı eklenir ve kapsül yarıçapı dış uç taşmasını sınırlamak için hesaba katılır.

Tek kılıç dokusu 48 px referans bıçak uzunluğuna göre çizildi. `PropsVisualFactory` dokuyu okunabilir içe aktarır ve `SwordTuning.bladeSprite` alanına bağlar. Sprite değişince alfa sınırı yeniden ölçülür; ayrı PNG varyantı üretilmez.

Önizlemeler istekle belirtilen `ekip-sprite/piksel/props_kontak.png` ve `props_oyun.png` konumlarına yazıldı. Temas sayfası nearest-neighbor ile 4x büyütülmüştür. Oyun ölçeği görselinde mevcut GothicVania oyuncu sprite'ı referans olarak kullanıldı.

## Bağlama sonucu

`Game.Editor.Visual.PropsVisualFactory.Build`, `Player.prefab` üzerinde props görsellerini kurar. Menü yolu `Tools/Kanca/Kanca ve Kılıç Görsellerini Bağla`'dır. Fabrika içerik varlıklarını önce yeniden içe aktarır, prefab içeriğini yükler, bağları kurar ve prefab'ı editör API'siyle kaydeder. `PrefabFactory`, kanca görseli ve nişangâhı Player nesnesinin altına koyar; bu çocuklar Player prefab'ı kaydedilirken dış referans olarak kaybolmaz.

- `GrappleHook.hookVisual` altındaki SpriteRenderer `hook_head` kullanır. Kaynak +X yönlü çizildiği için kanca uçuş ve geri dönüş kodunun `Transform.right` dönüşü sprite'ı hareket yönüne çevirir.
- `GrappleChainVisual.linkSprite`, `chain_link` sprite'ını kullanır. SpriteRenderer Tiled/Continuous modunda ve 6/16 birim genişlikte kalır. Importer bu dokuya Repeat sarma uygular.
- `HookImpactDustVisual`, kanca `Stuck` durumuna girince `impact_01..03` karelerini sırayla gösterir.
- `SwordVisual` üzerindeki bağımsız bıçak renderer'ı `nero_sword` kullanır ve SwordArm `HandTip` noktasına bağlıdır. Görsel ölçeği `SwordTuning.bladeVisualScale`; `SwordAttack` kapsül ucu gerçek opak ölçüye ve adlandırılmış hasar payına göre türetilir.
- Savuruş renderer'ının her üç kombo adımı da `slash_01..03` karelerini `SwordTuning.spriteFrameSeconds` süresiyle oynatır. Fırlama vuruşu penceresi açıkken başlayan yay, `launchStrikeSparkColor` tonunu alır.
- `Art/Props/` PNG'leri importer tarafından Sprite, 16 PPU, Point, sıkıştırmasız ve mipmapsiz işlenir. Yalnız `chain_link.png` Repeat kullanır. Unity'nin ürettiği PNG `.meta` dosyaları varlıklarla birlikte tutulmalıdır.

Kanca, zincir ve kılıç bağlantılarını doğrulayan EditMode testi `PropsVisualFactoryTests`; üç yay karesinin oynadığını doğrulayan PlayMode testi `SwordVisualSpriteAnimationTests`'tir. Portreler bu entegrasyonun dışında, UI lane'indedir.

ContentPipeline entegrasyonu için liderin ekleyeceği tek çağrı: `Step("Kanca ve kılıç görselleri", PropsVisualFactory.Build);`. Bu adım `Player.prefab` üreten `PrefabFactory.Build` adımından sonra çalışmalıdır.
