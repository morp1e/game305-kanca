# Kilise ışıklandırması

URP 2D Renderer'ın `Light2D` bileşeni sahne aydınlatmasının temelidir. Ayar profili `Data/Lighting/ChurchLightingProfile.asset` dosyasında durur; `Tools/Kanca/Kilise Isiklarini Kur` fabrikası bu profili ve iki sahnenin ışıklarını üretir.

## Bölgeler

| Bölge | Yaklaşık x aralığı | Görünüm |
|---|---:|---|
| Narteks | 0-46 | Soğuk, yumuşak mavi |
| Nef | 46-106 | Mavi-mor, gölgeli |
| Yan şapel | 106-142 | Hafif menekşe |
| Kripta | 142-198 | Koyu mavi-mor |
| Kule | 198-220 | Ay ışığı mavisi |
| Üst galeri | 220-256 | Soğuk menekşe |
| Apsis | 256-300 | Koyu mor |

Oyuncunun x konumuna göre global ışık profildeki komşu bölgeye yumuşak geçiş yapar. Oyuncuya düşük şiddetli mavi takip ışığı bağlanır. Level_01'de yedi meşale noktası etkin kalır, diğer meşale görselleri yanar fakat yerel ışık üretmez. Altı vitray ışığı Freeform Light2D olarak düşük şiddette ve gölgesizdir. Yerel ışıklar Renderer2D'nin additive blend stilini kullanır. Sandbox_QA'da dört sıcak nokta ışığı vardır.

## Malzemeler

Fabrika sahne SpriteRenderer'larını tarar. Açıkça `Sprite-Unlit` shader kullanan oyun sprite'larını ortak `ChurchSpriteLit.mat` malzemesine geçirir. `AtmosphereLayer_*` arka planları bilerek Unlit kalır; tint ve paralaksları mevcut atmosfer tasarımının parçasıdır. Fabrika günlüğü dönüştürülen sprite sayısını ve geride kalan Unlit arka planları listeler.

## Üretim

`ContentPipeline.cs` bu lane tarafından değiştirilmedi. İçerik kurucusu `QA Sandbox` adımından sonra şu çağrıyı ekleyebilir:

```csharp
Step("Işıklandırma", Game.Editor.Lighting.LightingFactory.BuildAll);
```

Fabrika mevcut sahneleri editörde açıp ışık kökünü yeniden üretir ve sahneyi kaydeder. Tekrar çalıştırılabilir. Işık gölgeleri kapalıdır; performans için Level_01 yerel noktaları yedi meşale + bir oyuncu ışığı ile sınırlıdır.
