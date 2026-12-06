# John v2 görsel entegrasyonu

## Atlas ve pivot

Kaynak teslimler `Assets/_Project/Art/Characters/John/v2/source/` altında saklanır. `JohnV2VisualSetFactory` bu PNG şeritlerini 96x96 hücreli `john-v2-sheet.png` atlasına yerleştirir ve `JohnVisualSet_v2.asset` animasyon setini üretir. Ölçek 1, PPU 16, Point filtreleme ve sıkıştırmasız import kullanılır.

Ölçüm tablolarındaki koordinatlar sol üstteki piksel merkezini başlangıç alır. Ayak pikseli y=95 olduğunda Unity pivotunun alt kenardan piksel merkezine mesafesi 0.5 px olur. Normalize pivot bu nedenle `(0.5, 0.5/96)` yani `(0.5, 0.00520833)` değeridir. Bel kalça sütunu hücre içinde x=48'dir.

Eski 64x64 John hücreleri yeni atlasın son 41 hücresine ölçeklemeden kopyalanır. Her hücre 96x96 tuvalin ortasına konur; eski `Player.asset` sprite'larındaki alt kenar pivotunu aynen korumak için bu hücreler sidecar'da `(0.5, 0)` pivot alır. Böylece eski saldırı ve kanca pozları eski dünya boyu ve ayak hizasında kalır. Yeni karelerin pivotu `(0.5, 0.5/96)` olur.

## Klipler

Yeni çizim setinde `idle` 6, `run_start` 2, `run` 6, `jump` 3, `fall` 2, `land` 2, `wall_slide` 4, `hurt` 3, `death` 7 karedir. Idle 8 fps (125 ms), diğerleri 12 fps'tir. Run klibi ikinci karesinde ölçülen ayak satırı y=92 olan havadaki poza sahiptir; diğer koşu kareleri y=95'tir. Duvar kayma karelerinde ayak satırı y=93'tür.

Henüz çizilmeyen `attack_1`, `attack_2`, `attack_3`, `air_attack`, `pull_hold`, `pull` ve kanca uçuşu `air` klipleri eski kareleri kullanır. `pull_release` de var olan davranışın sürmesi için eski kareyi kullanır. Yeni teslim geldiğinde fabrikadaki kaynak haritasına şerit ve klip ölçüsü eklenip set yeniden üretilir.

Eski set `Assets/_Project/Data/Visual/Player.asset`, yeni set `Assets/_Project/Data/Visual/JohnVisualSet_v2.asset` konumundadır. Player prefabındaki `SpriteAnimPlayer.set` alanı set seçicisidir. Yeni soket ölçümleri tamamlanmadan prefabı yeni sete geçirmek güvenli değildir: yeni teslimde shoulder ve hook_hand ölçüm tablosu bulunmuyor. Şu an yalnız run tablosunda `sword_grip` ölçümleri var. Yeni soket JSON'u ve opak piksel doğrulaması hazırlandıktan sonra prefab alanı `JohnVisualSet_v2` olarak seçilebilir; geri dönüş için tekrar `Player.asset` seçilir.
