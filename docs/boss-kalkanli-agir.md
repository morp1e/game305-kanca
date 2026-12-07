# Kalkanlı Ağır: boss tasarımı

**Durum:** Bölüm 1 final boss'u için çalışma adı. Yönetmen kararı, Özenç, 2026-11-27. Sayılar başlangıç değeridir; hepsi Ö: oynayarak ayarlanacak.

## 1. Fantezi ve rol

Apsisin ağır muhafızı, oyuncunun kilisede öğrendiği Brute kuralını boss ölçeğine taşır: önden kalkanı aşmaya çalışma, Heavy hedefe kancalanıp mesafeyi kapat, doğru anda arkasına geç ve kalkan indiğinde vur. Farkı, boss'un bu dersi tek bir saldırıda değil, oyuncunun yön ve yükseklik kararlarını birleştiren bir ritimde sınamasıdır.

Oyuncu önündeki 120 derecelik kalkan yayına kılıç sallarsa hasar veremez. Kanca gövdenin erişilebilir yan ya da arka noktasına takıldığında oyuncuyu boss'a çeker; bu tek başına kalkanı indirmez. Boss yere vurup iki yana şok dalgası gönderdiğinde oyuncu ya zamanında zıplar ya da arenanın mevcut kirişlerine kancalanıp yükselerek dalgaların üstünden geçer. İnişini boss'un arkasına veya saldırı sonrası Recover penceresine denk getirirse kılıçla hasar verir. Brute dersinin özü korunur, ancak oyuncu artık devriye, yaklaşma, iki yönlü tehlike ve kanca ankrajını aynı karşılaşmada okur.

Zincirli Bekçi bu dövüşten çıkarılmaz veya yeniden amaçlandırılmaz. Kanatlı Demon görseli ve kancayla sökülen kalkan döngüsü ileride başka bölümde mini boss olarak kalır.

## 2. Çekirdek döngü ve saldırılar

Boss normal durumda oyuncuya dönük devriye gezer. Oyuncuyu fark edince kısa bir Notice verir, sonra mesafeyi Chase ile kapatır. Saldırı seçildiği anda baktığı yönü kilitler; Telegraph ve Active sırasında oyuncuyu izleyip birden dönmez. Her saldırının Recover aşamasında kalkan fiziksel olarak üzerinde kalır ama ön koruması kapanır. Recover bittiğinde kalkan tekrar kalkar.

`Patrol -> Notice -> Chase -> Telegraph -> Active -> Recover -> Patrol/Chase`

Aşağıdaki tüm değerler başlangıç değeridir ve Ö: oynayarak ayarlanacak. Hasar, mevcut oyuncu ölçeğiyle her saldırı veya dalga teması için 1 olarak başlar.

| Saldırı | Evre ve telegraph | Etki, hasar ve hitbox | Kaçış ve cezalandırma penceresi |
|---|---|---|---|
| Kalkan Darbesi | I ve II. 0,75 s. Boss kalkanını omuz hizasına kaldırıp kenarını amber renkte parlatır; metal sürtünmesi ardından kısa, tok bir vuruş sesi verir. | 0,25 s aktif. Boss'un önünde 2,2×1,4 u kutu, 1 hasar. Aynı saldırı döngüsünde bir kez hasar verir. | Geri çekil, zıpla veya üst kirişe kancalanıp arkasına geç. 1,25 s Recover boyunca ön kalkan iner; arkadan ya da önden vurulabilir. |
| Yere Vuruş ve Şok Dalgası | I ve II. 0,85 s. Boss kalkanın ya da silahının alt ucunu baş üstüne kaldırır; zeminde iki yana yayılan çatlak telegraph görünür. Taşta sürüklenme sesi ve alçak bir uğultu eşlik eder. | 0,15 s vuruş anında boss'un iki yanından birer dalga çıkar. Her dalganın hitbox'ı 1,1×0,8 u, tabanı zeminden 0,1 u yukarıda; hasarı 1. I. evrede hız 8 u/s, II. evrede 10 u/s. Ömür en çok 2,1 s, yani duvara ulaşmazsa yaklaşık 16 u menzil. | Dalga yalnız zemin seviyesinde ilerler; zıplama yüksekliği üstünden geçmeye yeter. Alternatif olarak mevcut tavandaki kirişe kancalanıp yüksel. 1,2 s Recover boyunca kalkan iner. |
| Kalkan Hücumu | Yalnız II. 0,75 s. Boss gövdesini öne alır, kalkanın düz kenarı parlar; ağır çizme sürtünmesi duyulur. | En çok 0,5 s boyunca 8 u/s, en fazla yaklaşık 4 u ilerler. Önündeki 2,2×1,4 u kutu 1 hasar verir. Arena duvarına çarparsa hareket hemen biter, geri sekmez. | Zıpla veya kirişten kancayla hücum hattının üstünden geç. Duvara çarpma ya da tam mesafeyi bitirme sonrası 1,35 s Recover başlar ve ön kalkan iner. |

Şok dalgaları boss'un gövde kenarından çıkar, iki yöne aynı anda ilerler ve Ground katmanındaki duvara ulaştığında söner. Duvara çarpıp geri dönmez, oyuncuyu takip etmez. Menzil için 2,1 s ömür sınırı ikinci güvenlik sınırıdır. Dalganın görsel yüksekliği hitbox yüksekliğini açıkça göstermeli; zemin çatlağı yalnız süs olarak kalmamalı, oyuncunun üstünden geçebileceği alçak bir tehlike olduğu okunmalıdır.

## 3. Evreler

| Evre | Can eşiği | Davranış |
|---|---:|---|
| I: Muhafız | 24'ten 12 canın altına kadar | 1,5 u/s devriye ve 2,0 u/s Chase. Kalkan Darbesi ile Yere Vuruş seçilir. 120 derece ön kalkan, saldırı aralarında ve saldırı sırasında açıktır; yalnız Recover'da iner. |
| II: Baskı | 12 canın altı | Eşik geçişi o anki saldırı bittikten sonra sıraya alınır; 1,2 s geçişte kalkan yerinde kalır. Devriye 1,8 u/s, Chase 2,4 u/s olur. Kalkan Hücumu eklenir, dalga hızı 10 u/s olur. Telegraph alt sınırı 0,65 s'dir. 120 derece ön kalkan kırılamaz ve her Recover'da yine iner. |

Başlangıç canı 24, ikinci evre eşiği 12'dir. Yeni saldırı ve hız artışı oyuncunun öğrendiği kuralı değiştirmez: ön yay hâlâ bloklar, Recover hâlâ saldırma fırsatıdır. Evre geçişi kalkanı koparmamalı veya kalıcı biçimde indirmemelidir.

## 4. Kanca ve mevcut arena

Boss gövdesi `Heavy` `HookPullable` olur. Kanca boss'u çekmez; oyuncu temas ettiği gövde noktasına doğru çekilir ve kanca varışı hasar vermez. Ön kalkan kılıç hasarını engeller; oyuncu kanca ile öne çekilince otomatik olarak arka tarafa geçmiş sayılmaz. Oyuncu kancayı üst yan gövdeye atıp yükselen çekişiyle yönünü değiştirerek arkasına düşebilir veya saldırı telegraph'ında mevcut kirişleri kullanarak boss'un üstünden geçebilir.

Mevcut G arenasının iç alanı 28×12 karo, başlangıç işareti `B` x=274 ve tavan kirişleri arena prefab'ında kalır. İki kiriş 4×1 u boyutunda, zemin üstünden 7 u yüksekte ve merkeze göre x=-9..-5 ile x=5..9 aralığındadır. Alt yüzleri kancalanır; oyuncunun 8 u kanca menziliyle yerden erişilebilir. Yaklaşan dalga için kirişe kancalanmak, oyuncuya yatay konumunu da değiştirip karşı tarafa inme olanağı verir. Duvarlar yeni bir platform gibi kullanılmaz; dalgayı durduran arena sınırlarıdır. Mevcut yüzey kanca kuralları izin veriyorsa duvardan kısa yön düzeltmesi yapılabilir, ancak tasarım bunun başarı için şart olmasına dayanmaz. Yeni kiriş veya zemin geometrisi eklenmez.

## 5. Mevcut kodla uygulama önerisi

Her boss aynı temel `BossBrain`, `BossDefinition`, `BossPhase`, `BossAttack`, `BossAttackSelector`, `BossShield`, `BossProjectile` ve `BossArena` çerçevesini kullanabilir. Her boss'un kendi `BossDefinition` varlığı ve kendi faz/saldırı varlıkları olur. Zincirli Bekçi'nin mevcut SO değerleri ile davranışı yerinde kalır.

| Parça | Yeniden kullanım veya değişiklik |
|---|---|
| `BossDefinition`, `BossPhase`, `BossAttackSelector` | Boss başlığı, can, evre eşiği, saldırı havuzu, menzil ve tekrar ağırlıkları veri olarak tanımlanır. Kalkanlı Ağır ve Zincirli Bekçi ayrı `BossDefinition` SO'ları kullanır. Seçici mevcut ağırlıklı ve menzile bağlı seçim davranışını korur. |
| `BossBrain` | Can, hasar, faz kuyruğu, Telegraph/Active/Recover zamanlaması, arena olayları ve ölüm akışı ortak kalır. Yeni boss için Patrol/Notice/Chase locomotion eklenir; Zincirli Bekçi'nin Idle/Select örüntüsü ayrı hareket ayarında korunur. |
| `BossShield` | Zincirli Bekçi'nin sökülebilir kalkanı mevcut politika olarak kalır. Yeni boss için seçilebilir `AttachedGuard` politikası eklenir: kalkan gövdeden ayrılmaz, koruma 120 derecelik ön yayda çalışır ve yalnız Recover boyunca kapanır. Bu, `SetLoose` ile kancaya açılan kalkan davranışından ayrıdır. Faz geçişi mevcut `Break()` davranışını yalnız sökülebilir kalkan politikasında uygular. |
| `BossAttack` ve `BossProjectile` | `Charge` hareketi Kalkan Hücumu için; mevcut `Slam` hareketi iki yönlü dalga başlangıcı için kullanılır. Dalga hızı, hasarı ve ömrü SO'dan ayarlanır. Projectile Ground temasında ve ömrü dolduğunda yok olur; duvar sekmesi eklenmez. Dalganın 1,1×0,8 u hitbox'ı ve görseli prefab ayarıdır. |
| Yeni davranış kodu | Boss'a `Patrol/Notice/Chase` hareketini ve kalkan korumasını saldırı durumundan bağımsız açıp kapatan küçük bir hareket/kalkan politikası gerekir. İlk sürümde ayrı `ShockwaveAttack` zorunlu değildir, çünkü `Slam` zaten iki dalga üretir. Gecikmeli ikinci salım gibi yeni desen istenirse sonra ayrı saldırı davranışı eklenir. |
| `BossArena` | Giriş, kapılar, boss canı, ölümde sıfırlama ve arena kamerası ortak kurulumla kullanılır. İki ayrı sahne veya prefab farklı BossDefinition referansları taşır. Kalkanlı Ağır'ın sıfırlamasında yalnız kendi dalga nesneleri temizlenmelidir. |

Bu ayrım Zincirli Bekçi'nin kanatlı Demon görselini, ilk evrede sökülen kalkanını, ShieldRewind akışını ve ikinci evrede kırılan kalkanını korur. Ortak kalan şey dövüş çerçevesidir; karakter davranışları ve sayıları kendi tanımlarından seçilir.

## 6. Sanat ihtiyacı

Mevcut ThirdParty kaynaklarında doğrudan kullanılabilir, iri, dikey siluetli ve kalkanlı bir boss animasyon seti bulunamadı.

- `Assets/_Project/Data/Visual/Brute.asset` gerçekte Hell Beast görselini kullanıyor. `Assets/ThirdParty/GothicVania/patreon/with-stroke/hell-beast-idle.png` altı adet 55×67 px kare, `hell-beast-breath.png` dört adet 64×64 px kare içeriyor. Kaynak dilimleri 24 PPU'dur ve Patreon README'si CC0 1.0 lisansı verir. Dört ayaklı, kalkansız siluet ile sınırlı klip seti bu boss'un dikey zırh ve kalkan dilini taşımaz. Transform ile büyütmek 16 PPU piksel ızgarasına hizalamaz; doğrudan büyütme yerine yeni çizim gerekir.
- En yakın insan biçimli kaynak `art-reference/third-party/GothicVania/cemetery/skeleton-clothed/` içindeki sekiz tekil 44×52 px PNG karesidir. Cemetery README'si CC0 1.0 der. Kalkanı ve tam animasyonları olmayan bu kareler yalnız oran/poz referansı olabilir.
- Kanatlı Demon Zincirli Bekçi için ayrılır. Kalkanlı Ağır için yeni, 16 PPU ve Point filtreli humanoid siluet çizilmeli. Arena için yaklaşık 4 karo (64 px) boy hedefi 3-6 karo boss standardı içinde kalır. Gövde, geniş kalkan ve ağır silah ayrı katman olmalı; kalkan gövdeye bağlı kalırken Recover'da aşağı döndüğü pozla anlaşılmalı.
- Asgari animasyon teslimi: idle 4 kare, patrol 6 kare, her saldırı için 6-8 kare telegraph ve okunur vuruş karesi, Recover 3-4 kare, hurt 2 kare, stagger 3 kare, death 6-8 kare. Kalkan ayrı sprite olur. Şok dalgası için iki yöne oynatılabilen alçak çatlak/darbe efekti, kısa taş tozu ve anlaşılır bir düşük frekanslı vuruş sesi gerekir.

## 7. Kabul ölçütleri

- G arenası 28×12 karo kalır, boss başlangıcı `B` x=274 olur ve mevcut tavan kirişleri aynı yerlerde kullanılır. Harita veya arena geometrisine yeni platform eklenmez.
- Kalkan kalkıkken 120 derecelik ön yaydan gelen kılıç hasarı engellenir, arka yönden gelen hasar geçer. Her Recover boyunca kalkanın indiği görsel olarak görülür ve bu sırada önden gelen kılıç hasarı geçer. Kalkan hiçbir evrede sökülmez.
- Gövdeye Heavy kanca atışı oyuncuyu boss'a çeker; boss yerinde kalır. Kanca çekişi hasar vermez ve tek başına kalkanı indirmez. Ön kalkanın arkasındaki kılıç koruması değişmez.
- Her saldırıda görsel ve sesli ayrı telegraph vardır. II. evrede hiçbir telegraph 0,65 s altına inmez. Boss Telegraph başlayınca baktığı yönü saldırı bitene kadar korur.
- Yere Vuruş iki dalgayı aynı anda iki yöne çıkarır. Dalga zeminde ilerler, bir oyuncuya en fazla bir kez vurur, duvarda veya 2,1 s sonunda yok olur ve duvardan geri sekmez. Zamanında zıplama ve kirişe kancalanıp yükselme iki geçerli kaçış olarak denenebilir.
- II. evre can 12'nin altına düşünce başlar, o sıradaki saldırı yarıda kesilmez, Kalkan Hücumu eklenir ve kalkan politikası değişmez.
- Oyuncu öldüğünde arena başlangıç durumuna döner: boss canı ve evresi, kalkan, kapılar ve dalgalar temizlenir. Bölüm 1 boss denemesi x=252 checkpoint'inden yeniden başlar.
- İlk kez oynayan 5 kişilik kısa testte en az 4 oyuncu dalga telegraph'ını tanır ve ilk iki deneme içinde zıplama veya kanca ile kaçar. Ustalaşmış bir dövüş 2-3 dakika sürer; bu süre hasar pencereleri ve can değeriyle oynanarak ayarlanır.

## 8. Riskler ve açık kararlar

- Daha hızlı dalga ve Chase, 5 canlık oyuncuda arka arkaya iki hasarı cezalandırıcı yapabilir. Önce I. evre okunaklı kurulmalı; II. evrede hız artışı tek tek ölçülmeli.
- Boss'un büyük silueti kiriş altına ve 12 karo yüksekliğindeki odaya sığmalı. Hedef 4 karo görsel boyu; gövde collider'ı ile görsel pivot ayrı ayarlanmalı.
- Recover penceresi hem arkaya geçmeye hem en az bir-iki kılıç vuruşuna yetecek kadar uzun olmalı. Fazla kısa olursa Brute dersinin sınavı şansa, fazla uzun olursa ön kalkanı önemini yitirir.
- İki dalganın görseli taş zeminde kaybolursa oyuncu doğru zıplama yüksekliğini okuyamaz. Kontrast, gölge yüksekliği ve sesli telegraph birlikte denenmeli.
- Yan duvarların kancalanabilirliği mevcut yüzey katmanından doğrulanmalı. Başarı için zorunlu değildir; zorunlu kaçış ankrajları tavandaki mevcut iki kiriştir.

## Kaynak notu

Bu tasarım, Özenç'in 2026-11-27 tarihli boss kararı ile `docs/bolum-01-kilise.md` G alanı ve `docs/sanat-standartlari.md` boss/piksel standartlarına dayanır. Zincirli Bekçi'nin eski dövüş belgesi `docs/boss-zincirli-bekci.md` içinde mini boss olarak korunur.

## Uygulama durumu

- Ortak BossBrain, faz, saldırı seçimi, arena ve projectile altyapısına `PatrolNoticeChase` ve `AttachedGuard` politikaları eklendi. Zincirli Bekçi'nin `IdleSelect` ve sökülebilir kalkan ayarları mevcut tanımında korunur.
- `Tools/Necrosword/Content/Shielded Heavy'i Kur` üretim adımı Kalkanlı Ağır'ın ayrı BossDefinition, faz, saldırı ve prefab varlıklarını üretir. Bölümün `BossArena` prefabı bu boss'u kullanır; ayrıca `BossArena_ChainedWarden` korunur.
- Yere Vuruş için I/II evre dalgaları sırasıyla 8 ve 10 u/s, 2,1 s ömür, 1,1×0,8 u hitbox ile kurulur. Dalga tabanı zeminden 0,1 u yüksekte başlar ve Ground temasında yok olur.
- Görseller `Art/Placeholder/ShieldedHeavy` altındaki düz renk PNG placeholder’lardır; Unity fabrikası içe alırken 16 PPU, Point filtre ve sıkıştırmasız ayar yapar.
- EditMode ve PlayMode testleri eklendi. Unity EditMode/PlayMode testleri bu çalışma ortamında çalıştırılmadı; QA bunları editörde çalıştırmalıdır.
