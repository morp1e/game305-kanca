# Stüdyo Araçları

## Görsel kanıt alma

Diğer lane'ler Unity editörünü açmadan varsayılan çekim listesini tek komutla çalıştırabilir:

```sh
tools/capture.sh tools/qa-shots.json /tmp/kilise-qa-shots
```

Betik proje sürümündeki Unity'yi `-batchmode -force-metal` ile açar. `-nographics` kullanmaz. Başlatmadan önce `/private/tmp/game305-unity-slot1`, `slot2`, `slot3` dizinlerinden boş olan ilkini `mkdir` ile kilitler. Üçü doluysa 60 saniye bekleyip yeniden dener. Unity çıkınca, hata durumunda da, kilidi `rmdir` ile bırakır.

Her çekim için `<id>.png` (480×270) ve `<id>_4x.png` (1920×1080) yazılır. PNG'ler çıktı dizinine, Unity günlüğü `capture-<zaman>.log` adına gider. Çekim sahneleri bellekte açılır ve kapatılır; var olan sahne dosyaları kaydedilmez.

## Çekim tanımı ve sahne hazırlığı

`tools/qa-shots.json`, `shots` dizisi içinde şu alanları kullanır:

- `id`: PNG dosya adı için küçük harf, sayı, alt çizgi ve tireden oluşan benzersiz kimlik.
- `scene`: Unity sahnesinin proje içi yolu.
- `playerPos`: `PlayerMotor` dünya konumu `[x, y]`.
- `cameraFollowsPlayer`: doğruysa kamera oyuncuyu izler; yanlışsa kamera bu çekimin `playerPos` noktasında sabit kalır.
- `steps`: editör önizlemesinde ilerletilecek fizik adımı sayısı.
- `notes`: sahneyi ve görüntüyü açıklayan kısa not.

Görsel başlatmaların doğru görünmesi için betik her çekimde `EditorApplication.EnterPlaymode` çağırır. Oyuncu sahne açılırken yerleştirilip Play Mode'a girişte tekrar sabitlenir; en az iki fizik adımı ve `steps` alanındaki kadar adım ilerledikten sonra görüntü alınır. Cinemachine normal güncelleme döngüsünde kamera sınırlandırıcısını uygular ve parallax kamera bildirimi ile `LateUpdate` çalışır. Çekilen sahne diske kaydedilmez. `yakın plan` notu kamerayı 6,5 birim yüksekliğe alır ve Pixel Perfect bileşenini o çekimde kapatır. `geniş genel görünüm` notu 32 birimlik kadraj kullanır. `oyuncuyu gizle` notu yalnız o karede oyuncu SpriteRenderer bileşenlerini gizler. `Kalkanlı Ağır` notu, prefab sahnede yoksa boss'u bellekte çekim için doğurur.

Bu önizleme yöntemi statik yerleşim ve görünürlük kontrolü içindir. Bir kanıtın oyun `Awake`, `Update` veya `FixedUpdate` davranışına bağlı olması halinde bu araca yeni bir önizleme kancası eklemek gerekir; `EnterPlaymode` batch akışı bu sürümde denenmedi.

## Sandbox_QA

`Tools/QA/Sandbox QA Kur` menüsü `Sandbox_QA` sahnesini editör koduyla üretir. Oyuncu merkezde, düşmanlar ve Kalkanlı Ağır aynı zeminde; taş, demir, ahşap, Heavy ve Light hedefleri; iki manken; kırılabilir duvar; çöken blok; kilise karo örnekleri ve üç arka plan katmanı birlikte yer alır. Üretim mevcut prefab, tema karosu ve arka plan dosyalarını kullanır, yeni prefab veya ScriptableObject yazmaz.

Varsayılan çekim listesi `Level_01` başlangıç, nef, kripta, kule üst geçidi, Kalkanlı Ağır'ın görünür olduğu boss alanı, Brute karşılaşması, `Sandbox_Dev` genel görünümü, `Sandbox_QA` genel görünümü ve dört yakın plan içerir.

## İçerik kurulumuna bağlama

İçerik entegrasyonunu yapan kişi isterse `Assets/_Project/Scripts/Editor/Build/ContentPipeline.cs` içinde `HeavyBossFactory.BuildAll` adımından sonra şu çağrıyı ekleyebilir:

```csharp
Step("QA Sandbox", SandboxQaFactory.Build);
```

Bu lane ortak `ContentPipeline.cs` dosyasını değiştirmedi. Fabrika menüden veya `Game.Editor.QA.SandboxQaFactory.Build` editör metodundan ayrıca çalıştırılabilir.
