# John v2 görsel entegrasyonu

## Kaynak ve atlas

Bağlayıcı kaynak standardı `docs/sanat-standartlari.md` v0.7 ve 48 px teslim sözleşmesidir. Kaynak strip, Aseprite dosyası ve ölçü tablosu `Assets/_Project/Art/Characters/John/v2/source/` altında tutulur. `JohnV2VisualSetFactory`, 96×96 hücreleri 16 PPU, Point filtreleme ve sıkıştırmasız atlas olarak üretir. Yeni çizimlerde pivot yatayda x=48, dikeyde ayak piksel merkezi y=95'tir. Ölçek 1 kalır; ayak y=95 collider tabanına oturur.

Fabrika, `Player` ve `PlayerRig` prefablarındaki `SpriteAnimPlayer.set` alanını `JohnVisualSet_v2` yapar, yeni soket setini animasyon/kol rig'ine bağlar. Geri dönüş için aynı prefab alanlarına `Assets/_Project/Data/Visual/Player.asset` atanır. Prefab yazımı Unity Prefab API üzerinden yapılır.

Tam içerik hattı oyuncu prefablarını ve eski soket asset'ini yeniden ürettiği için, hattın son adımı mevcut `JohnVisualSet_v2` ve `JohnV2SpriteSockets` asset'lerini `Player` ve `PlayerRig` prefablarına tekrar bağlar. Böylece CI içerik üretiminden sonra da 48 px John animasyonları ve soketleri çalışır.

## Klipler

| Klip | Kare | Süre | Döngü | Kaynak |
|---|---:|---:|---|---|
| idle | 6 | 125 ms | evet | idle |
| run_start | 2 | 83 ms | hayır | kapalı palto run ilk iki kare |
| run | 8 | 83 ms | evet | kapalı palto run tag döngüsü |
| jump | 3 | 83 ms | hayır | jump-fall-land |
| fall | 2 | 83 ms | evet | jump-fall-land |
| land | 2 | 83 ms | hayır | jump-fall-land |
| wall_slide | 4 | 83 ms | evet | wall_slide |
| hurt | 3 | 83 ms | hayır | hurt |
| death | 6 | 83 ms | hayır, son kare tutulur | death |
| attack_1 | 7 | 83 ms | hayır | attack_1 |
| attack_2, attack_3, air_attack | 7 | 83 ms | hayır | geçici olarak attack_1 ile aynı kare dizisi |
| pull_hold | 1 | 83 ms | evet | kanca tag'i |
| pull | 2 | 83 ms | evet | kanca tag'i |
| air | 2 | 83 ms | evet | kanca tag'i |

`attack_1` vuruş olayı tag `hit` kare 4'te, sıfır tabanlı `eventFrame=3` olarak tanımlıdır. `pull_release` eski setteki mevcut klipten korunur. Ölçüm tablosunda ayak y=95 olmayan jump/fall, run'ın havadaki 0 ve 4. kareleri, wall_slide ve death kareleri kendi çizili yüksekliklerinde bırakılır.

## Soketler

Yeni atlas kare indeksleri `sockets-v2.json` ve `JohnV2SpriteSockets.asset` içinde saklanır. Her kare shoulder, hook_hand, sword_grip ve çizim eğimi taşır. `hook_hand` doğuya bakarken kamera tarafındaki sol ele, `sword_grip` sağ eldeki kabzaya hizalanır; saldırı karelerinde sword_grip çizimde savuran eli izler, kılıç gövdenin arkasına düştüğü karelerde sorting order 0 olur. Kanca tesliminin eğimleri sırasıyla 27°, 31°, 35°, 78.1° ve 78.1°'dir. Köke eklenen dönüş ip açısı eksi kare eğimidir, böylece toplam gövde eğimi ip doğrultusuna gelir. Kanca bırakılınca kök dikleşir. `tools/art/generate_john_v2_sockets.py` soket noktalarını üretir ve kaynak PNG'lerde opak piksel olmasını doğrular. Eski 64 px `sockets.json` ve `JohnSpriteSockets.asset` korunur.

Run sekiz karelik yeni kapalı palto klibini kullanır. Run soketleri her karede ölçülür; görünmeyen ön el için en yakın kol ucu kullanılır. Kanca soketleri yeni teslimin ölçüm tablosundaki piksel merkezi koordinatlarını ve (48,96) pivotunu korur. Nişan çizgisi `hook_hand` noktasından çıkar.
