using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Dinamik;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatRoyal.Sunum
{
    /// <summary>Bölüm akışının aşaması: bölüm öncesi, oyun, sonuç.</summary>
    public enum BolumAsamasi
    {
        BolumOncesi,
        Oyun,
        Sonuc,
    }

    /// <summary>
    /// Göstergenin tahtaya bıraktığı alan. Oyun ekranı uygular ve <see cref="BolumDenetleyici.Cerceve"/>'ye verir;
    /// denetleyici kamerayı buna göre ayarlar ve şeritlerin üstündeki dokunmaları tahtaya geçirmez.
    /// </summary>
    public interface ITahtaCercevesi
    {
        /// <summary>Ekranın üstünde göstergeye ayrılan şeridin yüksekliği, ekran pikseli.</summary>
        float UstSeritPiksel { get; }

        /// <summary>Ekranın altında göstergeye ayrılan şeridin yüksekliği, ekran pikseli.</summary>
        float AltSeritPiksel { get; }
    }

    /// <summary>
    /// Kurtarma bölümünde tahtanın üstünde oynayan sahne (GDD 10.2). Kurtarma ekranı uygular; denetleyici sahne meşgulken
    /// tehlikeyi bekletir, bölüm bitince sonuç ekranından önce sahnenin son gösterisini bekler.
    /// </summary>
    public interface ITehlikeSahnesi
    {
        /// <summary>Giriş oynuyor ya da hedef öğeleri uçuyor: tehlike bu sırada ilerlemez.</summary>
        bool ZamanDursun { get; }

        /// <summary>Biten bölümün gösterisini (ilk çağrıda başlatıp) oynatır; bittiyse true.</summary>
        bool SonuOynat(BolumDurumu durum);
    }

    /// <summary>
    /// Bir bölümün akışını yürütür (S1-12): bölüm öncesi → oyun → sonuç. Oturumu kurar, girdiyi hamleye çevirir,
    /// çekirdeğin olaylarını <see cref="TahtaGorunumu"/>'nda oynatır ve yayınlar. Oyun kuralı ve ekonomi kuralı
    /// içermez: kurallar çekirdekte (<see cref="BolumOturumu"/>), ekonomi meta katmandadır (<see cref="BolumAkisi"/>).
    ///
    /// Ekranlar durumu buradan okur ve oyuncunun isteklerini buradaki yöntemlere iletir; <see cref="Akis"/> ve
    /// <see cref="Oturum"/> yalnız okumak içindir. Tahtadaki bir olayı izlemek isteyen ekran
    /// <see cref="OlayOynatildi"/> yayınını dinler ve konumu <see cref="EkranKonumu"/> ile çevirir; tahta görünümüne
    /// doğrudan erişmez.
    /// </summary>
    public sealed class BolumDenetleyici : MonoBehaviour
    {
        /// <summary>Yalnızca fiziği denemek için; oyun içeriği değildir.</summary>
        private const string DenemeMasasi = @"{ ""kimlik"": 1,
            ""masa"": { ""genislik"": 6, ""yukseklik"": 9, ""kaybetmeCizgisi"": 7.2 },
            ""yaricaplar"": [0.32, 0.42, 0.54, 0.68, 0.84, 1.02],
            ""atisAgirliklari"": [5, 3, 1],
            ""siparisler"": [{ ""seviye"": 4, ""adet"": 2 }, { ""seviye"": 5, ""adet"": 1 }],
            ""nesneler"": [{ ""seviye"": 2, ""x"": 1.2, ""y"": 0.42, ""gizli"": true }, { ""seviye"": 3, ""x"": 4.6, ""y"": 0.54, ""gizli"": true }] }";

        private readonly HashSet<TakviyeTuru> _secilenTakviyeler = new HashSet<TakviyeTuru>();

        private OyunKoku _koku;
        private BolumAkisi _akis;
        private BolumOturumu _oturum;
        private BolumTanimi _tanim;
        private BolumSonucu _sonuc;
        private int? _yenidenOynanan;

        /// <summary>Yeniden oynanan bölüm ödülsüz bir macera tekrarı mı? Sırayı ve ilerlemeyi değiştirmez.</summary>
        private bool _odulsuz;
        private bool _macera;
        private TahtaGorunumu _gorunum;
        private KurtarmaMiniOyunu _kurtarmaMiniOyunu;
        private Camera _kamera;

        private BolumAsamasi _asama = BolumAsamasi.BolumOncesi;
        private string _hata;
        private TakviyeTuru? _seciliArac;
        private Konum? _basilanHucre;
        private Vector2 _basilanEkran;
        private float _sonHamleZamani;
        private float _ipucuBeklemesi;
        private bool _ikinciUyari;
        private bool _cikisOnayi;
        private bool _artanGosteriSuruyor;

        /// <summary>
        /// Tehlikenin bir karede işleyebileceği en uzun süre: uygulama arka plandan dönünce ya da kare takılınca geçen
        /// zaman kralın üstüne bir anda binmez.
        /// </summary>
        private const float EnUzunTehlikeAdimi = 0.1f;

        private readonly List<Olay> _tehlikeOlaylari = new List<Olay>();
        private bool _gecersizOynuyor;

        private DateTime Simdi => _koku.Simdi;

        // ------------------------------------------------------------------ Durum (ekranlar okur)

        /// <summary>Akışın aşaması.</summary>
        public BolumAsamasi Asama => _asama;

        /// <summary>Sıradaki (ya da oynanan) bölümün tanımı; henüz okunamadıysa null.</summary>
        public BolumTanimi Tanim => _tanim;

        /// <summary>Sıradaki (ya da oynanan) bölümün verisi; yoksa null.</summary>
        public CatRoyal.Cekirdek.Veri.BolumVerisi Bolum => _tanim?.Veri;

        /// <summary>Oynanan bölümün meta akışı (teklif, araçlar); bölüm öncesinde null. Yalnız okumak için.</summary>
        public BolumAkisi Akis => _akis;

        /// <summary>Oynanan bölümün oturumu (hamle, hedefler, durum); bölüm öncesinde null. Yalnız okumak için.</summary>
        public BolumOturumu Oturum => _oturum;

        /// <summary>Biten bölümün meta sonucu; sonuç aşamasından önce null.</summary>
        public BolumSonucu Sonuc => _sonuc;

        /// <summary>Bölüm okunurken ya da başlatılırken oluşan hatanın metni; yoksa null.</summary>
        public string Hata => _hata;

        /// <summary>Olaylar oynatılıyor mu? Oynatma sürerken girdi alınmaz.</summary>
        public bool Mesgul => _gorunum != null && _gorunum.Mesgul;

        /// <summary>Seçili oyun içi araç; bir hücreye dokununca uygulanır.</summary>
        public TakviyeTuru? SeciliArac => _seciliArac;

        /// <summary>Çıkış onayı penceresi açık mı?</summary>
        public bool CikisOnayiAcik => _cikisOnayi;

        /// <summary>Ek hamle teklifinden vazgeçerken gösterilen ikinci uyarı açık mı (GDD 9.12.5)?</summary>
        public bool IkinciUyariAcik => _ikinciUyari;

        /// <summary>Fırlat-birleştir mini oyunu açık mı? Açıkken kök, denetleyici ve arayüz durur.</summary>
        public bool MiniOyunAcik { get; private set; }

        /// <summary>Göstergenin tahtaya bıraktığı alan; oyun ekranı verir. Verilmezse tahta bütün ekranı kullanır.</summary>
        public ITahtaCercevesi Cerceve { get; set; }

        /// <summary>Kurtarma bölümünün sahnesi; olağan bölümde null.</summary>
        public ITehlikeSahnesi TehlikeSahnesi { get; set; }

        /// <summary>Tahtayı gösteren kamera.</summary>
        public Camera Kamera => _kamera;

        // ------------------------------------------------------------------ Yayın

        /// <summary>Aşama değişti (yeni aşamayla). Aynı aşamaya yeniden girilince de yayınlanır (ör. bölüm değişti).</summary>
        public event Action<BolumAsamasi> AsamaDegisti;

        /// <summary>
        /// Tahtada oynatılan çekirdek olayı. Olaydaki tahta konumları <see cref="EkranKonumu"/> ile ekrana çevrilir.
        ///
        /// Her olay animasyonunun başladığı anda, liste sırasıyla ve tam bir kez yayınlanır
        /// (<see cref="TahtaGorunumu.OlayBasladi"/>); oynatma atlanırsa başlamamış olaylar o anda sırayla gelir.
        /// </summary>
        public event Action<Olay> OlayOynatildi;

        /// <summary>
        /// Tahta ekranda mı? Tahta kapanırken (bölümden ya da oyundan çıkış) kalan olaylar bir anda bildirilir; o sırada
        /// hücrelerin ekran konumu yoktur ve hiçbir şey uçurulmaz.
        /// </summary>
        public bool TahtaAcik => _kamera != null && _gorunum != null && _gorunum.isActiveAndEnabled;

        /// <summary>Tahta hücresinin ekran konumu (piksel, sol alt köşe 0,0). Yalnız oyun aşamasında geçerlidir.</summary>
        public Vector2 EkranKonumu(Konum konum) => _kamera.WorldToScreenPoint(_gorunum.DunyaKonumu(konum));

        /// <summary>Tahta hücresinin dünya konumu. Yalnız oyun aşamasında geçerlidir.</summary>
        public Vector3 DunyaKonumu(Konum konum) => _gorunum.DunyaKonumu(konum);

        /// <summary>Tahta görünümü; yalnız test erişimi içindir, ekranlar kullanmaz.</summary>
        internal TahtaGorunumu Gorunum => _gorunum;

        // ------------------------------------------------------------------ Kurulum

        /// <summary>Kök, veriyi ve oyuncuyu yükledikten sonra çağırır: kamerayı ve tahtayı kurar, ilk bölümü okur.</summary>
        internal void Kur(OyunKoku koku)
        {
            _koku = koku;
            _ipucuBeklemesi = (float)koku.Veri.Parametreler.Sayi("sunum_ipucu_bekleme_suresi");

            _kamera = Camera.main;
            if (_kamera == null)
            {
                _kamera = new GameObject("Kamera").AddComponent<Camera>();
                _kamera.tag = "MainCamera";
            }

            _kamera.orthographic = true;
            _kamera.backgroundColor = new Color(0.09f, 0.10f, 0.14f);
            _kamera.clearFlags = CameraClearFlags.SolidColor;
            _kamera.transform.position = new Vector3(0f, 0f, -10f);

            _gorunum = new GameObject("Tahta").AddComponent<TahtaGorunumu>();

            // Olaylar animasyonla aynı anda yayınlanır: görünüm her olayın başladığı anı bildirir (S1-27).
            _gorunum.OlayBasladi += OlayiYayinla;

            // Mini oyunla oynanan kurtarma bölümü (S1-31).
            _kurtarmaMiniOyunu = new KurtarmaMiniOyunu(koku);
            BolumOncesineGec();
        }

        /// <summary>
        /// Oyun kapanırken kök çağırır: başlamış bir bölümden çıkmak kayıp sayılır (GDD 9.1.3). Bilinen kusur H-03
        /// (aynen korundu): bölüm sürerken kapanış "çıkıldı" olarak işlenir; kaydı kök yazar.
        /// </summary>
        internal void KapanirkenCikisiIsle()
        {
            _kurtarmaMiniOyunu?.KapanirkenCikisiIsle();
            KazanimiGuvenceyeAl();
            if (_asama == BolumAsamasi.Oyun && _akis != null && _sonuc == null)
            {
                _akis.SonucuIsle(Simdi, cikildi: true);
            }
        }

        /// <summary>
        /// Bölüm kazanıldı ama gösterisi sürüyorsa sonucu hemen işler; sonuç ekranı gösteriden sonra yine gelir.
        /// Uygulama arka plana geçerken kök çağırır: işletim sistemi oyunu orada kapatsa da ödül ve ilerleme kaydedilir.
        /// </summary>
        internal void KazanimiGuvenceyeAl()
        {
            _kurtarmaMiniOyunu?.KazanimiGuvenceyeAl();
            if (_asama == BolumAsamasi.Oyun && _akis != null && _sonuc == null && _oturum?.Durum == BolumDurumu.Kazanildi)
            {
                _sonuc = _akis.SonucuIsle(Simdi);
            }
        }

        // ------------------------------------------------------------------ Aşama geçişleri

        private void AsamayaGec(BolumAsamasi asama)
        {
            _asama = asama;
            AsamaDegisti?.Invoke(asama);
        }

        /// <summary>Kaynağın sıradaki bölümünü okur ve bölüm öncesi aşamasına geçer.</summary>
        private void BolumOncesineGec()
        {
            StopAllCoroutines();
            _akis = null;
            _oturum = null;
            _sonuc = null;
            _seciliArac = null;
            _basilanHucre = null;
            _artanGosteriSuruyor = false;
            _ikinciUyari = false;
            _cikisOnayi = false;
            _tehlikeOlaylari.Clear();
            _gecersizOynuyor = false;
            _gorunum.gameObject.SetActive(false);

            try
            {
                _hata = null;
                _tanim = _yenidenOynanan.HasValue
                    ? _koku.BolumKaynagi.Tanimla(_yenidenOynanan.Value)
                    : _koku.BolumKaynagi.SiradakiBolum();
            }
            catch (Exception hata)
            {
                _hata = hata.Message;
                Debug.LogException(hata);
            }

            AsamayaGec(BolumAsamasi.BolumOncesi);
        }

        /// <summary>Sıradaki bölümü kaynaktan yeniden okur ve bölüm öncesine döner (kaynak kendiliğinden değiştiğinde).</summary>
        public void BolumuYenile()
        {
            _yenidenOynanan = null;
            _odulsuz = false;
            _macera = false;
            BolumOncesineGec();
        }

        /// <summary>Sonuç ekranından: kazanılan bölümden sonraki bölüme geçer.</summary>
        public void SonrakiBolumeGec()
        {
            _yenidenOynanan = null;
            if (!_odulsuz)
            {
                _koku.BolumKaynagi.Ilerle();
            }

            _odulsuz = false;
            _macera = false;
            BolumOncesineGec();
        }

        /// <summary>Oynanan bölüm kazanılmış bir bölümün ödülsüz tekrarı mı?</summary>
        public bool Odulsuz => _odulsuz;

        /// <summary>Tekrar ana ekrandaki macera kartından mı başlatıldı (dönüş Oyunlar sekmesinedir)?</summary>
        public bool MaceraTekrari => _odulsuz && _macera;

        /// <summary>
        /// Ana ekrandan: kazanılmış bir kurtarma bölümünü ödülsüz yeniden oynatır. Bölüm sırası olduğu yerde kalır;
        /// ana ekrana dönünce sıradaki bölüm sürer.
        /// </summary>
        public void KurtarmayiTekrarla(int numara)
        {
            if (_asama != BolumAsamasi.BolumOncesi)
            {
                return;
            }

            _yenidenOynanan = numara;
            _odulsuz = true;
            _macera = true;
            BolumOncesineGec();
        }

        /// <summary>Sonuç ekranından: kazanılmamış bölümün bölüm öncesine döner (yeniden dene, baştan başlat).</summary>
        public void BolumuYinele() => BolumOncesineGec();

        /// <summary>
        /// Sonuç ekranından: az önce kazanılan bölümü yeniden oynatır. Sıra kazanınca ilerlediği için bölüm numarasıyla
        /// istenir; "sonraki" ya da ana ekrana dönüş sırayı kaldığı yerden sürdürür.
        /// </summary>
        public void KazanilaniYenidenOyna()
        {
            int? numara = _tanim?.Numara;
            if (!_odulsuz)
            {
                // Kazanç işlendi: sıra ilerler, tekrar ödülsüzdür (para ve yıldız biriktirilemez).
                _koku.BolumKaynagi.Ilerle();
            }

            _yenidenOynanan = numara;
            _odulsuz = true;
            BolumOncesineGec();
        }

        /// <summary>Bölüm öncesinden ana ekrana dönüldü: yeniden oynamaktan vazgeçildiyse sıradaki bölüme geçilir.</summary>
        public void YenidenOynamayiBirak()
        {
            if (_yenidenOynanan.HasValue && _asama == BolumAsamasi.BolumOncesi)
            {
                SonrakiBolumeGec();
            }
        }

        /// <summary>Geliştirici kısayolu: bölüm sırasını kaydırır (önceki −1, sonraki +1). Oyunun parçası değildir.</summary>
        public void GelistiriciBolumAtla(int fark)
        {
            _yenidenOynanan = null;
            _odulsuz = false;
            _macera = false;
            _koku.BolumKaynagi.GelistiriciAtla(fark);
            BolumOncesineGec();
        }

        // ------------------------------------------------------------------ Bölüm öncesi

        /// <summary>Başlangıç takviyesi bu bölüm için seçili mi (GDD 9.3.2)?</summary>
        public bool TakviyeSecili(TakviyeTuru tur) => _secilenTakviyeler.Contains(tur);

        /// <summary>Başlangıç takviyesinin seçimini açar ya da kapatır.</summary>
        public void TakviyeSeciminiDegistir(TakviyeTuru tur)
        {
            if (!_secilenTakviyeler.Remove(tur))
            {
                _secilenTakviyeler.Add(tur);
            }
        }

        /// <summary>
        /// Bölümü başlatır: can denetimi, çarpan işareti ve seçilen takviyeler meta katmandadır (GDD 9.1.2, 9.3.2).
        /// </summary>
        /// <returns>Bölüm başladıysa true; can yoksa ya da bölüm başlatılamadıysa false.</returns>
        public bool BolumuBaslat()
        {
            if (KurtarmaMiniOyunu.Oynanir(_tanim))
            {
                return MiniOyunluKurtarmayiBaslat();
            }

            if (_tanim == null || !_tanim.Oynanabilir)
            {
                return false;
            }

            var olaylar = new List<Olay>();
            var akis = new BolumAkisi(_koku.Oyuncu, _koku.Etiketler, _tanim.Numara) { Odulsuz = _odulsuz };
            BolumOturumu oturum;
            try
            {
                _koku.BolumKaynagi.AkisiHazirla(akis);
                oturum = akis.Baslat(
                    _tanim.Veri, _koku.Veri.Bayraklar, (ulong)DateTime.Now.Ticks, Simdi, _secilenTakviyeler.ToList(), olaylar);
            }
            catch (Exception hata)
            {
                _hata = hata.Message;
                Debug.LogException(hata);
                return false;
            }

            if (oturum == null)
            {
                _koku.Bildir(Metinler.Al("bildirim.can_yok"));
                return false;
            }

            _akis = akis;
            _oturum = oturum;
            _asama = BolumAsamasi.Oyun;
            _secilenTakviyeler.Clear();
            _gorunum.gameObject.SetActive(true);
            _gorunum.Kur(_oturum.Baglam.Tahta, _koku.Veri.Parametreler);
            _gorunum.GuncelTahta = () => _oturum.Baglam.Tahta;
            _gorunum.GirisOynat();
            KamerayiAyarla();
            _sonHamleZamani = Time.time;
            AsamaDegisti?.Invoke(BolumAsamasi.Oyun);
            return true;
        }

        /// <summary>Bölümün meta sonucunu işler ve sonuç aşamasına geçer (GDD 9.2.2, 9.1.3).</summary>
        private void SonucaGec(bool cikildi = false)
        {
            _sonuc ??= _akis.SonucuIsle(Simdi, cikildi);
            _koku.Kaydet();
            _gorunum.gameObject.SetActive(false);
            _seciliArac = null;
            _ikinciUyari = false;
            _cikisOnayi = false;
            AsamayaGec(BolumAsamasi.Sonuc);
        }

        private void KamerayiAyarla()
        {
            var tahta = _oturum.Baglam.Tahta;

            // Tahta, üst ve alt gösterge şeritlerinin arasına sığar.
            float yukseklik = Mathf.Max(1f, Screen.height);
            float seritPayi = Mathf.Clamp01((UstSerit + AltSerit) / yukseklik);
            float dikey = ((tahta.SatirSayisi * 0.5f) + 0.4f) / Mathf.Max(1f - seritPayi, 0.2f);
            float yatay = ((tahta.SutunSayisi * 0.5f) + 0.3f) / Mathf.Max(_kamera.aspect, 0.01f);
            float boyut = Mathf.Max(dikey, yatay);
            _kamera.orthographicSize = boyut;

            // Şeritler eşit değilse tahta (dünyada 0,0'da) iki şeridin arasındaki boşluğun ortasına gelsin: kamera,
            // şerit farkının yarısı kadar kaydırılır (piksel → dünya: 2 · boyut / ekran yüksekliği).
            float kayma = Mathf.Clamp((UstSerit - AltSerit) * 0.5f, -yukseklik * 0.5f, yukseklik * 0.5f);
            var konum = _kamera.transform.position;
            konum.y = kayma * (2f * boyut / yukseklik);
            _kamera.transform.position = konum;
        }

        private float UstSerit => Cerceve != null ? Cerceve.UstSeritPiksel : 0f;

        private float AltSerit => Cerceve != null ? Cerceve.AltSeritPiksel : 0f;

        private bool GostergeUstunde(Vector2 ekran) => ekran.y > Screen.height - UstSerit || ekran.y < AltSerit;

        /// <summary>
        /// Yeni arayüz (S1-14) dokunmayı tutuyor mu: pencere açık ya da işaretçi bir arayüz öğesinin üstünde. Arayüz
        /// yöneticisi henüz kurulmadıysa bir şey tutmaz; göstergenin şeritleri ayrıca <see cref="GostergeUstunde"/> ile ayrılır.
        /// </summary>
        private bool ArayuzTutuyor(Vector2 ekran)
        {
            var ekranlar = _koku != null ? _koku.Ekranlar : null;
            return ekranlar != null && (ekranlar.PencereAcik || ekranlar.IsaretciArayuzUstunde(ekran));
        }

        /// <summary>Bu ekran konumundaki bir dokunma tahtaya geçer mi? Gösterge şeridi, pencere ve arayüz öğesi geçirmez.</summary>
        internal bool DokunmaTahtayaGecer(Vector2 ekran) => !GostergeUstunde(ekran) && !ArayuzTutuyor(ekran);

        // ------------------------------------------------------------------ Girdi

        private void Update()
        {
            if (_asama != BolumAsamasi.Oyun || _oturum == null)
            {
                return;
            }

            KamerayiAyarla();

            if (_gorunum.Mesgul)
            {
                _sonHamleZamani = Time.time;

                // Geçersiz hamlenin geri dönüşü bir hamle değildir: tehlikeyi bekletmez (GDD 10.2.10).
                if (_gecersizOynuyor)
                {
                    TehlikeyiIslet();
                }

                // GDD 9.12: artan hamle gösterisinin tahtadaki kısmı dokunarak atlanır (olaylar yine bildirilir).
                if (_artanGosteriSuruyor && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
                {
                    _gorunum.Atla();
                }

                return;
            }

            _artanGosteriSuruyor = false;
            _gecersizOynuyor = false;
            if (_tehlikeOlaylari.Count > 0)
            {
                // Tehlike krala ulaştı; olayları tahtanın süren oynatması bitince yayınlanır.
                var ulasti = new List<Olay>(_tehlikeOlaylari);
                _tehlikeOlaylari.Clear();
                OlaylariOynat(ulasti);
                return;
            }

            // GDD 7.6.2, 7.6.3: kazanılan bölümde kalan hamleler çizgi taşına dönüşüp patlar; sonra sonuç ekranı gelir.
            if (_oturum.Durum == BolumDurumu.Kazanildi && !_oturum.ArtanHamlelerBildirildi)
            {
                var gosteri = new List<Olay>();
                _oturum.ArtanHamleGosterisi(gosteri);
                _artanGosteriSuruyor = gosteri.Count > 0;
                OlaylariOynat(gosteri);
                return;
            }

            // Bölüm bittiyse (kazanma, kayıp, baştan başlatma) olaylar oynatıldıktan sonra sonuç ekranına geçilir.
            if (_oturum.Durum == BolumDurumu.Kazanildi
                || _oturum.Durum == BolumDurumu.Kaybedildi
                || _oturum.Durum == BolumDurumu.BastanBaslatilmali)
            {
                if (_oturum.Tehlike != null && TehlikeSahnesi != null && !TehlikeSahnesi.SonuOynat(_oturum.Durum))
                {
                    return;
                }

                SonucaGec();
                return;
            }

            if (_oturum.Durum != BolumDurumu.Oynaniyor || _cikisOnayi)
            {
                return;
            }

            IpucunuDenetle();
            GirdiyiIsle();

            // Aynı karede önce oyuncunun hamlesi, sonra zaman işler: son anda yapılan hamle geçerlidir (GDD 10.2.12).
            if (!_gorunum.Mesgul)
            {
                TehlikeyiIslet();
            }
        }

        /// <summary>
        /// Kurtarma bölümünde tehlikeyi ilerletir (GDD 10.2.10): yalnız oyuncu hamle yapabilirken. Pencere açıkken,
        /// sahnenin girişi oynarken ve hedef öğeleri uçarken bekler.
        /// </summary>
        private void TehlikeyiIslet()
        {
            if (_oturum.Tehlike == null
                || _oturum.Durum != BolumDurumu.Oynaniyor
                || _cikisOnayi
                || (!Application.isFocused && !Application.isEditor)
                || (_koku.Ekranlar != null && _koku.Ekranlar.PencereAcik)
                || (TehlikeSahnesi != null && TehlikeSahnesi.ZamanDursun))
            {
                return;
            }

            _oturum.ZamanGecir(Mathf.Min(Time.deltaTime, EnUzunTehlikeAdimi), _tehlikeOlaylari);
        }

        private void GirdiyiIsle()
        {
            var isaretci = Pointer.current;
            if (isaretci == null)
            {
                return;
            }

            Vector2 ekran = isaretci.position.ReadValue();
            if (isaretci.press.wasPressedThisFrame)
            {
                // Göstergenin ya da arayüzün üstündeki, ve pencere açıkken yapılan dokunmalar tahtaya geçmez.
                _basilanHucre = DokunmaTahtayaGecer(ekran) ? _gorunum.HucreBul(DunyaNoktasi(ekran)) : null;
                _basilanEkran = ekran;
            }
            else if (isaretci.press.wasReleasedThisFrame && _basilanHucre.HasValue)
            {
                var hucre = _basilanHucre.Value;
                _basilanHucre = null;

                // Basılıyken bir pencere açıldıysa bırakma hamle sayılmaz.
                if (_koku.Ekranlar != null && _koku.Ekranlar.PencereAcik)
                {
                    return;
                }

                HamleyiIslet(hucre, DunyaNoktasi(ekran) - DunyaNoktasi(_basilanEkran));
            }
        }

        private Vector3 DunyaNoktasi(Vector2 ekran)
        {
            var nokta = _kamera.ScreenToWorldPoint(new Vector3(ekran.x, ekran.y, -_kamera.transform.position.z));
            nokta.z = 0f;
            return nokta;
        }

        /// <summary>
        /// Geliştirici aracı: tahtadaki olası hamlelerden <paramref name="sira"/>. olanı (döngüsel) oyuncu kaydırmış
        /// gibi oynar. Ekran sürücüsü animasyonları denemek için kullanır; oynatma sürerken bir şey yapmaz.
        /// </summary>
        internal bool GelistiriciOzelDene(string turAdi)
        {
            // Geliştirici aracı: tahtanın ortasına istenen özel taşı koyar ve sağdaki taşla kaydırarak etkinleştirir.
            if (_oturum == null || _gorunum == null || _gorunum.Mesgul || !Enum.TryParse(turAdi, out TasTuru tur))
            {
                return false;
            }

            var tahta = _oturum.Baglam.Tahta;
            var konum = new Konum((tahta.SatirSayisi / 2) + 1, (tahta.SutunSayisi / 2) + 1);
            var tas = tahta.OzelTasUret(tur, tur == TasTuru.Cizgi ? Yon.Yatay : (Yon?)null);
            tas.OturmaAdimi = tahta[konum].Tas!.OturmaAdimi;
            tahta[konum].Tas = tas;
            _gorunum.Esitle();
            HamleyiIslet(konum, Vector3.right);
            return true;
        }

        internal bool GelistiriciHamleOyna(int sira)
        {
            if (_oturum == null || _gorunum == null || _gorunum.Mesgul)
            {
                return false;
            }

            var hamleler = OlasiHamleBulucu.Bul(_oturum.Baglam.Tahta);
            if (hamleler.Count == 0)
            {
                return false;
            }

            // Eksi sıra: hedefe en çok yarayan hamle.
            var hamle = sira < 0 ? HedefIpucusu.Bul(_oturum).Value : hamleler[sira % hamleler.Count];
            var yon = new Vector3(hamle.Gidilen.Sutun - hamle.Cikilan.Sutun, hamle.Cikilan.Satir - hamle.Gidilen.Satir, 0f);
            HamleyiIslet(hamle.Cikilan, yon);
            return true;
        }

        /// <summary>Sürükleme bir kaydırmadır (GDD 2.3.1); yerinde bırakma bir dokunmadır (2.3.5).</summary>
        internal void HamleyiIslet(Konum hucre, Vector3 surukleme)
        {
            var olaylar = new List<Olay>();

            if (_seciliArac.HasValue)
            {
                // GDD 3.9.4, 9.3.4: araç seçilen hücreye uygulanır ve adedi bir azalır; seçilemeyen hücrede harcanmaz.
                if (_akis.AracKullan(_seciliArac.Value, hucre, Simdi, olaylar))
                {
                    _seciliArac = null;
                }
            }
            else if (surukleme.magnitude < 0.35f)
            {
                _oturum.Dokun(hucre, olaylar);
            }
            else
            {
                Konum gidilen = Mathf.Abs(surukleme.x) > Mathf.Abs(surukleme.y)
                    ? (surukleme.x > 0 ? hucre.Sag : hucre.Sol)
                    : (surukleme.y > 0 ? hucre.Yukari : hucre.Asagi);
                _oturum.Kaydir(hucre, gidilen, olaylar);
            }

            OlaylariOynat(olaylar);
        }

        // ------------------------------------------------------------------ Olay oynatma ve yayını

        private void OlaylariOynat(List<Olay> olaylar)
        {
            _sonHamleZamani = Time.time;
            if (olaylar.Count > 0)
            {
                _gecersizOynuyor = olaylar.TrueForAll(o => o is GecersizHamle || o is ImkansizHamle);
                StartCoroutine(_gorunum.Oynat(olaylar));
            }
        }

        /// <summary>Oynatılan olayı dinleyenlere bildirir.</summary>
        private void OlayiYayinla(Olay olay) => OlayOynatildi?.Invoke(olay);

        /// <summary>GDD 5.8.2: oyuncu bir süre hamle yapmazsa olası bir hamle ipucu olarak gösterilir.</summary>
        private void IpucunuDenetle()
        {
            if (Time.time - _sonHamleZamani < _ipucuBeklemesi)
            {
                return;
            }

            _sonHamleZamani = Time.time;

            // Kurtarma bölümünde zaman işler: ipucu hedefe değen bir hamleyi gösterir.
            var hamle = _oturum.Tehlike != null
                ? HedefIpucusu.Bul(_oturum)
                : OlasiHamleBulucu.Bul(_oturum.Baglam.Tahta, yalnizIlki: true).Cast<OlasiHamle?>().FirstOrDefault();
            if (hamle.HasValue)
            {
                _gorunum.IpucuGoster(hamle.Value.Cikilan, hamle.Value.Gidilen);
            }
        }

        // ------------------------------------------------------------------ Oyun içi araçlar (GDD 3.9.4, 9.3.4)

        /// <summary>Hücreye uygulanacak aracı seçer; null seçimi kaldırır.</summary>
        public void AracSec(TakviyeTuru? tur) => _seciliArac = tur;

        /// <summary>Hücre istemeyen aracı (karıştırma) hemen kullanır. Oynatma sürerken kullanılmaz.</summary>
        public void AraciHemenKullan(TakviyeTuru tur)
        {
            if (_gorunum.Mesgul)
            {
                return;
            }

            var olaylar = new List<Olay>();
            _akis.AracKullan(tur, null, Simdi, olaylar);
            OlaylariOynat(olaylar);
        }

        /// <summary>Oyun sırasında araç satın alır (GDD 9.3.5). Oynatma sürerken alınmaz.</summary>
        public bool AracSatinAl(TakviyeTuru tur) => !_gorunum.Mesgul && _koku.SatinAl(tur);

        // ------------------------------------------------------------------ Çıkış (GDD 9.1.3)

        /// <summary>Çıkış onayını açar.</summary>
        public void CikisIste() => _cikisOnayi = true;

        /// <summary>Çıkış onayını kapatır; bölüm sürer.</summary>
        public void CikistanVazgec() => _cikisOnayi = false;

        /// <summary>Bölümden çıkar: bölüm kaybedilmiş sayılır ve sonuç aşamasına geçilir.</summary>
        public void CikisiOnayla() => SonucaGec(cikildi: true);

        // ------------------------------------------------------------------ Ek hamle teklifi (GDD 7.4.2, 9.12)

        /// <summary>Ek hamle teklifini satın alır; para yetmezse bildirim verir.</summary>
        public bool EkHamleSatinAl()
        {
            var olaylar = new List<Olay>();
            if (_akis.EkHamleSatinAl(olaylar))
            {
                OlaylariOynat(olaylar);
                return true;
            }

            _koku.Bildir(Metinler.Al("bildirim.yetersiz_para"));
            return false;
        }

        /// <summary>
        /// Tekliften vazgeçilmek istendi. GDD 9.12.5: belirli bir bölüme kadar kaybetmeden önce ikinci bir uyarı
        /// gösterilir; gösterilmeyecekse teklif hemen reddedilir.
        /// </summary>
        public void TekliftenVazgec()
        {
            if (_akis.Teklif.IkinciUyariGosterilir(_tanim.Numara))
            {
                _ikinciUyari = true;
            }
            else
            {
                TeklifiReddet();
            }
        }

        /// <summary>İkinci uyarıdan teklife geri döner.</summary>
        public void IkinciUyaridanDon() => _ikinciUyari = false;

        /// <summary>Teklifi reddeder (ikinci uyarıdaki onay).</summary>
        public void TeklifiReddet()
        {
            _ikinciUyari = false;
            var olaylar = new List<Olay>();
            _oturum.EkHamleTeklifiniReddet(olaylar);

            // AK-02 B: ret, yedek hamle hakkını son şans olarak kullandırabilir; o zaman bölüm sürer.
            if (_oturum.Durum == BolumDurumu.Kaybedildi)
            {
                SonucaGec();
            }
        }

        // ------------------------------------------------------------------ Mini oyun

        /// <summary>
        /// Geliştirici kısayolu: fırlat-birleştir mini oyununu (GDD 10.8) bir deneme masasıyla açar. Deneme masası oyun
        /// içeriği değildir ve sonucu oyuncuya işlenmez; gerçek mini oyun bölümleri kurtarma bölümlerine bölüm
        /// paketiyle bağlanır (10.2.7).
        /// </summary>
        public void GelistiriciMiniOyunuDene()
        {
            try
            {
                var veri = FirlatBirlestirVerisi.Oku(DenemeMasasi);
                MiniOyunDurdur(true);
                _gorunum.gameObject.SetActive(false);
                FirlatBirlestirSahnesi.Ac(veri, _koku.Veri.Parametreler, (ulong)DateTime.UtcNow.Ticks, durum =>
                {
                    _gorunum.gameObject.SetActive(true);
                    MiniOyunDurdur(false);
                    _koku.Bildir(Metinler.Al("bildirim.mini_oyun_denemesi", MetinAdlari.MiniOyunSonucu(durum)));
                });
            }
            catch (Exception hata)
            {
                MiniOyunDurdur(false);
                _gorunum.gameObject.SetActive(true);
                _koku.Bildir(hata.Message);
                Debug.LogException(hata);
            }
        }

        /// <summary>
        /// Ana ekrandan: fırlat-birleştir masasını açar (GDD 10.8). Can harcamaz, ödül vermez. Masa kapanınca
        /// <paramref name="bitti"/> sonuç ve atış sayısıyla çağrılır.
        /// </summary>
        /// <returns>Masa açıldıysa true.</returns>
        public bool MiniOyunuOyna(Action<MiniOyunDurumu, int> bitti)
        {
            if (_asama != BolumAsamasi.BolumOncesi || MiniOyunAcik)
            {
                return false;
            }

            try
            {
                var veri = FirlatBirlestirVerisi.Oku(DenemeMasasi);
                MiniOyunDurdur(true);
                FirlatBirlestirOyunu oyun = null;
                oyun = FirlatBirlestirSahnesi.Ac(veri, _koku.Veri.Parametreler, (ulong)DateTime.UtcNow.Ticks, durum =>
                {
                    // Sahne kapanırken oyunu bırakır; sayı baştan tutulan başvurudan okunur.
                    int atis = oyun != null ? oyun.AtisSayisi : 0;
                    MiniOyunDurdur(false);
                    bitti?.Invoke(durum, atis);
                }).Oyun;
                return true;
            }
            catch (Exception hata)
            {
                MiniOyunDurdur(false);
                _koku.Bildir(hata.Message);
                Debug.LogException(hata);
                return false;
            }
        }

        /// <summary>
        /// Mini oyunla oynanan kurtarma bölümünü başlatır (S1-31; GDD 10.2.7): masa kapanınca sonuç çekirdekte işlenir,
        /// kayıt yazılır ve sonuç aşamasına geçilir. Kayıpta can düşmez (10.2.8). Eşleştirme oturumu yoktur.
        /// </summary>
        private bool MiniOyunluKurtarmayiBaslat()
        {
            MiniOyunDurdur(true);
            _gorunum.gameObject.SetActive(false);
            bool basladi = _kurtarmaMiniOyunu.Baslat(_tanim, (akis, sonuc) =>
            {
                MiniOyunDurdur(false);
                _akis = akis;
                _oturum = null;
                _sonuc = sonuc;
                _seciliArac = null;
                _ikinciUyari = false;
                _cikisOnayi = false;
                AsamayaGec(BolumAsamasi.Sonuc);
            }, _odulsuz);

            if (!basladi)
            {
                MiniOyunDurdur(false);
            }

            _secilenTakviyeler.Clear();
            return basladi;
        }

        /// <summary>Mini oyun açıkken kök (düzenli kayıt), denetleyici (girdi) ve arayüz durur.</summary>
        private void MiniOyunDurdur(bool durdur)
        {
            MiniOyunAcik = durdur;
            _koku.enabled = !durdur;
            enabled = !durdur;
        }
    }
}
