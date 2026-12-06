# Nişan sistemi L2

Kanca atışı ve nişan sorgusu, `HookHandTip` noktasından çıkar. Yön `PlayerArmRig` içindeki `HookArm` omuz pivotundan hesaplanır. `HookArm`, arm rig kökündeki çocuk transform adıdır; `HookHandTip` aynı kolun `HandTip` çocuğudur.

Fare modunda hedef ekran işaretçisidir. Gamepad modunda sağ çubuk, `HookAimTuning` içindeki ölçekli radyal ölü bölgeyi ve omuz çevresindeki `aimRadius` çemberini kullanır. Çubuk durunca yön korunur. Fare hareketi ve gamepad girdisi son kullanılan cihazı seçer.

Hedef sorgusu ve gerçek atış oyuncu dışındaki ilk fizik çarpışmasını kullanır. Nişangah oyun kamerasına yansıtılır ve ekran sınırlarında kırpılır. Menzil dışı hedef soluk gösterilir, kanca menzili ucunda ayrı işaret görünür. Nişan yardımı kanca yüzeyleri ve hafif çekilebilir hedefleri koni içinde açı ve mesafe puanıyla sıralar; görüş hattı olmayan hedefleri eler.

Nişan ayarları `HookAimTuning` ScriptableObject'inde saklanır. Oyundayken sistem imleci gizlenir; duraklatmada ve menüden çıkarken görünür olur.
