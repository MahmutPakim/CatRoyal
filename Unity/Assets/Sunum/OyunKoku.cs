using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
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
        private IDisposable _analitikBagi;
        private float _sonKayitDenetimi;
        private string _bildirim;
        private float _bildirimBitis;

        /// <summary>Parametreler, AK bayrakları ve bölüm dosyaları; yükleme başarısızsa null.</summary>
        public OyunVerisi Veri { get; private set; }

        /// <summary>Oyuncu. Kayıt silinince yeni bir nesneyle değişir; saklamayın, her seferinde buradan okuyun.</summary>
        public Oyuncu Oyuncu { get; private set; }

        public ZorlukEtiketTablosu Etiketler { get; private set; }

        /// <summary>Sıradaki bölümün kaynağı.</summary>
        public IBolumKaynagi BolumKaynagi { get; private set; }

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
            // Bileşenler veri yüklenmeden eklenir: yükleme hatasını da arayüz gösterir.
            Denetleyici = gameObject.AddComponent<BolumDenetleyici>();
            gameObject.AddComponent<EskiArayuz>().Bagla(this, Denetleyici);
            Ekranlar = EkranYoneticisi.Kur(transform);
        }

        private void Start()
        {
            // Hedef kare hızı (S1-02). Mobilde vSync sayısı yok sayılır; editörde ve masaüstünde hızı bu belirlesin.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            try
            {
                Veri = OyunVerisi.Yukle();
                if (Veri.BolumDosyalari.Count == 0)
                {
                    throw new InvalidOperationException(Metinler.Al("hata.bolum_yok"));
                }

                OyuncuyuYukle();
                Etiketler = Veri.EtiketTablosu();
                BolumKaynagi = new DosyaSirasiBolumKaynagi(Veri, Etiketler);
                Denetleyici.Kur(this);
            }
            catch (Exception hata)
            {
                Hata = hata.Message;
                Debug.LogException(hata);
            }
        }

        // ------------------------------------------------------------------ Kayıt

        /// <summary>Kayıtlı oyuncuyu yükler; kayıt yoksa ya da okunamıyorsa yeni oyuncuyla başlar.</summary>
        private void OyuncuyuYukle()
        {
            _analitikBagi?.Dispose();
            Oyuncu = _depo.Yukle(Veri.Parametreler, Simdi, out string uyari);
            _analitikBagi = AnalitikBaglayici.Bagla(Oyuncu, _analitik);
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

        /// <summary>Değişen durum en geç iki saniye içinde diske yazılır; değişmediyse dosyaya dokunulmaz.</summary>
        private void LateUpdate()
        {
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
                Kaydet();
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

        /// <summary>Geliştirici kısayolu: bütün kapıları açacak kadar ilerlemiş sayar. Oyunun parçası değildir.</summary>
        public void GelistiriciKapilariAc() => Oyuncu.EnYuksekBolum = 500;

        /// <summary>Geliştirici kısayolu: kaydı siler ve yeni oyuncuyla sürdürür.</summary>
        public void GelistiriciKaydiSil()
        {
            _depo.Sil();
            OyuncuyuYukle();
        }
    }
}
