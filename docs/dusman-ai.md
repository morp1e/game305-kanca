# Normal düşman AI cilası

## Kapsam

Walker, Flyer ve Spitter davranışı kendi beyinlerinde kalır. Ortak `EnemyBrain` devriye sınırı, kenar ve duvar dönüşünü yönlü uygular. Her devriye dönüşünden sonra `minTravelBetweenTurns` kadar yatay yol alınmadan yeni dönüş olmaz; `turnPause` dönüş sonrası hareketi kısa süre bekletir. `Telegraph` durumu renk darbesi ve `StateChanged` olayı üretir.

## Kararlar

- Walker konumlanma, geri adım ve saldırı hazırlığını `WalkerMath.DecideBehavior` sonucuyla seçer. `ShouldPositionForAttack` aynı kararı sarar; mesafe ve eşik taraması EditMode testindedir. Walker'ın mesafesi kök konumları arasındaki Öklid uzaklığı olarak kalır.
- Walker ve Spitter duvar ile zemin desteğini `BoxCast` ile örnekler. Destek kutusu gövdenin ön kenarı çevresinde genişlik taşır, karo birleşiminde tek ışına bağlı boşluk üretmez.
- Flyer süzülmesi `hoverAmplitude` ve `hoverFrequency` değerlerini kullanır. Saldırı başlangıcında oyuncunun görülen konumunu hedefler, hedefe varınca dalışı bitirir. Dalma ve eve dönüş hareketi collider `Cast` ile Ground katmanında engel önünde kesilir.
- Spitter varsayılan olarak üç mermiyi 16 derece toplam yayla yollar. `projectileCount` ve `projectileSpreadDegrees` Spitter prefab bileşeninde düzenlenebilir. Sayıyı bire çekmek veya yay açısını sıfırlamak düz atış verir. Mermilerin `ProjectileDefinition` üzerinden gelen kılıç sektirmesi korunur.
- Spitter yakın oyuncudan kaçma ve blink hazırlığı mevcut akışta korunur. Kaçış yolu kontrolü artık karo dikişini tek ışınla değerlendirmez.
- Walker 0,4 s, Flyer 0,35 s ve Spitter 0,5 s telegraph değerleri korunur. Üçü de ortak görsel ve olay işaretini kullanır.
- Brute devriyesi aynı yönlü sınır, engel ve kenar dönüşünü; varsayılan 0,35 s dönüş beklemesini ve 0,25 u dönüş mesafesi kilidini kullanır. Dururken idle, hareket ederken walk klibi oynar.
- `patrolRange` 0,05 u veya altındaysa yer düşmanı nöbetçi gibi durur: devriye hızı sıfır, facing sabit ve animasyon idle kalır. Flyer konumunu korur, facing değiştirmez; idle klibi varsa idle, yoksa fly oynar. Oyuncu algısı normal Notice/Chase akışını başlatır.
- Sınır, duvar veya zemin kenarı dönüşlerinin hepsi tek kilitten geçer. Yeni yön kapalıysa düşman en fazla bir kez döner; kilitli kaldığı sürece idle oynar. Bir yön açılırsa önce hareket eder, yeterli yatay mesafeyi aldıktan sonra yeni bir dönüş yapabilir.
- Brute saldırı yönünü Telegraph başında kilitler. `attack` klibinin kare olayı tek saldırı isabetini üretir; olay karesinden önce kutu hasarı yoklanmaz. Recover sırasında hedefe yeniden dönebilir.
- Brute için ayrı bir stagger durumu yoktur. `Stunned`, ortak hurt klibini ve sersemleme süresini kullanır.
- Brute prefabındaki `Shield` nesnesi görünmez bir çıpadır. Gri renderer üretilmez; blok kıvılcımı çıpayı kullanmaya devam eder.

## İçerik üretimi

`Tools/Kanca/Dusman AI Cilasi` menüsü `EnemyAiPolishFactory.BuildAll` üzerinden üç normal tanımın telegraph alt sınırını ve Spitter prefab'ındaki yay atışı değerlerini editör API'siyle yazar. `ContentPipeline` bağını bu lane eklemez. Liderin `BuildAll` sırasına ekleyeceği tek çağrı:

```csharp
EnemyAiPolishFactory.BuildAll();
```

Bu çağrı düşmanların normal içerik üretiminden sonra çalıştırılmalıdır. Brute tanımına veya prefab'ına dokunmaz.

## Doğrulama

EditMode saf mantık testleri Walker karar eşiği taramasını, Flyer salınım/dalış sonunu ve Spitter düz/yay atış yönlerini kapsar. PlayMode testleri gerçek Brute ve Walker prefablarında devriye sınırını, saldırı olay karesini, tek isabet kilidini, Telegraph yön kilidini ve kalkan çıpasını kapsar. Oyuncu girdisi olmadan saldırı hasarı ve karo başına collider kullanılan zemindeki davranış yolları da sınanır.
