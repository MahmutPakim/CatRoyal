using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Oyun verisinin (parametreler, bölümler, paketler) okunacağı klasörü hazırlar (S1-34).
    ///
    /// StreamingAssets masaüstünde ve iOS'ta düz bir klasördür, dosya olarak okunur. Android'de (ve WebGL'de) APK'nın
    /// ya da sunucunun içindedir, adresi <c>jar:file://…</c> / <c>http…</c> olur ve <see cref="File"/> ile okunamaz;
    /// klasör de listelenemez. Bu yüzden derlemede veri klasörünün dosya listesi <see cref="DizinDosyasi"/>'na yazılır
    /// (editör: VeriEsitleyici). Böyle bir platformda ilk açılışta (ve içerik değişince) listedeki dosyalar
    /// <see cref="UnityWebRequest"/> ile okunup kalıcı klasöre çıkarılır; oyun veriyi oradan, her platformda aynı
    /// <see cref="File"/> koduyla okur.
    /// </summary>
    public static class VeriHazirlayici
    {
        /// <summary>Veri klasörünün dosya listesi: ilk satır içerik özeti, sonra satır başına göreli yol (/).</summary>
        public const string DizinDosyasi = "dizin.txt";

        /// <summary>Kalıcı kopyada çıkarmanın bittiğini ve hangi içeriğin çıkarıldığını gösteren dosya.</summary>
        public const string TamamDosyasi = ".cikarildi";

        private const string VeriAdi = "CatRoyal";
        private const string OzetOneki = "ozet:";

        /// <summary>StreamingAssets'teki veri klasörünün adresi ya da yolu.</summary>
        public static string KaynakKok => Path.Combine(Application.streamingAssetsPath, VeriAdi);

        /// <summary>StreamingAssets dosya olarak okunamıyor mu (Android, WebGL)?</summary>
        public static bool CikarmaGerekli => AdresMi(Application.streamingAssetsPath);

        /// <summary>Oyunun veriyi okuduğu klasör: StreamingAssets ya da (çıkarma gerekiyorsa) kalıcı kopya.</summary>
        public static string VeriKoku => CikarmaGerekli ? KopyaKoku : KaynakKok;

        private static string KopyaKoku => Path.Combine(Application.persistentDataPath, "Veri", VeriAdi);

        /// <summary>Yol bir adres mi (<c>jar:</c>, <c>file://</c>, <c>http://</c>…)? Adres dosya olarak okunamaz.</summary>
        public static bool AdresMi(string yol) => yol != null && yol.Contains("://");

        // ------------------------------------------------------------------ Dizin

        /// <summary>
        /// Klasördeki veri dosyalarının dizin metnini üretir (editör ve testler; çalışma anında kullanılmaz). Unity'nin
        /// <c>.meta</c> dosyaları ve dizin dosyasının kendisi girmez. Özet, yolların ve içeriklerin SHA-256'sıdır:
        /// içerik değişince kalıcı kopya yenilenir.
        /// </summary>
        public static string DizinUret(string kok)
        {
            var yollar = Directory.GetFiles(kok, "*", SearchOption.AllDirectories)
                .Select(y => Goreli(kok, y))
                .Where(y => !y.EndsWith(".meta", StringComparison.Ordinal)
                            && y != DizinDosyasi
                            && !Path.GetFileName(y).StartsWith(".", StringComparison.Ordinal))
                .OrderBy(y => y, StringComparer.Ordinal)
                .ToList();

            using (var sha = SHA256.Create())
            {
                foreach (string yol in yollar)
                {
                    byte[] ad = Encoding.UTF8.GetBytes(yol + "\n");
                    sha.TransformBlock(ad, 0, ad.Length, null, 0);
                    byte[] icerik = File.ReadAllBytes(Path.Combine(kok, yol));
                    sha.TransformBlock(icerik, 0, icerik.Length, null, 0);
                }

                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                string ozet = BitConverter.ToString(sha.Hash).Replace("-", string.Empty).ToLowerInvariant();
                var metin = new StringBuilder(OzetOneki).Append(ozet).Append('\n');
                foreach (string yol in yollar)
                {
                    metin.Append(yol).Append('\n');
                }

                return metin.ToString();
            }
        }

        /// <summary>Dizin metnini okur: içerik özeti ve göreli yollar.</summary>
        /// <exception cref="FormatException">Metin dizin biçiminde değilse ya da güvensiz bir yol içeriyorsa.</exception>
        public static (string Ozet, IReadOnlyList<string> Yollar) DizinOku(string metin)
        {
            var satirlar = (metin ?? string.Empty).Replace("\r", string.Empty).Split('\n')
                .Where(s => s.Length > 0).ToList();
            if (satirlar.Count == 0 || !satirlar[0].StartsWith(OzetOneki, StringComparison.Ordinal))
            {
                throw new FormatException("Veri dizini okunamadı: özet satırı yok.");
            }

            var yollar = satirlar.Skip(1).ToList();
            foreach (string yol in yollar)
            {
                // Yol kopya klasörünün dışına çıkamaz.
                if (Path.IsPathRooted(yol) || yol.Split('/').Any(p => p == ".." || p.Length == 0))
                {
                    throw new FormatException("Veri dizininde güvensiz yol: " + yol);
                }
            }

            return (satirlar[0].Substring(OzetOneki.Length), yollar);
        }

        // ------------------------------------------------------------------ Çıkarma

        /// <summary>Kopya klasöründe bu özetin çıkarılması tamamlanmış mı?</summary>
        public static bool Guncel(string hedef, string ozet)
        {
            string tamam = Path.Combine(hedef, TamamDosyasi);
            return File.Exists(tamam) && File.ReadAllText(tamam) == ozet;
        }

        /// <summary>
        /// Oyun açılırken çağrılır: çıkarma gerekmiyorsa hemen biter. Gerekiyorsa dizini okur, kopya güncel değilse
        /// dosyaları çıkarır.
        /// </summary>
        /// <param name="bitti">Bitince çağrılır: hata metni ya da başarıda null.</param>
        public static IEnumerator Hazirla(Action<string> bitti) =>
            CikarmaGerekli ? Cikar(KaynakKok, KopyaKoku, bitti) : Bos(bitti);

        private static IEnumerator Bos(Action<string> bitti)
        {
            bitti?.Invoke(null);
            yield break;
        }

        /// <summary>
        /// <paramref name="kaynak"/> adresindeki (ya da klasöründeki) veriyi dizinine göre <paramref name="hedef"/>
        /// klasörüne çıkarır. Kopya zaten aynı özetteyse bir şey yapmaz. Yarıda kalan çıkarma bir sonraki açılışta
        /// baştan yapılır: tamam dosyası en son yazılır.
        /// </summary>
        public static IEnumerator Cikar(string kaynak, string hedef, Action<string> bitti)
        {
            string dizinMetni = null;
            string hata = null;
            yield return Oku(Birlestir(kaynak, DizinDosyasi), veri => dizinMetni = Encoding.UTF8.GetString(veri), h => hata = h);
            if (hata != null)
            {
                bitti?.Invoke("Veri dizini okunamadı: " + hata);
                yield break;
            }

            string ozet;
            IReadOnlyList<string> yollar;
            try
            {
                (ozet, yollar) = DizinOku(dizinMetni);
            }
            catch (FormatException e)
            {
                bitti?.Invoke(e.Message);
                yield break;
            }

            if (Guncel(hedef, ozet))
            {
                bitti?.Invoke(null);
                yield break;
            }

            // Eski kopya bütünüyle kalkar: içerikten silinen dosya kopyada kalmasın.
            string gecici = hedef + ".yeni";
            try
            {
                if (Directory.Exists(gecici)) Directory.Delete(gecici, true);
                Directory.CreateDirectory(gecici);
            }
            catch (IOException e)
            {
                bitti?.Invoke(e.Message);
                yield break;
            }

            foreach (string yol in yollar)
            {
                byte[] icerik = null;
                yield return Oku(Birlestir(kaynak, yol), veri => icerik = veri, h => hata = h);
                if (hata != null)
                {
                    bitti?.Invoke(yol + " okunamadı: " + hata);
                    yield break;
                }

                string dosya = Path.Combine(gecici, yol.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(dosya));
                File.WriteAllBytes(dosya, icerik);
            }

            try
            {
                File.WriteAllText(Path.Combine(gecici, TamamDosyasi), ozet);
                if (Directory.Exists(hedef)) Directory.Delete(hedef, true);
                Directory.CreateDirectory(Path.GetDirectoryName(hedef));
                Directory.Move(gecici, hedef);
            }
            catch (IOException e)
            {
                bitti?.Invoke(e.Message);
                yield break;
            }

            bitti?.Invoke(null);
        }

        private static string Birlestir(string kok, string goreli) =>
            AdresMi(kok) ? kok.TrimEnd('/') + "/" + goreli : Path.Combine(kok, goreli.Replace('/', Path.DirectorySeparatorChar));

        private static IEnumerator Oku(string yol, Action<byte[]> veri, Action<string> hata)
        {
            if (!AdresMi(yol))
            {
                // Düz klasör (masaüstü denemesi): doğrudan dosyadan.
                try
                {
                    veri(File.ReadAllBytes(yol));
                }
                catch (IOException e)
                {
                    hata(e.Message);
                }

                yield break;
            }

            using (var istek = UnityWebRequest.Get(yol))
            {
                yield return istek.SendWebRequest();
                if (istek.result != UnityWebRequest.Result.Success)
                {
                    hata(istek.error);
                }
                else
                {
                    veri(istek.downloadHandler.data);
                }
            }
        }

        private static string Goreli(string kok, string yol) =>
            yol.Substring(kok.TrimEnd(Path.DirectorySeparatorChar, '/').Length + 1).Replace(Path.DirectorySeparatorChar, '/');
    }
}
