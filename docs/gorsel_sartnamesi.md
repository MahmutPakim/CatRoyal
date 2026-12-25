# Görsel şartnamesi

Bu belge, sanatçının oyuna koyacağı görsellerin anahtarını, dosya adını, piksel ölçüsünü, pivotunu ve kenar payını
verir. Kaynağı `Unity/Assets/Sunum/GorselKatalogu.cs`'tir (S1-08); menü ve içe aktarma kuralları aynı kayıtları
okur, yani buradaki ölçüler ile oyundaki ayarlar ayrışmaz. Bu belge çekirdek kuralı değil sunum şartıdır.

## Nasıl çalışır

- Her görselin bir **anahtarı** vardır (`tas/renk_0`). Dosya, `Unity/Assets/Resources/Gorseller/<anahtar>.png`
  yoluna konur: `tas/renk_0` için `Unity/Assets/Resources/Gorseller/tas/renk_0.png`. Alt klasörler anahtardaki
  eğik çizgilerdir; klasör yoksa oluşturulur.
- Dosya varsa oyun onu çizer; yoksa kodla çizilen **yer tutucuyu** çizer. Bir görseli koymak ötekilere dokunmaz:
  yalnız o anahtar değişir. Kod değişikliği ya da elle ayar gerekmez.
- PNG klasöre girince içe aktarma ayarları kendiliğinden uygulanır (aşağıda): sprite, tek parça, süzme Bilinear,
  mipmap kapalı, yüksek kaliteli sıkıştırma, pivot ve dokuz dilim kenarlıkları. Kat kesilen görseller, kral ve mini
  oyun nesneleri küçük de çizildiği için mipmap'li ve Trilinear alınır. Boyut şartnameye ya da tam katına uymuyorsa
  Unity konsolunda uyarı çıkar; görsel yine de yüklenir.
- Menü: **CatRoyal → Eksik Görselleri Listele**. Her anahtar için dosya var mı bakar; dosyası olmayanları (yer
  tutucuyla çizilenleri) dosya yoluyla ve ölçüsüyle listeler, sayısını yazar. Oyun çalışırken ayrıca o oturumda
  gerçekten yer tutucuyla çizilen anahtarları sayar.

## Genel kurallar

| Kural | Değer |
|---|---|
| Biçim | PNG, RGBA, sRGB, düz (premultiplied olmayan) saydamlık |
| Tahta ölçeği | Bir hücre = 128 piksel = 1 dünya birimi (PPU 128) |
| Mini oyun ölçeği | Nesne dokusu 256 piksel = 1 dünya birimi (PPU 256) |
| Kat kesim | Dosya, tablodaki ölçünün **tam katı** olabilir (iki kat gibi): oyundaki boyu değişmez, yalnız keskinleşir. AI hattı tahta görsellerini, simgeleri ve kurdeleyi iki kat keser; telefonda hücre 150-180 piksel çizildiği için tek kat bulanık kalır |
| Pivot | Merkez (0,5 – 0,5), aksi belirtilmedikçe |
| Kenar payı | Çizimin kenarlardan bırakacağı saydam pay; çizim bu payın içine taşmaz |
| Çizim rengi | Dosya olduğu gibi çizilir (renk filtresi uygulanmaz); renk körlüğü için taş renklerinin silueti de ayrı olmalıdır |
| Ayrı dosya adı | Küçük harf, ASCII, boşluk yok; yalnız tabloda yazan adlar |

Dokuz dilimli görsellerde kenarlık (sol, alt, sağ, üst) pikseldir; köşeler bozulmaz, kenarlar ve orta uzar.


## AI ile üretim (Gemini, API'siz)

`python3 Araclar/GorselUret/gorsel_uret.py galeri` → http://127.0.0.1:8765. Her sayfanın prompt'unu Gemini'ye yapıştır,
görseli indir, "İndirilenlerden al" de; betik arka planı siler, nesneleri keser, bu şartnamedeki ölçü ve kenar
payına getirir. Adaya tıklayınca dosya `Resources/Gorseller/<anahtar>.png` olarak yazılır. Sayfa düzeni ve tarifler
`Araclar/GorselUret/sayfalar.json`, ortak stil `stil.md`. Katalog değişirse **CatRoyal → Görsel Kataloğunu Dışa Aktar
(AI hattı)** ile `katalog.json` yenilenir.

## Anahtar şeması

| Anahtar | Dosya (`Resources/Gorseller/` altında) | Ölçü (piksel) | Kenar payı | Not |
|---|---|---|---|---|
| `tas/renk_N` (N = 0…5) | `tas/renk_0.png` … `tas/renk_5.png` | 128 x 128 | 8 | Altı renk. Rengin sırası: kırmızı, mavi, yeşil, sarı, mor, turuncu. Her rengin silueti de ayrı olmalı |
| `ozel/cizgi` | `ozel/cizgi.png` | 128 x 128 | 6 | Çizgi taşı, **yatay** çizilir. Dikey çizgi için oyun 90° döndürür; ayrı dosya yok |
| `ozel/bomba` | `ozel/bomba.png` | 128 x 128 | 6 | Bomba taşı |
| `ozel/gudumlu` | `ozel/gudumlu.png` | 128 x 128 | 6 | Güdümlü taş |
| `ozel/renk_kuresi` | `ozel/renk_kuresi.png` | 128 x 128 | 6 | Renk küresi |
| `engel/_<arketip>/<katman>` | `engel/_katmanli_blok/1.png` … | 128 x 128 | 6 | Engelin arketip görseli, kalan katman sayısına göre; tablo aşağıda |
| `engel/<ad>/<katman>` | `engel/kutu/2.png` | 128 x 128 | 6 | **İsteğe bağlı**: belirli bir engel adının görseli, arketip görselini ezer |
| `katman/_<arketip>/<katman>` | `katman/_kilit/1.png` … | 128 x 128 | 4 | Hücre katmanı görseli (zemin taşın altında, kaplama ve kilit üstünde) |
| `katman/<ad>/<katman>` | `katman/buz/1.png` | 128 x 128 | 4 | **İsteğe bağlı**: belirli bir katman adı |
| `hucre/zemin` | `hucre/zemin.png` | 128 x 128 | 4 | Her oynanabilir hücrenin zemini; yan yana dizilince dikişsiz durmalı |
| `efekt/parlama` | `efekt/parlama.png` | 128 x 128 | 4 | Vurulan hücrenin kısa parlaması; oyun saydamlığı kendisi azaltır |
| `efekt/isin` | `efekt/isin.png` | 64 x 64 | 4 | Renk küresinin ışını: kürenin hücresinden hedefe uçan parça (0,5 birim) |
| `efekt/gudumlu` | `efekt/gudumlu.png` | 64 x 64 | 4 | Güdümlü taşın kalkıştan hedefe uçan hâli (0,5 birim) |
| `minioyun/nesne_N` (N = 1…8) | `minioyun/nesne_1.png` … | 256 x 256 | 10 | Mini oyun nesnesi, seviye başına bir görsel. **Daire çapı 236 piksel** (yarıçap 0,46 birim): oyun nesneyi bu yarıçaptan ölçekler. Seviye numarası çizimin içinde olmalı; dosya varken oyun yazı çizmez |
| `minioyun/gizli` | `minioyun/gizli.png` | 256 x 256 | 10 | Gizli nesne (seviyesi görünmez); aynı daire ölçüsü. Dosya varken "?" yazısı çizilmez |
| `minioyun/ipucu` | `minioyun/ipucu.png` | 256 x 256 | 10 | Birleşebilecek nesneyi gösteren halka; aynı daire ölçüsü |
| `minioyun/masa` | `minioyun/masa.png` | 128 x 128 | 0 | Masa zemini; **dokuz dilimli**, kenarlık 32/32/32/32; masanın boyutuna uzar |
| `minioyun/kaybetme_cizgisi` | `minioyun/kaybetme_cizgisi.png` | 64 x 16 | 0 | Kaybetme çizgisi; **dokuz dilimli**, kenarlık sol 8, sağ 8 (alt ve üst 0); yatayda uzar |

Çizgi taşı gibi tek görsellerde dikey ve yatay ayrımı oyunda yapılır; dosyalar bu yüzden yatay beklenir.

### Engel ve katman görselleri: katman sayısı

Engel ve katman görselleri kalan katmana göre çözülür. Oyun sırasıyla şu anahtarlara bakar ve ilk bulunanı çizer:

1. `engel/<ad>/<katman>` (örnek `engel/katmanli_blok/3`),
2. `engel/<ad>` (katmansız tek görsel),
3. `engel/_<arketip>/<katman>`,
4. `engel/_<arketip>`,
5. hiçbiri yoksa arketipin yer tutucusu.

`katman/...` için de aynıdır. `<ad>`, engelin ya da katmanın adının küçük harfli, ASCII'ye çevrilmiş, boşlukları
alt çizgi olan hâlidir (`Katmanlı blok` → `katmanli_blok`). Katman numarasını içeren (1 ya da 3. adımdaki)
dosya bulunursa görsel katmanı kendisi gösterir; oyun nokta çizmez. Katman numarasız dosya ya da yer tutucu
bulunursa kalan katman sayısı görselin üstünde küçük noktalarla gösterilir. Bir engel hasar alınca, o katmana
ait görsel çizilir.

Arketip görselleri ve kaç katman istediği (`katman_azami_*` parametreleri; değer değişirse bu satır da değişir):

| Engel arketipi | Anahtar öneki | Katman |
|---|---|---|
| Katmanlı blok | `engel/_katmanli_blok/` | 1…4 |
| Sert blok | `engel/_sert_blok/` | 1…3 |
| Düşen kırılabilir | `engel/_dusen_kirilabilir/` | 1…2 |
| Aşağı inen toplanabilir | `engel/_toplanabilir/` | 1 |
| Çoklu vuruş bloğu | `engel/_coklu_vurus/` | 1…4 |
| Kaydırılamayan düşen blok | `engel/_kaydirilamayan_dusen/` | 1 |
| Para taşı | `engel/_para_tasi/` | 1 |
| Üretici | `engel/_uretici/` | 1…2 |
| Yayılan tehlike | `engel/_yayilan_tehlike/` | 1 |
| Hamle sonu hareketli | `engel/_hamle_sonu_hareketli/` | 1 |

| Katman arketipi | Anahtar öneki | Taşın neresinde | Katman |
|---|---|---|---|
| Zemin | `katman/_zemin/` | altında | 1…2 |
| Yayılan zemin | `katman/_yayilan_zemin/` | altında | 1 |
| Yapışkan kaplama | `katman/_yapiskan_kaplama/` | üstünde | 1 |
| Kilit | `katman/_kilit/` | üstünde | 1…2 |
| Örtü | `katman/_ortu/` | üstünde | 1…2 |
| Sert kaplama | `katman/_sert_kaplama/` | üstünde | 1…2 |

Zemin katmanı `hucre/zemin` görselinin üzerine çizilir; yarı saydam çizilebilir. Üst katmanlar taşın üstüne çizilir.

### Arayüz görselleri

Yer tutucuları yoktur: dosya yoksa tema düz renk çizer, menü bunları "eksik" saymaz. "Kod" yazanları
`Araclar/GorselUret/arayuz_takimi.py` çizer; renk ve biçim değişecekse betik değişir ve yeniden çalıştırılır.

| Anahtar | Ölçü (piksel) | Kaynak | Not |
|---|---|---|---|
| `ui/dugme`, `ui/dugme_<kirmizi, mavi, turuncu, gri>` | 256 x 256 | Kod | Altın çerçeveli düğme; dokuz dilimli, kenarlık 92 |
| `ui/panel` | 256 x 256 | Kod | Panel ve pencere; dokuz dilimli, kenarlık 96 |
| `ui/ic_kutu` | 128 x 128 | Kod | Panelin içindeki çukur kutu; dokuz dilimli, kenarlık 44 |
| `ui/plaket` | 256 x 256 | Kod | Göstergede hedeflerin krem plaketi; dokuz dilimli, kenarlık 96 |
| `ui/gosterge_zemin`, `ui/gosterge_kenar` | 256 x 256 | Kod | Göstergenin gri tonlu zemini (rengi zorluk verir) ve altın kenarı; dokuz dilimli, kenarlık 96, üstte 0 |
| `ui/madalyon`, `ui/madalyon_on` | 320 x 320 | Kod | Hamle ve kral madalyonu; `_on` kralın önünde kalan alt yarı |
| `ui/madalyon_maske` | 480 x 480 | Kod | Kralın madalyondan taşma maskesi |
| `ui/rozet` | 96 x 48 | Kod | Zorluk rozeti, gri tonlu; dokuz dilimli, kenarlık 23 |
| `ui/cubuk_yuva`, `ui/cubuk_dolgu` | 128 x 64, 96 x 48 | Kod | Dolum çubuğu; dokuz dilimli, kenarlık 31 ve 23 |
| `ui/kral_parcalar` | 2048 x 1024 | `kral_parcala.py` | Eklemli kralın parçaları; yerleşimi yanındaki `kral_parcalar.json`'dadır, ikisi birlikte üretilir |
| `ui/sekme_*` (5), `ui/ana_*` (7) | 256 x 256 | `simgeler_ana.py` | Ana ekranın sekme ve özellik simgeleri |
| `ui/kart_firlat`, `ui/kart_kurtarma` | 768 x 432 | `simgeler_ana.py` | Mini oyun kartlarının kapağı |
| `ui/kapak_<sahne>` | 768 x 432 | `KapakCekici.Cek` | Kurtarma sahnesinin kapağı; sahneden çekilir |
| `saray/oda/<katman>`, `saray/simge/<gorev>` | sahne 1440 x 1700, simge 256 x 256 | `saray.py` | Kralın odası: her görev bir katman; yerleşimi yanındaki `yerlesim.json`'dadır |
| `ui/arac_*`, `ui/simge_<kilit, onay, kupa, hamle>` | 128 x 128 | Sayfa | Araç ve durum simgeleri, kenar payı 4 |
| `ui/simge_*` (kalanlar) | 96 x 96 | Sayfa | Arayüz simgeleri, kenar payı 4 |
| `ui/yuvarlak_dugme` | 160 x 160 | Sayfa | Simgeli yuvarlak düğme zemini |
| `ui/hap` | 288 x 96 | Sayfa | Sayaç zemini; yatayda uzar, kenarlık 48 |
| `ui/serit` | 512 x 128 | Sayfa | Başlık kurdelesi |
| `ui/logo` | 1024 x 512 | Sayfa | Oyun logosu |
| `ui/arkaplan` | 1528 x 2720 | Sayfa | Saray arka planı; kenarları kırpılabilir |

## İçe aktarma ayarları (kendiliğinden)

`Assets/Resources/Gorseller` altına giren her dosyaya `Unity/Assets/Editor/GorselIceAktarici.cs` şunu uygular;
anahtar tanınmıyorsa 128 PPU ve merkez pivot kullanılır ve konsolda uyarı çıkar.

| Ayar | Değer |
|---|---|
| Doku türü | Sprite (2D ve UI), tek sprite |
| Piksel/birim | Yukarıdaki tabloya göre (tahta ve efekt 128, mini oyun nesneleri 256) |
| Pivot | Merkez |
| Süzme | Bilinear (`ui/kral_parcalar`: Trilinear) |
| Sarma | Clamp |
| Mipmap | Kapalı (`ui/kral_parcalar` açık: küçük pencerede titremesin) |
| Sıkıştırma | Yüksek kaliteli (CompressedHQ), crunch yok |
| Saydamlık | Alfa saydamlıktır; sRGB açık |
| Okunabilirlik | Kapalı |
| En büyük boyut | 2048 |
| Dokuz dilim | Tabloda belirtilenlerde sprite kenarlığı verilir ve ağ türü FullRect olur |

Ayarlar dosyadan değil kurallardan gelir: elle değiştirilen ayar bir sonraki içe aktarmada kurala döner.
Kurallar değişirse görseller yeniden içe aktarılır.

## Bir görsel nasıl denenir

1. PNG'yi tablodaki yola, tablodaki ölçüde koy (örnek: `Unity/Assets/Resources/Gorseller/tas/renk_0.png`).
2. Unity içe aktarır; konsolda uyarı yoksa ölçü doğrudur.
3. Oyunu çalıştır: yalnız o anahtarın görseli değişir.
4. **CatRoyal → Eksik Görselleri Listele** ile geriye kalanları gör.
