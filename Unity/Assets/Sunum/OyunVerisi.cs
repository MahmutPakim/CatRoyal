using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Icerik;
using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Oyunun çalışma anında okuduğu veriler: parametreler.csv, AK bayrakları, uygulamayla gelen bölüm paketleri
    /// (karar K6: <c>veri/paket_NNN/</c>, <see cref="PaketKlasoru"/>) ve örnek bölüm dosyaları (<c>veri/bolumler</c>;
    /// örnek ve test verisi). Dosyalar StreamingAssets/CatRoyal altındadır; editörde VeriEsitleyici onları depo
    /// kökünden kopyalar. StreamingAssets'in dosya olarak okunamadığı platformlarda (Android) önce
    /// <see cref="VeriHazirlayici.Hazirla"/> kalıcı kopyayı hazırlar.
    /// </summary>
    public sealed class OyunVerisi
    {
        private OyunVerisi(
            ParametreTablosu parametreler, AkBayraklari bayraklar, List<string> bolumDosyalari, IReadOnlyList<string> paketKlasorleri)
        {
            Parametreler = parametreler;
            Bayraklar = bayraklar;
            BolumDosyalari = bolumDosyalari;
            PaketKlasorleri = paketKlasorleri;
        }

        public ParametreTablosu Parametreler { get; }
        public AkBayraklari Bayraklar { get; }

        /// <summary>Örnek bölüm dosyalarının (<c>veri/bolumler</c>) tam yolları, ada göre sıralı.</summary>
        public IReadOnlyList<string> BolumDosyalari { get; }

        /// <summary>Uygulamayla gelen paket klasörlerinin (<c>veri/paket_NNN</c>) tam yolları, numaraya göre sıralı.</summary>
        public IReadOnlyList<string> PaketKlasorleri { get; }

        /// <summary>Veri klasörü: StreamingAssets ya da Android'de çıkarılmış kalıcı kopyası (<see cref="VeriHazirlayici"/>).</summary>
        private static string Kok => VeriHazirlayici.VeriKoku;

        public static OyunVerisi Yukle()
        {
            var parametreler = ParametreTablosu.CsvdenOku(File.ReadAllText(Path.Combine(Kok, "parametreler.csv")));

            string bayrakYolu = Path.Combine(Kok, "veri", "ak_bayraklari.json");
            var bayraklar = File.Exists(bayrakYolu)
                ? AkBayraklari.JsondanOku(File.ReadAllText(bayrakYolu))
                : AkBayraklari.Varsayilan;

            string bolumKlasoru = Path.Combine(Kok, "veri", "bolumler");
            var bolumler = Directory.Exists(bolumKlasoru)
                ? Directory.GetFiles(bolumKlasoru, "bolum_*.json").OrderBy(yol => yol).ToList()
                : new List<string>();

            return new OyunVerisi(parametreler, bayraklar, bolumler, PaketKlasoru.Klasorler(Path.Combine(Kok, "veri")));
        }

        /// <summary>Uygulamayla gelen paketi okur (K6). Bölümler kitaplığa kurulurken doğrulanır.</summary>
        /// <exception cref="BolumVerisiHatasi">Klasör ya da dosya adı biçime uymuyorsa.</exception>
        public BolumPaketiVerisi PaketOku(int sira) => PaketKlasoru.Oku(PaketKlasorleri[sira]);

        /// <summary>Örnek bölüm dosyalarının metinleri, ada göre sıralı (deneme paketi bunlardan kurulur).</summary>
        public IReadOnlyList<string> BolumMetinleri() => BolumDosyalari.Select(File.ReadAllText).ToList();

        /// <summary>
        /// Zorluk etiketi tablosu (GDD 8.8.1a): bölüm dosyasından ayrı tutulur; dosya yoksa bütün bölümler normaldir.
        /// </summary>
        public CatRoyal.Cekirdek.Meta.ZorlukEtiketTablosu EtiketTablosu()
        {
            string yol = Path.Combine(Kok, "veri", "zorluk_etiketleri.json");
            return File.Exists(yol)
                ? CatRoyal.Cekirdek.Meta.ZorlukEtiketTablosu.JsondanOku(File.ReadAllText(yol))
                : new CatRoyal.Cekirdek.Meta.ZorlukEtiketTablosu();
        }

        public BolumVerisi BolumOku(int sira) =>
            BolumYukleyici.JsondanOku(File.ReadAllText(BolumDosyalari[sira]), Parametreler);
    }
}
