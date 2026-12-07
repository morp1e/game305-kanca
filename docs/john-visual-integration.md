# John görsel entegrasyonu

## Kaynak ve atlas

Bağlayıcı kaynak standardı `docs/sanat-standartlari.md` v0.7 ve 48 px teslim sözleşmesidir. Kaynak strip, Aseprite dosyası ve ölçü tablosu `Assets/_Project/Art/Characters/John/Current/source/` altında tutulur. `JohnVisualSetFactory`, 96×96 hücreleri 16 PPU, Point filtreleme ve sıkıştırmasız atlas olarak üretir. Yeni çizimlerde pivot yatayda x=48, dikeyde ayak piksel merkezi y=95'tir. Ölçek 1 kalır; ayak y=95 collider tabanına oturur.

Fabrika, `Player` ve `PlayerRig` prefablarındaki `SpriteAnimPlayer.set` alanını `JohnVisualSet` yapar, yeni soket setini animasyon/kol rig'ine bağlar. Geri dönüş için aynı prefab alanlarına `Assets/_Project/Data/Visual/Player.asset` atanır. Prefab yazımı Unity Prefab API üzerinden yapılır.

Tam içerik hattı oyuncu prefablarını ve eski soket asset'ini yeniden ürettiği için, hattın son adımı mevcut `JohnVisualSet` ve `JohnCurrentSpriteSockets` asset'lerini `Player` ve `PlayerRig` prefablarına tekrar bağlar. Böylece CI içerik üretiminden sonra da 48 px John animasyonları ve soketleri çalışır.

## Klipler

John'un kaynak çizimleri `Assets/_Project/Art/Characters/John/Current/source/` altında kalır. Kare sayısı ve görsel pivotlar korunur; saldırı zamanlaması `AttackDefinition.frameDurationsMs` içinde tutulur. Her saldırının HIT karesi, startup, tek karelik active ve recovery sürelerini belirler. Hitbox tek eksenlere hizalı kutudur; sağ bakışa göre offset sola bakışta X ekseninde aynalanır.

| Klip | Kare | Döngü | Kaynak |
|---|---:|---|---|
| attack_1 | 8 | hayır | teslim attack_1 |
| attack_2 | 4 | hayır | teslim attack_2 |
| attack_3 | 8 | hayır | teslim attack_3 |
| air_attack | 7 | hayır | korunmuş geçici attack_1 v1 |

| Saldırı | HIT karesi | Toplam (ms) | Startup | Active | Recovery | Offset / size |
|---|---:|---:|---:|---:|---:|---|
| attack_1 | 4 | 360 | 120 | 70 | 170 | (1.0, 0.9) / (1.8, 1.3) |
| attack_2 | 1 | 340 | 0 | 80 | 260 | (1.0, 0.9) / (1.8, 1.3) |
| attack_3 | 5 | 480 | 160 | 80 | 240 | (1.15, 0.9) / (2.2, 1.6) |
| air_attack | 4 | 320 | 165 | 40 | 115 | (1.0, 0.8) / (1.8, 1.2) |
| attack_up | 4 | 340 | 120 | 70 | 150 | (0.2, 2.3) / (1.4, 1.6) |
| attack_pogo | 4 | 300 | 120 | 40 | 140 | (0, -0.6) / (1.2, 1.2) |

Kare süreleri veri olarak Inspector'dan ayarlanır. AttackDefinition Inspector toplam/faz sürelerini özetler ve Preview character üstünde kutuyu Scene view'da gösterir. Savuruş efekti ve sesi aktif pencerenin ilk fizik adımında başlar; hitstop sırasında efekt donuk kalır.

## Soketler

Yeni atlas kare indeksleri `SpriteSockets.json` ve `JohnCurrentSpriteSockets.asset` içinde saklanır. Her kare shoulder, hook_hand, sword_grip ve çizim eğimi taşır. Saldırı karelerinde buna `swordAngleDegrees`, kaynak işareti ve ayak satırı eklenir. `AttackSockets.json` ölçülen soketleri ve açıları taşır; tahmini açılar `authored=true` olur. `hook_hand` doğuya bakarken kamera tarafındaki sol ele, `sword_grip` sağ eldeki kabzaya hizalanır. Kılıç açısı ve kabza konumu aynı atlas karesinden okunur. Sola bakarken açı `180° - açı` olarak aynalanır. `air_attack` v1 kareleri ve soketleri atlasın 61-67 aralığında korunur.

| Klip | f1 | f2 | f3 | f4 | f5 | f6 | f7 | f8 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| attack_1 | −150.3 M | −148.0 M | −153.4 M | +123.6 A | +40.6 M | +53.1 M | +53.1 A | +53.1 A |
| attack_2 | +45.0 A | +9.5 M | +9.5 A | +9.5 A | | | | |
| attack_3 | −154.7 M | −149.7 M | −161.6 M | +54.5 M | +90.0 M | +104.0 M | −27.8 M | −10.8 M |

M ölçülmüş, A authored tasarım açısıdır. Ölçümlerin tamamı tek yönde monoton bir iz oluşturmaz: attack_1 f5→f6 ve attack_3 f7→f8 en kısa yayda yön değiştirir. Monotonluk doğrulaması HIT çevresindeki etkin vuruş yayı için yapılır: attack_1 f3→f5 azalan, attack_2 f1→f2 azalan, attack_3 f4→f6 artan en kısa yaydır. Ölçülmüş takip pozları kaynak verisi olarak korunur.

Kılıç görseli her saldırı karesinin ölçülmüş soket ve açı verisini izlemeye devam eder. Saldırı animasyonu AttackDefinition içindeki kare süreleriyle adım adım sürülür.

## Kombo zinciri

Kombo iptali aktif HIT penceresi bittikten sonra açılır. AttackDefinition kare süreleri başlangıç, vuruş ve toparlanmayı belirler; saldırı başına global playbackSpeed yoktur. Saldırı başlangıcında omuz pivotundan mevcut fare/gamepad nişan açısı alınır ve saldırı bitene kadar sabitlenir. `aimConeDegrees` yatay yan saldırı dilimini, `aimCenterAngleDegrees` yukarı/pogo dilimini tanımlar; tek kutu pivot/radius ile konumlanıp aim açısına döner.

Run sekiz karelik yeni kapalı palto klibini kullanır. Run soketleri her karede ölçülür; görünmeyen ön el için en yakın kol ucu kullanılır. Kanca soketleri yeni teslimin ölçüm tablosundaki piksel merkezi koordinatlarını ve (48,96) pivotunu korur. Nişan çizgisi `hook_hand` noktasından çıkar.
