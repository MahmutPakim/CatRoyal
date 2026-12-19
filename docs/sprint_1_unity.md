# Sprint 1 — Unity iskeleti: oynanabilir çekirdek döngü

Tarih: 2026-11-16. Dayanak: `docs/yol_haritasi.md` (Sunum hattı S.2–S.6, Aşama 2 ve 7'nin açık Unity bağlantıları), `Unity/Assets/Sunum/` kodu.

Süre varsayımı: **10 iş günü**. Kod işlerini Claude ajanları yazar ("Çoklu ajan düzeni" bölümü: dalgalar, dosya sahipliği, model önerisi); editörde oynayarak deneme, karar ve sanat yönü sizdedir. Takvim buna göre kuruldu; süre farklıysa "Esnek" işaretli işler ilk çıkarılacak olanlardır.

## Sprint hedefi

> Bölüm öncesi → oyun → sonuç döngüsü, kalıcı UI çatısıyla (OnGUI olmadan) editörde baştan sona oynanır; her görsel tek bir katalogdan gelir ve dosya eklenerek değiştirilir; bütün sunum parametreleri kullanılır; bölüm kitaplığı ve kurtarma akışı sahneye bağlıdır.

Sprint sonunda gerçek görsel **gerekmez**: her şey yer tutucu şekillerle çalışır. Sanat yönü denemesinden gelen dosyalar kataloğa düştükçe yerini alır.

### Kapsam dışı

| Konu | Neden | Nereye |
|---|---|---|
| Bölüm içeriği (2.8) | Elle tasarlanacak (karar, 2026-11-16) | Sizde; Sprint 2'de bölüm düzenleyici aracı önerilir |
| Meta ekranları (S.10), olay ekranları (S.11), harita (S.9) | Önce çatı ve çekirdek döngü | Sprint 2–3 |
| Kurtarma teması görselleri (S.7, S.8), ses ve müzik | Sanat yönü kararına bağlı | Sanat hattı |
| Reklam ve satın alma SDK'ları (3.7), gerçek sunucu | Hesap ve altyapı gerekiyor | Ayrı iş |
| Toplu asset üretimi | Şartname bu sprintte çıkıyor | Sprint 2'den itibaren |

## Başlangıç durumu (incelemede görülenler)

| Bulgu | Yer | Etkisi |
|---|---|---|
| Sunum 7 betik, toplam 2352 satır; arayüzün tamamı `OnGUI` | `OyunSahnesi.cs` (937 satır) | Ekranlar atılacak; veri, kayıt, akış ve girdi aynı sınıfta, ayrıştırılmalı |
| Projede görsel ve ses dosyası yok; şekiller kodla çiziliyor | `SekilUretici.cs`, `TahtaGorunumu.cs` | Renk ve şekil seçimi `TahtaGorunumu` içine dağılmış; kataloğa toplanacak |
| 13 `sunum_` parametresinin 4'ü kullanılıyor | `TahtaGorunumu.Kur`, `OyunSahnesi.Start` | Adımlı olayların hepsi tek bir sabit süreyle bekliyor |
| Gösterge oturumun **anlık** durumunu okuyor | `OyunGostergesi` | Hamle ve hedef sayaçları animasyondan önce değişiyor; `HamleSayaciDegisti`, `HedefIlerledi`, `DolumGostergesiDegisti` olayları kullanılmıyor |
| `HedefIlerledi` konum taşımıyor (yalnız tür ve kalan) | `BolumOlaylari.cs:78` | Hedef simgesine uçuşun kaynağı önceki `TasPatladi` / `EngelHasarAldi` / `OgeToplandi` olayından bulunmalı |
| Her hamle sonunda görünüm baştan kuruluyor (`Esitle`: bütün nesneler yok edilip yeniden yaratılıyor) | `TahtaGorunumu.Oynat` | Mobilde takılma riski; havuz gerekir |
| Bölümler dosya sırasıyla oynatılıyor; `BolumKitapligi`, `KurtarmaAkisi`, sahte sunucu bağlı değil | `OyunVerisi.cs`, `OyunSahnesi.BolumOncesineGec` | Aşama 2 ve 7'nin açık kalan bağlantısı |
| Veri `File.ReadAllText` ile `StreamingAssets`'ten okunuyor | `OyunVerisi.Yukle` | Android'de çalışmaz (dosyalar APK içinde); cihaz derlemesinden önce düzeltilmeli |
| Ekran yönü otomatik döndürme; ürün adı "Unity", paket kimliği `com.DefaultCompany.2D-URP` | `ProjectSettings.asset` | Dikey kilitlenmeli, kimlikler verilmeli |
| Sunum'un derleme tanımı (asmdef) yok | `Unity/Assets/Sunum/` | Unity tarafına test yazılamıyor |
| `Cekirdek/MiniOyun/` için `.meta` dosyaları yok; Aşama 7 commit edilmemiş | `git status` | Editör bu kodla hiç açılmamış; `.meta` dosyaları ilk açılışta oluşacak |
| Mini oyunun fizik değerleri sahnenin içinde | `FirlatBirlestirSahnesi.cs` | Ayar için kod değişikliği gerekiyor |
| Unity 6000.3.11f1 kurulu; `unity` komut satırı aracı var; uGUI 2.0.0 (TextMeshPro içinde) pakette | `ProjectVersion.txt`, `manifest.json` | Derleme ve testler komut satırından koşturulabilir; UI için yeni paket gerekmez |

## Unity becerileri

Bu oturumda yüklü beceriler ve hangi işte kullanılacakları. Beceri bir işin yerini almaz; işin kabulü yukarıdaki gözlemdir.

| Beceri | Kullanıldığı işler | Ne için |
|---|---|---|
| `unity:unity-cli` | E0 (S1-01, S1-03), E1 (S1-04, S1-07) | Editörü komut satırından sürmek, derlemek, EditMode ve PlayMode testlerini koşturmak; duman testi (S1-07) bu yolla çalışır |
| `unity:ui` | E3, E4 (yönlendirme) | Hangi UI çatısının kullanılacağını ayırmak; K1 uGUI olarak kaldığı sürece `ui-ugui` ana kaynak |
| `unity:ui-ugui` | E3: S1-13, S1-14, S1-16; E4: S1-17 … S1-24 | Tuval, RectTransform, yerleşim grupları ve prefab UI; K2 gereği prefab üretici ve ekranlar |
| `unity:create-2d-physics` | E1: S1-06 | Mini oyun fiziği (sürtünme, sekme, kütle, bırakma yüksekliği); 2B fizik motorunun doğru sistemi (Physics Core ya da eski Rigidbody 2D) |
| `unity:optimize-text-mesh-pro` | E3: S1-15 | Türkçe karakterli TMP yazı tipi (ğ, ş, ı, İ), yazı tipi yığını ve karakter kümesi |
| `unity:manage-sprite-atlas` | **Sprint 2** (görseller çoğalınca) | Atlas ön işlemi; S1-09/S1-10 yalnız tek tek dosyayla yetinir, atlas bu sprintte kurulmaz |

## Kararlar

İşi durdurmamak için her birinin varsayılanı var. İtirazınız yoksa varsayılanla ilerlenir.

| # | Karar | Varsayılan | Gerekçe | En geç |
|---|---|---|---|---|
| K1 | UI çatısı | **uGUI + TextMeshPro** | Pakette hazır; tahtadan hedef simgesine uçuş gibi dünya–arayüz geçişleri ve animasyonlu pencereler için olgun yol | Gün 3 |
| K2 | Ekranlar prefab mı, kodla mı kurulacak | **Prefab**; ilk hâlini bir editör betiği üretir, var olan prefabın üzerine yazmaz | Görseller gelince yerleşimi editörde elle düzeltebilirsiniz | Gün 3 |
| K3 | Görsellerin yeri | `Assets/Resources/CatRoyal/Gorseller/<anahtar>.png`, ad kuralıyla | Dosyayı klasöre atmak yeter, editörde bağlama gerekmez. İndirilen tema paketleri (S.8) geldiğinde yalnız katalog değişir | Gün 2 |
| K4 | Ekran yönü ve başvuru çözünürlüğü | **Yalnız dikey**, 1080×1920, genişliğe göre ölçek (4:3 ve daha geniş ekranlarda taşmayı önlemek için yüksekliğe göre; S1-13), güvenli alan desteği | Türün ve tahta boyutunun gereği | Gün 1 |
| K5 | Mini oyunun fizik ayarları | `parametreler.csv` içine `sunum_mini_oyun_*` satırları | Projenin kuralı: parametre koda ya da Unity varlığına gömülmez | Gün 2 |
| K6 | Gerçek bölüm paketinin klasörü | `veri/paket_001/`; `veri/bolumler` örnek ve test verisi olarak kalır | Yol haritasındaki açık "yer kararı" | Gün 8 |
| K7 | Ürün adı ve paket kimliği | "CatRoyal", `com.catroyal.oyun` | Yer tutucu; mağaza hesabı açılınca kesinleşir | Gün 1 |

## İş listesi

Büyüklük: K ≈ yarım gün, O ≈ 1 gün, B ≈ 2 gün. "Kabul" sütunu işin bittiğini gösteren gözlemdir.

### E0 — Hazırlık

| # | İş | Büyüklük | Kabul |
|---|---|---|---|
| S1-01 | Projeyi editörde açıp `.meta` dosyalarını oluşturmak; Aşama 7 değişikliklerini `.meta` dosyalarıyla birlikte commit etmek | K | `git status` temiz; editör konsolunda derleme hatası yok |
| S1-02 | Proje ayarları: dikey yön, ürün adı, paket kimliği, hedef kare hızı 60; `SampleScene` → `Oyun` | K | Oyun penceresi dikey; ayarlar K4 ve K7'ye uygun |
| S1-03 | Derleme tanımları: `CatRoyal.Sunum`, `CatRoyal.Sunum.Editor`, `CatRoyal.Sunum.Testler` (EditMode ve PlayMode) | K | Testler komut satırından koşuyor: boş bir test geçiyor |

### E1 — Editörde doğrulama

Bu epik bitmeden yeni kod yazılmaz: bulunan hatalar sonraki işlerin temelidir.

| # | İş | Büyüklük | Kabul |
|---|---|---|---|
| S1-04 | Duman testi (aşağıdaki kontrol listesi) ve hata listesi | O | Liste dolduruldu; her madde "geçti" ya da numaralı hata |
| S1-05 | Bulunan hataların düzeltilmesi (süre sınırı: 1 gün; aşan hatalar listeye yazılıp sprint sonuna bırakılır) | O | Engelleyici hata kalmadı |
| S1-06 | Mini oyun fiziğinin ayarı: sürtünme, sekme, kütle, bırakma yüksekliği parametreye taşınır (K5) ve deneme masasında ayarlanır | O | Değerler `parametreler.csv` içinde; nesneler masadan fırlamıyor, birleşme anında gözle görülür sıçrama yok |
| S1-07 | Otomatik duman testi (PlayMode): sahne açılır, ilk bölüm başlar, bulunan ilk olası hamle oynanır, görünümdeki taş sayısı tahtayla karşılaştırılır | K | Test geçiyor ve komut satırından koşuyor |

**Duman testi kontrol listesi (S1-04).** Altı örnek bölümün her birinde:

1. Geçerli kaydırma, geçersiz kaydırma (geri dönüş), imkânsız hamle (sallanma), dokunarak özel taş etkinleştirme.
2. Dört özel taşın doğuşu ve etkisi; en az üç kombinasyon (çizgi+bomba, küre+çizgi, küre+küre).
3. Başlangıç takviyeleri: kilitli, eldeki, satın alınan; çift renk takviyesi.
4. Dört araç: seçme, hücreye uygulama, seçilemeyen hücrede harcanmaması, eldeki bitince satın alma.
5. Hamle bitince ek hamle teklifi: satın alma, vazgeçme, ikinci uyarı.
6. Kazanma: artan hamle gösterisi, ödül satırları. Kaybetme: can düşmesi. Çıkış onayı.
7. Olası hamle kalmayınca karıştırma; karıştırma da çözmezse baştan başlatma.
8. Çok ekranlı bölüm (`bolum_006`): ekran geçişi ve hedeflerin ekrana göre değişmesi.
9. Kayıt: bölüm arasında kapatıp açma; bölüm ortasında kapatma (kayıp sayılmalı, can düşmeli); bozuk kayıt dosyasıyla açılış (uyarı ve yeni oyuncu).
10. Can: sıfır canla "Oyna" kapalı, can doldurma, sürenin ilerlemesi.

### E2 — Görsel kataloğu

| # | İş | Büyüklük | Kabul |
|---|---|---|---|
| S1-08 | Anahtar şeması ve `GorselKatalogu`: anahtara karşılık dosya varsa onu, yoksa kodla çizilen yer tutucuyu verir (sprite, renk, ölçek) | O | `TahtaGorunumu` içinde renk ve şekil sabiti kalmadı |
| S1-09 | `TahtaGorunumu` ve `FirlatBirlestirSahnesi` kataloğa geçer; katman sayısı için dosya varsa katmanlı görsel, yoksa bugünkü noktalar | O | Tek bir taşın dosyası klasöre konunca oyunda yalnız o taş değişiyor |
| S1-10 | İçe aktarma kuralları: `Gorseller` klasörüne giren dosyaya PPU, süzme ve sıkıştırma ayarı kendiliğinden uygulanır | K | Yeni eklenen PNG elle ayar gerektirmiyor |
| S1-11 | "CatRoyal → Eksik Görselleri Listele" menüsü ve `docs/gorsel_sartnamesi.md`: anahtar listesi, piksel ölçüleri, dosya adları, pivot, kenar payı | K | Şartname sanat denemesinin ölçülerini veriyor; menü yer tutucuyla çizilen anahtarları sayıyor |

Anahtar şeması (taslak; S1-08'de kesinleşir):

| Anahtar | Örnek | Not |
|---|---|---|
| `tas/renk_N` | `tas/renk_0` … `tas/renk_5` | Altı renk; renk körlüğü için her rengin şekli de ayrı olmalı |
| `ozel/<tur>` | `ozel/cizgi`, `ozel/bomba`, `ozel/gudumlu`, `ozel/renk_kuresi` | Çizgi tek görsel, dikey için 90° döndürülür |
| `engel/<ad>/<katman>` | `engel/kutu/2` | `ad` bölüm dosyasındaki engel adıdır; bulunamazsa `engel/_<arketip>` |
| `katman/<ad>/<katman>` | `katman/buz/1` | Alt ve üst katmanlar |
| `hucre/<parca>` | `hucre/zemin` | Tahta zemini ve çerçevesi |
| `efekt/<ad>` | `efekt/parlama`, `efekt/isin` | Patlama, ışın, uçan güdümlü |
| `minioyun/nesne_N` | `minioyun/nesne_3` | Seviye başına bir nesne; `minioyun/gizli` |
| `ui/<ad>` | `ui/dugme`, `ui/panel`, `ui/simge_para` | Dokuz dilimli çerçeveler ve simgeler |

### E3 — UI çatısı (S.2)

| # | İş | Büyüklük | Kabul |
|---|---|---|---|
| S1-12 | `OyunSahnesi`'ni ayırmak: `OyunKoku` (veri, oyuncu, kayıt, analitik, saat), `BolumDenetleyici` (akış, oturum, girdi, olay oynatma ve olay yayını), `IBolumKaynagi` arayüzü (sıradaki bölüm, kurtarma durumu, erişim; şimdilik dosya sırasıyla). Ekranlar bunları okur, kural içermez | O | `OyunSahnesi.cs` kalktı; davranış değişmedi (S1-07 testi geçiyor) |
| S1-13 | Tuval kurulumu: başvuru çözünürlüğü, güvenli alan, katmanlar (ekran, pencere, uçan öğeler, bildirim); yer tutucu `UiTema` (renkler, yazı tipi, çerçeveler katalogdan) | O | Farklı en-boy oranlarında (16:9, 19.5:9, 4:3) taşma yok |
| S1-14 | `EkranYoneticisi`: ekran geçişi, üst üste açılan pencereler, arka plan karartması, geri tuşu; ileride çekirdekteki pencere kuyruğuna (`Pencereler.cs`) bağlanacak biçimde | O | İki pencere üst üste açılıp sırayla kapanıyor; alttaki ekran girdi almıyor |
| S1-15 | Metin tablosu: arayüz metinleri tek yerde (şimdilik Türkçe); Türkçe karakterlerin yazı tipinde görünmesi | K | Kodda dağınık arayüz metni kalmadı; ğ, ş, ı, İ doğru görünüyor |
| S1-16 | Prefab üretici editör betiği (K2): ekran ve pencere prefablarının ilk hâli | O | Menüden üretiliyor; var olan prefab değişmiyor |

### E4 — Ekranlar (S.3, S.4, S.6)

| # | İş | GDD | Büyüklük | Kabul |
|---|---|---|---|---|
| S1-17 | Oyun göstergesi: bölüm numarası, kalan hamle, hedef simgeleri ve sayaçları, dolum göstergesi, para ve can, çıkış düğmesi; tahta, göstergelerin arasına sığacak biçimde kameraya yerleşir | 7.1, 7.2, 3.7 | B | Sayaçlar olaylardan güncelleniyor ve animasyonla aynı anda değişiyor |
| S1-18 | Hedef simgesine uçuş: kırılan ya da toplanan hedef öğesi simgeye uçar, sayaç varışta düşer | 7.1.5 | O | Uçuş bitmeden sayaç değişmiyor; aynı anda çok öğe uçarken takılma yok |
| S1-19 | Araç çubuğu: adet, kilit, fiyat, seçili durum, "bir hücreye dokun" yönlendirmesi | 3.9.4, 9.3.4 | O | Duman testinin 4. maddesi yeni arayüzde geçiyor |
| S1-20 | Bölüm öncesi ekranı: hedefler, zorluk etiketi, takviye seçimi, seri takviyesi, çift renk, çarpan düzeyi seçimi, can yoksa doldurma | 9.3.2, 8.8.4, 9.10.5 | O | Çarpan düzeyi seçilebiliyor (bugün ekranı yok) |
| S1-21 | Pencereler: çıkış onayı, hamle bitti ve ek hamle teklifi (ikinci uyarıyla), olası hamle kalmadı | 7.4, 7.5 | O | Duman testinin 5. ve 7. maddeleri geçiyor |
| S1-22 | Sonuç ekranı ve artan hamle gösterisi (dokunarak atlama) | 7.6.2, 9.12 | O | Kazanma, kayıp ve baştan başlatma ayrı görünüyor; gösteri atlanabiliyor |
| S1-23 | Zor bölüm görünümü: etikete göre gösterge ve arka plan çeşidi (yer tutucu renk) | 8.8.4 | K | Zor ve çok zor bölüm ilk bakışta ayırt ediliyor |
| S1-24 | Geliştirici paneli: önceki/sonraki bölüm, kapıları aç, kaydı sil, mini oyunu dene; yalnız editörde ve geliştirme derlemesinde | — | K | Yayın derlemesinde panel yok |
| S1-25 | **Esnek.** Mini oyun göstergesinin (siparişler, atış sayısı, çıkış) yeni çatıya taşınması | 10.8.4 | O | Sunum'da `OnGUI` kalmadı |

### E5 — Animasyonlar (S.5)

| # | İş | Büyüklük | Kabul |
|---|---|---|---|
| S1-26 | `OlayZamanlayici`: olay listesinden ve parametrelerden her adımın beklemesini hesaplayan, Unity'ye bağlı olmayan sınıf; EditMode testleriyle | O | Aşağıdaki 9 parametrenin her biri için değeri değişince beklemenin değiştiğini gösteren test |
| S1-27 | `TahtaGorunumu.Oynat`'ın zamanlayıcıya geçmesi ve eksik görsel karşılıklar: bomba halkaları, ardışık ışınlar, kürenin beklemesi, çift renk geçişi, dönüşen taşların sırayla patlaması, tahta temizleme halkaları | B | Her kombinasyon gözle ayırt ediliyor; 13 `sunum_` parametresinin 13'ü okunuyor |
| S1-28 | Düşme: sabit süre yerine ivme ve azami hız (`sunum_dusme_ivmesi`, `sunum_dusme_azami_hizi`); iniş anında küçük esneme | O | Uzun düşen taş kısa düşenden sonra iniyor; hız sınırı aşılmıyor |
| S1-29 | Nesne havuzu ve `Esitle`'nin fark alarak çalışması; geliştirme derlemesinde görünüm ile tahta uyuşmazsa uyarı | O | Hamle sonunda toplu yok etme yok; uyuşmazlık uyarısı duman testinde hiç çıkmıyor |

Parametrelerin bağlanacağı olaylar:

| Parametre | Olay | Davranış |
|---|---|---|
| `sunum_bomba_baslangic_gecikmesi` | `OzelTasEtkinlesti` (bomba) | İlk halkadan önce bekleme |
| `sunum_renk_isin_araligi` | ardışık `IsinGonderildi` | İki ışın arası |
| `sunum_renk_kuresi_tetik_beklemesi` | `RenkKuresiTetiklendi` | Zincirle vurulan kürenin beklemesi |
| `sunum_cift_renk_gecis_suresi` | ikinci `RenkSecildi` | Renk değiştirme animasyonu |
| `sunum_renk_cizgi_patlama_arasi` | `KombinasyonCalisti` (küre+çizgi) sonrası `OzelTasEtkinlesti` | Dönüşen çizgilerin sırayla patlaması |
| `sunum_renk_bomba_beklemesi` | `KombinasyonCalisti` (küre+bomba) | Dönüşümden patlamaya bekleme |
| `sunum_renk_gudumlu_kalkis_arasi` | ardışık `GudumluKalkti` | İki kalkış arası |
| `sunum_tahta_temizleme_halka_arasi` | `KombinasyonCalisti` (küre+küre) | Halkalar arası |
| `sunum_dusme_ivmesi` | `TasDustu`, `TasGirdi`, `TasCaprazKaydi` | Düşme hızlanması |

Ön inceleme (S1-26'nın ilk işi): olayların bu ayrımı yapmaya yettiğini doğrulamak. Yetmezse çekirdek olayına alan eklenir; kural değişmez, yalnız olay zenginleşir ve çekirdek testi eklenir.

### E6 — İçerik bağlantısı (Aşama 2 ve 7'nin açık kalanları)

| # | İş | Büyüklük | Kabul |
|---|---|---|---|
| S1-30 | `OyunVerisi` → `BolumKitapligi`: paket okuma (K6), bölümün oyuncunun ilerlemesine göre seçilmesi, bölüm yok ya da iniyor durumları; sahte sunucunun sahneye bağlanması ve `Esitle` | O | Kazanınca sıradaki bölüm ilerlemeden geliyor; paket bitince "yeni bölümler yakında" durumu |
| S1-31 | Kurtarma akışı: `KurtarmaAkisi.BolumeGel`, kurtarma bölümü ya da mini oyun (`FirlatBirlestirSahnesi.Ac` → `MiniOyunSonucunuIsle`), yedek bölüm, kayıpta can düşmemesi | O | Deneme paketinde 12. bölümden sonra kurtarma bölümü açılıyor; kayıpta can aynı kalıyor |
| S1-32 | Bonus bölümü işareti ve engel tanıtım penceresi (pencere kuyruğundan) | K | Tanıtım bölümünde pencere bir kez gösteriliyor, atlanabiliyor |
| S1-33 | Deneme paketi: geliştirici panelinden, örnek bölümlerden çalışma anında kurulan paket (dosya yazılmaz, `veri/bolumler` değişmez) | K | Gerçek içerik olmadan S1-30…32 denenebiliyor |

### E7 — Cihaz (Esnek)

**Öncelikli platform iOS'tur (2026-12-19 kararı).** Android ikincildir: S1-34 yapıldı ve masaüstünde `file://` ile
sınandı, cihazda denenmedi; çalıştığı varsayılır. Android'e ayrıca zaman ayrılmaz.

| # | İş | Büyüklük | Kabul |
|---|---|---|---|
| S1-34 | Veri okumayı Android'de çalışır yapmak (`StreamingAssets` oradan dosya olarak okunamaz) | K | Yapıldı (`VeriHazirlayici`, `dizin.txt`); cihazda denenmedi |
| S1-35 | Bir **iPhone**'da deneme derlemesi: güvenli alan (çentik, ana ekran çubuğu), dokunma hassasiyeti, kare hızı | O | Örnek bölümler iPhone'da oynanıyor; ölçülen kare hızı yazıldı. Önkoşul: Unity Hub'dan iOS Build Support modülü (Xcode 16 kurulu) ve imzalama için Apple geliştirici hesabı |

## Çoklu ajan düzeni

İşler dört dalgaya ve dokuz ajana bölündü. Bir dalganın ajanları aynı anda çalışır; dalga, bütün dalları ana dala birleştirilip duman testi geçince kapanır. Bölmenin ölçütü dosya sahipliğidir: **aynı dalgada iki ajan aynı dosyaya yazmaz.**

### Ajanlar

| Ajan | Dalga | İşler | Sahip olduğu dosyalar | Önkoşul |
|---|---|---|---|---|
| **Orkestratör** (ana oturum) | hepsi | S1-01, 02, 03, 04, 05; her dalga sonunda birleştirme, inceleme, duman testi; S1-34, 35 | `ProjectSettings/`, `Packages/`, sahne dosyası, `docs/yol_haritasi.md`, `docs/sprint_1_unity.md`, bütün `.asmdef` dosyaları | — |
| **A-Fizik** | 0 | S1-06 | `FirlatBirlestirSahnesi.cs`, `MasaNesnesiGorunumu.cs`, `docs/parametreler.csv` | S1-03 |
| **A-Test** | 0 | S1-07 | `Unity/Assets/Sunum.Testler/` | S1-03 |
| **B-Katalog** | 1 | S1-08, 09, 10, 11 | `SekilUretici.cs`, `GorselKatalogu.cs` (yeni), `TahtaGorunumu.cs`, `FirlatBirlestirSahnesi.cs`, `Unity/Assets/Editor/Gorsel*`, `docs/gorsel_sartnamesi.md` | Dalga 0 kapandı |
| **C-Çatı** | 1 | S1-12, 13, 14, 15, 16 | `OyunSahnesi.cs` (kalkar), `OyunKoku.cs`, `BolumDenetleyici.cs`, `Unity/Assets/Sunum/UI/Cati/`, `Unity/Assets/Editor/Prefab*` | Dalga 0 kapandı |
| **D-Zamanlayıcı** | 1 | S1-26 | `Unity/Assets/Sunum/Zamanlama/` (yeni), testleri; gerekirse `Cekirdek/Olaylar/` ve onun çekirdek testi | Dalga 0 kapandı |
| **E-Oyun ekranı** | 2 | S1-17, 18, 19, 23 | `Unity/Assets/Sunum/UI/Oyun/`, `BolumDenetleyici.cs`, `OyunGostergesiEkrani.prefab` | Dalga 1 kapandı |
| **F-Akış ekranları** | 2 | S1-20, 21, 22, 24 | `Unity/Assets/Sunum/UI/Akis/`, `Unity/Assets/Sunum/UI/Gelistirici/`, öteki ekran ve pencere prefabları | Dalga 1 kapandı |
| **G-Animasyon** | 2 | S1-27, 28, 29 | `TahtaGorunumu.cs`, `Unity/Assets/Sunum/Zamanlama/` | Dalga 1 kapandı |
| **H-İçerik** | 2 | S1-30, 31, 32, 33 | `OyunVerisi.cs`, `OyunKoku.cs`, `Unity/Assets/Sunum/Icerik/` (yeni) | Dalga 1 kapandı |
| **I-Mini oyun arayüzü** (esnek) | 3 | S1-25 | `FirlatBirlestirSahnesi.cs`, `Unity/Assets/Sunum/UI/MiniOyun/` | Dalga 2 kapandı |

Dalga 2'de iki sınır önceden çizilir, yoksa ajanlar çakışır:

- **E ile G arasında:** hedef simgesine uçuşun (S1-18) kaynağı tahtadaki nesnedir. C-Çatı, Dalga 1'de `BolumDenetleyici` içine olay yayını koyar (`OlayOynatildi`, tahta konumundan ekran konumuna çeviri). E yalnız bu yayını dinler; `TahtaGorunumu.cs`'ye dokunmaz.
- **E ile G arasında (Dalga 1 sonrası ek):** `BolumDenetleyici.OlayOynatildi` bugün bir hamlenin olaylarını oynatma başlarken topluca yayınlar. G-Animasyon, S1-27'de `TahtaGorunumu`'na her olayın oynatılmaya başladığını bildiren bir olay ekler; E yalnız `OlayOynatildi`'yi dinler; ikisini orkestratör birleştirmede bağlar.
- **E ile H arasında:** mini oyunla oynanan kurtarma bölümünün akışını (S1-31) H, `Unity/Assets/Sunum/Icerik/` altında kendi sınıfında yazar; `BolumDenetleyici.cs`'e gereken bağlantıyı orkestratör birleştirmede ekler.
- **E ile F arasında:** her biri ekranlarını kuran tek bir giriş noktası verir (`Baglan(OyunKoku)`); yeni ekranlar geçici `EskiArayuz.cs` ile yan yana yazılır. `EskiArayuz.cs` orkestratöründür: dört dal birleşip duman testi yeni arayüzde geçince onu orkestratör kaldırır. `TurkceMetinler.cs`'e her ajan yalnız kendi başlıklı bloğunu ekler.
- **F ile H arasında:** C-Çatı, Dalga 1'de `IBolumKaynagi` arayüzünü tanımlar (sıradaki bölüm, kurtarma durumu, erişim). F ekranları bu arayüzü okur; H arayüzün gerçek uygulamasını yazar. `OyunKoku.cs` Dalga 2'de yalnız H'nindir.

### Dalgalar

| Dalga | Gün | Paralel ajanlar | Kapanış koşulu (orkestratör ve siz) |
|---|---|---|---|
| 0 — Kapı | 1–3 | Orkestratör sıralı çalışır; S1-03'ten sonra A-Fizik ve A-Test paralel | Duman testi yapıldı, engelleyici hata yok, otomatik duman testi geçiyor |
| 1 — Temel | 3–5 | B-Katalog, C-Çatı, D-Zamanlayıcı | Üç dal birleşti; oyun eski arayüzle (ayrışmış kodla) oynanıyor; klasöre konan görsel görünüyor |
| 2 — Ekranlar | 6–8 | E-Oyun ekranı, F-Akış ekranları, G-Animasyon, H-İçerik | Dört dal birleşti; duman testinin on maddesi yeni arayüzde geçiyor |
| 3 — Kapanış | 9–10 | Orkestratör; esnekse I-Mini oyun arayüzü ve cihaz derlemesi | Sprint çıkış ölçütleri |

Dalga 1'de C-Çatı en uzun dal (5 iş); B ve D ondan önce biter. Erken biten dal beklemez: orkestratör onu hemen birleştirir, C kendi dalını ana dala göre günceller.

### Ortak kurallar (her ajanın görev tanımına eklenir)

1. **Kendi worktree'nde çalış**, yalnız "sahip olduğu dosyalar" sütunundakilere yaz. Başka dosyada değişiklik gerekiyorsa yapma; ne gerektiğini raporunda yaz.
2. **Açık Unity editörüne dokunma.** Editör tek proje klasörünü açar ve o klasör orkestratörün ana çalışma kopyasıdır. Derleme ve test için kendi worktree'nde editörü pencere açmadan (batch kipinde) çalıştır; ilk içe aktarma birkaç dakika sürer.
3. **`.meta` dosyalarını commit et.** Yeni dosya eklediysen, commit etmeden önce batch kipinde bir içe aktarma çalıştır ki `.meta` dosyaları oluşsun. Prefablar betikleri `.meta` içindeki kimlikle bulur; kimliksiz betik bağlantıyı koparır.
4. **Sunum'a kural koyma.** Oyun ve ekonomi kararı çekirdektedir; süre ve hız `parametreler.csv`'den okunur. Yeni parametreyi yalnız A-Fizik ekler (Dalga 0); sonraki dalgalarda parametre gerekirse orkestratöre bildir.
5. **Bölüm dosyası üretme.** `veri/bolumler` altına yazma; deneme için gereken bölümler testin içinde ya da çalışma anında kurulur.
6. **Bitirirken:** `dotnet test` ve Unity testleri geçiyor; rapor şunları içerir: değişen dosyalar, kabul gözleminin nasıl sınandığı, editörde elle bakılması gerekenler, sahiplik dışı ihtiyaçlar. Dalı itme (push), birleştirme; birleştirmeyi orkestratör yapar.

### Model önerisi

Ölçüt: iş iyi tanımlı ve kalıba uyuyorsa **Sonnet** yeter. Tasarım kararı içeriyor, birden çok dosyanın davranışını koruyarak değiştiriyor ya da GDD kuralını doğru okumayı gerektiriyorsa **Opus**. **Fable** yalnız orkestratörde ve sprintin en riskli iki işinde: bunlarda bir hata bütün dalgayı geri çevirir. Salt okuma taramaları için **Haiku**.

| Ajan / iş | Model | Neden |
|---|---|---|
| Orkestratör: birleştirme, inceleme, hata ayıklama (S1-05), dalga kapanışı | **Fable** | Bütün dalların bağlamını tutar; birleştirme çakışması ve duman testi hatalarında neden bulma |
| Orkestratör: S1-01, 02, 03 | Sonnet (ya da orkestratörün kendisi) | Mekanik kurulum |
| A-Fizik: S1-06 | **Opus** | Fizik hissi deneme-yanılma ister; birleşme anındaki kararsızlık nedenini bulmak gerekir |
| A-Test: S1-07 | **Sonnet** | Tanımı net tek test |
| B-Katalog: S1-08, 09, 10, 11 | **Sonnet** | Anahtar şeması planda verildi; iş, var olan çağrıları kataloğa taşımak |
| C-Çatı: S1-12 (`OyunSahnesi` ayrıştırması) | **Fable** | 937 satırlık sınıf, davranışı bozmadan bölünecek; Dalga 2'nin dört ajanı bu sınırlara dayanır |
| C-Çatı: S1-13, 14 | **Opus** | Ekran yöneticisi ve tuval katmanları mimari karardır |
| C-Çatı: S1-15, 16 | **Sonnet** | Metin taşıma ve prefab üretici betik |
| D-Zamanlayıcı: S1-26 | **Opus** | GDD'deki zamanlama kurallarını olay dizisine doğru eşlemek; olay yetmezse çekirdeğe alan eklemek |
| E-Oyun ekranı: S1-17, 18 | **Opus** | Sayaçların animasyonla eşzamanlanması ve dünya–arayüz uçuşu |
| E-Oyun ekranı: S1-19, 23 | **Sonnet** | Kalıbı S1-17'de kurulmuş ekran parçaları |
| F-Akış ekranları: S1-20, 21, 22, 24 | **Sonnet** | Var olan OnGUI ekranlarının yeni çatıya bire bir taşınması |
| G-Animasyon: S1-27 | **Fable** | On kombinasyonun sıralaması; görünüm ile tahtanın uyumunu her adımda korumak; sprintin en ince işi |
| G-Animasyon: S1-28, 29 | **Opus** | İvmeli düşme ve havuz; `Esitle`'nin fark almaya çevrilmesi |
| H-İçerik: S1-30, 31 | **Opus** | Kurtarma, yedek bölüm ve mini oyun dallarının çekirdek akışına doğru bağlanması |
| H-İçerik: S1-32, 33 | **Sonnet** | Küçük ve tanımlı |
| I-Mini oyun arayüzü: S1-25 | **Sonnet** | Taşıma işi |
| Ön incelemeler (olay alanları, çağrı yerleri taraması) | **Haiku** (Explore ajanı) | Salt okuma; yalnız sonuç lazım |

Bütçe sıkıysa Fable'ı yalnız orkestratörde tutup S1-12 ve S1-27'yi Opus'a verin; bu durumda o iki dalı birleştirmeden önce orkestratörün incelemesi zorunlu olur. Tersine, her işi Fable'a vermek kaliteyi az, maliyeti çok artırır: işlerin yarısı taşıma ve kalıp işidir.

Bir ajan birden çok modelle çalışıyorsa (örneğin C-Çatı) iş sırayla aynı worktree'de, model değiştirilerek yürür: önce S1-12 Fable ile, kabulünden sonra S1-13 ve 14 Opus ile, sonra S1-15 ve 16 Sonnet ile.

### Görev tanımı kalıbı

Her ajan sıfırdan başlar; aşağıdaki kalıp doldurulup verilir.

```text
Görev: <ajan adı> — <iş numaraları>, docs/sprint_1_unity.md içindeki tanım ve kabul gözlemleriyle.
Oku: docs/sprint_1_unity.md ("İş listesi"nde kendi işlerin, "Ortak kurallar"), docs/GDD.md içinde <ilgili bölümler>,
     <okunacak kod dosyaları>.
Yaz: yalnız <sahip olduğu dosyalar>. Bunların dışına yazma.
Dayandığın arayüzler: <önceki dalgadan gelen sınıf ve arayüzler>.
Bitti sayılır: <kabul gözlemleri>; dotnet test ve Unity testleri geçiyor; .meta dosyaları commit edildi.
Rapor: değişen dosyalar, kabulün nasıl sınandığı, editörde elle bakılacaklar, sahiplik dışı ihtiyaçlar.
```

## Takvim

| Gün | Dalga | Ajanlar | Siz |
|---|---|---|---|
| 1 | 0 | Orkestratör: S1-01, 02, 03 | K4 ve K7 onayı; editörü açıp commit onayı |
| 2 | 0 | A-Fizik: S1-06; A-Test: S1-07; orkestratör: S1-04 hazırlığı | **Duman testi (S1-04)**, mini oyun fizik denemesi; K3, K5 |
| 3 | 0 → 1 | Orkestratör: S1-05; dalga kapanınca B, C, D başlar | Düzeltmelerin kontrolü; K1, K2; sanat denemesine başlama |
| 4 | 1 | B: S1-08…11; C: S1-12; D: S1-26 | Ayrışmış kodla duman testi (S1-12 kabulü); şartnameyi okuma |
| 5 | 1 | C: S1-13…16; orkestratör: B ve D'yi birleştirir | İlk deneme görsellerini kataloğa koyma; prefabların ilk hâline bakış |
| 6 | 2 | E, F, G, H başlar | K6; sanat denemesi |
| 7 | 2 | E: S1-17, 18; F: S1-20, 21; G: S1-27; H: S1-30, 31 | Gösterge yerleşimi ve animasyon zamanlaması geri bildirimi |
| 8 | 2 | E: S1-19, 23; F: S1-22, 24; G: S1-28, 29; H: S1-32, 33 | Ekranların denenmesi |
| 9 | 2 → 3 | Orkestratör: dört dalı birleştirir, inceleme; esnekse I: S1-25 | **Tam duman testi tekrarı** |
| 10 | 3 | Orkestratör: kalan hatalar, S1-34, 35 (esnek), yol haritası güncellemesi | Sprint değerlendirmesi |

Paralellik kod yazma süresini kısaltır; editörde elle deneme ise tek kişidedir ve kısalmaz. Bu yüzden süre 10 gün kaldı: kazanılan zaman, dalga kapanışlarındaki birleştirme ve denemeye ayrıldı. Gecikme olursa çıkarılma sırası: S1-35, S1-34, S1-25, S1-29, S1-23.

## Paralel hat — sanat yönü denemesi (S.1, sizde)

Amaç toplu üretim değil, stilin oyunda nasıl durduğunu görmek. Ölçüler S1-11'deki şartnameyle kesinleşir (4. gün); o zamana kadar eskiz ve palet çalışılır.

| Teslim | Adet | Not |
|---|---|---|
| Renk paleti ve iki arka plan tonu (olağan, zor bölüm) | 1 | Altı taş rengi küçük ekranda ve renk körlüğünde ayırt edilmeli |
| Normal taşlar | 6 | Her renk ayrı bir şekil |
| Özel taşlar | 4 | Çizgi, bomba, güdümlü, renk küresi |
| Bir engel, üç katman durumuyla | 3 | Hasar aşamalarının okunurluğu için |
| Hücre zemini ve tahta çerçevesi | 2 | |
| Düğme ve panel çerçevesi (dokuz dilimli), para / can / yıldız / hamle simgeleri | 6 | Arayüz dili |
| Kedi ana karakteri | 1 eskiz | Kurtarma temasının (S.7) temeli |
| Yazı tipi seçimi | 1 | Türkçe karakterleri ve ticari kullanım lisansı olmalı |

## Bitti tanımı

Bir iş şu koşullarla biter:

1. Editörde derleme hatası ve yeni uyarı yok.
2. `dotnet test` ve Unity testleri geçiyor.
3. Kabul gözlemi editörde oynanarak görüldü (kimin gördüğü yazılır).
4. Sunum katmanına oyun ya da ekonomi kuralı girmedi; süre ve hız değerleri `parametreler.csv`'den geliyor.
5. `docs/yol_haritasi.md` içindeki ilgili "Açık kalanlar" maddesi güncellendi.

## Sprint çıkış ölçütleri

- Sunum'da `OnGUI` yalnız geliştirici panelinde (S1-25 yapıldıysa hiç) kalıyor.
- Duman testinin on maddesi yeni arayüzde geçiyor.
- `sunum_` parametrelerinin 13'ü de okunuyor.
- Klasöre konan bir görsel, kod değişmeden oyunda görünüyor.
- Deneme paketiyle 1. bölümden kurtarma bölümüne kadar kesintisiz oynanıyor.
- `docs/gorsel_sartnamesi.md` toplu üretime başlamaya yetiyor.

## Riskler

| Risk | Olasılık | Önlem |
|---|---|---|
| Duman testinde çok hata çıkar, E1 uzar | Orta | S1-05'te bir günlük sınır; aşan hatalar listeye, E7 çıkarılır |
| Olaylar animasyon ayrımına yetmez (E5) | Orta | Ön inceleme S1-26'nın başında; gerekirse olaya alan eklenir, kural değişmez |
| Editör denemesi sizde biriktiği için işler "kabul bekliyor"da kalır | Orta | Her gün sonunda denenecekler kısa liste olarak verilir; S1-07 otomatik testi genişletilir |
| Prefablar elle düzenlendikten sonra üretici betik çakışır | Düşük | Betik var olan prefaba dokunmaz (K2) |
| `OyunSahnesi` ayrıştırılırken davranış bozulur | Orta | S1-07 testi ayrıştırmadan önce yazılır; ayrıştırma tek başına bir commit |
| Sanat denemesi gecikir | Yüksek | Sprint hedefi görsele bağlı değil; yer tutucularla tamamlanır |

## Sprint 2 adayları

1. **Bölüm düzenleyici** (Unity editör penceresi): tahtayı boyayarak bölüm ve mini oyun masası tasarlama, doğrulayıcının sonucunu anında gösterme, "bu bölümü oyna" düğmesi. İlk 50 bölümün elle tasarımını hızlandırır.
2. Bölüm haritası ve ana ekran (S.9, S.10'un ilk parçası): can, para, günlük ödül penceresi.
3. Kurtarma bölümü ana teması (S.7): sahne ve geçiş efekti.
4. Ses altyapısı ve ilk efektler.
5. Sprint 1'den taşan "Esnek" işler (S1-35 iPhone denemesi).
6. **Görsel tasarım:** sanat yönü (palet, taş biçimleri, kedi karakteri, yazı tipi), önce oyun ekranı, sonra paneller ve
   meta ekranları. Görseller `docs/gorsel_sartnamesi.md`'ye göre anahtar anahtar girer.
