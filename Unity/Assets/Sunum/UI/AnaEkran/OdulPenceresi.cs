using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Kazanılan ödülün gösterildiği pencere: dönen ışıkta hediye kutusu (ya da sandık), konfeti ve sırayla fırlayan
    /// ödüller. Ödül pencere açılmadan verilmiştir; "Topla" yalnız kapatır, sonra para ve yıldızlar sayaçlarına uçar.
    /// </summary>
    public sealed class OdulPenceresi : UiPencere
    {
        private OdulPaketi _odul;
        private string _baslik;
        private string _kutu;
        private RectTransform _isik;
        private RectTransform _kutuAlani;
        private ParcaYagmuru _konfeti;
        private float _saat;

        public override bool DisinaDokununcaKapanir => true;

        internal void Hazirla(OdulPaketi odul, string baslik, string kutu)
        {
            _odul = odul;
            _baslik = baslik;
            _kutu = kutu;
        }

        /// <summary>İçerik ödüle bağlıdır; <see cref="Hazirla"/>'dan sonra, gösterilince kurulur.</summary>
        protected override void Gosterildi()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var orta = new Vector2(0.5f, 0.5f);

            // Ödül öne çıksın: arkadaki sahne olağan karartmadan daha koyudur.
            var fon = AnaParcalar.Kutu(Icerik, "Fon", orta, Vector2.zero, new Vector2(4000f, 5000f));
            var fonResmi = fon.gameObject.AddComponent<Image>();
            fonResmi.color = new Color(0.05f, 0.01f, 0.10f, 0.55f);
            fonResmi.raycastTarget = false;
            _isik = AnaParcalar.Kutu(Icerik, "Isik", orta, new Vector2(0f, 250f), new Vector2(1300f, 1300f));
            AnaParcalar.Resim(_isik, SunumDokulari.Isinlar);

            var baslikAlani = AnaParcalar.Kutu(Icerik, "BaslikAlani", orta, new Vector2(0f, 640f), new Vector2(860f, 170f));
            baslikAlani.gameObject.AddComponent<VerticalLayoutGroup>();
            UiSusu.SeritBaslik(baslikAlani, tema, "Baslik", 170f, 10f).text = _baslik;

            _kutuAlani = AnaParcalar.Kutu(Icerik, "Kutu", orta, new Vector2(0f, 60f), new Vector2(430f, 430f), new Vector2(0.5f, 0f));
            AnaParcalar.Resim(_kutuAlani, tema.Gorsel(_kutu));

            var oduller = AnaParcalar.Kutu(Icerik, "Oduller", orta, new Vector2(0f, -130f), new Vector2(980f, 280f));
            int sayi = Mathf.Max(1, OdulGorseli.Kalemler(_odul).Count);
            float boy = Mathf.Min(210f, 940f / (sayi * 1.12f));
            var kutular = OdulGorseli.Diz(oduller, tema, _odul, boy);
            for (int i = 0; i < kutular.Count; i++)
            {
                BelirmeEfekti.Ekle(kutular[i], 0.35f + (i * 0.14f), 0.1f);
            }

            var topla = AnaParcalar.Kutu(Icerik, "ToplaAlani", orta, new Vector2(0f, -430f), new Vector2(520f, 170f));
            BelirmeEfekti.Ekle(topla, 0.5f + (kutular.Count * 0.14f), 0.4f, 0.025f);
            var dugme = AnaParcalar.Dugme(topla, "Topla", tema, DugmeTuru.Yesil, Metinler.Al("odul.topla"), tema.BaslikBoyutu * 1.1f, () => Kapat("topla"));
            ParlamaEfekti.Ekle(dugme, tema);
            _konfeti = ParcaYagmuru.KonfetiKur(Icerik);
            _saat = 0f;
            _konfeti.Patlat();
            Sesler.Cal(Sesler.Kazanma, 1.1f, 0.8f);
        }

        private void Update()
        {
            _saat += UiZaman.Delta;
            _isik.localRotation = Quaternion.Euler(0f, 0f, _saat * 18f);

            // Kutu açılırken bir kez zıplar ve esner.
            float t = Mathf.Clamp01(_saat / 0.8f);
            float ziplama = Mathf.Sin(t * Mathf.PI) * 70f;
            float esneme = 0.14f * Mathf.Exp(-5f * _saat) * Mathf.Cos(_saat * 20f);
            _kutuAlani.anchoredPosition = new Vector2(0f, 60f + ziplama);
            _kutuAlani.localScale = new Vector3(1f + esneme, 1f - esneme, 1f);
        }
    }
}
