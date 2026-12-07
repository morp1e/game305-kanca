# game305-kanca

GAME305 Project and Portfolio I grup projesi: sonunda boss dövüşü olan bir 2D platform oyunu. Sağ elde konuşan bir kılıç (yakın dövüş), sol elde bir kanca: kanca zemine ve yüzeylere takılır, oyuncu çekilip ivmeyle fırlar; hafif düşmanı oyuncuya çeker, ağır olana oyuncuyu çeker. Bölüm, kalkanı ancak kancayla sökülebilen bir boss'la (Zincirli Bekçi) biter.

- **Motor:** Unity 6000.3.26f1 (6.3 LTS), URP 2D
- **Kontrol:** klavye ve fare
- **Görsel:** piksel art karakter, elle boyanmış katmanlı arka plan
- **Hedef platform:** Windows ve tarayıcı (itch.io)

## Belgeler

| Belge | Kimin için |
|---|---|
| [Sanat ve bölüm tasarımı standartları](docs/sanat-standartlari.md) | çizimciler, bölüm tasarımcıları |
| [Ekip rehberi](docs/ekip-rehberi.md) | herkes |
| [Teknik mimari](docs/teknik-mimari.md) | kod yazanlar |
| [Bölüm kurma](docs/bolum-kurma.md) | bölüm tasarımcıları, entegratör |
| [Boss: Zincirli Bekçi](docs/boss-zincirli-bekci.md) | herkes, ara jüri |
| [Jüri teslimleri ve yasal](docs/teslim-ve-yasal.md) | herkes, ara jüri öncesi |

## Başlarken

Unity kullanacaksan önce [Ekip rehberi › Kurulum](docs/ekip-rehberi.md#2-kurulum-unity-kullananlar-için) bölümünü uygula. Unity sürümü tam olarak **6000.3.26f1** olmalı.

## Oyunu açmak

Oyun `Title` sahnesinden başlar (Başla → `Level_01` → boss → bitiş ekranı). Her sahne tek başına da Play'e basılabilir.

Prefab'lar, arayüz, menü sahneleri ve `Level_01` koddan üretilir. Kodu veya bölüm haritasını (`Assets/_Project/Data/Levels/Level_01.txt`) değiştirdikten sonra Unity'de **Tools > Kanca > Tum Icerigi Kur** çalıştırın. Var olan ayar değerleri ezilmez.

| Tuş | Eylem |
|---|---|
| A / D | yürü |
| Space veya W | zıpla (basılı tutmak daha yüksek) |
| Sağ tık | kanca at; tekrar basınca geri çağır |
| Sol tık | kılıç |
| Esc | duraklat |
| R | son checkpoint'e dön (geliştirme) |
| F1 | hata ayıklama paneli (geliştirme) |

Build: **Tools > Kanca > Build > Windows** (`Builds/Windows/Kanca.exe`) veya **WebGL**.

## Saldırı hitbox'ları

John saldırılarının Aseprite kaynakları `tools/art-source/john-attacks/` altındadır. Her belgede `body` kilitli, `hitbox` üstte ve %50 opak kırmızıdır. Bir karede hitbox katmanında opak piksel varsa kare aktiftir. Her bağlı piksel bileşeni bir hitbox üretir; şekil döndürülmüş en küçük kapsayan dikdörtgendir, dikdörtgene yakın bileşen eksen hizalı kutu olur. Startup ilk aktif kareden önce, recovery son aktif kareden sonradır. Hitbox katmanı oyun sprite çıktısına dahil edilmez. JSON'u üretip tanımlara aktarmak için **Tools > Kanca > Hitbox'lari Aseprite'tan ice al** seçin; JSON yoksa var olan AttackDefinition verisi korunur.

Özenç için kullanım:

1. `tools/art-source/john-attacks/john-attack_1.aseprite` dosyasını Aseprite'ta açın.
2. Kare başına menzili yalnız `hitbox` katmanına kırmızı opak piksellerle çizin.
3. Bir karede ayrı alanlar için birbirine değmeyen bileşenler çizin.
4. Dosyayı kaydedin; `body` katmanını değiştirmeyin.
5. Unity'de **Tools > Kanca > Hitbox'lari Aseprite'tan ice al** menüsüne basın.
6. Diğer klipler için `john-attack_2.aseprite`, `john-attack_3.aseprite` veya `john-air_attack.aseprite` dosyasını açın.
