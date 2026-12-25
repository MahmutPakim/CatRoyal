using System.Globalization;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>
    /// Oyun göstergesindeki bir hedef (S1-17, GDD 7.1): simge ve kalan adet. Uçan öğeler <see cref="SimgeKoku"/>'ne
    /// iner; inişte simge kısa bir süre büyüyüp küçülür. Değeri gösterge yazar (<see cref="Yaz"/>); kendisi sayı tutmaz.
    /// </summary>
    public sealed class HedefSimgesi : MonoBehaviour
    {
        /// <summary>Simgenin genişliği ve yüksekliği, tuval birimi.</summary>
        public const float SimgeBoyu = 118f;

        /// <summary>Simge ile sayısının kapladığı genişlik, tuval birimi.</summary>
        public const float Genislik = 146f;

        private const float SayiYuksekligi = 64f;

        /// <summary>Sayı simgenin altına bu kadar biner.</summary>
        private const float Bindirme = 26f;

        /// <summary>Altında kendi rakamı olan simge (mini oyun nesnesi) küçük çizilir; sayı rakamına binmez.</summary>
        private const float RakamliSimgeBoyu = 100f;
        private const float RakamliBindirme = 8f;
        private const float VurguSuresi = 0.18f;
        private const float VurguOlcegi = 1.25f;

        /// <summary>Simge ile sayısının yüksekliği, tuval birimi.</summary>
        public const float Yukseklik = SimgeBoyu + SayiYuksekligi - Bindirme;

        private TMP_Text _sayi;
        private GameObject _onay;
        private float _vurgu;

        /// <summary>Hedef türü ("renk:0", "katmanli_blok", …).</summary>
        public string Tur { get; private set; }

        /// <summary>Uçan öğelerin indiği simge.</summary>
        public RectTransform SimgeKoku { get; private set; }

        /// <summary>Simgenin görseli (dosya ya da yer tutucu; yoksa null).</summary>
        public Sprite Sprite { get; private set; }

        /// <summary>Simgenin rengi.</summary>
        public Color Renk { get; private set; }

        /// <summary>Gösterilen kalan adet.</summary>
        public int GosterilenSayi { get; private set; } = -1;

        /// <summary>Gösterilen yazı.</summary>
        public string SayiMetni => _sayi.text;

        /// <summary>Simgeyi kurar.</summary>
        /// <param name="ad">Görseli yoksa simgenin içine yazılacak ad.</param>
        /// <param name="rakamli">Görselin altında kendi rakamı var mı (sayı ona binmesin)?</param>
        internal static HedefSimgesi Kur(Transform ebeveyn, UiTema tema, string tur, Sprite sprite, Color renk, string ad, bool rakamli = false)
        {
            float simgeBoyu = rakamli ? RakamliSimgeBoyu : SimgeBoyu;
            float boy = simgeBoyu + SayiYuksekligi - (rakamli ? RakamliBindirme : Bindirme);
            var kok = UiAraclari.Ac("Hedef_" + tur, ebeveyn);
            kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0.5f);
            kok.sizeDelta = new Vector2(Genislik, boy);
            var yerlesim = kok.gameObject.AddComponent<LayoutElement>();
            yerlesim.preferredWidth = Genislik;
            yerlesim.preferredHeight = boy;

            var simge = kok.gameObject.AddComponent<HedefSimgesi>();
            simge.Tur = tur;
            simge.Sprite = sprite;
            simge.Renk = renk;

            var simgeKoku = UiAraclari.Ac("Simge", kok);
            simgeKoku.anchorMin = simgeKoku.anchorMax = new Vector2(0.5f, 1f);
            simgeKoku.pivot = new Vector2(0.5f, 1f);
            simgeKoku.sizeDelta = new Vector2(simgeBoyu, simgeBoyu);
            simgeKoku.anchoredPosition = Vector2.zero;
            var resim = simgeKoku.gameObject.AddComponent<Image>();
            resim.sprite = sprite;
            resim.color = renk;
            resim.preserveAspect = true;
            resim.raycastTarget = false;
            simge.SimgeKoku = simgeKoku;

            if (sprite == null && !string.IsNullOrEmpty(ad))
            {
                // Görseli olmayan hedef: düz kare ve içinde adı.
                var adYazisi = UiAraclari.Ac("Ad", simgeKoku).gameObject.AddComponent<TextMeshProUGUI>();
                tema.Yazdir(adYazisi, tema.KucukBoyut * 0.7f, tema.Metin);
                adYazisi.alignment = TextAlignmentOptions.Center;
                adYazisi.enableAutoSizing = true;
                adYazisi.fontSizeMin = 14f;
                adYazisi.fontSizeMax = tema.KucukBoyut * 0.7f;
                adYazisi.raycastTarget = false;
                adYazisi.text = ad;
            }

            var sayiKoku = UiAraclari.Ac("Sayi", kok);
            sayiKoku.anchorMin = new Vector2(0f, 0f);
            sayiKoku.anchorMax = new Vector2(1f, 0f);
            sayiKoku.pivot = new Vector2(0.5f, 0f);
            sayiKoku.sizeDelta = new Vector2(0f, SayiYuksekligi);
            sayiKoku.anchoredPosition = Vector2.zero;
            var sayi = sayiKoku.gameObject.AddComponent<TextMeshProUGUI>();
            tema.Yazdir(sayi, tema.GovdeBoyutu * 1.3f, tema.Metin);
            sayi.fontStyle = FontStyles.Bold;
            sayi.alignment = TextAlignmentOptions.Center;
            sayi.raycastTarget = false;
            UiSusu.Kenarla(sayi, 0.3f);
            simge._sayi = sayi;

            // Tamamlanan hedefin onay işareti (ui/simge_onay): sayının yerinde, başta gizli.
            var onay = UiAraclari.Ac("Onay", simgeKoku);
            onay.anchorMin = new Vector2(0.24f, -0.30f);
            onay.anchorMax = new Vector2(0.76f, 0.22f);
            if (UiSusu.Simge(onay, tema, UiAnahtarlari.SimgeOnay) != null)
            {
                simge._onay = onay.gameObject;
            }

            onay.gameObject.SetActive(false);
            return simge;
        }

        /// <summary>Kalan adedi yazar; biten hedefte sayının yerini onay işareti alır. Bilinmeyen adet (null) yazılmaz.</summary>
        internal void Yaz(int? adet, UiTema tema)
        {
            if (!adet.HasValue)
            {
                _sayi.text = string.Empty;
                return;
            }

            int kalan = adet.Value;
            if (kalan == GosterilenSayi)
            {
                return;
            }

            GosterilenSayi = kalan;
            _sayi.text = kalan.ToString(CultureInfo.InvariantCulture);
            _sayi.color = kalan == 0 ? tema.Olumlu : tema.Metin;
            if (_onay != null)
            {
                _onay.SetActive(kalan == 0);
                _sayi.enabled = kalan != 0;
            }
        }

        /// <summary>Uçan öğe indi: simge kısa bir süre büyür.</summary>
        internal void Vurgula() => _vurgu = VurguSuresi;

        private void Update()
        {
            if (_vurgu <= 0f || SimgeKoku == null)
            {
                return;
            }

            _vurgu = Mathf.Max(0f, _vurgu - Time.deltaTime);
            float t = _vurgu / VurguSuresi;
            float olcek = 1f + ((VurguOlcegi - 1f) * Mathf.Sin(t * Mathf.PI));
            SimgeKoku.localScale = new Vector3(olcek, olcek, 1f);
        }
    }
}
