using System;
using CatRoyal.Sunum.Cati;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>
    /// E-Oyun ekranlarının tek giriş noktası (Dalga 2, E ile F sınırı): oyun göstergesini kurar, tahta çerçevesi olarak
    /// denetleyiciye verir ve bölüm akışını dinleyerek oyun aşamasında göstergeye geçer. Bölüm öncesi ve sonuç
    /// ekranları ile pencereler F-Akış'ındır; o aşamalara geçildiğinde gösterge açıksa ekran boşaltılır (F kendi
    /// ekranına geçer).
    ///
    /// Oyunun kendi koduna bağlanmaz: birleştirmede orkestratör <c>OyunKoku</c>'ndan çağırır ve <c>EskiArayuz</c>'ü
    /// kaldırır. EskiArayuz yan yana çalışırken çağrılırsa tahta çerçevesi bu göstergeye geçer.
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

            denetleyici.AsamaDegisti += asama => AsamaDegisti(yonetici, ekran, asama);
            if (denetleyici.Asama == BolumAsamasi.Oyun && denetleyici.Oturum != null)
            {
                AsamaDegisti(yonetici, ekran, BolumAsamasi.Oyun);
            }

            return ekran;
        }

        private static void AsamaDegisti(EkranYoneticisi yonetici, OyunGostergesiEkrani ekran, BolumAsamasi asama)
        {
            if (ekran == null || yonetici == null)
            {
                return;
            }

            if (asama == BolumAsamasi.Oyun)
            {
                // Aynı ekrana yeniden geçiş göstermeyi tetiklemez (ör. bölüm değişti): gösterge her bölümde baştan kurulur.
                yonetici.EkranaGec(ekran);
                ekran.BolumuKur();
            }
            else if (yonetici.GecerliEkran == ekran)
            {
                yonetici.EkranaGec(null);
            }
        }
    }
}
