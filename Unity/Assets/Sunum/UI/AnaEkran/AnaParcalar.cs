using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>Ana ekran sayfalarının ortak yapı parçaları: kutu, yazı, düğme, rozet, kaydırma. Ölçüler tuval birimidir.</summary>
    internal static class AnaParcalar
    {
        public static readonly Color IcRenk = new Color(0.05f, 0.02f, 0.10f, 0.45f);

        /// <summary>Çapası ve boyu sabit kutu; <paramref name="konum"/> çapaya göredir, ekseni çapayla aynıdır.</summary>
        public static RectTransform Kutu(Transform ebeveyn, string ad, Vector2 capa, Vector2 konum, Vector2 boy, Vector2? eksen = null)
        {
            var kutu = UiAraclari.Ac(ad, ebeveyn);
            kutu.anchorMin = kutu.anchorMax = capa;
            kutu.pivot = eksen ?? capa;
            kutu.sizeDelta = boy;
            kutu.anchoredPosition = konum;
            return kutu;
        }

        /// <summary>Ebeveynin oranla verilen parçası.</summary>
        public static RectTransform Alan(Transform ebeveyn, string ad, float x0, float y0, float x1, float y1)
        {
            var alan = UiAraclari.Ac(ad, ebeveyn);
            alan.anchorMin = new Vector2(x0, y0);
            alan.anchorMax = new Vector2(x1, y1);
            return alan;
        }

        /// <summary>Koyu kenarlı kalın yazı; kutusuna sığana kadar küçülür.</summary>
        public static TMP_Text Yazi(
            RectTransform alan, UiTema tema, string metin, float boyut, Color renk, TextAlignmentOptions hiza = TextAlignmentOptions.Center)
        {
            var yazi = GostergeParcalari.Yazi(tema, alan.name, alan, boyut, renk);
            yazi.fontStyle = FontStyles.Bold;
            yazi.alignment = hiza;
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 18f;
            yazi.fontSizeMax = boyut;
            yazi.text = metin;
            UiSusu.Kenarla(yazi, 0.22f);
            return yazi;
        }

        public static Image Zemin(RectTransform alan, UiTema tema, string anahtar, Color yedek, bool dokunmaTutar = false)
        {
            var resim = alan.gameObject.AddComponent<Image>();
            tema.Boya(resim, anahtar, yedek);
            resim.raycastTarget = dokunmaTutar;
            return resim;
        }

        /// <summary>Görseli verilen resim; görsel yoksa görünmez.</summary>
        public static Image Resim(RectTransform alan, Sprite sprite)
        {
            var resim = alan.gameObject.AddComponent<Image>();
            resim.preserveAspect = true;
            resim.raycastTarget = false;
            ResimKoy(resim, sprite);
            return resim;
        }

        public static void ResimKoy(Image resim, Sprite sprite)
        {
            resim.sprite = sprite;
            resim.enabled = sprite != null;
        }

        /// <summary>Alanı dolduran renkli düğme.</summary>
        public static Button Dugme(RectTransform alan, string ad, UiTema tema, DugmeTuru tur, string metin, float boyut, Action tikla)
        {
            var dugme = ArayuzYapisi.Dugme(alan, ad, tema, 100f, boyut, () => tikla());
            dugme.GetComponent<LayoutElement>().ignoreLayout = true;
            UiAraclari.Doldur((RectTransform)dugme.transform);
            UiSusu.Boya(dugme, tema, tur);
            var yazi = ArayuzYapisi.DugmeYazisi(dugme);
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 18f;
            yazi.fontSizeMax = boyut;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.margin = new Vector4(16f, 0f, 16f, 10f);
            yazi.text = metin;
            return dugme;
        }

        /// <summary>Düğmenin yazısının soluna simge koyar (fiyat: yıldız ya da para).</summary>
        public static void DugmeSimgesi(Button dugme, UiTema tema, string simge, float boy)
        {
            var yazi = ArayuzYapisi.DugmeYazisi(dugme);
            var pay = yazi.margin;
            pay.x += boy * 0.8f;
            yazi.margin = pay;
            var alan = Kutu(dugme.transform, "Simge", new Vector2(0f, 0.5f), new Vector2(18f, 5f), new Vector2(boy, boy));
            UiSusu.Simge(alan, tema, simge);
        }

        /// <summary>Alanın bütünüyle görünmez dokunma düğmesi; basınca <paramref name="olceklenen"/> küçülür.</summary>
        public static Button Dokunma(RectTransform alan, Action tikla)
        {
            if (!alan.TryGetComponent(out Graphic grafik))
            {
                grafik = alan.gameObject.AddComponent<Image>();
                grafik.color = Color.clear;
            }

            grafik.raycastTarget = true;
            var dugme = alan.gameObject.AddComponent<Button>();
            dugme.transition = Selectable.Transition.None;
            dugme.onClick.AddListener(() => tikla());
            BasmaEfekti.Ekle(dugme);
            return dugme;
        }

        /// <summary>Dikey kaydırılan sayfa gövdesi; içeriğin düzen grubunu döndürür.</summary>
        public static RectTransform Kaydirma(RectTransform alan, bool yatay, float aralik, RectOffset pay, out ScrollRect kaydirma)
        {
            var yuzey = alan.gameObject.AddComponent<Image>();
            yuzey.color = Color.clear;
            alan.gameObject.AddComponent<RectMask2D>().softness = yatay ? new Vector2Int(28, 0) : new Vector2Int(0, 28);
            var icerik = UiAraclari.Ac("Icerik", alan);
            HorizontalOrVerticalLayoutGroup grup;
            var sigdir = icerik.gameObject.AddComponent<ContentSizeFitter>();
            if (yatay)
            {
                icerik.anchorMax = new Vector2(0f, 1f);
                icerik.pivot = new Vector2(0f, 0.5f);
                grup = icerik.gameObject.AddComponent<HorizontalLayoutGroup>();
                sigdir.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            else
            {
                icerik.anchorMin = new Vector2(0f, 1f);
                icerik.pivot = new Vector2(0.5f, 1f);
                grup = icerik.gameObject.AddComponent<VerticalLayoutGroup>();
                sigdir.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            icerik.sizeDelta = Vector2.zero;
            grup.spacing = aralik;
            grup.padding = pay;
            grup.childControlWidth = grup.childControlHeight = true;
            grup.childForceExpandWidth = !yatay;
            grup.childForceExpandHeight = yatay;
            kaydirma = alan.gameObject.AddComponent<ScrollRect>();
            kaydirma.content = icerik;
            kaydirma.viewport = alan;
            kaydirma.horizontal = yatay;
            kaydirma.vertical = !yatay;
            kaydirma.scrollSensitivity = 40f;
            return icerik;
        }

        /// <summary>Düzen grubunda boyu verilen satır.</summary>
        public static RectTransform Satir(Transform ebeveyn, string ad, float boy, float en = -1f)
        {
            var satir = UiAraclari.Ac(ad, ebeveyn);
            var yer = satir.gameObject.AddComponent<LayoutElement>();
            yer.minHeight = yer.preferredHeight = boy;
            yer.minWidth = yer.preferredWidth = en;
            return satir;
        }

        /// <summary>Kaydırma içindeki bölüm başlığı.</summary>
        public static TMP_Text BolumBasligi(Transform ebeveyn, UiTema tema, string metin)
        {
            var satir = Satir(ebeveyn, "Baslik", 64f);
            var alan = UiAraclari.Ac("Yazi", satir);
            alan.offsetMin = new Vector2(16f, 0f);
            return Yazi(alan, tema, metin, tema.GovdeBoyutu * 1.05f, tema.Vurgu, TextAlignmentOptions.MidlineLeft);
        }

        /// <summary>Kalan süre: "3 gün 4 sa", bir günden azsa "04:12:33".</summary>
        public static string Sure(TimeSpan sure)
        {
            if (sure < TimeSpan.Zero)
            {
                sure = TimeSpan.Zero;
            }

            return sure.TotalDays >= 1
                ? Metinler.Al("sure.gun", (int)sure.TotalDays, sure.Hours)
                : Metinler.Al("sure.saat", (int)sure.TotalHours, sure.Minutes, sure.Seconds);
        }

        /// <summary>Takviyenin ya da aracın simgesi.</summary>
        public static string TakviyeSimgesi(TakviyeTuru tur)
        {
            switch (tur)
            {
                case TakviyeTuru.Cizgi: return "ozel/cizgi";
                case TakviyeTuru.Bomba: return "ozel/bomba";
                case TakviyeTuru.RenkKuresi: return "ozel/renk_kuresi";
                case TakviyeTuru.Gudumlu: return "ozel/gudumlu";
                case TakviyeTuru.TekHucre: return UiAnahtarlari.AracTekHucre;
                case TakviyeTuru.Satir: return UiAnahtarlari.AracSatir;
                case TakviyeTuru.Sutun: return UiAnahtarlari.AracSutun;
                default: return UiAnahtarlari.AracKaristir;
            }
        }
    }

    /// <summary>Kırmızı bildirim rozeti: alınabilir ödül ya da yapılabilir iş sayısı. Sıfırda gizlenir.</summary>
    internal sealed class SayiRozeti
    {
        private readonly RectTransform _kok;
        private readonly TMP_Text _yazi;

        public SayiRozeti(RectTransform ebeveyn, UiTema tema, Vector2 capa, Vector2 konum, float boy = 60f)
        {
            _kok = AnaParcalar.Kutu(ebeveyn, "Rozet", capa, konum, new Vector2(boy, boy), new Vector2(0.5f, 0.5f));
            var kenar = AnaParcalar.Resim(_kok, SunumDokulari.Daire);
            kenar.color = Color.white;
            var ic = UiAraclari.Ac("Ic", _kok);
            ic.offsetMin = new Vector2(5f, 5f);
            ic.offsetMax = new Vector2(-5f, -5f);
            AnaParcalar.Resim(ic, SunumDokulari.Daire).color = new Color(0.90f, 0.13f, 0.20f);
            var alan = UiAraclari.Ac("Sayi", _kok);
            alan.offsetMin = new Vector2(9f, 6f);
            alan.offsetMax = new Vector2(-9f, -4f);
            _yazi = AnaParcalar.Yazi(alan, tema, "!", boy * 0.62f, Color.white);
            BelirmeEfekti.Ekle(_kok, 0.1f, 0.3f, 0.07f);
            _kok.gameObject.SetActive(false);
        }

        public void Yaz(int sayi)
        {
            ArayuzYapisi.Goster(_kok, sayi > 0);
            if (sayi > 0)
            {
                ArayuzYapisi.Metin(_yazi, sayi > 9 ? "9+" : sayi.ToString());
            }
        }
    }

    /// <summary>
    /// Üst çubukta sayarak değişen sayaç. <see cref="Tut"/> değeri uçan ödül varana dek eski yerinde bekletir; artınca
    /// simgesiyle birlikte vurur.
    /// </summary>
    internal sealed class CanliSayac
    {
        private const float SayimSuresi = 0.6f;

        private readonly TMP_Text _yazi;
        private readonly RectTransform _hap;
        private int _hedef = int.MinValue;
        private float _gorunen;
        private float _baslangic;
        private float _gecen = SayimSuresi;
        private float _vurus;

        public CanliSayac(TMP_Text yazi)
        {
            _yazi = yazi;
            _hap = (RectTransform)yazi.transform.parent;
        }

        public bool Tut { get; set; }

        /// <summary>Gösterilen (ya da sayılmakta olan) değer.</summary>
        public int Hedef => Mathf.Max(0, _hedef);

        /// <summary>Uçan ödülün hedefi.</summary>
        public Vector3 Yer => _hap.Find("Simge").position;

        /// <summary>Sayaç hemen bu değeri gösterir.</summary>
        public void Kur(int deger)
        {
            _hedef = deger;
            _gorunen = _baslangic = deger;
            _gecen = SayimSuresi;
            Ciz();
        }

        public void Hedefle(int deger)
        {
            if (Tut || deger == _hedef)
            {
                return;
            }

            if (_hedef == int.MinValue)
            {
                Kur(deger);
                return;
            }

            _baslangic = _gorunen;
            _hedef = deger;
            _gecen = 0f;
        }

        public void Vur() => _vurus = 1f;

        public void Guncelle()
        {
            if (_vurus > 0f)
            {
                _vurus = Mathf.Max(0f, _vurus - (UiZaman.Delta * 4f));
                float olcek = 1f + (0.14f * Mathf.Sin(_vurus * Mathf.PI));
                _hap.localScale = new Vector3(olcek, olcek, 1f);
            }

            if (_gecen < SayimSuresi)
            {
                _gecen += UiZaman.Delta;
                _gorunen = Mathf.Lerp(_baslangic, _hedef, Mathf.SmoothStep(0f, 1f, _gecen / SayimSuresi));
                Ciz();
            }
        }

        private void Ciz() => ArayuzYapisi.Metin(_yazi, Mathf.RoundToInt(_gorunen).ToString());
    }
}
