# Anlatı ve Kılıç Replikleri

## Kilise girişi

`StoryDirector`, `Resources/Story/ChurchStory` verisini bulursa sahne yüklemelerini izler. Başlıktan `Level_01` yüklenince dört kısa kart açılır. Canvas ekranın üstünde koyu yarı saydam bir katman kurar; bölüm görünür kalır. Enter veya Boşluk metni tamamlar ve sonraki karta geçer. Metin tamamlanmışsa aynı tuş ilerletir. Esc tüm kartları kapatır ve kart açılmadan önceki zaman ölçeğini geri yükler. Kart sırasında oyun zamanı durur, yazı animasyonu gerçek zamanla ilerler.

Başlangıç: John, 17. yüzyıl Roma'sında rahip ve tarih öğretmenidir. Lazzaro ile askerleri onu kaçırıp mağaradaki eski kapıyı açmaya zorlar; Lazzaro içeriden bir şey alır. John kaçar ve kiliseye sığınır. Yanındaki yaşayan etten kılıç Nero, eski bir Roma askeriydi ve John'la konuşur. Kanca, John'un diğer aracıdır.

Boss yenilgi kartları `End` sahnesi açılınca görünür. Bu kartlar mevcut `Event_BossDefeated` ve `Event_GameWon` kanallarına bağlıdır. `Event_BossFightStarted` ve `Event_BossHealth`, boss girişi ve ikinci evre için kullanılır. StoryDirector oyun olaylarına yeni kanal eklemez.

## Replik seçimi

`SwordVoice` olayları `LineSelector` ile repliklere, `DialogueLinePresenter` ile HUD sunumuna bağlar. Dünya TMP/balon oluşturmaz. HUD'daki portresiz Nero altyazısı repliği ve önceliği alır; düşük öncelik aktif satırı kesmez, eşit veya yüksek öncelik değiştirir. Tek seferlik hikâye olayları global beklemeyi aşabilir, ama ekrandaki eşit veya yüksek öncelikli satır sürerken atılır. Oyun zamanı ilerlemediğinde barın gösterim ve fade süresi de durur.

Global bekleme 6 saniyedir. HitLanded/SwingMissed ortak savaş grubu olarak 20 saniye, Stick/ChainLaunch/Miss ortak kanca grubu olarak 30 saniye bekler. Grup alanı eski asset'te yoksa `None` varsayılır; fabrika mevcut asset'i günceller. Ölüm 45 saniye, dirilme yüzde 35 şans ve 60 saniye, idle 45 saniye hareketsizlik ve 90 saniye cue beklemesi kullanır. Kalkan ipucu 20 saniye ve bölüm başına 3 replik sınırını korur.

Story cue öncelikleri: boss yenilgisi 100, ikinci evre 90, boss girişi 80, Brute/Banshee/kan müridi 30, ilk başarılı kanca fırlaması 25, kırılabilir duvar 20. Kanca, duvar ve düşman ilk karşılaşmaları bir kez çalışır. Düşman türü şu an nesne veya animasyon seti adında `brute`, `banshee`, `acolyte`, `blood` ya da `kan-muridi` aranarak tanınır; içerik adları değişirse bu eşleşme de güncellenmelidir.

`LineSelector` ve `StoryFlowMath` saf karar mantığını taşır. Yeni replik verisi elle `.asset` dosyasına yazılmaz.

## Fabrika ve bağlantı

Unity menüsünden **Tools > Kanca > Anlati Verisini Kur** çalıştırılır. Fabrika `SwordLines.asset` ve `Resources/Story/ChurchStory.asset` dosyalarını Unity API ile oluşturur/günceller. Altyazı ve tabelalar Jersey 10 statik hinted raster atlasını, 480x270 sanal tasarım pikselinde 18,667 px font boyutunu kullanır. Atlas 56 px örnekleme boyutunda, Point filtreli ve mipmapsizdir. Ölçüler, süre ve grup beklemeleri `SwordLines.asset` içindeki ayarlardadır. İçerik hattında çağrı zaten kayıtlıdır:

```csharp
Step("Anlatı verisi", StoryDataFactory.BuildStoryData);
```

`ContentPipeline.cs` sonunda TMP font rolleri ve 480x270 UI ölçeği sahne/prefab içeriklerine uygulanır.

Kart canvas'ı StoryDirector tarafından runtime'da oluşturulur. Intro `Level_01` yüklendikten hemen sonra gösterilir, bu nedenle kartı atlamak bölümde kalır ve oyuncu doğrudan oynayabilir. QA ve ekran çekimi için `-qa*` komut satırı bayrakları veya `-runTests` kartı atlar; oyuncu sürümü normal giriş kartlarını gösterir. `story.introSeen` PlayerPrefs anahtarı sıfırdan farklıysa kart atlanır.
