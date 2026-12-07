# Brute sanat teslimi

Brute, Lazzaro'nun kiliseyi tutan askerlerinden biridir. Önceki dört ayaklı Hell Beast görünümü kaldırılmıştır. Yeni görünüm kapalı miğferli, kısa kılıçlı ve öne taşınan kalkanlı bir insan askeridir. Kalkanın ayrı dış çizgisi ve haç işareti küçük ölçekte de okunur. Zırh, kırmızı kumaş ve koyu kontur John ile aynı piksel dilini izler.

## Ölçek ve kaynaklar

- Oyun sprite'ı `Assets/_Project/Art/Enemies/Brute/brute-sheet.png` içindedir. Kareler 64×64 px, PPU 16, pivot alt-orta ve alfa 0 veya 255'tir.
- Gövde yüksekliği 44 px'tir. Beş açılı model referansı `brute-model-sheet.png` içindedir. Sıfır tabanlı 2. kare sağa bakan yan profildir ve oyun şeritleri bu yöndedir.
- `brute-scale-preview.png`, 16 PPU'da Brute, John ve Kalkanlı Ağır'ı soldan sağa gösterir. Brute yaklaşık 44 px, John yaklaşık 50 px, Kalkanlı Ağır yaklaşık 64 px gövde yüksekliğindedir.
- Imagegen kaynakları `Assets/_Project/Art/Enemies/Brute/source/` klasöründedir. `python3 tools/art/build_brute_art.py` komutu, 8 px merkez örnekleme, yeşil anahtar temizliği, 24 renge indirgeme ve en yakın komşu yerleştirmeyle son sprite'ları yeniden üretir.
- `Editor/BruteArtFactory.cs`, iki sprite sheet'i 16 PPU, Point filtre, sıkıştırmasız doku ve sidecar'dan okunan alt-orta pivot/karelerle Unity'ye kurar. Fabrika menüsü `Tools/Necrosword/Content/Brute/Görsel Setini Kur` yolundadır.

## Animasyon kareleri

Tüm şeritler sağa bakan aynı askeri ve aynı alt-orta ayak çizgisini kullanır.

| Klip | Kareler | Döngü | Not |
|---|---:|---|---|
| `idle` | 0-3 | Evet | Kalkan önde, kısa nefes hareketi |
| `walk` | 4-9 | Evet | Altı adımlı yürüyüş |
| `windup` | 10-11 | Hayır | Kalkan baş ve göğüs önüne kalkar |
| `attack` | 12-14 | Hayır | Kısa kalkan darbesi; temas `eventFrame: 1` |
| `recover` | 15-16 | Hayır | Kalkan alçak savunmaya iner |
| `hurt` | 17-18 | Hayır | Kalkan eldeyken geri tepme |
| `death` | 19-22 | Hayır | Son kare asker yerde, kalkan yanında |

Brute orta sınıf zırhlı düşman olarak tek vuruş saldırısı kullanır. Bu sette `stagger` klibi yoktur; istenen yedi temel düşman klibi teslim edilmiştir.

## Liderin `anim-sets.json` içine ekleyeceği satır

Bu lane `anim-sets.json` dosyasını değiştirmedi. Önerilen yeni kayıt:

```json
{
  "set": "Assets/_Project/Data/Visual/Brute.asset",
  "visualOffset": [0, 0],
  "visualScale": 1.0,
  "spritesFaceLeft": false,
  "clips": [
    { "name": "idle", "source": "Assets/_Project/Art/Enemies/Brute/brute-sheet.png", "fps": 8, "loop": true, "eventFrame": -1, "frames": [0, 3] },
    { "name": "walk", "source": "Assets/_Project/Art/Enemies/Brute/brute-sheet.png", "fps": 12, "loop": true, "eventFrame": -1, "frames": [4, 9] },
    { "name": "windup", "source": "Assets/_Project/Art/Enemies/Brute/brute-sheet.png", "fps": 12, "loop": false, "eventFrame": -1, "frames": [10, 11] },
    { "name": "attack", "source": "Assets/_Project/Art/Enemies/Brute/brute-sheet.png", "fps": 12, "loop": false, "eventFrame": 1, "frames": [12, 14] },
    { "name": "recover", "source": "Assets/_Project/Art/Enemies/Brute/brute-sheet.png", "fps": 12, "loop": false, "eventFrame": -1, "frames": [15, 16] },
    { "name": "hurt", "source": "Assets/_Project/Art/Enemies/Brute/brute-sheet.png", "fps": 12, "loop": false, "eventFrame": -1, "frames": [17, 18] },
    { "name": "death", "source": "Assets/_Project/Art/Enemies/Brute/brute-sheet.png", "fps": 12, "loop": false, "eventFrame": -1, "frames": [19, 22] }
  ]
}
```

Lider `ContentPipeline.BuildAllContent` içine ekip sprite sheet adımının hemen arkasında şu çağrıyı ekleyebilir:

```csharp
Step("Brute görsel sheetleri", Game.Editor.Brute.BruteArtFactory.Build);
```

Test `Assets/_Project/Tests/EditMode/Enemies/BruteVisualSetTests.cs`, kare sayısı, kare ölçüsü, pivot, palet ve alfa kurallarını denetler.
