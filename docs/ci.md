# GitHub Actions CI

## Self-hosted macOS runner

Unity Personal lisansı GitHub-hosted runner'da çalışmadığı için Unity CI, lisanslı Unity Hub kurulumu bulunan bu Mac'teki `game305-mac` runner'ında çalışır. Runner etiketleri `self-hosted`, `macOS`, `ARM64` ve `unity` şeklindedir. Unity sürümü sabit `6000.3.28f1`'dir. Unity Hub lisansı makinede etkin olduğundan GitHub Actions lisans secret'ı gerekmez; `UNITY_LICENSE`, `UNITY_EMAIL` ve `UNITY_PASSWORD` secret'ları kullanılmaz.

Runner kurulumu `~/actions-runner-game305` dizinindedir ve launchd servisi olarak çalışır. Servis durumu ve yönetimi için runner dizininde:

```sh
./svc.sh status
./svc.sh stop
./svc.sh start
```

Runner'ı kaldırmak için önce servisi kaldırın, ardından GitHub'daki kayıtlı runner'ı silin:

```sh
./svc.sh uninstall
./config.sh remove
```

Mac uyuyor veya kapalıysa işler kuyrukta bekler; runner çevrimiçi olunca çalışırlar. Self-hosted runner dakikaları ücretsizdir. Makine ve GitHub LFS depolama/bant genişliği kotaları bu maliyet hesabından ayrıdır.

## İş akışı

`.github/workflows/unity-ci.yml`, `main`, `kilise-sprint3-int` ve `kanca-gelistirme` dallarına push'ta ve bu dallara açılan pull request'lerde çalışır. Yalnız `docs/`, `Sanat/` veya `art-reference/` altındaki değişiklikler Unity CI'yi tetiklemez. Aynı ref için yeni koşu eskisini iptal eder. Her iş en fazla 120 dakika çalışır.

İş sırasıyla LFS checkout ve `git lfs pull`, `ContentPipeline.BuildAllContent`, EditMode testleri, PlayMode testleri ve QA smoke testlerini çalıştırır. Push koşularında ayrıca `tools/build-mac.sh mac` ile macOS uygulaması oluşturulur ve ZIP'lenir. Unity çalıştıran her komut `tools/with-unity-slot.sh` üzerinden geçer; böylece bu makinedeki üç Unity slotu sınırı korunur. Test XML'leri, QA çıktıları ve push build ZIP'i `unity-ci-results` artefaktında yedi gün saklanır. Adım özeti XML raporlarındaki passed, failed ve skipped sayılarını gösterir. Test betikleri XML sonuçlarını doğrular; tek izinli Ignore `EnemyPhysicsTests.SwordBlockEmitsBlockedFeedbackWithoutNormalHitEvent` testidir.

BuildAllContent çalışma ağacında üretilen farklar artefakt yüklemesinden sonra temizlenir. Temizlik yalnızca `GITHUB_WORKSPACE` yolu runner'ın `_work` dizininin altındaysa çalışır; burada `git reset --hard` ve `git clean -fd` kullanılır.

## Güvenlik

Self-hosted runner özel repoya erişir ve makinede lisanslı Unity kurulumu vardır. Güvenilmeyen kod bu makinede çalıştırılmamalıdır. Fork kaynaklı pull request'ler job koşuluyla çalıştırılmaz; yalnız aynı repodaki pull request'ler runner'a alınır. Pull request workflow'unu değiştiren güvenilmeyen bir değişiklik de incelenmeden birleştirilmemelidir.

## Sorun giderme

- İş bekliyorsa Mac'in açık ve uyanık olduğunu, ardından runner dizininde `./svc.sh status` çıktısını kontrol edin.
- Unity bulunamıyorsa `ProjectSettings/ProjectVersion.txt` sürümünün `6000.3.28f1` olduğunu ve Unity Hub kurulumunun `/Applications/Unity/Hub/Editor/6000.3.28f1` altında bulunduğunu doğrulayın.
- Test XML'leri ve Unity logları `unity-ci-results` artefaktındadır. EditMode, PlayMode ve smoke betikleri başarısız, kararsız veya izin verilmeyen skipped testlerde sıfır dışı çıkar.
- LFS pointer dosyaları Unity'ye geliyorsa runner'da `git lfs pull` ve Git LFS bant genişliği durumunu kontrol edin.
- Build ZIP'i yalnız push koşusunda üretilir; `unity-ci-results` artefaktındaki `ci-artifacts/` dizinini inceleyin.
