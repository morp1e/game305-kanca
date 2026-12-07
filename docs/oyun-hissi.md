# Oyun hissi ve VFX

Bu lane, hareket geri bildirimini `Game.VFX` altındaki bileşenlerle ekler. Eşikler, süreler, sayılar, hızlar, sprite ve azaltılmış efekt seçeneği `FeelVfxTuning` ScriptableObject'inde tutulur. `Tools/Necrosword/Content/VFX Ayarini Kur` ayar asset'ini oluşturur. Oyuncu ve düşman bileşenleri seçili nesneye ayrı menü komutlarıyla eklenir.

## Efektler

- İniş şiddeti aşağı yönlü hızın hafif ve ağır eşiklere göre normalize edilmesidir. Ağır inişte iki küçük toz bulutu çıkar; piksel sprite ölçeği sabit kalır.
- Koşu tozu aralıklı, iki küçük bulut halinde çıkar. Duvar kaymasında duvar kenarında aralıklı toz üretilir. Zıplama ve iniş görsel kök ölçeğini değiştirmez.
- Kanca bileşeni `GrappleHook.StateChanged` olayında `Stuck` durumuna abone olur ve taş rengi parçacık üretir.
- `EnemyHealth` üzerinde ölüm olayı bulunmadığından `EnemyDeathVfx`, `IsDead` geçişini izler. Ölüm animasyonu ve EnemyHealth davranışı değiştirilmez. `FeelVfxTuning.deathSprite` piksel parçacıklarını seçer. Olay eklenirse bileşen aboneliğe taşınabilir.
- `reducedEffects` bu VFX bileşenlerinin parçacık tepkilerini kapatır.

John'un `death` klibi 40 px idle hedefinden tek kaynak ölçeğiyle üretilir. Çöküş pozları daha kısa olabilir, ayak satırı sabit kalır. Ölüm animasyonu boyunca oyuncu ve Visual transform ölçekleri değişmez.

## İçerik kurulum çağrısı

İçerik hattı sahipleri `ContentPipeline` içine `Game.Editor.VFX.FeelVfxFactory.CreateTuning()` çağrısını bağlayabilir. Bu lane ortak dosyaya dokunmaz. Oluşturulan PNG'ler 16 PPU, Point ve sıkıştırmasız içe aktarılır.

## Sınırlar

Hitstop, kamera travması, kılıç isabet kıvılcımı ve öldürme yavaşlaması mevcut combat/kamera sistemlerindedir; burada tekrarlanmaz. Düşman parçacıkları mevcut ölüm klibi başladıktan sonraki ilk güncellemede çıkar. İçerik kurulumu menü komutuyla yapılır; sahne ve prefab dosyaları elle değiştirilmez.
