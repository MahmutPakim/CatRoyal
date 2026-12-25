using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Kralın yardım çağrısı: içinde yalnız hedefin simgesi olan konuşma balonu. Ne yapılacağını yazısız anlatır.
    /// </summary>
    public sealed class KonusmaBalonu : MonoBehaviour
    {
        private const float Belirme = 0.28f;
        private const float Sonme = 0.16f;

        private RectTransform _kok;
        private Image _simge;
        private TMP_Text _unlem;
        private float _gecen;
        private float _sure;
        private bool _icerikVar;
        private float _yon = 1f;

        public bool Gorunur => gameObject.activeSelf;

        /// <param name="solda">Balon kralın solunda durur: kuyruk sağ alta bakar, içerik ters çevrilmez.</param>
        public static KonusmaBalonu Kur(RectTransform sahne, UiTema tema, bool solda = false)
        {
            var kok = UiAraclari.Ac("Balon", sahne);
            kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0f);

            // Balonun kuyruğu sol alt köşededir; oradan büyür.
            kok.pivot = new Vector2(0.09f, 0.03f);
            kok.sizeDelta = new Vector2(214f, 190f);
            var balon = kok.gameObject.AddComponent<KonusmaBalonu>();
            balon._kok = kok;
            var resim = kok.gameObject.AddComponent<Image>();
            resim.sprite = tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/balon");
            resim.color = resim.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.92f);
            resim.raycastTarget = false;

            var simge = UiAraclari.Ac("Simge", kok);
            simge.anchorMin = new Vector2(0.17f, 0.30f);
            simge.anchorMax = new Vector2(0.69f, 0.88f);
            balon._simge = simge.gameObject.AddComponent<Image>();
            balon._simge.preserveAspect = true;
            balon._simge.raycastTarget = false;

            var unlem = UiAraclari.Ac("Unlem", kok);
            unlem.anchorMin = new Vector2(0.66f, 0.27f);
            unlem.anchorMax = new Vector2(0.90f, 0.90f);
            var yazi = unlem.gameObject.AddComponent<TextMeshProUGUI>();
            tema.Yazdir(yazi, 104f, new Color(0.95f, 0.26f, 0.30f));
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.overflowMode = TextOverflowModes.Overflow;
            yazi.fontStyle = FontStyles.Bold;
            yazi.raycastTarget = false;
            yazi.text = "!";
            balon._unlem = yazi;
            if (solda)
            {
                balon._yon = -1f;
                simge.anchorMin = new Vector2(0.33f, 0.30f);
                simge.anchorMax = new Vector2(0.85f, 0.88f);
                unlem.anchorMin = new Vector2(0.11f, 0.27f);
                unlem.anchorMax = new Vector2(0.35f, 0.90f);
                simge.localScale = new Vector3(-1f, 1f, 1f);
            }

            kok.gameObject.SetActive(false);
            return balon;
        }

        public void Icerik(Sprite sprite, Color renk)
        {
            _simge.sprite = sprite;
            _simge.color = renk;
            _simge.enabled = sprite != null;
            _icerikVar = sprite != null;
        }

        public void Goster(float sure)
        {
            if (!_icerikVar)
            {
                return;
            }

            if (gameObject.activeSelf && _gecen < _sure - Sonme)
            {
                // Zaten açık: kapanıp yeniden açılmaz, süresi uzar.
                _sure = Mathf.Max(_sure, _gecen + Mathf.Max(0.6f, sure));
                return;
            }

            _sure = Mathf.Max(0.6f, sure);
            _gecen = 0f;
            _kok.localScale = Vector3.zero;
            gameObject.SetActive(true);
        }

        public void Gizle() => _gecen = Mathf.Max(_gecen, _sure - Sonme);

        /// <summary>Balonu ucuna koyar ve bir kare oynatır.</summary>
        internal void Yerlestir(Vector2 uc, float dt)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            _gecen += dt;
            if (_gecen >= _sure)
            {
                gameObject.SetActive(false);
                return;
            }

            float olcek = 1f;
            if (_gecen < Belirme)
            {
                float o = (_gecen / Belirme) - 1f;
                olcek = 1f + (2.9f * o * o * o) + (1.9f * o * o);
            }
            else if (_gecen > _sure - Sonme)
            {
                olcek = Mathf.Clamp01((_sure - _gecen) / Sonme);
            }

            float nefes = Mathf.Sin(_gecen * 5.2f);
            _kok.anchoredPosition = uc + new Vector2(0f, nefes * 5f);
            _kok.localRotation = Quaternion.Euler(0f, 0f, nefes * 1.6f);
            _kok.localScale = new Vector3(_yon * olcek * (1f + (0.012f * nefes)), olcek * (1f - (0.012f * nefes)), 1f);
            float vur = 1f + (0.16f * Mathf.Abs(Mathf.Sin(_gecen * 7f)));
            _unlem.rectTransform.localScale = new Vector3(_yon * vur, vur, 1f);
        }
    }
}
