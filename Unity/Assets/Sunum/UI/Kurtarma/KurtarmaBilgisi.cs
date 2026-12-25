using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Cati;
using UnityEngine;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>Kurtarma sahnelerinin oyuncuya söylediği cümleler ve hedeflerinin simgesi (GDD 10.2).</summary>
    public static class KurtarmaBilgisi
    {
        /// <summary>Bölüm kartındaki "ne yapacaksın" cümlesi.</summary>
        public static string Gorev(string sahne)
        {
            switch (sahne)
            {
                case KurtarmaSahneleri.Yumak: return Metinler.Al("kurtarma.gorev.yumak");
                case KurtarmaSahneleri.Darphane: return Metinler.Al("kurtarma.gorev.darphane");
                case KurtarmaSahneleri.Bal: return Metinler.Al("kurtarma.gorev.bal");
                case KurtarmaSahneleri.Pelikan: return Metinler.Al("kurtarma.gorev.pelikan");
                default: return Metinler.Al("kurtarma.gorev.zindan");
            }
        }

        /// <summary>Kayıp ekranının başlığı: krala ne olduğu.</summary>
        public static string Kayip(string sahne)
        {
            switch (sahne)
            {
                case KurtarmaSahneleri.Yumak: return Metinler.Al("kurtarma.kayip.yumak");
                case KurtarmaSahneleri.Darphane: return Metinler.Al("kurtarma.kayip.darphane");
                case KurtarmaSahneleri.Bal: return Metinler.Al("kurtarma.kayip.bal");
                case KurtarmaSahneleri.Pelikan: return Metinler.Al("kurtarma.kayip.pelikan");
                default: return Metinler.Al("kurtarma.kayip.zindan");
            }
        }

        /// <summary>
        /// Hedefin simgesi yerine geçen sahne görseli; hedefin kendi simgesi yeterliyse null. Zindanda hedef tahtadaki
        /// zincirlerdir, simgesi asma kilittir.
        /// </summary>
        public static Sprite HedefResmi(BolumVerisi bolum, UiTema tema) =>
            bolum?.Tehlike != null && bolum.Tehlike.Sahne == KurtarmaSahneleri.Zindan
                ? tema.Gorsel(KurtarmaKatmanlari.Klasor + KurtarmaSahneleri.Zindan + "/kilit")
                : null;
    }
}
