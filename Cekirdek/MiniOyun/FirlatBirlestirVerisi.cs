using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;

namespace CatRoyal.Cekirdek.MiniOyun
{
    /// <summary>Mini oyunun okuduğu parametreler (GDD 10.8).</summary>
    public static class MiniOyunParametreAdlari
    {
        public const string OtomatikAtisSn = "mini_oyun_otomatik_atis_sn";
        public const string NisanIpucuSn = "mini_oyun_nisan_ipucu_sn";
        public const string KaybetmeBeklemeSn = "mini_oyun_kaybetme_bekleme_sn";
        public const string AtisAraligiSn = "mini_oyun_atis_araligi_sn";
    }

    /// <summary>Sipariş listesinin bir satırı (GDD 10.8.3): belirli seviyedeki nesneden üretilecek adet.</summary>
    public sealed class SiparisVerisi
    {
        public SiparisVerisi(int seviye, int adet)
        {
            Seviye = seviye;
            Adet = adet;
        }

        public int Seviye { get; }
        public int Adet { get; }
    }

    /// <summary>Bölüm başında masada hazır duran nesne. Gizli nesne ortaya çıkarılana kadar birleşmez (GDD 10.8.3).</summary>
    public sealed class BaslangicNesnesiVerisi
    {
        public BaslangicNesnesiVerisi(int seviye, double x, double y, bool gizli)
        {
            Seviye = seviye;
            X = x;
            Y = y;
            Gizli = gizli;
        }

        public int Seviye { get; }

        /// <summary>Nesnenin merkezi; masanın sol alt köşesi (0, 0), y yukarı doğru artar.</summary>
        public double X { get; }

        public double Y { get; }
        public bool Gizli { get; }
    }

    /// <summary>
    /// Fırlat-birleştir mini oyununun bölüm verisi (GDD 10.8.5: bölüm ve nesne verileri kendi tasarımımız).
    /// Uzunluklar masa birimiyle verilir; sunum katmanı bunu ekrana ölçekler.
    /// </summary>
    public sealed class FirlatBirlestirVerisi
    {
        public FirlatBirlestirVerisi(
            int kimlik,
            double masaGenisligi,
            double masaYuksekligi,
            double kaybetmeCizgisi,
            IReadOnlyList<double> yaricaplar,
            IReadOnlyList<double> atisAgirliklari,
            IReadOnlyList<SiparisVerisi> siparisler,
            IReadOnlyList<BaslangicNesnesiVerisi> nesneler)
        {
            Kimlik = kimlik;
            MasaGenisligi = masaGenisligi;
            MasaYuksekligi = masaYuksekligi;
            KaybetmeCizgisi = kaybetmeCizgisi;
            Yaricaplar = yaricaplar;
            AtisAgirliklari = atisAgirliklari;
            Siparisler = siparisler;
            Nesneler = nesneler;
        }

        /// <summary>Kurtarma bölümünün numarası (GDD 10.2.7).</summary>
        public int Kimlik { get; }

        public double MasaGenisligi { get; }
        public double MasaYuksekligi { get; }

        /// <summary>Kaybetme bölgesinin alt sınırı: bu yüksekliğin üstü kaybetme bölgesidir (GDD 10.8.2).</summary>
        public double KaybetmeCizgisi { get; }

        /// <summary>Seviye başına nesne yarıçapı; sıra numarası seviye - 1'dir. Uzunluğu en yüksek seviyeyi verir.</summary>
        public IReadOnlyList<double> Yaricaplar { get; }

        /// <summary>Atılacak nesnenin seviye ağırlıkları; sıra numarası seviye - 1'dir.</summary>
        public IReadOnlyList<double> AtisAgirliklari { get; }

        public IReadOnlyList<SiparisVerisi> Siparisler { get; }
        public IReadOnlyList<BaslangicNesnesiVerisi> Nesneler { get; }

        public int AzamiSeviye => Yaricaplar.Count;

        public double Yaricap(int seviye) => Yaricaplar[seviye - 1];

        public string Yaz() => Json.Yaz(new Dictionary<string, object?>
        {
            ["kimlik"] = Kimlik,
            ["masa"] = new Dictionary<string, object?>
            {
                ["genislik"] = MasaGenisligi,
                ["yukseklik"] = MasaYuksekligi,
                ["kaybetmeCizgisi"] = KaybetmeCizgisi,
            },
            ["yaricaplar"] = Yaricaplar.Select(y => (object?)y).ToList(),
            ["atisAgirliklari"] = AtisAgirliklari.Select(a => (object?)a).ToList(),
            ["siparisler"] = Siparisler.Select(s => (object?)new Dictionary<string, object?>
            {
                ["seviye"] = s.Seviye,
                ["adet"] = s.Adet,
            }).ToList(),
            ["nesneler"] = Nesneler.Select(n => (object?)new Dictionary<string, object?>
            {
                ["seviye"] = n.Seviye,
                ["x"] = n.X,
                ["y"] = n.Y,
                ["gizli"] = n.Gizli,
            }).ToList(),
        });

        /// <summary>Dosyayı okur; yalnızca biçimi denetler. Tasarım kuralları <see cref="FirlatBirlestirDogrulayici"/> içindedir.</summary>
        /// <exception cref="BolumVerisiHatasi">Metin bir mini oyun bölümü değilse.</exception>
        public static FirlatBirlestirVerisi Oku(string json)
        {
            Dictionary<string, object?> kok;
            try
            {
                kok = Json.Ayristir(json) as Dictionary<string, object?> ?? throw new BolumVerisiHatasi("Mini oyun: kök bir nesne olmalı.");
            }
            catch (JsonHatasi hata)
            {
                throw new BolumVerisiHatasi("Mini oyun okunamadı: " + hata.Message);
            }

            var masa = Nesne(kok, "masa", "masa");
            var siparisler = Liste(kok, "siparisler")
                .Select((o, i) =>
                {
                    var s = o as Dictionary<string, object?> ?? throw new BolumVerisiHatasi($"Mini oyun: 'siparisler[{i}]' bir nesne olmalı.");
                    return new SiparisVerisi(Tam(s, "seviye", $"siparisler[{i}]"), Tam(s, "adet", $"siparisler[{i}]"));
                })
                .ToList();
            var nesneler = (kok.ContainsKey("nesneler") ? Liste(kok, "nesneler") : new List<object?>())
                .Select((o, i) =>
                {
                    string yer = $"nesneler[{i}]";
                    var n = o as Dictionary<string, object?> ?? throw new BolumVerisiHatasi($"Mini oyun: '{yer}' bir nesne olmalı.");
                    bool gizli = n.TryGetValue("gizli", out object? g) && g is bool b && b;
                    return new BaslangicNesnesiVerisi(Tam(n, "seviye", yer), Sayi(n, "x", yer), Sayi(n, "y", yer), gizli);
                })
                .ToList();

            return new FirlatBirlestirVerisi(
                Tam(kok, "kimlik", "kök"),
                Sayi(masa, "genislik", "masa"),
                Sayi(masa, "yukseklik", "masa"),
                Sayi(masa, "kaybetmeCizgisi", "masa"),
                Sayilar(kok, "yaricaplar"),
                Sayilar(kok, "atisAgirliklari"),
                siparisler,
                nesneler);
        }

        private static Dictionary<string, object?> Nesne(Dictionary<string, object?> kaynak, string ad, string yer) =>
            kaynak.TryGetValue(ad, out object? deger) && deger is Dictionary<string, object?> nesne
                ? nesne
                : throw new BolumVerisiHatasi($"Mini oyun: '{yer}' bir nesne olmalı.");

        private static List<object?> Liste(Dictionary<string, object?> kaynak, string ad) =>
            kaynak.TryGetValue(ad, out object? deger) && deger is List<object?> liste
                ? liste
                : throw new BolumVerisiHatasi($"Mini oyun: '{ad}' bir liste olmalı.");

        private static List<double> Sayilar(Dictionary<string, object?> kaynak, string ad) =>
            Liste(kaynak, ad)
                .Select(o => o is double sayi ? sayi : throw new BolumVerisiHatasi($"Mini oyun: '{ad}' yalnızca sayı içermeli."))
                .ToList();

        private static double Sayi(Dictionary<string, object?> kaynak, string ad, string yer) =>
            kaynak.TryGetValue(ad, out object? deger) && deger is double sayi
                ? sayi
                : throw new BolumVerisiHatasi($"Mini oyun: '{yer}.{ad}' bir sayı olmalı.");

        private static int Tam(Dictionary<string, object?> kaynak, string ad, string yer)
        {
            double sayi = Sayi(kaynak, ad, yer);
            return Math.Floor(sayi) == sayi && Math.Abs(sayi) < int.MaxValue
                ? (int)sayi
                : throw new BolumVerisiHatasi($"Mini oyun: '{yer}.{ad}' bir tam sayı olmalı.");
        }
    }

    /// <summary>
    /// Mini oyun bölümünün tasarım denetimi (GDD 10.8). Kurallar kendi tasarımımızdır (10.8.5): amaç, oynanamayan
    /// ya da kazanılamayan bir bölümün pakete girmesini engellemektir.
    /// </summary>
    public static class FirlatBirlestirDogrulayici
    {
        public static List<BolumSorunu> Dogrula(FirlatBirlestirVerisi veri)
        {
            string yer = "Mini oyun " + veri.Kimlik;
            var sorunlar = new List<BolumSorunu>();
            void Hata(string kural, string mesaj) => sorunlar.Add(new BolumSorunu(SorunDuzeyi.Hata, yer, kural, mesaj));
            void Uyari(string kural, string mesaj) => sorunlar.Add(new BolumSorunu(SorunDuzeyi.Uyari, yer, kural, mesaj));
            string S(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);

            if (veri.Kimlik < 1)
            {
                Hata("10.2.7", "kimlik bağlı olduğu kurtarma bölümünün numarasıdır; en az 1 olmalı.");
            }

            if (veri.MasaGenisligi <= 0 || veri.MasaYuksekligi <= 0)
            {
                Hata("10.8.1", "masanın genişliği ve yüksekliği sıfırdan büyük olmalı.");
                return sorunlar;
            }

            if (veri.KaybetmeCizgisi <= 0 || veri.KaybetmeCizgisi >= veri.MasaYuksekligi)
            {
                Hata("10.8.2", $"kaybetme çizgisi masanın içinde olmalı (0–{S(veri.MasaYuksekligi)}).");
            }

            // Seviyeler: en az iki seviye olmalı ki birleşme olsun; nesneler seviyeyle büyür ve masaya sığar.
            if (veri.AzamiSeviye < 2)
            {
                Hata("10.8.1", "en az iki nesne seviyesi olmalı.");
                return sorunlar;
            }

            for (int i = 0; i < veri.Yaricaplar.Count; i++)
            {
                double r = veri.Yaricaplar[i];
                if (r <= 0 || 2 * r > veri.MasaGenisligi)
                {
                    Hata("10.8.1", $"{i + 1}. seviyenin yarıçapı ({S(r)}) sıfırdan büyük olmalı ve nesne masaya sığmalı.");
                }
                else if (i > 0 && r <= veri.Yaricaplar[i - 1])
                {
                    Hata("10.8.1", $"{i + 1}. seviyenin yarıçapı bir alt seviyeden büyük olmalı.");
                }
            }

            // Atılan nesneler: en yüksek seviye atılamaz (yoksa birleştirmeden sipariş tamamlanır).
            if (veri.AtisAgirliklari.Count == 0 || veri.AtisAgirliklari.Count >= veri.AzamiSeviye)
            {
                Hata("10.8.1", $"atış ağırlıkları 1–{veri.AzamiSeviye - 1} seviye için verilmeli.");
            }
            else if (veri.AtisAgirliklari.Any(a => a < 0) || veri.AtisAgirliklari.Sum() <= 0)
            {
                Hata("10.8.1", "atış ağırlıkları negatif olamaz ve en az biri sıfırdan büyük olmalı.");
            }
            else if (2 * veri.Yaricap(veri.AtisAgirliklari.Count) > veri.MasaYuksekligi - veri.KaybetmeCizgisi)
            {
                Uyari("10.8.2", "atılan en büyük nesne kaybetme bölgesinin üstündeki boşluğa sığmıyor.");
            }

            // Sipariş listesi.
            if (veri.Siparisler.Count == 0)
            {
                Hata("10.8.3", "sipariş listesi boş.");
            }

            foreach (var grup in veri.Siparisler.GroupBy(s => s.Seviye))
            {
                if (grup.Count() > 1)
                {
                    Hata("10.8.3", $"{grup.Key}. seviye sipariş listesinde birden fazla kez var.");
                }

                // Üretmek birleştirmekle olur: 1. seviye üretilemez.
                if (grup.Key < 2 || grup.Key > veri.AzamiSeviye)
                {
                    Hata("10.8.3", $"sipariş seviyesi 2–{veri.AzamiSeviye} arasında olmalı ({grup.Key}).");
                }

                if (grup.Any(s => s.Adet < 1))
                {
                    Hata("10.8.3", $"{grup.Key}. seviye siparişinin adedi en az 1 olmalı.");
                }
            }

            // Başlangıç nesneleri: masanın içinde, kaybetme çizgisinin altında ve üst üste binmeden durur.
            for (int i = 0; i < veri.Nesneler.Count; i++)
            {
                var n = veri.Nesneler[i];
                if (n.Seviye < 1 || n.Seviye > veri.AzamiSeviye)
                {
                    Hata("10.8.3", $"{i + 1}. başlangıç nesnesinin seviyesi 1–{veri.AzamiSeviye} arasında olmalı.");
                    continue;
                }

                double r = veri.Yaricap(n.Seviye);
                if (n.X - r < 0 || n.X + r > veri.MasaGenisligi || n.Y - r < 0)
                {
                    Hata("10.8.1", $"{i + 1}. başlangıç nesnesi masanın dışına taşıyor.");
                }

                if (n.Y + r > veri.KaybetmeCizgisi)
                {
                    Hata("10.8.2", $"{i + 1}. başlangıç nesnesi kaybetme bölgesinde başlıyor.");
                }

                for (int j = 0; j < i; j++)
                {
                    var m = veri.Nesneler[j];
                    if (m.Seviye < 1 || m.Seviye > veri.AzamiSeviye)
                    {
                        continue;
                    }

                    double mesafe = Math.Sqrt(((n.X - m.X) * (n.X - m.X)) + ((n.Y - m.Y) * (n.Y - m.Y)));
                    if (mesafe < r + veri.Yaricap(m.Seviye) - 1e-9)
                    {
                        Hata("10.8.1", $"{j + 1}. ve {i + 1}. başlangıç nesneleri üst üste biniyor.");
                    }
                }
            }

            return sorunlar;
        }
    }
}
