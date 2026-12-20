using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Hamle;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Sunum.Zamanlama;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Animasyon
{
    /// <summary>
    /// S1-27, E ile G sınırı: <see cref="TahtaGorunumu.OlayBasladi"/>. Oynatma atlansa, görünüm kapansa ya da
    /// oynatmayı başlatan eşyordam durdurulsa bile hamlenin bütün olayları bir kez ve sırayla bildirilir; çok ekranlı
    /// bölümde ekran değişince sonraki olaylar geçiş anında bildirilir ve görünüm yeni ekranın tahtasına geçer.
    /// Ayrıca görünüm 13 sunum_ parametresinin hepsini zamanlayıcı üzerinden okur.
    /// </summary>
    public class OlayBasladiTestleri
    {
        private AnimasyonDuzenegi _d;

        [TearDown]
        public void Temizle()
        {
            _d?.Dispose();
            _d = null;
        }

        private static Konum H(int satir, int sutun) => new Konum(satir, sutun);

        /// <summary>Uzun bir hamle: küre + küre bütün tahtayı halka halka temizler, ardından düşme.</summary>
        private List<Olay> UzunHamle()
        {
            _d = new AnimasyonDuzenegi();
            _d.Koy(H(5, 5), TasTuru.RenkKuresi);
            _d.Koy(H(5, 6), TasTuru.RenkKuresi);
            _d.Gorunum.Esitle();
            var olaylar = new List<Olay>();
            Assert.That(_d.Oturum.Kaydir(H(5, 5), H(5, 6), olaylar), Is.EqualTo(HamleSonucu.Gecerli));
            return olaylar;
        }

        private static IEnumerator Kareler(int adet)
        {
            for (int i = 0; i < adet; i++) yield return null;
        }

        /// <summary>Oynatma başlayıp birkaç olay bildirilene dek bekler; oynatma o arada bittiyse deneme sonuçsuzdur.</summary>
        private static IEnumerator OynatmaOrtasinaKadar(List<Olay> bildirilen, int toplam, TahtaGorunumu gorunum)
        {
            float bitis = Time.realtimeSinceStartup + 10f;
            while (bildirilen.Count < 3 && gorunum.Mesgul && Time.realtimeSinceStartup < bitis)
            {
                yield return null;
            }

            if (!gorunum.Mesgul || bildirilen.Count >= toplam)
            {
                Assert.Inconclusive("Oynatma ortasına yakalanamadı (kare çok uzun)");
            }
        }

        [UnityTest]
        public IEnumerator Atlanan_oynatmada_butun_olaylar_bir_kez_sirayla_bildirilir()
        {
            var olaylar = UzunHamle();
            var bildirilen = new List<Olay>();
            _d.Gorunum.OlayBasladi += bildirilen.Add;

            _d.Gorunum.StartCoroutine(_d.Gorunum.Oynat(olaylar));
            yield return OynatmaOrtasinaKadar(bildirilen, olaylar.Count, _d.Gorunum);

            _d.Gorunum.Atla();
            Assert.That(_d.Gorunum.Mesgul, Is.False);
            Assert.That(bildirilen, Is.EqualTo(olaylar));

            yield return Kareler(2);
            Assert.That(bildirilen, Is.EqualTo(olaylar), "Atlamadan sonra olay gelmez");
            yield return _d.UyumuDogrula("atlama sonrası");
        }

        [UnityTest]
        public IEnumerator Gorunum_kapaninca_kalan_olaylar_bildirilir_acilinca_esitlenir()
        {
            var olaylar = UzunHamle();
            var bildirilen = new List<Olay>();
            _d.Gorunum.OlayBasladi += bildirilen.Add;

            _d.Gorunum.StartCoroutine(_d.Gorunum.Oynat(olaylar));
            yield return OynatmaOrtasinaKadar(bildirilen, olaylar.Count, _d.Gorunum);

            // Bölümden çıkış: denetleyici görünümü kapatır (BolumDenetleyici.BolumOncesineGec).
            _d.Gorunum.gameObject.SetActive(false);
            Assert.That(_d.Gorunum.Mesgul, Is.False);
            Assert.That(bildirilen, Is.EqualTo(olaylar));

            _d.Gorunum.gameObject.SetActive(true);
            yield return _d.UyumuDogrula("yeniden açılınca");
            Assert.That(bildirilen, Is.EqualTo(olaylar));
        }

        [UnityTest]
        public IEnumerator Oynatan_esyordam_durdurulsa_da_oynatma_biter()
        {
            var olaylar = UzunHamle();
            var bildirilen = new List<Olay>();
            _d.Gorunum.OlayBasladi += bildirilen.Add;

            // Denetleyici StopAllCoroutines ile kendi eşyordamlarını durdurabilir; oynatmayı görünüm yürütür, Oynat'ın
            // döndürdüğü eşyordam yalnız bekler.
            _d.Gorunum.StartCoroutine(_d.Gorunum.Oynat(olaylar));
            yield return OynatmaOrtasinaKadar(bildirilen, olaylar.Count, _d.Gorunum);
            _d.Gorunum.StopAllCoroutines();

            float bitis = Time.realtimeSinceStartup + 30f;
            while (_d.Gorunum.Mesgul)
            {
                if (Time.realtimeSinceStartup > bitis) Assert.Fail("Oynatma bitmedi");
                yield return null;
            }

            Assert.That(bildirilen, Is.EqualTo(olaylar));
            yield return _d.UyumuDogrula("eşyordam durdurulduktan sonra");
        }

        [UnityTest]
        public IEnumerator Yeni_oynatma_oncekini_bitirir_olaylar_kaybolmaz()
        {
            var olaylar = UzunHamle();
            var bildirilen = new List<Olay>();
            _d.Gorunum.OlayBasladi += bildirilen.Add;

            _d.Gorunum.StartCoroutine(_d.Gorunum.Oynat(olaylar));
            yield return OynatmaOrtasinaKadar(bildirilen, olaylar.Count, _d.Gorunum);

            var ikinci = new List<Olay> { new HamleSayaciDegisti(10, 2) };
            _d.Gorunum.StartCoroutine(_d.Gorunum.Oynat(ikinci));
            Assert.That(bildirilen, Is.EqualTo(olaylar.Concat(ikinci)));

            float bitis = Time.realtimeSinceStartup + 5f;
            while (_d.Gorunum.Mesgul && Time.realtimeSinceStartup < bitis) yield return null;
            Assert.That(_d.Gorunum.Mesgul, Is.False);
            Assert.That(bildirilen, Is.EqualTo(olaylar.Concat(ikinci)));
            yield return _d.UyumuDogrula("ikinci oynatmadan sonra");
        }

        /// <summary>
        /// GDD 8.9.1: ekran değişince görünüm geçiş beklemesinden sonra yeni ekranın tahtasına geçer. Sonraki olaylar
        /// (yeni ekranın düşmeleri) oynatılmaz, geçiş anında sırayla bildirilir.
        /// </summary>
        [UnityTest]
        public IEnumerator Ekran_degisince_sonraki_olaylar_gecis_aninda_bildirilir_gorunum_yeni_tahtaya_gecer()
        {
            _d = new AnimasyonDuzenegi();
            var yeni = new Tahta(7, 8);
            for (int s = 1; s <= 7; s++)
            {
                for (int t = 1; t <= 8; t++)
                {
                    if (s > 1) yeni[s, t].Tas = yeni.NormalTasUret((s + t) % 3);
                }
            }

            var giren = yeni.NormalTasUret(2);
            yeni[1, 1].Tas = giren;

            var olaylar = new List<Olay>
            {
                new TaslarYerDegistirdi(H(9, 1), H(9, 2)),
                new HamleSayaciDegisti(49, 1),
                new EkranDegisti(2, 1),
                new TasGirdi(giren, H(1, 1), H(1, 1), 1, 1),
                new HedefIlerledi("renk:0", 3),
            };

            var cizelge = _d.Gorunum.Zamanlayici.Hesapla(olaylar);
            var bildirilen = new List<(Olay Olay, double Saat)>();
            _d.Gorunum.OlayBasladi += o => bildirilen.Add((o, _d.Gorunum.OynatmaSaati));
            _d.GuncelTahta = () => yeni;

            _d.Gorunum.StartCoroutine(_d.Gorunum.Oynat(olaylar));
            float enUzunKare = 0f;
            while (_d.Gorunum.Mesgul)
            {
                yield return null;
                enUzunKare = Mathf.Max(enUzunKare, Time.deltaTime);
            }

            Assert.That(bildirilen.Select(b => b.Olay), Is.EqualTo(olaylar));
            Assert.That(bildirilen[3].Saat, Is.GreaterThanOrEqualTo(cizelge[2].Bitis - 1e-6), "Yeni ekranın olayı geçişten önce gelmez");
            Assert.That(bildirilen[3].Saat, Is.LessThan(cizelge[3].Bitis), "Atlanan olay kendi düşmesini beklemez");
            Assert.That(bildirilen[3].Saat - cizelge[2].Bitis, Is.LessThanOrEqualTo(enUzunKare + 1e-4));
            Assert.That(_d.Gorunum.DunyaKonumu(H(1, 1)).x, Is.EqualTo(-3.5f).Within(1e-4), "Görünüm yeni tahtanın boyutlarına geçti");
            yield return _d.UyumuDogrula("ekran değişiminden sonra");
        }

        // ------------------------------------------------------------------ 16 sunum_ parametresi

        /// <summary>
        /// Görünüm süreleri zamanlayıcıdan alır: 16 parametrenin her biri değişince görünümün zamanlayıcısındaki karşılığı
        /// değişir. (İpucu beklemesini denetleyici okur; görünüm de aynı değeri zamanlayıcıdan verir.)
        /// </summary>
        [UnityTest]
        public IEnumerator Gorunum_16_sunum_parametresinin_hepsini_zamanlayicidan_okur()
        {
            var karsiliklar = new Dictionary<string, System.Func<SunumSureleri, double>>
            {
                [SunumParametreAdlari.CizgiIlerlemeHizi] = s => s.CizgiIlerlemeHizi,
                [SunumParametreAdlari.BombaBaslangicGecikmesi] = s => s.BombaBaslangicGecikmesi,
                [SunumParametreAdlari.BombaHalkaArasi] = s => s.BombaHalkaArasi,
                [SunumParametreAdlari.RenkIsinAraligi] = s => s.RenkIsinAraligi,
                [SunumParametreAdlari.RenkKuresiTetikBeklemesi] = s => s.RenkKuresiTetikBeklemesi,
                [SunumParametreAdlari.CiftRenkGecisSuresi] = s => s.CiftRenkGecisSuresi,
                [SunumParametreAdlari.RenkCizgiPatlamaArasi] = s => s.RenkCizgiPatlamaArasi,
                [SunumParametreAdlari.RenkBombaBeklemesi] = s => s.RenkBombaBeklemesi,
                [SunumParametreAdlari.RenkGudumluKalkisArasi] = s => s.RenkGudumluKalkisArasi,
                [SunumParametreAdlari.TahtaTemizlemeHalkaArasi] = s => s.TahtaTemizlemeHalkaArasi,
                [SunumParametreAdlari.DusmeIvmesi] = s => s.DusmeIvmesi,
                [SunumParametreAdlari.DusmeAzamiHizi] = s => s.DusmeAzamiHizi,
                [SunumParametreAdlari.IpucuBeklemeSuresi] = s => s.IpucuBeklemeSuresi,
                [SunumParametreAdlari.GudumluUcusSuresi] = s => s.GudumluUcusSuresi,
                [SunumParametreAdlari.DusmeEsnemeSuresi] = s => s.DusmeEsnemeSuresi,
                [SunumParametreAdlari.DusmeEsnemeGenligi] = s => s.DusmeEsnemeGenligi,
            };
            Assert.That(karsiliklar.Keys, Is.EquivalentTo(SunumParametreAdlari.Hepsi));

            var tablo = AnimasyonDuzenegi.Parametreler;
            var gorunum = new GameObject("ParametreDenemesi").AddComponent<TahtaGorunumu>();
            try
            {
                foreach (var cift in karsiliklar)
                {
                    double eski = tablo.Sayi(cift.Key);
                    double yeni = eski * 1.5 + 0.01;
                    gorunum.Kur(new Tahta(3, 3), tablo.Degistir(cift.Key, yeni));
                    Assert.That(cift.Value(gorunum.Zamanlayici.Sureler), Is.EqualTo(yeni).Within(1e-9), cift.Key);
                    gorunum.Kur(new Tahta(3, 3), tablo);
                    Assert.That(cift.Value(gorunum.Zamanlayici.Sureler), Is.EqualTo(eski).Within(1e-9), cift.Key);
                }
            }
            finally
            {
                Object.Destroy(gorunum.gameObject);
            }

            yield return null;
        }
    }
}
