# Nişan sistemi L2

Kanca atışı, nişan çizgisi ve fizik sorgusu aynı karedeki `HookHandTip` konumundan çıkar. Yön bu kökenden fare işaretçisine veya gamepad çubuk yönüne hesaplanır. `HookArm`, arm rig kökündeki omuz pivotudur; `HookHandTip` aynı kolun `HandTip` çocuğudur ve kare başına soket verisini izler.

Fare modunda hedef ekran işaretçisidir. Gamepad modunda sağ çubuk, `HookAimTuning` içindeki ölçekli radyal ölü bölgeyi ve el kökeni çevresindeki `aimRadius` çemberini kullanır. Çubuk durunca yön korunur. Fare hareketi ve gamepad girdisi son kullanılan cihazı seçer.

Nişan çizgisi ve gerçek atış aynı kanca CircleCast sorgusunu, yarıçapı ve oyuncu katmanı dışındaki engel filtresini kullanır. Çizgi ilk isabette kesilir; isabet yoksa menzil sonuna kadar gider. Nişangah farede işaretçiyi, gamepad'de çizgi ucunu izler ve ekran sınırlarında kırpılır. Menzil dışı hedef soluk gösterilir, kanca menzili ucunda ayrı işaret görünür. Nişan yardımı kanca yüzeyleri ve hafif çekilebilir hedefleri koni içinde açı ve mesafe puanıyla sıralar; görüş hattı olmayan hedefleri eler. Seçilen hedefe çizgi ve atış tam olarak kilitlenir.

Nişan ayarları `HookAimTuning` ScriptableObject'inde saklanır. Oyundayken sistem imleci gizlenir; duraklatmada ve menüden çıkarken görünür olur.
