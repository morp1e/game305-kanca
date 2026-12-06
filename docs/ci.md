# GitHub Actions CI

## Lisans secret'larini hazirlama

Bu repo Unity Personal lisansi kullanacaksa, once yerel Unity Hub hesabinda lisansi olustur:

1. Unity Hub'da CI'da kullanilacak Unity hesabiyla oturum ac.
2. `Preferences > Licenses > Add > Get a free personal license` adimlariyla Personal lisansini etkinlestir.
3. Hub'in olusturdugu `.ulf` dosyasini bul. macOS'ta yol genellikle `/Library/Application Support/Unity/Unity_lic.ulf` olur.
4. Dosyanin icerigini, Unity hesabinin e-posta adresini ve parolasini asagidaki komutlarla repo Actions secret'larina ekle. Her komut gizli degeri sorunca yalnizca terminal istemine kendin yapistir. Degerleri kaynak dosyaya, shell argumanina veya bu belgeye yazma.

```sh
gh secret set UNITY_LICENSE --repo morp1e/game305-kanca
gh secret set UNITY_EMAIL --repo morp1e/game305-kanca
gh secret set UNITY_PASSWORD --repo morp1e/game305-kanca
```

Gerekli Personal secret'lari: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`. `.ulf` dosyasinin ham icerigi `UNITY_LICENSE` degeridir. Unity Hub'dan lisansi aldiktan sonra Personal lisansinin yerelde kullanilan koltugunu iade etmek icin Hub'dan cikis yap. GameCI lisans veya hesap sirlarini saklamaz; her Unity test/build adiminda etkinlestirme icin kullanir.

## Is akisi

`.github/workflows/unity-ci.yml`, `main`, `kilise-sprint3-int` ve `kanca-gelistirme` dallarina push'ta ve bu dallara acilan pull request'lerde calisir. Yalniz `docs/`, `Sanat/`, `art-reference/` veya `vault/` altindaki degisiklikler Unity CI'yi tetiklemez. Repo dallari icinde gelistirme dali `kanca-gelistirme` oldugu icin bu ad filtrede kullanilir.

Is akisi metadata checkout'undan sonra LFS nesne kimliklerini listeler ve `.git/lfs` cache'ini geri yukler; ikinci checkout LFS'i etkinlestirerek eksik nesneleri indirir. Bu duzen tekrar kosularda LFS indirme bant genisligini azaltir. Unity `Library` cache'i asset, package ve proje ayarlari hash'i ile Unity surumune gore anahtarlanir.

GameCI Test Runner `testMode: all` ile hem EditMode hem PlayMode testlerini calistirir; test raporu her durumda 7 gun saklanan `unity-test-results` artefaktina yuklenir. Testler basariliysa GameCI Builder Ubuntu runner'da `StandaloneLinux64` player build'i alir ve 7 gun saklanan `standalone-linux64` artefaktini olusturur. Build, Build Settings'te etkin sahneleri kullanir. `BuildPlayerCommand` yalniz macOS/WebGL hedeflerini destekliyor; GameCI'nin yerlesik build'i Linux hedefi icin uygundur, bu nedenle koda CI girisi eklenmedi.

`ContentPipeline.BuildAllContent` CI'da cagrilmaz. `README.md` kod veya bolum haritasi degisince icerigin Unity'de uretilmesini soyluyor; `docs/build.md` icerik uretimini player build'inden ayri tutuyor. CI, commit'e eklenmis guncel sahne/prefab/asset'leri test eder. Pipeline'i otomatik calistirmak bircok Unity asset'ini CI checkout'inda degistirip test edilen icerigi farkli hale getirebilir.

Ayni ref icin yeni kosu eskisini iptal eder. Her is Ubuntu'da en fazla 120 dakika calisir. Workflow sadece `main`, `kilise-sprint3-int` ve `kanca-gelistirme` dallarina push alir; pull request hedefleri de bu dallardir.

## Maliyet

GitHub Free private repo icin dahil compute tutari ayda 12 USD'dir. Standart Ubuntu x64 runner dakikasi 0,006 USD oldugundan yalniz Actions kullaniminda bu yaklasik 2.000 Linux runner dakikasina denk gelir. Dakikalar artik sabit bir kota degil, plana dahil dolar tutarindan dusulur; hesabin diger Actions kullanimi da bu tutari paylasir. Her Unity workflow kosusu test ve build'i tek Ubuntu job'inda sirayla yapar. Iki is paralel calistirilmaz; macOS runner kullanilmaz. Unity import/test/build sureleri gercek kullanimdir, bu nedenle aylik kosu sayisini Actions billing ekranindan izleyin.

GitHub Free Git LFS kotasi ayda 10 GiB depolama ve 10 GiB indirme bant genisligidir. Her LFS indirmesi repo sahibinin bant genisliginden sayilir. Warm LFS cache tekrar indirmeyi azaltir, ancak cache miss veya degisen LFS nesneleri indirme yapar. 10 GiB bant genisligi asilir ve odeme yontemi yoksa LFS o fatura doneminin kalani icin kapanir. Actions artefaktlari Free planda 500 MB, Actions cache'i repo basina 10 GB dahil depolama alanindan yararlanir. Build ve test artefaktlari 7 gun sonra silinir.

## Sorun giderme

- `No license found`, aktivasyon veya lisans hatalarinda uc secret adini ve degerlerinin dogru Unity hesabina ait oldugunu kontrol et. `UNITY_LICENSE`, `.ulf` dosyasinin dosya adi degil icerigidir.
- Unity surum hatasinda `ProjectSettings/ProjectVersion.txt` dosyasinin `6000.3.28f1` oldugunu ve o surumun GameCI Docker image listesinde oldugunu kontrol et.
- Test raporu `unity-test-results` artefaktinda saklanir. Test hatalarinda Actions logunda Unity derleme, test discovery ve NUnit ciktilarini incele.
- LFS pointer dosyalari Unity'ye geliyorsa cache miss olabilir veya LFS bant genisligi dolmus olabilir. Actions cache durumunu ve GitHub LFS usage ekranini kontrol et.
- Build artifact'i olusmazsa `StandaloneLinux64` modulu ve Unity build logundaki ilk hata satirini kontrol et. Isle ilgili eski run concurrency nedeniyle iptal edilmis olabilir.

## Resmi kaynaklar

- GameCI [Test Runner](https://game.ci/docs/github/test-runner/) ve [Builder](https://game.ci/docs/github/builder/): Personal lisans env adlari, tum test kipleri, builder Linux hedefi ve Library onbellegi.
- GameCI [Activation](https://game.ci/docs/github/activation/): Personal lisans dosyasini Unity Hub'da olusturma ve secret'lara kopyalama.
- GameCI [LFS workflow ornegi](https://game.ci/docs/3/github/getting-started/): LFS nesne listesini cache anahtari olarak kullanma ve `.git/lfs` nesnelerini saklama onerisi.
- GitHub Docs [Actions billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions), [runner fiyatlari](https://docs.github.com/en/billing/reference/actions-runner-pricing) ve [Git LFS billing](https://docs.github.com/en/billing/concepts/product-billing/git-lfs): dahil compute, runner dakikasi ve LFS kotalari.
