using System;
using System.Collections.Generic;
using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Bir kurtarma sahnesinin çizilmiş katmanları: <c>Gorseller/kurtarma/&lt;sahne&gt;/&lt;ad&gt;.png</c> ve hangi katmanın
    /// nerede durduğunu söyleyen <c>yerlesim.json</c> (üreten: <c>Araclar/SahneUret</c>). Sahne 1440 x 1200 tuval
    /// birimidir: x sahnenin ortasından, y altından ölçülür.
    /// </summary>
    public sealed class KurtarmaKatmanlari
    {
        public const string Klasor = "kurtarma/";

        [Serializable]
        private sealed class ParcaKaydi
        {
            public string ad;
            public float x, y, en, boy;
        }

        [Serializable]
        private sealed class Kayit
        {
            public ParcaKaydi[] parcalar;
        }

        private readonly string _yol;
        private readonly UiTema _tema;
        private readonly Dictionary<string, Rect> _yerler = new Dictionary<string, Rect>(StringComparer.Ordinal);

        /// <param name="sahne">Katmanların alt klasörü.</param>
        /// <param name="tema">Görsellerin kaynağı.</param>
        /// <param name="klasor">Aynı biçimde çizilmiş başka bir sahne takımının klasörü (saray odası).</param>
        public KurtarmaKatmanlari(string sahne, UiTema tema, string klasor = Klasor)
        {
            _yol = klasor + sahne + "/";
            _tema = tema;
            var metin = Resources.Load<TextAsset>("Gorseller/" + _yol + "yerlesim");
            var kayit = metin != null ? JsonUtility.FromJson<Kayit>(metin.text) : null;
            if (kayit?.parcalar == null)
            {
                Debug.LogWarning("CatRoyal: '" + _yol + "' sahnesinin yerlesim.json dosyası yok; Araclar/SahneUret üretir.");
                return;
            }

            foreach (var p in kayit.parcalar)
            {
                _yerler[p.ad] = new Rect(p.x - (p.en * 0.5f), p.y - (p.boy * 0.5f), p.en, p.boy);
            }
        }

        /// <summary>Katman çizilmiş mi?</summary>
        public bool Var(string ad) => _yerler.ContainsKey(ad);

        /// <summary>Katmanın görseli; yoksa null.</summary>
        public Sprite Gorsel(string ad) => _tema.Gorsel(_yol + ad);

        /// <summary>Katmanın sahnedeki dinlenme yeri (sol alt köşe ve boyut).</summary>
        public Rect Yer(string ad) => _yerler.TryGetValue(ad, out var yer) ? yer : new Rect(0f, 0f, 100f, 100f);

        /// <summary>
        /// Katmanı dinlenme yerinde kurar. <paramref name="eksen"/>: katmanın içindeki dönme ve ölçekleme noktası (0-1;
        /// sol alt 0,0). Görseli yoksa resim gizli kalır; sahne yine çalışır.
        /// </summary>
        public Image Kur(RectTransform ebeveyn, string ad, Vector2? eksen = null)
        {
            var yer = Yer(ad);
            var alan = UiAraclari.Ac(ad, ebeveyn);
            alan.anchorMin = alan.anchorMax = new Vector2(0.5f, 0f);
            alan.pivot = eksen ?? new Vector2(0.5f, 0.5f);
            alan.sizeDelta = yer.size;
            alan.anchoredPosition = yer.position + Vector2.Scale(yer.size, alan.pivot);
            var resim = alan.gameObject.AddComponent<Image>();
            resim.sprite = Gorsel(ad);
            resim.enabled = resim.sprite != null;
            resim.raycastTarget = false;
            return resim;
        }
    }
}
