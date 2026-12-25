using System;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Kurtarma;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>
    /// E-Oyun ekranlarının tek giriş noktası (Dalga 2, E ile F sınırı): oyun göstergesini kurar, tahta çerçevesi olarak
    /// denetleyiciye verir ve bölüm akışını dinleyerek oyun aşamasında göstergeye geçer. Bölüm öncesi ve sonuç
    /// ekranları ile pencereler F-Akış'ındır; o aşamalara geçildiğinde gösterge açıksa ekran boşaltılır (F kendi
    /// ekranına geçer).
    ///
    /// <c>OyunKoku.Awake</c> çağırır.
    /// </summary>
    public static class OyunArayuzu
    {
        /// <summary>
        /// Oyun göstergesini kurar ve bağlar. Aynı köke ikinci kez çağrılırsa var olan göstergeyi döndürür.
        /// <paramref name="koku"/>'nün <c>Awake</c>'i çalışmış olmalıdır (<see cref="OyunKoku.Ekranlar"/> ve
        /// <see cref="OyunKoku.Denetleyici"/> dolu); veri yüklenmiş olması gerekmez.
        /// </summary>
        public static OyunGostergesiEkrani Baglan(OyunKoku koku)
        {
            if (koku == null)
            {
                throw new ArgumentNullException(nameof(koku));
            }

            var yonetici = koku.Ekranlar;
            var denetleyici = koku.Denetleyici;
            if (yonetici == null || denetleyici == null)
            {
                throw new InvalidOperationException("OyunKoku kurulmadan oyun arayüzü bağlanamaz (Awake çalışmadı).");
            }

            var ekran = yonetici.Ekran<OyunGostergesiEkrani>();
            if (ekran != null)
            {
                return ekran;
            }

            // Prefab (K2) varsa ondan, yoksa kodla: içerik her iki durumda da Olustur'da kurulur.
            ekran = UiPrefablari.Yukle(UiPrefablari.EkranKlasoru, nameof(OyunGostergesiEkrani)) != null
                ? UiPrefablari.EkranOrnekle<OyunGostergesiEkrani>(yonetici)
                : yonetici.EkranOlustur<OyunGostergesiEkrani>();
            ekran.Bagla(koku);
            denetleyici.Cerceve = ekran;

            // Kurtarma bölümünün kendi ekranı vardır (GDD 10.2); ilk kurtarma bölümünde kurulur.
            denetleyici.AsamaDegisti += asama => AsamaDegisti(koku, ekran, asama);
            if (denetleyici.Asama == BolumAsamasi.Oyun && denetleyici.Oturum != null)
            {
                AsamaDegisti(koku, ekran, BolumAsamasi.Oyun);
            }

            return ekran;
        }

        private static void AsamaDegisti(OyunKoku koku, OyunGostergesiEkrani ekran, BolumAsamasi asama)
        {
            var yonetici = koku != null ? koku.Ekranlar : null;
            if (ekran == null || yonetici == null)
            {
                return;
            }

            var denetleyici = koku.Denetleyici;
            if (asama == BolumAsamasi.Oyun)
            {
                if (denetleyici.Oturum?.Tehlike != null)
                {
                    var kurtarma = KurtarmaEkraniniBul(koku);
                    denetleyici.Cerceve = kurtarma;
                    denetleyici.TehlikeSahnesi = kurtarma;
                    if (yonetici.GecerliEkran == kurtarma)
                    {
                        kurtarma.BolumuKur();
                    }
                    else
                    {
                        yonetici.EkranaGec(kurtarma);
                    }

                    return;
                }

                // Aynı ekrana yeniden geçiş göstermeyi tetiklemez (ör. bölüm değişti): gösterge her bölümde baştan kurulur.
                denetleyici.Cerceve = ekran;
                denetleyici.TehlikeSahnesi = null;
                yonetici.EkranaGec(ekran);
                ekran.BolumuKur();
            }
            else if (yonetici.GecerliEkran == ekran || yonetici.GecerliEkran is KurtarmaEkrani)
            {
                yonetici.EkranaGec(null);
            }
        }

        private static KurtarmaEkrani KurtarmaEkraniniBul(OyunKoku koku)
        {
            var ekran = koku.Ekranlar.Ekran<KurtarmaEkrani>();
            if (ekran == null)
            {
                ekran = koku.Ekranlar.EkranOlustur<KurtarmaEkrani>();
                ekran.Bagla(koku);
            }

            return ekran;
        }
    }
}
