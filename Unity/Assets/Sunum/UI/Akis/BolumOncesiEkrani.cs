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

            int kenar = Mathf.RoundToInt(tema.KenarBoslugu);
            var ust = ArayuzYapisi.Dikey(Icerik, "Ust", tema.Aralik * 0.5f, new RectOffset(kenar, kenar, kenar, 0), true);
            ArayuzYapisi.UstteYapistir(ust);

            // Kral kedi (ui/kral_kedi): başlığın üstünde; dosya yoksa hiç kurulmaz, düzen eskisi gibi kalır.
            var kral = tema.Gorsel(UiAnahtarlari.KralKedi);
            if (kral != null)
            {
                var kralNesnesi = new GameObject("KralKedi", typeof(RectTransform), typeof(Image), typeof(LayoutElement)) { layer = 5 };
                kralNesnesi.transform.SetParent(ust, false);
                var kralResmi = kralNesnesi.GetComponent<Image>();
                kralResmi.sprite = kral;
                kralResmi.preserveAspect = true;
                kralResmi.raycastTarget = false;
                var kralYeri = kralNesnesi.GetComponent<LayoutElement>();
                kralYeri.minHeight = 280f;
                kralYeri.preferredHeight = 280f;
            }

            _baslik = ArayuzYapisi.Yazi(ust, "Baslik", tema, tema.BaslikBoyutu, tema.Metin, true);
            _zorluk = ArayuzYapisi.Yazi(ust, "Zorluk", tema, tema.GovdeBoyutu, tema.SolukMetin, true);
            _hata = ArayuzYapisi.Yazi(ust, "Hata", tema, tema.KucukBoyut, tema.Olumsuz);
            _paraCan = ArayuzYapisi.Yazi(ust, "ParaCan", tema, tema.KucukBoyut, tema.SolukMetin);
            _hedef = ArayuzYapisi.Yazi(ust, "Hedef", tema, tema.KucukBoyut, tema.Metin);

            _takviyeBasligi = ArayuzYapisi.Yazi(ust, "TakviyeBasligi", tema, tema.GovdeBoyutu, tema.Vurgu, true);
            for (int i = 0; i < Takviyeler.Length; i++)
            {
                var tur = Takviyeler[i];
                _takviyeDugmeleri[i] = ArayuzYapisi.Dugme(ust, "Takviye_" + tur, tema, 100f, tema.KucukBoyut + 4f, () => TakviyeTiklandi(tur));
            }

            _ciftRenk = ArayuzYapisi.Yazi(ust, "CiftRenk", tema, tema.KucukBoyut, tema.Olumlu);
            _seri = ArayuzYapisi.Yazi(ust, "Seri", tema, tema.KucukBoyut, tema.Olumlu);
            _sezon = ArayuzYapisi.Yazi(ust, "SezonHatti", tema, tema.KucukBoyut, tema.SolukMetin);
            _haftalik = ArayuzYapisi.Yazi(ust, "HaftalikHat", tema, tema.KucukBoyut, tema.SolukMetin);

            _carpanBasligi = ArayuzYapisi.Yazi(ust, "CarpanBasligi", tema, tema.KucukBoyut, tema.Vurgu, true);
            _carpanSatiri = ArayuzYapisi.Yatay(ust, "CarpanSatiri", tema.Aralik * 0.5f);

            var alt = ArayuzYapisi.Dikey(Icerik, "Alt", tema.Aralik * 0.5f, new RectOffset(kenar, kenar, 0, kenar), true);
            ArayuzYapisi.AltaYapistir(alt);
            _doldur = ArayuzYapisi.Dugme(alt, "CanlariDoldur", tema, 100f, tema.KucukBoyut + 4f, () =>
            {
                if (_koku != null)
                {
                    _koku.CanlariDoldur();
                }
            });
            _oyna = ArayuzYapisi.Dugme(alt, "Oyna", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu + 4f, () =>
            {
                if (_koku != null && _koku.Denetleyici != null)
                {
                    _koku.Denetleyici.BolumuBaslat();
                }
            });
            _gelistirici = GelistiriciArayuzu.DugmeEkle(alt, tema, () => _koku);

            if (CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu.Etkin)
            {
                AnaEkranDugmesiKur(tema);
            }
        }

        /// <summary>Sol üstte ana ekrana dönen yuvarlak düğme (giriş/ana ekran kaplaması açıksa).</summary>
        private void AnaEkranDugmesiKur(UiTema tema)
        {
            var alan = UiAraclari.Ac("AnaEkranDugmesi", Icerik);
            alan.anchorMin = alan.anchorMax = alan.pivot = new Vector2(0f, 1f);
            alan.sizeDelta = new Vector2(120f, 120f);
            alan.anchoredPosition = new Vector2(tema.KenarBoslugu * 0.5f, -tema.KenarBoslugu * 0.5f);
            var zemin = alan.gameObject.AddComponent<Image>();
            if (!tema.Boya(zemin, UiAnahtarlari.YuvarlakDugme, tema.Dugme))
            {
                tema.Boya(zemin, UiAnahtarlari.Dugme, tema.Dugme);
            }

            alan.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                var kaplama = _koku != null ? _koku.GetComponent<CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu>() : null;
                if (kaplama != null)
                {
                    kaplama.AnaEkraniGoster();
                }
            });

            var ic = UiAraclari.Ac("Simge", alan);
            ic.anchorMin = new Vector2(0.22f, 0.22f);
            ic.anchorMax = new Vector2(0.78f, 0.78f);
            var simge = tema.Gorsel(UiAnahtarlari.SimgeGeri);
            if (simge != null)
            {
                var resim = ic.gameObject.AddComponent<Image>();
                resim.sprite = simge;
                resim.preserveAspect = true;
                resim.raycastTarget = false;
            }
            else
            {
                var yazi = ic.gameObject.AddComponent<TextMeshProUGUI>();
                tema.Yazdir(yazi, tema.GovdeBoyutu, tema.DugmeMetni);
                yazi.text = "<";
                yazi.alignment = TextAlignmentOptions.Center;
                yazi.raycastTarget = false;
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

            foreach (var yazi in new[] { _baslik, _zorluk, _paraCan, _hedef, _takviyeBasligi })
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

            var bolum = tanim.Veri;
            ArayuzYapisi.Metin(
                _hedef,
                bolum != null
                    ? Metinler.Al("bolum.hamle_hedef", bolum.Hamle, string.Join(", ", bolum.Hedefler.Select(MetinAdlari.HedefOzeti)))
                    : Metinler.Al("bolum.oynanamaz"));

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
                ArayuzYapisi.DugmeRengi(dugme, secili ? tema.Olumlu : tema.Dugme);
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
                ArayuzYapisi.DugmeRengi(dugme, tema.Dugme);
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
