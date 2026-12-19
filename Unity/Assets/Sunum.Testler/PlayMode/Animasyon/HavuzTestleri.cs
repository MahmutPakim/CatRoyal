using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CatRoyal.Cekirdek.Dinamik;
using CatRoyal.Cekirdek.Hamle;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Animasyon
{
    /// <summary>
    /// S1-29: nesne havuzu ve fark alan <see cref="TahtaGorunumu.Esitle"/>. Havuz ısındıktan sonra hamleler nesne
    /// yok etmez ve yeni nesneyi ancak havuz yetmezse oluşturur; art arda eşitleme nesneleri korur; tek hücre değişince
    /// yalnız onun nesnesi değişir. Geliştirme uyuşmazlık uyarısı bir uyuşmazlıkta bir kez çıkar.
    /// </summary>
    public class HavuzTestleri
    {
        private AnimasyonDuzenegi _d;

        [TearDown]
        public void Temizle()
        {
            _d?.Dispose();
            _d = null;
        }

        /// <summary>Başarısızlık iletisi için olayın türü ve alanları.</summary>
        private static string Yaz(Olay o) => o.GetType().Name + "(" + string.Join(",",
            o.GetType().GetProperties().Select(p => p.Name + "=" + p.GetValue(o))) + ")";

        private Dictionary<int, int> TasNesneleri() =>
            _d.Taslar.Where(c => c.Value != null).ToDictionary(c => c.Key, c => c.Value.GetInstanceID());

        [UnityTest]
        public IEnumerator Isinmadan_sonra_hamleler_nesne_yok_etmez_ve_havuzu_kullanir()
        {
            _d = new AnimasyonDuzenegi();
            var olusturulanlar = new List<int>();

            // Düzeneğin tahtası eşleşmesiz ve hamlesizdir. 5. satırda (5,4) ve (5,6) 1 renklidir, (5,5) 3 renkli:
            // (4,5)'e 1 renk konunca (4,5)↔(5,5) hamlesi 5. satırda üçlü yapar (başka eşleşme doğmaz).
            // Sonraki hamleler tohumlu dolgunun açtığı hamlelerdir.
            _d.Tahta[4, 5].Tas = _d.Tahta.NormalTasUret(1);
            _d.Gorunum.Esitle();
            yield return null;

            for (int i = 0; i < 4; i++)
            {
                var hamleler = OlasiHamleBulucu.Bul(_d.Tahta, yalnizIlki: true);
                Assert.That(hamleler.Count, Is.GreaterThan(0), $"{i + 1}. hamle için olası hamle yok");

                var olaylar = new List<Olay>();
                Assert.That(_d.Oturum.Kaydir(hamleler[0].Cikilan, hamleler[0].Gidilen, olaylar), Is.EqualTo(HamleSonucu.Gecerli));

                var once = _d.NesneKimlikleri();
                int sayacOnce = _d.Gorunum.OlusturulanNesne;
                yield return AnimasyonUyumTestleri.OynatVeDenetle(_d, olaylar);
                yield return _d.UyumuDogrula($"{i + 1}. hamle sonu");

                var (olusturulan, yokEdilen) = AnimasyonDuzenegi.NesneFarki(once, _d.NesneKimlikleri());
                int sayac = _d.Gorunum.OlusturulanNesne - sayacOnce;
                TestContext.Out.WriteLine(
                    $"{i + 1}. hamle: {olaylar.Count} olay, {olusturulan} nesne oluşturuldu (sayaç {sayac}), {yokEdilen} yok edildi; havuzda {_d.Gorunum.HavuzdakiNesne}");

                Assert.That(yokEdilen, Is.EqualTo(0), $"{i + 1}. hamle nesne yok etti");
                Assert.That(sayac, Is.EqualTo(olusturulan), "Görünümün sayacı ile ölçülen oluşturma aynı olmalı");
                Assert.That(_d.Gorunum.UyusmazlikUyarisi, Is.EqualTo(0),
                    $"{i + 1}. hamlenin sonu tahtayla uyuşmadı: " + string.Join(" | ", olaylar.Select(Yaz)));
                olusturulanlar.Add(olusturulan);
            }

            // Isınma ilk hamlededir (patlayan taşlar havuza döner, dolgu onları geri alır); sonraki olağan hamleler
            // hiç nesne oluşturmamalı.
            for (int i = 1; i < olusturulanlar.Count; i++)
            {
                Assert.That(olusturulanlar[i], Is.EqualTo(0),
                    $"{i + 1}. hamle ısınmadan sonra nesne oluşturdu ({string.Join(", ", olusturulanlar)})");
            }

            Assert.That(_d.Gorunum.UyusmazlikUyarisi, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Art_arda_esitleme_nesneleri_korur()
        {
            _d = new AnimasyonDuzenegi();
            yield return null;

            var taslar = TasNesneleri();
            var hepsi = _d.NesneKimlikleri();
            int sayac = _d.Gorunum.OlusturulanNesne;

            _d.Gorunum.Esitle();
            _d.Gorunum.Esitle();
            _d.Gorunum.Esitle();
            yield return null;

            Assert.That(TasNesneleri(), Is.EqualTo(taslar), "Eşitleme taş nesnelerini değiştirdi");
            Assert.That(_d.NesneKimlikleri().SetEquals(hepsi), Is.True, "Eşitleme nesne oluşturdu ya da yok etti");
            Assert.That(_d.Gorunum.OlusturulanNesne, Is.EqualTo(sayac), "Eşitleme nesne oluşturdu");
            yield return _d.UyumuDogrula("art arda eşitleme");
        }

        [UnityTest]
        public IEnumerator Tek_hucre_degisince_yalniz_onun_nesnesi_degisir()
        {
            _d = new AnimasyonDuzenegi();
            yield return null;

            var konum = new Konum(5, 5);
            var eski = _d.Tahta[konum].Tas;
            var once = TasNesneleri();

            // Aynı hücreye başka renkte yeni taş (yeni kimlik).
            var yeni = _d.Tahta.NormalTasUret((eski.Renk + 1) % 4);
            _d.Tahta[konum].Tas = yeni;
            _d.Gorunum.Esitle();

            var sonra = TasNesneleri();
            Assert.That(sonra.ContainsKey(eski.Kimlik), Is.False, "Kalkan taşın nesnesi kalmış");
            Assert.That(sonra.ContainsKey(yeni.Kimlik), Is.True, "Yeni taşın nesnesi yok");
            foreach (var cift in once.Where(c => c.Key != eski.Kimlik))
            {
                Assert.That(sonra.TryGetValue(cift.Key, out var nesne) && nesne == cift.Value, Is.True,
                    $"Değişmeyen taşın (kimlik {cift.Key}) nesnesi değişti");
            }

            Assert.That(sonra.Count, Is.EqualTo(once.Count));
            yield return _d.UyumuDogrula("tek hücre değişimi");
        }

        [UnityTest]
        public IEnumerator Uyusmazlikta_uyari_bir_kez_cikar()
        {
            _d = new AnimasyonDuzenegi();
            yield return null;

            // Görünüme haber vermeden tahtayı değiştir: oynatmanın sonu (boş hamle) tahtayla uyuşmaz.
            var konum = new Konum(5, 5);
            _d.Tahta[konum].Tas = _d.Tahta.NormalTasUret((_d.Tahta[konum].Tas.Renk + 1) % 4);

            LogAssert.Expect(LogType.Warning, new Regex("^" + Regex.Escape(TahtaGorunumu.UyusmazlikUyarisiBasi)));
            yield return _d.Gorunum.Oynat(new List<Olay>());
            Assert.That(_d.Gorunum.UyusmazlikUyarisi, Is.EqualTo(1), "Uyuşmazlık tek bir özet uyarı vermeli");

            // Eşitleme düzeltti: bir sonraki oynatmada uyarı yok.
            yield return _d.Gorunum.Oynat(new List<Olay>());
            Assert.That(_d.Gorunum.UyusmazlikUyarisi, Is.EqualTo(1), "Düzeltilmiş görünüm yeniden uyarı verdi");
            LogAssert.NoUnexpectedReceived();
            yield return _d.UyumuDogrula("uyuşmazlık sonrası");
        }
    }
}
