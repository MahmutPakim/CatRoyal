using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CatRoyal.Cekirdek;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Rastgelelik;
using CatRoyal.Cekirdek.Yapilandirma;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler.Animasyon
{
    /// <summary>
    /// S1-27 deneme düzeneği: çalışma anında kurulan 9×9 tahta, gerçek çekirdek oturumu (düşme, dolgu, kaskad) ve
    /// bir <see cref="TahtaGorunumu"/>. Bölüm dosyası okunmaz, yazılmaz. Görünümün özel alanları yalnız burada,
    /// yansımayla okunur.
    /// </summary>
    internal sealed class AnimasyonDuzenegi : IDisposable
    {
        private const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic;

        private static ParametreTablosu _parametreler;

        private readonly Camera _kamera;

        public static ParametreTablosu Parametreler =>
            _parametreler ??= ParametreTablosu.CsvdenOku(File.ReadAllText(
                Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "parametreler.csv"))));

        /// <param name="ciftRenk">Çift renk modu (GDD 3.6.1): bütün küreler çift renk küresidir.</param>
        public AnimasyonDuzenegi(bool ciftRenk = false, int tohum = 7, ParametreTablosu parametreler = null)
        {
            // Eşleşmesiz başlangıç: satırda iki renk sırayla, sütunda dört renk sırayla (3'lü ve kare yok).
            var tahta = new Tahta(9, 9);
            for (int s = 1; s <= 9; s++)
            {
                for (int t = 1; t <= 9; t++)
                {
                    tahta[s, t].Tas = tahta.NormalTasUret((s + (2 * t)) % 4);
                    tahta[s, t].Giris = s == 1;
                }
            }

            var baglam = new OyunBaglami(tahta, AkBayraklari.Varsayilan, Parametreler, new TohumluRastgele(tohum))
            {
                Renkler = new[] { 0, 1, 2, 3 },
                CiftRenkModu = ciftRenk,
            };

            // Ulaşılmayacak bir hedef: bölüm hamleyle bitmez.
            Oturum = new BolumOturumu(baglam, 50, new[] { new Hedef(Hedef.RenkTuru(0), 9999) });

            // Editörde Test Runner'dan tek tek çalıştırılınca Game görünümünde izlenebilsin.
            if (Camera.main == null)
            {
                _kamera = new GameObject("DenemeKamerasi").AddComponent<Camera>();
                _kamera.tag = "MainCamera";
                _kamera.orthographic = true;
                _kamera.orthographicSize = 5.6f;
                _kamera.clearFlags = CameraClearFlags.SolidColor;
                _kamera.backgroundColor = new Color(0.09f, 0.10f, 0.14f);
                _kamera.transform.position = new Vector3(0f, 0f, -10f);
            }

            Gorunum = new GameObject("DenemeTahtasi").AddComponent<TahtaGorunumu>();
            Gorunum.Kur(tahta, parametreler ?? Parametreler);
            Gorunum.GuncelTahta = () => GuncelTahta();
            GuncelTahta = () => Oturum.Baglam.Tahta;
        }

        public BolumOturumu Oturum { get; }

        public TahtaGorunumu Gorunum { get; }

        /// <summary>Görünümün eşitlenmesi gereken tahta; ekran değişimi denemesinde değiştirilir.</summary>
        public Func<Tahta> GuncelTahta { get; set; }

        public Tahta Tahta => Oturum.Baglam.Tahta;

        /// <summary>Hücreye özel taş koyar (görünüm <see cref="TahtaGorunumu.Esitle"/> ile yenilenmeli).</summary>
        public Tas Koy(Konum konum, TasTuru tur, Yon? yon = null)
        {
            var tas = Tahta.OzelTasUret(tur, yon);
            Tahta[konum].Tas = tas;
            return tas;
        }

        public Dictionary<int, GameObject> Taslar => (Dictionary<int, GameObject>)typeof(TahtaGorunumu).GetField("_taslar", Ozel).GetValue(Gorunum);

        public Dictionary<int, Konum> TasKonumlari => (Dictionary<int, Konum>)typeof(TahtaGorunumu).GetField("_tasKonumlari", Ozel).GetValue(Gorunum);

        public Transform TasKoku => (Transform)typeof(TahtaGorunumu).GetField("_tasKoku", Ozel).GetValue(Gorunum);

        public Transform EfektKoku => (Transform)typeof(TahtaGorunumu).GetField("_efektKoku", Ozel).GetValue(Gorunum);

        /// <summary>
        /// Görünümün altındaki bütün nesnelerin (havuzdakiler dahil) Unity kimlikleri. İki an arasındaki farkı
        /// <see cref="NesneFarki"/> verir: yeni kimlik = oluşturulan, kaybolan kimlik = yok edilen nesne (S1-29).
        /// </summary>
        public HashSet<int> NesneKimlikleri() =>
            new HashSet<int>(Gorunum.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject.GetInstanceID()));

        public static (int Olusturulan, int YokEdilen) NesneFarki(HashSet<int> once, HashSet<int> sonra) =>
            (sonra.Count(k => !once.Contains(k)), once.Count(k => !sonra.Contains(k)));

        /// <summary>
        /// Oynatma sürerken her an geçerli olması gereken eşleme kuralı: görünümde bir hücreyi en çok bir taş tutar
        /// ve eşlenen her taşın nesnesi vardır.
        /// </summary>
        public void EslemeyiDenetle(string an)
        {
            var konumlar = TasKonumlari;
            var cakisan = konumlar.GroupBy(c => c.Value).FirstOrDefault(g => g.Count() > 1);
            Assert.That(cakisan, Is.Null,
                $"{an}: {cakisan?.Key} hücresini birden çok taş tutuyor ({string.Join(",", cakisan?.Select(c => c.Key) ?? Enumerable.Empty<int>())})");
            foreach (var kimlik in konumlar.Keys)
            {
                Assert.That(Taslar.TryGetValue(kimlik, out var nesne) && nesne != null, Is.True, $"{an}: {kimlik} eşli ama nesnesi yok");
            }
        }

        /// <summary>
        /// Hamle sonu uyumu: görünümdeki taşlar tahtadakilerle kimlik, hücre ve dünya konumu olarak aynı; fazla taş,
        /// artık nesne ve artık efekt yok. Yok etme kare sonunda olduğundan iki kare bekler.
        /// </summary>
        public IEnumerator UyumuDogrula(string an)
        {
            var tahta = GuncelTahta();
            var beklenen = tahta.TumKonumlar().Where(k => tahta[k].Oynanabilir && tahta[k].Tas != null).ToList();
            var kimlikler = new HashSet<int>(beklenen.Select(k => tahta[k].Tas.Kimlik));

            var canli = Taslar.Where(c => c.Value != null).ToList();
            Assert.That(canli.Count, Is.EqualTo(beklenen.Count), an + ": taş sayısı");
            foreach (var konum in beklenen)
            {
                var tas = tahta[konum].Tas;
                Assert.That(Taslar.TryGetValue(tas.Kimlik, out var nesne) && nesne != null, Is.True, $"{an}: {konum} taşının (kimlik {tas.Kimlik}) görünümü yok");
                Assert.That(TasKonumlari.TryGetValue(tas.Kimlik, out var hucre) && hucre == konum, Is.True, $"{an}: {konum} taşı görünümde başka hücrede");
                Assert.That(Vector3.Distance(nesne.transform.position, Gorunum.DunyaKonumu(konum)), Is.LessThan(0.01f), $"{an}: {konum} taşı yanlış yerde");
                Assert.That(nesne.transform.localScale.x, Is.GreaterThan(0.1f), $"{an}: {konum} taşı küçülmüş kalmış");
            }

            foreach (var cift in canli)
            {
                Assert.That(kimlikler.Contains(cift.Key), Is.True, $"{an}: tahtada olmayan taş görünümde (kimlik {cift.Key})");
            }

            yield return null;
            yield return null;

            int kokCocuk = TasKoku.Cast<Transform>().Count(t => t != null && t.gameObject.activeInHierarchy);
            Assert.That(kokCocuk, Is.EqualTo(beklenen.Count), an + ": taş köküne bağlı nesne sayısı");
            Assert.That(EfektKoku.childCount, Is.EqualTo(0), an + ": oynatma bittiği hâlde efekt kalmış");
        }

        public void Dispose()
        {
            if (Gorunum != null)
            {
                UnityEngine.Object.Destroy(Gorunum.gameObject);
            }

            if (_kamera != null)
            {
                UnityEngine.Object.Destroy(_kamera.gameObject);
            }
        }
    }
}
