# Kamera rig'i

## Takip davranışı

`CameraFollowTarget`, oyuncudan ayrı bir dünya konumu üretir ve mevcut `CinemachineCamera.Follow` alanına bağlanır. Yatay hız, `CameraRigMath.LookAheadCurve` ile normalize edilir; yumuşak eğri koşu yönü değiştiğinde bakışın karşı tarafa bir anda sıçramasını önler. Hız sıfıra yaklaştığında bakış hedefi de merkeze döner.

Level ve menü sahnelerinin üretilen `Main Camera` nesnesinde tam bir etkin `AudioListener` bulunur.

Dikey takip oyuncu konumunu `verticalDeadZone` bandında tutar. Oyuncu bandı aşınca kamera merkezi sınırı takip eder. Düşüş hızı `fallLookDistance` değerine kadar aşağı bakışı artırır. Kanca `Pulling` veya `Launch` durumundayken çekiş doğrultusunda küçük bir yatay pay eklenir.

Takip hedefi `pixelsPerUnit` ızgarasına oturtulur. Cinemachine son kamera konumu da aynı ızgaraya oturtur. Bu, piksel katmanını alt piksel kamera hareketinden kaynaklanan görüntü titreşiminden korur. Boyanmış parallax katmanlarının serbest hareketi değişmez.

## Sarsıntı tercihleri

`CameraShake`, her Cinemachine güncellemesinde `fx.shake` değerini 0-1 aralığında okur; anahtar yoksa 1 kullanılır. `fx.reduced` değeri 1 ise travma, açı ve yönlü kanca itkisi sıfır ölçeği alır; anahtar yoksa 0 kullanılır. Bu değerler arayüz tarafından `PlayerPrefs` içine yazılabilir.

## Mevcut rig'e bağlama

`Tools/Necrosword/Content/Kamera Rig Kur` menüsü seçili oyuncuyu aynı sahnedeki onu izleyen Cinemachine kamerasına bağlar. Menü, `CameraTuning.asset` ayarını ve oyuncudaki `Rigidbody2D` ile `GrappleHook` bileşenlerini kullanır.

İçerik üretim hattına bağlanacak tek çağrı:

```csharp
CameraRigFactory.ConfigureGeneratedCamera(player.transform, camera, cameraTuning);
```

Çağrı, takip kamerasının `Follow` alanını proxy hedefe taşır ve `CameraTuning.arenaBlendDuration` ile CinemachineBrain'in Ease In Out geçişini ayarlar. Takip kamerası etkin kalır; `BossArena` girişte kendi `ArenaCamera` nesnesini etkinleştirir ve çıkışta devreden çıkarır. BossArena davranışı ve kamera sahipliği değişmez.

## Ayarların rolü

Mesafe, hız eşiği, yumuşama, ölü bölge, düşüş bakışı, kanca bakışı ve PPU `CameraTuning` asset'inde tutulur. Saf eğri, ölü bölge ve sarsıntı tercih hesabı EditMode testlidir. Yön değişimi ve azaltılmış efekt sarsıntısı PlayMode testlidir.
