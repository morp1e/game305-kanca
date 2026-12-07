# Düşman AI v2

## Ortak durum makinesi

`EnemyBrain` tek durum sahibidir. Alt sınıflar yalnız `ChangeState(next, reason)` yolunu kullanır. `EnemyMath.CanTransition` arketip tablosunu uygular, reddedilen geçiş Editor'da hata verir. Hurt, Stunned, Pulled ve Dead her durumdan girilebilir. Geçiş tamponu son 16 kaydı durum, neden ve zamanla tutar. Durum giriş ve çıkış bildirimleri ortak geçiş kapısında çalışır.

Walker, Brute, Flyer ve Spitter ortak durum makinesi ile algıyı kullanır. Walker ve Brute ortak devriye, arama ve eve dönüş akışını kullanır; Flyer uçan hareket yolunu koruyarak ortak Search ve Return kancalarını collider Cast üzerinden uygular. Spitter ortak algıya ve FSM'ye sonraki pakette bağlanacaktır.

### Flyer

Flyer ortak `EnemyPerception` görüş hattı ve durum makinesini kullanır. Telegraph başladığında görülen oyuncu konumunu kilitler, 0,35 saniye hazırlıkta kalır ve dalış sırasında hedefi güncellemez. Temas hasarı yalnız Attack durumunda açıktır; bu hafif düşman bir saldırı jetonu kullanır. Dalış sonrası Recover süresi bitince Home'a değil Chase durumuna geçer. Chase oyuncunun üst yanındaki tanımlı noktaya yumuşak hareket eder, orada saldırı jetonu ve cooldown hazırsa yeniden Telegraph başlatır.

Süzülme, dalış, Recover, takip, Search ve Return hareketi Flyer collider'ının `groundLayers` üzerindeki Cast sonucu ile sınırlandırılır. Engelli takip hedefinde Flyer tanımlı yan ve üst alternatifleri dener, hepsi engelliyse takılma süresinden sonra Search'e geçer. Search son konuma Cast ile ulaşamıyorsa Flyer engel gözcüsü süre dolunca Return'a geçirir. Takip noktası tarafı bir saniyeden sık değişmez ve oyuncu geçişinde histerezis kullanır. Görüş `memoryDuration` süresince kaybolursa son görülen konumda Search başlar, arama bitince Return/Home gelir; oyuncu `leashDistance` dışına çıkarsa Return başlar. Bu iki durum dışında Flyer Home'a dönmez. Flyer Return hedefi patrol segmenti değil, Home noktasının X ve Y koordinatlarıdır. Nöbetçi Flyer yerinde kalır, varsayılan yöne bakar ve animasyon setindeki idle klibini, yoksa fly klibini kullanır. Return gözcüsü süre dolunca Return durumunda hızı sıfırlar ve Flyer engelin önünde yerinde süzülür.

## Devriye ve eve dönüş

`PatrolController`, doğuşta ve eve dönüşte home çevresindeki yatay aralığı gerçek zemin ve duvar sorgularıyla ölçer. Açık alanı `patrolRange` ile sınırlar. Segment `minPatrolSegment` altındaysa düşman nöbetçi olur ve varsayılan yöne bakarak idle kalır. Uç hedefe varınca veya yeni engel çıkınca hedef diğer uç olur. İki yön kapalıysa `reprobeInterval` ile yeniden ölçer.

Kovalama sonrasında hedef hafızası `memoryDuration` boyunca korunur. Search son görülen konuma yürür; arama bittiğinde Return segment üzerindeki en yakın noktaya gider. Leash aşıldığında da Return başlar. Home platformuna dönüş yolu kapalıysa bulunduğu yerde yeni home ve devriye segmenti kurulur.

Return sırasında algı sürer. Return başladıktan sonra `reengageCooldown` dolmadan Chase'e geçilmez. Chase, `stuckTime` boyunca `stuckMinProgress` kadar yatay ilerleme göremezse Search'e geçer. Bu sayaç yalnız yatay konum ilerlemesini ölçer.

Yer değiştirme tabanlı dönüş kilidi tamamen kaldırıldı. `minTravelBetweenTurns`, `lastPatrolTurnX` ve benzeri sayaçlar kullanılmaz.

## Algı ve veri

`EnemyPerception` görüş hattı, serileştirilmiş `groundLayers`, öndeki `detectionRadius`, arkadaki `rearDetectionRadius`, `reactionDelay`, `loseTargetRadius`, `loseGrace` ve `memoryDuration` alanlarını kullanır. `EnemyDefinition.OnValidate` eşiklerin çapraz tutarlılığını sağlar. Sonda mesafeleri, segment eşiği ve varış toleransı aynı tanımdadır.

Walker arkadan 4 birim içinde görüş hattı açık oyuncuyu fark eder; diğer düşmanların arka algı değeri kendi asset ayarında kalır. `EnemyDefinition.schemaVersion` asset içinde şema sürümünü tutar. Editör factory'si v0->v1 ortak AI başlangıç alanlarını ve Flyer'ın 14 birim leash varsayılanını, v1->v2 Flyer takip alanlarını, v2->v3 Flyer Cast ve Return güvenlik alanlarını taşır. Her adım yalnız kendi eklediği alanları başlatır; ayarlanmış asset değerlerini korur. Göç etiketleri durum kaynağı değildir ve factory eski göç etiketlerini temizler.

`Tools/Necrosword/Content/Dusman AI v2 Ayarlarini Yaz` editör factory metodu tanımları serializer üzerinden günceller. `EnemyDebugSettings` Scene görünümündeki devriye segmenti, uçlar, sondalar, algı yarıçapı ve görüş hattı, hafıza konumu, Return hedefi ve durum etiketini açıp kapatır. Bu çizim kodunda statik önbellek yoktur.

## Korunan savaş sözleşmeleri

- Saldırı jetonu sahne başına iki ve FIFO sıradadır.
- Jeton havuzu iki ağırlık birimidir. Walker, Flyer ve Spitter birer; Brute iki jeton kullanır. Wait sırasındaki düşman hedefle tercih edilen mesafeyi korur.
- Hurt, Stunned, Pulled ve Dead saldırı jetonunu bırakır. Brute kesilince kare olayı isabet kilidi temizlenir.
- Brute oyuncu arkasına geçince `turnAroundDelay` kadar bekler. Bu gecikmede yeni taraftan gelen isabet kalkanla bloklanmaz.
- Telegraph süreleri Walker 0,4 s, Flyer 0,35 s, Spitter 0,5 s ve Brute 0,6 s değerlerinde kalır.
- Brute saldırı yönü Telegraph başında kilitlenir. Kare olayı ve yedek zamanlama tek isabet kilidini korur.
- ShieldMath, Shield görsel çıpası, kanca Pull/Pulled ve yalnız aktif penceredeki temas hasarı korunur.
- Duran düşman idle oynar.

## Spitter

Spitter ortak `EnemyPerception` görüş hattını kullanır. Hedef yakındaysa `Flee` durumuna geçer, oyuncuya bakmayı korur ve tanımdaki `retreatSpeed` hızıyla geriye yürür. Kenar veya duvar kaçışı kapatırsa tek saf karar güvenli Blink, itme+atış veya yerinde atış seçer. Blink yalnız güvenli iniş ve hazır soğuma varsa başlar. `Wait` sırasında kaçış hareketi yapılmaz.

Patrol, Search ve Return ortak `PatrolController` segmentini kullanır. Telegraph 0,5 saniyedir; varsayılan saldırı üç mermi ve 16 derece yaydır. Atış sayısı, yay açısı, mermi çıkış uzaklığı, blink iniş boşluğu ve itme yön bileşeni `EnemyDef_Spitter` üzerinde ayarlanır. Projectile zemin katman maskesini kendi tanımında saklar; fabrika Spitter tanımındaki maskeyi aktarır. Her mermi kılıçtan sektirilebilir; saldırı aralığı `EnemyDef_Spitter.attackCooldown` alanındadır ve jeton maliyeti bir düşman sahibidir.

PlayMode kapsamı gerçek `Spitter.prefab` örneğiyle düz zemin, duvar, kenar, dar platform, yakın hedef ve görüşü kesen duvar yerleşimlerini; yön kararlılığı, düşme, gömülme ve kalıcı kilit denetimlerini içerir.

## İçerik üretim hattı

Bu lane `ContentPipeline` sırasını değiştirmez. Lider, normal düşman içerik üretiminden sonra aşağıdaki çağrıyı ekleyebilir:

```csharp
EnemyAiPolishFactory.BuildAll();
```

## Doğrulama

EditMode geçiş tablosunu ve saf kararları sınar. PlayMode gerçek Walker, Brute ve Flyer prefablarını, klonlanmış tanımları ve Unity fizik motorunu kullanarak segment, nöbetçi, algı, Search, Return, engel ve savaş sözleşmelerini doğrular. Test sırasında paylaşılan EnemyDefinition asset'i değiştirilmez.
