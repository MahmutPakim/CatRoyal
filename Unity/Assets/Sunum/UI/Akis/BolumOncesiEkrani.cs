using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using CatRoyal.Sunum.Gelistirici;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Kurtarma;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>
    /// Bölüm öncesi ekranı (S1-20; GDD 9.3.2, 8.8.4, 9.10.5): bölüm numarası, zorluk etiketi, hamle ve hedefler,
    /// başlangıç takviyeleri (kilitli / eldeki / satın alınan), çift renk ve seri takviyesi, ödül hatları, çarpan
    /// düzeyi seçimi ve "Oyna"; can yoksa can doldurma. Durumu <see cref="OyunKoku"/> ve
    /// <see cref="BolumDenetleyici"/>'den her karede okur, isteklerini onlara iletir; kural içermez.
    /// </summary>
    public sealed class BolumOncesiEkrani : UiEkrani
    {
        private static readonly TakviyeTuru[] Takviyeler =
        {
            TakviyeTuru.Cizgi, TakviyeTuru.Bomba, TakviyeTuru.RenkKuresi, TakviyeTuru.Gudumlu,
        };

        /// <summary>Kralın pençeden taca boyu, tuval birimi.</summary>
        private const float KralBoyu = 490f;

        /// <summary>Kral alanının altı ile pençeleri arasındaki boşluk ve kurdelenin kartın üstüne taşan payı.</summary>
        private const float PencePayi = 28f;
        private const float KurdelePayi = 14f;

        /// <summary>Kral bundan küçük çizilmez; yer yoksa gizlenir.</summary>
        private const float EnKucukKral = 0.45f;

        private OyunKoku _koku;
        private RectTransform _kart;
        private KralKarakteri _kral;
        private TMP_Text _baslik;
        private RectTransform _zorlukSatiri;
        private Image _zorlukZemini;
        private TMP_Text _zorluk;
        private TMP_Text _hata;
        private TMP_Text _hedef;
        private TMP_Text _takviyeBasligi;
        private RectTransform _rozetSatiri;
        private TMP_Text _ciftRenk;
        private TMP_Text _seri;
        private RectTransform _hatSatiri;
        private HatGostergesi _sezon;
        private HatGostergesi _haftalik;
        private TMP_Text _carpanBasligi;
        private RectTransform _carpanSatiri;
        private readonly Button[] _takviyeDugmeleri = new Button[Takviyeler.Length];
        private readonly List<Button> _carpanDugmeleri = new List<Button>();
        private Button _oyna;
        private Button _doldur;
        private FiyatEtiketi _doldurFiyati;
        private Button _gelistirici;
        private CanSayaci _ustCan;
        private TMP_Text _ustPara;
        private TMP_Text _ustYildiz;
        private RectTransform _hedefKutusu;
        private RectTransform _takviyeSatiri;
        private KurtarmaKarti _kurtarma;
        private RectTransform _hedefVeHamle;
        private RectTransform _hedefSatiri;
        private TMP_Text _hamle;
        private object _kurulanHedefler;
        private readonly Image[] _takviyeSimgeleri = new Image[Takviyeler.Length];
        private readonly GameObject[] _paraSimgeleri = new GameObject[Takviyeler.Length];

        /// <summary>Ekran, kök ve denetleyici durumuna bağlanır. Prefab örneklendikten sonra bir kez çağrılır.</summary>
        public void Hazirla(OyunKoku koku)
        {
            _koku = koku;
            Yenile();
        }

        // ------------------------------------------------------------------ Test ve dış okuma

        /// <summary>Başlangıç takviyesinin düğmesi (sıra: çizgi, bomba, renk küresi, güdümlü).</summary>
        public Button TakviyeDugmesi(TakviyeTuru tur) => _takviyeDugmeleri[System.Array.IndexOf(Takviyeler, tur)];

        /// <summary>Görünen çarpan düzeyi düğmeleri (1, 2, … aktif çarpana kadar).</summary>
        public IReadOnlyList<Button> CarpanDugmeleri => _carpanDugmeleri.Where(d => d.gameObject.activeSelf).ToList();

        /// <summary>Çarpan seçim satırı görünüyor mu?</summary>
        public bool CarpanSecimiGorunuyor => _carpanBasligi != null && _carpanBasligi.gameObject.activeSelf;

        public Button OynaDugmesi => _oyna;

        public Button DoldurDugmesi => _doldur;

        public string BaslikMetni => _baslik.text;

        public string ZorlukMetni => _zorluk.text;

        public string HataMetni => _hata.gameObject.activeSelf ? _hata.text : null;

        /// <summary>Kurtarma bölümünün tanıtımı; olağan bölümde gizlidir.</summary>
        public KurtarmaKarti Kurtarma => _kurtarma;

        // ------------------------------------------------------------------ Kurulum

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            if (transform.Find("SahneArkaplani") == null)
            {
                UiSusu.ArkaPlan(transform, tema, 0.45f);
            }

            // Üst çubuk: (ana ekran açıksa) geri düğmesi, can / para / yıldız sayaçları.
            bool anaEkran = CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu.Etkin;
            UiSusu.UstCubuk(
                Icerik, tema, out _ustCan, out _ustPara, out _ustYildiz,
                anaEkran ? UiAnahtarlari.SimgeGeri : null,
                anaEkran ? (System.Action)AnaEkranaDon : null);

            // Bölüm kartı: kurdeleli başlık, zorluk, hedefler, takviyeler, bilgi satırları ve "Oyna".
            var kartNesnesi = UiPrefablari.YapiTasiOrnekle("UiPanel", Icerik);
            kartNesnesi.name = "Kart";
            var kart = (RectTransform)kartNesnesi.transform;
            kart.anchorMin = new Vector2(0.04f, 0.5f);
            kart.anchorMax = new Vector2(0.96f, 0.5f);
            kart.pivot = new Vector2(0.5f, 0.5f);
            kart.anchoredPosition = new Vector2(0f, -10f);
            kart.sizeDelta = Vector2.zero;
            var duzen = kartNesnesi.GetComponent<VerticalLayoutGroup>() ?? kartNesnesi.AddComponent<VerticalLayoutGroup>();
            duzen.padding = new RectOffset(56, 56, 10, 52);
            duzen.spacing = 18f;
            duzen.childAlignment = TextAnchor.UpperCenter;
            duzen.childControlWidth = true;
            duzen.childControlHeight = true;
            duzen.childForceExpandWidth = true;
            duzen.childForceExpandHeight = false;
            var sigdir = kartNesnesi.GetComponent<ContentSizeFitter>() ?? kartNesnesi.AddComponent<ContentSizeFitter>();
            sigdir.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var ust = kart;

            BelirmeEfekti.Ekle(kart, 0.08f, 0.75f);

            _kart = kart;
            _kral = ArayuzYapisi.PencereKrali(kart, tema, KralHali.Bekliyor, true);
            _baslik = UiSusu.SeritBaslik(ust, tema, "Baslik", 170f, 90f);
            // Zorluk rozeti (S1-23): oyun göstergesindekiyle aynı renk; normal bölümde gizli.
            _zorlukSatiri = ArayuzYapisi.SimgeSatiri(ust, "ZorlukSatiri", 60f);
            var rozet = ArayuzYapisi.SimgeKutusu(_zorlukSatiri, "Rozet", 270f, 60f);
            _zorlukZemini = rozet.gameObject.AddComponent<Image>();
            tema.Boya(_zorlukZemini, UiAnahtarlari.Rozet, tema.Panel);
            _zorlukZemini.raycastTarget = false;
            _zorluk = GostergeParcalari.Yazi(tema, "Zorluk", UiAraclari.Ac("Zorluk", rozet), tema.KucukBoyut, tema.Metin);
            _zorluk.fontStyle = FontStyles.Bold;
            UiSusu.Kenarla(_zorluk, 0.2f);
            _hata = ArayuzYapisi.Yazi(ust, "Hata", tema, tema.KucukBoyut, tema.Olumsuz);

            _kurtarma = KurtarmaKarti.Kur(ust, tema);

            // Hedef kutusu: hedef simgeleri ve yanında hamle madalyonu; bölüm oynanamıyorsa nedeni.
            var kutu = ArayuzYapisi.Dikey(ust, "HedefKutusu", 8f, new RectOffset(20, 20, 16, 18), true);
            _hedefKutusu = kutu;
            var kutuZemini = kutu.gameObject.AddComponent<Image>();
            tema.Boya(kutuZemini, UiAnahtarlari.IcKutu, new Color(0.05f, 0.02f, 0.10f, 0.45f));
            kutuZemini.raycastTarget = false;
            var hedefEtiketi = ArayuzYapisi.Yazi(kutu, "HedefEtiketi", tema, tema.KucukBoyut, tema.Vurgu, true);
            hedefEtiketi.text = Metinler.Al("bolum.hedefler");
            UiSusu.Kenarla(hedefEtiketi, 0.2f);
            _hedefVeHamle = ArayuzYapisi.SimgeSatiri(kutu, "HedefVeHamle", 184f);
            _hedefVeHamle.GetComponent<HorizontalLayoutGroup>().spacing = 34f;
            _hedefSatiri = ArayuzYapisi.SimgeSatiri(_hedefVeHamle, "HedefSatiri", HedefSimgesi.Yukseklik);
            var hedefBoyu = _hedefSatiri.gameObject.AddComponent<ContentSizeFitter>();
            hedefBoyu.horizontalFit = hedefBoyu.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _hamle = ArayuzYapisi.HamleMadalyonu(_hedefVeHamle, tema, 184f);
            _hedef = ArayuzYapisi.Yazi(kutu, "Hedef", tema, tema.GovdeBoyutu, tema.Metin, true);
            UiSusu.Kenarla(_hedef, 0.2f);

            _takviyeBasligi = ArayuzYapisi.Yazi(ust, "TakviyeBasligi", tema, tema.GovdeBoyutu, tema.Vurgu, true);
            UiSusu.Kenarla(_takviyeBasligi, 0.2f);
            var takviyeSatiri = ArayuzYapisi.Yatay(ust, "TakviyeSatiri", 18f);
            _takviyeSatiri = takviyeSatiri;
            var takviyeYeri = takviyeSatiri.gameObject.AddComponent<LayoutElement>();
            takviyeYeri.minHeight = 200f;
            takviyeYeri.preferredHeight = 200f;
            takviyeSatiri.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            for (int i = 0; i < Takviyeler.Length; i++)
            {
                var tur = Takviyeler[i];
                _takviyeDugmeleri[i] = TakviyeKutusu(takviyeSatiri, tur, tema, i);
            }

            // Bölüme hediyeyle başlatan ödüller simgeli rozetle görünür: seri çizgi taşı verir, çift renk modu açar.
            _rozetSatiri = ArayuzYapisi.Yatay(ust, "RozetSatiri", 56f);
            _rozetSatiri.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            _seri = Rozet(_rozetSatiri, "Seri", "ozel/cizgi", tema);
            _ciftRenk = Rozet(_rozetSatiri, "CiftRenk", "ozel/renk_kuresi", tema);

            _hatSatiri = ArayuzYapisi.Yatay(ust, "HatSatiri", 48f);
            _sezon = new HatGostergesi(_hatSatiri, "SezonHatti", tema, "hat.sezon");
            _haftalik = new HatGostergesi(_hatSatiri, "HaftalikHat", tema, "hat.haftalik");

            _carpanBasligi = ArayuzYapisi.Yazi(ust, "CarpanBasligi", tema, tema.KucukBoyut, tema.Vurgu, true);
            _carpanSatiri = ArayuzYapisi.Yatay(ust, "CarpanSatiri", tema.Aralik * 0.5f);

            _oyna = ArayuzYapisi.Dugme(ust, "Oyna", tema, 160f, tema.BaslikBoyutu, () =>
            {
                if (_koku != null && _koku.Denetleyici != null)
                {
                    _koku.Denetleyici.BolumuBaslat();
                }
            });
            ParlamaEfekti.Ekle(_oyna, tema);
            _doldur = ArayuzYapisi.Dugme(ust, "CanlariDoldur", tema, 110f, tema.GovdeBoyutu, () =>
            {
                if (_koku != null)
                {
                    _koku.CanlariDoldur();
                }
            });
            ArayuzYapisi.DugmeRengi(_doldur, tema.Vurgu);
            _doldurFiyati = new FiyatEtiketi(_doldur, tema);

            // Geliştirici düğmesi altta, küçük ve soluk.
            int kenar = Mathf.RoundToInt(tema.KenarBoslugu);
            var alt = ArayuzYapisi.Dikey(Icerik, "Alt", 0f, new RectOffset(kenar * 6, kenar * 6, 0, kenar), true);
            ArayuzYapisi.AltaYapistir(alt);
            _gelistirici = GelistiriciArayuzu.DugmeEkle(alt, tema, () => _koku);
            if (_gelistirici != null)
            {
                ArayuzYapisi.DugmeRengi(_gelistirici, tema.DugmePasif);
                var yer = _gelistirici.GetComponent<LayoutElement>();
                if (yer != null)
                {
                    yer.minHeight = 80f;
                    yer.preferredHeight = 80f;
                }
            }
        }

        /// <summary>Kare takviye kutusu: üstte taşın simgesi, altta durum yazısı (adet, fiyat, kilit).</summary>
        private Button TakviyeKutusu(RectTransform satir, TakviyeTuru tur, UiTema tema, int sira)
        {
            var dugme = ArayuzYapisi.Dugme(satir, "Takviye_" + tur, tema, 200f, tema.KucukBoyut, () => TakviyeTiklandi(tur));
            dugme.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var yazi = ArayuzYapisi.DugmeYazisi(dugme);
            var yaziAlani = (RectTransform)yazi.transform;
            yaziAlani.anchorMin = new Vector2(0.12f, 0.10f);
            yaziAlani.anchorMax = new Vector2(0.88f, 0.35f);
            yaziAlani.offsetMin = yaziAlani.offsetMax = Vector2.zero;
            yazi.margin = Vector4.zero;
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 18f;
            yazi.fontSizeMax = tema.KucukBoyut;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;

            var simgeAlani = UiAraclari.Ac("Simge", dugme.transform);
            simgeAlani.anchorMin = new Vector2(0.16f, 0.34f);
            simgeAlani.anchorMax = new Vector2(0.84f, 0.92f);
            _takviyeSimgeleri[sira] = UiSusu.Simge(simgeAlani, tema, TakviyeSimgesi(tur));

            var paraAlani = UiAraclari.Ac("ParaSimgesi", dugme.transform);
            paraAlani.anchorMin = new Vector2(0.09f, 0.11f);
            paraAlani.anchorMax = new Vector2(0.09f, 0.34f);
            paraAlani.pivot = new Vector2(0f, 0.5f);
            paraAlani.sizeDelta = new Vector2(44f, 0f);
            UiSusu.Simge(paraAlani, tema, UiAnahtarlari.SimgePara);
            _paraSimgeleri[sira] = paraAlani.gameObject;
            return dugme;
        }

        private static TMP_Text Rozet(RectTransform satir, string ad, string simge, UiTema tema)
        {
            var alan = UiAraclari.Ac(ad, satir);
            var yer = alan.gameObject.AddComponent<LayoutElement>();
            yer.preferredWidth = 390f;
            yer.minHeight = 66f;
            yer.preferredHeight = 66f;
            var yazi = UiSusu.Sayac(alan, tema, simge, tema.Olumlu);
            yazi.fontSizeMax = tema.KucukBoyut;
            ((RectTransform)yazi.transform).anchorMin = new Vector2(0.17f, 0.08f);
            return yazi;
        }

        private static string TakviyeSimgesi(TakviyeTuru tur)
        {
            switch (tur)
            {
                case TakviyeTuru.Cizgi: return "ozel/cizgi";
                case TakviyeTuru.Bomba: return "ozel/bomba";
                case TakviyeTuru.RenkKuresi: return "ozel/renk_kuresi";
                default: return "ozel/gudumlu";
            }
        }

        /// <summary>Geri tuşu ekrandaki geri düğmesiyle aynı işi yapar.</summary>
        public override bool GeriIstendi()
        {
            if (_koku == null || _koku.GetComponent<CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu>()?.Durum != CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu.Gorunum.Kapali)
            {
                return false;
            }

            AnaEkranaDon();
            return true;
        }

        private void AnaEkranaDon()
        {
            var kaplama = _koku != null ? _koku.GetComponent<CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu>() : null;
            if (kaplama != null)
            {
                bool macera = _koku.Denetleyici != null && _koku.Denetleyici.MaceraTekrari;
                _koku.Denetleyici?.YenidenOynamayiBirak();
                kaplama.SekmeyiGoster(macera ? CatRoyal.Sunum.AnaEkran.AnaSekme.Oyunlar : CatRoyal.Sunum.AnaEkran.AnaSekme.Ana);
            }
        }

        /// <summary>Hedef simgelerini bölümün hedeflerinden kurar (bölüm değişince).</summary>
        private void HedefleriKur(CatRoyal.Cekirdek.Veri.BolumVerisi bolum)
        {
            ArayuzYapisi.IcerigiTemizle(_hedefSatiri);
            if (bolum == null)
            {
                return;
            }

            HedefGorseli.SimgeleriKur(_hedefSatiri, Tema, bolum, ozet => ozet.Adet);
        }

        protected override void Gosterildi()
        {
            Yenile();
            Yerlestir();
            if (_kral != null)
            {
                _kral.Sifirla(KralHali.Bekliyor);
                _kral.Tepki(KralHali.Selam, 2f);
            }
        }

        protected override void Gizlendi() => _kurtarma.Goster(null); // canlı sahne yalnız kart görünürken durur

        private void Update()
        {
            Yenile();
            Yerlestir();
        }

        /// <summary>
        /// Kart içeriğiyle büyür; kral onun üstünde, kalan yüksekliğe göre küçülerek durur. İkisi birlikte üst çubukla
        /// ekranın altı arasında ortalanır. Krala yer kalmazsa kart tek başına ortalanır.
        /// </summary>
        private void Yerlestir()
        {
            const float CubukAlti = UiSusu.UstCubukYuksekligi + 32f;
            const float AltPay = 70f;
            const float DugmePayi = 100f;
            float ekran = ((RectTransform)_kart.parent).rect.height;
            float kart = _kart.rect.height;
            float alan = ekran - CubukAlti - AltPay - (_gelistirici != null ? DugmePayi : 0f);
            float olcek = _kral != null ? Mathf.Min(1f, (alan - kart) / KralBoyu) : 0f;
            bool sigar = olcek >= EnKucukKral;
            if (_kurtarma.gameObject.activeSelf)
            {
                // Kurtarmada kral sahnededir; kartın üstündeki yer sahnenin penceresine kalır.
                sigar = false;
                _kurtarma.PencereyiUydur(alan - KurdelePayi - kart);
            }

            float kral = sigar ? KralBoyu * olcek : 0f;
            float ust = CubukAlti + (Mathf.Max(0f, alan - kart - kral) * 0.45f);
            var yer = new Vector2(0f, Mathf.Round((ekran * 0.5f) - ust - kral - (kart * 0.5f)));
            if (_kart.anchoredPosition != yer)
            {
                _kart.anchoredPosition = yer;
            }

            if (_kral == null)
            {
                return;
            }

            ArayuzYapisi.Goster(_kral, sigar);
            if (sigar)
            {
                var kralAlani = (RectTransform)_kral.transform;
                kralAlani.localScale = new Vector3(olcek, olcek, 1f);
                kralAlani.anchoredPosition = new Vector2(0f, KurdelePayi - (PencePayi * olcek));
            }
        }

        // ------------------------------------------------------------------ Durumdan çizim

        private Oyuncu Oyuncu => _koku != null ? _koku.Oyuncu : null;

        private void Yenile()
        {
            if (_koku == null || _baslik == null)
            {
                return;
            }

            var tema = Tema;
            var denetleyici = _koku.Denetleyici;
            var oyuncu = Oyuncu;
            string hata = _koku.Hata ?? (denetleyici != null ? denetleyici.Hata : null);
            var tanim = denetleyici != null ? denetleyici.Tanim : null;
            bool veri = oyuncu != null && tanim != null;

            ArayuzYapisi.Goster(_hata, hata != null);
            if (hata != null)
            {
                ArayuzYapisi.Metin(_hata, Metinler.Al("hata.onek", hata));
            }

            // Kurtarma bölümünde takviye, araç ve çarpan yoktur (GDD 10.2.13); kart sahneyi ve görevi gösterir.
            bool kurtarma = veri && tanim.Veri?.Tehlike != null;
            ArayuzYapisi.Goster(_kurtarma, kurtarma);
            _kurtarma.Goster(kurtarma ? tanim.Veri : null);
            ArayuzYapisi.Goster(_baslik, veri);
            ArayuzYapisi.Goster(_hedefKutusu, !kurtarma);
            ArayuzYapisi.Goster(_takviyeBasligi, veri && !kurtarma);
            ArayuzYapisi.Goster(_takviyeSatiri, !kurtarma);

            foreach (var dugme in _takviyeDugmeleri)
            {
                ArayuzYapisi.Goster(dugme, veri);
            }

            if (!veri)
            {
                ArayuzYapisi.Goster(_hedefVeHamle, false);
                ArayuzYapisi.Goster(_hedef, false);
                ArayuzYapisi.Goster(_zorlukSatiri, false);
                ArayuzYapisi.Goster(_carpanBasligi, false);
                ArayuzYapisi.Goster(_rozetSatiri, false);
                ArayuzYapisi.Goster(_hatSatiri, false);
                ArayuzYapisi.Goster(_carpanSatiri, false);
                ArayuzYapisi.Goster(_oyna, false);
                ArayuzYapisi.Goster(_doldur, false);
                return;
            }

            var simdi = _koku.Simdi;
            ArayuzYapisi.Metin(_baslik, Metinler.Al("bolum.baslik", tanim.Numara));
            ArayuzYapisi.Metin(_zorluk, MetinAdlari.Zorluk(tanim.Etiket));

            // Sıradan bölümde etiket gürültüdür; zor bölüm rengiyle öne çıkar.
            var cesit = ZorlukGorunumu.Cesit(tanim.Etiket, tema);
            _zorlukZemini.color = cesit.Rozet;
            ArayuzYapisi.Goster(_zorlukSatiri, cesit.RozetGorunur && !kurtarma);
            UstSayaclariYaz(oyuncu, simdi);

            var bolum = tanim.Veri;
            if (!ReferenceEquals(_kurulanHedefler, bolum))
            {
                _kurulanHedefler = bolum;
                HedefleriKur(bolum);
            }

            ArayuzYapisi.Goster(_hedefVeHamle, bolum != null);
            bool miniOyun = KurtarmaMiniOyunu.Oynanir(tanim);
            ArayuzYapisi.Goster(_hedef, bolum == null && !miniOyun);
            if (bolum != null)
            {
                ArayuzYapisi.Metin(_hamle, bolum.Hamle.ToString());
            }
            else
            {
                ArayuzYapisi.Metin(_hedef, Metinler.Al("bolum.oynanamaz"));
            }

            ArayuzYapisi.Metin(_takviyeBasligi, Metinler.Al("bolum.takviyeler"));
            for (int i = 0; i < Takviyeler.Length; i++)
            {
                TakviyeSatiriniCiz(Takviyeler[i], _takviyeDugmeleri[i], tema);
            }

            int seri = oyuncu.SeriTakviyesiKademesi;
            ArayuzYapisi.Goster(_rozetSatiri, !kurtarma && (seri > 0 || oyuncu.CiftRenkTakviyesiHazir));
            ArayuzYapisi.Goster(_seri.transform.parent, seri > 0);
            ArayuzYapisi.Metin(_seri, Metinler.Al("bolum.seri_takviyesi", seri));
            ArayuzYapisi.Goster(_ciftRenk.transform.parent, oyuncu.CiftRenkTakviyesiHazir);
            ArayuzYapisi.Metin(_ciftRenk, Metinler.Al("bolum.cift_renk_hazir"));

            ArayuzYapisi.Goster(_hatSatiri, !kurtarma && (oyuncu.SezonHattiAcik || oyuncu.HaftalikHatAcik));
            _sezon.Ciz(oyuncu.SezonHattiAcik ? oyuncu.SezonHatti : null);
            _haftalik.Ciz(oyuncu.HaftalikHatAcik ? oyuncu.HaftalikHat : null);

            CarpanCiz(oyuncu, simdi, tema, kurtarma);

            // Kurtarma bölümüne cansız da girilir: kaybı can götürmez (GDD 10.2.8).
            bool canVar = kurtarma || miniOyun || oyuncu.Can.BolumeGirebilir(simdi);
            bool oynanabilir = tanim.Oynanabilir || miniOyun;
            ArayuzYapisi.Goster(_oyna, true);
            _oyna.interactable = canVar && oynanabilir;
            ArayuzYapisi.Metin(
                ArayuzYapisi.DugmeYazisi(_oyna),
                !oynanabilir ? Metinler.Al("bolum.oynanamaz") : canVar ? Metinler.Al("bolum.oyna") : Metinler.Al("bolum.can_yok"));
            ArayuzYapisi.DugmeRengi(_oyna, _oyna.interactable ? tema.Dugme : tema.DugmePasif);

            // GDD 9.1.6: can bitince can dolum teklifi alınabilir.
            ArayuzYapisi.Goster(_doldur, !canVar);
            if (!canVar)
            {
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_doldur), Metinler.Al("bolum.canlari_doldur"));
                _doldurFiyati.Yaz(_koku.CanDolumFiyati, oyuncu.Cuzdan.Bakiye >= _koku.CanDolumFiyati);
            }
        }

        private void UstSayaclariYaz(Oyuncu oyuncu, System.DateTime simdi)
        {
            _ustCan.Yaz(oyuncu.Can, simdi);
            ArayuzYapisi.Metin(_ustPara, oyuncu.Cuzdan.Bakiye.ToString());
            ArayuzYapisi.Metin(_ustYildiz, oyuncu.Yildiz.ToString());
        }

        // ------------------------------------------------------------------ Takviyeler (GDD 9.3.2, 9.3.3, 9.3.5)

        /// <summary>Kilitli, eldeki (ya da sınırsız) ve satın alınabilir durumları ayırır; güdümlü taş satılmaz (9.3.1).</summary>
        private void TakviyeSatiriniCiz(TakviyeTuru tur, Button dugme, UiTema tema)
        {
            var oyuncu = Oyuncu;
            var simdi = _koku.Simdi;
            bool acik = oyuncu.Kapilar.TakviyeAcik(tur, oyuncu.EnYuksekBolum);
            int adet = oyuncu.Envanter.Adet(tur);
            bool sinirsiz = oyuncu.Envanter.SinirsizAktif(tur, simdi);
            int? fiyat = oyuncu.Magaza.Fiyat(tur);
            var yazi = ArayuzYapisi.DugmeYazisi(dugme);
            int sira = System.Array.IndexOf(Takviyeler, tur);
            bool satinAlinir = acik && adet <= 0 && !sinirsiz && fiyat.HasValue;
            if (_paraSimgeleri[sira] != null && _paraSimgeleri[sira].activeSelf != satinAlinir)
            {
                _paraSimgeleri[sira].SetActive(satinAlinir);
            }

            if (_takviyeSimgeleri[sira] != null)
            {
                _takviyeSimgeleri[sira].color = acik ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.8f);
            }

            if (!acik)
            {
                dugme.interactable = false;
                ArayuzYapisi.Metin(yazi, Metinler.Al("takviye.kilitli", MetinAdlari.Takviye(tur)));
                ArayuzYapisi.DugmeRengi(dugme, tema.DugmePasif);
            }
            else if (adet > 0 || sinirsiz)
            {
                bool secili = _koku.Denetleyici.TakviyeSecili(tur);
                dugme.interactable = true;
                ArayuzYapisi.Metin(
                    yazi,
                    Metinler.Al(
                        secili ? "takviye.adetli_secili" : "takviye.adetli",
                        MetinAdlari.Takviye(tur),
                        sinirsiz ? Metinler.Al("takviye.sinirsiz") : adet.ToString()));
                UiSusu.Boya(dugme, tema, secili ? DugmeTuru.Yesil : DugmeTuru.Mavi);
            }
            else if (!fiyat.HasValue)
            {
                dugme.interactable = false;
                ArayuzYapisi.Metin(yazi, Metinler.Al("takviye.odul_yok", MetinAdlari.Takviye(tur)));
                ArayuzYapisi.DugmeRengi(dugme, tema.DugmePasif);
            }
            else
            {
                dugme.interactable = true;
                ArayuzYapisi.Metin(yazi, Metinler.Al("takviye.satin_al", MetinAdlari.Takviye(tur), fiyat.Value));
                UiSusu.Boya(dugme, tema, DugmeTuru.Mavi);
            }
        }

        private void TakviyeTiklandi(TakviyeTuru tur)
        {
            var oyuncu = Oyuncu;
            if (_koku == null || oyuncu == null || !oyuncu.Kapilar.TakviyeAcik(tur, oyuncu.EnYuksekBolum))
            {
                return;
            }

            if (oyuncu.Envanter.Adet(tur) > 0 || oyuncu.Envanter.SinirsizAktif(tur, _koku.Simdi))
            {
                _koku.Denetleyici.TakviyeSeciminiDegistir(tur);
                KralTepkisi(_koku.Denetleyici.TakviyeSecili(tur));
            }
            else if (oyuncu.Magaza.Fiyat(tur).HasValue)
            {
                KralTepkisi(_koku.SatinAl(tur));
            }

            Yenile();
        }

        /// <summary>Takviye alınınca kral sevinir, olmayınca başını sallar.</summary>
        private void KralTepkisi(bool oldu)
        {
            if (_kral == null)
            {
                return;
            }

            if (oldu)
            {
                _kral.Tepki(KralHali.Sevinc, 1.1f);
            }
            else
            {
                _kral.HayirDe();
            }
        }

        // ------------------------------------------------------------------ Çarpan düzeyi (GDD 9.10.5)

        /// <summary>
        /// Seçim açıksa ve etkin bir çarpan varsa 1'den etkin çarpana kadar düzey düğmeleri verir. Seçim çekirdekteki
        /// <c>Oyuncu.Carpan.DuzeySec</c>'e yazılır ve kalıcıdır; bölüme girerken işareti çekirdek koyar
        /// (<c>CarpanSistemi.BolumeGir</c>), denetleyiciye bir şey iletmek gerekmez.
        /// </summary>
        private void CarpanCiz(Oyuncu oyuncu, System.DateTime simdi, UiTema tema, bool kurtarma)
        {
            // Etkin çarpan yoksa seçecek bir şey de yoktur; satır hiç görünmez.
            int aktif = oyuncu.CarpanSecimiAcik && !kurtarma ? oyuncu.Carpan.AktifCarpan(simdi) : 1;
            bool secim = aktif > 1;
            ArayuzYapisi.Goster(_carpanBasligi, secim);
            ArayuzYapisi.Goster(_carpanSatiri, secim);
            if (!secim)
            {
                return;
            }

            int secili = System.Math.Min(aktif, oyuncu.Carpan.SecilenDuzey ?? aktif);
            ArayuzYapisi.Metin(_carpanBasligi, Metinler.Al("bolum.carpan_baslik", secili));

            int duzeySayisi = oyuncu.Carpan.SecilebilirDuzeyler(simdi).Count;
            while (_carpanDugmeleri.Count < duzeySayisi)
            {
                int duzey = _carpanDugmeleri.Count + 1;
                _carpanDugmeleri.Add(ArayuzYapisi.Dugme(_carpanSatiri, "Carpan_" + duzey, tema, 100f, tema.GovdeBoyutu, () => CarpanTiklandi(duzey)));
            }

            for (int i = 0; i < _carpanDugmeleri.Count; i++)
            {
                var dugme = _carpanDugmeleri[i];
                bool gorunur = i < duzeySayisi;
                ArayuzYapisi.Goster(dugme, gorunur);
                if (gorunur)
                {
                    ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(dugme), Metinler.Al("bolum.carpan_duzey", i + 1));
                    ArayuzYapisi.DugmeRengi(dugme, i + 1 == secili ? tema.Olumlu : tema.Dugme);
                }
            }
        }

        private void CarpanTiklandi(int duzey)
        {
            var oyuncu = Oyuncu;
            if (oyuncu != null && oyuncu.CarpanSecimiAcik)
            {
                oyuncu.Carpan.DuzeySec(duzey);
                Yenile();
            }
        }

        /// <summary>Ekranda gösterilen seçili çarpan düzeyi (seçim açık değilse ya da çarpan yoksa 1).</summary>
        public int SeciliCarpanDuzeyi
        {
            get
            {
                var oyuncu = Oyuncu;
                if (oyuncu == null || !oyuncu.CarpanSecimiAcik)
                {
                    return 1;
                }

                int aktif = oyuncu.Carpan.AktifCarpan(_koku.Simdi);
                return aktif > 1 ? System.Math.Min(aktif, oyuncu.Carpan.SecilenDuzey ?? aktif) : 1;
            }
        }
    }
}
