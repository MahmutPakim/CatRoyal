using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Gelistirici;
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

        private OyunKoku _koku;
        private TMP_Text _baslik;
        private TMP_Text _zorluk;
        private TMP_Text _hata;
        private TMP_Text _paraCan;
        private TMP_Text _hedef;
        private TMP_Text _takviyeBasligi;
        private TMP_Text _ciftRenk;
        private TMP_Text _seri;
        private TMP_Text _sezon;
        private TMP_Text _haftalik;
        private TMP_Text _carpanBasligi;
        private RectTransform _carpanSatiri;
        private readonly Button[] _takviyeDugmeleri = new Button[Takviyeler.Length];
        private readonly List<Button> _carpanDugmeleri = new List<Button>();
        private Button _oyna;
        private Button _doldur;
        private Button _gelistirici;
        private TMP_Text _ustCan;
        private TMP_Text _ustPara;
        private TMP_Text _ustYildiz;
        private RectTransform _hedefSatiri;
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
            duzen.padding = new RectOffset(44, 44, 10, 44);
            duzen.spacing = 18f;
            duzen.childAlignment = TextAnchor.UpperCenter;
            duzen.childControlWidth = true;
            duzen.childControlHeight = true;
            duzen.childForceExpandWidth = true;
            duzen.childForceExpandHeight = false;
            var sigdir = kartNesnesi.GetComponent<ContentSizeFitter>() ?? kartNesnesi.AddComponent<ContentSizeFitter>();
            sigdir.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var ust = kart;

            _baslik = UiSusu.SeritBaslik(ust, tema, "Baslik", 170f, 90f);
            _zorluk = ArayuzYapisi.Yazi(ust, "Zorluk", tema, tema.GovdeBoyutu, tema.SolukMetin, true);
            UiSusu.Kenarla(_zorluk, 0.2f);
            _hata = ArayuzYapisi.Yazi(ust, "Hata", tema, tema.KucukBoyut, tema.Olumsuz);
            _paraCan = ArayuzYapisi.Yazi(ust, "ParaCan", tema, tema.KucukBoyut, tema.SolukMetin);

            // Hedef kutusu: hedef simgeleri ve hamle sayısı.
            var kutu = ArayuzYapisi.Dikey(ust, "HedefKutusu", 8f, new RectOffset(20, 20, 16, 18), true);
            var kutuZemini = kutu.gameObject.AddComponent<Image>();
            kutuZemini.color = new Color(0.05f, 0.02f, 0.10f, 0.45f);
            kutuZemini.raycastTarget = false;
            var hedefEtiketi = ArayuzYapisi.Yazi(kutu, "HedefEtiketi", tema, tema.KucukBoyut, tema.Vurgu, true);
            hedefEtiketi.text = Metinler.Al("bolum.hedefler");
            UiSusu.Kenarla(hedefEtiketi, 0.2f);
            _hedefSatiri = ArayuzYapisi.Yatay(kutu, "HedefSatiri", 30f);
            var hedefYatay = _hedefSatiri.GetComponent<HorizontalLayoutGroup>();
            hedefYatay.childForceExpandWidth = false;
            hedefYatay.childControlWidth = false;
            hedefYatay.childControlHeight = false;
            var hedefYeri = _hedefSatiri.gameObject.AddComponent<LayoutElement>();
            hedefYeri.minHeight = 150f;
            hedefYeri.preferredHeight = 150f;
            _hedef = ArayuzYapisi.Yazi(kutu, "Hedef", tema, tema.GovdeBoyutu, tema.Metin, true);
            UiSusu.Kenarla(_hedef, 0.2f);

            _takviyeBasligi = ArayuzYapisi.Yazi(ust, "TakviyeBasligi", tema, tema.GovdeBoyutu, tema.Vurgu, true);
            UiSusu.Kenarla(_takviyeBasligi, 0.2f);
            var takviyeSatiri = ArayuzYapisi.Yatay(ust, "TakviyeSatiri", 18f);
            var takviyeYeri = takviyeSatiri.gameObject.AddComponent<LayoutElement>();
            takviyeYeri.minHeight = 200f;
            takviyeYeri.preferredHeight = 200f;
            takviyeSatiri.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            for (int i = 0; i < Takviyeler.Length; i++)
            {
                var tur = Takviyeler[i];
                _takviyeDugmeleri[i] = TakviyeKutusu(takviyeSatiri, tur, tema, i);
            }

            _ciftRenk = ArayuzYapisi.Yazi(ust, "CiftRenk", tema, tema.KucukBoyut, tema.Olumlu);
            _seri = ArayuzYapisi.Yazi(ust, "Seri", tema, tema.KucukBoyut, tema.Olumlu, true);
            _sezon = ArayuzYapisi.Yazi(ust, "SezonHatti", tema, tema.KucukBoyut, tema.SolukMetin);
            _haftalik = ArayuzYapisi.Yazi(ust, "HaftalikHat", tema, tema.KucukBoyut, tema.SolukMetin);

            _carpanBasligi = ArayuzYapisi.Yazi(ust, "CarpanBasligi", tema, tema.KucukBoyut, tema.Vurgu, true);
            _carpanSatiri = ArayuzYapisi.Yatay(ust, "CarpanSatiri", tema.Aralik * 0.5f);

            _oyna = ArayuzYapisi.Dugme(ust, "Oyna", tema, 160f, tema.BaslikBoyutu, () =>
            {
                if (_koku != null && _koku.Denetleyici != null)
                {
                    _koku.Denetleyici.BolumuBaslat();
                }
            });
            _doldur = ArayuzYapisi.Dugme(ust, "CanlariDoldur", tema, 110f, tema.GovdeBoyutu, () =>
            {
                if (_koku != null)
                {
                    _koku.CanlariDoldur();
                }
            });
            ArayuzYapisi.DugmeRengi(_doldur, tema.Vurgu);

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
            yaziAlani.anchorMin = new Vector2(0.04f, 0.04f);
            yaziAlani.anchorMax = new Vector2(0.96f, 0.32f);
            yaziAlani.offsetMin = yaziAlani.offsetMax = Vector2.zero;
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 18f;
            yazi.fontSizeMax = tema.KucukBoyut;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;

            var simgeAlani = UiAraclari.Ac("Simge", dugme.transform);
            simgeAlani.anchorMin = new Vector2(0.14f, 0.32f);
            simgeAlani.anchorMax = new Vector2(0.86f, 0.94f);
            _takviyeSimgeleri[sira] = UiSusu.Simge(simgeAlani, tema, TakviyeSimgesi(tur));

            var paraAlani = UiAraclari.Ac("ParaSimgesi", dugme.transform);
            paraAlani.anchorMin = new Vector2(0.06f, 0.06f);
            paraAlani.anchorMax = new Vector2(0.06f, 0.30f);
            paraAlani.pivot = new Vector2(0f, 0.5f);
            paraAlani.sizeDelta = new Vector2(44f, 0f);
            UiSusu.Simge(paraAlani, tema, UiAnahtarlari.SimgePara);
            _paraSimgeleri[sira] = paraAlani.gameObject;
            return dugme;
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

        private void AnaEkranaDon()
        {
            var kaplama = _koku != null ? _koku.GetComponent<CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu>() : null;
            if (kaplama != null)
            {
                kaplama.AnaEkraniGoster();
            }
        }

        /// <summary>Hedef simgelerini bölümün hedeflerinden kurar (bölüm değişince).</summary>
        private void HedefleriKur(CatRoyal.Cekirdek.Veri.BolumVerisi bolum)
        {
            for (int i = _hedefSatiri.childCount - 1; i >= 0; i--)
            {
                var cocuk = _hedefSatiri.GetChild(i).gameObject;
                cocuk.SetActive(false);
                Destroy(cocuk);
            }

            if (bolum == null)
            {
                return;
            }

            var tema = Tema;
            foreach (var hedef in bolum.Hedefler)
            {
                var hucre = UiAraclari.Ac("Hedef_" + hedef.Tur, _hedefSatiri);
                hucre.anchorMin = hucre.anchorMax = new Vector2(0.5f, 0.5f);
                hucre.sizeDelta = new Vector2(150f, 150f);
                Sprite sprite = null;
                const string renkOneki = "renk:";
                if (hedef.Tur.StartsWith(renkOneki, System.StringComparison.Ordinal)
                    && int.TryParse(hedef.Tur.Substring(renkOneki.Length), out int renkNo))
                {
                    sprite = GorselKatalogu.Tas(renkNo)?.Sprite;
                }

                if (sprite != null)
                {
                    var simge = UiAraclari.Ac("Simge", hucre);
                    simge.anchorMin = new Vector2(0.12f, 0.28f);
                    simge.anchorMax = new Vector2(0.88f, 1f);
                    var resim = simge.gameObject.AddComponent<Image>();
                    resim.sprite = sprite;
                    resim.preserveAspect = true;
                    resim.raycastTarget = false;
                    var sayi = UiAraclari.Ac("Sayi", hucre);
                    sayi.anchorMax = new Vector2(1f, 0.3f);
                    var yazi = sayi.gameObject.AddComponent<TextMeshProUGUI>();
                    tema.Yazdir(yazi, tema.GovdeBoyutu, tema.Metin);
                    yazi.alignment = TextAlignmentOptions.Center;
                    yazi.raycastTarget = false;
                    yazi.text = hedef.Adet > 0 ? hedef.Adet.ToString() : string.Empty;
                    UiSusu.Kenarla(yazi, 0.25f);
                }
                else
                {
                    hucre.sizeDelta = new Vector2(300f, 150f);
                    var yazi = hucre.gameObject.AddComponent<TextMeshProUGUI>();
                    tema.Yazdir(yazi, tema.KucukBoyut, tema.Metin);
                    yazi.alignment = TextAlignmentOptions.Center;
                    yazi.raycastTarget = false;
                    yazi.enableAutoSizing = true;
                    yazi.fontSizeMin = 18f;
                    yazi.fontSizeMax = tema.KucukBoyut;
                    yazi.text = MetinAdlari.HedefOzeti(hedef);
                    UiSusu.Kenarla(yazi, 0.2f);
                }
            }
        }

        protected override void Gosterildi() => Yenile();

        private void Update() => Yenile();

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

            ArayuzYapisi.Goster(_paraCan, false);
            foreach (var yazi in new[] { _baslik, _zorluk, _hedef, _takviyeBasligi })
            {
                ArayuzYapisi.Goster(yazi, veri);
            }

            foreach (var dugme in _takviyeDugmeleri)
            {
                ArayuzYapisi.Goster(dugme, veri);
            }

            if (!veri)
            {
                foreach (var yazi in new[] { _ciftRenk, _seri, _sezon, _haftalik, _carpanBasligi })
                {
                    ArayuzYapisi.Goster(yazi, false);
                }

                ArayuzYapisi.Goster(_carpanSatiri, false);
                ArayuzYapisi.Goster(_oyna, false);
                ArayuzYapisi.Goster(_doldur, false);
                return;
            }

            var simdi = _koku.Simdi;
            ArayuzYapisi.Metin(_baslik, Metinler.Al("bolum.baslik", tanim.Numara));
            ArayuzYapisi.Metin(_zorluk, MetinAdlari.Zorluk(tanim.Etiket));
            _zorluk.color = ZorlukRengi(tema, tanim.Etiket);
            ArayuzYapisi.Metin(_paraCan, ArayuzYapisi.ParaVeCan(oyuncu, simdi));
            UstSayaclariYaz(oyuncu, simdi);

            var bolum = tanim.Veri;
            if (!ReferenceEquals(_kurulanHedefler, bolum))
            {
                _kurulanHedefler = bolum;
                HedefleriKur(bolum);
            }

            ArayuzYapisi.Metin(
                _hedef,
                bolum != null ? Metinler.Al("bolum.hamle", bolum.Hamle) : Metinler.Al("bolum.oynanamaz"));

            ArayuzYapisi.Metin(_takviyeBasligi, Metinler.Al("bolum.takviyeler"));
            for (int i = 0; i < Takviyeler.Length; i++)
            {
                TakviyeSatiriniCiz(Takviyeler[i], _takviyeDugmeleri[i], tema);
            }

            ArayuzYapisi.Goster(_ciftRenk, oyuncu.CiftRenkTakviyesiHazir);
            ArayuzYapisi.Metin(_ciftRenk, Metinler.Al("bolum.cift_renk_hazir"));

            ArayuzYapisi.Goster(_seri, oyuncu.SeriTakviyesiKademesi > 0);
            ArayuzYapisi.Metin(_seri, Metinler.Al("bolum.seri_takviyesi", oyuncu.SeriTakviyesiKademesi));

            ArayuzYapisi.Goster(_sezon, oyuncu.SezonHattiAcik);
            if (oyuncu.SezonHattiAcik)
            {
                ArayuzYapisi.Metin(_sezon, ArayuzYapisi.HatMetni("hat.sezon", oyuncu.SezonHatti));
            }

            ArayuzYapisi.Goster(_haftalik, oyuncu.HaftalikHatAcik);
            if (oyuncu.HaftalikHatAcik)
            {
                ArayuzYapisi.Metin(_haftalik, ArayuzYapisi.HatMetni("hat.haftalik", oyuncu.HaftalikHat));
            }

            CarpanCiz(oyuncu, simdi, tema);

            bool canVar = oyuncu.Can.BolumeGirebilir(simdi);
            bool oynanabilir = tanim.Oynanabilir;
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
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_doldur), Metinler.Al("bolum.canlari_doldur", _koku.CanDolumFiyati));
            }
        }

        private void UstSayaclariYaz(Oyuncu oyuncu, System.DateTime simdi)
        {
            var can = oyuncu.Can;
            string canMetni = can.SinirsizAktif(simdi) ? Metinler.Al("can.sinirsiz") : can.Mevcut(simdi) + "/" + can.Azami;
            var kalan = can.SonrakiCanaKalan(simdi);
            if (kalan.HasValue && !can.SinirsizAktif(simdi))
            {
                canMetni = Metinler.Al("can.sayac_sure", canMetni, (int)kalan.Value.TotalMinutes, kalan.Value.Seconds);
            }

            ArayuzYapisi.Metin(_ustCan, canMetni);
            ArayuzYapisi.Metin(_ustPara, oyuncu.Cuzdan.Bakiye.ToString());
            ArayuzYapisi.Metin(_ustYildiz, oyuncu.Yildiz.ToString());
        }

        private static Color ZorlukRengi(UiTema tema, ZorlukEtiketi etiket)
        {
            switch (etiket)
            {
                case ZorlukEtiketi.Zor: return tema.Vurgu;
                case ZorlukEtiketi.CokZor: return new Color(1f, 0.55f, 0.2f, 1f);
                case ZorlukEtiketi.AsiriZor: return tema.Olumsuz;
                default: return tema.SolukMetin;
            }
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
            }
            else if (oyuncu.Magaza.Fiyat(tur).HasValue)
            {
                _koku.SatinAl(tur);
            }

            Yenile();
        }

        // ------------------------------------------------------------------ Çarpan düzeyi (GDD 9.10.5)

        /// <summary>
        /// Seçim açıksa ve etkin bir çarpan varsa 1'den etkin çarpana kadar düzey düğmeleri verir. Seçim çekirdekteki
        /// <c>Oyuncu.Carpan.DuzeySec</c>'e yazılır ve kalıcıdır; bölüme girerken işareti çekirdek koyar
        /// (<c>CarpanSistemi.BolumeGir</c>), denetleyiciye bir şey iletmek gerekmez.
        /// </summary>
        private void CarpanCiz(Oyuncu oyuncu, System.DateTime simdi, UiTema tema)
        {
            bool secim = oyuncu.CarpanSecimiAcik;
            ArayuzYapisi.Goster(_carpanBasligi, secim);
            ArayuzYapisi.Goster(_carpanSatiri, secim);
            if (!secim)
            {
                return;
            }

            int aktif = oyuncu.Carpan.AktifCarpan(simdi);
            int secili = aktif > 1 ? System.Math.Min(aktif, oyuncu.Carpan.SecilenDuzey ?? aktif) : 1;
            ArayuzYapisi.Metin(
                _carpanBasligi,
                aktif > 1 ? Metinler.Al("bolum.carpan_baslik", secili) : Metinler.Al("bolum.carpan_yok"));

            int duzeySayisi = aktif > 1 ? oyuncu.Carpan.SecilebilirDuzeyler(simdi).Count : 0;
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
