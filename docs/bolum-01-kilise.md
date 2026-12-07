# Bölüm 01: Kilise

**Sürüm:** taslak v0.2 (2026-12-03) · Gri kutu harita, oynanarak ayarlanacak. Harita dosyası `Assets/_Project/Data/Levels/Level_01.txt`, biçim `docs/bolum-kurma.md`. Bağlayıcı ölçüler `docs/bolum-metrikleri.md` (Seçilen profil); bu belgedeki hareket sayıları oradan gelir, burada tekrar hesaplanmaz.

## Amaç ve süre hedefi

Kilise, oyunun ilk mekânı ve oyuncunun Necrosword'un üç fiilini (koş-zıpla, kılıç, kanca) öğrendiği yerdir. Bölüm her mekaniği önce düşünce ölüm olmayan bir yerde öğretir, sonra baskı altında sınar, en sonda bükerek birleştirir. Bölümün sonunda Kalkanlı Ağır, oyuncunun ağır hedefe çekilme, ön kalkanı okuma ve Recover'da vurma becerisini sınar.

| Hedef | Süre |
|---|---|
| İlk 2 dakika (jürinin oynayacağı kısım) | Giriş, nef ve yan şapel: yürüme, zıplama, kılıç, ilk kanca, ilk çukur, kasa çekme, ilk Walker |
| İlk oynayışta boss'a kadar | 5-7 dakika |
| Boss | 2-3 dakika |
| Ustalaşmış koşu | 2 dakikanın altı |

## Harita özeti

- Boyut: **300 sütun × 46 satır** (değişmedi). Satırlar 300 karakter; boş hücre boşluk karakteridir.
- Başlıklar: `@name Level_01`, `@theme church`, `@killHeight -6`, `@cameraPadding 1`, dokuz `@sign` satırı (metinler değişmedi).
- Ölümcül düşüş yalnız nefteki çukurda var (x 80-87, zemin dibine kadar açık). Diğer bütün düşüşler bir zemine iner. `@killHeight -6` ve `@cameraPadding 1` değişmedi: en alçak zemin yine y 0-11 kütlesinin üstünde, doğuş yükseldiği için kamera sınırına (y -1) yaklaşmıyor.
- Karakter sayımları: `#` 6292, `%` 7, `1`-`9` birer, `B` 1, `C` 9, `E` 1, `L` 32, `S` 1, `W` 16, `X` 38, `^` 18, `b` 2, `d` 1, `f` 1, `k` 1, `t` 1, `w` 3, `z` 4, `~` 108
- Ölçü tavanları: oyuncu rotasındaki her yürünebilir yüzeyde tavan ≥ 4 karo; yalnız boss arenasının 3 karoluk kapıları istisna (arena deseni, aşağıda). Zıplama beklenen yerlerde tavan ≥ 7.

## Bölge tablosu

Bölüm altı bölgedir. Haritadaki eski A-G harfleri kesit başlıklarında korunur; kule (E) ve üst galeri (F) tek bölgede (5) birleşir.

| Bölge | Sütun (x) | Kilisedeki karşılığı | Öğretilen | Sınanan / bükülen | Düşmanlar | Checkpoint |
|---|---|---|---|---|---|---|
| 1 (A) | 2-45 | Kapı sahanlığı, cephe kapısı, narteks | Yürüme, zıplama, kılıç ve kancayla fırlayıp ilk vuruşu güçlendirme (manken + taş hedef) | Güvenli alanda hedefe tutunma ve 0,45 sn penceresini deneme | `d` manken | x 42 |
| 2 (B) | 46-105 | Nef: yüksek kemerli tavan, sütunlar, sıralar, koro paravanı | Kanca: taşa saplanma, ahşap/demirin tutmadığı | 8 karo ölümcül çukur, demir avize tuzağı | | x 75 (çukur öncesi) |
| 3 (C) | 106-141 | Yan şapel: sunak, kürsü sahanlığı | Kancayla kasa çekme, Walker'ı çekip vurma | İki Walker, biri sahanlıkta | `k`, 2 `w` | x 109 |
| 4 (D) | 142-197 | Kripta: merdivenle inilen mezar koridoru, dikenli bölmelerde yüksek tonoz | Diken ve dönüş bölgesi | 6 karoluk iki diken bölmesi, kanca + zıplama Spitter menzilinde | `t` | x 150, x 173 (ada) |
| 5 (E+F) | 198-255 | Çan kulesi (198-219) ve üst galeri + gizli çatı arası (220-255) | Baca duvar zıplaması, çöken blok, Brute'u okuma | Çöken basamakta Flyer, 8 karo yüksek galeride Brute, sonra Brute + Walker | `f`, `b` ×2, `w` | x 208, x 207, x 222, x 252 |
| 6 (G) | 256-299 | Apsis: Kalkanlı Ağır arenası ve çıkış kapısı | Brute dersi: Heavy kanca, 120 derece ön kalkanı okuma, Recover'da vurma | Yer darbesi dalgasından zıplayarak veya kancayla kaçış | Kalkanlı Ağır | (arena içi sıfırlama boss belgesinde) |

Checkpoint aralıkları (x): S 4 → 42 → 75 → 109 → 150 → 173 → 207 / 208 → 222 → 252 → B 274. En geniş aralık 41 sütun; tümü metrik belgesindeki 42 karo sınırının ve Unity testindeki 60 sütunun altında.

## Bölgeler ve harita kesitleri

Kesitlerde soldaki `y` değeri harita yüksekliğidir (y=0 en alt satır). Alt satırdaki `x` işaretleri sütun numarasıdır. Kesitler haritadan betikle üretildi.

### 1 (A): Giriş ve narteks (x 2-45)

```text
y26 ##          ~~                                ##
y25 ##          ~~                                ##
y24 ##          ~~                                ##
y23 ##          ##                                ##
y22 ##          ####################################
y21 ##          ##          ###           ###     ##
y20 ##          ##           #             #      ##
y19 ##          ##           ~             ~
y18 ##        L ##           ~             ~
y17 ##                       ~      L      ~
y16 ##  S                    ~             ~    L
y15 ########1      L         ~             ~
y14 #########                ~ #      ###  ~
y13 ##########               ~ ####   ###  ~
y12 ###########      ### 2 d ~ ####   ###  ~  C
y11 ################################################
y10 ################################################
y 9 ################################################
    x0        x10       x20       x30       x40
```

Oyuncu kilisenin dışında, cephe kapısının önündeki taş sahanlıkta başlar (`S` x 4, y 16). Sahanlık x 2-7'de 4 karo yüksek; sağında 1'er karoluk üç basamak (x 8-10) zemine (y 12) iner. Tabela 1 ilk basamakta (x 8, y 15): doğuştan 4,1 karo uzakta, 5,5 karoluk plakası x 5,75-11,25 aralığını kaplar ve John'un kutusuyla (x 4,1-4,9) çakışmaz. Doğuşta kamera (sol sınıra dayalı, merkez yaklaşık x 14, y 17,25) görüşün yaklaşık %37'sinde katı karo görür; eski doğuşta (y 12) bu oran %47'ydi. Lint'in sınırsız hesabı daha düşük çıkar.

Kapıdan girince narteks: kemerli tavan y 22 (tek kat; tavanın üstündeki ikinci taş sıra kadrajı ağırlaştırdığı için kaldırıldı), iki `~` sütun ayağı, yükselen üç engel. Eşik (x 17-19) 1 karo, yürüyerek aşılır. Taş hedef (x 27) 3 karo, vaftiz kurnası (x 28-30) 2 karo, kürsü (x 34-36) 3 karo: bunlar bilinçli zıplama basamaklarıdır, yürüme basamağı değildir. Seçilen tepe 4,4 karo, üstlerinde en az 7 karo tavan var; metrik belgesi 2-3 karoyu zıplama basamağı sayar. Tabela 1 tam bu "bas: zıpla, tut: yüksel" dersini verir. Manken (`d`) taş hedefin solunda, tabela 2'nin yanında: oyuncu kılıcı ilk 15 saniyede dener. Bu bölgede düşme, düşman ve diken yok.

Taş hedef x 27, y 12-14'te mankenin sağında durur. Oyuncu sağından kancayı taşa saplayıp çekiş sonunda sola fırlayabilir; güzergâh mankenin önünden geçer. Tabela 2 kılıcı tanıtır ve fırlamadan sonraki ilk 0,45 saniyede ilk vuruşun %50 güçlendiğini söyler. Manken hasar tehdidi taşımaz, başarısız deneme zemine döner.

### 2 (B): Nef (x 46-105)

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
y24   ##      ##    ~         ##  ~                 ~  ##         ##
y23   ##      ##    ~         ##  ~                 ~  ##         ##
y22 ####      ##    ~         ##  ~                 ~  ##         ##
y21   ##      ##    ~ ####    ##  ~         L       ~  ##         ##
y20   ##      ##    ~         ##  ~                 ~  ##
y19           ##    ~         ##  ~       ####      ~  ##
y18           ##    ~         ##  ~     ########    ~  ##
y17                 ~             ~    ###    ###   ~
y16 L               ~L ##  L      ~  ###      ~~##L ~         L
y15                 ~  ##        L~           XX    ~
y14                 ~  XX         ~  ~              ~
y13                 ~  XX         ~  ~            ~ ~
y12       3  XXX  4 ~  XX         ~C ~            ~ ~XXX  XXX
y11 ####################################        ####################
y10 ####################################        ####################
y 9 ####################################        ####################
          x50       x60       x70       x80       x90       x100
```

Tavan y 26-31 arasında kemerli; nef kilisenin en yüksek ve en geniş yeri olarak okunur. x 54-55, 70-71 ve 95-96'da y 18-24'e inen üç çift taş sarkıt geniş üst boşluğu böler; ana rota y 12'de kalır. İlk kanca dersi güvenli: koro paravanı (x 63-64) 5 karo yüksek; alt üç sırası ahşap `X`, üstü taş `#`. Üstündeki taş lento x 62-65'te artık y 21'de (eski y 20): paravanın tepesinde durana 4 karo baş boşluğu kalır. Tabela 3 kancayı, tabela 4 ahşap ve demirin tutmadığını söyler. Başarısız deneme zemine düşer, ölüm yok.

Paravandan sonra checkpoint (x 75) ve ilk baskı: 8 karo genişliğinde, dibi açık çukur (x 80-87). Seçilen koşu zıplaması düz boşlukta 8,1 karo taşır; bu sınırın kendisi olduğu için çukur zorunlu bir zıplama geçişi sayılmaz, kanca geçişidir. Çukurun üstünde taş kemer var. Kemer ayaklarının alt yüzü y 16'ya çekildi (eski sol y 15, sağ y 14): çukurun iki kıyısında (x 77-78 ve x 89-90) zeminde 4 karo baş boşluğu kalır, eskiden 3 ve 2 karoydu. Kilit taşı alt yüzü y 18, çukur kenarından yaklaşık 5,8 karo (kanca menzili 8). Uzak yarıda alçak asılı demir avize (`X`, x 86-87, y 15) daha yakın ve çekici görünür ama kancayı geri çevirir: tabela 4'ün dersi burada sınanır. Çukurdan sonra x 88-116 arası iniş ve nefes alanı: düz zemin, yalnız 1 karoluk sıralar (`X`, x 93-95 ve 98-100).

### 3 (C): Yan şapel (x 106-141)

```text
y26   ##
y25   ####################################
y24   ####################################
y23   ####################################
y22   #####         #########        #######
y21   ##               ###              ####
y20                                       ##
y19                                       ##
y18             L    L                    ##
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

Değişmedi. Checkpoint ve tabela 5'in hemen ardından sunak (4 karo yüksek) üstünde bir kasa (`k`): oyuncu kancayla kasayı kendine çeker. Ölüm, düşman ve süre baskısı yok. Tabela 6'dan sonra ilk Walker düz zeminde tek başına; ikinci Walker 1 karo yüksek kürsü sahanlığında devriye gezer. İkisi aynı anda görüş alanına girebilir: kanca-çek-vur ritmi ilk kez iki hedefle sınanır.

### 4 (D): Kripta (x 142-197)

```text
y13         ####################################################
y12 #       ####################################################
y11 ##      ##############XXXX###XXX##XXX###XXXX################
y10 ##      #############                       ################
y 9 ####    #############                       ################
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

Şapelin sonunda 2 karoluk basamaklarla kriptaya inilir. Koridorun alçak kısmında tavan y 9 (iç yükseklik 5 karo). Dikenli iki bölmenin üstünde (x 161-183) tonoz y 11'e kaldırıldı: iç yükseklik 7 karo, yani Seçilen tam zıplaması (4,4 tepe + 1,8 kutu = 6,2) tavana çarpmadan sığar. Eski ızgara deseni (`X`) aynı sütunlarda yeni tavan satırına (y 11) taşındı. Diken davranışı `DamageAndReturn`: dikene düşmek bir can yakar ve son girilen `z` noktasına döndürür.

1. **Öğret:** checkpoint, tabela 7, `z`, ardından zıplanarak aşılan 3 karo diken (x 157-159).
2. **Sına:** 6 karo diken (x 164-169). Kalkış x 163, iniş x 170. 6 karo, düz boşluk için %80 payı olan 6,5 karonun altında; koşarak zıplama yeter. Tavan ızgarası ile taş arası okuma ve kanca isteğe bağlıdır.
3. **Ada** (x 170-174): `z` ve checkpoint (x 173). 5 karo koşu payı.
4. **Bük:** 6 karo diken (x 175-180), kalkış x 174, iniş ara ada (x 181-183, `z`). Ara adadan 3 karo dikeni (x 184-186) zıplayarak aşmak gerekir (bu bölmede tavan y 9). Koridorun sonundaki Spitter (x 192) oyuncu ara adaya inince menziline girer: oyuncu önce mermiyi kılıçla sektirir ya da zamanlar, sonra zıplar.

Koridorun kule dibine açılan kapısı (x 203-204, taş ayağın altı) 3 karodan 4 karoya yükseltildi.

### 5 (E+F): Çan kulesi ve üst galeri (x 198-255)

Kule (x 198-219):

```text
y45     ########################
y44     ########################
y43     ##                  WW
y42     ##                  WW L
y41     ##                  WW
y40     ##              L   WW
y39     ##              ########
y38     ##    XXXXXXX
y37     ##      ~~~
y36     ##      ~~~
y35     ##      ~~~
y34     ##            f
y33     ##
y32     ##
y31     ##
y30     ##                L ####
y29     ##                  ####
y28     ##               #######
y27     ##                  ####
y26     ##                  ####
y25     ##            %%    ####
y24     ##                  ####
y23     ##     L            ####
y22 ######         ##       ####
y21 ######         ##       ####
y20 ######       C ##       ####
y19 ######   ###################
y18 ######   ##             ####
y17 ######  ###             ####
y16 ######   ##             ####
y15 ######   ##             ####
y14 ######   ##             ####
y13 #######  ##             ####
y12 ######   ##             ####
y11 ######   ##             ####
y10 ###### L ##             ####
y 9 ######  ###             ####
y 8          ##       L     ####
y 7   L                     ####
y 6                         ####
y 5                         ####
y 4             8 C         ####
y 3 ############################
y 2 ############################
y 1 ############################
          x200      x210      x2
```

Kripta koridoru kule dibine açılır. Kule dibi kapalı bir oda: checkpoint ve tabela 8. Sol duvar ile taş ayak (x 203-204) arasında 3 karo genişliğinde baca (x 200-202) y 9'dan y 19'a çıkar. Bacada zikzak dizilmiş üç taş dinlenme çıkıntısı var ((202,9), (200,13), (202,17)), aralarında 4 karo: duvar zıplaması ya da kancayla çıkılır. Duvar zıplaması değerleri (2,6 karo yükseliş, 3,2 karo yatay itiş) `docs/bolum-metrikleri.md` §1'dedir; eski belgedeki `wallJumpHSpeed = 1` varsayımı geçersiz, tek duvarda tırmanma da mümkün, baca dersi tasarım tercihi olarak kalır. Bacadan düşen kule dibine iner, ölüm yok.

İkinci katta checkpoint (x 207). Merdiven: zeminden yükselen taş kaide (x 209-210, üstü y 22; eskiden aynı yerde havada çöken blok vardı ve altındaki zeminde 2 karo baş boşluğu bırakıyordu), çöken blok `%` (x 212-213, y 25), duvara yaslı taş çıkıntı (x 215-217, y 28). Yükselişler 3 / 3 / 3 karo, çıkıntıdan galeri zeminine 2 karo. Çöken bloğun altında zeminde 5 karo boşluk var. Flyer (x 212, y 34) çöken blok ve çıkıntıda dalış yapar.

Üst galeri ve gizli çatı arası (x 214-257):

```text
y45 ##########################################  ##
y44 ##########################################  ##
y43     WW                        L WW      ##  ##
y42     WW L                  L     WW    L ##  ##
y41     WW                          WW      ##  ##
y40 L   WW                          WW      ##  ##
y39 ################%%%#############%%########  ##
y38                                             ##
y37                                             ##
y36                                             ##
y35                                             ##
y34             L           L           L       ##
y33                                
y32                                
y31         C 9      b        b       w   C
y30   L ##########################################
y29     ##########################################
          x220      x230      x240      x250
```

Galeri 8 karo yüksek (y 31-38, tavan y 39), x 218'den arena kapısına kadar 40 karo uzun: Brute dövüşü için metrik belgesindeki ≥ 8 karo yükseklik ve ≥ 1 ekran genişlik sağlanır. Eski galeri 5 karoydu ve alçak taş lentolar (y 35) yer yer 4 karoya iniyordu; lentolar kaldırıldı. Önceki `~` ışık şeritleri 1 px dikey çizgi gibi okunduğu için kaldırıldı; galeri aydınlatmasını arka plan ve pencere kaynakları taşır. Kule ile galeri arasındaki asılı taş (x 218-219, y 34-35) kaldırıldı. Checkpoint x 222 ve tabela 9'dan sonra Brute x 231 tek başına gelir; ikinci deneme x 240'taki Brute ile x 248 Walker'ı karıştırır. x 252 checkpoint'i karışık karşılaşmadan sonra güvenli sıfırlamadır. Buradan arena B x=274'e 22 karo düz yol vardır.

### 6 (G): Kalkanlı Ağır arenası ve çıkış (x 256-299)

```text
y45 ##  ################################        ##
y44 ##  ################################        ##
y43 ##  ################################        ##
y42 ##  ##                            ##        ##
y41 ##  ##                            ##        ##
y40 ##  ##                            ##        ##
y39 ##  ##                            ##        ##
y38     ##                            ##        ##
y37     ##                            ##        ##
y36     ##                            ##        ##
y35     ##                            ##        ##
y34     ##                            ##
y33 
y32 
y31                     B                   E
y30 ##############################################
y29 ##############################################
y28 ##############################################
y27 ##############################################
          x260      x270      x280      x290
```

Arena iç alanı (28×12, x 260-287, y 31-42), `B` (x 274), yan duvarlar ve 3 karoluk kapılar `tools/level_lint.py` içindeki `BOSS_ARENA_PATTERN` denetimiyle sabittir ve değişmedi. Kapıların 3 karo baş boşluğu bu yüzden tek bilinçli `MIN_CEILING` uyarısıdır. Değişen yalnız arena dışı: çatı üstündeki en üst satır (y 45) dolduruldu (eskiden 1 karo tavanlı, erişilemeyen bir çatı yüzeyi bırakıyordu) ve `E`'nin (x 294) sağındaki dış duvarda y 31-34 arasında 4 karoluk çıkış kapısı açıldı. Bu kapı harita kenarıdır: oyuncu `E` tetikleyicisine kapıdan önce girer. Eski haritadaki "x 290-297 ve x 298 geçilemez boşluk" hataları gerçek boşluk değil, harita kenarı ve çatı artefaktıydı.

Kalkanlı Ağır bu sabit alanda başlar ve Brute'un ağır hedef kuralını sınar: 120 derece ön kalkan, arkadan hasar ve her Recover'da inen kalkan. Boss'un yere vuruşu iki yana zemin dalgası gönderir; oyuncu dalgayı zıplayarak veya arena prefab'ındaki kirişlere kancalanarak aşar. Saldırı ritmi, değerler ve kanca kullanımı `docs/boss-kalkanli-agir.md` içindedir.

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
     1 giriş     2 nef      3 şapel    4 kripta      5 kule + galeri  6 boss
     yürü kılıç  paravan    kasa Walker diken 1-2-3 baca %+f   Brute
                 çukur      2 Walker   +Spitter
```

İlk iki dakika (1-3) bilerek alçak gerilimde tutuldu: jüri her mekaniği bir kez başarıyla dener, tek ölüm riski çukur ve öncesinde checkpoint var.

## Gizli yol

**Gizli alan 1:** Çan kulesinin tepesinde, galeri tavanıyla aynı hizada taş bir çıkıntı (x 214-217, üstü y 39) ve duvarı aydınlatan meşale (x 214, y 40) var. Tabela 8 de meşale yanındaki duvarı işaret eder. Çıkıntıya kuledeki ahşap boyunduruğun (`X`, x 204-210, y 38) üstünden 1 karo yukarı zıplamayla ya da galeri zemininden kancayla çıkılır. Duvar kırılabilir (`W`, x 218-219, y 40-43; 4 karo yüksek, kırılınca 4 karo kapı).

Arkasında galerinin üstünden geçen çatı arası (x 220-253, y 40-43, 4 karo iç yükseklik) var. Zemini galerinin tavanıdır (y 39) ve iki yerde çöken bloktur:

- x 230-232: üstüne basınca çöker, oyuncu galeriye düşer (ölüm yok).
- x 246-247: Brute'un devriye alanının sağında. Buradan düşen oyuncu Brute'un arkasına, kalkansız tarafına iner.

**Gizli alan 2:** Çatı arasının ucunda ikinci W duvarı x 246-247, y 40-43'te, hemen altındaki çöken blokların üstünde durur. x 244, y 43 meşalesi duvarın ipucudur. Duvar kırılınca oyuncu karışık Brute + Walker denemesinin arka tarafına düşer; aşağıdan yukarı çıkış yoktur.

Çatı arası eskisinden 3 karo yukarı taşındı (zemin y 36 → y 39) çünkü altındaki galeri 8 karo yüksekliğe çıktı. Kule tavanı da bu yüzden y 43'ten y 44'e kalktı.

## Tasarım kararları ve gerekçeleri

1. **Kripta kuleden önce.** Haritada sıra kripta → kule → galeri: kriptaya inmek, kuleden yukarı çıkmak ve üst galeriden apsise geçmek kilise kesitinde tek kesintisiz yol çiziyor. Kriptanın dikenleri `DamageAndReturn` ile affedici, kulenin düşüşleri zaman kaybettirir.
2. **İlk kanca dersi ölümsüz.** Paravan zıplamayla aşılamaz, düşüş zemine. Çukur ancak ondan sonra ve önünde checkpoint ile gelir.
3. **Ahşap ve demir hep `X`.** Sıralar, paravanın gövdesi, avize, kripta ızgarası, çan boyunduruğu. Taş hep `#`. Kural tek cümle (tabela 4) ve bölüm boyunca bozulmuyor.
4. **Duvar zıplaması dersi bacada.** Seçilen duvar zıplaması 2,6 karo yükseliş ve 3,2 karo itiş verir (`docs/bolum-metrikleri.md`); baca 3 karo genişlikte, itiş karşı duvara ulaşır.
5. **Kanca mesafeleri 8'in altında.** Zorunlu kanca hedefleri kalkıştan ekranda görünür (lint `HOOK_TARGET_VISIBLE` hatasız).
6. **Düşman dozu artan.** Manken → kasa → tek Walker → iki Walker → Spitter (diken üstünde) → Flyer (çöken blok üstünde) → tek Brute → Brute + Walker → boss.
7. **Arena bloğu dokunulmadı.** 28×12 iç alan, yan duvarlar ve kapılar `BOSS_ARENA_PATTERN` ile birebir.
8. **Tavan ölçüsü (v0.2).** Oyuncu rotasında tavan ≥ 4 karo, savaş alanı ≥ 8, zıplama beklenen bölmede ≥ 7. Bu sürümde 0-2 karoluk bütün tavanlar ve 3 karoluk geçitler (arena kapıları dışında) açıldı.

## v0.2 değişiklik özeti (2026-12-03)

| Bölge | Koordinat | Değişiklik | Gerekçe |
|---|---|---|---|
| 1 | x 2-10, y 12-15 | Taş sahanlık + 1 karoluk üç basamak; `S` (4,12) → (4,16); tabela 1 (6,12) → (8,15); meşale (10,14) → (10,18) | Doğuş kadrajı %47 → ~%37 katı; tabela doğuştan 4,1 karo, plaka John'u örtmüyor |
| 1 | x 14-45, y 23 | Narteks tavanının ikinci taş sırası kaldırıldı | Doğuş kadrajı |
| 2 | (77-78,15), (89-90,15), (90,14) | Kemer ayakları y 16'ya çekildi | Çukur kıyısında tavan 3 / 2 → 4 |
| 2 | x 62-65 | Lento y 20 → y 21 | Paravan tepesinde tavan 3 → 4 |
| 4 | x 161-183, y 9-11 | Diken bölmelerinin tonozu y 11'e kalktı, ızgara deseni taşındı | 6 karo diken geçişi Seçilen tam zıplamasıyla güvenli |
| 4 | (203-204, 7) | Kule dibi kapısı 3 → 4 karo | Koridor ölçüsü |
| 5 | x 209-210, y 20-22 | Havadaki çöken blok yerine zeminden kaide | Altında 2 karo tavan kalıyordu |
| 5 | x 214-257, y 31-45 | Galeri 5 → 8 karo; çatı arası, W kapıları, çıkıntı ve meşaleler 3 karo yukarı; W kapıları 3 → 4 karo | Brute alanı ≥ 8; asılı taş (218-219, 34-35) ve lentolar kaldırıldı |
| 5-6 | y 45, x 198-289 | Çatı üst satırı dolduruldu | 1 karo tavanlı erişilemeyen çatı yüzeyi |
| 6 | (298-299, 31-34) | Dış duvarda çıkış kapısı | Harita kenarı lint artefaktı (x 298 "geçilemez") |

Unity tarafında koordinatı değişen noktalar: doğuş (4,12) → (4,16); tabela 1 (6,12) → (8,15); `BackgroundCoverageKnownIssueTests` örneği (8,12) artık taş basamağın içinde; galeri/çatı arası nesneleri (W, `%`, meşaleler) 3 karo yukarıda. Checkpoint, düşman, kasa, manken, B ve E koordinatları değişmedi; `PlayerHazardReturnScenePlayModeTests` başlangıcı (181,5; 5) aynı zeminde, sağındaki 3 karoluk diken değişmedi.

## Doğrulama durumu

- `python3 -B tools/level_lint.py Assets/_Project/Data/Levels/Level_01.txt --profile tools/level_metrics/Secilen.json`: 0 hata, 31 uyarı (29 `GAP_CLASS`, 1 galeri kapısı `MIN_CEILING`, 1 en uzak erişim bilgisi); çıkışa erişim evet; erişilebilir durulabilir hücre 399; `SPAWN_FRAMING`, `SIGN_OVERLAP`, `HOOK_TARGET_VISIBLE` temiz.
- `python3 -B -m unittest tools.level_lint_test`: 35 test geçti.
- `MIN_CEILING` tavanın üstündeki W'yi katı sayar. Yalnız gövdesi W ile kesişen veya W üstünde sahte duruş oluşturan düğümler tavan ölçümünden atlanır.
- Duvar tırmanışı kenarları gövde çarpışmasını profilsiz ve profilli modda denetler. Bu, x 217 civarındaki tavandan geçen geçersiz kenarı kapatır; Level_01'de en uzak erişim eski araçtaki 33 geçişten 35 geçişe çıkar.
- Bu lint revizyonunda Unity yeniden çalıştırılmadı; sahne haritadan yeniden kurulmadı.

## Açık sorular

1. Paravanı hangi taş hedefle (lento mu, taş korkuluk mu) aşmanın daha okunaklı olduğu oynayarak bakılmalı.
2. Çukurdaki avize `X`: oyuncu fırladıktan sonra avizenin üstüne konabilir. Bu bir kurtarma mı, kafa karışıklığı mı?
3. Arena kapıları 3 karo: metrik belgesindeki kapı ölçüsü (2 × 3,5) arena desenini değiştirmeden sağlanamıyor. Desen gevşetilirse kapılar 4 karoya çıkarılabilir.
4. Walker ve Spitter'ın `resetOnPlayerRespawn` ayarı: kripta dönüş bölgeleri diken dönüşünü ölüm saymadığı için Spitter sıfırlanmaz. İstenen bu mu?
5. Baca duvar zıplaması baskı altında ikinci kez sınanmıyor; kulenin üst yarısına ikinci bir baca eklenebilir.
6. Kanca sonrası 9 karo güvenli iniş: çukurdan sonra zemin var, kanca gym'inde ölçülmeli.
