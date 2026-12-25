using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Saray sekmesi (GDD 9.6): kralın odası ve altta görev kartları. Yıldızla yapılan görevin eşyası odaya yerleşir;
    /// oda bitince sandık açılır.
    /// </summary>
    public sealed class SaraySayfasi : AnaSayfa
    {
        private const float PanelBoyu = 430f;

        private sealed class GorevKarti
        {
            public AlanGorevi Gorev;
            public RectTransform Kok;
            public Button Dugme;
            public TMP_Text Onkosul;
            public Image Simge;
            public Image Kilit;
        }

        private readonly List<GorevKarti> _kartlar = new List<GorevKarti>();
        private SarayOdasi _oda;
        private RectTransform _odaKoku;
        private RectTransform _dolgu;
        private TMP_Text _oran;
        private RectTransform _sandik;
        private Image _sandikResmi;
        private ScrollRect _kaydirma;
        private RectTransform _gorevler;
        private RectTransform _bitti;
        private TMP_Text _bittiYazisi;
        private RectTransform _sandikDugmesi;
        private float _yerlesenBoy;
        private float _saat;

        public override float Karartma => 0f;

        protected override void ArkayiKur()
        {
            Kok.gameObject.AddComponent<RectMask2D>(); // oda ekrandan geniştir; sekme kayarken komşu sayfaya taşmaz
            _odaKoku = UiAraclari.Ac("OdaAlani", Kok);
            _oda = SarayOdasi.Kur(_odaKoku, Tema);
            ParcaYagmuru.TozKur(_odaKoku, 22);
        }

        protected override void Olustur()
        {
            var panel = AnaParcalar.Kutu(Govde, "GorevPaneli", new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1060f, PanelBoyu));
            AnaParcalar.Zemin(panel, Tema, UiAnahtarlari.Panel, Tema.Panel, dokunmaTutar: true);

            var ust = AnaParcalar.Kutu(panel, "Ust", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(990f, 66f));
            AnaParcalar.Yazi(AnaParcalar.Alan(ust, "Ad", 0f, 0f, 0.44f, 1f), Tema, Metinler.Al("saray.oda"), 44f, Tema.Vurgu, TextAlignmentOptions.MidlineLeft);
            var cubuk = AnaParcalar.Alan(ust, "Cubuk", 0.46f, 0.08f, 0.90f, 0.92f);
            GostergeParcalari.CubukKur(cubuk, Tema, 0f, out _dolgu, out _oran);
            _sandik = AnaParcalar.Kutu(ust, "Sandik", new Vector2(1f, 0.5f), new Vector2(-46f, 16f), new Vector2(136f, 136f), new Vector2(0.5f, 0.5f));
            _sandikResmi = AnaParcalar.Resim(_sandik, Tema.Gorsel(UiAnahtarlari.AnaSandik));

            var liste = AnaParcalar.Kutu(panel, "Gorevler", new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(1036f, 296f));
            _gorevler = AnaParcalar.Kaydirma(liste, true, 18f, new RectOffset(18, 18, 0, 0), out _kaydirma);

            _bitti = AnaParcalar.Kutu(panel, "Bitti", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(980f, 290f));
            _bittiYazisi = AnaParcalar.Yazi(AnaParcalar.Alan(_bitti, "Yazi", 0.04f, 0.52f, 0.96f, 0.90f), Tema, string.Empty, 46f, Tema.Metin);
            _bittiYazisi.textWrappingMode = TextWrappingModes.Normal;
            _sandikDugmesi = AnaParcalar.Alan(_bitti, "SandikDugmesi", 0.22f, 0f, 0.78f, 0.50f);
            var ac = AnaParcalar.Dugme(_sandikDugmesi, "SandigiAc", Tema, DugmeTuru.Turuncu, Metinler.Al("saray.sandik_ac"), 54f, SandigiAc);
            ParlamaEfekti.Ekle(ac, Tema);
        }

        /// <summary>Kartlar alanın görevlerinden kurulur: önce yapılabilecekler, sonra önkoşulu bekleyenler.</summary>
        private void KartlariKur(AlanInsasi alan)
        {
            ArayuzYapisi.IcerigiTemizle(_gorevler);
            _kartlar.Clear();
            var kalan = alan.Gorevler.Where(g => !alan.InsaEdildi(g.Kimlik));
            foreach (var gorev in kalan.OrderBy(g => g.Onkosullar.All(alan.InsaEdildi) ? 0 : 1))
            {
                _kartlar.Add(KartKur(gorev, _kartlar.Count));
            }

            _kaydirma.horizontalNormalizedPosition = 0f;
        }

        private GorevKarti KartKur(AlanGorevi gorev, int sira)
        {
            var kok = AnaParcalar.Satir(_gorevler, "Gorev_" + gorev.Kimlik, 296f, 262f);
            var ic = UiAraclari.Ac("Ic", kok);
            BelirmeEfekti.Ekle(ic, 0.04f * Mathf.Min(sira, 5), 0.6f);
            AnaParcalar.Zemin(ic, Tema, UiAnahtarlari.IcKutu, AnaParcalar.IcRenk);
            var kart = new GorevKarti { Gorev = gorev, Kok = kok };
            var simge = AnaParcalar.Kutu(ic, "Simge", new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(136f, 136f));
            kart.Simge = AnaParcalar.Resim(simge, Tema.Gorsel(SarayOdasi.Klasor + "simge/" + gorev.Kimlik));
            kart.Kilit = AnaParcalar.Resim(
                AnaParcalar.Kutu(ic, "Kilit", new Vector2(0.5f, 1f), new Vector2(46f, -78f), new Vector2(64f, 64f)), Tema.Gorsel(UiAnahtarlari.SimgeKilit));
            AnaParcalar.Yazi(AnaParcalar.Kutu(ic, "Ad", new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(240f, 46f)), Tema,
                Metinler.Al("saray.gorev." + gorev.Kimlik), 34f, Tema.Metin);
            var alt = AnaParcalar.Kutu(ic, "Alt", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(204f, 88f));
            kart.Dugme = AnaParcalar.Dugme(alt, "Yap_" + gorev.Kimlik, Tema, DugmeTuru.Yesil, gorev.YildizFiyati.ToString(), 46f, () => Yap(gorev));
            AnaParcalar.DugmeSimgesi(kart.Dugme, Tema, UiAnahtarlari.SimgeYildiz, 58f);
            kart.Onkosul = AnaParcalar.Yazi(AnaParcalar.Kutu(ic, "Onkosul", new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(234f, 76f)), Tema,
                string.Empty, 28f, Tema.SolukMetin);
            return kart;
        }

        public override void Yenile()
        {
            if (Oyuncu == null)
            {
                return;
            }

            var alan = Oyuncu.Alan;
            if (!Arayuz.UcusVar)
            {
                _oda.Uygula(alan);
            }

            int insa = OdaSayimi.Insa(alan);
            ArayuzYapisi.Metin(_oran, Metinler.Al("hat.oran", insa, alan.Gorevler.Count));
            GostergeParcalari.CubukDoldur(_dolgu, alan.Gorevler.Count > 0 ? (float)insa / alan.Gorevler.Count : 0f);

            if (_kartlar.Count != alan.Gorevler.Count - insa || _kartlar.Any(k => alan.InsaEdildi(k.Gorev.Kimlik)))
            {
                KartlariKur(alan);
            }

            foreach (var kart in _kartlar)
            {
                string eksik = kart.Gorev.Onkosullar.FirstOrDefault(k => !alan.InsaEdildi(k));
                bool acik = eksik == null;
                kart.Dugme.gameObject.SetActive(acik);
                kart.Kilit.gameObject.SetActive(!acik);
                kart.Simge.color = acik ? Color.white : new Color(0.55f, 0.48f, 0.65f);
                ArayuzYapisi.Metin(kart.Onkosul, acik ? string.Empty : Metinler.Al("saray.once", Metinler.Al("saray.gorev." + eksik)));
                if (acik)
                {
                    UiSusu.Boya(kart.Dugme, Tema, Oyuncu.Yildiz >= kart.Gorev.YildizFiyati ? DugmeTuru.Yesil : DugmeTuru.Gri);
                }
            }

            bool suruyor = alan.Durum == AlanDurumu.Insaatta;
            bool sandik = alan.Durum == AlanDurumu.SandikHazir;
            ArayuzYapisi.Goster(_kaydirma, suruyor);
            ArayuzYapisi.Goster(_bitti, !suruyor);
            ArayuzYapisi.Goster(_sandikDugmesi, sandik && !Arayuz.UcusVar && !_oda.InsaSuruyor);
            ArayuzYapisi.Metin(_bittiYazisi, Metinler.Al(sandik ? "saray.oda_bitti" : "saray.yeni_oda"));

            // Sandık alınınca düğme kalkar; yazı panelin ortasına iner.
            _bittiYazisi.rectTransform.anchorMin = new Vector2(0.04f, sandik ? 0.52f : 0.10f);
            AnaParcalar.ResimKoy(_sandikResmi, Tema.Gorsel(suruyor || sandik ? UiAnahtarlari.AnaSandik : UiAnahtarlari.AnaSandikAcik));
        }

        public override void Acildi()
        {
            _yerlesenBoy = 0f;
            _oda.Kral?.Tepki(KralHali.Selam, 1.6f);
        }

        private void Yap(AlanGorevi gorev)
        {
            if (_oda.InsaSuruyor || Arayuz.UcusVar)
            {
                return;
            }

            if (!Oyuncu.Alan.InsaEdilebilir(gorev, Oyuncu.Yildiz))
            {
                Sesler.Cal(Sesler.Gecersiz);
                Koku.Bildir(Metinler.Al("saray.yildiz_yok", gorev.YildizFiyati - Oyuncu.Yildiz));
                return;
            }

            // Durum hemen değişir ve kaydedilir; oda ancak yıldızlar eşyaya varınca güncellenir.
            var hedef = _oda.Yer(gorev.Kimlik);
            MetaIcerik.InsaEt(Oyuncu, gorev.Kimlik);
            Koku.Kaydet();
            Arayuz.YildizHarca(hedef, Mathf.Min(gorev.YildizFiyati, 6), () =>
            {
                _oda.InsaEt(gorev.Kimlik, () => Indi(gorev.Kimlik), Arayuz.Yenile);
                Arayuz.Yenile();
            });
        }

        private void Indi(string kimlik)
        {
            Sesler.Cal(Sesler.OzelDogdu, 1.1f);
            Arayuz.Ucanlar.Pirilti(_oda.Yer(kimlik), 330f, Tema.Gorsel(UiAnahtarlari.SimgeYildiz), 22);
            _oda.Kral?.Tepki(KralHali.Sevinc, 1.6f);
        }

        private void SandigiAc()
        {
            if (Arayuz.UcusVar || _oda.InsaSuruyor)
            {
                return;
            }

            var odul = MetaIcerik.AlanSandiginiAc(Oyuncu, Koku.Simdi);
            if (odul != null)
            {
                Koku.Kaydet();
                Arayuz.OdulGoster(odul, Metinler.Al("saray.sandik"), UiAnahtarlari.AnaSandikAcik);
            }
        }

        private void Update()
        {
            _saat += UiZaman.Delta;
            bool hazir = Oyuncu != null && Oyuncu.Alan.Durum == AlanDurumu.SandikHazir;
            float an = _saat % 1.8f;
            _sandik.localRotation = Quaternion.Euler(0f, 0f, hazir ? Mathf.Sin(an * 30f) * 9f * Mathf.Clamp01(1f - (an / 0.7f)) : 0f);
            Yerlestir();
        }

        /// <summary>Oda, görev panelinin üst kenarına basar ve ekranın kalanını doldurur.</summary>
        private void Yerlestir()
        {
            var ekran = Kok.rect;
            if (Mathf.Approximately(_yerlesenBoy, ekran.height))
            {
                return;
            }

            _yerlesenBoy = ekran.height;
            float alt = Kok.InverseTransformPoint(Govde.TransformPoint(new Vector3(0f, Govde.rect.yMin, 0f))).y - ekran.yMin + PanelBoyu - 6f;
            float olcek = Mathf.Max(ekran.width / SarayOdasi.En, (ekran.height - alt) / SarayOdasi.Boy);
            olcek = Mathf.Max(olcek, 0.92f);
            _odaKoku.pivot = new Vector2(0.5f, 0f);
            _odaKoku.anchorMin = new Vector2(0f, 0f);
            _odaKoku.anchorMax = new Vector2(1f, 0f);
            _odaKoku.sizeDelta = new Vector2(0f, SarayOdasi.Boy);
            _odaKoku.anchoredPosition = new Vector2(0f, alt);
            _odaKoku.localScale = new Vector3(olcek, olcek, 1f);
        }
    }
}
