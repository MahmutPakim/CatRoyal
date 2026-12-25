using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Giriş ekranı ve beş sekmeli ana ekran (mağaza, saray, taht odası, mini oyunlar, ödüller). Bölüm akışının ekranlarının üstünde ayrı bir kaplama olarak durur:
    /// <see cref="EkranYoneticisi"/>'nin geçerli ekranını değiştirmez, yalnız onu örter. Akış (bölüm öncesi, oyun,
    /// sonuç) altta olduğu gibi çalışır; "Oyna" kaplamayı kaldırır ve altındaki bölüm öncesi ekranı görünür.
    ///
    /// Açılışta giriş ekranı gelir; dokununca ana ekran. Bölüm öncesi ekranındaki ana ekran düğmesi
    /// <see cref="AnaEkraniGoster"/> ile geri getirir. Görseller <c>ui/*</c> anahtarlarından gelir; dosyası olmayan
    /// görselin yerine düz renk ya da yazı çizilir.
    /// </summary>
    public sealed class AnaEkranArayuzu : MonoBehaviour
    {
        /// <summary>Kaplama kurulsun mu? Testler akışı doğrudan sınadığı için kapatır.</summary>
        public static bool Etkin { get; set; } = true;

        public enum Gorunum
        {
            Kapali,
            Giris,
            Ana,
        }

        private const string MuzikAnahtari = "ayar.muzik";
        private const string SesAnahtari = "ayar.ses";
        private const string TitresimAnahtari = "ayar.titresim";
        private const float KaymaSuresi = 0.32f;

        /// <summary>Günlük ödül penceresi, ana ekran bu kadar süre boş durunca kendiliğinden açılır.</summary>
        private const float GunlukGecikmesi = 1.1f;

        private readonly AnaSayfa[] _sayfalar = new AnaSayfa[5];
        private OyunKoku _koku;
        private UiTema _tema;
        private RectTransform _kok;
        private RectTransform _giris;
        private RectTransform _ana;
        private Image _karartma;
        private AltSekmeler _sekmeler;
        private KralKarakteri _girisKrali;
        private GecisPerdesi _perde;
        private RectTransform _girisLogosu;
        private TMP_Text _dokunYazisi;
        private CanSayaci _can;
        private CanliSayac _para;
        private CanliSayac _yildiz;
        private AnaSekme _sekme = AnaSekme.Ana;
        private AnaSekme _oncekiSekme = AnaSekme.Ana;
        private float _kayma = 1f;
        private float _yenilemeZamani;
        private float _bosDurma;
        private long _gunlukAcilanGun = -1;

        public Gorunum Durum { get; private set; } = Gorunum.Kapali;

        public static bool Muzik
        {
            get => PlayerPrefs.GetInt(MuzikAnahtari, 1) == 1;
            set => Kaydet(MuzikAnahtari, value);
        }

        public static bool Ses
        {
            get => PlayerPrefs.GetInt(SesAnahtari, 1) == 1;
            set => Kaydet(SesAnahtari, value);
        }

        public static bool Titresim
        {
            get => PlayerPrefs.GetInt(TitresimAnahtari, 1) == 1;
            set => Kaydet(TitresimAnahtari, value);
        }

        /// <summary>Kaplamayı köke bağlar ve giriş ekranını açar. İkinci çağrı aynı örneği verir.</summary>
        public static AnaEkranArayuzu Baglan(OyunKoku koku)
        {
            if (koku == null)
            {
                throw new ArgumentNullException(nameof(koku));
            }

            var mevcut = koku.GetComponent<AnaEkranArayuzu>();
            if (mevcut != null)
            {
                return mevcut;
            }

            var arayuz = koku.gameObject.AddComponent<AnaEkranArayuzu>();
            arayuz.Kur(koku);
            arayuz.Goster(Gorunum.Giris);
            return arayuz;
        }

        /// <summary>Veri ve oyuncu yüklendi mi? Yüklenene dek (ve yükleme hatasında) giriş ekranında kalınır.</summary>
        private bool Hazir => _koku != null && _koku.Hata == null && _koku.Oyuncu != null && _koku.PaketKaynagi != null;

        /// <summary>Seçili sekme.</summary>
        public AnaSekme Sekme => _sekme;

        /// <summary>Uçan para, yıldız ve pırıltılar.</summary>
        internal UcanOduller Ucanlar { get; private set; }

        /// <summary>Harcanan yıldızlar odaya uçuyor mu?</summary>
        internal bool UcusVar { get; private set; }

        /// <summary>Kuyruktaki pencereler beklesin mi: giriş ekranı ya da orta sekme dışı açık, ya da ödül uçuyor.</summary>
        internal bool PencereBeklesin => Durum == Gorunum.Giris || (Durum == Gorunum.Ana && _sekme != AnaSekme.Ana) || UcusVar || _para.Tut || _yildiz.Tut;

        /// <summary>
        /// Kazançlı dönüşten hemen önce çağrılır: sayaçlar eski değerlerinde kalır, kuyruktaki pencereler kazanç
        /// uçuşu bitene dek bekler.
        /// </summary>
        public void DonusuHazirla() => _para.Tut = _yildiz.Tut = true;

        /// <summary>Ana ekranı orta sekmesiyle gösterir.</summary>
        public void AnaEkraniGoster() => SekmeyiGoster(AnaSekme.Ana);

        /// <summary>Ana ekranı verilen sekmeyle gösterir.</summary>
        public void SekmeyiGoster(AnaSekme sekme)
        {
            SekmeyiKur(sekme);
            Goster(Gorunum.Ana);
        }

        /// <summary>Kaplamayı kaldırır; altındaki akış ekranı görünür.</summary>
        public void Gizle() => Goster(Gorunum.Kapali);

        public void Goster(Gorunum gorunum)
        {
            if (Durum != gorunum && _perde != null)
            {
                _perde.Ac();
            }

            Durum = gorunum;
            _bosDurma = 0f;
            _kok.gameObject.SetActive(gorunum != Gorunum.Kapali);
            _giris.gameObject.SetActive(gorunum == Gorunum.Giris);
            _ana.gameObject.SetActive(gorunum == Gorunum.Ana);
            if (gorunum != Gorunum.Kapali)
            {
                _kok.SetAsLastSibling();
                Yenile();
            }

            // Kral oyuncuyu el sallayarak karşılar.
            if (gorunum == Gorunum.Giris)
            {
                _girisKrali?.Tepki(KralHali.Selam, 2.6f);
            }
            else if (gorunum == Gorunum.Ana)
            {
                Sayfa(_sekme).Acildi();
            }
        }

        /// <summary>Sekmeyi kaydırarak değiştirir.</summary>
        public void SekmeyeGec(AnaSekme sekme)
        {
            if (sekme == _sekme || UcusVar)
            {
                return;
            }

            if (_kayma < 1f)
            {
                SekmeyiKur(_sekme);
            }

            _oncekiSekme = _sekme;
            _sekme = sekme;
            _kayma = 0f;
            _bosDurma = 0f;
            _sekmeler.Sec(sekme);
            Sayfa(sekme).Kok.gameObject.SetActive(true);
            Yenile();
            Sayfa(sekme).Acildi();
            SayfalariYerlestir();
        }

        /// <summary>Ödüller sekmesini istenen hatla açar.</summary>
        public void OdulleriAc(bool sezon)
        {
            ((OdullerSayfasi)Sayfa(AnaSekme.Oduller)).HatSec(sezon);
            SekmeyeGec(AnaSekme.Oduller);
        }

        /// <summary>
        /// Bölüm kazanıldıktan sonra ana ekrana döner: kazanılan para ve yıldızlar kraldan sayaçlarına uçar. Ödülsüz
        /// macera tekrarından mini oyunlar sekmesine dönülür.
        /// </summary>
        public void KazancliDon(bool odulsuz)
        {
            if (odulsuz)
            {
                _para.Tut = _yildiz.Tut = false;
                SekmeyiGoster(AnaSekme.Oyunlar);
                return;
            }

            DonusuHazirla();
            SekmeyiGoster(AnaSekme.Ana);
            var taht = (TahtSayfasi)Sayfa(AnaSekme.Ana);
            taht.Sevin();
            SayaclaraUcur(taht.KralinYeri, 0.45f);
        }

        /// <summary>Verilmiş ödülü ödül penceresinde gösterir; pencere kapanınca para ve yıldızlar sayaçlarına uçar.</summary>
        internal void OdulGoster(OdulPaketi odul, string baslik, string kutu)
        {
            _para.Tut = _yildiz.Tut = true;
            var pencere = _koku.Ekranlar.PencereAc<OdulPenceresi>(p => p.Hazirla(odul, baslik, kutu));
            pencere.Kapandi += _ => SayaclaraUcur(_kok.position, 0f);
            Yenile();
        }

        internal void GunlukOduluAc() => _koku.Ekranlar.PencereAc<GunlukOdulPenceresi>(p => p.Hazirla(
            _koku, odul => OdulGoster(odul, Metinler.Al("gunluk.baslik"), UiAnahtarlari.AnaSandikAcik)));

        internal void KilitBildir(string kapi) => _koku.Bildir(Metinler.Al(
            "ana.kilit_bildirim", Metinler.Al("ozellik.ad." + kapi), _koku.Oyuncu.Kapilar.AcilisBolumu(kapi)));

        /// <summary>Harcanmış yıldızları sayaçtan hedefe uçurur; sonuncusu varınca <paramref name="vardi"/> çağrılır.</summary>
        internal void YildizHarca(Vector3 hedef, int adet, Action vardi)
        {
            UcusVar = true;
            Yenile();
            Ucanlar.Ucur(_tema.Gorsel(UiAnahtarlari.SimgeYildiz), _yildiz.Yer, hedef, adet, i =>
            {
                Sesler.Cal(Sesler.Toplama, 1f + (i * 0.08f), 0.6f);
                if (i == adet - 1)
                {
                    UcusVar = false;
                    vardi();
                }
            });
        }

        private void SayaclaraUcur(Vector3 nereden, float gecikme)
        {
            int para = _koku.Oyuncu.Cuzdan.Bakiye - _para.Hedef;
            int yildiz = _koku.Oyuncu.Yildiz - _yildiz.Hedef;
            Ucur(_para, para, Mathf.Clamp(para / 20, 4, 10), UiAnahtarlari.SimgePara, Sesler.Para, nereden, gecikme);
            Ucur(_yildiz, yildiz, Mathf.Min(yildiz, 6), UiAnahtarlari.SimgeYildiz, Sesler.Toplama, nereden, gecikme + (para > 0 ? 0.35f : 0f));
        }

        private void Ucur(CanliSayac sayac, int kazanc, int adet, string simge, string ses, Vector3 nereden, float gecikme)
        {
            if (kazanc <= 0)
            {
                sayac.Tut = false;
                Yenile();
                return;
            }

            Ucanlar.Ucur(_tema.Gorsel(simge), nereden, sayac.Yer, adet, i =>
            {
                sayac.Vur();
                if (i == 0)
                {
                    Sesler.Cal(ses, 1f, 0.8f);
                    sayac.Tut = false;
                    Yenile();
                }
            }, gecikme);
        }

        private AnaSayfa Sayfa(AnaSekme sekme) => _sayfalar[(int)sekme];

        /// <summary>Sekmeyi kaydırmadan yerine koyar.</summary>
        private void SekmeyiKur(AnaSekme sekme)
        {
            _sekme = _oncekiSekme = sekme;
            _kayma = 1f;
            _sekmeler.Sec(sekme, false);
            for (int i = 0; i < _sayfalar.Length; i++)
            {
                _sayfalar[i].Kok.gameObject.SetActive(i == (int)sekme);
            }

            SayfalariYerlestir();
        }

        private void SayfalariYerlestir()
        {
            float en = _ana.rect.width;
            float yon = _sekme > _oncekiSekme ? 1f : -1f;
            float o = 1f - Mathf.Pow(1f - _kayma, 3f);
            Sayfa(_oncekiSekme).Kok.anchoredPosition = new Vector2(-yon * en * o, 0f);
            Sayfa(_sekme).Kok.anchoredPosition = new Vector2(yon * en * (1f - o), 0f);
            _karartma.color = new Color(0.07f, 0.02f, 0.13f, Mathf.Lerp(Sayfa(_oncekiSekme).Karartma, Sayfa(_sekme).Karartma, o));
        }

        // ------------------------------------------------------------------ Kurulum

        private void Kur(OyunKoku koku)
        {
            _koku = koku;
            _tema = koku.Ekranlar.Tema;
            SesiUygula();

            _kok = UiAraclari.Ac("AnaEkranKaplamasi", koku.Ekranlar.Katman(UiKatmani.Ekran));
            var zemin = _kok.gameObject.AddComponent<Image>();
            zemin.color = _tema.Arkaplan;
            zemin.raycastTarget = true;
            ArkaplanKur(_kok);
            ParcaYagmuru.TozKur(_kok);

            var guvenli = UiAraclari.Ac("Guvenli", _kok);
            guvenli.gameObject.AddComponent<GuvenliAlanUygulayici>();

            _giris = UiAraclari.Ac("Giris", guvenli);
            GirisKur(_giris);
            _ana = UiAraclari.Ac("Ana", _kok);
            AnaKur(_ana);

            // Ekranlar arası geçiş perdesi: akışın bütün ekran değişimlerinde de açılır.
            _perde = GecisPerdesi.Kur(koku.Ekranlar.Katman(UiKatmani.Bildirim));
            koku.Ekranlar.EkranDegisti += EkranDegisti;
            koku.Ekranlar.GeriIslenmedi += GeriBasildi;
        }

        private void OnDestroy()
        {
            if (_koku != null && _koku.Ekranlar != null)
            {
                _koku.Ekranlar.EkranDegisti -= EkranDegisti;
                _koku.Ekranlar.GeriIslenmedi -= GeriBasildi;
            }
        }

        /// <summary>Geri tuşu öteki sekmelerden orta sekmeye döndürür.</summary>
        private void GeriBasildi()
        {
            if (Durum == Gorunum.Ana)
            {
                SekmeyeGec(AnaSekme.Ana);
            }
        }

        private void EkranDegisti(UiEkrani onceki, UiEkrani yeni)
        {
            // Kaplama açıkken alttaki ekran değişimi görünmez; boş ekrana geçişin ardından yenisi gelir.
            if (yeni != null && Durum == Gorunum.Kapali && _perde != null)
            {
                _perde.Ac();
            }
        }

        private void ArkaplanKur(RectTransform ebeveyn)
        {
            var sprite = _tema.Gorsel(UiAnahtarlari.Arkaplan);
            if (sprite == null)
            {
                return;
            }

            var alan = UiAraclari.Ac("Arkaplan", ebeveyn);
            var resim = alan.gameObject.AddComponent<Image>();
            resim.sprite = sprite;
            resim.raycastTarget = false;
            var oran = alan.gameObject.AddComponent<AspectRatioFitter>();
            oran.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            oran.aspectRatio = sprite.rect.width / sprite.rect.height;
        }

        private void GirisKur(RectTransform ebeveyn)
        {
            _girisLogosu = LogoKur(ebeveyn, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.94f), _tema.BaslikBoyutu * 1.6f);
            _girisKrali = KralKarakteri.Kur(Alan(ebeveyn, "Kral", new Vector2(0.06f, 0.21f), new Vector2(0.94f, 0.70f)), _tema);
            if (_girisKrali != null)
            {
                _girisKrali.KendiligindenSelam = true;
            }

            var dokun = Alan(ebeveyn, "Dokun", new Vector2(0f, 0.09f), new Vector2(1f, 0.17f));
            _dokunYazisi = Yazi(dokun, Metinler.Al("giris.dokun"), _tema.GovdeBoyutu * 1.1f, _tema.Metin, true);
            // Arka planın açık yerlerinde de okunsun: koyu kenar çizgisi.
            UiSusu.Kenarla(_dokunYazisi, 0.25f);

            // Ekranın tamamı tek düğme: dokununca ana ekran.
            var dokunma = UiAraclari.Ac("Dokunma", ebeveyn);
            var gorunmez = dokunma.gameObject.AddComponent<Image>();
            gorunmez.color = Color.clear;
            dokunma.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                if (Hazir)
                {
                    AnaEkraniGoster();
                }
            });
        }

        private void AnaKur(RectTransform ebeveyn)
        {
            _karartma = UiAraclari.Ac("Karartma", ebeveyn).gameObject.AddComponent<Image>();
            _karartma.raycastTarget = false;
            var sayfalar = UiAraclari.Ac("Sayfalar", ebeveyn);
            _sayfalar[(int)AnaSekme.Magaza] = AnaSayfa.Kur<MagazaSayfasi>(this, _koku, sayfalar);
            _sayfalar[(int)AnaSekme.Saray] = AnaSayfa.Kur<SaraySayfasi>(this, _koku, sayfalar);
            _sayfalar[(int)AnaSekme.Ana] = AnaSayfa.Kur<TahtSayfasi>(this, _koku, sayfalar);
            _sayfalar[(int)AnaSekme.Oyunlar] = AnaSayfa.Kur<MiniOyunlarSayfasi>(this, _koku, sayfalar);
            _sayfalar[(int)AnaSekme.Oduller] = AnaSayfa.Kur<OdullerSayfasi>(this, _koku, sayfalar);

            // Sayfaların üstünde ortak çubuklar: can, para, yıldız, ayarlar; altta sekmeler.
            var guvenli = UiAraclari.Ac("Cubuklar", ebeveyn);
            guvenli.gameObject.AddComponent<GuvenliAlanUygulayici>();
            UiSusu.UstCubuk(guvenli, _tema, out _can, out var para, out var yildiz, sagSimge: UiAnahtarlari.SimgeAyar, sagTikla: AyarlariAc);
            _para = new CanliSayac(para);
            _yildiz = new CanliSayac(yildiz);
            AnaParcalar.Dokunma(_can.Alan, () => SekmeyeGec(AnaSekme.Magaza));
            AnaParcalar.Dokunma((RectTransform)para.transform.parent, () => SekmeyeGec(AnaSekme.Magaza));
            AnaParcalar.Dokunma((RectTransform)yildiz.transform.parent, () => SekmeyeGec(AnaSekme.Saray));
            _sekmeler = AltSekmeler.Kur(guvenli, _tema, SekmeyeGec);
            Ucanlar = UcanOduller.Kur(ebeveyn);
            SekmeyiKur(AnaSekme.Ana);
        }

        // ------------------------------------------------------------------ Yapı parçaları

        private RectTransform LogoKur(RectTransform ebeveyn, Vector2 enAz, Vector2 enCok, float yedekBoyut)
        {
            var alan = Alan(ebeveyn, "Logo", enAz, enCok);
            var sprite = _tema.Gorsel(UiAnahtarlari.Logo);
            if (sprite != null)
            {
                var resim = alan.gameObject.AddComponent<Image>();
                resim.sprite = sprite;
                resim.preserveAspect = true;
                resim.raycastTarget = false;
                return alan;
            }

            Yazi(alan, "CatRoyal", yedekBoyut, _tema.Vurgu, true);
            return alan;
        }

        private static RectTransform Alan(RectTransform ebeveyn, string ad, Vector2 enAz, Vector2 enCok)
        {
            var alan = UiAraclari.Ac(ad, ebeveyn);
            alan.anchorMin = enAz;
            alan.anchorMax = enCok;
            return alan;
        }

        private TMP_Text Yazi(RectTransform alan, string metin, float boyut, Color renk, bool kalin)
        {
            var yazi = alan.gameObject.AddComponent<TextMeshProUGUI>();
            _tema.Yazdir(yazi, boyut, renk);
            yazi.text = metin;
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.fontStyle = kalin ? FontStyles.Bold : FontStyles.Normal;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.raycastTarget = false;
            if (kalin)
            {
                UiSusu.Kenarla(yazi, 0.22f);
            }

            return yazi;
        }

        // ------------------------------------------------------------------ Durum

        private void AyarlariAc() => _koku.Ekranlar.PencereAc<AyarlarPenceresi>();

        /// <summary>Sayaçları, rozetleri ve görünen sayfayı oyuncunun durumuna getirir.</summary>
        internal void Yenile()
        {
            _yenilemeZamani = Time.unscaledTime + 0.5f;
            if (Durum != Gorunum.Ana)
            {
                return;
            }

            var oyuncu = _koku.Oyuncu;
            if (oyuncu == null)
            {
                return;
            }

            _can.Yaz(oyuncu.Can, _koku.Simdi);
            _para.Hedefle(oyuncu.Cuzdan.Bakiye);
            _yildiz.Hedefle(oyuncu.Yildiz);
            _sekmeler.RozetYaz(AnaSekme.Saray, OdaSayimi.Yapilabilir(oyuncu));
            _sekmeler.RozetYaz(AnaSekme.Oduller, OdulSayisi(oyuncu));
            Sayfa(_sekme).Yenile();
        }

        private int OdulSayisi(Oyuncu oyuncu) =>
            (oyuncu.GunlukOdul.Alinabilir(_koku.Simdi, oyuncu.EnYuksekBolum) ? 1 : 0)
            + (oyuncu.SezonHattiAcik ? MetaIcerik.AlinabilirOdulSayisi(oyuncu.SezonHatti) : 0)
            + (oyuncu.HaftalikHatAcik ? MetaIcerik.AlinabilirOdulSayisi(oyuncu.HaftalikHat) : 0);

        private void Update()
        {
            if (Durum == Gorunum.Kapali)
            {
                return;
            }

            // Akış ekranları geçişte en üste çıkar; kaplama hep üstte kalsın.
            if (_kok.GetSiblingIndex() != _kok.parent.childCount - 1)
            {
                _kok.SetAsLastSibling();
            }

            float t = Time.unscaledTime;
            if (Durum == Gorunum.Giris)
            {
                var renk = _dokunYazisi.color;
                renk.a = 0.55f + 0.45f * Mathf.Sin(t * 3f);
                _dokunYazisi.color = renk;
                ArayuzYapisi.Metin(_dokunYazisi, _koku.Hata ?? Metinler.Al(Hazir ? "giris.dokun" : "giris.yukleniyor"));
                Salla(_girisLogosu, t);
                return;
            }

            _para.Guncelle();
            _yildiz.Guncelle();
            if (_kayma < 1f)
            {
                _kayma = Mathf.Min(1f, _kayma + (Mathf.Min(UiZaman.Delta, 0.05f) / KaymaSuresi));
                SayfalariYerlestir();
                if (_kayma >= 1f)
                {
                    Sayfa(_oncekiSekme).Kok.gameObject.SetActive(false);
                }
            }

            if (t >= _yenilemeZamani)
            {
                Yenile();
            }

            GunlukOduluSun();
        }

        /// <summary>Alınmamış günlük ödülün penceresi günde bir kez, orta sekme boş dururken kendiliğinden açılır.</summary>
        private void GunlukOduluSun()
        {
            var oyuncu = _koku.Oyuncu;
            if (oyuncu == null || _sekme != AnaSekme.Ana || _koku.Ekranlar.PencereAcik || PencereBeklesin)
            {
                _bosDurma = 0f;
                return;
            }

            _bosDurma += UiZaman.Delta;
            long gun = oyuncu.GunlukOdul.GunNumarasi(_koku.Simdi);
            if (_bosDurma >= GunlukGecikmesi && gun != _gunlukAcilanGun && oyuncu.GunlukOdul.Alinabilir(_koku.Simdi, oyuncu.EnYuksekBolum))
            {
                _gunlukAcilanGun = gun;
                GunlukOduluAc();
            }
        }

        /// <summary>Logo hafifçe süzülür ve döner.</summary>
        private static void Salla(RectTransform logo, float t)
        {
            logo.anchoredPosition = new Vector2(0f, Mathf.Sin(t * 1.6f) * 10f);
            logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 1.4f);
            float olcek = 1f + (Mathf.Sin(t * 2.1f) * 0.012f);
            logo.localScale = new Vector3(olcek, olcek, 1f);
        }

        private static void Kaydet(string anahtar, bool deger)
        {
            PlayerPrefs.SetInt(anahtar, deger ? 1 : 0);
            PlayerPrefs.Save();
        }

        internal static void SesiUygula()
        {
            AudioListener.volume = 1f;
            Sesler.MuzikCal();
            Sesler.AyarlariUygula();
        }
    }
}
