using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Sunum.Cati;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>
    /// Bölüm tanımının içerik durumunun arayüz metni (ekranlar kullanabilir): "yeni bölümler yakında", "bölümler
    /// indiriliyor", kurtarma bölümü. Kural değildir; yalnız <see cref="BolumTanimi"/>'ni okur.
    /// </summary>
    public static class IcerikMetinleri
    {
        /// <summary>Bölüm oynanamıyorsa nedeni; oynanabiliyorsa null.</summary>
        public static string Engel(BolumTanimi tanim)
        {
            if (tanim == null)
            {
                return null;
            }

            switch (tanim.Erisim)
            {
                case BolumErisimi.Yayimlanmadi: return Metinler.Al("icerik.yeni_bolumler_yakinda");
                case BolumErisimi.PaketBekleniyor: return Metinler.Al("icerik.paket_iniyor");
            }

            return tanim.Veri == null && tanim.MiniOyun == null ? Metinler.Al("icerik.paket_iniyor") : null;
        }

        /// <summary>Bonus bölümü ise rozet metni (S1-32); değilse null.</summary>
        public static string Bonus(BolumTanimi tanim, BonusIsareti isaret) =>
            isaret != null && isaret.Mi(tanim) ? Metinler.Al("icerik.bonus_bolumu") : null;

        /// <summary>Bölümün türünü belirten kısa ek (kurtarma bölümü, mini oyun); olağan bölümde null.</summary>
        public static string Tur(BolumTanimi tanim)
        {
            if (tanim == null || tanim.Kurtarma != KurtarmaBolumuDurumu.KurtarmaBolumu)
            {
                return null;
            }

            return Metinler.Al(tanim.MiniOyun != null ? "icerik.kurtarma_mini_oyun" : "icerik.kurtarma_bolumu");
        }
    }
}
