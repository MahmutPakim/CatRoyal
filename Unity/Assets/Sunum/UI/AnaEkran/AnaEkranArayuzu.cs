using System;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Giriş ekranı, ana ekran ve ayarlar paneli. Bölüm akışının ekranlarının üstünde ayrı bir kaplama olarak durur:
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

        private OyunKoku _koku;
        private UiTema _tema;
        private RectTransform _kok;
        private RectTransform _giris;
        private RectTransform _ana;
        private RectTransform _ayarlar;
        private RectTransform _girisKrali;
        private RectTransform _anaKrali;
        private TMP_Text _dokunYazisi;
        private TMP_Text _canYazisi;
        private TMP_Text _paraYazisi;
        private TMP_Text _yildizYazisi;
        private TMP_Text _oynaYazisi;
        private TMP_Text _muzikDurumu;
        private TMP_Text _sesDurumu;
        private TMP_Text _titresimDurumu;
        private float _yenilemeZamani;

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

        /// <summary>Ana ekranı (ayarlar kapalı) gösterir.</summary>
        public void AnaEkraniGoster() => Goster(Gorunum.Ana);

        /// <summary>Kaplamayı kaldırır; altındaki akış ekranı görünür.</summary>
        public void Gizle() => Goster(Gorunum.Kapali);

        public void Goster(Gorunum gorunum)
        {
            Durum = gorunum;
            _kok.gameObject.SetActive(gorunum != Gorunum.Kapali);
            _giris.gameObject.SetActive(gorunum == Gorunum.Giris);
            _ana.gameObject.SetActive(gorunum == Gorunum.Ana);
            _ayarlar.gameObject.SetActive(false);
            if (gorunum != Gorunum.Kapali)
            {
                _kok.SetAsLastSibling();
                Yenile();
            }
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

            var guvenli = UiAraclari.Ac("Guvenli", _kok);
            guvenli.gameObject.AddComponent<GuvenliAlanUygulayici>();

            _giris = UiAraclari.Ac("Giris", guvenli);
            GirisKur(_giris);
            _ana = UiAraclari.Ac("Ana", guvenli);
            AnaKur(_ana);
            _ayarlar = UiAraclari.Ac("Ayarlar", _kok);
            AyarlarKur(_ayarlar);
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
            LogoKur(ebeveyn, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.94f), _tema.BaslikBoyutu * 1.6f);
            _girisKrali = Resim(ebeveyn, "Kral", UiAnahtarlari.KralKedi, new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.70f));

            var dokun = Alan(ebeveyn, "Dokun", new Vector2(0f, 0.09f), new Vector2(1f, 0.17f));
            _dokunYazisi = Yazi(dokun, Metinler.Al("giris.dokun"), _tema.GovdeBoyutu * 1.1f, _tema.Metin, true);
            // Arka planın açık yerlerinde de okunsun: koyu kenar çizgisi.
            _dokunYazisi.outlineWidth = 0.25f;
            _dokunYazisi.outlineColor = new Color32(40, 16, 56, 255);

            // Ekranın tamamı tek düğme: dokununca ana ekran.
            var dokunma = UiAraclari.Ac("Dokunma", ebeveyn);
            var gorunmez = dokunma.gameObject.AddComponent<Image>();
            gorunmez.color = Color.clear;
            dokunma.gameObject.AddComponent<Button>().onClick.AddListener(AnaEkraniGoster);
        }

        private void AnaKur(RectTransform ebeveyn)
        {
            // Üst şerit: can, para, yıldız sayaçları ve ayarlar düğmesi.
            var ust = Alan(ebeveyn, "Ust", new Vector2(0f, 0.925f), new Vector2(1f, 1f));
            _canYazisi = Sayac(ust, "Can", UiAnahtarlari.SimgeKalp, 0.02f, 0.28f, _tema.Olumsuz);
            _paraYazisi = Sayac(ust, "Para", UiAnahtarlari.SimgePara, 0.30f, 0.56f, _tema.Vurgu);
            _yildizYazisi = Sayac(ust, "Yildiz", UiAnahtarlari.SimgeYildiz, 0.58f, 0.84f, _tema.Vurgu);
            SimgeDugmesi(ust, "Ayarlar", UiAnahtarlari.SimgeAyar, "...", new Vector2(0.86f, 0.05f), new Vector2(0.99f, 0.95f), AyarlariAc);

            LogoKur(ebeveyn, new Vector2(0.14f, 0.75f), new Vector2(0.86f, 0.915f), _tema.BaslikBoyutu * 1.2f);
            _anaKrali = Resim(ebeveyn, "Kral", UiAnahtarlari.KralKedi, new Vector2(0.10f, 0.25f), new Vector2(0.90f, 0.75f));

            var oynaAlani = Alan(ebeveyn, "Oyna", new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.19f));
            var oyna = UiPrefablari.YapiTasiOrnekle("UiDugme", oynaAlani);
            oyna.name = "OynaDugmesi";
            var yerlesim = oyna.GetComponent<LayoutElement>();
            if (yerlesim != null)
            {
                yerlesim.ignoreLayout = true;
            }

            UiAraclari.Doldur((RectTransform)oyna.transform);
            _oynaYazisi = oyna.GetComponentInChildren<TMP_Text>();
            var baglayici = _oynaYazisi.GetComponent<MetinBaglayici>();
            if (baglayici != null)
            {
                baglayici.Anahtar = null;
            }

            _oynaYazisi.fontSize = _tema.BaslikBoyutu;
            _oynaYazisi.text = Metinler.Al("ana.oyna");
            oyna.GetComponent<Button>().onClick.AddListener(Gizle);
        }

        private void AyarlarKur(RectTransform ebeveyn)
        {
            var karartma = ebeveyn.gameObject.AddComponent<Image>();
            karartma.color = _tema.Karartma;
            ebeveyn.gameObject.AddComponent<Button>().onClick.AddListener(AyarlariKapat);

            var panel = UiPrefablari.YapiTasiOrnekle("UiPanel", ebeveyn);
            panel.name = "Panel";
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(_tema.PencereGenisligi, 820f);
            rt.anchoredPosition = Vector2.zero;
            // Panele dokunmak kapatmasın: tıklama karartmanın düğmesine ulaşmadan panelin kendi (boş) düğmesinde biter.
            var engel = panel.GetComponent<Image>();
            if (engel != null)
            {
                engel.raycastTarget = true;
                panel.AddComponent<Button>().transition = Selectable.Transition.None;
            }

            var serit = Alan(rt, "Baslik", new Vector2(0.08f, 0.82f), new Vector2(0.92f, 1.04f));
            var seritSprite = _tema.Gorsel(UiAnahtarlari.Serit);
            if (seritSprite != null)
            {
                var seritResmi = serit.gameObject.AddComponent<Image>();
                seritResmi.sprite = seritSprite;
                seritResmi.preserveAspect = true;
                seritResmi.raycastTarget = false;
            }

            var baslik = Alan(serit, "Yazi", new Vector2(0.15f, 0.15f), new Vector2(0.85f, 0.85f));
            Yazi(baslik, Metinler.Al("ayar.baslik"), _tema.BaslikBoyutu, _tema.Metin, true);

            _muzikDurumu = AyarSatiri(rt, "Muzik", UiAnahtarlari.SimgeMuzik, "ayar.muzik", 0.56f, () => { Muzik = !Muzik; SesiUygula(); });
            _sesDurumu = AyarSatiri(rt, "Ses", UiAnahtarlari.SimgeSes, "ayar.ses", 0.34f, () => { Ses = !Ses; SesiUygula(); });
            _titresimDurumu = AyarSatiri(rt, "Titresim", UiAnahtarlari.SimgeTitresim, "ayar.titresim", 0.12f, () => Titresim = !Titresim);

            SimgeDugmesi(rt, "Kapat", UiAnahtarlari.SimgeKapat, "X", new Vector2(0.86f, 0.86f), new Vector2(1.02f, 1.02f), AyarlariKapat);
        }

        private TMP_Text AyarSatiri(RectTransform panel, string ad, string simge, string metinAnahtari, float alt, Action degistir)
        {
            var satir = Alan(panel, ad, new Vector2(0.07f, alt), new Vector2(0.93f, alt + 0.18f));
            var simgeAlani = Alan(satir, "Simge", new Vector2(0f, 0.1f), new Vector2(0.16f, 0.9f));
            SimgeKoy(simgeAlani, simge);
            var etiket = Alan(satir, "Etiket", new Vector2(0.19f, 0f), new Vector2(0.62f, 1f));
            var etiketYazisi = Yazi(etiket, Metinler.Al(metinAnahtari), _tema.GovdeBoyutu, _tema.Metin, false);
            etiketYazisi.alignment = TextAlignmentOptions.MidlineLeft;

            var dugmeAlani = Alan(satir, "Dugme", new Vector2(0.64f, 0.08f), new Vector2(1f, 0.92f));
            var dugme = UiPrefablari.YapiTasiOrnekle("UiDugme", dugmeAlani);
            var yerlesim = dugme.GetComponent<LayoutElement>();
            if (yerlesim != null)
            {
                yerlesim.ignoreLayout = true;
            }

            UiAraclari.Doldur((RectTransform)dugme.transform);
            var yazi = dugme.GetComponentInChildren<TMP_Text>();
            var baglayici = yazi.GetComponent<MetinBaglayici>();
            if (baglayici != null)
            {
                baglayici.Anahtar = null;
            }

            yazi.fontSize = _tema.GovdeBoyutu;
            dugme.GetComponent<Button>().onClick.AddListener(() =>
            {
                degistir();
                AyarlariYenile();
            });
            return yazi;
        }

        // ------------------------------------------------------------------ Yapı parçaları

        private void LogoKur(RectTransform ebeveyn, Vector2 enAz, Vector2 enCok, float yedekBoyut)
        {
            var alan = Alan(ebeveyn, "Logo", enAz, enCok);
            var sprite = _tema.Gorsel(UiAnahtarlari.Logo);
            if (sprite != null)
            {
                var resim = alan.gameObject.AddComponent<Image>();
                resim.sprite = sprite;
                resim.preserveAspect = true;
                resim.raycastTarget = false;
                return;
            }

            Yazi(alan, "CatRoyal", yedekBoyut, _tema.Vurgu, true);
        }

        private TMP_Text Sayac(RectTransform ust, string ad, string simge, float sol, float sag, Color yedekRenk)
        {
            var alan = Alan(ust, ad, new Vector2(sol, 0.12f), new Vector2(sag, 0.88f));
            var zemin = alan.gameObject.AddComponent<Image>();
            zemin.raycastTarget = false;
            if (!_tema.Boya(zemin, UiAnahtarlari.Hap, _tema.Panel))
            {
                zemin.color = _tema.Panel;
            }

            var simgeAlani = Alan(alan, "Simge", new Vector2(-0.06f, -0.15f), new Vector2(0.30f, 1.15f));
            if (!SimgeKoy(simgeAlani, simge))
            {
                var nokta = simgeAlani.gameObject.AddComponent<Image>();
                nokta.color = yedekRenk;
                nokta.raycastTarget = false;
                simgeAlani.anchorMin = new Vector2(0.06f, 0.25f);
                simgeAlani.anchorMax = new Vector2(0.20f, 0.75f);
            }

            var yaziAlani = Alan(alan, "Deger", new Vector2(0.30f, 0f), new Vector2(0.96f, 1f));
            var yazi = Yazi(yaziAlani, string.Empty, _tema.GovdeBoyutu, _tema.Metin, true);
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 18f;
            yazi.fontSizeMax = _tema.GovdeBoyutu;
            return yazi;
        }

        private void SimgeDugmesi(RectTransform ebeveyn, string ad, string simge, string yedekYazi, Vector2 enAz, Vector2 enCok, Action tikla)
        {
            var alan = Alan(ebeveyn, ad, enAz, enCok);
            var kare = alan.gameObject.AddComponent<AspectRatioFitter>();
            kare.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            kare.aspectRatio = 1f;
            var zemin = alan.gameObject.AddComponent<Image>();
            if (!_tema.Boya(zemin, UiAnahtarlari.YuvarlakDugme, _tema.Dugme))
            {
                _tema.Boya(zemin, UiAnahtarlari.Dugme, _tema.Dugme);
            }

            zemin.preserveAspect = true;
            alan.gameObject.AddComponent<Button>().onClick.AddListener(() => tikla());

            var ic = Alan(alan, "Simge", new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.8f));
            if (!SimgeKoy(ic, simge))
            {
                Yazi(ic, yedekYazi, _tema.GovdeBoyutu, _tema.DugmeMetni, true);
            }
        }

        private bool SimgeKoy(RectTransform alan, string anahtar)
        {
            var sprite = _tema.Gorsel(anahtar);
            if (sprite == null)
            {
                return false;
            }

            var resim = alan.gameObject.AddComponent<Image>();
            resim.sprite = sprite;
            resim.preserveAspect = true;
            resim.raycastTarget = false;
            return true;
        }

        private RectTransform Resim(RectTransform ebeveyn, string ad, string anahtar, Vector2 enAz, Vector2 enCok)
        {
            var alan = Alan(ebeveyn, ad, enAz, enCok);
            SimgeKoy(alan, anahtar);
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
            return yazi;
        }

        // ------------------------------------------------------------------ Durum

        private void AyarlariAc()
        {
            AyarlariYenile();
            _ayarlar.gameObject.SetActive(true);
            _ayarlar.SetAsLastSibling();
        }

        private void AyarlariKapat() => _ayarlar.gameObject.SetActive(false);

        private void AyarlariYenile()
        {
            _muzikDurumu.text = Metinler.Al(Muzik ? "ayar.acik" : "ayar.kapali");
            _sesDurumu.text = Metinler.Al(Ses ? "ayar.acik" : "ayar.kapali");
            _titresimDurumu.text = Metinler.Al(Titresim ? "ayar.acik" : "ayar.kapali");
        }

        private void Yenile()
        {
            _yenilemeZamani = Time.unscaledTime + 0.5f;
            if (Durum != Gorunum.Ana)
            {
                return;
            }

            var oyuncu = _koku.Oyuncu;
            if (oyuncu != null)
            {
                var simdi = _koku.Simdi;
                var can = oyuncu.Can;
                _canYazisi.text = can.SinirsizAktif(simdi) ? Metinler.Al("can.sinirsiz") : can.Mevcut(simdi) + "/" + can.Azami;
                _paraYazisi.text = oyuncu.Cuzdan.Bakiye.ToString();
                _yildizYazisi.text = oyuncu.Yildiz.ToString();
            }

            var tanim = _koku.Denetleyici != null ? _koku.Denetleyici.Tanim : null;
            _oynaYazisi.text = tanim != null ? Metinler.Al("ana.bolum", tanim.Numara) : Metinler.Al("ana.oyna");
        }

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
                Salla(_girisKrali, t);
            }
            else
            {
                Salla(_anaKrali, t);
            }

            if (t >= _yenilemeZamani)
            {
                Yenile();
            }
        }

        private static void Salla(RectTransform kral, float t)
        {
            kral.anchoredPosition = new Vector2(0f, Mathf.Sin(t * 1.6f) * 14f);
            float olcek = 1f + Mathf.Sin(t * 3.2f) * 0.012f;
            kral.localScale = new Vector3(olcek, 1f / olcek, 1f);
        }

        private static void Kaydet(string anahtar, bool deger)
        {
            PlayerPrefs.SetInt(anahtar, deger ? 1 : 0);
            PlayerPrefs.Save();
        }

        private static void SesiUygula() => AudioListener.volume = Muzik || Ses ? 1f : 0f;
    }
}
