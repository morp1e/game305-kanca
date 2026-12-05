# Düşman AI v2

## Ortak durum makinesi

`EnemyBrain` tek durum sahibidir. Alt sınıflar yalnız `ChangeState(next, reason)` yolunu kullanır. `EnemyMath.CanTransition` arketip tablosunu uygular, reddedilen geçiş Editor'da hata verir. Hurt, Stunned, Pulled ve Dead her durumdan girilebilir. Geçiş tamponu son 16 kaydı durum, neden ve zamanla tutar. Durum giriş ve çıkış bildirimleri ortak geçiş kapısında çalışır.

Walker ve Brute ortak devriye, algı, arama ve eve dönüş akışını kullanır. Flyer ve Spitter mevcut hareket akışlarını korur; sonraki paketlerde ortak algıya ve FSM'ye tamamen bağlanacaklardır.

## Devriye ve eve dönüş

`PatrolController`, doğuşta ve eve dönüşte home çevresindeki yatay aralığı gerçek zemin ve duvar sorgularıyla ölçer. Açık alanı `patrolRange` ile sınırlar. Segment `minPatrolSegment` altındaysa düşman nöbetçi olur ve varsayılan yöne bakarak idle kalır. Uç hedefe varınca veya yeni engel çıkınca hedef diğer uç olur. İki yön kapalıysa `reprobeInterval` ile yeniden ölçer.

Kovalama sonrasında hedef hafızası `memoryDuration` boyunca korunur. Search son görülen konuma yürür; arama bittiğinde Return segment üzerindeki en yakın noktaya gider. Leash aşıldığında da Return başlar. Home platformuna dönüş yolu kapalıysa bulunduğu yerde yeni home ve devriye segmenti kurulur.

Return sırasında algı sürer. Return başladıktan sonra `reengageCooldown` dolmadan Chase'e geçilmez. Chase, `stuckTime` boyunca `stuckMinProgress` kadar yatay ilerleme göremezse Search'e geçer. Bu sayaç yalnız yatay konum ilerlemesini ölçer.

Yer değiştirme tabanlı dönüş kilidi tamamen kaldırıldı. `minTravelBetweenTurns`, `lastPatrolTurnX` ve benzeri sayaçlar kullanılmaz.

## Algı ve veri

`EnemyPerception` görüş hattı, serileştirilmiş `groundLayers`, öndeki `detectionRadius`, arkadaki `rearDetectionRadius`, `reactionDelay`, `loseTargetRadius`, `loseGrace` ve `memoryDuration` alanlarını kullanır. `EnemyDefinition.OnValidate` eşiklerin çapraz tutarlılığını sağlar. Sonda mesafeleri, segment eşiği ve varış toleransı aynı tanımdadır.

`Tools/Kanca/Dusman AI v2 Ayarlarini Yaz` editör factory metodu tanımları serializer üzerinden günceller. `EnemyDebugSettings` Scene görünümündeki devriye segmenti, uçlar, sondalar, algı yarıçapı ve görüş hattı, hafıza konumu, Return hedefi ve durum etiketini açıp kapatır. Bu çizim kodunda statik önbellek yoktur.

## Korunan savaş sözleşmeleri

- Saldırı jetonu sahne başına iki ve FIFO sıradadır.
- Jeton havuzu iki ağırlık birimidir. Walker, Flyer ve Spitter birer; Brute iki jeton kullanır. Wait sırasındaki düşman hedefle tercih edilen mesafeyi korur.
- Hurt, Stunned, Pulled ve Dead saldırı jetonunu bırakır. Brute kesilince kare olayı isabet kilidi temizlenir.
- Brute oyuncu arkasına geçince `turnAroundDelay` kadar bekler. Bu gecikmede yeni taraftan gelen isabet kalkanla bloklanmaz.
- Telegraph süreleri Walker 0,4 s, Flyer 0,35 s, Spitter 0,5 s ve Brute 0,6 s değerlerinde kalır.
- Brute saldırı yönü Telegraph başında kilitlenir. Kare olayı ve yedek zamanlama tek isabet kilidini korur.
- ShieldMath, Shield görsel çıpası, kanca Pull/Pulled ve yalnız aktif penceredeki temas hasarı korunur.
- Duran düşman idle oynar.

## İçerik üretim hattı

Bu lane `ContentPipeline` sırasını değiştirmez. Lider, normal düşman içerik üretiminden sonra aşağıdaki çağrıyı ekleyebilir:

```csharp
EnemyAiPolishFactory.BuildAll();
```

## Doğrulama

EditMode geçiş tablosunu ve saf kararları sınar. PlayMode gerçek Walker ve Brute prefablarını, klonlanmış tanımları ve Unity fizik motorunu kullanarak segment, nöbetçi, algı, Search, Return, engel ve savaş sözleşmelerini doğrular. Test sırasında paylaşılan EnemyDefinition asset'i değiştirilmez.
