using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CatRoyal.Cekirdek.Yapilandirma;
using UnityEditor;
using UnityEngine;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// "CatRoyal → Eksik Görselleri Listele" (S1-11): şartnamedeki her anahtarın dosyasının olup olmadığına bakar;
    /// dosyası olmayanlar oyunda kodla çizilen yer tutucuyla görünür. Oyun çalışırken ayrıca o oturumda gerçekten
    /// yer tutucuyla çizilen anahtarları da sayar.
    /// </summary>
    public static class GorselListesi
    {
        /// <summary>Raporun sayıları (testlerde ve menüde kullanılır).</summary>
        public sealed class Sonuc
        {
            public int Toplam;
            public int DosyaIleCizilen;
            public int YerTutucuIleCizilen;
            public int Ayrilmis;
            public int TanimsizDosya;
            public string Metin;
        }

        [MenuItem("CatRoyal/Eksik Görselleri Listele")]
        public static void Listele()
        {
            var sonuc = Uret();
            Debug.Log(sonuc.Metin);
        }

        /// <summary>
        /// Şartnamedeki anahtarları Araclar/GorselUret/katalog.json dosyasına yazar. AI görsel hattı (gorsel_uret.py)
        /// ölçüleri ve kenar paylarını buradan okur; böylece katalogla ayrışmaz.
        /// </summary>
        [MenuItem("CatRoyal/Görsel Kataloğunu Dışa Aktar (AI hattı)")]
        public static void KataloguDisaAktar()
        {
            var tanimlar = GorselKatalogu.Tanimlar(ParametreleriOku());
            var sb = new StringBuilder();
            sb.Append("[\n");
            for (int i = 0; i < tanimlar.Count; i++)
            {
                var t = tanimlar[i];
                sb.Append("  {\"anahtar\": \"").Append(t.Anahtar)
                    .Append("\", \"grup\": \"").Append(t.Grup)
                    .Append("\", \"aciklama\": \"").Append(t.Aciklama.Replace("\\", "\\\\").Replace("\"", "\\\""))
                    .Append("\", \"genislik\": ").Append(t.Genislik)
                    .Append(", \"yukseklik\": ").Append(t.Yukseklik)
                    .Append(", \"kenar_payi\": ").Append(t.KenarPayi)
                    .Append(", \"dokuz_dilim\": ").Append(t.DokuzDilim ? "true" : "false")
                    .Append(", \"kullaniliyor\": ").Append(t.YerTutucuVar ? "true" : "false")
                    .Append(i < tanimlar.Count - 1 ? "},\n" : "}\n");
            }

            sb.Append("]\n");
            string yol = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Araclar", "GorselUret", "katalog.json"));
            Directory.CreateDirectory(Path.GetDirectoryName(yol));
            File.WriteAllText(yol, sb.ToString(), new UTF8Encoding(false));
            Debug.Log("Görsel kataloğu yazıldı: " + yol + " (" + tanimlar.Count + " anahtar)");
        }

        public static Sonuc Uret()
        {
            GorselKatalogu.OnbellegiSifirla();
            var tanimlar = GorselKatalogu.Tanimlar(ParametreleriOku());
            var sonuc = new Sonuc();
            var eksikler = new List<GorselTanimi>();
            var ayrilmislar = new List<GorselTanimi>();
            var bilinenler = new HashSet<string>();

            foreach (var tanim in tanimlar)
            {
                bilinenler.Add(tanim.Anahtar);
                if (!tanim.YerTutucuVar)
                {
                    sonuc.Ayrilmis++;
                    ayrilmislar.Add(tanim);
                    continue;
                }

                sonuc.Toplam++;
                if (GorselKatalogu.DosyaVarMi(tanim.Anahtar))
                {
                    sonuc.DosyaIleCizilen++;
                }
                else
                {
                    sonuc.YerTutucuIleCizilen++;
                    eksikler.Add(tanim);
                }
            }

            var tanimsizlar = TanimsizDosyalar();
            sonuc.TanimsizDosya = tanimsizlar.Count;

            var sb = new StringBuilder();
            sb.AppendLine("CatRoyal görsel durumu: " + sonuc.Toplam + " anahtar; " + sonuc.DosyaIleCizilen + " dosyalı, " +
                          sonuc.YerTutucuIleCizilen + " yer tutucuyla çiziliyor (eksik).");

            foreach (var grup in eksikler.GroupBy(t => t.Grup))
            {
                sb.AppendLine();
                sb.AppendLine("[" + grup.Key + "] eksik " + grup.Count() + ":");
                foreach (var tanim in grup)
                {
                    sb.AppendLine("  " + tanim.Anahtar + "  ->  " + tanim.VarlikYolu + "  (" + tanim.Genislik + "x" + tanim.Yukseklik + ")");
                }
            }

            if (ayrilmislar.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Ayrılmış (henüz kullanılmıyor, sayılmadı) " + ayrilmislar.Count + ": " + string.Join(", ", ayrilmislar.Select(t => t.Anahtar)));
            }

            if (tanimsizlar.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Anahtar şemasına uymayan dosya " + tanimsizlar.Count + " (oyunda hiçbir yerde kullanılmaz):");
                foreach (string yol in tanimsizlar)
                {
                    sb.AppendLine("  " + yol);
                }
            }

            if (Application.isPlaying)
            {
                var calisan = GorselKatalogu.YerTutucuylaCizilenler.OrderBy(a => a).ToList();
                sb.AppendLine();
                sb.AppendLine("Bu oyun oturumunda yer tutucuyla çizilen anahtar: " + calisan.Count);
                foreach (string anahtar in calisan)
                {
                    sb.AppendLine("  " + anahtar);
                }
            }

            sonuc.Metin = sb.ToString();
            return sonuc;
        }

        private static ParametreTablosu ParametreleriOku()
        {
            string yol = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "parametreler.csv"));
            return File.Exists(yol) ? ParametreTablosu.CsvdenOku(File.ReadAllText(yol)) : null;
        }

        private static List<string> TanimsizDosyalar()
        {
            var sonuc = new List<string>();
            string klasor = GorselKatalogu.VarlikKlasoru;
            if (!Directory.Exists(klasor))
            {
                return sonuc;
            }

            foreach (string dosya in Directory.GetFiles(klasor, "*", SearchOption.AllDirectories))
            {
                if (dosya.EndsWith(".meta") || Path.GetFileName(dosya).StartsWith("."))
                {
                    continue;
                }

                string yol = dosya.Replace('\\', '/');
                if (GorselKatalogu.TanimBul(GorselIceAktarici.AnahtarOlustur(yol)) == null)
                {
                    sonuc.Add(yol);
                }
            }

            return sonuc;
        }
    }
}
