# Bölüm 01: Kilise

**Sürüm:** taslak v0.1 (2026-11-26) · Gri kutu harita, oynanarak ayarlanacak. Harita dosyası `Assets/_Project/Data/Levels/Level_01.txt`, biçim `docs/bolum-kurma.md`.

## Amaç ve süre hedefi

Kilise, oyunun ilk mekânı ve oyuncunun Necrosword'un üç fiilini (koş-zıpla, kılıç, kanca) öğrendiği yerdir. Bölüm her mekaniği önce düşünce ölüm olmayan bir yerde öğretir, sonra baskı altında sınar, en sonda bükerek birleştirir. Bölümün sonunda Kalkanlı Ağır, oyuncunun ağır hedefe çekilme, ön kalkanı okuma ve Recover'da vurma becerisini sınar.

| Hedef | Süre |
|---|---|
| İlk 2 dakika (jürinin oynayacağı kısım) | Giriş, nef ve yan şapel: yürüme, zıplama, kılıç, ilk kanca, ilk çukur, kasa çekme, ilk Walker |
| İlk oynayışta boss'a kadar | 5-7 dakika |
| Boss | 2-3 dakika |
| Ustalaşmış koşu | 2 dakikanın altı |

## Harita özeti

- Boyut: **300 sütun × 46 satır**. Her satır `##` ile sınırlı; üst satır yalnız yan duvarlardır (eski haritayla aynı).
- Başlıklar: `@name Level_01`, `@theme church`, `@killHeight -6`, `@cameraPadding 1`, dokuz `@sign` satırı.
- Ölümcül düşüş yalnız nefteki çukurda var (x 80-87, zemin dibine kadar açık). Diğer bütün düşüşler bir zemine iner. `@killHeight -6` eski haritadaki değerle aynı kaldı.
- Karakter sayımları: `#` 6415, `%` 9, `1` 1, `2` 1, `3` 1, `4` 1, `5` 1, `6` 1, `7` 1, `8` 1, `9` 1, `B` 1, `C` 9, `E` 1, `L` 32, `S` 1, `W` 12, `X` 38, `^` 18, `b` 2, `d` 1, `f` 1, `k` 1, `t` 1, `w` 3, `z` 4, `~` 99

## Bölge tablosu

| Bölge | Sütun (x) | Kilisedeki karşılığı | Öğretilen | Sınanan / bükülen | Düşmanlar | Checkpoint |
|---|---|---|---|---|---|---|
| A | 2-45 | Dış avlu, cephe kapısı, narteks | Yürüme, zıplama, kılıç ve kancayla fırlayıp ilk vuruşu güçlendirme (manken + taş hedef) | Güvenli alanda hedefe tutunma ve 0,45 sn penceresini deneme | `d` manken | x 42 |
| B | 46-105 | Nef: yüksek kemerli tavan, sütunlar, sıralar, koro paravanı | Kanca: taşa saplanma, ahşap/demirin tutmadığı | 8 karo ölümcül çukur, demir avize tuzağı | | x 75 (çukur öncesi) |
| C | 106-141 | Yan şapel: sunak, kürsü sahanlığı | Kancayla kasa çekme, Walker'ı çekip vurma | İki Walker, biri sahanlıkta | `k`, 2 `w` | x 109 |
| D | 142-197 | Kripta: merdivenle inilen alçak tavanlı mezar koridoru | Diken ve dönüş bölgesi | Tavana kanca ile diken geçişi, demir ızgara okuma, kanca + zıplama Spitter menzilinde | `t` | x 150, x 173 (ada) |
| E | 198-219 | Çan kulesi: dikey şaft, çan, ahşap boyunduruk | Baca duvar zıplaması, çöken blok | Çöken basamaklarda Flyer baskısı | `f` | x 208 (kule dibi), x 207 (2. kat) |
| F | 220-255 | Üst galeri (triforium) ve iki gizli çatı arası geçidi | Brute'un yaklaşma/saldırısını okuma, kancayla yanına çekilme, Recover'da vurma | Önce tek Brute (x 231), sonra Brute + Walker (x 240, 248); ikinci W geçidi karışık dövüşün arkasına indirir | `b` ×2, `w` | x 222, x 252 (arena öncesi) |
| G | 256-297 | Apsis: Kalkanlı Ağır arenası | Brute dersi: Heavy kanca, 120 derece ön kalkanı okuma, Recover'da vurma | Yer darbesi dalgasından zıplayarak veya kancayla kaçış; arka açıklığı bulma | Kalkanlı Ağır | (arena içi sıfırlama boss belgesinde) |

Checkpoint aralıkları (x): 4 → 42 → 75 → 109 → 150 → 173 → 207 / 208 → 222 → 252 → B x=274. En geniş aralık 41 sütun; tüm aralıklar 60 sütunun altında. Son checkpoint ile arena başlangıcı arasındaki düz yürüyüş 22 karo, en yüksek 11,25 karo/sn koşu hızıyla yaklaşık 2 sn; giriş/ivmelenme payıyla da 20 sn hedefinin rahatça altında.

## Bölgeler ve harita kesitleri

Kesitlerde soldaki `y` değeri harita yüksekliğidir (y=0 en alt satır). Alt satırdaki `x` işaretleri sütun numarasıdır.

### A: Giriş ve narteks (x 2-45)

```text
y33 ##                                            ##
y32 ##          ##                                ##
y31 ##          ##                                ##
y30 ##          ##                                ##
y29 ##          ##                                ##
y28 ##          ~~                                ##
y27 ##          ~~                                ##
y26 ##          ~~                                ##
y25 ##          ~~                                ##
y24  ##      ##    ~         ##  ~                 ~  ##
y23####      ##    ~         ##  ~                 ~  ##
y22####      ##    ~         ##  ~                 ~  ##
y21  ##      ##    ~         ##  ~         L       ~  ##
y20  ##      ##    ~ ####    ##  ~                 ~  ##
y19          ##    ~         ##  ~       ####      ~  ##
y18          ##    ~         ##  ~     ########    ~  ##
y17 ##                       ~      L      ~
y16 ##                       ~             ~    L
y15 ##             L         ~             ~
y14 ##        L              ~ #      ###  ~
y13 ##                       ~ ####   ###  ~
y12 ##  S 1          ### 2 d ~ ####   ###  ~  C
y11 ################################################
y10 ################################################
y 9 ################################################
    x0        x10       x20       x30       x40
```

Oyuncu kilisenin dışında, cephe kapısının önünde başlar (`S`, x 4). İlk tabela (1) hareketi ve değişken zıplamayı söyler. Kapıdan girince narteks: alçak kemerli tavan (y 22), iki `~` sütun ayağı, yükselen üç engel (eşik 1 karo, vaftiz kurnası 2 karo, kürsü 3 karo). Manken (`d`) ikinci engelden hemen önce, tabela 2'nin yanında: oyuncu kılıcı daha ilk 15 saniyede dener. Bu bölgede düşme, düşman ve diken yok. Meşaleler kapıyı ve mankeni aydınlatır.

Taş hedef x 27, y 12-14'te mankenin sağında durur. Oyuncu sağından kancayı taşa saplayıp çekiş sonunda sola fırlayabilir; güzergâh mankenin önünden geçer. Tabela 2 kılıcı tanıtır ve fırlamadan sonraki ilk 0,45 saniyede ilk vuruşun %50 güçlendiğini söyler. Manken hasar tehdidi taşımaz, başarısız deneme zemine döner.

### B: Nef (x 46-105)

```text
y34 
y33   ##############################################################
y32   ##############################################################
y31   ##############################################################
y30   #####     #########     #####             #######     ########
y29   ####       #######       ####             #####         ######
y28   ###         #####         ###             ###             ####
y27   ##           ###           ##             ##               ###
y26   ##            #             #             #                 ##
y25   ##            ~             ~                 ~             ##
y24  ##      ##    ~         ##  ~                 ~  ##
y23####      ##    ~         ##  ~                 ~  ##
y22####      ##    ~         ##  ~                 ~  ##
y21  ##      ##    ~         ##  ~         L       ~  ##
y20  ##      ##    ~ ####    ##  ~                 ~  ##
y19          ##    ~         ##  ~       ####      ~  ##
y18          ##    ~         ##  ~     ########    ~  ##
y17                 ~             ~    ###    ###   ~
y16 L               ~L ##  L      ~  ###      ~~##L ~         L
y15                 ~  ##        L~  ##       XX ## ~
y14                 ~  XX         ~  ~            # ~
y13                 ~  XX         ~  ~            ~ ~
y12       3  XXX  4 ~  XX         ~C ~            ~ ~XXX  XXX
y11 ####################################        ####################
y10 ####################################        ####################
y 9 ####################################        ####################
          x50       x60       x70       x80       x90       x100
```

Tavan y 26-31 arasında kemerli; nef kilisenin en yüksek ve en geniş yeri olarak okunur. x 54-55, 70-71 ve 95-96'da y 18-24'e inen üç çift taş sarkıt geniş üst boşluğu kemer ayaklarıyla böler. Ana rota y 12'de kalır ve bu ayakların altında beş karo açıklık bırakır. İlk kanca dersi güvenli: koro paravanı (x 63-64) 5 karo yüksek, zıplamayla aşılmaz. Alt üç sırası ahşap `X`, üstü taş `#`; tam üstünde taş lento (x 62-65, y 20). Tabela 3 kancayı, tabela 4 ahşap ve demirin tutmadığını söyler. Başarısız deneme zemine düşer, ölüm yok. Kancasız erişim denetimi (aşağıda) bu paravanın kancasız geçilemediğini doğruluyor.

Paravandan sonra checkpoint (x 75) ve ilk baskı: 8 karo genişliğinde, dibi açık çukur (x 80-87). Zıplama ~6,7 karo yatay taşır, yetmez. Çukurun üstünde taş kemer var (ayaklarda alt yüz y 15, kenarda 3 karo baş boşluğu); kilit taşı alt yüzü y 18, çukur kenarından uzaklık yaklaşık 5,8 karo (kanca menzili 8). Uzak yarıda alçak asılı demir avize (`X`, x 86-87) daha yakın ve daha çekici görünür ama kancayı geri çevirir: tabela 4'ün dersi burada sınanır. Çukurdan sonra sıralar (`X`) ve meşalelerle bir nefes alanı.

### C: Yan şapel (x 106-141)

```text
y26   ##
y25   ####################################
y24  ##      ##    ~         ##  ~                 ~  ##
y23####      ##    ~         ##  ~                 ~  ##
y22####      ##    ~         ##  ~                 ~  ##
y21  ##      ##    ~         ##  ~         L       ~  ##
y20  ##      ##    ~ ####    ##  ~                 ~  ##
y19          ##    ~         ##  ~       ####      ~  ##
y18          ##    ~         ##  ~     ########    ~  ##
y17                             L       L ##
y16                k
y15              ####
y14              ####
y13              ####                w
y12      C  5    ####   6    w    #######
y11 ######################################
y10 ######################################
y 9 ########################################
          x110      x120      x130      x140
```

Şapel tavanı nefe göre alçak (y 21-23). Checkpoint ve tabela 5'in hemen ardından sunak (4 karo yüksek) üstünde bir kasa (`k`): oyuncu kancayla kasayı kendine çeker. Ölüm, düşman ve süre baskısı yok. Tabela 6'dan sonra ilk Walker düz zeminde tek başına; ikinci Walker 1 karo yüksek kürsü sahanlığında devriye gezer, kenarlarda döner. İkisi aynı anda görüş alanına girebilir: kanca-çek-vur ritmi ilk kez iki hedefle sınanır.

### D: Kripta (x 142-197)

```text
y18          ##    ~         ##  ~     ########    ~  ##
y17 L ##########################################################
y16         ####################################################
y15         ####################################################
y14         ####################################################
y13         ####################################################
y12 #       ####################################################
y11 ##      ####################################################
y10 ##      ####################################################
y 9 ####    ##############XXXX###XXX##XXX###XXXX################
y 8 ####
y 7 ######   L           L          L         L      L      L
y 6 ######
y 5 ########
y 4 ########  C 7 z  ^^^  z ^^^^^^ z C ^^^^^^z  ^^^     t
y 3 ############################################################
y 2 ############################################################
y 1 ############################################################
    x140      x150      x160      x170      x180      x190
```

Şapelin sonunda 2 karoluk basamaklarla kriptaya inilir. Tavan y 9'da, iç yükseklik 5 karo: alçak ve sıkışık. Diken davranışı `DamageAndReturn` olduğu için dikene düşmek bir can yakar ve son girilen `z` noktasına döndürür.

1. **Öğret:** checkpoint, tabela 7, `z`, ardından zıplanarak aşılan 3 karo diken (x 157-159).
2. **Sına:** 6 karo diken (x 164-169). Tavanın büyük kısmı demir ızgara `X`, yalnız ortadaki 3 karo taş `#`. Oyuncu tavanı okumak zorunda: ızgaraya atılan kanca geri döner. Taş hedef duruş noktasından ~5 karo.
3. **Ada** (x 170-174): `z` ve checkpoint.
4. **Bük:** 6 karo diken (x 175-180), üstünde taş tavan (x 177-179), çevresi ızgara; tek kanca ile ara adaya (x 181-183, `z`) geçilir. Ara adadan 3 karo dikeni (x 184-186) zıplayarak aşmak gerekir; bu dikenin tavanı taş, gerekirse kanca da tutar. Koridorun sonundaki Spitter (x 192) oyuncu ara adaya inince menziline girer: oyuncu önce mermiyi kılıçla sektirir ya da zamanlar, sonra zıplar. Diken yine bir can yakar ve ara adaya döndürür, ilk denemede ölmeden okunabilir.

İlk taslakta bu bölüm 11 karoluk, havada iki kanca isteyen tek parçaydı; denetleyici geçilemez buldu ve ilk bölüm için sertti. Ara ada ile bölündü.

### E: Çan kulesi (x 198-219)

```text
y45 
y44   ########################
y43   ########################
y42   ##                  ####
y41   ##                  ####
y40   ##                  ##
y39   ##                  WW L
y38   ##    XXXXXXX       WW
y37   ##      ~~~     L   WW
y36   ##      ~~~     ########
y35   ##      ~~~         ##
y34   ##            f     ##
y33   ##
y32   ##
y31   ##
y30   ##                L ####
y29   ##                  ####
y28   ##               #######
y27   ##                  ####
y26   ##                  ####
y25   ##            %%    ####
y24  ##      ##    ~         ##  ~                 ~  ##
y23####      ##    ~         ##  ~                 ~  ##
y22####      ##    ~         ##  ~                 ~  ##
y21  ##      ##    ~         ##  ~         L       ~  ##
y20  ##      ##    ~ ####    ##  ~                 ~  ##
y19          ##    ~         ##  ~       ####      ~  ##
y18          ##    ~         ##  ~     ########    ~  ##
y17 ####  ###             ####
y16 ####   ##             ####
y15 ####   ##             ####
y14 ####   ##             ####
y13 #####  ##             ####
y12 ####   ##             ####
y11 ####   ##             ####
y10 #### L ##             ####
y 9 ####  ###             ####
y 8        ##       L     ####
y 7 L      ##             ####
y 6                       ####
y 5                       ####
y 4           8 C         ####
y 3 ##########################
y 2 ##########################
y 1 ##########################
        x200      x210      x220
```

Kripta koridoru doğrudan kule dibine açılır. Kule dibi kapalı bir oda: checkpoint ve tabela 8. Sol duvar ile taş ayak (x 203-204) arasında 3 karo genişliğinde baca (x 200-202) y 9'dan y 19'a çıkar. `wallJumpHSpeed = 1` olduğu için tek duvarda tırmanma yerine iki duvar arası baca kullanıldı. Bacanın içinde zikzak dizilmiş üç taş dinlenme çıkıntısı var ((202,9), (200,13), (202,17)), aralarında 4 karo: zıplamayla değil, duvar zıplaması ya da kancayla çıkılır. Çıkıntılar iki işe yarar: duvar zıplamasında zorlanan oyuncuya kanca yolu açar ve denetleyicinin modelleyebildiği bir yol sağlar (denetleyici duvar zıplamasını yalnız 1 karo genişliğindeki bacada sayıyor). Bacadan düşen kule dibine iner, ölüm yok.

İkinci katta checkpoint (x 207). Üç basamaklık merdiven: `%` y 22 ve y 25 (3'er karo yükseliş), ardından duvara yaslı taş çıkıntı y 28 (3 karo). Çıkıntıdan galeri kapısına yükseliş 2 karo; ilk taslaktaki sınırda 3 karo kaldırıldı. İlk çöken blok güvenli: altı ikinci kat zemini. Flyer (x 212, y 34) algı menzili 7 karo olduğu için ilk blokta uyanmaz, ikinci blok ve çıkıntıda dalış yapar; çöken blok üstünde beklemek mümkün olmadığından Flyer'ı kancayla iptal etmek ya da hızla geçmek gerekir. Çıkıntıdan 2 karo zıplamayla sağ duvarın üstüne, galeri kapısına (y 31-33) çıkılır. Çanlar `~`, boyunduruk ahşap `X`: kancayla çan kulesinin tepesine kestirme yok.

### F: Üst galeri ve gizli çatı arası (x 220-255)

```text
y40 ##                          L       ##
y39 WW L                  L     WW    L ##
y38 WW                          WW      ##
y37 WW                          WW      ##
y36 ############%%%#############%%########
y35 ##  ######~ ######~ ######~
y34 ##      L ~       ~ L     ~     L
y33           ~       ~       ~
y32           ~       ~       ~
y31     C 9   ~  b    ~   b   ~   w   C
y30 ######################################
y29 ######################################
y28 ######################################
y27 ######################################
    x218      x228      x238      x248
```

Galeri, apsise (arena) giden alçak sütunlu koridor. x 222-243 arasında üç kısa taş lento, aralarındaki `~` ışıklarla alçak geçişe ritim verir; x 244'ten sonra tavan kalkıp apsis girişine doğru açılır. Bu eşik Brute dersinden önce sıkışık bir yaklaşım, karşılaşma ve checkpoint sonrasında ise arena yönüne nefes alan bir çıkış kurar. Checkpoint x 222 ve tabela 9'dan sonra Brute x 231 tek başına gelir: oyuncu yaklaşma ve saldırı telegraph'ını görür, menzilden sıyrılır, Recover'da vurur. İkinci deneme x 240'taki Brute ile x 248 Walker'ı karıştırır. Brute ağırdır: kanca onu çekmez, oyuncuyu ona çeker; kalkan önden bloklar. x 252 checkpoint'i karışık karşılaşmadan sonra güvenli sıfırlamadır. Buradan arena B x=274'e 22 karo düz yol vardır.

### G: Kalkanlı Ağır arenası (x 256-297)

```text
y45                                               ##
y44 ####  ################################        ##
y43 ####  ################################        ##
y42 ####  ##                            ##        ##
y41 ####  ##                            ##        ##
y40   ##  ##                            ##        ##
y39 L ##  ##                            ##        ##
y38   ##  ##                            ##        ##
y37   ##  ##                            ##        ##
y36 ####  ##                            ##        ##
y35       ##                            ##        ##
y34       ##                            ##        ##
y33                                               ##
y32                                               ##
y31 C                     B                   E   ##
y30 ################################################
y29 ################################################
y28 ################################################
y27 ################################################
y26 ################################################
y25 ################################################
y24  ##      ##    ~         ##  ~                 ~  ##
y23####      ##    ~         ##  ~                 ~  ##
y22####      ##    ~         ##  ~                 ~  ##
            x260      x270      x280      x290
```

Eski `Level_01.txt`'nin 6. bölgesindeki arena bloğu (eski x 194-235, satır 1-20) karakter karakter aynı, yalnız 62 sütun sağa kaydırıldı. İç alan 28×12 (x 260-287), `B` iç alanın 15. sütununda (x 274), kapılar zemin hizasında 3 karo, `E` arenadan sonra x 294. Satır indeksleri değişmedi, harita yüksekliği arttığı için arena zemini y 31'de. Kirişler arena prefab'ının nesneleri; haritaya çizilmedi.

Kalkanlı Ağır bu sabit alanda başlar ve Brute'un ağır hedef kuralını sınar: 120 derece ön kalkan, arkadan hasar ve her Recover'da inen kalkan. Boss'un yere vuruşu iki yana zemin dalgası gönderir; oyuncu dalgayı zıplayarak veya arena prefab'ındaki mevcut kirişlere kancalanarak aşar. Kirişler ve `B` konumu değişmez. Saldırı ritmi, değerler ve kanca kullanımı `docs/boss-kalkanli-agir.md` içindedir.

## Tempo eğrisi

Gerilim 0-5 (0 sakin, 5 boss). Her tepe bir checkpoint ya da nefes alanıyla izlenir.

```text
gerilim
5 |                                                               ███
4 |                                    ▆▆        ▆      ▆▆       ███
3 |                  ▆▆           ▆    ██    ▆▆  █      ██       ███
2 |        ▆    ▆    ██       ▆▆  █    ██    ██  █      ██       ███
1 |  ▆  ▆  █    █    ██   ▆   ██  █    ██    ██  █      ██       ███
0 +--------------------------------------------------------------------
     A giriş     B nef      C şapel    D kripta      E kule    F galeri  G boss
     yürü kılıç  paravan    kasa Walker diken 1-2-3 baca %+f   Brute
                 çukur      2 Walker   +Spitter
```

İlk iki dakika (A, B, C) bilerek alçak gerilimde tutuldu: jüri her mekaniği bir kez başarıyla dener, tek ölüm riski çukur ve öncesinde checkpoint var.

## Gizli yol

**Gizli alan 1:** Çan kulesinin çıkışında, galeri kapısının üstünde taş bir çıkıntı (x 214-217, y 36) ve duvarı aydınlatan meşaleler var. Tabela 8 de meşale yanındaki duvarı işaret eder. Çıkıntıya kapı eşiğinden kancayla (~4,5 karo) çıkılır. Duvar kırılabilir (`W`, x 218-219, y 37-39; kılıçla 3 vuruş).

Arkasında galerinin üstünden geçen çatı arası (x 220-253, y 37-40) var. Zemini galerinin tavanıdır ve iki yerde çöken bloktur:

- x 230-232: üstüne basınca çöker, oyuncu galeriye düşer (ölüm yok).
- x 246-247: Brute'un devriye alanının sağında. Buradan düşen oyuncu Brute'un arkasına, kalkansız tarafına iner.

Ödül taktik: çatı arasında güvenli nefes alanı ve ikinci gizli geçide erişim. x 230-232 bloğu galeriye düşürür.

**Gizli alan 2:** Çatı arasının ucunda ikinci W duvarı x 246-247, y 37-39'da, hemen altındaki çöken blokların üstünde durur. x 246, y 40 meşalesi duvarın ipucudur. Duvar kırılınca oyuncu doğrudan karışık Brute + Walker denemesinin arka tarafına düşer; aşağıdan yukarı çıkış yoktur, bu tek yönlü kestirme riski ve ödülü açık tutar.

## Tasarım kararları ve gerekçeleri

1. **Kripta kuleden önce.** Önerilen sırada kule, kriptadan önceydi. Haritada sıra kripta → kule → galeri oldu. Gerekçe mekânsal ve zorlukla ilgili: kriptaya inmek, kuleden yukarı çıkmak ve üst galeriden apsise geçmek kilise kesitinde tek kesintisiz yol çiziyor; geri dönüş yok. Ayrıca kriptanın dikenleri `DamageAndReturn` ile affedici, kulenin düşüşleri ise zaman kaybettirir; tavan kancası kriptada öğrenildikten sonra kulede işe yarar. Arena yüksek bir platformda olduğu için yolun tırmanışla bitmesi de doğal.
2. **İlk kanca dersi ölümsüz.** Paravan zıplamayla aşılamaz, düşüş zemine. Çukur ancak ondan sonra ve önünde checkpoint ile gelir.
3. **Ahşap ve demir hep `X`.** Sıralar, paravanın gövdesi, avize, kripta ızgarası, çan boyunduruğu. Taş hep `#`. Kural tek cümle (tabela 4) ve bölüm boyunca hiç bozulmuyor.
4. **Duvar zıplaması yalnız bacada.** `wallJumpHSpeed = 1` ile tek duvar tırmanışı güvenilmez; baca 3 karo genişlikte.
5. **Kanca mesafeleri 8'in altında, 6 civarında.** Zorunlu her kanca hedefi duruş noktasından 4,5-7,3 karo arasında. Menzil ucunda nişan almak ilk bölümde gereksiz zorluk olurdu.
6. **Düşman dozu artan.** Manken → kasa → tek Walker → iki Walker → Spitter (diken üstünde) → Flyer (çöken blok üstünde) → tek Brute → Brute + Walker → boss. Brute hareketi önce tek başına öğretilir, sonra karışımda sınanır.
7. **Arena bloğu dokunulmadı.** Arena prefab'ı geometriyi varsaydığı için blok birebir kopyalandı; karşılaştırma betiği 20 satırın 20'sinde fark bulmadı.

## Doğrulama durumu

- Yapısal denetim (betik): 46 satır × 300 sütun, bütün satırlar eşit uzunlukta ve `##` ile sınırlı; `S` tek; `C`, düşman, kasa, manken, `z`, tabela ve `E`'nin altında katı karo var; hiçbirinin başı tıkalı değil.
- `tools/level_lint.py` (ayar dosyalarından simüle edilmiş zıplama yayı, kanca çekişi ve fırlama uçuşu): yeni haritada **0 hata, 1 uyarı**. Uyarı bilgi amaçlı: simülasyonun en uzak erişilen hücresi (13,24); mevcut kanca fırlatma modeli koro paravanı ve tüm gerçek oyuncu manevralarını kapsamaz.
- Kendi kaba denetimim: kancasız ve duvar zıplamasız modelde oyuncu x 62'de, koro paravanında takılıyor; kanca dersi zorunlu.
- Unity içinde oynanmadı. Paravan fırlaması ve kule çıkışı oynanarak doğrulanmalı.

## Açık sorular

1. Denetleyicinin simülasyonu paravanı kancayla aşıyor, ama hangi hedefin (taş lento mu, taş korkuluk mu) daha okunaklı olduğu oynayarak bakılmalı.
2. Çukurdaki avize `X`: oyuncu fırladıktan sonra avizenin üstüne konabilir. Bu bir kurtarma mı, kafa karışıklığı mı?
3. `%`, `W`, `L` ve `1`-`9` için `LevelLegend` girdisi ve prefab'ı henüz yok; kurucu bilinmeyen karakteri uyarıyla geçer. Lejant genişletilmeden harita bu karakterlerde boş kalır.
4. `@sign` metinleri Türkçe karakter içeriyor; UI fontu ı, ş, ğ, ü, ö, ç kapsıyor mu?
5. Gizli yolların ödülü taktik kestirme ve çatıda nefes alanıdır; yeni toplanabilir asset/lejanta ihtiyaç duymaz.
6. Walker ve Spitter'ın `resetOnPlayerRespawn` ayarı: kripta dönüş bölgeleri diken dönüşünü ölüm saymadığı için Spitter sıfırlanmaz. İstenen bu mu?
7. Baca duvar zıplaması baskı altında ikinci kez sınanmıyor; final sürümde kulenin üst yarısına ikinci bir baca eklenebilir.
