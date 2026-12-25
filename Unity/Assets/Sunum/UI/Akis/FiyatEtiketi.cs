using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>
    /// Satın alma düğmesinin sağındaki koyu fiyat etiketi: para simgesi ve tutar. Etiket görünürken düğmenin yazısı
    /// kalan alanda ortalanır; parası yetmeyen fiyat kızarır.
    /// </summary>
    internal sealed class FiyatEtiketi
    {
        private const float Genislik = 232f;
        private const float Yukseklik = 72f;
        private const float Kenar = 40f;

        private static readonly Color YetersizRenk = new Color(1f, 0.62f, 0.58f, 1f);

        private readonly TMP_Text _dugmeYazisi;
        private readonly TMP_Text _tutar;
        private readonly GameObject _kok;
        private readonly Vector4 _asilPay;
        private readonly Color _renk;

        public FiyatEtiketi(Button dugme, UiTema tema)
        {
            _dugmeYazisi = ArayuzYapisi.DugmeYazisi(dugme);
            _asilPay = _dugmeYazisi.margin;
            _renk = tema.Metin;

            var alan = UiAraclari.Ac("Fiyat", dugme.transform);
            alan.anchorMin = alan.anchorMax = new Vector2(1f, 0.5f);
            alan.pivot = new Vector2(1f, 0.5f);
            alan.sizeDelta = new Vector2(Genislik, Yukseklik);
            alan.anchoredPosition = new Vector2(-Kenar, _asilPay.w * 0.5f);
            var zemin = alan.gameObject.AddComponent<Image>();
            tema.Boya(zemin, UiAnahtarlari.CubukYuva, tema.Arkaplan);
            zemin.raycastTarget = false;
            _kok = alan.gameObject;

            var simge = UiAraclari.Ac("Simge", alan);
            simge.anchorMin = simge.anchorMax = new Vector2(0f, 0.5f);
            simge.pivot = new Vector2(0f, 0.5f);
            simge.sizeDelta = new Vector2(66f, 66f);
            simge.anchoredPosition = new Vector2(7f, 0f);
            UiSusu.Simge(simge, tema, UiAnahtarlari.SimgePara);

            var yaziAlani = UiAraclari.Ac("Tutar", alan);
            yaziAlani.offsetMin = new Vector2(74f, 0f);
            yaziAlani.offsetMax = new Vector2(-18f, 0f);
            _tutar = GostergeParcalari.Yazi(tema, "Tutar", yaziAlani, tema.GovdeBoyutu, _renk);
            _tutar.fontStyle = FontStyles.Bold;
            UiSusu.Kenarla(_tutar, 0.22f);
        }

        /// <summary>Fiyatı yazar; fiyat yoksa etiket kalkar ve düğme yazısı yine ortaya gelir.</summary>
        public void Yaz(int? fiyat, bool yetiyor)
        {
            if (_kok.activeSelf != fiyat.HasValue)
            {
                _kok.SetActive(fiyat.HasValue);
            }

            var pay = _asilPay;
            pay.z += fiyat.HasValue ? Genislik + (Kenar * 0.5f) : 0f;
            if (_dugmeYazisi.margin != pay)
            {
                _dugmeYazisi.margin = pay;
            }

            if (fiyat.HasValue)
            {
                ArayuzYapisi.Metin(_tutar, fiyat.Value.ToString());
                _tutar.color = yetiyor ? _renk : YetersizRenk;
            }
        }
    }
}
