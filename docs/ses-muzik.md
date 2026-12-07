# Ses ve müzik

## Varlıklar ve kullanım

| Rol | İçerik | Uzunluk | Tempo ve ton | Kullanım kararı |
|---|---|---:|---|---|
| Kilise bölümü ve title varyantı | Dark Shrine Loop, qubodup | 56,57 sn | Kaynak BPM ve ton belirtmiyor | Döngü adlı kilise/katedral temalı parça, bölümde sakin-gergin temel katman. Title ekranında da bu varyant kullanılır. |
| Kalkanlı Ağır boss | Heavy Dungeon, MintoDog | 96 sn | 160 BPM (kaynak dosya adında); ton belirtilmiyor | Daha ritmik, ağır/dungeon temalı parça; kaynak sayfası döngülenebilir olduğunu belirtiyor. |
| Kilise ambiyansı | Cathedral in the forest (ambient loop), congusbongus | 136,97 sn | BPM/ton uygulanmaz | Kaynak sayfasının tarif ettiği ped ve çanlar düşük seviyede sürekli çalar. |

Süreler indirilen OGG dosyalarının `ffprobe` format süresidir. BPM ve ton bilgisi kaynakta bulunmadığı yerde uydurulmadı. Parçalar bu çalışma sırasında dinlenmedi; müzikal uygunluk adlandırma, kaynak açıklaması ve dosya ölçülerine göre seçildi. Baş/son algısal loop kontrolü yapılmadı. Bölüm müziği ve boss müziği kaynak sayfalarında loop olarak listeleniyor; ambiyans sayfasında “Seamless ambient loop” ifadesi var.

Lisans URL'leri ve kaynak sayfasından alınan lisans metni `docs/teslim-ve-yasal.md` içindeki müzik/ambiyans satırlarındadır. Üç dosya değişiklik yapılmadan projeye alındı.

## Çalışma zamanı

`MusicFactory.BuildMusicRuntime()` editör menüsü `Tools/Necrosword/Content/Muzik ve Ambiyans Kur` ile `Assets/_Project/Audio/Music/Resources/Music/MusicPlayer.prefab` üretir. Kanonik `ContentPipeline` dosyasına çağrıyı lane lideri ekleyecek:

```csharp
MusicFactory.BuildMusicRuntime();
```

Prefab ilk sahne açılışında `Resources` üzerinden tekil `MusicPlayer` olarak kurulur ve sahneler arasında korunur. Player bölüm müziğiyle başlar; `Event_BossFightStarted` boss müziğine, `Event_BossDefeated` ve `Event_PlayerRespawn` bölüm müziğine crossfade yapar. Olay kanalları mevcut `BossArena` referanslarıyla aynıdır; boss kodu değişmez. Aktif sahnedeki `PlayerHealth.Died` olayı kısa ses kısma ve alçak geçiren filtre zarfını tetikler. Kilise ped/çan döngüsü müzik geçişlerinden bağımsız kalır.

Crossfade 1,5 saniyedir. Giriş/çıkış eğrileri sinüs/kosinüs eş güç eğrisidir. Değerler `MusicSettings` ScriptableObject'indedir. Tek oynatıcı `DontDestroyOnLoad` ile kalıcıdır; ambiyans kaynağı da aynı nesne üzerinde çalışır.

## Ses seviyesi ayar sözleşmesi

PlayerPrefs anahtarları 0 ile 1 arasında doğrusal seviye saklar; bulunmayan anahtar 1 kabul edilir. `GameAudioMixer` master, music, SFX ve UI gruplarını içerir. Master ve music/SFX grup seviyeleri `20 × log10(seviye)` ile dB'ye çevrilir; sıfır, -80 dB olarak sessize alınır. Oynatıcı mevcut kayıt anahtarlarını her kare mixer parametrelerine uygular.

| Anahtar | Anlam | Bu lane'in tüketimi |
|---|---|---|
| `audio.master` | Tüm seslerin ortak seviyesi | AudioMixer Master grubunun `MasterVolume` parametresi. |
| `audio.music` | Müzik/ambiyans seviyesi | AudioMixer Music grubunun `MusicVolume` parametresi. |
| `audio.sfx` | Efekt seviyesi | AudioMixer SFX grubunun `SfxVolume` parametresi. |

Müzik/ambiyans Music grubuna, bütün efektler havuzlu `SfxPlayer` üzerinden SFX grubuna yönelir. Kılıç savuruşunda yalnız `sword_swing` olayı çalınır; hasar sesleri de aynı havuzu kullanır. Ölüm olayı, yeni dosya eklemeden mevcut üç `player_hurt` klibini daha geniş perde varyasyonuyla `player_death` olarak kullanır.

## Doğrulama ve mimari

- Saf matematik `MusicStateLogic` içindedir; equal-power crossfade ağırlıkları ve boss/respawn track kararları EditMode testlidir.
- PlayMode testleri gerçek `BossArena.StartFight()` olay yayınıyla boss müziğine geçişi, boss yenilgisi ve oyuncu respawn/reset olaylarında bölüm müziğine dönüşü doğrular.
- `ContentPipeline.cs` ortak dosyadır ve bu lane değiştirmez; yukarıdaki tek çağrı lider tarafından bağlanmalıdır.
