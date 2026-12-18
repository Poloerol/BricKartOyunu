# İhale HCP raporu (18 Aralık 2026)

12.000 rastgele dağıtım kayıtlı profille ihale edildi ve her biri çift dummy (DDS) ile çözüldü.
Puanlar **ortaklığın iki elinin toplam HCP'si**dir (destede 40 HCP).

## HCP eşikleri

| Kontrat | En az | En çok | Yapma oranı (en az değerde) |
|---|---|---|---|
| Part skor | 20 | 23-24 | üst sınırda oyun başlar |
| Zon, majör (8 kart uyum) | 24 | 29 | 23'te %49, 24'te %59, 25'te %69 |
| Zon, majör (9+ kart uyum) | 22-23 | 28 | 22'de %58 (9 kart) |
| Zon, 3NT | 25 | 30 | 24'te %40, 25'te %58, 26'da %75 |
| Zon, minör 5♣/5♦ (8+ uyum) | 27 | 29 | 26'da %55, 27'de %74 |
| Küçük slam, majör | 29-30 | 33 | 8 uyum 30'da %64; 9 uyum 29'da %72 |
| Küçük slam, minör | 29-30 | 33 | 29'da %53 |
| Küçük slam, NT | 31 | 34 | 30'da %46, 31'de %67, 32'de %80 |
| Büyük slam, majör | 33 | 40 | 9 uyum 33'te %66; 10 uyum 31'de %66 |
| Büyük slam, NT | 35 | 40 | 33'te %53, 35'te %71, 36+ %100 |

32 HCP üstünde örnek sayısı azdır (her satırda 50'den az), oranlar yaklaşık alınmalı.
Puan tek başına yetmez: slam için anahtar kartlar (RKCB), oyun için dağılım ve uyum da gerekir.

## Motorun durumu (21+ HCP'li taraf)

| Yapılabilen | Motorun ulaştığı |
|---|---|
| Zon (5.072 durum) | %55 |
| Küçük slam (1.204 durum) | %4 |
| Büyük slam (323 durum) | %2 büyük, %15 küçük slam |

En pahalı hatalar (toplam IMP): fazla yüksek / batış 16.915; kaçan slam 9.994; kaçan zon 9.873.

## Ne denendi: "HCP kapısı"

İhalenin sonuna, toplam gücü tahmin edip kontratı düzelten genel bir kural eklendi ve eşikleri tarandı.

| Biçim | Kazanç (12.000 bord, IMP) | Sorun |
|---|---|---|
| Her teklifi düzeltebilir | ~930 (%1,5) | zorlayıcı/yapay teklifleri eziyor, testler bozuluyor |
| Yalnızca "Pas"ı düzeltir | ~500 (%0,8) | kasıtlı davet reddi vb. 6 testi bozuyor |
| Yalnızca slam | 40-60 | etkisiz |
| Zayıf elde oyun/daveti engelleme | zarar | |

**Sonuç: genel kapı geri alındı, koda eklenmedi.** Kayıp eşik yanlışlığından çok bilgi eksikliğinden geliyor:
motor ortağın gücünü geniş bir aralık olarak biliyor; uyum ve kontroller yeterince sorulmuyor.
"Her elde ideal kontrat" bu yöntemle sağlanamaz.

## Önerilen sonraki işler (sırayla, her biri ayrı ölçülür)

1. **Fazla yüksek / batış** (en pahalı küme): hangi dizilerde oluştuğunu kümeleyip tek tek düzeltmek.
2. **Slam arama:** güçlü ellerde uyum sonrası zorlayıcı devam ve kontrol teklifleri (1♣/1♦/1♥/1♠ sonrası ayrı ayrı).
3. **2NT ve 2♣ açışı sonrası** kantitatif 4NT ve slam devamları.

## Bu oturumda kalıcı olan ihale değişiklikleri

- Pas geçmiş el, ortak 1♠, 3 maça + 5 kupa, 10+ HP: 2♥ (bord 8). Ölçüm: az bordu etkiliyor, zararsız / hafif kazançlı.
- Negatif kontracı: açıcı majörünü tekrarlayınca güce göre Pas / 3M / 4M (bord 2). Ölçüm: kayıtlı profilde kazançlı.
- Testler: 953/953 ve 1329/1329 geçti.

## Sizin bakmanız gerekenler

Kontrol etmenize **gerek yok**: derleme, ihale testleri, toplu ölçümler.

**Elle denemeniz gerekenler** (ekranda görülmedi):
- Düşünme panosu başlığı: "Doğu / Düşünüyor..."
- İhale kutusu ve masa düğmelerinde 3D görünüm
- PBN Dönüştürücü'de "Kaydet" penceresi ve son klasörü hatırlaması
- Bord 2 ve bord 8'i yeniden oynayıp ihaleyi görmek

**Açık:** bord 8'de 4♠ kontratında robot 2 löve eksik aldı; incelemek için kart sırası gerekiyor.

**Commit yapılmadı**; bütün değişiklikler çalışma klasöründe.
