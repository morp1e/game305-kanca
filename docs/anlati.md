# Anlatı ve Kılıç Replikleri

## Kilise girişi

`StoryDirector`, `Resources/Story/ChurchStory` verisini bulursa sahne yüklemelerini izler. Başlıktan `Level_01` yüklenince dört kısa kart açılır. Canvas ekranın üstünde koyu yarı saydam bir katman kurar; bölüm görünür kalır. Enter veya Boşluk metni tamamlar ve sonraki karta geçer. Metin tamamlanmışsa aynı tuş ilerletir. Esc tüm kartları kapatır ve kart açılmadan önceki zaman ölçeğini geri yükler. Kart sırasında oyun zamanı durur, yazı animasyonu gerçek zamanla ilerler.

Başlangıç: John, 17. yüzyıl Roma'sında rahip ve tarih öğretmenidir. Lazzaro ile askerleri onu kaçırıp mağaradaki eski kapıyı açmaya zorlar; Lazzaro içeriden bir şey alır. John kaçar ve kiliseye sığınır. Yanındaki yaşayan etten kılıç Nero, eski bir Roma askeriydi ve John'la konuşur. Kanca, John'un diğer aracıdır.

Boss yenilgi kartları `End` sahnesi açılınca görünür. Bu kartlar mevcut `Event_BossDefeated` ve `Event_GameWon` kanallarına bağlıdır. `Event_BossFightStarted` ve `Event_BossHealth`, boss girişi ve ikinci evre için kullanılır. StoryDirector oyun olaylarına yeni kanal eklemez.

## Replik seçimi

`SwordVoice` mevcut kanca, kılıç, ölüm, dirilme ve kalkan blok olaylarını korur. Aynı Unity karesinde kuyruğa alınan replikler arasından en yüksek `CueLines.priority` seçilir. Eşitlikte kuyruğa önce giren kazanır. `globalCooldown` seçilen repliğin ardından uygulanır. `maxRepeats` sıfırsa sınırsızdır; fabrika hikâye ipuçlarını ve boss repliklerini bir kezle sınırlar. Kalkan ipucunun ayrıca bölüm içi sayım ve bekleme sınırı vardır.

Story cue öncelikleri: boss yenilgisi 100, ikinci evre 90, boss girişi 80, Brute/Banshee/kan müridi 30, ilk başarılı kanca fırlaması 25, kırılabilir duvar 20. Kanca, duvar ve düşman ilk karşılaşmaları bir kez çalışır. Düşman türü şu an nesne veya animasyon seti adında `brute`, `banshee`, `acolyte`, `blood` ya da `kan-muridi` aranarak tanınır; içerik adları değişirse bu eşleşme de güncellenmelidir.

`LineSelector` ve `StoryFlowMath` saf karar mantığını taşır. Yeni replik verisi elle `.asset` dosyasına yazılmaz.

## Fabrika ve bağlantı

Unity menüsünden **Tools > Kanca > Anlati Verisini Kur** çalıştırılır. Fabrika `SwordLines.asset` ve `Resources/Story/ChurchStory.asset` dosyalarını Unity API ile oluşturur/günceller. İçerik hattına eklenmesi gereken çağrı:

```csharp
Step("Anlatı verisi", StoryDataFactory.BuildStoryData);
```

Bu çağrıyı ortak `ContentPipeline.cs` dosyasına bölüm lideri ekler. Projede ayrı piksel TMP font asset'i bulunmadığından fabrika mevcut TMP varsayılan fontunu atar. Tasarım piksel fontu sağladığında `StorySequence.pixelFont` üzerinden atanmalıdır.

Kart canvas'ı StoryDirector tarafından runtime'da oluşturulur; UI factory'si veya UI klasörü değiştirilmez. Intro `Level_01` yüklendikten hemen sonra gösterilir, bu nedenle kartı atlamak bölümde kalır ve oyuncu doğrudan oynayabilir. QA ve ekran çekimi için `-qa*` komut satırı bayrakları veya `-runTests` kartı atlar; oyuncu sürümü normal giriş kartlarını gösterir. `story.introSeen` PlayerPrefs anahtarı sıfırdan farklıysa kart atlanır.
