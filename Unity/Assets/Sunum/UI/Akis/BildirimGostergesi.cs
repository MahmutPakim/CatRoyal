using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>
    /// Kökün kısa bildirimini (<see cref="OyunKoku.GecerliBildirim"/>: can yok, paket kurulamadı, mini oyun sonucu…)
    /// bildirim katmanında, ekranın üst kısmında gösterir. Kural yoktur; süreyi kök tutar. Eski OnGUI arayüzünün
    /// bildirim satırının yerine geçer.
    /// </summary>
    public sealed class BildirimGostergesi : MonoBehaviour
    {
        private OyunKoku _koku;
        private GameObject _kutu;
        private TMP_Text _yazi;

        /// <summary>Şu an gösterilen bildirim; yoksa null (testler okur).</summary>
        public string Gosterilen => _kutu != null && _kutu.activeSelf ? _yazi.text : null;

        internal static BildirimGostergesi Kur(OyunKoku koku)
        {
            var gosterge = koku.gameObject.GetComponent<BildirimGostergesi>() ?? koku.gameObject.AddComponent<BildirimGostergesi>();
            gosterge.Hazirla(koku);
            return gosterge;
        }

        private void Hazirla(OyunKoku koku)
        {
            _koku = koku;
            if (_kutu != null)
            {
                return;
            }

            var yonetici = koku.Ekranlar;
            var tema = yonetici.Tema;

            _kutu = new GameObject("Bildirim", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)_kutu.transform;
            rt.SetParent(yonetici.Katman(UiKatmani.Bildirim), false);
            rt.anchorMin = new Vector2(0.08f, 0.78f);
            rt.anchorMax = new Vector2(0.92f, 0.86f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var arkaplan = _kutu.GetComponent<Image>();
            arkaplan.color = tema.BildirimArkaplani;
            arkaplan.raycastTarget = false;

            _yazi = ArayuzYapisi.Yazi(rt, "Metin", tema, tema.GovdeBoyutu, tema.Metin);
            _yazi.alignment = TextAlignmentOptions.Center;
            _yazi.raycastTarget = false;
            var yaziRt = _yazi.rectTransform;
            yaziRt.anchorMin = Vector2.zero;
            yaziRt.anchorMax = Vector2.one;
            yaziRt.offsetMin = new Vector2(tema.KenarBoslugu, 0f);
            yaziRt.offsetMax = new Vector2(-tema.KenarBoslugu, 0f);

            _kutu.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_kutu == null || _koku == null)
            {
                return;
            }

            string bildirim = _koku.GecerliBildirim;
            if (bildirim == null)
            {
                if (_kutu.activeSelf) _kutu.SetActive(false);
                return;
            }

            if (_yazi.text != bildirim) _yazi.text = bildirim;
            if (!_kutu.activeSelf) _kutu.SetActive(true);
        }
    }
}
