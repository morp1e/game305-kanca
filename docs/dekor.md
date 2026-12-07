# Kilise dekoru

`Assets/_Project/Scripts/Editor/Level/Decor/ChurchDecorFactory.cs`, Level_01 sahnesine tekrar çalıştırılabilir dekor kurulum adımıdır. Menü yolu `Tools/Necrosword/Content/Kilise Dekorunu Kur`; `LevelBuilder.BuildLevel01` sonrasında `ChurchDecorFactory.BuildActiveLevel01` çağrısı da kullanılabilir.

Yerleşim `Level_01.txt` hücrelerinden `ChurchDecorPlacementPlanner` ile deterministik çıkarılır. Sancak, heykel ve haç kabartmaları yüksek duvar yüzlerine; moloz ve mum kalıntıları zemin üstüne; kısa zincirler yüksek tavan altına yerleşir. Haritadaki işaretli öğelerden güvenli açıklık bırakılır. Her dekor GameObject'inde yalnız Transform ve SpriteRenderer bulunur, collider veya kanca bileşeni eklenmez. Fabrika önceki `ChurchDecor` kökünü silip aynı yerleşimi kurar.

Yeni sprite'lar `Assets/_Project/Art/Environment/Decor/` içindedir. Piksel çizimleri 16 PPU, Point filtre ve sıkıştırmasız import edilir. Palet kilise CC0 parçalarının koyu mor taşı, bordo kumaşı ve altın vurgularını izler. Kaynak stil ve lisans referansı `Assets/ThirdParty/GothicVania/church/environment/README.md` dosyasıdır.

İçerik hattına bağlanacak çağrı, `LevelBuilder.BuildLevel01` adımının hemen ardına eklenebilir:

```csharp
Step("Kilise dekoru", Game.Editor.Level.Decor.ChurchDecorFactory.BuildActiveLevel01);
```

İşlevsel dekor değişikliğinde derleme ve EditMode/PlayMode test kapıları çalıştırılır. Statik önce/sonra çekimleri `docs/studyo-araclari.md` yönergesiyle alınır.
