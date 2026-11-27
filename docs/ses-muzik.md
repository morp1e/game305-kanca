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

`MusicFactory.BuildMusicRuntime()` editör menüsü `Tools/Kanca/Muzik ve Ambiyans Kur` ile `Assets/_Project/Audio/Music/Resources/Music/MusicPlayer.prefab` üretir. Kanonik `ContentPipeline` dosyasına çağrıyı lane lideri ekleyecek:

```csharp
MusicFactory.BuildMusicRuntime();
```

Prefab ilk sahne açılışında `Resources` üzerinden tekil `MusicPlayer` olarak kurulur ve sahneler arasında korunur. Player bölüm müziğiyle başlar; `Event_BossFightStarted` boss müziğine, `Event_BossDefeated` ve `Event_PlayerRespawn` bölüm müziğine crossfade yapar. Olay kanalları mevcut `BossArena` referanslarıyla aynıdır; boss kodu değişmez. Aktif sahnedeki `PlayerHealth.Died` olayı kısa ses kısma ve alçak geçiren filtre zarfını tetikler. Kilise ped/çan döngüsü müzik geçişlerinden bağımsız kalır.

Crossfade 1,5 saniyedir. Giriş/çıkış eğrileri sinüs/kosinüs eş güç eğrisidir. Değerler `MusicSettings` ScriptableObject'indedir. Tek oynatıcı `DontDestroyOnLoad` ile kalıcıdır; ambiyans kaynağı da aynı nesne üzerinde çalışır.

## Ses seviyesi ayar sözleşmesi

PlayerPrefs anahtarları 0 ile 1 arasında çarpan saklar; bulunmayan anahtar 1 kabul edilir.

| Anahtar | Anlam | Bu lane'in tüketimi |
|---|---|---|
| `audio.master` | Tüm seslerin ortak seviyesi | Müzik ve ambiyans için uygulanır. Ayarlar UI'si bunu ayrıca SFX kütüphanesinin `masterVolume` alanına da yazar. |
| `audio.music` | Müzik/ambiyans seviyesi | Müzik ve ambiyansın kendi kanal seviyesine çarpılır. |
| `audio.sfx` | Efekt seviyesi | SFX ayar UI'si bunu `SfxLibrary.effectsVolume` alanına yazar. Bu değişiklik `SfxPlayer` koduna dokunmaz. |

Müzik `master × music × MusicSettings kanal seviyesi`, SFX ise `master × sfx × SfxLibrary olay kazancı` ile karıştırılır. Bu lane yalnız ilk iki anahtarı tüketir; SFX oynatıcısının mevcut davranışı korunmuştur.

## Doğrulama ve mimari

- Saf matematik `MusicStateLogic` içindedir; equal-power crossfade ağırlıkları ve boss/respawn track kararları EditMode testlidir.
- PlayMode testleri gerçek `BossArena.StartFight()` olay yayınıyla boss müziğine geçişi, boss yenilgisi ve oyuncu respawn/reset olaylarında bölüm müziğine dönüşü doğrular.
- `ContentPipeline.cs` ortak dosyadır ve bu lane değiştirmez; yukarıdaki tek çağrı lider tarafından bağlanmalıdır.
