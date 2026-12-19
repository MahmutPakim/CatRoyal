using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>
    /// Uygulamayla gelen bölüm paketlerinin klasör biçimi (karar K6): <c>veri/paket_NNN/</c>. Klasörde doğrulayıcının
    /// okuduğu dosyalar durur (<c>bolum_NNN.json</c>, <c>kurtarma_NNN.json</c>, <c>minioyun_NNN.json</c>; S2 aracı
    /// <c>BolumDogrula</c> aynı klasörü denetler). Numara dosya adından okunur; paket kurulurken çekirdek dosyanın
    /// kendi kimliğiyle karşılaştırır (<see cref="BolumKitapligi.Kur"/>).
    ///
    /// Uygulamayla gelen paketin sürümü 1'dir; sunucu daha yeni sürümü indirir (GDD 8.11.1). Zorluk etiketleri pakette
    /// değil, ortak <c>veri/zorluk_etiketleri.json</c> tablosundadır (<see cref="OyunVerisi.EtiketTablosu"/>).
    /// </summary>
    public static class PaketKlasoru
    {
        /// <summary>Paket klasörlerinin ad öneki: <c>paket_001</c>, <c>paket_002</c> …</summary>
        public const string Onek = "paket_";

        /// <summary>Uygulamayla gelen paketin sürümü.</summary>
        public const int GomuluSurum = 1;

        /// <summary><paramref name="veriKlasoru"/> altındaki paket klasörleri, paket numarasına göre sıralı.</summary>
        public static IReadOnlyList<string> Klasorler(string veriKlasoru)
        {
            if (!Directory.Exists(veriKlasoru))
            {
                return Array.Empty<string>();
            }

            return Directory.GetDirectories(veriKlasoru, Onek + "*")
                .Where(yol => Numara(Path.GetFileName(yol), Onek).HasValue)
                .OrderBy(yol => Numara(Path.GetFileName(yol), Onek).Value)
                .ToList();
        }

        /// <summary>Bir paket klasörünü okur. Dosyalar yalnız okunur; bölümün kendisi kurulurken doğrulanır.</summary>
        /// <exception cref="BolumVerisiHatasi">Klasör adı ya da bir dosya adı numara taşımıyorsa.</exception>
        public static BolumPaketiVerisi Oku(string klasor)
        {
            int paket = Numara(Path.GetFileName(klasor), Onek)
                ?? throw new BolumVerisiHatasi($"'{klasor}' bir paket klasörü değil ({Onek}NNN).");

            var veri = new BolumPaketiVerisi(paket, GomuluSurum);
            Doldur(klasor, "bolum_", veri.Bolumler);
            Doldur(klasor, "kurtarma_", veri.KurtarmaBolumleri);
            Doldur(klasor, "minioyun_", veri.MiniOyunBolumleri);
            return veri;
        }

        private static void Doldur(string klasor, string onek, Dictionary<int, string> hedef)
        {
            foreach (string yol in Directory.GetFiles(klasor, onek + "*.json").OrderBy(y => y, StringComparer.Ordinal))
            {
                int no = Numara(Path.GetFileNameWithoutExtension(yol), onek)
                    ?? throw new BolumVerisiHatasi($"'{Path.GetFileName(yol)}': dosya adı {onek}NNN.json biçiminde olmalı.");
                hedef[no] = File.ReadAllText(yol);
            }
        }

        /// <summary><c>onek</c> + numara biçimindeki addan numarayı okur; uymuyorsa null.</summary>
        internal static int? Numara(string ad, string onek) =>
            ad != null
            && ad.StartsWith(onek, StringComparison.Ordinal)
            && int.TryParse(ad.Substring(onek.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int no)
            && no >= 1
                ? no
                : (int?)null;
    }
}
