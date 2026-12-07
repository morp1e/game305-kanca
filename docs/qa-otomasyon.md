# Kilise duman testleri

`tools/qa-smoke.sh` yalnız Unity Test Framework `Smoke` kategorisini EditMode ve PlayMode'da çalıştırır. Her koşu için XML ve Unity logu `/private/tmp/game305-qa-smoke/runner/` altına yazar; toplam, geçen, kalan, atlanan ve kararsız test sayılarını terminale basar. Çalıştırmadan önce üç Unity slotundan birini kilitler, doluysa 60 saniyede bir dener ve çıkışta slotu bırakır.

`Sandbox_QA` fabrikası `Main Camera` referansını PlayerRig'in kanca, kılıç ve kol nişan bileşenlerine bağlar.

PlayMode test kurulumundaki yedek AudioListener yalnız geçici test sahnesinde gereklidir. Gerçek sahne etkin bir AudioListener içerdiğinde yedek devre dışı kalır; bu kurulum sahne listener'ını doğrulayan testlerin sonucunu değiştirmez.

## Ölçümler

- `SmokeFactoryTests` Title, Level_01 ve End sahnelerinin varlığını, build listesinde etkinliğini ve SceneCatalog sırasını kontrol eder.
- Gerçek Level_01 açılır. Her sahne checkpoint'inde oyuncu yakınına taşınır ve iki saniye beklenir. Ölüm, zemin teması, killHeight ve kamera merkezinin LevelBounds 2D poligonu içinde kalması doğrulanır.
- Play modunda Ground Tilemap'in dolu karo sprite'ları ve CompositeCollider2D shapeCount değeri kontrol edilir. İkinci PlayMode kontrolü aynı koşulu tekrar sınar. Domain reload kapalı koşuyu almak için Edit > Project Settings > Editor > Enter Play Mode Options içinde Enter Play Mode Options'ı açıp Reload Domain'i kapatarak `tools/qa-smoke.sh` çalıştırın. Bu worktree'de seçenek etkindir ve `m_EnterPlayModeOptions: 1` ile domain reload kapalıdır. Betik editörün ayarını değiştirmez.
- Walker, Spitter, Flyer ve Brute gerçek bölüm örneklerinin her biri oyuncu yakınına getirilir. Oyuncu hareketsizken beş saniye çalıştırılır; nesnenin etkin kalması ve Console'da hata/exception oluşmaması aranır.
- Oyuncu boss arena merkezine taşınır. Arena'nın kendiliğinden başlatması, boss'un en geç on saniyede Active saldırı durumuna girmesi ve oyuncu ölünce arena/boss'un Dormant duruma dönmesi kontrol edilir.
- Title sahnesinden SceneFlow ile Level_01 yüklenir; GameWon olayı End sahnesine geçişi tetikler.
- Beş bölüm x konumunda parallax arka plan katmanlarının renderer dikey sınırları kamera görünümünü kaplamalıdır. Dikey kapsama kontrolü `[Category("KnownIssue")]` ile ayrı tutulur; Smoke-only betiği bunu çalıştırmaz. Ayrı koşu beş noktada 23 açık sınır buldu.
- Level_01 akışında 300 ardışık kare için `Time.unscaledDeltaTime` ortalaması milisaniye cinsinden `SMOKE_PERF` satırına yazılır. `-batchmode -nographics` görüntü üretmediği ve makine yüküne göre kare hızını sınırlamadığı için bu sayı performans kabul eşiği değildir; yalnız koşu kaydıdır. Karşılaştırılabilir performans tabanı hedef makinede Graphics açık koşudan alınmalıdır.

## Bulguların anlamı

- Checkpoint'te ölüm, zemine oturmama veya killHeight altına inme; spawn, fizik temas veya ölüm yüksekliği sözleşmesini çürütür.
- Boş sprite veya sıfır composite şekli; Play modu tema karo yenilemesinin veya Tilemap collider üretiminin sağlam olduğu iddiasını çürütür.
- Tür örneğinin bulunmaması, devre dışı kalması veya Console hatası; ilgili düşmanın sahne kurulumunun/uyanışının çalıştığı iddiasını çürütür. Bu beş saniyelik kontrol bütün saldırı seçimlerini veya tüm animasyonları kapsamaz.
- Arena'nın başlamaması, Active saldırıya geçmemesi ya da ölümle sıfırlanmaması boss döngüsü iddiasını çürütür. Ölüm sinyali oyuncu sağlık bileşeninden verilir.
- Title, Level_01 veya End sahnesine geçememek SceneCatalog/SceneFlow akışını çürütür.
- Beş örnekten herhangi birinde katmanın üst ya da alt renderer sınırının kamera görünümünü kapatmaması dikey arka plan devamlılığı iddiasını çürütür. Şu an beş noktanın tümünde en az bir katmanın alt veya üst sınırı açıkta kalıyor.
- 300 kare ortalaması bir kayıt değeridir; batchmode/nographics performans metriği olarak yorumlanmamalıdır.

## Sınırlar ve entegrasyon

Duman testleri oyun kodunu değiştirmez ve sahne/asset üretmez. Yeni EditMode menü girdisi `Tools/Necrosword/Content/QA/Duman Testi Girdilerini Denetle` gerekli sahne ve katalog girdilerini kontrol eder. İçerik hattına bağlanması için `ContentPipeline` içine `Step("QA duman testi girdileri", SmokeFactory.BuildAll);` çağrısı eklenebilir; bu repo lane'inde ortak dosya sınırı nedeniyle değişiklik yapılmadı. Testler gerçek görüntü karşılaştırması yapmaz. Batchmode'da domain reload ayarı editörün Enter Play Mode Options yapılandırmasından gelir; varsayılan yapılandırma açık değilse no-domain-reload davranışı sınanmış sayılmaz.
