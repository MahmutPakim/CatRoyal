using System;
using System.Globalization;
using CatRoyal.Cekirdek.Meta;
using TMPro;
using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Can sayacı (GDD 9.1.4): kalbin üstünde can sayısı, hapında bir sonraki cana kalan süre ya da "Dolu". Sınırsız
    /// canda sayı yerine sonsuz işareti ve sınırsızlığın kalan süresi görünür. Ana ekran, bölüm öncesi ekranı ve oyun
    /// göstergesi aynı sayacı kullanır.
    /// </summary>
    public sealed class CanSayaci
    {
        private const string SinirsizIsareti = "∞";

        private readonly TMP_Text _sayi;
        private readonly TMP_Text _sure;
        private long _yazilan = long.MinValue;

        private CanSayaci(RectTransform alan, TMP_Text sayi, TMP_Text sure)
        {
            Alan = alan;
            _sayi = sayi;
            _sure = sure;
        }

        /// <summary>Sayacın hapı.</summary>
        public RectTransform Alan { get; }

        /// <summary>Kalbin üstündeki yazı.</summary>
        public string SayiMetni => _sayi.text;

        /// <summary>Haptaki yazı.</summary>
        public string SureMetni => _sure.text;

        /// <summary>Alanı can sayacı yapar.</summary>
        public static CanSayaci Kur(RectTransform alan, UiTema tema)
        {
            var sure = UiSusu.Sayac(alan, tema, UiAnahtarlari.SimgeKalp, tema.Olumsuz);
            // Kalp geniştir; süre onun sağında kalan yere ortalanır.
            ((RectTransform)sure.transform).anchorMin = new Vector2(0.33f, 0.08f);
            ((RectTransform)sure.transform).anchorMax = new Vector2(0.97f, 0.92f);
            sure.fontSizeMax = tema.GovdeBoyutu * 0.88f;
            var yazi = UiAraclari.Ac("Sayi", alan.Find("Simge"));
            // Kalbin görsel ortası kutusunun ortasından biraz yukarıdadır (sivri ucu altta).
            yazi.anchorMin = new Vector2(0.14f, 0.22f);
            yazi.anchorMax = new Vector2(0.86f, 0.88f);
            var sayi = yazi.gameObject.AddComponent<TextMeshProUGUI>();
            tema.Yazdir(sayi, tema.BaslikBoyutu, tema.Metin);
            sayi.alignment = TextAlignmentOptions.Center;
            sayi.textWrappingMode = TextWrappingModes.NoWrap;
            sayi.enableAutoSizing = true;
            sayi.fontSizeMin = 18f;
            sayi.fontSizeMax = tema.BaslikBoyutu;
            sayi.raycastTarget = false;
            UiSusu.Kenarla(sayi, 0.22f);
            return new CanSayaci(alan, sayi, sure);
        }

        /// <summary>Sayacı yazar; değer değişmediyse hiçbir şey yapmaz (her karede çağrılabilir).</summary>
        public void Yaz(CanSistemi can, DateTime simdi)
        {
            bool sinirsiz = can.SinirsizAktif(simdi);
            int mevcut = can.Mevcut(simdi);
            var kalan = sinirsiz ? can.SinirsizKalan(simdi) : can.SonrakiCanaKalan(simdi);
            long saniye = kalan.HasValue ? (long)kalan.Value.TotalSeconds : -1L;
            long deger = ((sinirsiz ? -1L : mevcut) * 100_000_000L) + saniye;
            if (deger == _yazilan)
            {
                return;
            }

            _yazilan = deger;
            _sayi.text = sinirsiz ? SinirsizIsareti : mevcut.ToString(CultureInfo.InvariantCulture);
            _sure.text = kalan.HasValue ? Sure(kalan.Value) : Metinler.Al("can.dolu");
        }

        private static string Sure(TimeSpan sure) => sure.TotalHours >= 1
            ? Metinler.Al("can.sure_saat", (int)sure.TotalHours, sure.Minutes, sure.Seconds)
            : Metinler.Al("can.sure", sure.Minutes, sure.Seconds);
    }
}
