using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Sunucu;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Oyunun kökü (S1-12): veri, oyuncu, kayıt, analitik ve saat buradadır. Boş bir sahnede kendini kurar; bölüm
    /// akışını yürüten <see cref="BolumDenetleyici"/>'yi ve arayüzü aynı nesneye ekler. Oyun kuralı ve ekonomi kuralı
    /// içermez: ekonomi meta katmandadır (<see cref="Cekirdek.Meta.Oyuncu"/>).
    ///
    /// Oyuncu durumu <see cref="OyuncuDeposu"/> ile kaydedilir ve açılışta yüklenir (GDD 9.1.5).
    /// </summary>
    public sealed class OyunKoku : MonoBehaviour
    {
        private const float KayitAraligi = 2f;
        private const float BildirimSuresi = 2.5f;

        private readonly ISaat _saat = new SistemSaati();
        private readonly IAnalitik _analitik = new GunlukAnalitigi();

        // Yol tembel çözülür (H-01): alan başlatıcısında persistentDataPath okunmaz.
        private OyuncuDeposu _depo = new OyuncuDeposu();
        private IndirilenPaketDeposu _paketDeposu = new IndirilenPaketDeposu();
        private IDisposable _analitikBagi;
        private float _sonKayitDenetimi;
        private string _bildirim;
        private float _bildirimBitis;

        /// <summary>Parametreler, AK bayrakları ve bölüm dosyaları; yükleme başarısızsa null.</summary>
        public OyunVerisi Veri { get; private set; }

        /// <summary>Oyuncu. Kayıt silinince yeni bir nesneyle değişir; saklamayın, her seferinde buradan okuyun.</summary>
        public Oyuncu Oyuncu { get; private set; }

        public ZorlukEtiketTablosu Etiketler { get; private set; }

        /// <summary>Sıradaki bölümün kaynağı (<see cref="PaketKaynagi"/>).</summary>
        public IBolumKaynagi BolumKaynagi { get; private set; }

        /// <summary>
        /// Bölüm kitaplığına dayanan kaynak (S1-30): ilerlemeye göre bölüm, paket durumları, kurtarma bölümleri.
        /// Kitaplıkta paket yokken örnek bölüm dosyalarını sırayla verir. <see cref="BolumKaynagi"/> ile aynı nesnedir.
        /// </summary>
        public PaketBolumKaynagi PaketKaynagi { get; private set; }

        /// <summary>Kurulu bölüm paketleri (GDD 8.11).</summary>
        public BolumKitapligi Kitaplik { get; private set; }

        /// <summary>
        /// Sahte sunucu (Aşama 1): gerçek sunucu gelene dek bellekte çalışır. Paket yayımlamak ya da yapılandırma
        /// değiştirmek için doğrudan kullanılır; sonra <see cref="SunucuylaEsitle"/> çağrılır.
        /// </summary>
        public YerelSahteSunucu Sunucu { get; private set; }

        /// <summary>Bonus bölümü işareti (S1-32); veri yüklenene dek null.</summary>
        public BonusIsareti Bonus { get; private set; }

        /// <summary>Engel tanıtım pencerelerini kuyruğa ekleyen (S1-32); veri yüklenene dek null.</summary>
        public EngelTanitimlari EngelTanitimlari { get; private set; }

        /// <summary>Pencere kuyruğunu ekran yöneticisine bağlayan (S1-32); veri yüklenene dek null.</summary>
        public KuyrukPenceresiBaglayici PencereBaglayici { get; private set; }

        /// <summary>Bölüm tanımı bonus bölümü mü (GDD 8.7)? Ekranlar rozet için bunu kullanır.</summary>
        public bool BonusMu(BolumTanimi tanim) => Bonus != null && Bonus.Mi(tanim);

        /// <summary>Bölüm akışını yürüten denetleyici.</summary>
        public BolumDenetleyici Denetleyici { get; private set; }

        /// <summary>Yeni arayüzün yöneticisi (S1-14): tuval, ekranlar, pencereler. Ekran eklenene dek boştur.</summary>
        public EkranYoneticisi Ekranlar { get; private set; }

        public ISaat Saat => _saat;

        public DateTime Simdi => _saat.SimdiUtc;

        /// <summary>Açılışta veri yüklenemediyse hata metni; yoksa null.</summary>
        public string Hata { get; private set; }

        /// <summary>Gösterilecek kısa bildirim; süresi dolduysa ya da yoksa null.</summary>
        public string GecerliBildirim => _bildirim != null && Time.time < _bildirimBitis ? _bildirim : null;

        /// <summary>Yeni bir bildirim verildi.</summary>
        public event Action<string> Bildirildi;

        /// <summary>Oyuncu kaydının deposu. Yalnız <c>Start</c>'tan önce değiştirilir (test, geçici dosya).</summary>
        internal OyuncuDeposu Depo
        {
            get => _depo;
            set => _depo = value;
        }

        /// <summary>İndirilen paketlerin deposu. Yalnız <c>Start</c>'tan önce değiştirilir (test, geçici klasör).</summary>
        internal IndirilenPaketDeposu PaketDeposu
        {
            get => _paketDeposu;
            set => _paketDeposu = value;
        }

        /// <summary>
        /// Sahnede bu bileşen yoksa, sahne yüklendiğinde kendiliğinden eklenir. Bilinen kusur H-02 (aynen korundu):
        /// bu yöntem yalnız oyunun başında çalışır; sonradan yüklenen sahnede kök kendiliğinden kurulmaz.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void KendiniKur()
        {
            if (FindAnyObjectByType<OyunKoku>() == null)
            {
                new GameObject("CatRoyal Oyun").AddComponent<OyunKoku>();
            }
        }

        private void Awake()
        {
            // Bileşenler veri yüklenmeden eklenir: yükleme hatasını da arayüz (bölüm öncesi ekranı) gösterir.
            Denetleyici = gameObject.AddComponent<BolumDenetleyici>();
            Ekranlar = EkranYoneticisi.Kur(transform);
            CatRoyal.Sunum.Oyun.OyunArayuzu.Baglan(this);
            CatRoyal.Sunum.Akis.AkisArayuzu.Baglan(this);
            CatRoyal.Sunum.MiniOyun.MiniOyunArayuzu.Baglan(this);
            if (CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu.Etkin)
            {
                CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu.Baglan(this);
            }
        }

        private IEnumerator Start()
        {
            // Hedef kare hızı (S1-02). Mobilde vSync sayısı yok sayılır; editörde ve masaüstünde hızı bu belirlesin.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            // Android'de veri APK'nın içindedir: önce kalıcı klasöre çıkarılır (S1-34). Öteki platformlarda bekleme yok.
            if (VeriHazirlayici.CikarmaGerekli)
            {
                string cikarmaHatasi = null;
                yield return VeriHazirlayici.Hazirla(h => cikarmaHatasi = h);
                if (cikarmaHatasi != null)
                {
                    Hata = cikarmaHatasi;
                    Debug.LogError("CatRoyal: veri hazırlanamadı: " + cikarmaHatasi);
                    yield break;
                }
            }

            Yukle();
        }

        /// <summary>Veriyi ve oyuncuyu yükler, içeriği ve denetleyiciyi kurar; hata olursa <see cref="Hata"/>'ya yazar.</summary>
        private void Yukle()
        {
            try
            {
                Veri = OyunVerisi.Yukle();
                if (Veri.BolumDosyalari.Count == 0 && Veri.PaketKlasorleri.Count == 0)
                {
                    throw new InvalidOperationException(Metinler.Al("hata.bolum_yok"));
                }

                OyuncuyuYukle();
                Etiketler = Veri.EtiketTablosu();
                IcerigiKur();
                PencereleriKur();
                Denetleyici.Kur(this);
            }
            catch (Exception hata)
            {
                Hata = hata.Message;
                Debug.LogException(hata);
            }
        }

        // ------------------------------------------------------------------ İçerik ve sunucu (S1-30)

        /// <summary>
        /// Bölüm kitaplığını kurar: uygulamayla gelen paketler (K6), sonra diske yazılmış indirilen paketler (sürümü
        /// yeniyse yerine geçer). Kaynak kitaplığa dayanır; paket yoksa örnek bölüm dosyalarına düşer. Sonra sahte
        /// sunucuyla eşitlenir.
        /// </summary>
        private void IcerigiKur()
        {
            Sunucu = new YerelSahteSunucu(_saat);
            Kitaplik = new BolumKitapligi(Veri.Parametreler);

            var uyarilar = new List<string>();
            for (int i = 0; i < Veri.PaketKlasorleri.Count; i++)
            {
                try
                {
                    Kitaplik.Kur(Veri.PaketOku(i));
                }
                catch (Exception hata) when (hata is BolumVerisiHatasi || hata is IOException)
                {
                    uyarilar.Add(Path.GetFileName(Veri.PaketKlasorleri[i]) + ": " + hata.Message);
                }
            }

            foreach (var paket in _paketDeposu.Oku(uyarilar))
            {
                try
                {
                    Kitaplik.Kur(paket);
                }
                catch (BolumVerisiHatasi hata)
                {
                    uyarilar.Add(hata.Message);
                }
            }

            foreach (string uyari in uyarilar)
            {
                Debug.LogWarning("CatRoyal: " + Metinler.Al("icerik.paket_kurulamadi", uyari));
            }

            if (uyarilar.Count > 0)
            {
                Bildir(Metinler.Al("icerik.paket_kurulamadi", uyarilar[0]));
            }

            var yerlesik = Veri.BolumDosyalari.Count > 0 ? new YerlesikBolumKaynagi(Veri, () => Oyuncu, Etiketler) : null;
            PaketKaynagi = new PaketBolumKaynagi(
                Kitaplik, () => Oyuncu, Etiketler, Veri.Parametreler, yerlesik, yerlesikKurtarma: Veri.KurtarmaOku);
            BolumKaynagi = PaketKaynagi;
            if (!PaketKaynagi.PaketVar && yerlesik == null)
            {
                throw new InvalidOperationException(Metinler.Al("icerik.paket_kurulamadi", string.Join("; ", uyarilar)));
            }

            SunucuylaEsitle();
        }

        /// <summary>
        /// Sahte sunucuyla eşitler: oyuncu ayarları, zorluk etiketleri, dönemler ve olaylar
        /// (<see cref="SunucuEsitleyici.Uygula"/>); yayımlanmış en yüksek bölüm ve yeni ya da güncellenmiş paketler
        /// (<see cref="PaketBolumKaynagi.Esitle"/>). İnen paketler diske yazılır. Açılışta ve uygulama öne gelince
        /// çağrılır; "bölümler indiriliyor" durumunda ekran da çağırabilir.
        /// </summary>
        /// <param name="diskeYaz">İnen paketler diske yazılsın mı? Geliştirici deneme paketi yazılmaz (S1-33).</param>
        /// <returns>Sunucuya ulaşılamadıysa false.</returns>
        public bool SunucuylaEsitle(bool diskeYaz = true)
        {
            if (Sunucu == null || Oyuncu == null || PaketKaynagi == null)
            {
                return false;
            }

            // Takvim ayı sezon, hafta pazartesiden pazartesiyedir; gerçek sunucu gelince dönemleri o bildirir.
            Sunucu.Ayarlar.Sezon = MetaIcerik.Sezon(Simdi);
            Sunucu.Ayarlar.Hafta = MetaIcerik.Hafta(Simdi);

            // Biten dönemin alınmamış ödülleri eşitlemede verilir, yeni dönemin hattı ardından doldurulur.
            MetaIcerik.HatOdulleriniVer(Oyuncu);
            bool tamam = SunucuEsitleyici.Uygula(Sunucu, Oyuncu, Etiketler);
            MetaIcerik.HatOdulleriniVer(Oyuncu);

            // Gösterilemeden kapanan tanıtımlar yeniden kuyruğa girer; gösterilmiş olanlar eklenmez (GDD 9.4.5).
            OzellikTanitimlari.KapilariDenetle(Oyuncu, yalnizYeni: true);
            if (Oyuncu.GunlukOdul.SaatHilesiniDenetle(Simdi))
            {
                Bildir(Metinler.Al("gunluk.saat_uyarisi"));
            }

            foreach (var paket in PaketKaynagi.Esitle(Sunucu))
            {
                // Paket değişti: tanıtım türleri yeniden okunur.
                EngelTanitimlari?.Temizle();
                if (!diskeYaz)
                {
                    continue;
                }

                try
                {
                    _paketDeposu.Yaz(paket);
                }
                catch (IOException hata)
                {
                    Debug.LogWarning("CatRoyal: indirilen paket diske yazılamadı: " + hata.Message);
                }
            }

            return tamam;
        }

        // ------------------------------------------------------------------ Pencere kuyruğu (S1-32)

        /// <summary>
        /// Bonus işaretini, engel tanıtımlarını ve pencere kuyruğunun ekran bağlantısını kurar. Kuyruktaki pencereler
        /// yalnız bölüm öncesinde açılır; tanıtım bölümüne girilince tanıtım kayıtları kuyruğa eklenir.
        /// </summary>
        private void PencereleriKur()
        {
            Bonus = new BonusIsareti(Veri.Parametreler);
            EngelTanitimlari = new EngelTanitimlari(Veri.Parametreler, PaketKaynagi.Bolum);
            PencereBaglayici = new KuyrukPenceresiBaglayici(
                Ekranlar,
                () => Oyuncu?.Pencereler,
                TanitimPenceresi.Uret,
                () => Denetleyici.Asama == BolumAsamasi.BolumOncesi && !Denetleyici.MiniOyunAcik && !AnaEkranMesgul)
            {
                Gec = kayit => !TanitimPenceresi.Gosterilir(kayit),
            };
            Denetleyici.AsamaDegisti += AsamaDegisti;
        }

        /// <summary>Giriş ekranı açıkken ya da ana ekranda ödül uçarken kuyruktaki pencereler bekler.</summary>
        private bool AnaEkranMesgul
        {
            get
            {
                var ana = GetComponent<CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu>();
                return ana != null && ana.PencereBeklesin;
            }
        }

        private void AsamaDegisti(BolumAsamasi asama)
        {
            if (asama != BolumAsamasi.BolumOncesi || PencereBaglayici == null)
            {
                return;
            }

            if (Oyuncu != null && Denetleyici.Hata == null)
            {
                EngelTanitimlari.Ekle(Oyuncu.Pencereler, Denetleyici.Tanim);
            }

            PencereBaglayici.Denetle();
        }

        private void OnDestroy()
        {
            PencereBaglayici?.Dispose();
        }

        // ------------------------------------------------------------------ Kayıt

        /// <summary>Kayıtlı oyuncuyu yükler; kayıt yoksa ya da okunamıyorsa yeni oyuncuyla başlar.</summary>
        private void OyuncuyuYukle()
        {
            _analitikBagi?.Dispose();
            Oyuncu = _depo.Yukle(Veri.Parametreler, Simdi, out string uyari);
            _analitikBagi = AnalitikBaglayici.Bagla(Oyuncu, _analitik);
            MetaIcerik.AlaniKur(Oyuncu);
            MetaIcerik.HatOdulleriniVer(Oyuncu);
            if (uyari != null)
            {
                Debug.LogWarning(uyari);
                Bildir(uyari);
            }
        }

        /// <summary>Oyuncu son yazılandan farklıysa diske yazar.</summary>
        public void Kaydet()
        {
            if (Oyuncu != null)
            {
                _depo.Kaydet(Oyuncu);
            }
        }

        /// <summary>
        /// Oyun açıkken hafta ya da sezon biterse bölüm aralarında hemen eşitler: yeni dönemin puanları eski hatta
        /// birikmez.
        /// </summary>
        private void DonemleriDenetle()
        {
            if (Oyuncu == null || Denetleyici == null || Denetleyici.Asama != BolumAsamasi.BolumOncesi || Denetleyici.MiniOyunAcik)
            {
                return;
            }

            var simdi = Simdi;
            if ((Oyuncu.HaftaDonemi.Kimlik != null && simdi >= Oyuncu.HaftaDonemi.Bitis)
                || (Oyuncu.SezonDonemi.Kimlik != null && simdi >= Oyuncu.SezonDonemi.Bitis))
            {
                SunucuylaEsitle();
            }
        }

        /// <summary>Değişen durum en geç iki saniye içinde diske yazılır; değişmediyse dosyaya dokunulmaz.</summary>
        private void LateUpdate()
        {
            PencereBaglayici?.Denetle();
            DonemleriDenetle();

            if (Time.unscaledTime - _sonKayitDenetimi >= KayitAraligi)
            {
                _sonKayitDenetimi = Time.unscaledTime;
                Kaydet();
            }
        }

        private void OnApplicationPause(bool duraklatildi)
        {
            if (duraklatildi)
            {
                if (Denetleyici != null)
                {
                    Denetleyici.KazanimiGuvenceyeAl();
                }

                Kaydet();
            }
            else
            {
                // Uygulama öne geldi: yeni bölümler yayımlanmış ya da beklenen paket inmiş olabilir (GDD 8.11.1).
                SunucuylaEsitle();
            }
        }

        /// <summary>
        /// Başlamış bir bölümden çıkmak kayıp sayılır (GDD 9.1.3); oyun kapatılırken de öyledir. Bilinen kusur H-03
        /// (aynen korundu): bölüm sürerken kapanış "çıkıldı" olarak işlenir ve kaydedilir.
        /// </summary>
        private void OnApplicationQuit()
        {
            if (Denetleyici != null)
            {
                Denetleyici.KapanirkenCikisiIsle();
            }

            Kaydet();
        }

        // ------------------------------------------------------------------ Bildirim

        /// <summary>Kısa süre görünen bir bildirim verir.</summary>
        public void Bildir(string mesaj)
        {
            _bildirim = mesaj;
            _bildirimBitis = Time.time + BildirimSuresi;
            Bildirildi?.Invoke(mesaj);
        }

        // ------------------------------------------------------------------ Oyuncu işlemleri

        /// <summary>Can dolum teklifinin fiyatı (GDD 9.1.6).</summary>
        public int CanDolumFiyati => Veri.Parametreler.TamSayi(MetaParametreAdlari.CanDolumTeklifiFiyati);

        /// <summary>Can dolum teklifini satın alır (GDD 9.1.6); para yetmezse bildirim verir.</summary>
        public bool CanlariDoldur()
        {
            if (Oyuncu.Cuzdan.Harca(CanDolumFiyati, "can_dolum_teklifi"))
            {
                Oyuncu.Can.TamDoldur(Simdi);
                return true;
            }

            Bildir(Metinler.Al("bildirim.yetersiz_para"));
            return false;
        }

        /// <summary>Takviye ya da araç satın alır (GDD 9.3.3); para yetmezse bildirim verir.</summary>
        public bool SatinAl(TakviyeTuru tur)
        {
            if (Oyuncu.Magaza.SatinAl(tur))
            {
                return true;
            }

            // GDD 9.2.5: yetersiz bakiyede harcama başarısız olur. Para mağazası bu sürümde yok.
            Bildir(Metinler.Al("bildirim.yetersiz_para"));
            return false;
        }

        // ------------------------------------------------------------------ Geliştirici kısayolları

        /// <summary>
        /// Geliştirici kısayolu: bütün kapıları açacak kadar ilerlemiş sayar. Oyunun parçası değildir. Oynanan bölüm
        /// değişmez: yerleşik kaynak bölüm sırasını ayrı tutar, paket kipinde o anki bölüm geliştirici seçimi olur.
        /// </summary>
        public void GelistiriciKapilariAc()
        {
            int simdiki = PaketKaynagi != null ? PaketKaynagi.SiradakiNumara : 1;
            Oyuncu.EnYuksekBolum = 500;
            PaketKaynagi?.GelistiriciSec(simdiki);
        }

        /// <summary>Geliştirici kısayolu: canları parasız doldurur (deneme için). Oyunun parçası değildir.</summary>
        public void GelistiriciCanDoldur() => Oyuncu.Can.TamDoldur(Simdi);

        /// <summary>Geliştirici kısayolu: kaydı siler ve yeni oyuncuyla sürdürür.</summary>
        public void GelistiriciKaydiSil()
        {
            _depo.Sil();
            OyuncuyuYukle();
            if (PaketKaynagi != null)
            {
                // Yeni oyuncu 1. bölümden başlar; geliştirici seçimi bırakılır.
                PaketKaynagi.GelistiriciSec(null);
                if (Denetleyici != null)
                {
                    Denetleyici.BolumuYenile();
                }
            }
        }
    }
}
