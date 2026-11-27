# Oyun hissi ve VFX

Bu lane, hareket geri bildirimini `Game.VFX` altındaki bileşenlerle ekler. Eşikler, süreler, sayılar, hızlar, sprite ve azaltılmış efekt seçeneği `FeelVfxTuning` ScriptableObject'inde tutulur. `Tools/Kanca/VFX Ayarini Kur` ayar asset'ini oluşturur. Oyuncu ve düşman bileşenleri seçili nesneye ayrı menü komutlarıyla eklenir.

## Efektler

- İniş şiddeti aşağı yönlü hızın hafif ve ağır eşiklere göre normalize edilmesidir. Ağır iniş görsel kökü kısa süre squash eder; kök collider'a sahipse fabrika görsel kökü SpriteAnimPlayer çocuğundan seçer.
- Koşu tozu aralıklı, iki küçük bulut halinde çıkar. Duvar kaymasında duvar kenarında aralıklı toz üretilir. Zıplamada görsel kök kısa süre dikey uzar.
- Kanca bileşeni `GrappleHook.StateChanged` olayında `Stuck` durumuna abone olur ve taş rengi parçacık üretir.
- `EnemyHealth` üzerinde ölüm olayı bulunmadığından `EnemyDeathVfx`, `IsDead` geçişini izler. Ölüm animasyonu ve EnemyHealth davranışı değiştirilmez. `FeelVfxTuning.deathSprite` piksel parçacıklarını seçer. Olay eklenirse bileşen aboneliğe taşınabilir.
- `reducedEffects` bütün bu VFX bileşenlerinin parçacık ve şekil tepkilerini kapatır.

## İçerik kurulum çağrısı

İçerik hattı sahipleri `ContentPipeline` içine `Game.Editor.VFX.FeelVfxFactory.CreateTuning()` çağrısını bağlayabilir. Bu lane ortak dosyaya dokunmaz. Oluşturulan PNG'ler 16 PPU, Point ve sıkıştırmasız içe aktarılır.

## Sınırlar

Hitstop, kamera travması, kılıç isabet kıvılcımı ve öldürme yavaşlaması mevcut combat/kamera sistemlerindedir; burada tekrarlanmaz. Düşman parçacıkları mevcut ölüm klibi başladıktan sonraki ilk güncellemede çıkar. İçerik kurulumu menü komutuyla yapılır; sahne ve prefab dosyaları elle değiştirilmez.
