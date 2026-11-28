# Kilise ortam VFX

`AmbientVfxFactory` altı düşük yoğunluklu, döngüsel parçacık alanı türünü ve Level_01 yerleşimini üretir. Yerleşimler kilise haritasının A-G zone sütunlarına göre kümelenir: kamera tozu her kadrajı izler; nef ve yan şapel vitray huzmeleri tozu öne çıkarır; narteks, nef, şapel ve kripta ışıklarında ince mum dumanı yükselir; kripta tabanında alçak sis, kule şaftında taş tozu düşer ve apsis arenasında kül sıklaşır.

Parçacık sprite'ı 2x2 beyaz pikseldir, 16 PPU ve Point filtre kullanır. VFX profilleri `Assets/_Project/Art/VFX/Ambient/` altındaki ScriptableObject'lerde tutulur. Boyut 1 px, sis ve gerektiğinde kül 2 px'tir. `AmbientVfxField` her tür için tek bir döngüsel ParticleSystem havuzu kullanır; etkin parçacık sayısı ve üretim hızı profilin kapasitesiyle sınırlıdır. `fx.reduced` açıldığında oran ve havuz kapasitesi profil katsayısına düşer.

Fabrikayı `Tools > Kanca > VFX > Kilise Ortam Efektlerini Kur` menüsünden çalıştırmak, `Level_01` sahnesini açar, eski `Ambient VFX (generated)` kökünü yeniler ve zone konumlarındaki alanları üretip sahneyi kaydeder. İçerik hattına `LevelBuilder.BuildLevel01` adımından hemen sonra şu çağrı eklenmelidir:

```csharp
Step("Kilise ortam VFX", Game.Editor.VFX.AmbientVfxFactory.BuildLevel01);
```

Sahne sahipliği Özenç'te olduğundan bu çalışma dalında fabrikayı Level_01'e uygulayıp üretilmiş sahneyi kaydetmedim; bağlantı ve sahne üretimi entegratörün içerik hattı çalıştırmasında yapılır. Testler oran/kapasite kısmasını ve 16 PPU piksel boyutunu kapsar.
