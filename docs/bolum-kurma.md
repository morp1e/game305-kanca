# Metin haritadan bölüm kurma

Bölüm düzeni `Assets/_Project/Data/Levels/*.txt` dosyasındadır. Bir karakter bir karo hücresidir. İlk sütun x=0, en alttaki harita satırı y=0'dır. Satırları yukarıdan aşağı yazın; satır uzunlukları farklı olabilir, kısa satırların sağı boş kabul edilir. Boşluk ve `.` boş hücredir. `;` ile başlayan satırlar açıklamadır. Haritanın başındaki `@anahtar değer` satırları bölüm ayarıdır.

## Lejant

Lejant `Assets/_Project/Data/Levels/LevelLegend.asset` içinde tutulur. Kurucu eksik varsayılan girdileri ekler, mevcut girdileri değiştirmez.

| Karakter | Üretilen |
|---|---|
| `#` | Kancalanabilir Ground karosu. Temalı bölümde her hücre aynı yüzey `ThemeTile` varlığını kullanır. |
| `X` | `NonHookable` işaretli Tilemap karosu. Temalı bölümde yüzey `ThemeTile` varlığı kullanır. |
| `~` | Çarpışmasız dekor karosu. |
| `%` | `Level/CrumbleBlock` prefabı. |
| `W` | `Level/BreakableWall` prefabı. Tema maskesinde katı komşu sayılır. |
| `1`-`9` | `Level/TutorialSign` prefabı. `@sign` ile verilen metin tabelaya yazılır. |
| `L` | `Level/Torch` prefabı. |
| `^` | `Hazard_Spikes` prefabı. |
| `S` | Oyuncu başlangıcı. Haritada tam bir tane olmalıdır. |
| `C` | Checkpoint prefabı. |
| `z` | HazardRespawnZone varsa trigger alanı, yoksa yer tutucu ve uyarı. |
| `w`, `f`, `t`, `b` | Sırasıyla Walker (böcek), Flyer (sinek), Spitter (tükürgen) ve Brute (kalkanlı) düşman prefab'ları. Eksik prefab uyarı ve yer tutucu üretir. |
| `k`, `d`, `B` | Kasa, TrainingDummy ve boss arena prefablari. |
| `E` | LevelExit prefabı varsa bölüm sonu. |

Bilinmeyen karakterler ve başlıklar hata oluşturmaz; uyarı verir. `@killHeight` oyuncunun düşme ölüm sınırını, `@cameraPadding` kamera çokgeni çevresindeki payı belirler. `@theme <id>` başlığı `Themes/<id>.theme.json` temasını seçer. Tema yoksa kurucu Kenney karolarına döner. `@sign <1-9> <metin...>` ilgili tabela metnini belirler; metin boşluk içerebilir.

## Örnek

```text
@name Level_01
@killHeight -6
@cameraPadding 1
@theme church
@sign 1 Bu taşların üstünden atla
; Basit başlangıç ve zemin
  C
S###
####
```

## Yeniden üretme

Unity'de `Level_01.txt` seçiliyken **Tools > Kanca > Bolumu Haritadan Kur** menüsünü çalıştırın. Seçili TextAsset yoksa `Level_01.txt` kullanılır. Batchmode girişi `Game.Editor.Level.LevelBuilder.BuildLevel01` metodudur. Sahne `Assets/_Project/Scenes/Levels/Level_01.unity` yoluna yazılır. Aynı harita tekrar kurulduğunda aynı Tilemap ve nesne dizilimi oluşur.

`Level_01.txt` altı gri kutu öğretim bölgesi içerir: hareket ve kılıç, kanca boşluğu, ilk düşmanlar, diken geçidi, dikey tırmanış ve boss öncesi arena. Harita değeridir; tasarım değişikliği için kod düzenlemek gerekmez.

## Elle test bölümü

`Tools/Kanca/Ozenc Sandbox Kur` menüsü `Sandbox_Ozenc` kişisel sahnesini ve Kenney Tile Palette'ini kurar. Sahneyi açın, ardından **Window > 2D > Tile Palette** penceresini açın ve `Palette_Kenney` paletini seçin. Palette'te `Ground`, `NonHookable` veya `Decor` Tilemap'i aktif hedef olarak seçip boyayın. `NonHookable` katmanına boyanan karolar kancayı geri döndürür. Kenney karoları geçici CC0 yer tutuculardır: 18 px hücrelidir, son oyunda kendi 16 px çizimlerimizle değiştirilecektir.


Düşman lejantı: `Walker` kenarda dönen yakın dövüş devriyesidir; telegraph sırasında kancayla kesilebilir. `Flyer` havada süzülür ve oyuncunun konumuna dalar. `Spitter` görüş hattında mermi atar; mermisi kılıçla sektirilebilir. `Brute` ağırdır, önündeki kalkan kılıcı engeller ve arkadan ya da toparlanırken vurulabilir.


## Tema karoları ve deneme boyaması

Tema JSON dosyası ve TXT haritası bölümün kanonik kaynaklarıdır. `@theme <id>` ile seçilen temada kurucu, `Assets/_Project/Data/Levels/Themes/Tiles/<id>/<id>_<yüzey>.asset` yolunda her yüzey için tek bir `ThemeTile` üretir. Her # hücresi Ground yüzeyinin aynı varlığını, her X hücresi NonHookable yüzeyinin aynı varlığını kullanır. Kenar ve köşe görünümü, aynı Tilemap ile Grid altındaki kardeş Ground/NonHookable Tilemap'lerinin katı komşularına göre belirlenir. % ve W prefab hücreleri de bu maskeye katılır.

Tema PNG sayfası seçiliyken **Tools > Kanca > Tema Karolarini Kur** menüsünü çalıştırarak varlıkları yenileyebilirsiniz. Bölümü TXT'den yeniden kurmak için **Tools > Kanca > Bolumu Haritadan Kur** menüsünü kullanın. Tile Palette içinde tema ThemeTile varlığını seçip elle boyamak mümkündür; bu yalnızca görsel ve çarpışma denemesidir. Kalıcı bölüm değişiklikleri TXT ve tema JSON dosyasına yazılır, elle boyama kanonik kaynak değildir.

Kırılabilir `W` duvarı kalıcı kırıldığında katı hücre kaydı silinir ve iki yüzey Tilemap'inin o hücre çevresindeki ThemeTile'ları yenilenir. Çöken `%` bloğunun görsel maskesi ise kayıtta kalır; blok geçici olarak kaybolsa da komşu kenar çizimi değişmez. Bu görsel davranış kasıtlıdır.

Atmosfer katmanlarında `anchor` varsayılan olarak `world`; `viewBottom` katmanın alt kenarını kamera altına bağlar. `tileY: true` yalnızca dikeyde dikişsiz görsellerde kullanılır. Atmosfer PNG'leri 16 PPU, Point filtre ve sıkıştırmasız içe alınır. Taban arka planı referans 480x270 ekranda en az 272 px yüksek, yatay ve dikey dikişsiz olmalı; dünya ölçeğinde tam sayı karo ölçülerinde hazırlanmalıdır.
