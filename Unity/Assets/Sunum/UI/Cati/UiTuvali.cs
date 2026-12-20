using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Arayüzün katmanları, alttan üste çizim ve girdi sırasıyla (S1-13). Her katman ayrı bir iç tuvaldir: birindeki
    /// değişim (ör. uçan öğelerin her karede yer değiştirmesi) ötekilerin yeniden kurulmasına yol açmaz.
    /// </summary>
    public enum UiKatmani
    {
        /// <summary>Tam ekranlar (bölüm öncesi, oyun göstergesi, sonuç). Aynı anda bir ekran açıktır.</summary>
        Ekran = 0,

        /// <summary>Üst üste açılan pencereler ve karartma.</summary>
        Pencere = 1,

        /// <summary>Uçan öğeler (tahtadan hedef simgesine uçuş, para). Girdi almaz.</summary>
        Ucan = 2,

        /// <summary>Kısa bildirimler. En üsttedir; düğme konulmadıkça girdi almaz.</summary>
        Bildirim = 3,
    }

    /// <summary>
    /// Kök tuval (S1-13): ekran üstü (overlay) tuval, ölçeği <see cref="TuvalHesabi"/> ile, katmanları
    /// <see cref="UiKatmani"/> sırasıyla. Çalışma anında kodla kurulur (<see cref="Kur"/>); sahne dosyası gerekmez.
    /// Ekran boyutu ya da güvenli alan değişince ölçeği yeniler ve <see cref="Degisti"/> yayınlar.
    ///
    /// Katmanlar bütün ekranı kaplar (karartma ve arka planlar çentiğin altına da uzansın diye). Düğme ve metin
    /// gibi içerik güvenli alana konur: <see cref="GuvenliAlanUygulayici"/> taşıyan bir RectTransform'a.
    /// <see cref="UiGorunumu.Icerik"/> bunu kendiliğinden yapar.
    /// </summary>
    public sealed class UiTuvali : MonoBehaviour
    {
        /// <summary>Kök tuvalin sıralama değeri; katmanlar bunun üstüne 10'ar artar. Tahta ve sahne bunun altındadır.</summary>
        public const int TemelSiralama = 100;

        private const int KatmanAraligi = 10;

        private readonly RectTransform[] _katmanlar = new RectTransform[4];
        private Vector2 _sonEkran;
        private Rect _sonGuvenli;
        private bool _elleAyarlandi;

        /// <summary>Kök tuval.</summary>
        public Canvas Tuval { get; private set; }

        /// <summary>Kök tuvalin ölçekleyicisi (sabit piksel kipinde; ölçeği bu sınıf verir).</summary>
        public CanvasScaler Olcekleyici { get; private set; }

        /// <summary>Geçerli yerleşim: ölçek, tuval boyutu, güvenli alan.</summary>
        public TuvalHesabi.Yerlesim Yerlesim { get; private set; }

        /// <summary>Bir tuval biriminin piksel karşılığı.</summary>
        public float Olcek => Yerlesim.Olcek;

        /// <summary>Ekran boyutu ya da güvenli alan değişti; yeni yerleşimle.</summary>
        public event Action<TuvalHesabi.Yerlesim> Degisti;

        /// <summary>Katmanın kök RectTransform'u (bütün ekranı kaplar).</summary>
        public RectTransform Katman(UiKatmani katman) => _katmanlar[(int)katman];

        /// <summary>Kök tuvali ve katmanları kurar.</summary>
        public static UiTuvali Kur(Transform ebeveyn)
        {
            var nesne = new GameObject("Tuval", typeof(RectTransform));
            nesne.layer = 5; // UI
            nesne.transform.SetParent(ebeveyn, false);

            var tuval = nesne.AddComponent<UiTuvali>();
            tuval.Tuval = nesne.AddComponent<Canvas>();
            tuval.Tuval.renderMode = RenderMode.ScreenSpaceOverlay;
            tuval.Tuval.sortingOrder = TemelSiralama;
            tuval.Tuval.additionalShaderChannels = TmpKanallari;

            tuval.Olcekleyici = nesne.AddComponent<CanvasScaler>();
            tuval.Olcekleyici.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            tuval.Olcekleyici.referencePixelsPerUnit = 100f;
            nesne.AddComponent<GraphicRaycaster>();

            foreach (UiKatmani katman in Enum.GetValues(typeof(UiKatmani)))
            {
                tuval._katmanlar[(int)katman] = tuval.KatmanKur(katman);
            }

            tuval.Yenile(zorla: true);
            return tuval;
        }

        /// <summary>TextMesh Pro'nun ana hat ve gölge için istediği ek köşe kanalları.</summary>
        private const AdditionalCanvasShaderChannels TmpKanallari =
            AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

        private RectTransform KatmanKur(UiKatmani katman)
        {
            var nesne = new GameObject(katman.ToString(), typeof(RectTransform));
            nesne.layer = 5;
            var kok = (RectTransform)nesne.transform;
            kok.SetParent(transform, false);
            UiAraclari.Doldur(kok);

            // İç tuval: kendi sıralaması ve (girdi alan katmanlarda) kendi ışın denetleyicisi.
            var icTuval = nesne.AddComponent<Canvas>();
            icTuval.overrideSorting = true;
            icTuval.sortingOrder = TemelSiralama + ((int)katman * KatmanAraligi);
            icTuval.additionalShaderChannels = TmpKanallari;

            if (katman == UiKatmani.Ucan)
            {
                var grup = nesne.AddComponent<CanvasGroup>();
                grup.interactable = false;
                grup.blocksRaycasts = false;
            }
            else
            {
                nesne.AddComponent<GraphicRaycaster>();
            }

            return kok;
        }

        private void Update()
        {
            if (!_elleAyarlandi)
            {
                Yenile(zorla: false);
            }
        }

        /// <summary>Ekran boyutunu ve güvenli alanı okur; değiştiyse (ya da <paramref name="zorla"/>) yerleşimi uygular.</summary>
        public void Yenile(bool zorla)
        {
            var ekran = new Vector2(Screen.width, Screen.height);
            var guvenli = Screen.safeArea;
            if (zorla || ekran != _sonEkran || guvenli != _sonGuvenli)
            {
                _sonEkran = ekran;
                _sonGuvenli = guvenli;
                Uygula(TuvalHesabi.Hesapla(ekran, guvenli));
            }
        }

        /// <summary>
        /// Denetim ve deneme için: gerçek ekran yerine verilen boyut ve güvenli alanla hesaplanan yerleşimi uygular ve
        /// ekran değişimini izlemeyi bırakır. <c>null</c> verilirse gerçek ekrana döner.
        /// </summary>
        public void ElleAyarla(Vector2? ekran, Rect? guvenli = null)
        {
            _elleAyarlandi = ekran.HasValue;
            if (ekran.HasValue)
            {
                Uygula(TuvalHesabi.Hesapla(ekran.Value, guvenli ?? new Rect(Vector2.zero, ekran.Value)));
            }
            else
            {
                Yenile(zorla: true);
            }
        }

        private void Uygula(TuvalHesabi.Yerlesim yerlesim)
        {
            Yerlesim = yerlesim;
            Olcekleyici.scaleFactor = yerlesim.Olcek;
            Degisti?.Invoke(yerlesim);
        }

        /// <summary>
        /// Ekran konumunu (piksel, sol alt 0,0; ör. <see cref="BolumDenetleyici.EkranKonumu"/>) verilen
        /// RectTransform'un yerel konumuna çevirir. Uçan öğeler ve tahta üstü işaretler bunu kullanır.
        /// </summary>
        public static Vector2 EkrandanYerele(RectTransform hedef, Vector2 ekranKonumu)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hedef, ekranKonumu, null, out var yerel);
            return yerel;
        }

        /// <summary>RectTransform'un ekrandaki dikdörtgeni, piksel (sol alt 0,0).</summary>
        public static Rect EkranDikdortgeni(RectTransform hedef)
        {
            var koseler = new Vector3[4];
            hedef.GetWorldCorners(koseler);
            return Rect.MinMaxRect(koseler[0].x, koseler[0].y, koseler[2].x, koseler[2].y);
        }
    }

    /// <summary>RectTransform kısayolları.</summary>
    public static class UiAraclari
    {
        /// <summary>Ebeveynini bütünüyle kaplar (çapalar 0–1, kenar payı 0).</summary>
        public static void Doldur(RectTransform hedef)
        {
            hedef.anchorMin = Vector2.zero;
            hedef.anchorMax = Vector2.one;
            hedef.pivot = new Vector2(0.5f, 0.5f);
            hedef.offsetMin = Vector2.zero;
            hedef.offsetMax = Vector2.zero;
            hedef.localScale = Vector3.one;
        }

        /// <summary>Ebeveynin altına tam kaplayan, adı verilen yeni bir RectTransform açar.</summary>
        public static RectTransform Ac(string ad, Transform ebeveyn)
        {
            var nesne = new GameObject(ad, typeof(RectTransform));
            nesne.layer = 5;
            var rt = (RectTransform)nesne.transform;
            rt.SetParent(ebeveyn, false);
            Doldur(rt);
            return rt;
        }
    }
}
