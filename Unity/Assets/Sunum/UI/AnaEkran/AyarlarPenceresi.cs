using System;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>Ayarlar: müzik, ses ve titreşim anahtarları; altta sürüm.</summary>
    public sealed class AyarlarPenceresi : UiPencere
    {
        public override bool DisinaDokununcaKapanir => true;

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var panel = AnaParcalar.Kutu(Icerik, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 830f));
            AnaParcalar.Zemin(panel, tema, UiAnahtarlari.Panel, tema.Panel, dokunmaTutar: true);
            PencereParcalari.Baslik(panel, tema, Metinler.Al("ayar.baslik"));
            PencereParcalari.KapatDugmesi(panel, tema, () => Kapat("kapat"));

            Satir(panel, tema, 0, "Muzik", UiAnahtarlari.SimgeMuzik, "ayar.muzik", () => AnaEkranArayuzu.Muzik, d =>
            {
                AnaEkranArayuzu.Muzik = d;
                AnaEkranArayuzu.SesiUygula();
            });
            Satir(panel, tema, 1, "Ses", UiAnahtarlari.SimgeSes, "ayar.ses", () => AnaEkranArayuzu.Ses, d =>
            {
                AnaEkranArayuzu.Ses = d;
                AnaEkranArayuzu.SesiUygula();
            });
            Satir(panel, tema, 2, "Titresim", UiAnahtarlari.SimgeTitresim, "ayar.titresim", () => AnaEkranArayuzu.Titresim, d =>
                AnaEkranArayuzu.Titresim = d);

            var surum = AnaParcalar.Kutu(panel, "Surum", new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(700f, 44f));
            AnaParcalar.Yazi(surum, tema, Metinler.Al("ayar.surum", Application.version), tema.KucukBoyut * 0.9f, tema.SolukMetin);
        }

        private static void Satir(
            RectTransform panel, UiTema tema, int sira, string ad, string simge, string metin, Func<bool> oku, Action<bool> yaz)
        {
            var satir = AnaParcalar.Kutu(panel, ad, new Vector2(0.5f, 1f), new Vector2(0f, -140f - (sira * 184f)), new Vector2(760f, 164f));
            AnaParcalar.Zemin(satir, tema, UiAnahtarlari.IcKutu, AnaParcalar.IcRenk);
            UiSusu.Simge(AnaParcalar.Kutu(satir, "Simge", new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(110f, 110f)), tema, simge);
            var yazi = AnaParcalar.Alan(satir, "Etiket", 0.23f, 0.1f, 0.66f, 0.9f);
            AnaParcalar.Yazi(yazi, tema, Metinler.Al(metin), tema.GovdeBoyutu * 1.1f, tema.Metin, TextAlignmentOptions.MidlineLeft);
            var alan = AnaParcalar.Kutu(satir, "AnahtarAlani", new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(210f, 104f));
            Anahtar.Kur(alan, tema, oku, yaz);
        }

        /// <summary>Kayan düğmeli açık/kapalı anahtarı.</summary>
        private sealed class Anahtar : MonoBehaviour
        {
            private static readonly Color AcikRenk = new Color(0.33f, 0.80f, 0.30f);
            private static readonly Color KapaliRenk = new Color(0.45f, 0.40f, 0.52f);

            private Func<bool> _oku;
            private Image _dolgu;
            private RectTransform _topuz;
            private TMP_Text _yazi;
            private float _yer;

            public static void Kur(RectTransform alan, UiTema tema, Func<bool> oku, Action<bool> yaz)
            {
                AnaParcalar.Zemin(alan, tema, UiAnahtarlari.CubukYuva, tema.Arkaplan);
                var a = alan.gameObject.AddComponent<Anahtar>();
                a._oku = oku;
                var dolgu = UiAraclari.Ac("Dolgu", alan);
                dolgu.offsetMin = new Vector2(12f, 12f);
                dolgu.offsetMax = new Vector2(-12f, -12f);
                a._dolgu = AnaParcalar.Zemin(dolgu, tema, UiAnahtarlari.Rozet, tema.Dugme);
                a._yazi = AnaParcalar.Yazi(UiAraclari.Ac("Yazi", alan), tema, string.Empty, 32f, Color.white);
                a._topuz = AnaParcalar.Kutu(alan, "Topuz", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(98f, 98f));
                AnaParcalar.Resim(a._topuz, tema.Gorsel(UiAnahtarlari.YuvarlakDugme));
                a._yer = oku() ? 1f : 0f;
                AnaParcalar.Dokunma(alan, () =>
                {
                    yaz(!oku());
                    Sesler.Cal(Sesler.Tik);
                });
                a.Ciz();
            }

            private void Update()
            {
                _yer = Mathf.MoveTowards(_yer, _oku() ? 1f : 0f, UiZaman.Delta * 7f);
                Ciz();
            }

            private void Ciz()
            {
                float o = Mathf.SmoothStep(0f, 1f, _yer);
                bool acik = _yer >= 0.5f;
                _topuz.anchoredPosition = new Vector2(Mathf.Lerp(-54f, 54f, o), 0f);
                _dolgu.color = Color.Lerp(KapaliRenk, AcikRenk, o);
                ArayuzYapisi.Metin(_yazi, Metinler.Al(acik ? "ayar.acik" : "ayar.kapali"));
                _yazi.rectTransform.offsetMin = new Vector2(acik ? 16f : 98f, 8f);
                _yazi.rectTransform.offsetMax = new Vector2(acik ? -98f : -16f, -8f);
            }
        }
    }
}
