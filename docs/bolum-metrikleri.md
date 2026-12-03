# Bölüm metrikleri (v0.1, 2026-12-03)

Bu belge bölüm tasarımının bağlayıcı ölçüleridir. Ölçek temeli `sanat-standartlari.md` §2 (v0.5): 1 karo = 1 birim; John görsel 40 px = 2,5 karo, çarpışma kutusu 0,8 × 1,8; kamera her ekranda 30 × 16,875 karo gösterir. Hareket değerleri Özenç'in seçtiği **Seçilen** profilidir (`Data/Tuning/MovementProfiles/Secilen.asset`, `PlayerMovementTuning.asset` ile aynı). Kanca değerleri `GrappleHookTuning.asset`.

Sayılar el hesabı değildir: `tools/level_lint.py --profile tools/level_metrics/Secilen.json` oyunun `MovementMath` mantığını simüle ederek üretir. Bir değer değişirse önce tuning değişir, sonra bu tablo araçla yeniden üretilir.

## 1. Oyuncunun yapabildikleri (Seçilen)

| Ölçü | Değer | Not |
|---|---|---|
| Koşu hızı | 13,75 karo/sn (5,5 boy/sn) | |
| Tam zıplama tepesi | 4,4 karo (1,76 boy) | tuşa tepeye kadar basılı |
| Kısa zıplama tepesi | 0,87 karo | tuş hemen bırakılmış |
| Havada kalma | 0,64 sn | aynı yükseklikte iniş |
| Düz boşluk, duran / koşarak | 7,7 / 8,1 karo | kenardan kenara, kutu genişliği düşülmüş |
| +1 / +2 / +3 karo yükselişte boşluk (koşarak) | 7,5 / 6,9 / 6,3 karo | |
| Duvar zıplaması | 2,6 karo yükseliş, 3,2 karo yatay itiş | |
| Kanca menzili | 8 karo | |
| Kancayla düz boşluk / yukarı tırmanış | 8 / 8 karo (menzil sınırı) | engelsiz üst sınır; iniş güvenliği gri kutuda ölçülür |

**Tasarım payı:** zorunlu geçişlerde ölçülen sınırın %80'i kullanılır (düz boşluk ≤ 6,5, +2 yükselişte ≤ 5,5 karo); sınırdaki atlayışlar yalnız isteğe bağlı ödül yollarında.

## 2. Mekân kuralları (stüdyo seçimi)

Bunlar kaynaklı araştırmaya ve oyunun ölçüsüne dayanan başlangıç seçimleridir; gri kutu testinde güncellenebilir. Lint kuralı olan satırlar araçla denetlenir.

| Kural | Değer | Gerekçe | Lint |
|---|---|---|---|
| En düşük yürünebilir tavan | 3,5 karo (3'ün altı hata) | 2,5 karo görsel + 1 karo pay | MIN_CEILING |
| Standart koridor | net 4 karo yükseklik | tam zıplama beklenmeyen geçiş | MIN_CEILING uyarı |
| Zıplama beklenen alan | tavan ≥ tepe + kutu = 4,4 + 1,8 ≈ 6,5 karo | tavana çarpma tasarım değilse | |
| Savaş alanı | net ≥ 8 karo yükseklik, ≥ 1 ekran genişlik | düşman telegraph'ı ve zıplayarak kaçış | |
| Kapı | net 2 × 3,5 karo | | |
| Basamak | ≤ 1 karo yürüyerek; 2-3 karo zıplama basamağı | | |
| Boşluk sınıfı | her boşluk "zıplama / kanca gerekir / geçilemez" diye işaretli; geçilemez ve hedefsiz boşluk yasak | | GAP_CLASS |
| Kanca hedefi | kanca gerektiren her geçişte hedef kalkış noktasından ekranda görünür | oyuncu görmediği yere atış yapmaz | HOOK_TARGET_VISIBLE |
| Kanca inişi | fırlama sonrası en az 9 karo güvenli iniş (ölçülen 8,6) | | |
| Doğuş kadrajı | doğuşta görüşün ≤ %40'ı katı karo | | SPAWN_FRAMING |
| Tabela | doğuştan ≥ 2 karo uzak, plaka oyuncuyu örtmez | | SIGN_OVERLAP |
| Checkpoint | yatayda ≤ 42 karo (1,4 ekran); ölümcül boşluktan önce | | |
| Bölge boyu | 1,2-2 ekran | W5 bölge şablonu | |

## 3. Süreç

1. Kanca ve zıplama "gym" odası: bu tablonun her satırı bir test parçası.
2. Gri kutu (`Level_01.txt`), her kayıtta `level_lint --profile Secilen` hatasız.
3. Kör oyun testi (Özenç ve ekip).
4. Sanat geçişi, tekrar test.
