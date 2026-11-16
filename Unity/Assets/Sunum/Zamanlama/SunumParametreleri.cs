using System;
using System.Collections.Generic;
using CatRoyal.Cekirdek.Yapilandirma;

namespace CatRoyal.Sunum.Zamanlama
{
    /// <summary>
    /// Zamanlayıcının parametre kaynağı. İnce tutulur: oyunda <see cref="ParametreTablosuKaynagi"/> çekirdeğin
    /// parametre tablosunu okur; testte tek bir değer değiştirilebilir.
    /// </summary>
    public interface ISunumParametreKaynagi
    {
        /// <summary>Adı verilen sayısal parametrenin değeri.</summary>
        double Sayi(string ad);
    }

    /// <summary>Çekirdeğin parametre tablosundan (parametreler.csv) okuyan kaynak.</summary>
    public sealed class ParametreTablosuKaynagi : ISunumParametreKaynagi
    {
        private readonly ParametreTablosu _tablo;

        public ParametreTablosuKaynagi(ParametreTablosu tablo)
        {
            _tablo = tablo ?? throw new ArgumentNullException(nameof(tablo));
        }

        public double Sayi(string ad) => _tablo.Sayi(ad);
    }

    /// <summary>Zamanlamanın okuduğu sunum_ parametrelerinin adları (parametreler.csv; GDD 0.4).</summary>
    public static class SunumParametreAdlari
    {
        public const string CizgiIlerlemeHizi = "sunum_cizgi_ilerleme_hizi";
        public const string BombaBaslangicGecikmesi = "sunum_bomba_baslangic_gecikmesi";
        public const string BombaHalkaArasi = "sunum_bomba_halka_arasi";
        public const string RenkIsinAraligi = "sunum_renk_isin_araligi";
        public const string RenkKuresiTetikBeklemesi = "sunum_renk_kuresi_tetik_beklemesi";
        public const string CiftRenkGecisSuresi = "sunum_cift_renk_gecis_suresi";
        public const string RenkCizgiPatlamaArasi = "sunum_renk_cizgi_patlama_arasi";
        public const string RenkBombaBeklemesi = "sunum_renk_bomba_beklemesi";
        public const string RenkGudumluKalkisArasi = "sunum_renk_gudumlu_kalkis_arasi";
        public const string TahtaTemizlemeHalkaArasi = "sunum_tahta_temizleme_halka_arasi";
        public const string DusmeIvmesi = "sunum_dusme_ivmesi";
        public const string DusmeAzamiHizi = "sunum_dusme_azami_hizi";
        public const string IpucuBeklemeSuresi = "sunum_ipucu_bekleme_suresi";

        /// <summary>Tahta animasyonunun 13 sunum_ parametresi; mini oyun fiziğininkiler (sunum_mini_oyun_*) dışarıda.</summary>
        public static readonly IReadOnlyList<string> Hepsi = new[]
        {
            CizgiIlerlemeHizi,
            BombaBaslangicGecikmesi,
            BombaHalkaArasi,
            RenkIsinAraligi,
            RenkKuresiTetikBeklemesi,
            CiftRenkGecisSuresi,
            RenkCizgiPatlamaArasi,
            RenkBombaBeklemesi,
            RenkGudumluKalkisArasi,
            TahtaTemizlemeHalkaArasi,
            DusmeIvmesi,
            DusmeAzamiHizi,
            IpucuBeklemeSuresi,
        };
    }

    /// <summary>
    /// sunum_ parametrelerinin saniyeye çevrilmiş hâli. Kurulurken 13 parametrenin hepsi bir kez okunur.
    /// Düşme süresi ivme ve azami hızdan hesaplanır (GDD 5.1.4): taş durgun başlar, azami hıza kadar hızlanır.
    /// </summary>
    public sealed class SunumSureleri
    {
        public SunumSureleri(ISunumParametreKaynagi kaynak)
        {
            if (kaynak == null) throw new ArgumentNullException(nameof(kaynak));

            double Pozitif(string ad)
            {
                double deger = kaynak.Sayi(ad);
                if (!(deger > 0)) throw new ArgumentException($"'{ad}' sıfırdan büyük olmalı: {deger}.");
                return deger;
            }

            double Negatifsiz(string ad)
            {
                double deger = kaynak.Sayi(ad);
                if (!(deger >= 0)) throw new ArgumentException($"'{ad}' eksi olamaz: {deger}.");
                return deger;
            }

            CizgiIlerlemeHizi = Pozitif(SunumParametreAdlari.CizgiIlerlemeHizi);
            BombaBaslangicGecikmesi = Negatifsiz(SunumParametreAdlari.BombaBaslangicGecikmesi);
            BombaHalkaArasi = Negatifsiz(SunumParametreAdlari.BombaHalkaArasi);
            RenkIsinAraligi = Negatifsiz(SunumParametreAdlari.RenkIsinAraligi);
            RenkKuresiTetikBeklemesi = Negatifsiz(SunumParametreAdlari.RenkKuresiTetikBeklemesi);
            CiftRenkGecisSuresi = Negatifsiz(SunumParametreAdlari.CiftRenkGecisSuresi);
            RenkCizgiPatlamaArasi = Negatifsiz(SunumParametreAdlari.RenkCizgiPatlamaArasi);
            RenkBombaBeklemesi = Negatifsiz(SunumParametreAdlari.RenkBombaBeklemesi);
            RenkGudumluKalkisArasi = Negatifsiz(SunumParametreAdlari.RenkGudumluKalkisArasi);
            TahtaTemizlemeHalkaArasi = Negatifsiz(SunumParametreAdlari.TahtaTemizlemeHalkaArasi);
            DusmeIvmesi = Pozitif(SunumParametreAdlari.DusmeIvmesi);
            DusmeAzamiHizi = Pozitif(SunumParametreAdlari.DusmeAzamiHizi);
            IpucuBeklemeSuresi = Negatifsiz(SunumParametreAdlari.IpucuBeklemeSuresi);
        }

        /// <summary>hücre/sn (GDD 3.2.3).</summary>
        public double CizgiIlerlemeHizi { get; }

        /// <summary>Çizgi kanadının bir hücre ilerlemesi; özel bir neden yoksa iki mantıksal adım arası budur.</summary>
        public double CizgiAdimi => 1.0 / CizgiIlerlemeHizi;

        public double BombaBaslangicGecikmesi { get; }
        public double BombaHalkaArasi { get; }
        public double RenkIsinAraligi { get; }
        public double RenkKuresiTetikBeklemesi { get; }
        public double CiftRenkGecisSuresi { get; }
        public double RenkCizgiPatlamaArasi { get; }
        public double RenkBombaBeklemesi { get; }
        public double RenkGudumluKalkisArasi { get; }
        public double TahtaTemizlemeHalkaArasi { get; }

        /// <summary>hücre/sn² (GDD 5.1.4).</summary>
        public double DusmeIvmesi { get; }

        /// <summary>hücre/sn (GDD 5.1.4).</summary>
        public double DusmeAzamiHizi { get; }

        /// <summary>Hamle yapılmazsa ipucuna kadar geçen süre (GDD 5.8.2). Olaya bağlı değil; gösterge okur.</summary>
        public double IpucuBeklemeSuresi { get; }

        /// <summary>Durgun başlayan taşın azami hıza ulaşma süresi.</summary>
        public double DusmeHizlanmaSuresi => DusmeAzamiHizi / DusmeIvmesi;

        /// <summary>Durgun başlayan taşın azami hıza ulaşana kadar aldığı yol (hücre).</summary>
        public double DusmeHizlanmaYolu => DusmeAzamiHizi * DusmeAzamiHizi / (2 * DusmeIvmesi);

        /// <summary>Durgun başlayan taşın <paramref name="mesafe"/> hücreyi alma süresi (sn).</summary>
        public double DusmeSuresi(double mesafe)
        {
            if (mesafe <= 0) return 0;
            return mesafe <= DusmeHizlanmaYolu
                ? Math.Sqrt(2 * mesafe / DusmeIvmesi)
                : DusmeHizlanmaSuresi + ((mesafe - DusmeHizlanmaYolu) / DusmeAzamiHizi);
        }

        /// <summary>
        /// Durgun başlayan taşın <paramref name="gecenSure"/> saniyede aldığı yol (hücre). Görünüm taşı
        /// min(bu, mesafe) kadar indirir; hız hiçbir zaman azami hızı aşmaz.
        /// </summary>
        public double DusmeMesafesi(double gecenSure)
        {
            if (gecenSure <= 0) return 0;
            return gecenSure <= DusmeHizlanmaSuresi
                ? DusmeIvmesi * gecenSure * gecenSure / 2
                : DusmeHizlanmaYolu + (DusmeAzamiHizi * (gecenSure - DusmeHizlanmaSuresi));
        }

        /// <summary><paramref name="gecenSure"/> saniyedeki düşme hızı (hücre/sn).</summary>
        public double DusmeHizi(double gecenSure) =>
            gecenSure <= 0 ? 0 : Math.Min(DusmeIvmesi * gecenSure, DusmeAzamiHizi);
    }
}
