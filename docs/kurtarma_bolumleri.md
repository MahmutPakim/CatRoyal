# Kurtarma bölümleri tasarımı

Kedi kral bir yere sıkışır, tehlike ona yaklaşır, oyuncu eşleşmelerle onu kurtarır. Ekranın üstü sahne, altı tahtadır.
Kurallar GDD 10.2'de, bölüm dosyaları `veri/kurtarma/` içinde, sahnelerin kodu `Unity/Assets/Sunum/UI/Kurtarma/` altındadır.

## Karar özeti

- **Sıklık:** 6. bölümden başlayarak 6 bölümde bir; 60. bölümden sonra 12 bölümde bir.
- **Ortak tema:** kedilerin sevmediği şeyler. Su, elektrikli süpürge, kapana kısılmak, arılar, kocaman bir kuş. Hepsi
  bir bakışta anlaşılır, hiçbiri ürkütücü değildir; kaybedince de komik bir şey olur, kral zarar görmez.
- **Cezasız:** kaybedince can düşmez, seri bozulmaz, satış teklifi çıkmaz. Canı biten oyuncu da oynayabilir.
- **Yalnız eşleşme:** araç, takviye ve mağaza yok. Kazanmak ustalıktan gelir.

## Rakipler ne yapıyor, biz ne değiştirdik

Kaynaklar 2026-12-24'te tarandı: oyuncu rehberleri, sektör yazıları, mağaza yorumları. Rakam verenlerin çoğu resmî değildir.

| Rakipte görülen | Bizdeki karşılığı |
|---|---|
| Royal Match "King's Nightmare": sahnedeki tehlike yalnız süslü bir sayaç; eşleşme sahneyi etkilemiyor. | Her eşleşme tehlikeyi gözle görülür biçimde geri iter; kırılan her engel sahnede bir işe yarar. |
| Süre genellikle 60 saniye ve animasyonlarda da akıyor. | Saat yalnız oyuncu hamle yapabilirken işler; zincirleme patlama ceza değil ödüldür. |
| Oyuncuların en sık yakınması: bu bölümler çok seyrek. | 6 bölümde bir, düzenli ve ana ekranda haber verilir. |
| Royal Kingdom ve Homescapes'te reklamdaki kurtarma sahnesi oyunda bulunmuyor. | Sahne oyunun ana akışında, 6. bölümde karşısına çıkar. |
| Candy Crush süreli bölümleri 2018'de kaldırdı: yavaş oyuncu eziliyordu. | Kaybeden oyuncuya tehlike her denemede %15 yavaşlar; ilk hamleye kadar beklenir. |
| Uzun ve atlanamayan bitiş animasyonları eleştiriliyor. | Giriş, kurtuluş ve kayıp gösterileri dokununca atlanır. |

## Tehlike nasıl işler

`D` tehlikenin yeridir: 0 uzakta, 1 krala ulaştı. `P` hedefin tamamlanan payıdır.

- `D` sahnede tehlikenin nerede durduğunu ve kralın ruh hâlini belirler: 0,35'e kadar tedirgin, 0,70'e kadar korkmuş,
  sonrasında telaş içinde. Sınırlarda 0,05'lik pay vardır, yüz ifadesi gidip gelmez.
- `P` kralın ne kadar serbest kaldığını belirler: üçte bir ve üçte ikide sahne kalıcı olarak değişir, hiç geri gitmez.
- İkisi birbirinden bağımsızdır. Sahne her `D` ile her `P` için anlamlı olmak zorundadır.
- Eşleşme, gelinen yolun payını geri alır (%18), sabit saniye vermez. Böylece yavaş oyuncu son anda geri dönebilir,
  hızlı oyuncu da tehlikeyi hisseder.
- Son %15'lik yol ağır çekimdir: tehlike kralın dibinde asılı kalır ama 1 olmadan ona değmez.
- Kazanma her zaman kaybetmeden önce bakılır.

## Beş bölüm

### 1. Su Basan Zindan (6. bölüm, `zindan`)

| | |
|---|---|
| Durum | Kral zindanda; kırık borudan su doluyor. |
| Hedef | 14 kilit. Kırılan her kilitten bir anahtar çıkıp kapıya uçar. |
| Tehlike | Su. Boynuna gelince ayakları yerden kesilir, çenesini suyun üstünde tutmaya çalışır. |
| İlerleme | Üçte birde ve üçte ikide kapıdaki bir asma kilit zinciriyle birlikte düşer. |
| Kurtuluş | Son kilit düşer, kapı açılır, su boşalır, kral kapının ışığına hoplar. |
| Kayıp | Dalga başını aşar; kral ördekli can simidiyle su yüzüne çıkar, ağzındaki suyu püskürtür. |

### 2. Yumak Kazası (12. bölüm, `yumak`)

| | |
|---|---|
| Durum | Kral kırmızı ipe dolanmış; bıyıklı, kurmalı bir süpürge ona doğru geliyor. |
| Hedef | 45 kırmızı yumak. Toplanan her yumak kralın üstündeki ipi biraz daha çözer. |
| Tehlike | Süpürge. Yaklaştıkça önündeki her şeyi çeker. |
| İlerleme | On iki ilmek yukarıdan aşağı çözülür: önce göğsü, sonra beli, en son ayakları serbest kalır. |
| Kurtuluş | İp açılır, kral süpürgenin üstüne atlayıp sürer. |
| Kayıp | Süpürge kralı ağzına yapıştırıp silkeler, tozlu ve kabarmış hâlde bırakır. |

### 3. Darphane Presi (18. bölüm, `darphane`)

| | |
|---|---|
| Durum | Kral para presinin altına kelepçelenmiş; pres yavaş yavaş iniyor. |
| Hedef | 18 kasa. Kırılan kasaların tahtaları çarkların arasına sıkışır. |
| Tehlike | Kedi yüzlü pres. Göstergeleri kızarır, gözleri krala bakar. |
| İlerleme | Tahtalar çarkları teker teker kilitler. |
| Kurtuluş | Çarklar durur, pres yukarı fırlar, altın sikke fıskiyesi patlar. |
| Kayıp | Pres kralın resmini basar: kral bir an sikke olur, döne döne geri fırlar. |

### 4. Bal Tuzağı (24. bölüm, `bal`)

| | |
|---|---|
| Durum | Kral bal küpünü devirmiş, yapışıp kalmış; arılar kovandan çıkıyor. |
| Hedef | 40 bal. Temizlenen bal kovana geri döner. |
| Tehlike | Arı sürüsü. Yaklaştıkça bulut, ok ve ünlem biçimini alır. |
| İlerleme | Kralın üstündeki bal ve yerdeki birikinti küçülür. |
| Kurtuluş | Kovan dolar, arılar barışır: önce kalp olur, sonra krala papatya getirip başının üstünde taç çizerler. |
| Kayıp | Arılar kralın üstüne sakal ve çizgili yelek gibi konar; iğneleri yoktur. |

### 5. Obur Pelikan (30. bölüm, `pelikan`)

| | |
|---|---|
| Durum | Kral iskelede can simidine sıkışmış; aç bir pelikan gagasını uzatıyor. |
| Hedef | 16 mama kavanozu. Kırılan kavanozdaki kurabiyeler pelikana uçar. |
| Tehlike | Pelikanın gagası. |
| İlerleme | Pelikan doydukça kesesi şişer, gözleri ağırlaşır. |
| Kurtuluş | Pelikan geğirir; esinti simidi kralın üstünden söküp uçurur. |
| Kayıp | Pelikan kralı ağzına alır, tadını beğenmez, geri tükürür; kralın kafasında bir balık kalır. |

## Zorluk

Deneme oyuncusu (bot) her bölümü oyuncu tipi başına 600 kez oynadı. Tablo ilk denemede kazanma yüzdesidir; gerçek oyuncu
verisi değil, bir tahmindir.

| Bölüm | Acemi | Yavaş | Ortalama | Usta |
|---|---|---|---|---|
| 1 zindan | 99,3 | 100 | 100 | 100 |
| 2 yumak | 98,3 | 100 | 100 | 100 |
| 3 darphane | 86,2 | 99,7 | 100 | 100 |
| 4 bal | 85,2 | 99,3 | 100 | 100 |
| 5 pelikan | 81,5 | 98,7 | 100 | 100 |

Bilerek kolaydır: bu bölümler hikâye ve nefes alma anıdır, asıl zorluk olağan bölümlerin işidir. Gerilim kaybetmekten
değil, tehlikenin krala kadar yaklaşıp geri itilmesinden gelir.

## Olağan bölümleri tasarlarken

Kurtarma bölümü yeni bir engel öğretmemeli. Bu yüzden olağan bölümlerde:

- kilit 6. bölümden önce,
- kasa 18. bölümden önce,
- bal en geç 21. bölümde,
- mama kavanozu en geç 29. bölümde tanıtılmış olmalı.

12. bölümde sütun aracı açılır ama orası kurtarma bölümüdür ve araç çubuğu görünmez; aracın tanıtımı 13. bölümde yapılmalı.

## Yeni sahne eklemek

1. `Cekirdek/Tasarim/KurtarmaSahneleri.cs` listesine adı eklenir; listedeki sıra tema numarasıdır.
2. Çizimler `Araclar/SahneUret/KILAVUZ.md`'deki ölçülerle üretilir ve `Resources/Gorseller/kurtarma/<sahne>/` altına konur.
3. `KurtarmaSahnesi`'nden türeyen bir sınıf yazılır. Görüntü yalnız `D` ve `P`'den hesaplanır; sahne kendi durumunu biriktirmez.
4. `TurkceMetinler.cs`'e `kurtarma.gorev.<sahne>` ve `kurtarma.kayip.<sahne>` metinleri eklenir.
