using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Tehlike göstergesi: tehlikenin simgesi krala doğru kayar, arkasında kalan yol yeşilden kırmızıya döner. Kral
    /// ucunda durur; tehlike yaklaştıkça yüzü değişir ve titrer.
    /// </summary>
    public sealed class TehlikeSeridi : MonoBehaviour
    {
        private static readonly Color Uzak = new Color(0.45f, 0.86f, 0.36f);
        private static readonly Color OrtaRenk = new Color(1f, 0.78f, 0.20f);
        private static readonly Color Yakin = new Color(0.98f, 0.26f, 0.24f);

        private const float Pay = 46f;

        private RectTransform _yol;
        private RectTransform _dolgu;
        private Image _dolguResmi;
        private Image _parilti;
        private RectTransform _simge;
        private Image _simgeResmi;
        private RectTransform _yuz;
        private Image _yuzResmi;
        private Sprite _sakin, _korkmus;
        private float _saat;
        private float _tepme;

        public static TehlikeSeridi Kur(RectTransform alan, UiTema tema)
        {
            var s = alan.gameObject.AddComponent<TehlikeSeridi>();
            var yuva = UiAraclari.Ac("Yuva", alan);
            yuva.anchorMin = new Vector2(0f, 0.5f);
            yuva.anchorMax = new Vector2(1f, 0.5f);
            yuva.sizeDelta = new Vector2(0f, 52f);
            var yuvaResmi = yuva.gameObject.AddComponent<Image>();
            tema.Boya(yuvaResmi, UiAnahtarlari.CubukYuva, tema.Arkaplan);
            yuvaResmi.raycastTarget = false;

            var ic = UiAraclari.Ac("Ic", yuva);
            ic.offsetMin = new Vector2(8f, 8f);
            ic.offsetMax = new Vector2(-8f, -8f);
            s._yol = ic;
            s._dolgu = UiAraclari.Ac("Dolgu", ic);
            s._dolgu.anchorMax = new Vector2(0f, 1f);
            s._dolguResmi = s._dolgu.gameObject.AddComponent<Image>();
            tema.Boya(s._dolguResmi, UiAnahtarlari.CubukDolgu, Color.white);
            s._dolguResmi.raycastTarget = false;

            s._yuz = UiAraclari.Ac("KralYuzu", alan);
            s._yuz.anchorMin = s._yuz.anchorMax = new Vector2(1f, 0.5f);
            s._yuz.sizeDelta = new Vector2(150f, 173f);
            s._yuz.anchoredPosition = new Vector2(-34f, 18f);
            s._yuzResmi = s._yuz.gameObject.AddComponent<Image>();
            s._sakin = tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/kral_yuz");
            s._korkmus = tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/kral_yuz_korku");
            s._yuzResmi.sprite = s._sakin;
            s._yuzResmi.enabled = s._sakin != null;
            s._yuzResmi.preserveAspect = true;
            s._yuzResmi.raycastTarget = false;

            var parilti = UiAraclari.Ac("Parilti", alan);
            parilti.anchorMin = parilti.anchorMax = new Vector2(0f, 0.5f);
            parilti.sizeDelta = new Vector2(170f, 170f);
            s._parilti = parilti.gameObject.AddComponent<Image>();
            s._parilti.sprite = SunumDokulari.YumusakNokta;
            s._parilti.raycastTarget = false;

            s._simge = UiAraclari.Ac("Tehlike", alan);
            s._simge.anchorMin = s._simge.anchorMax = new Vector2(0f, 0.5f);
            s._simge.sizeDelta = new Vector2(112f, 112f);
            s._simgeResmi = s._simge.gameObject.AddComponent<Image>();
            s._simgeResmi.preserveAspect = true;
            s._simgeResmi.raycastTarget = false;
            return s;
        }

        public void SimgeyiAyarla(Sprite sprite)
        {
            _simgeResmi.sprite = sprite;
            _simgeResmi.enabled = sprite != null;
            _tepme = 0f;
        }

        /// <summary>Tehlike geri itildi: simge geri sıçrar.</summary>
        public void Itildi(float guc) => _tepme = Mathf.Min(1f, _tepme + guc);

        public void Ciz(float d, float dt)
        {
            _saat += dt;
            _tepme *= Mathf.Exp(-dt * 6f);
            float en = ((RectTransform)transform).rect.width;
            float x = Mathf.Lerp(Pay, en - (Pay * 2.6f), d) - (16f * _tepme);
            var renk = d < 0.5f ? Color.Lerp(Uzak, OrtaRenk, d * 2f) : Color.Lerp(OrtaRenk, Yakin, (d - 0.5f) * 2f);
            _dolguResmi.color = renk;
            _dolgu.anchorMax = new Vector2(Mathf.Clamp(x / Mathf.Max(1f, en), 0.08f, 1f), 1f);

            float korku = Mathf.InverseLerp(0.45f, 1f, d);
            float titre = korku * Mathf.Sin(_saat * 41f);
            _simge.anchoredPosition = new Vector2(x, 4f + (Mathf.Sin(_saat * 3.4f) * 3f));
            float olcek = 1f + (0.10f * korku * Mathf.Abs(Mathf.Sin(_saat * 5f))) + (0.18f * _tepme);
            _simge.localScale = new Vector3(olcek, olcek, 1f);
            _simge.localRotation = Quaternion.Euler(0f, 0f, (Mathf.Sin(_saat * 2.6f) * 5f) + (14f * _tepme));
            _parilti.rectTransform.anchoredPosition = _simge.anchoredPosition;
            renk.a = 0.35f + (0.35f * korku * (0.5f + (0.5f * Mathf.Sin(_saat * 9f))));
            _parilti.color = renk;

            var yuz = d > 0.45f && _korkmus != null ? _korkmus : _sakin;
            if (_yuzResmi.sprite != yuz)
            {
                _yuzResmi.sprite = yuz;
            }

            _yuz.anchoredPosition = new Vector2(-34f + (titre * 4f), 18f);
            float yuzOlcek = 1f + (0.05f * korku * Mathf.Sin(_saat * 8f));
            _yuz.localScale = new Vector3(yuzOlcek, yuzOlcek, 1f);
        }
    }
}
