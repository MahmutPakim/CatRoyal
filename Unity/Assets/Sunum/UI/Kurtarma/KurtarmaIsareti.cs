using System;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Ana ekrandaki haberci (GDD 10.2.2): korkan kralın madalyonu ve kurtarma bölümüne kaç bölüm kaldığı. Bölüm
    /// yaklaştıkça hızlı titrer; sırası gelince "Yardım et!" der. Dokununca cümlesini söyler.
    /// </summary>
    public sealed class KurtarmaIsareti : MonoBehaviour
    {
        private RectTransform _madalyon;
        private RectTransform _isik;
        private Image _yuz;
        private Sprite _sakin;
        private Sprite _korkan;
        private TMP_Text _yazi;
        private int _kalan = -1;
        private float _saat;

        public static KurtarmaIsareti Kur(RectTransform ebeveyn, UiTema tema, Action<string> soyle)
        {
            var kok = UiAraclari.Ac("KurtarmaIsareti", ebeveyn);
            kok.anchorMin = kok.anchorMax = new Vector2(1f, 0.70f);
            kok.pivot = new Vector2(1f, 0.5f);
            kok.sizeDelta = new Vector2(230f, 236f);
            kok.anchoredPosition = new Vector2(-26f, 0f);
            var isaret = kok.gameObject.AddComponent<KurtarmaIsareti>();
            isaret._sakin = tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/kral_yuz");
            isaret._korkan = tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/kral_yuz_korku");

            isaret._isik = UiAraclari.Ac("Isik", kok);
            isaret._isik.anchorMin = isaret._isik.anchorMax = new Vector2(0.5f, 0.60f);
            isaret._isik.sizeDelta = new Vector2(330f, 330f);
            var isik = isaret._isik.gameObject.AddComponent<Image>();
            isik.sprite = SunumDokulari.Isinlar;
            isik.color = new Color(1f, 0.82f, 0.35f, 0.55f);
            isik.raycastTarget = false;

            isaret._madalyon = UiAraclari.Ac("Madalyon", kok);
            isaret._madalyon.anchorMin = isaret._madalyon.anchorMax = new Vector2(0.5f, 0.60f);
            isaret._madalyon.sizeDelta = new Vector2(184f, 184f);
            isaret._yuz = isaret._madalyon.gameObject.AddComponent<Image>();
            isaret._yuz.preserveAspect = true;
            var dugme = isaret._madalyon.gameObject.AddComponent<Button>();
            dugme.transition = Selectable.Transition.None;
            dugme.onClick.AddListener(() => soyle(
                isaret._kalan > 0
                    ? Metinler.Al("kurtarma.yaklasiyor_uzun", isaret._kalan)
                    : Metinler.Al("kurtarma.sirada_uzun")));

            var hap = UiAraclari.Ac("Hap", kok);
            hap.anchorMax = new Vector2(1f, 0f);
            hap.pivot = new Vector2(0.5f, 0f);
            hap.sizeDelta = new Vector2(0f, 62f);
            var zemin = hap.gameObject.AddComponent<Image>();
            tema.Boya(zemin, UiAnahtarlari.Hap, tema.Panel);
            zemin.raycastTarget = false;
            var yaziAlani = UiAraclari.Ac("Yazi", hap);
            yaziAlani.offsetMin = new Vector2(16f, 4f);
            yaziAlani.offsetMax = new Vector2(-16f, -4f);
            isaret._yazi = GostergeParcalari.Yazi(tema, "Yazi", yaziAlani, tema.KucukBoyut, tema.Vurgu);
            isaret._yazi.fontStyle = FontStyles.Bold;
            isaret._yazi.enableAutoSizing = true;
            isaret._yazi.fontSizeMin = 18f;
            isaret._yazi.fontSizeMax = tema.KucukBoyut;
            UiSusu.Kenarla(isaret._yazi, 0.2f);
            kok.gameObject.SetActive(false);
            return isaret;
        }

        /// <summary>Sıradaki bölüme göre kalan bölüm sayısını yazar; kurtarma takvimi yoksa gizlenir.</summary>
        public void Goster(BolumTanimi tanim, PaketBolumKaynagi kaynak)
        {
            var siradaki = tanim != null ? kaynak?.SiradakiKurtarma(tanim.Numara) : null;
            gameObject.SetActive(siradaki != null);
            if (siradaki == null)
            {
                return;
            }

            _kalan = siradaki.IlerlemeBolumu - tanim.Numara;
            _yuz.sprite = _kalan <= 1 ? _korkan : _sakin;
            _yazi.text = _kalan > 0 ? Metinler.Al("kurtarma.yaklasiyor", _kalan) : Metinler.Al("kurtarma.sirada");
            _isik.gameObject.SetActive(_kalan == 0);
        }

        private void Update()
        {
            _saat += UiZaman.Delta;

            // Aralıklarla sallanır: sırası gelince daha sık ve daha güçlü.
            float donem = _kalan == 0 ? 1.5f : 3.4f;
            float an = _saat % donem;
            float guc = Mathf.Clamp01(1f - (an / 0.7f)) * (_kalan == 0 ? 1f : 0.5f);
            _madalyon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(an * 34f) * 9f * guc);
            float olcek = 1f + (0.07f * guc) + (Mathf.Sin(_saat * 2.4f) * 0.015f);
            _madalyon.localScale = new Vector3(olcek, olcek, 1f);
            _isik.localRotation = Quaternion.Euler(0f, 0f, _saat * 22f);
        }
    }
}
