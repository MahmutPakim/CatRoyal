using System;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Ana sayfanın kenarındaki özellik simgesi: resim, altında durum hapı (kalan süre, ilerleme) ve rozet. Kapalı
    /// özellikte resim kararır, kilit ve açılacağı bölüm görünür (GDD 9.4.4). Ödül hazırken simge sallanır.
    /// </summary>
    internal sealed class KenarSimgesi : MonoBehaviour
    {
        private RectTransform _simgeAlani;
        private Image _simge;
        private Image _kilit;
        private TMP_Text _yazi;
        private SayiRozeti _rozet;
        private bool _hazir;
        private float _saat;

        public static KenarSimgesi Kur(RectTransform ebeveyn, UiTema tema, string ad, string simge, bool solda, float y, float gecikme, Action tikla)
        {
            var kok = AnaParcalar.Kutu(
                ebeveyn, ad, new Vector2(solda ? 0f : 1f, 1f), new Vector2(solda ? 26f : -26f, -y), new Vector2(190f, 214f));
            BelirmeEfekti.Ekle(kok, gecikme, 0.3f);
            var k = kok.gameObject.AddComponent<KenarSimgesi>();
            k._saat = gecikme * 5f;
            var dokunma = UiAraclari.Ac("Dokunma", kok);
            AnaParcalar.Dokunma(dokunma, tikla);
            k._simgeAlani = AnaParcalar.Kutu(dokunma, "Simge", new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(166f, 166f));
            k._simge = AnaParcalar.Resim(k._simgeAlani, tema.Gorsel(simge));
            k._kilit = AnaParcalar.Resim(
                AnaParcalar.Kutu(k._simgeAlani, "Kilit", new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(84f, 84f), new Vector2(0.5f, 0.5f)),
                tema.Gorsel(UiAnahtarlari.SimgeKilit));
            var hap = AnaParcalar.Kutu(dokunma, "Hap", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(186f, 58f));
            AnaParcalar.Zemin(hap, tema, UiAnahtarlari.CubukYuva, tema.Panel);
            var yazi = UiAraclari.Ac("Yazi", hap);
            yazi.offsetMin = new Vector2(12f, 4f);
            yazi.offsetMax = new Vector2(-12f, -4f);
            k._yazi = AnaParcalar.Yazi(yazi, tema, string.Empty, 32f, tema.Metin);
            k._rozet = new SayiRozeti(k._simgeAlani, tema, new Vector2(0.92f, 0.90f), Vector2.zero);
            return k;
        }

        /// <summary>Açık özellik: hapta <paramref name="metin"/>, rozette alınabilir ödül sayısı.</summary>
        public void Acik(string metin, int rozet, bool tamam = false)
        {
            _hazir = rozet > 0;
            _simge.color = Color.white;
            _kilit.enabled = false;
            _rozet.Yaz(rozet);
            _yazi.color = tamam || _hazir ? UiTema.Varsayilan.Vurgu : UiTema.Varsayilan.Metin;
            ArayuzYapisi.Metin(_yazi, metin);
        }

        public void Kilitli(int bolum)
        {
            _hazir = false;
            _simge.color = new Color(0.50f, 0.44f, 0.60f);
            _kilit.enabled = _kilit.sprite != null;
            _rozet.Yaz(0);
            _yazi.color = UiTema.Varsayilan.SolukMetin;
            ArayuzYapisi.Metin(_yazi, Metinler.Al("ana.kilit", bolum));
        }

        private void Update()
        {
            _saat += UiZaman.Delta;
            float an = _saat % 2.8f;
            float guc = _hazir ? Mathf.Clamp01(1f - (an / 0.7f)) : 0f;
            _simgeAlani.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(an * 32f) * 9f * guc);
            float olcek = 1f + (0.08f * guc) + (Mathf.Sin(_saat * 2.1f) * 0.012f);
            _simgeAlani.localScale = new Vector3(olcek, olcek, 1f);
        }
    }
}
