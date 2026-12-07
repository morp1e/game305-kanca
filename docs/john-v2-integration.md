# John v2 görsel entegrasyonu

## Kaynak ve atlas

Bağlayıcı kaynak standardı `docs/sanat-standartlari.md` v0.7 ve 48 px teslim sözleşmesidir. Kaynak strip, Aseprite dosyası ve ölçü tablosu `Assets/_Project/Art/Characters/John/v2/source/` altında tutulur. `JohnV2VisualSetFactory`, 96×96 hücreleri 16 PPU, Point filtreleme ve sıkıştırmasız atlas olarak üretir. Yeni çizimlerde pivot yatayda x=48, dikeyde ayak piksel merkezi y=95'tir. Ölçek 1 kalır; ayak y=95 collider tabanına oturur.

Fabrika, `Player` ve `PlayerRig` prefablarındaki `SpriteAnimPlayer.set` alanını `JohnVisualSet_v2` yapar, yeni soket setini animasyon/kol rig'ine bağlar. Geri dönüş için aynı prefab alanlarına `Assets/_Project/Data/Visual/Player.asset` atanır. Prefab yazımı Unity Prefab API üzerinden yapılır.

Tam içerik hattı oyuncu prefablarını ve eski soket asset'ini yeniden ürettiği için, hattın son adımı mevcut `JohnVisualSet_v2` ve `JohnV2SpriteSockets` asset'lerini `Player` ve `PlayerRig` prefablarına tekrar bağlar. Böylece CI içerik üretiminden sonra da 48 px John animasyonları ve soketleri çalışır.

## Klipler

Saldırı Aseprite kaynakları Unity dışındadır: `tools/art-source/john-attacks/`. `tools/aseprite/build_attacks.py --build-sources` teslim strip'lerinden 96×128 `.aseprite` dosyalarını üretir; dosyalarda yalnız kilitli `body` katmanı ve dilim metadata'sı bulunur. Hasar alanları Slice aracıyla kare kare anahtarlanan, eksene hizalı dikdörtgenlerdir. Adı `hitbox` ile başlayan slice'lar hasar kutusudur (`hitbox`, `hitbox_2`, ...); tek karede birden çok kutu bulunabilir. Her slice rengi görünür kırmızı #ff0000 olmalıdır. Her kareye ait slice key boyutu sıfırdan büyükse o kare aktiftir; ilk ve son etkin kare startup/recovery sınırlarını belirler. Açı kullanılmaz; Unity içe aktarıcısı ve Inspector önizlemesi her zaman 0° kutu kullanır.

`tools/aseprite/build_attacks.py` Aseprite CLI `--list-slices --data ... --format json-array` çıktısını (48,96) pivotu, 16 PPU ve yukarı yönlü pozitif Y ile `Assets/_Project/Data/Combat/Hitboxes/*.hitbox.json` dosyalarına çevirir. Boyut ve offset değerleri Unity birimlerine çevrilir. `AttackDefinitionFactory.ImportHitboxesIfAvailable` bu JSON'u mevcut AttackDefinition asset'lerine ve kaynak kare aralığına yazar; JSON yoksa mevcut tanımlar korunur. Kaynak strip'ten yeniden oluşturmak veya round-trip kontrolü yapmak için `python3 tools/aseprite/build_attacks.py --build-sources` ve `python3 tools/aseprite/test_hitbox_roundtrip.py` kullanılır.

Yönlü geçici saldırılarda `attack_up` dikdörtgeni karakterin üstünde, `attack_pogo` dikdörtgeni altında kalır. İçe alma her iki tanımı da kutu ve 0° olarak normalize eder. Yana bakan saldırı kutularında yerel X pozitif olmalıdır.

Özenç için Aseprite düzenleme akışı:

1. `tools/art-source/john-attacks/john-<klip>.aseprite` dosyasını açın.
2. Slice aracını `C` kısayoluyla seçin.
3. Karedeki slice'ı seçip taşıyın veya boyutlandırın; işlem yalnız o karenin key'ini değiştirsin.
4. Aynı karede ek kutu için yeni slice oluşturun ve adını `hitbox_2` (sonraki kutularda sıradaki numara) yapın; rengini #ff0000 seçin.
5. Kaydedin, Unity'de `Tools > Kanca > Hitbox'lari Aseprite'tan ice al` menüsünü çalıştırın.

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
| attack_1 | 8 | 83 ms | hayır | teslim attack_1 |
| attack_2 | 4 | 83 ms | hayır | teslim attack_2 |
| attack_3 | 8 | 83 ms | hayır | teslim attack_3 |
| air_attack | 7 | 83 ms | hayır | korunmuş geçici attack_1 v1 |
| pull_hold | 1 | 83 ms | evet | kanca tag'i |
| pull | 2 | 83 ms | evet | kanca tag'i |
| air | 2 | 83 ms | evet | kanca tag'i |

Vuruş kareleri `attack_1` f4 (`eventFrame=3`), `attack_2` f1 (`eventFrame=0`) ve `attack_3` f5 (`eventFrame=4`) olarak tanımlıdır. `air_attack` eski geçici 7 kare dizisini korur. `pull_release` eski setteki mevcut klipten korunur. Saldırı karelerinin pivotu ölçülen ayak satırı ve kalça x değerinden kare başına üretilir; görsel pikseli değiştirilmez.

## Soketler

Yeni atlas kare indeksleri `sockets-v2.json` ve `JohnV2SpriteSockets.asset` içinde saklanır. Her kare shoulder, hook_hand, sword_grip ve çizim eğimi taşır. Saldırı karelerinde buna `swordAngleDegrees`, kaynak işareti ve ayak satırı eklenir. `attack-sockets-v2.json` ölçülen soketleri ve açıları taşır; tahmini açılar `authored=true` olur. `hook_hand` doğuya bakarken kamera tarafındaki sol ele, `sword_grip` sağ eldeki kabzaya hizalanır. Kılıç açısı ve kabza konumu aynı atlas karesinden okunur. Sola bakarken açı `180° - açı` olarak aynalanır. `air_attack` v1 kareleri ve soketleri atlasın 61-67 aralığında korunur.

| Klip | f1 | f2 | f3 | f4 | f5 | f6 | f7 | f8 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| attack_1 | −150.3 M | −148.0 M | −153.4 M | +123.6 A | +40.6 M | +53.1 M | +53.1 A | +53.1 A |
| attack_2 | +45.0 A | +9.5 M | +9.5 A | +9.5 A | | | | |
| attack_3 | −154.7 M | −149.7 M | −161.6 M | +54.5 M | +90.0 M | +104.0 M | −27.8 M | −10.8 M |

M ölçülmüş, A authored tasarım açısıdır. Ölçümlerin tamamı tek yönde monoton bir iz oluşturmaz: attack_1 f5→f6 ve attack_3 f7→f8 en kısa yayda yön değiştirir. Monotonluk doğrulaması HIT çevresindeki etkin vuruş yayı için yapılır: attack_1 f3→f5 azalan, attack_2 f1→f2 azalan, attack_3 f4→f6 artan en kısa yaydır. Ölçülmüş takip pozları kaynak verisi olarak korunur.

Her kare 12 fps'tir. Yerde etkin pencere klibin HIT karesinde başlar, bir kare sürer ve animasyon ile mantık `playbackSpeed` üzerinden aynı saatle ilerler. Kare verisi: attack_1 için 3 startup + 1 active + 4 recovery, 1,7x; attack_2 için 0 + 1 + 3, 1,0x; attack_3 için 4 + 1 + 3, 2,3x. CancelFrame adım 1 ve 2 için recovery karesi 0, bitiriş için kapalıdır. Hesaplanan startup süreleri 0,147 s, 0 s, 0,145 s; Active/recovery süreleri 0,049/0,196 s, 0,083/0,250 s, 0,036/0,109 s'dir. `SwordAttack` tek durum makinesiyle saldırı, timestamp tamponu, cancel, linger ve bitiriş kilidini yönetir. Giriş basışı 0,23 s saklanır; cancel sonrası klip anında değiştirilir. Recovery bitiminden sonra linger 0,30 s, bitiriş kilidi 0,20 s'tir. Havada `comboSteps` ve korunmuş 7 kareli `air_attack` kullanılır.

## Kombo zinciri düzeltmesi

Önceki uygulama başlangıçtan başlangıca pencere ve toparlanmanın %40'ı cancel oranını kullanıyordu. 0,666 s süren attack_1, 0,45 s pencereden uzun olduğundan attack_2 başlamadan zincir reddedilebiliyordu; ayrıca tampon basış timestamp'ini kaybettiği için sınır davranışı kanıtlanamıyordu. Yer sistemi artık klip karelerinden süre türetir, basış zamanını saklar ve cancelFrame noktasında klibi keser. Bitiriş cancel edilemez; zıplama ve kanca recovery'den çıkış davranışı korunur.

Run sekiz karelik yeni kapalı palto klibini kullanır. Run soketleri her karede ölçülür; görünmeyen ön el için en yakın kol ucu kullanılır. Kanca soketleri yeni teslimin ölçüm tablosundaki piksel merkezi koordinatlarını ve (48,96) pivotunu korur. Nişan çizgisi `hook_hand` noktasından çıkar.
