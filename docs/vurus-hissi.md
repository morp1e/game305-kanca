# Düşman vuruş hissi

## Tepkiler

`EnemyVisualFeedback`, `EnemyAnimator` ile aynı düşman kökünde çalışır ve SpriteAnimPlayer'ın görsel child'ını kullanır. Süre, mesafe, can eşiği ve kıvılcım ayarları `EnemyVisualFeedbackTuning` ScriptableObject'inde tutulur. `Tools/Necrosword/Content/Dusman Vurus Hissi Kur` prefab fabrikası ayar asset'ini üretip bileşeni düşman prefab'larına bağlar; `EnemyAnimator` da içerik oluşturulmamış çalışma zamanında eksik bileşeni ekler. Başarılı isabette sprite kısa süre beyaza yaklaşır ve saldırı yönünün tersine sınırlı bir görsel kayma yapar. Düşman ölümünde aynı görsel child son vuruştan geriye doğru kısa bir mesafe gider. Fizik kökü, Rigidbody2D ve collider konumları değiştirilmez.

Kalkan bloklamasında kalkan child'ı kısa ve ayrı bir yönde sarsılır; temas noktasında birkaç beyaz parçacık çıkar. Düşük can sarsıntısı, can maksimumun ayarlanabilir oranının altına indiğinde sprite üzerinde hafif kalır. Efekt şiddetleri `EnemyVisualFeedback` bileşeninin Inspector alanlarından ayarlanır: süre, mesafe, düşük can eşiği ve kıvılcım ömrü/hızı.

`fx.reduced` tercihi flaş dışındaki konum sarsıntılarını ve kıvılcımları kapatır. Flaş azaltılmış efekt tercihinde de kısa süre görünür. Düşman `EnemyHealth` olay sağlamadığı için başarılı vuruş ve blok işaretleri `SwordAttack` olaylarına abone olan görsel bileşen tarafından, olaya en yakın etkin düşman sprite'ı seçilerek ilişkilendirilir. Can ve beyin mantığı değiştirilmez.

## Sınırlar

Kalkan kıvılcımı mevcut shield child'ı olan düşmanlarda görünür. Görsel kök yalnız SpriteRenderer child'ı bulunduğunda sarsılır. Ölüm parçalanması ve kılıç lane'indeki mevcut hitstop/kamera etkileri bu bileşene taşınmaz.

## İçerik üretimi

İçerik hattı sahipleri `EnemyVisualFeedbackFactory.BuildAll` çağrısını düşman prefab üretiminden sonra ekleyebilir:

```csharp
Step("Düşman vuruş hissi", Game.Editor.Enemies.EnemyVisualFeedbackFactory.BuildAll);
```

## Doğrulama

`EnemyVisualFeedbackPlayModeTests.HitFlashAndSpriteShakeStayBoundedWithoutMovingCollider` kısa flaşı ve sarsıntı mesafesini ölçer, collider bounds merkezinin aynı kaldığını doğrular.
