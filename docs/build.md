# Build ve yayın

## Komut

macOS Apple Silicon veya itch.io WebGL build'i proje kökünden alınır:

```sh
tools/build-mac.sh mac
tools/build-mac.sh webgl
```

Komut Unity batchmode çalıştırır. Build Settings listesinden yalnız etkin `Title`, `Level_01`, `End` sahnelerini bu sırayla alır. Üç sahnenin Build Settings'te etkin ve aynı sırada olması gerekir. Çıktı ve Unity logu `/private/tmp/game305-build/<platform>-<tarih>` altındadır. Build raporunda Unity'nin toplam çıktı baytı ve süresi, komut sonunda da klasör boyutu ve toplam süre yazılır. Unity kilidi `/private/tmp/game305-unity-slot1..3` arasındaki ilk boş dizindir; işlem sonunda serbest bırakılır.

macOS çıktısı yalnız Apple Silicon ARM64 olarak derlenir. Projede Development Build kapalıdır. Build sahneleri dışındaki sandbox sahneleri pakete girmez.

Hareket profili seçicisi ve F1-F5 etiketi yalnız Editor veya Development Build'de etkinleşir. Release build'de seçici `Awake` sırasında kapanır ve etiket üretmez; başlangıç profili Player prefabındaki `Seçilen` tuning asset'inden gelir. Build komutunun `BuildOptions.None` ayarı release davranışını korur.

## WebGL ve itch.io

Proje WebGL sıkıştırmasını Gzip, ilk belleği 64 MiB ve bellek büyüme üst sınırını 2048 MiB olarak ayarlar. Gzip, itch.io'nun [HTML5 sıkıştırma belgelerinde](https://itch.io/docs/creators/html5#compression) desteklenir. Brotli de `.br` dosya uzantısından tanınır ve `Content-Encoding: br` yanıt başlığıyla sunulur; Gzip daha geniş uyumluluk için seçilmiştir. itch.io, bazı sıkıştırılmamış dosya türlerini de CDN'de otomatik Gzip'ler.

`960×540` web tuvali 16:9'dur ve 16 PPU piksel art için 16 piksele tam sayı ölçekler (60×33,75 oyun birimi). 1920×1080 masaüstü çözünürlüğü de ayarlıdır. itch.io gömme görünümü farklı boyutlara uyarlanabilir; yayın sayfasında 16:9 yerleşim ve tam ekran davranışı gözle kontrol edilmelidir.

WebGL build'i modül bulunmazsa başlamaz. Unity Hub'da `Installs > Unity 6000.3.26f1 > Add modules > Web Build Support` kurulmalıdır. Modül kurulunca `tools/build-mac.sh webgl` tekrar çalıştırılır. macOS modülü için Hub'da macOS Build Support gerekir.

itch.io yüklemesi için WebGL klasörünün içeriğini, en üst seviyede `index.html` bulunacak şekilde ZIP'leyin ve oyun türünü HTML Game seçin. Bu repo komutu yalnız build alır; ZIP veya yayın yüklemesi yapmaz.

## Mimari

`Game.Editor.Build.BuildPlayerCommand`, iki Tools menü öğesi ve batchmode `-executeMethod` girişidir. Çıktı yolu ve hedef komut satırından gelir. Sahne listesi açıkça doğrulanır; build hatasında batchmode çıkış kodu sıfır olmaz. `EditorBuildSettings` düzenlenmez. ContentPipeline içerik üretir, player build'i üretim adımı değildir; bu yüzden `ContentPipeline.cs` içine eklenecek çağrı yoktur. Build ayrıca `tools/build-mac.sh` ile çalıştırılır.

## Sürüm notu

Build ortamındaki `ProjectSettings/ProjectVersion.txt` şu anda Unity `6000.3.28f1` bildiriyor. Ekip yönergesi `6000.3.26f1` sabitliyor. Bu değişiklik sürümü yükseltmez veya düşürmez. Script varsayılan olarak projede kayıtlı sürüm yolunu kullanır; 26f1 ile build için önce o editör ve macOS/WebGL modülleri Unity Hub üzerinden kurulmalı, proje de o editörle açılmalıdır.
