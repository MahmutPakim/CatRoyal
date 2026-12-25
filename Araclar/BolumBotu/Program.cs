using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Dinamik;
using CatRoyal.Cekirdek.Eslesme;
using CatRoyal.Cekirdek.Hamle;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;

namespace CatRoyal.Araclar
{
    /// <summary>
    /// Kurtarma bölümlerini binlerce kez oynayan deneme oyuncusu. Üç oyuncu tipi vardır: düşünme süresi ve gördüğü
    /// hamle sayısı değişir. Tehlike, oyundaki gibi yalnız düşünürken akar.
    ///
    /// Kullanım: BolumBotu [oyun sayısı] dosya...
    /// </summary>
    public static class Program
    {
        private sealed class Oyuncu
        {
            public Oyuncu(string ad, double dusunme, int gordugu)
            {
                Ad = ad;
                Dusunme = dusunme;
                Gordugu = gordugu;
            }

            public string Ad { get; }

            /// <summary>Bir hamleyi bulmanın ortalama süresi, saniye.</summary>
            public double Dusunme { get; }

            /// <summary>Olası hamlelerden kaçını fark eder; aralarından en iyisini oynar.</summary>
            public int Gordugu { get; }
        }

        private sealed class Sonuc
        {
            public bool Kazandi;
            public bool Bitmedi;
            public bool Karisti;
            public int Hamle;
            public double Dusunulen;
            public double EnYuksek;
            public double SonDeger;
        }

        private static readonly Oyuncu[] Oyuncular =
        {
            new Oyuncu("acemi", 5.0, 1), new Oyuncu("yavaş", 4.0, 3), new Oyuncu("orta", 3.0, 4), new Oyuncu("usta", 1.8, 8),
        };

        public static int Main(string[] args)
        {
            int oyun = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 1000;
            var dosyalar = args.Where(File.Exists).ToList();
            var p = ParametreTablosu.CsvdenOku(File.ReadAllText(Path.Combine(Kok(), "docs", "parametreler.csv")));
            foreach (string dosya in dosyalar)
            {
                string json = File.ReadAllText(dosya);
                var veri = BolumYukleyici.JsondanOku(json, p);
                Console.WriteLine($"{Path.GetFileName(dosya)}  sahne={veri.Tehlike?.Sahne}  süre={veri.Tehlike?.Sure}  hedef={veri.Hedefler[0].Tur}");
                foreach (var oyuncu in Oyuncular)
                {
                    var sonuclar = new Sonuc[oyun];
                    Parallel.For(0, oyun, i => sonuclar[i] = Oyna(json, p, oyuncu, (ulong)(i + 1)));
                    var kazanan = sonuclar.Where(s => s.Kazandi).ToList();
                    double Orta(IEnumerable<double> d) => d.DefaultIfEmpty().OrderBy(x => x).ElementAt(Math.Max(0, d.Count() / 2 - 1));
                    Console.WriteLine(
                        $"  {oyuncu.Ad,-6} kazanma %{100.0 * kazanan.Count / oyun,5:0.0} | hamle ort {kazanan.Select(s => (double)s.Hamle).DefaultIfEmpty().Average(),4:0.0}"
                        + $" (%90: {kazanan.Select(s => s.Hamle).DefaultIfEmpty().OrderBy(x => x).ElementAt((int)(0.9 * Math.Max(0, kazanan.Count - 1))),2})"
                        + $" | düşünme {kazanan.Select(s => s.Dusunulen).DefaultIfEmpty().Average(),5:0.0} sn"
                        + $" | en yüksek tehlike ortanca {Orta(kazanan.Select(s => s.EnYuksek)):0.00}"
                        + $" | karıştırma {sonuclar.Count(s => s.Karisti)} | bitmeyen {sonuclar.Count(s => s.Bitmedi)}");
                }
            }

            return 0;
        }

        private static string Kok()
        {
            var k = new DirectoryInfo(AppContext.BaseDirectory);
            while (k != null && !File.Exists(Path.Combine(k.FullName, "docs", "parametreler.csv")))
            {
                k = k.Parent;
            }

            return k?.FullName ?? throw new DirectoryNotFoundException("Depo kökü bulunamadı.");
        }

        private static Sonuc Oyna(string json, ParametreTablosu p, Oyuncu oyuncu, ulong tohum)
        {
            var olaylar = new List<Olay>();
            var oturum = BolumKurucu.Kur(BolumYukleyici.JsondanOku(json, p), AkBayraklari.Varsayilan, p, tohum, olaylar);
            var zar = new Random(unchecked((int)(tohum * 7919)));
            var sonuc = new Sonuc();
            while (oturum.Durum == BolumDurumu.Oynaniyor && sonuc.Hamle < 400)
            {
                // Düşünme süresi: en az 0.6 sn, ortalaması oyuncuya göre, uzun kuyruklu.
                double sure = 0.6 + ((oyuncu.Dusunme - 0.6) * 0.5 * (-Math.Log(1 - zar.NextDouble()) - Math.Log(1 - zar.NextDouble())));
                sonuc.Dusunulen += sure;
                olaylar.Clear();
                if (oturum.ZamanGecir(sure, olaylar))
                {
                    break;
                }

                sonuc.EnYuksek = Math.Max(sonuc.EnYuksek, oturum.Tehlike?.Deger ?? 0);
                var hamle = Sec(oturum, oyuncu, zar);
                var s = hamle.Tur == OlasiHamleTuru.OzelTasDokunma
                    ? oturum.Dokun(hamle.Cikilan, olaylar)
                    : oturum.Kaydir(hamle.Cikilan, hamle.Gidilen, olaylar);
                if (s != HamleSonucu.Gecerli)
                {
                    throw new InvalidOperationException($"Olası sayılan hamle reddedildi: {s}, tohum {tohum}.");
                }

                sonuc.Karisti |= olaylar.OfType<TahtaKaristirildi>().Any();
                sonuc.Hamle++;
            }

            sonuc.Kazandi = oturum.Durum == BolumDurumu.Kazanildi;
            sonuc.Bitmedi = oturum.Durum == BolumDurumu.Oynaniyor || oturum.Durum == BolumDurumu.BastanBaslatilmali;
            sonuc.SonDeger = oturum.Tehlike?.Deger ?? 0;
            return sonuc;
        }

        private static OlasiHamle Sec(BolumOturumu oturum, Oyuncu oyuncu, Random zar)
        {
            var hamleler = OlasiHamleBulucu.Bul(oturum.Baglam.Tahta).ToList();
            OlasiHamle? secilen = null;
            double enIyi = double.MinValue;
            for (int i = 0; i < oyuncu.Gordugu; i++)
            {
                var aday = hamleler[zar.Next(hamleler.Count)];
                double puan = HedefIpucusu.Deger(oturum, aday) + (zar.NextDouble() * 0.5);
                if (puan > enIyi)
                {
                    enIyi = puan;
                    secilen = aday;
                }
            }

            return secilen!.Value;
        }
    }
}
