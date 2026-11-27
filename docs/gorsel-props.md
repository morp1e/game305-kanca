# Kanca, kılıç ve portre görselleri

Bu belge `Art/Props` ve `Art/UI/Portraits` altındaki piksel varlıklarının ölçülerini, kaynak dönüşümünü ve sonraki entegrasyon adımlarını kaydeder. Yalnız PNG ve slice JSON üretildi. Unity `.meta`, prefab, asset ve kod dosyası yazılmadı.

## Kaynak ve dönüşüm

Kaynaklar `ekip-sprite/ham/kanca_bible.png` ve `ekip-sprite/ham/nero_bible.png` sayfalarıdır. İkisi de 1536x1024 piksel ve parlak yeşil chroma fonludur. Dönüşüm, `araclar/build_kalkanli_agir_art.py` yaklaşımını izler:

- Her 8x8 kaynak bloğunun merkezi örneklenir.
- Yeşil anahtarı `g > 40` ve `g - max(r, b) > 25` koşuludur. Örnekleme sonrası yeşil kanal sızıntısı üst kanala kırpılır.
- İki kaynak sayfasından ağırlıklı medyan kesme ile ortak 32 renk paleti çıkarılır. En yakın palet rengi seçilir.
- Alfa yalnız 0 veya 255'tir. Yumuşatma ve yarı saydam kenar yoktur.
- Doku importu Sprite, PPU 16, Point, sıkıştırmasız, mipmapsiz ve Full Rect olmalıdır. Zincir dokusunda ayrıca Wrap Repeat kullanılır.

`.slice.json` dosyaları `game305-slice-v1` biçimindedir. `rect` koordinatları sol-alt köşeyi başlangıç alır. Çok kareli şeritlerde her kare kendi adı, dikdörtgeni ve pivotuyla listelenir. Fabrika veya editör entegrasyonu bu dosyaları okuyup Unity Sprite dilimlerini oluşturmalıdır.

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

`SwordTuning.asset` ve `SwordTuning.bladeLength` varsayılanı 1,4 birimdir. Mimari birimde 1 birim bir 16 px karedir; varsayılan bıçak uzunluğu 22,4 px eder. Kod ve asset aramasında 3,0 değeri bulunmadı. İstek metnindeki “Özenç'in 3” ifadesi 3,0 birim karşılaştırma hedefi olarak yorumlandı.

Tek kılıç dokusu 48 px bıçak uzunluğu, yani 3,0 birim için çizildi. JSON'daki `referenceBladeUnits` değeri 3,0'dır. Entegrasyon kodu ölçeği `SwordTuning.bladeLength / referenceBladeUnits` ile hesaplar. Böylece 1,4 varsayılanında ölçek yaklaşık 0,467, 3,0 değerinde 1,0 olur. İkinci PNG varyantı üretilmez.

## Sonraki bağlama

- `hook_head.png`, `GrappleHook.hookVisual` alanının işaret ettiği Transform üzerinde bir SpriteRenderer ile gösterilir. Görselin kök pivotu kanca sapı/bağlantı ucunda kalmalıdır.
- `chain_link.png`, `GrappleChainVisual.linkSprite` alanına atanır. Mevcut bileşen `SpriteDrawMode.Tiled` ve `SpriteTileMode.Continuous` kullanır. `pixelsPerUnit` 16, genişlik 6/16 birimdir.
- `impact_dust.png` için mevcut `HookFeedback` alanlarında bir impact sprite veya kare dizisi yoktur. Hook lane entegrasyonu `HookFeedback`'e bir etki alanı eklemeli ya da ayrı bir etki bileşeni kullanmalı; saplanma durumunda üç kareyi oynatmalıdır.
- `slash_arc.png` kareleri sırayla `SwordVisual.spriteSteps[0].frames`, `[1].frames` ve `[2].frames` dizilerine atanır. `spriteFrameSeconds` mevcut süre ayarıdır.
- `nero_sword.png` için `SwordVisual` üzerinde ayrı bir kılıç SpriteRenderer alanı gerekir. Mevcut `SwordVisual.spriteRenderer` savuruş karelerini de gösterir; `StopSprites` sonunda sprite'ı null yapar. Aynı renderer'a kılıç ve yay atanırsa kılıç görünümü geri yüklenmez. Combat entegrasyonu ayrı blade renderer kullanmalı veya temel sprite'ı kare animasyonu sonrasında geri yüklemelidir.
- Portreler, kurulacak diyalog arayüzünün `UnityEngine.UI.Image.sprite` alanına atanır. Mevcut Runtime/Dialogue kodunda portre alanı bulunmadı.

Önizlemeler istekle belirtilen `ekip-sprite/piksel/props_kontak.png` ve `props_oyun.png` konumlarına yazıldı. Temas sayfası nearest-neighbor ile 4x büyütülmüştür. Oyun ölçeği görselinde mevcut GothicVania oyuncu sprite'ı referans olarak kullanıldı.

## ContentPipeline

Bu lane yalnız görsel ve dokümantasyon üretti; izin verilen yazma alanı dışında Editor C# dosyası eklemedi. Bu nedenle `PropsFactory` MenuItem metodu henüz yoktur. Fabrika entegrasyon lane'inde oluşturulduktan sonra ContentPipeline'a eklenecek tek satır `Step("Kanca, kılıç ve portre görselleri", PropsFactory.Build);` olur. Bu satır, varlıkları kullanan prefab üretiminden önce çalışmalıdır.
