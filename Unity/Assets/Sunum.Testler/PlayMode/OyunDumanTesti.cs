using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Dinamik;
using CatRoyal.Cekirdek.Model;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler
{
    /// <summary>
    /// S1-07 duman testi: sahne açılır, ilk bölüm başlar, çekirdeğin bulduğu ilk olası hamle oynanır, animasyon bitince
    /// görünümdeki taşlar çekirdekteki tahtayla karşılaştırılır. Sahneye erişim yalnız <see cref="OyunSahnesiErisimi"/> içindedir.
    /// </summary>
    public class OyunDumanTesti
    {
        private OyunSahnesiErisimi _oyun;

        [TearDown]
        public void Temizle()
        {
            _oyun?.Dispose();
            _oyun = null;
        }

        [UnityTest]
        public IEnumerator Ilk_hamle_sonrasi_gorunum_tahtayla_ayni()
        {
            _oyun = new OyunSahnesiErisimi();
            yield return _oyun.Ac();

            yield return Bekle(() => _oyun.BolumOncesiHazir || _oyun.Hata != null, 5f, "Bölüm öncesi ekranı gelmedi");
            Assert.That(_oyun.Hata, Is.Null, "Sahne hata verdi");

            _oyun.BolumuBaslat();
            Assert.That(_oyun.BolumBasladi, Is.True, "Bölüm başlamadı (can yok mu?)");
            Assert.That(_oyun.Hata, Is.Null);

            // Başlangıçta da, taşlar tahtaya döküldükten sonra, görünüm tahtayla aynı olmalı.
            yield return Bekle(() => !_oyun.Gorunum.GirisSuruyor, 3f, "Taşların girişi bitmedi");
            yield return null;
            GorunumuDogrula("başlangıç");

            // Çekirdeğin kendi bulucusu: kural burada yazılmaz.
            var hamleler = OlasiHamleBulucu.Bul(_oyun.Tahta, yalnizIlki: true);
            Assert.That(hamleler.Count, Is.GreaterThan(0), "Başlangıç tahtasında olası hamle yok");
            int hamleOnce = _oyun.Oturum.YapilanHamle;
            string tahtaOnce = Ozet(_oyun.Tahta);

            _oyun.HamleOyna(hamleler[0].Cikilan, hamleler[0].Gidilen);
            Assert.That(_oyun.Oturum.YapilanHamle, Is.EqualTo(hamleOnce + 1), "Hamle çekirdekte sayılmadı");

            // Animasyon bitene dek bekle (Mesgul) ve görünümün eşitlenmesi için bir kare ver.
            yield return Bekle(() => !_oyun.Gorunum.Mesgul, 30f, "Hamle animasyonu bitmedi");
            yield return null;
            yield return null;

            Assert.That(Ozet(_oyun.Tahta), Is.Not.EqualTo(tahtaOnce), "Hamle tahtayı değiştirmedi");
            GorunumuDogrula("hamle sonrası");

            // S1-29: oynatmanın sonu eşitlemeden önce de tahtayla aynı olmalı (geliştirme uyuşmazlık uyarısı yok).
            Assert.That(_oyun.Gorunum.UyusmazlikUyarisi, Is.EqualTo(0), "Duman testinde uyuşmazlık uyarısı çıktı");
        }

        private static string Ozet(Tahta tahta) =>
            string.Join(",", tahta.TumKonumlar().Select(k => tahta[k].Tas == null ? "-" : tahta[k].Tas.Kimlik.ToString()));

        private static IEnumerator Bekle(System.Func<bool> kosul, float saniye, string mesaj)
        {
            float bitis = Time.realtimeSinceStartup + saniye;
            while (!kosul())
            {
                if (Time.realtimeSinceStartup > bitis)
                {
                    Assert.Fail(mesaj + " (" + saniye + " sn)");
                }

                yield return null;
            }
        }

        /// <summary>Görünümdeki taşlar çekirdek tahtayla hücre hücre karşılaştırılır.</summary>
        private void GorunumuDogrula(string an)
        {
            var tahta = _oyun.Tahta;
            var gorunum = _oyun.Gorunum;
            var taslar = _oyun.GorunumTaslari();

            var beklenen = tahta.TumKonumlar().Where(k => tahta[k].Oynanabilir && tahta[k].Tas != null).ToList();
            Assert.That(beklenen.Count, Is.GreaterThan(0));

            // 1. Sayı: görünümdeki canlı taş nesneleri = tahtadaki taşlar.
            var canli = taslar.Where(c => c.Value != null).ToList();
            Assert.That(canli.Count, Is.EqualTo(beklenen.Count), an + ": taş sayısı");

            // Taş köküne bağlı etkin nesne sayısı da aynı olmalı (artık taş nesnesi kalmamalı).
            int kokCocuk = _oyun.TasKoku.Cast<Transform>().Count(t => t != null && t.gameObject.activeInHierarchy);
            Assert.That(kokCocuk, Is.EqualTo(beklenen.Count), an + ": taş köküne bağlı nesne sayısı");

            // 2. Hücre hücre: kimlik, konum ve (tür, renk) -> görünüm tutarlılığı.
            var gorunumBicimi = new Dictionary<string, (string ad, Sprite sprite, Color renk)>();
            foreach (var konum in beklenen)
            {
                var tas = tahta[konum].Tas;
                Assert.That(taslar.TryGetValue(tas.Kimlik, out var nesne) && nesne != null, Is.True,
                    $"{an}: {konum} hücresindeki taşın (kimlik {tas.Kimlik}) görünümü yok");

                var beklenenKonum = gorunum.DunyaKonumu(konum);
                Assert.That(Vector3.Distance(nesne.transform.position, beklenenKonum), Is.LessThan(0.01f),
                    $"{an}: {konum} hücresindeki taş yanlış yerde");

                var cizici = nesne.GetComponent<SpriteRenderer>();
                Assert.That(cizici, Is.Not.Null, $"{an}: {konum} taşında çizici yok");

                // Aynı (tür, renk) her yerde aynı biçimde çizilmeli; farklı normal renkler farklı görünmeli.
                string anahtar = tas.Tur + ":" + tas.Renk + ":" + tas.CizgiYonu;
                var bicim = (nesne.name, cizici.sprite, cizici.color);
                if (gorunumBicimi.TryGetValue(anahtar, out var onceki))
                {
                    Assert.That(bicim, Is.EqualTo(onceki), $"{an}: aynı tür/renkli taşlar farklı çizilmiş ({anahtar})");
                }
                else
                {
                    gorunumBicimi[anahtar] = bicim;
                }
            }

            // Taş görseli varsa renkler görselde ayrılır (ton beyaz kalır); yoksa yer tutucu tonla: ikisi birlikte farklı olmalı.
            var normalRenkler = gorunumBicimi.Where(c => c.Key.StartsWith("Normal:")).Select(c => (c.Value.sprite, c.Value.renk)).ToList();
            Assert.That(normalRenkler.Distinct().Count(), Is.EqualTo(normalRenkler.Count), an + ": farklı renkli taşlar aynı görünüyor");

            // 3. Tahtada olmayan taşın görünümü kalmamış olmalı.
            var kimlikler = new HashSet<int>(beklenen.Select(k => tahta[k].Tas.Kimlik));
            foreach (var cift in canli)
            {
                Assert.That(kimlikler.Contains(cift.Key), Is.True, $"{an}: tahtada olmayan taş görünümde duruyor (kimlik {cift.Key})");
            }
        }
    }
}
