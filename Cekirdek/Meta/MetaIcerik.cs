using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CatRoyal.Cekirdek.Yapilandirma;

namespace CatRoyal.Cekirdek.Meta
{
    /// <summary>
    /// Ana ekrandaki özelliklerin uygulamayla gelen içeriği: günlük ödüller (GDD 9.5.6, 9.5.9), ödül hatlarının
    /// ücretsiz ödülleri (9.8.12, 9.9.5), ilk alanın görevleri ve sandığı (9.6.2, 9.6.5), sezon ve hafta takvimi
    /// (9.8.11, 9.9.7). Kurallar kendi sınıflarındadır; gerçek sunucu gelince bu içerik oradan verilir.
    /// </summary>
    public static class MetaIcerik
    {
        /// <summary>Uygulamayla gelen alan sayısı; son alanın sandığı açılınca oda bekler (GDD 9.6.7).</summary>
        public const int AlanSayisi = 1;

        // ------------------------------------------------------------------ Günlük ödül

        /// <summary>Haftalık setler sırayla döner: 1-6. gün para ya da bir araç, 7. gün para ve başlangıç takviyesi seti.</summary>
        private static readonly Func<OdulPaketi>[][] GunlukSetler =
        {
            new Func<OdulPaketi>[]
            {
                () => Para(50), () => Takviye(TakviyeTuru.Cizgi), () => Para(75), () => Takviye(TakviyeTuru.TekHucre),
                () => Para(100), () => Takviye(TakviyeTuru.Bomba), YedinciGun,
            },
            new Func<OdulPaketi>[]
            {
                () => Para(60), () => Takviye(TakviyeTuru.Gudumlu), () => Para(80), () => Takviye(TakviyeTuru.Karistirma),
                () => Para(120), () => Takviye(TakviyeTuru.Bomba), YedinciGun,
            },
            new Func<OdulPaketi>[]
            {
                () => Para(75), () => Takviye(TakviyeTuru.Bomba), () => Para(100), () => Takviye(TakviyeTuru.Satir),
                () => Para(150), () => Takviye(TakviyeTuru.RenkKuresi), YedinciGun,
            },
        };

        private static OdulPaketi YedinciGun() =>
            Paket(300, 0, (TakviyeTuru.Cizgi, 1), (TakviyeTuru.Bomba, 1), (TakviyeTuru.RenkKuresi, 1));

        /// <summary>Setin gününün ödülü; <paramref name="gun"/> 0 tabanlıdır.</summary>
        public static OdulPaketi GunlukOdul(int set, int gun)
        {
            var gunler = GunlukSetler[Math.Max(0, set) % GunlukSetler.Length];
            return gunler[Math.Max(0, Math.Min(gunler.Length - 1, gun))]();
        }

        /// <summary>Günün ödülünü alır ve içeriğini oyuncuya verir (GDD 9.5.2).</summary>
        /// <returns>Verilen ödül; alınabilir ödül yoksa null.</returns>
        public static OdulPaketi? GunlukOduluAl(Oyuncu oyuncu, DateTime simdi)
        {
            if (!oyuncu.GunlukOdul.Al(simdi, oyuncu.EnYuksekBolum))
            {
                return null;
            }

            var odul = GunlukOdul(oyuncu.GunlukOdul.SetSirasi, oyuncu.GunlukOdul.HaftalikSeri - 1);
            oyuncu.OdulVer(odul, simdi);
            return odul;
        }

        // ------------------------------------------------------------------ Ödül hatları

        /// <summary>
        /// Sezon hattının ücretsiz ödülleri; toplamı parametre: sezon_hatti_ucretsiz_toplam önerisindedir (800 para,
        /// 60 dk sınırsız can, 30 dk sınırsız bomba, yaklaşık 20 tekil takviye). Beşin katları kilometre taşıdır.
        /// </summary>
        public static IReadOnlyList<OdulPaketi?> SezonOdulleri() => new OdulPaketi?[]
        {
            Para(25), Takviye(TakviyeTuru.Cizgi), Para(25), Takviye(TakviyeTuru.Bomba),
            Paket(75, 15, (TakviyeTuru.Gudumlu, 1)),
            Takviye(TakviyeTuru.TekHucre), Para(50), Takviye(TakviyeTuru.Gudumlu), Takviye(TakviyeTuru.Cizgi),
            Paket(100, 0, (TakviyeTuru.RenkKuresi, 1), (TakviyeTuru.Bomba, 1)),
            Takviye(TakviyeTuru.Karistirma), Para(50), Takviye(TakviyeTuru.Bomba), SinirsizBomba(10),
            Paket(125, 15, (TakviyeTuru.Satir, 1)),
            Takviye(TakviyeTuru.Gudumlu), Para(50), Takviye(TakviyeTuru.TekHucre), Takviye(TakviyeTuru.Cizgi),
            Paket(100, 30, (TakviyeTuru.Sutun, 1), (TakviyeTuru.Bomba, 1)),
            Takviye(TakviyeTuru.RenkKuresi), Para(50), Takviye(TakviyeTuru.Karistirma), SinirsizBomba(20),
            Paket(150, 0, (TakviyeTuru.RenkKuresi, 1), (TakviyeTuru.Bomba, 1), (TakviyeTuru.Satir, 1)),
        };

        /// <summary>Haftalık hattın ücretsiz ödülleri; dördün katları ve son basamak daha büyüktür.</summary>
        public static IReadOnlyList<OdulPaketi?> HaftalikOduller() => new OdulPaketi?[]
        {
            Para(20), Takviye(TakviyeTuru.Cizgi), Para(30),
            Paket(50, 0, (TakviyeTuru.Bomba, 1)),
            Takviye(TakviyeTuru.Gudumlu), Para(40), Takviye(TakviyeTuru.TekHucre),
            Paket(60, 15, (TakviyeTuru.Bomba, 1)),
            Para(50),
            Paket(100, 15, (TakviyeTuru.RenkKuresi, 1)),
        };

        /// <summary>
        /// Hatların ödüllerini verir. Ödüller kaydedilmez ve dönem değişince hat yenilenir; bu yüzden eşitlemeden önce
        /// (biten dönemin alınmamış ödülleri için) ve sonra (yeni hat için) çağrılır. Ücretli hat satılmadığından boştur.
        /// </summary>
        public static void HatOdulleriniVer(Oyuncu oyuncu)
        {
            oyuncu.SezonHatti.OdulleriAyarla(SezonOdulleri(), Array.Empty<OdulPaketi?>());
            oyuncu.HaftalikHat.OdulleriAyarla(HaftalikOduller(), Array.Empty<OdulPaketi?>());
        }

        /// <summary>Alınabilecek ücretsiz ödül sayısı (ana ekrandaki rozet).</summary>
        public static int AlinabilirOdulSayisi(OdulHatti hat) =>
            Enumerable.Range(0, hat.Basamak).Count(hat.UcretsizOdulAlinabilir);

        /// <summary>Takvim ayı bir sezondur; ayın ilk gününde (UTC) yenisi başlar.</summary>
        public static DonemBilgisi Sezon(DateTime simdi)
        {
            var bas = new DateTime(simdi.Year, simdi.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            return new DonemBilgisi("sezon-" + bas.ToString("yyyy-MM", CultureInfo.InvariantCulture), bas.AddMonths(1));
        }

        /// <summary>Hafta pazartesi 00:00'da (UTC) başlar.</summary>
        public static DonemBilgisi Hafta(DateTime simdi)
        {
            var gun = new DateTime(simdi.Year, simdi.Month, simdi.Day, 0, 0, 0, DateTimeKind.Utc);
            var bas = gun.AddDays(-(((int)gun.DayOfWeek + 6) % 7));
            return new DonemBilgisi("hafta-" + bas.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), bas.AddDays(7));
        }

        // ------------------------------------------------------------------ Alan: kraliyet oyun odası

        /// <summary>
        /// İlk alanın 16 görevi. Fiyatlar artar, toplamı 80 yıldızdır (parametre: alan_basina_bolum). Kimlikler oda
        /// çizimindeki katman adlarıdır.
        /// </summary>
        public static IReadOnlyList<AlanGorevi> OyunOdasi() => new[]
        {
            new AlanGorevi("daginik", 1),
            new AlanGorevi("zemin", 2, "daginik"),
            new AlanGorevi("duvar", 2, "daginik"),
            new AlanGorevi("pencere", 3, "duvar"),
            new AlanGorevi("perde", 3, "pencere"),
            new AlanGorevi("hali", 4, "zemin"),
            new AlanGorevi("avize", 4, "duvar"),
            new AlanGorevi("kule", 5, "hali"),
            new AlanGorevi("yatak", 5, "hali"),
            new AlanGorevi("akvaryum", 6, "perde"),
            new AlanGorevi("tirmalama", 6, "kule"),
            new AlanGorevi("yumaklar", 7, "yatak"),
            new AlanGorevi("tablo", 7, "avize"),
            new AlanGorevi("mama", 8, "yumaklar"),
            new AlanGorevi("oyuncak", 8, "tirmalama"),
            new AlanGorevi("heykel", 9, "akvaryum", "tablo", "mama", "oyuncak"),
        };

        /// <summary>Hiç görevi olmayan yeni oyuncuya ilk alanı verir; başlanmış alana dokunmaz.</summary>
        public static void AlaniKur(Oyuncu oyuncu)
        {
            if (oyuncu.Alan.AlanNumarasi == 1 && oyuncu.Alan.Durum == AlanDurumu.Insaatta && oyuncu.Alan.Gorevler.Count == 0)
            {
                oyuncu.Alan.GorevleriYukle(OyunOdasi());
            }
        }

        /// <summary>Görevi yıldızla inşa eder; yıldızı oyuncudan düşer.</summary>
        /// <returns>İnşa edilemediyse false; hiçbir şey değişmez.</returns>
        public static bool InsaEt(Oyuncu oyuncu, string kimlik)
        {
            int harcanan = oyuncu.Alan.InsaEt(kimlik, oyuncu.Yildiz);
            oyuncu.Yildiz -= harcanan;
            return harcanan > 0;
        }

        /// <summary>
        /// Tamamlanan alanın sandığını açar ve içeriğini verir: sabit para, 2 bomba, 1 güdümlü (GDD 9.6.5; parametre:
        /// alan_sandigi_para, alan_sandigi_takviyeler).
        /// </summary>
        /// <returns>Verilen ödül; sandık hazır değilse null.</returns>
        public static OdulPaketi? AlanSandiginiAc(Oyuncu oyuncu, DateTime simdi)
        {
            var odul = oyuncu.Alan.SandigiAc(AlanSayisi);
            if (odul == null)
            {
                return null;
            }

            odul.Takviyeler[TakviyeTuru.Bomba] = 2;
            odul.Takviyeler[TakviyeTuru.Gudumlu] = 1;
            oyuncu.OdulVer(odul, simdi);
            return odul;
        }

        // ------------------------------------------------------------------ Yardımcılar

        private static OdulPaketi Para(int para) => new OdulPaketi { Para = para };

        private static OdulPaketi Takviye(TakviyeTuru tur) => Paket(0, 0, (tur, 1));

        private static OdulPaketi SinirsizBomba(int dakika)
        {
            var paket = new OdulPaketi();
            paket.TakviyeSinirsizSaniye[TakviyeTuru.Bomba] = dakika * 60;
            return paket;
        }

        private static OdulPaketi Paket(int para, int sinirsizCanDakika, params (TakviyeTuru Tur, int Adet)[] takviyeler)
        {
            var paket = new OdulPaketi { Para = para, SinirsizCanDakika = sinirsizCanDakika };
            foreach (var (tur, adet) in takviyeler)
            {
                paket.Takviyeler[tur] = adet;
            }

            return paket;
        }
    }
}
