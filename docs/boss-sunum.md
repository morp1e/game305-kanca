# Kalkanlı Ağır sunumu

Kalkanlı Ağır arenası `BossPresentation` ile giriş, ikinci evre ve yenilgi anlarını sunar. `BossPresentationFactory.BuildAll` arena prefabına `BossPresentation` bileşenini ekler ve boss olay kanallarını bağlar. İçerik kurulumu için `HeavyBossFactory.BuildAll` sonrasında ContentPipeline'a `Step("Boss sunumu", BossPresentationFactory.BuildAll);` satırı eklenmelidir.

## Giriş

Arena giriş olayında oyuncunun `PlayerMotor.ExternalControl` değeri kısa süre açık kalır. Kamera boss'a doğru kayar ve yaklaşır; ekranda “KALKANLI AĞIR” ve “Kilisenin Muhafızı” görünür. Boss kalkan darbesi sesi ve kamera travması oynatır, sonra kamera ile kontrol eski durumuna döner. Klavye tuşuna basmak sunumu atlar. Oyuncunun `story.introSeen` değeri varsa veya işlem `-qa`, `-runTests` ya da batch test bağlamındaysa giriş atlanır.

## Evre ve yenilgi

Boss can olayı ikinci evre eşiğinin altına ilk kez indiğinde `Event_BossPhaseRoar` yükseltilir. Ses katmanı kükreme klibini bu olaya bağlayabilir. Normal efekt ayarında kısa kırmızı flaş oynar. `fx.reduced` açıkken flaş kapalıdır.

Yenilgi olayı yavaş çekim, kısa beyaz flaş, boss konumunda parçacık saçılması ve “MUHAFIZ DÜŞTÜ” kartını gösterir. `fx.reduced` açıkken yavaş çekim, flaş ve parçacık saçılması kapalıdır. Yeniden doğma sunum durumunu ve zamanı sıfırlar. Kart ve flaş HUD can çubuğuna dokunmadan ayrı overlay Canvas'ta çizilir.

## Doğrulama

`BossPresentationMathTests` evre eşiği ve QA atlama kararını EditMode'da doğrular. Görsel kanıtı `tools/capture.sh` ile alın. QA çekim süreci batch bağlamında giriş sunumunu atladığı için intro karesi için oyun oturumunda arena girişini başlatmak, yenilgi karesi için boss'u yenmek gerekir.
