using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.AnaEkran;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Kurtarma;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>Sonuç ekranının üç görünümü (S1-22).</summary>
    public enum SonucGorunumu
    {
        /// <summary>Henüz sonuç yok.</summary>
        Yok,

        /// <summary>Bölüm kazanıldı: ödüller ve artan hamle gösterisi.</summary>
        Kazanildi,

        /// <summary>Bölüm kaybedildi ya da çıkıldı: kalan hedefler, giden can, yeniden dene.</summary>
        Kaybedildi,

        /// <summary>Olası hamle kalmadı: bölüm can düşmeden baştan başlatılır (AK-13 A).</summary>
        BastanBaslatilacak,
    }

    /// <summary>
    /// Sonuç ekranı (S1-22; GDD 7.6.2, 9.12): kazanma ve kayıp, üstünde kralın durduğu ayrı panellerdir; baştan
    /// başlatmayı <see cref="OlasiHamleKalmadiPenceresi"/> söyler. Kazanınca kalan hamleler sayılarak ödüle dönüşür
    /// (artan hamle gösterisi): hamle madalyonu sıfıra iner, para ödülü sonuçtaki değere çıkar, ardından ödül hatları
    /// dolar. Ekrana dokununca ya da geri tuşuyla gösteri atlanır. Tahtadaki taşların patlama gösterisini denetleyici
    /// oynatır (oyun aşamasında); bu ekran onun ardından gelir. Sonuç <see cref="BolumDenetleyici.Sonuc"/>'tan okunur;
    /// kural içermez.
    /// </summary>
    public sealed class SonucEkrani : UiEkrani
    {
        /// <summary>Gösterinin hamle başına süresi; parametre tablosunda bu ad varsa oradan okunur.</summary>
        public const string AdimSuresiParametresi = "sunum_artan_hamle_adim_suresi";

        private const float VarsayilanAdimSuresi = 0.12f;

        /// <summary>Sayım, ekran geçişi ortayı açtıktan sonra başlar; ilk adımları perdenin arkasında kalmaz.</summary>
        private const float GosteriGecikmesi = 0.4f;

        /// <summary>Gösteri bitince ödül hatlarının dolma süresi, saniye.</summary>
        private const float HatDolmaSuresi = 0.7f;

        /// <summary>Kralın panelin üstünde kapladığı yükseklik (<see cref="ArayuzYapisi.PencereKrali"/>).</summary>
        private const float KralBoyu = 500f;

        private OyunKoku _koku;
        private Button _dokunma;
        private TMP_Text _ipucu;
        private RectTransform _alt;
        private Button _birinci;
        private Button _ikinci;
        private ParcaYagmuru _konfeti;

        // Kazanma paneli
        private RectTransform _kazancPaneli;
        private TMP_Text _baslik;
        private KralKarakteri _kral;
        private RectTransform _isik;
        private GameObject _madalyon;
        private TMP_Text _hamle;
        private GameObject _paraHapi;
        private TMP_Text _para;
        private GameObject _yildizHapi;
        private TMP_Text _yildiz;
        private RectTransform _oduller;
        private RectTransform _hatSatiri;
        private HatGostergesi _sezon;
        private HatGostergesi _haftalik;
        private TMP_Text _seri;

        // Kayıp paneli
        private RectTransform _kayipPaneli;
        private TMP_Text _kayipBasligi;
        private KralKarakteri _kayipKrali;
        private RectTransform _kayipHedefleri;
        private RectTransform _canKaybi;
        private TMP_Text _aciklama;

        /// <summary>Oynanan kurtarma sahnesi (GDD 10.2); olağan bölümde null.</summary>
        private string _kurtarma;

        private int _toplamHamle;
        private float _gecen;
        private float _adimSuresi = VarsayilanAdimSuresi;
        private bool _gosteriSuruyor;
        private float _sayimVurgusu;
        private float _hatDolumu;

        /// <summary>Hangi görünümde (kazanma, kayıp, baştan başlatma).</summary>
        public SonucGorunumu Gorunum { get; private set; }

        /// <summary>Artan hamle gösterisi sürüyor mu?</summary>
        public bool GosteriSuruyor => _gosteriSuruyor;

        /// <summary>Gösterinin şu an gösterdiği kalan hamle.</summary>
        public int GosterilenKalanHamle => Gorunum == SonucGorunumu.Kazanildi ? Mathf.Max(0, _toplamHamle - GecenAdim()) : 0;

        public string BaslikMetni => _baslik.text;

        public string ParaMetni => _paraHapi.activeInHierarchy ? _para.text : null;

        /// <summary>Ekranın tamamını kaplayan dokunma yüzeyi (gösteriyi atlar).</summary>
        public Button DokunmaYuzeyi => _dokunma;

        /// <summary>Kazanınca "sonraki bölüm"; kayıpta "yeniden dene".</summary>
        public Button BirinciDugme => _birinci;

        /// <summary>Yalnız kazanınca: "yeniden oyna".</summary>
        public Button IkinciDugme => _ikinci;

        /// <summary>Yalnız kayıpta: hedeflerden geriye kalanlar.</summary>
        internal HedefSimgesi[] KalanHedefler => _kayipHedefleri.GetComponentsInChildren<HedefSimgesi>();

        public void Hazirla(OyunKoku koku) => _koku = koku;

        /// <summary>Ana ekran kaplaması; kurulmadıysa (testler) null.</summary>
        private AnaEkranArayuzu AnaEkran => _koku != null && _koku.TryGetComponent(out AnaEkranArayuzu ana) ? ana : null;

        // ------------------------------------------------------------------ Kurulum

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);

            // Dokunma yüzeyi en arkada: düğmeler üstte durur, boşluğa dokunmak gösteriyi atlar.
            var yuzey = UiAraclari.Ac("Dokunma", Icerik);
            var resim = yuzey.gameObject.AddComponent<Image>();
            resim.color = Color.clear;
            resim.raycastTarget = true;
            _dokunma = yuzey.gameObject.AddComponent<Button>();
            _dokunma.transition = Selectable.Transition.None;
            _dokunma.onClick.AddListener(Atla);

            if (transform.Find("SahneArkaplani") == null)
            {
                UiSusu.ArkaPlan(transform, tema, 0.5f);
            }

            KazancPaneliniKur(tema);
            KayipPaneliniKur(tema);

            int kenar = Mathf.RoundToInt(tema.KenarBoslugu);
            _ipucu = GostergeParcalari.Yazi(tema, "Ipucu", UiAraclari.Ac("Ipucu", Icerik), tema.GovdeBoyutu, tema.Metin);
            _ipucu.rectTransform.anchorMin = Vector2.zero;
            _ipucu.rectTransform.anchorMax = new Vector2(1f, 0f);
            _ipucu.rectTransform.offsetMin = new Vector2(0f, kenar * 4f);
            _ipucu.rectTransform.offsetMax = new Vector2(0f, (kenar * 4f) + 80f);
            _ipucu.text = Metinler.Al("sonuc.dokun_atla");
            UiSusu.Kenarla(_ipucu, 0.2f);

            _alt = ArayuzYapisi.Dikey(Icerik, "Alt", tema.Aralik * 0.6f, new RectOffset(kenar * 3, kenar * 3, 0, kenar * 2), true);
            ArayuzYapisi.AltaYapistir(_alt);
            _birinci = ArayuzYapisi.Dugme(_alt, "Birinci", tema, 160f, tema.BaslikBoyutu * 0.9f, BirinciTiklandi);
            _ikinci = ArayuzYapisi.Dugme(_alt, "Ikinci", tema, 120f, tema.GovdeBoyutu, IkinciTiklandi);
            ArayuzYapisi.DugmeYazisi(_ikinci).text = Metinler.Al("sonuc.yeniden_oyna");
            UiSusu.Boya(_ikinci, tema, DugmeTuru.Mavi);
            ParlamaEfekti.Ekle(_birinci, tema);
            _konfeti = ParcaYagmuru.KonfetiKur(Icerik);
        }

        /// <summary>Kazanma: üstünde sevinen kral, arkasında dönen ışık; panelde ödüller, ödül hatları ve seri.</summary>
        private void KazancPaneliniKur(UiTema tema)
        {
            var isik = UiAraclari.Ac("Isik", Icerik);
            isik.anchorMin = isik.anchorMax = new Vector2(0.5f, 0.5f);
            isik.sizeDelta = new Vector2(1080f, 1080f);
            var isikResmi = isik.gameObject.AddComponent<Image>();
            isikResmi.sprite = SunumDokulari.Isinlar;
            isikResmi.raycastTarget = false;
            _isik = isik;

            var panel = Panel("KazancPaneli", tema, KralHali.Sevinc, out _kral, out _baslik);
            _kazancPaneli = panel;

            // Sayım sürerken hamle madalyonu ve para; bitince madalyonun yerini yıldız alır.
            var oduller = _oduller = ArayuzYapisi.SimgeSatiri(panel, "Oduller", 184f);
            oduller.GetComponent<HorizontalLayoutGroup>().spacing = 36f;
            _hamle = ArayuzYapisi.HamleMadalyonu(oduller, tema, 184f);
            _madalyon = oduller.GetChild(0).gameObject;
            _para = OdulHapi(oduller, "Para", UiAnahtarlari.SimgePara, out _paraHapi);
            _yildiz = OdulHapi(oduller, "Yildiz", UiAnahtarlari.SimgeYildiz, out _yildizHapi);
            BelirmeEfekti.Ekle(_paraHapi.transform, 0.2f, 0.3f);
            BelirmeEfekti.Ekle(_yildizHapi.transform, 0.05f, 0.3f);

            _hatSatiri = ArayuzYapisi.Yatay(panel, "Hatlar", 48f);
            _sezon = new HatGostergesi(_hatSatiri, "SezonHatti", tema, "hat.sezon");
            _haftalik = new HatGostergesi(_hatSatiri, "HaftalikHat", tema, "hat.haftalik");
            _seri = ArayuzYapisi.Yazi(panel, "Seri", tema, tema.GovdeBoyutu, tema.Vurgu, true);
            UiSusu.Kenarla(_seri, 0.2f);
        }

        /// <summary>Kayıp: üstünde üzgün kral; panelde hedeflerden geriye kalan ve giden can.</summary>
        private void KayipPaneliniKur(UiTema tema)
        {
            var panel = Panel("KayipPaneli", tema, KralHali.Uzgun, out _kayipKrali, out _kayipBasligi);
            _kayipPaneli = panel;
            var kutu = ArayuzYapisi.Dikey(panel, "Kalanlar", 10f, new RectOffset(20, 20, 18, 22), true);
            var zemin = kutu.gameObject.AddComponent<Image>();
            tema.Boya(zemin, UiAnahtarlari.IcKutu, new Color(0.05f, 0.02f, 0.10f, 0.45f));
            zemin.raycastTarget = false;
            var kalanBasligi = ArayuzYapisi.Yazi(kutu, "KalanBasligi", tema, tema.GovdeBoyutu, tema.Vurgu, true);
            kalanBasligi.text = Metinler.Al("sonuc.kalan_hedefler");
            UiSusu.Kenarla(kalanBasligi, 0.2f);
            _kayipHedefleri = ArayuzYapisi.SimgeSatiri(kutu, "Hedefler", HedefSimgesi.Yukseklik);
            _canKaybi = ArayuzYapisi.CanKaybi(panel, tema);
            _aciklama = ArayuzYapisi.Yazi(panel, "Aciklama", tema, tema.GovdeBoyutu, tema.Metin);
        }

        private RectTransform Panel(string ad, UiTema tema, KralHali hal, out KralKarakteri kral, out TMP_Text baslik)
        {
            var panel = ArayuzYapisi.PencerePaneli(Icerik, tema);
            panel.name = ad;
            kral = ArayuzYapisi.PencereKrali(panel, tema, hal, true);
            baslik = ArayuzYapisi.PencereBasligi(panel, tema);
            BelirmeEfekti.Ekle(panel, 0.05f, 0.75f);
            return panel;
        }

        /// <summary>Simgeli ödül hapı; yazısını döndürür.</summary>
        private static TMP_Text OdulHapi(RectTransform satir, string ad, string simge, out GameObject hap)
        {
            var kutu = ArayuzYapisi.SimgeKutusu(satir, ad + "Hapi", 320f, 110f);
            hap = kutu.gameObject;
            var zemin = UiAraclari.Ac("Zemin", kutu);
            zemin.offsetMin = new Vector2(40f, 0f);
            var tema = UiTema.Varsayilan;
            var yazi = UiSusu.Sayac(zemin, tema, simge, tema.Vurgu);
            yazi.name = ad;
            return yazi;
        }

        // ------------------------------------------------------------------ Akış

        protected override void Gosterildi()
        {
            _gecen = -GosteriGecikmesi;
            _hatDolumu = 0f;
            _sayimVurgusu = 0f;
            _adimSuresi = VarsayilanAdimSuresi;
            var d = _koku != null ? _koku.Denetleyici : null;
            if (_koku != null && _koku.Veri != null && _koku.Veri.Parametreler.Var(AdimSuresiParametresi))
            {
                _adimSuresi = Mathf.Max(0.01f, (float)_koku.Veri.Parametreler.Sayi(AdimSuresiParametresi));
            }

            var sonuc = d?.Sonuc;
            var oturum = d?.Oturum;
            if (sonuc == null || _koku.Oyuncu == null)
            {
                Gorunum = SonucGorunumu.Yok;
            }
            else if (sonuc.Kazanildi)
            {
                Gorunum = SonucGorunumu.Kazanildi;
            }
            else
            {
                Gorunum = oturum != null && oturum.Durum == BolumDurumu.BastanBaslatilmali ? SonucGorunumu.BastanBaslatilacak : SonucGorunumu.Kaybedildi;
            }

            bool kazanildi = Gorunum == SonucGorunumu.Kazanildi;
            bool kaybedildi = Gorunum == SonucGorunumu.Kaybedildi;
            _kurtarma = oturum?.Tehlike?.Tanim.Sahne;
            _toplamHamle = kazanildi && !d.Odulsuz ? Mathf.Max(0, sonuc.KalanHamle) : 0;
            _gosteriSuruyor = _toplamHamle > 0;

            // Hamle kalmadıysa her şeyi OlasiHamleKalmadiPenceresi söyler; ekranın içeriği arkasında ikinci kez görünmez.
            ArayuzYapisi.Goster(_kazancPaneli, kazanildi);
            ArayuzYapisi.Goster(_isik, kazanildi);
            ArayuzYapisi.Goster(_kayipPaneli, kaybedildi);
            ArayuzYapisi.Goster(_alt, kazanildi || kaybedildi);
            if (Gorunum != SonucGorunumu.Yok)
            {
                Sesler.Cal(kazanildi ? Sesler.Kazanma : Sesler.Kaybetme);
            }

            _konfeti.Temizle();
            ArayuzYapisi.Metin(_baslik, Metinler.Al(
                kazanildi && _kurtarma != null ? "kurtarma.kurtuldu" : kazanildi ? "sonuc.kazanildi" : kaybedildi ? "sonuc.kaybedildi" : "sonuc.hamle_yok"));
            if (kazanildi)
            {
                _konfeti.Patlat();
                _kral?.Sifirla(_kurtarma != null ? KralHali.Tesekkur : KralHali.Sevinc);
                ArayuzYapisi.Goster(_hatSatiri, sonuc.SezonHatPuani > 0 || sonuc.HaftalikHatPuani > 0);
                ArayuzYapisi.Metin(_yildiz, Metinler.Al("sonuc.yildiz", sonuc.Yildiz));
                ArayuzYapisi.Metin(_seri, d.Odulsuz ? Metinler.Al(_kurtarma != null ? "sonuc.odulsuz" : "sonuc.tekrar") : Metinler.Al("sonuc.seri", _koku.Oyuncu.KazanmaSerisi));
                ArayuzYapisi.Goster(_oduller, !d.Odulsuz);

                // Ana ekran varsa kazançla oraya dönülür.
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_birinci), Metinler.Al(AnaEkran != null ? "sonuc.devam" : "sonuc.sonraki"));
            }
            else if (kaybedildi)
            {
                // Tehlike krala ulaştıysa ne olduğu yazar; kral sersemdir. Çıkıldıysa olağan kayıp ekranıdır.
                bool yakalandi = _kurtarma != null && oturum.Durum == BolumDurumu.Kaybedildi;
                _kayipKrali?.Sifirla(yakalandi ? KralHali.Sersem : KralHali.Uzgun);
                ArayuzYapisi.Metin(_kayipBasligi, yakalandi ? KurtarmaBilgisi.Kayip(_kurtarma) : Metinler.Al("sonuc.kaybedildi"));
                KalanHedefleriKur(d.Bolum, oturum?.Hedefler);
                ArayuzYapisi.Goster(_canKaybi, sonuc.CanDustu);
                ArayuzYapisi.Metin(_aciklama, Metinler.Al(
                    yakalandi && d.Akis.TehlikeHizi < oturum.Tehlike.Hiz - 1e-6 ? "kurtarma.yavaslar" : sonuc.CanDustu ? "sonuc.can_gitti" : "sonuc.can_gitmedi"));
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_birinci), Metinler.Al("sonuc.yeniden_dene"));
            }

            KazanciCiz();
            Yerlestir();
        }

        /// <summary>Her hedeften kalan adet; tamamlananlar onay işareti alır. Açılmayan ekranın hedefi bütünüyle kalmıştır.</summary>
        private void KalanHedefleriKur(BolumVerisi bolum, HedefTakibi hedefler)
        {
            ArayuzYapisi.IcerigiTemizle(_kayipHedefleri);
            if (bolum == null || hedefler == null)
            {
                return;
            }

            HedefGorseli.SimgeleriKur(_kayipHedefleri, Tema, bolum, ozet =>
                ozet.Hedef.Ekran < hedefler.GecerliEkran ? 0
                : ozet.Hedef.Ekran == hedefler.GecerliEkran ? hedefler.Kalan(ozet.Hedef.Tur)
                : ozet.Adet);
        }

        private void Update()
        {
            if (_gosteriSuruyor)
            {
                Say();
            }
            else if (Gorunum == SonucGorunumu.Kazanildi && _hatDolumu < 1f)
            {
                _hatDolumu += UiZaman.Delta / HatDolmaSuresi;
                var sonuc = _koku.Denetleyici.Sonuc;
                if (_hatDolumu >= 1f && (sonuc?.SezonHatti?.GecilenBasamak > 0 || sonuc?.HaftalikHat?.GecilenBasamak > 0))
                {
                    Sesler.Cal(Sesler.OzelDogdu, 1.15f, 0.75f);
                }
            }

            KazanciCiz();
            Yerlestir();
        }

        /// <summary>Bir karelik sayım: her hamle paraya dönüşürken sayılar vurur, ses bir basamak incelir.</summary>
        private void Say()
        {
            int onceki = GecenAdim();
            _gecen += UiZaman.Delta;
            _sayimVurgusu = Mathf.MoveTowards(_sayimVurgusu, 0f, UiZaman.Delta / _adimSuresi);
            int adim = GecenAdim();
            if (adim >= _toplamHamle)
            {
                Atla();
            }
            else if (adim > onceki)
            {
                _sayimVurgusu = 1f;
                Sesler.Cal(Sesler.Toplama, Mathf.Pow(2f, Mathf.Min(adim, 12) / 12f), 0.45f);
            }
        }

        public override bool GeriIstendi()
        {
            if (_gosteriSuruyor)
            {
                Atla();
                return true;
            }

            return false;
        }

        /// <summary>Gösteriyi bitirir ya da atlar: sayaçlar hemen son değerine gelir (GDD 7.6.2).</summary>
        public void Atla()
        {
            if (_gosteriSuruyor)
            {
                _gosteriSuruyor = false;
                _gecen = _toplamHamle * _adimSuresi;
                _sayimVurgusu = 0f;
                Sesler.Cal(Sesler.Para, 1f, 0.8f);
                KazanciCiz();
            }
        }

        private int GecenAdim() => Mathf.Clamp(Mathf.FloorToInt(_gecen / _adimSuresi), 0, _toplamHamle);

        // ------------------------------------------------------------------ Çizim

        /// <summary>
        /// Artan hamle gösterisinin ve ödül hatlarının o anki hali: kalan hamle sıfıra inerken para ödülü sonuçtaki
        /// değere çıkar; sayım bitince yıldız ve düğmeler gelir, hatlar dolar.
        /// </summary>
        private void KazanciCiz()
        {
            bool kazanildi = Gorunum == SonucGorunumu.Kazanildi;
            bool bitti = !_gosteriSuruyor;
            ArayuzYapisi.Goster(_ipucu, _gosteriSuruyor);
            ArayuzYapisi.Goster(_birinci, bitti);
            ArayuzYapisi.Goster(_ikinci, kazanildi && bitti && _kurtarma == null && !KurtarmaMiniOyunu.Oynanir(_koku.Denetleyici.Tanim));
            var sonuc = kazanildi ? _koku.Denetleyici.Sonuc : null;
            if (sonuc == null)
            {
                return;
            }

            _madalyon.SetActive(!bitti);
            _yildizHapi.SetActive(bitti);
            int kalan = GosterilenKalanHamle;
            float oran = _toplamHamle > 0 ? 1f - ((float)kalan / _toplamHamle) : 1f;
            ArayuzYapisi.Metin(_hamle, kalan.ToString());
            ArayuzYapisi.Metin(_para, Metinler.Al("sonuc.para", Mathf.RoundToInt(sonuc.Para * oran)));
            float olcek = 1f + (0.24f * Mathf.Sin(_sayimVurgusu * Mathf.PI));
            _hamle.rectTransform.localScale = _para.rectTransform.localScale = new Vector3(olcek, olcek, 1f);

            float dolum = Mathf.SmoothStep(0f, 1f, _hatDolumu);
            _sezon.KazanciCiz(sonuc.SezonHatti, dolum);
            _haftalik.KazanciCiz(sonuc.HaftalikHat, dolum);
        }

        /// <summary>Kral ile paneli, alttaki düğmelerin üstünde kalan alanda birlikte ortalar; ışığı kralın arkasına koyar.</summary>
        private void Yerlestir()
        {
            const float UstPay = 40f;
            bool kazanildi = Gorunum == SonucGorunumu.Kazanildi;
            var panel = kazanildi ? _kazancPaneli : _kayipPaneli;
            float altPay = kazanildi ? 400f : 260f;
            float ekran = Icerik.rect.height;
            float bosluk = ekran - UstPay - altPay - KralBoyu - panel.rect.height;
            float ust = UstPay + (Mathf.Max(0f, bosluk) * 0.5f) + KralBoyu;
            var yer = new Vector2(0f, Mathf.Round((ekran * 0.5f) - ust - (panel.rect.height * 0.5f)));
            if (panel.anchoredPosition != yer)
            {
                panel.anchoredPosition = yer;
            }

            if (kazanildi)
            {
                float t = Time.unscaledTime;
                float olcek = 1f + (Mathf.Sin(t * 2f) * 0.05f);
                _isik.anchoredPosition = yer + new Vector2(0f, (panel.rect.height * 0.5f) + (KralBoyu * 0.5f));
                _isik.localRotation = Quaternion.Euler(0f, 0f, t * 18f);
                _isik.localScale = new Vector3(olcek, olcek, 1f);
            }
        }

        // ------------------------------------------------------------------ Düğmeler

        private void BirinciTiklandi()
        {
            var d = _koku?.Denetleyici;
            if (d == null)
            {
                return;
            }

            if (Gorunum == SonucGorunumu.Kazanildi)
            {
                bool macera = d.MaceraTekrari;
                AnaEkran?.DonusuHazirla();
                d.SonrakiBolumeGec();
                AnaEkran?.KazancliDon(macera);
            }
            else
            {
                d.BolumuYinele();
            }
        }

        private void IkinciTiklandi()
        {
            if (Gorunum == SonucGorunumu.Kazanildi)
            {
                _koku?.Denetleyici?.KazanilaniYenidenOyna();
            }
        }
    }
}
