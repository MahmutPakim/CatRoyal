using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Eslesme;
using CatRoyal.Cekirdek.Model;

namespace CatRoyal.Cekirdek.Dinamik
{
    /// <summary>
    /// Olası hamleler arasından hedefe en çok yarayanı bulur (GDD 5.8.2, 10.2). Kaba bir değerdir: hamlenin yalnız ilk
    /// patlaması sayılır, düşme ve kaskad hesaba katılmaz. Kurtarma bölümünün ipucusu ve bölüm botu kullanır.
    /// </summary>
    public static class HedefIpucusu
    {
        /// <summary>Özel taş kullanmanın değeri: üç hedef öğesine değen eşleşme onu geçer.</summary>
        private const double OzelDegeri = 4;
        private const double HucreDegeri = 0.4;
        private const double HedefDegeri = 2;

        /// <summary>Hedefe en çok yarayan olası hamle; eşitlikte ilk bulunan. Olası hamle yoksa null.</summary>
        public static OlasiHamle? Bul(BolumOturumu oturum)
        {
            OlasiHamle? secilen = null;
            double enIyi = double.MinValue;
            foreach (var hamle in OlasiHamleBulucu.Bul(oturum.Baglam.Tahta))
            {
                double deger = Deger(oturum, hamle);
                if (deger > enIyi)
                {
                    enIyi = deger;
                    secilen = hamle;
                }
            }

            return secilen;
        }

        /// <summary>Hamlenin kaba değeri. Tahta değişmez: denenen kaydırma geri alınır.</summary>
        public static double Deger(BolumOturumu oturum, OlasiHamle hamle)
        {
            if (hamle.Tur != OlasiHamleTuru.Eslesme)
            {
                return OzelDegeri;
            }

            var tahta = oturum.Baglam.Tahta;
            var a = tahta[hamle.Cikilan];
            var b = tahta[hamle.Gidilen];
            (a.Tas, b.Tas) = (b.Tas, a.Tas);
            try
            {
                double deger = 0;
                var gorulen = new HashSet<Konum>();
                foreach (var hucre in EslesmeBulucu.Bul(tahta, oturum.Baglam.Bayraklar, new[] { hamle.Cikilan, hamle.Gidilen }).SelectMany(g => g.TumHucreler))
                {
                    deger += HucreDegeri;
                    if (oturum.Hedefler.HedefOgesiMi(tahta, hucre) && gorulen.Add(hucre))
                    {
                        deger += HedefDegeri;
                    }

                    foreach (var komsu in new[] { hucre.Sag, hucre.Asagi, hucre.Sol, hucre.Yukari })
                    {
                        if (tahta.Icinde(komsu) && YandanKirilir(tahta[komsu]) && oturum.Hedefler.HedefOgesiMi(tahta, komsu) && gorulen.Add(komsu))
                        {
                            deger += HedefDegeri;
                        }
                    }
                }

                return deger;
            }
            finally
            {
                (a.Tas, b.Tas) = (b.Tas, a.Tas);
            }
        }

        private static bool YandanKirilir(Hucre hucre) =>
            hucre.UstKatman != null ? hucre.UstKatman.Tanim.YanEslesmeHasari
            : hucre.Tas != null && hucre.Tas.Tur == TasTuru.Engel;
    }
}
