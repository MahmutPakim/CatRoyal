# Kurtarma sahneleri: çizim kılavuzu

Beş kurtarma sahnesinin bütün çizimleri Blender'da koddan üretilir (`<sahne>.py`), boyalı bitirişten geçer (`bitir.py`) ve `Unity/Assets/Resources/Gorseller/kurtarma/<sahne>/` altına katman katman yazılır. Kralı, hareketi, suyu, dumanı, ışık titremesini ve parçacıkları oyun canlı çizer; Blender yalnız duran parçaları verir.

## Üretim

```bash
Araclar/SahneUret/ciz.sh zindan --kisa            # yarı boy hızlı deneme, bütün katmanlar
Araclar/SahneUret/ciz.sh zindan arka kapi         # tam boy, yalnız iki katman
python3 Araclar/SahneUret/bitir.py zindan         # boya + kırp + Unity'ye yaz + yerlesim.json
python3 Araclar/SahneUret/onizle.py zindan cikti.png -70 120 430 arka kapi kral on
```

`ciz.sh` aynı anda en çok iki çizim yapar; sırası gelene kadar bekler.

## Ortak ölçü

- 1 Blender birimi = 100 tuval birimi. Sahne 1440 x 1200 tuval birimi: x = -720…720, y = 0 (alt) … 1200 (üst).
- Kamera `takim.kamera()`: y = 0 düzlemi tam 14,4 x 12 birimdir. Daha gerideki (y > 0) nesneler küçülür ve zemin yukarı doğru uzanır; arka duvar y = 6–9 arasında durunca döşeme ekranın altından 150–250 birim yükselir.
- Kral oyunun canlı karakteridir, Blender'da çizilmez. Ayak çizgisi **y = 120**, boyu **430** (tacıyla), kollarını açınca eni yaklaşık 400.
- Görünen alan ekrana göre değişir ve hep alttan başlar:
  - uzun telefon: x -540…540, y 0…1140
  - 16:9 telefon: x -540…540, y 0…740
  - tablet: x -720…720, y 0…740
- Bu yüzden oyunun anlatımı için **gerekli her şey x -520…520, y 80…720 içinde** durur. Daha yukarısı ve yanlar yalnız süstür ama boş da kalmaz (uzun telefonda ve tablette görünür).
- y 0…70 şeridi hedef göstergesinin altında kalır: orada yalnız döşeme olur.

## Tarz

- Kaynak tarz: `referans/tarz.png` (saray ve kralın parçaları), `referans/tahta_nesneleri.png` (tahtadaki taşlar ve engeller), `referans/kral_*.png`. Tombul, yuvarlak köşeli, parlak kenarlı çizgi film nesneleri; doygun ve sıcak renkler; altın süsler; mor kraliyet kumaşı; kedi motifleri (pati, balık, kulak).
- Sahnedeki nesne tahtadaki karşılığına benzer: tahtada kırmızı yumak varsa sahnedeki ip aynı kırmızıdır, kasa aynı kasadır, bal aynı baldır.
- Kral her zaman en okunaklı şeydir: arkasındaki bölge sakin, ondan koyu ya da soğuk olur; göz alan ayrıntı kralın arkasına konmaz.
- Işık hikâyeyi anlatır: ana ışık sol üstten sıcak, dolgu soğuk mor/mavi; kenarlarda hafif kararma.
- Hiçbir oyunun sahnesi, karakteri ya da markası kopyalanmaz. Yazı, harf, rakam yoktur.
- Sivri, kanlı, ürkütücü şey yoktur; tehlike şapşal ve komiktir.

## Katman kuralları

- Oyunda ayrı hareket edecek her parça ayrı katmandır. Hareketli parça **dinlenme durumunda**, yani sahnedeki asıl yerinde çizilir; oyun onu oradan oynatır.
- Bir parçanın arkasında kalan yer arka planda tamamlanmış olur (kapı açılınca arkasında delik kalmaz).
- Dönen parçanın (çark, anahtar) dönme ekseni katmanın tam ortasıdır: tam simetrik çizilir.
- Parçalar yarı saydam zemin gölgesi taşımaz; gölgeyi oyun koyar. Arka plandaki sabit gölgeler `arka` katmanındadır.
- `arka` dışında her katman saydam zeminlidir; kenarlarında açık/koyu hale kalmaz.
- Küçük ama ekranda büyüyen parçalar (kafa, küçük nesne) `olcek=1.5` ile çizilir.

## Sahneler

İki gösterge birbirine karışmaz: **D** (tehlikenin yakınlığı, 0–1) tehlikenin yerini, **P** (kırılan hedef payı, 0–1) kralın kurtuluşunu değiştirir. Resim her D ile her P için geçerli olmalıdır.

### 1. zindan — Su Basan Zindan (hedef: kilitler)

Kral zindanda kalmış (x = -90). Soldaki kırık borudan su fışkırıyor; su ayak bileğinden (y 130) başının üstüne (y 540) yükselir (D). Sağdaki ağır kapı üç zincir ve üç asma kilitle bağlı (P): tahtada açılan her kilit buraya bir anahtar yollar, üçte birinde bir asma kilit düşer. Son kilitle kapı açılır, su kapıdan boşalır.

| Katman | İçerik |
| --- | --- |
| `arka` | Zindan: mor-mavi taş duvar, soluk ay ışığı veren parmaklıklı pencere (y 560–760 arası görünsün), fenerler, mor pati flaması, taş döşeme, kapının taş çerçevesi. Kapı boşluğu koyu değil, `disari`nin göründüğü delik gibi düşünülmeli ama arka tamamen opaktır: boşluğa `disari` çizilir. |
| `disari` | Kapı açılınca görünen yer: sıcak altın ışıklı saray merdiveni. Yalnız kapı boşluğu kadar. |
| `kapi` | Kapı kanadı (x ≈ 340, eni ≈ 250, y 130…600), ahşap + demir kuşak + altın pati. Oyun menteşesinden (sağ kenar) açar. |
| `zincir_1..3` | Kapının önünden yatay geçen kalın altın-bronz zincir, üç ayrı yükseklikte (y ≈ 480, 360, 240). |
| `kilit` | Tahtadaki kırmızı kalpli altın asma kilidin büyüğü, kapalı (oyun aynı görseli üç zincirde kullanır; ≈ 110 birim). |
| `kilit_acik` | Aynı kilit, kemeri açık. |
| `boru` | Soldaki kırık boru ağzı (x ≈ -430, y ≈ 600), aşağı bakan altın bilezikli ağız. |
| `on` | Ön plan: iki yanda kalın taş sütun parçaları, sol altta fıçı ve kova. Ortası (x -430…430) tamamen saydam. |
| `anahtar` | Küçük altın anahtar, kedi kafalı topuz (≈ 90 birim, `olcek=1.5`). |
| `simit_arka`, `simit_on` | Kaybetme şakası: kralın beline geçen, ördek kafalı şişme can simidi; arka yarısı ve ön yarısı ayrı (≈ 420 geniş; ördeğin kafası önde). |

### 2. yumak — Yumak Kazası (hedef: kırmızı yumak taşı)

Kral saray salonunda dev bir yumakla oynarken kendini mermer sütuna bağlamış (x = 190). Soldan kurmalı kraliyet süpürgesi geliyor (D): pirinç gövde, sırtında kurma anahtarı, far gözler, fırça bıyık, iştahlı kumaş torba. Patlayan her kırmızı yumak ipten bir ilmek çözer (P): önce göğüs, sonra bel, en son ayaklar. Sonunda kral süpürgeye atlayıp binip gider.

| Katman | İçerik |
| --- | --- |
| `arka` | Saray salonu: açık krem mermer, mor perdeler, altın süsler, uzakta pencere; soldan sağa uzanan mor-altın halı yolluk; kralın arkasında kalın mermer sütun (x ≈ 190). Süpürgenin geçtiği yer boş. |
| `ip_gogus_1..4` | Kralın önünden geçen kırmızı yün ilmekleri, göğüs (y ≈ 330…270), her biri ayrı katman; hafif çapraz, tombul, tahtadaki yumağın rengi ve dokusu. Uçları sütunun arkasına kıvrılır (en ≈ 330). |
| `ip_bel_1..4` | Aynısı bel çevresinde (y ≈ 260…200, en ≈ 340). |
| `ip_ayak_1..4` | Aynısı ayaklarda ve sütun dibinde (y ≈ 190…130, en ≈ 300). |
| `supurge` | Süpürge gövdesi yandan, sağa bakar (≈ 420 geniş, ≈ 330 yüksek, tekerleksiz, gözsüz göz yuvalı, bıyıksız). Dinlenme yeri x ≈ -330, tabanı y ≈ 110. |
| `supurge_teker` | Bir tekerlek (≈ 100), tam yuvarlak, kolları pati biçimli; oyun iki yere koyar. |
| `supurge_anahtar` | Sırttaki kurma anahtarı (kelebek biçimli, ≈ 110), simetrik. |
| `supurge_torba` | Arkadaki mor kumaş toz torbası (≈ 230); oyun şişirip indirir. |
| `supurge_goz` | Far göz (≈ 80): cam küre ve pirinç çerçeve, göz bebeği yok; oyun iki kez koyar, bebeği oyun çizer. |
| `supurge_biyik` | Ağız fırçası: gür fırça bıyık (≈ 190 geniş). |
| `yumak` | Yerde duran, çözülen ipin sarıldığı kırmızı yumak (≈ 150). |
| `on` | Ön plan: yanlarda perde ve püskül, köşede yastık; ortası saydam. |

### 3. darphane — Darphane Presi (hedef: ahşap kasalar)

Kral kraliyet darphanesinde para kalıbının üstüne çıkmış (x = 0); altın kelepçe ayaklarını tutmuş. Dev pres yukarıdan iniyor (D). Presi duvardaki üç çark indiriyor (P): tahtada kırılan her kasanın tahtaları çarklara uçar, üçte birinde bir çark kilitlenir. Üçü de kilitlenince pres geri fırlar, darphane çıldırıp altın saçar.

| Katman | İçerik |
| --- | --- |
| `arka` | Bakır-tuğla darphane: sıcak koyu kırmızı/bakır tonlar, borular, kazan, sikke yığınları, kemerli fırın ağzında turuncu ışık, taş döşeme ve presin iki yanındaki dikey raylar (x ≈ ±250). Çarkların mil yuvaları görünür. |
| `cark_1`, `cark_2`, `cark_3` | Pirinç dişli çarklar: (x -410, y 560, çap 240), (x -400, y 330, çap 190), (x 415, y 470, çap 250). Tam simetrik; ortası altın pati. |
| `pres` | Presin başı: geniş pirinç-çelik blok (en ≈ 440, boy ≈ 220), alt yüzünde kedi kafası kabartması, önünde göze benzeyen iki basınç göstergesi (yuva; ibresiz) ve buhar delikleri. Oyun yukarıdan aşağı indirir; alt kenarı düzdür. |
| `pres_mil` | Presin üstündeki kalın vidalı mil (en ≈ 120, boy ≈ 900; üst üste dizilebilir desen). |
| `kalip` | Kralın bastığı yuvarlak sikke kalıbı (en ≈ 420, y 80…130). |
| `kelepce` | Kralın ayaklarının önünden geçen altın kelepçe (en ≈ 300, y ≈ 125…185), ortasında kilit. |
| `tahta` | Kırık kasa tahtası (≈ 150 x 40), tahtadaki kasa ile aynı ahşap ve altın köşebent. |
| `kiymik` | Küçük tahta parçası (≈ 50). |
| `sikke` | Altın sikke, önden, kedi kafası kabartmalı (≈ 90, `olcek=1.5`). |
| `sikke_yan` | Aynı sikke yarı dönmüş (≈ 45 geniş). |
| `kral_sikke` | Kaybetme şakası: kralın yassılıp dönüştüğü dev altın sikke; şaşkın kedi suratı kabartmalı, taçlı (≈ 400). |
| `on` | Ön plan: köşelerde sikke yığınları, boru ve vana; ortası saydam. |

### 4. bal — Bal Tuzağı (hedef: bal)

Kral çayırda bal küpünü devirmiş, bala yapışmış (x = -110). Sağ üstteki kovandan arı sürüsü geliyor (D); arıları oyun tek tek uçurur. Tahtada temizlenen her bal kraldan bir damla koparıp kovana yollar (P): önce göğüs, sonra bel, en son ayaklar kurtulur. Bal kovana dönünce arılar da döner, krala papatya getirirler.

| Katman | İçerik |
| --- | --- |
| `arka` | Öğleden sonra çayırı: yumuşak tepeler, uzakta küçük saray, papatyalar, gökyüzü (kralın arkası sakin), sağda kalın ağaç gövdesi ve dalı. |
| `kovan` | Dalda asılı, örgü sepet biçimli altın sarısı kovan (x ≈ 390, y ≈ 600, ≈ 230), yuvarlak kapısı; tam ortası boş durur. |
| `bal_birikinti` | Kralın bastığı bal gölcüğü (en ≈ 560, y 70…170), parlak; kralın ayaklarının **arkasında ve altında**. |
| `bal_ayak` | Ayakların önünü örten bal kümesi (en ≈ 330, y 100…200), yukarı doğru uzayan yapışkan uçlar. |
| `bal_bel` | Beli saran bal (en ≈ 340, y 190…290), damlalı alt kenar. |
| `bal_gogus` | Omuz ve göğüsten akan bal (en ≈ 330, y 270…360), damlalı alt kenar. |
| `damla` | Bal damlası (≈ 70, `olcek=1.5`). |
| `kup` | Devrilmiş bal küpü (x ≈ -400, ≈ 260), ağzından bal akar, içi boş görünür. |
| `ari` | Tombul arı, yandan, sola bakar, **kanatsız** (≈ 70, `olcek=2`), gülümser, iğnesi yok. |
| `ari_kanat` | Bir çift saydam kanat (≈ 50, `olcek=2`). |
| `papatya` | Papatya çiçeği (≈ 80, `olcek=1.5`). |
| `kasik` | Tahta bal kaşığı (≈ 170). |
| `on` | Ön plan: köşelerde çimen, papatya, uğur böceği; ortası saydam. |

### 5. pelikan — Obur Pelikan (hedef: mama kavanozları)

Kral iskelenin ucunda, göbeği can simidine sıkışmış, simit iskele babasına iple bağlı (x = -210). Sağdaki babaya konan dev obur pelikan onu en parlak balık sanıyor; boynu uzanıp gagası yaklaşıyor (D). Tahtada kırılan her kavanozun mamaları pelikanın gagasına uçar (P); kesesi ve göbeği büyür. Doyunca geğirir, simit fırlar, kral kurtulur.

| Katman | İçerik |
| --- | --- |
| `arka` | Güneşli liman: turkuaz deniz, açık gökyüzü, uzakta deniz feneri ve küçük tekneler, solda balıkçı kulübesi köşesi; önde ahşap iskele (y 0…190). |
| `baba` | Kralın yanındaki iskele babası ve sarılı ip (x ≈ -420, y 110…330). |
| `simit_arka`, `simit_on` | Kırmızı-beyaz can simidi, kralın belinde sıkışmış; arka yarısı ve ön yarısı ayrı (en ≈ 400, y ≈ 200…290). |
| `kazik` | Pelikanın durduğu kazık (x ≈ 400, tepesi y ≈ 230). |
| `govde` | Pelikan gövdesi, sola dönük, başsız ve boyunsuz (≈ 330 x 300; x ≈ 400, y 230…530): beyaz-krem tüy, sarı ayaklar, kısa kuyruk; boynun çıktığı omuz sol üstte yumuşak biter. |
| `kanat` | Kapalı kanat (≈ 230), omuzdan döner. |
| `kafa` | Kafa + üst gaga, sola bakar (≈ 420 geniş): tombul kafa, tepede dağınık tüy, uzun turuncu üst gaga; göz yuvası boş beyaz, bebeği oyun çizer. Boynun bağlandığı yer sağ altta yuvarlak biter. |
| `alt_gaga` | Alt gaga çenesi, sola bakar, kafayla aynı açıda (≈ 330 geniş); oyun kafanın ekleminden açıp kapatır. |
| `kese` | Alt gaganın altındaki sarkık kese (≈ 300 x 170), esnek turuncu; oyun büyütür. |
| `boyun` | Boynun bir dilimi: tüylü yumuşak top (≈ 130); oyun boyun eğrisi boyunca 12–16 tane dizer. |
| `goz_kapagi` | Göz kapağı (≈ 60). |
| `mama_balik`, `mama_pati` | Kavanozdaki kurabiyeler: turuncu balık ve pembe pati (≈ 60, `olcek=1.5`). |
| `tuy` | Beyaz pelikan tüyü (≈ 90). |
| `on` | Ön plan: köşelerde ağ, halat, balık sepeti; ortası saydam. |
