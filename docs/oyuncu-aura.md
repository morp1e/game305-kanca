# John için Nero aurası

John'un gövde sprite'ının arkasında aynı animasyon karesini kullanan ikinci bir `SpriteRenderer` ince kırmızı kenar üretir. Renderer `Universal2D` uyumlu `Kanca/PlayerAura` shader'ını kullanır; geniş bulanık halo veya sahne ışığı oluşturmaz. `PlayerAuraTuning` renk, kenar genişliği, düşük temel şiddet, nabız ve olay vurgularını içerir.

`PlayerAura` sprite karesini `LateUpdate` içinde kaynak renderer'dan eşler; flip değerlerini ve animasyon karesi değişimlerini izler. Oyuncunun `LaunchStrikeWindow` penceresi ve Nero'nun `SwordVoice.CurrentLine` repliği aura şiddetini artırır. Hasar olayı kısa süreli titreme başlatır. `fx.reduced` açıkken efekt sabit, kısık kalır.

Kurulum `Game.Editor.VFX.PlayerAuraFactory.Build` ile `Player.prefab` ve `PlayerRig.prefab` üzerine uygulanır. İçerik hattına eklenmesi gereken tek satır:

```csharp
Step("Oyuncu aurası", Game.Editor.VFX.PlayerAuraFactory.Build);
```
