using System;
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
    /// S1-27: özel taşlar ve kombinasyonlar çizelgeyle oynatılır. Her senaryoda (1) oynatma sürerken görünümde her
    /// hücreyi en çok bir taş tutar, (2) her olay <see cref="TahtaGorunumu.OlayBasladi"/> ile tam bir kez, liste
    /// sırasıyla ve çizelgedeki başlangıcında (en çok bir kare sonra) bildirilir, (3) hamle sonunda görünüm tahtayla
    /// aynıdır. S1-29: (4) hamle boyunca hiçbir nesne yok edilmez (havuz), (5) geliştirme uyuşmazlık uyarısı çıkmaz:
    /// oynatmanın sonu eşitlemeden önce de tahtayla aynıdır. Tahtalar çalışma anında kurulur.
    /// </summary>
    public class AnimasyonUyumTestleri
    {
        private AnimasyonDuzenegi _d;

        [TearDown]
        public void Temizle()
        {
            _d?.Dispose();
            _d = null;
        }

        private static Konum H(int satir, int sutun) => new Konum(satir, sutun);

        private static readonly Konum Orta = new Konum(5, 5);
        private static readonly Konum Sag = new Konum(5, 6);

        // ------------------------------------------------------------------ Tek özel taşlar

        [UnityTest]
        public IEnumerator Cizgi_tasi() => Senaryo(
            d => d.Koy(Orta, TasTuru.Cizgi, Yon.Yatay),
            (d, o) => d.Oturum.Dokun(Orta, o),
            o => o.OfType<HucreVuruldu>().Count(v => v.Tur == VurusTuru.Cizgi) >= 8);

        [UnityTest]
        public IEnumerator Bomba_tasi_halkalari() => Senaryo(
            d => d.Koy(Orta, TasTuru.Bomba),
            (d, o) => d.Oturum.Dokun(Orta, o),
            o => o.OfType<HucreVuruldu>().Where(v => v.Tur == VurusTuru.Bomba).Select(v => v.Adim).Distinct().Count() == 3);

        [UnityTest]
        public IEnumerator Gudumlu_tas() => Senaryo(
            d => d.Koy(Orta, TasTuru.Gudumlu),
            (d, o) => d.Oturum.Dokun(Orta, o),
            o => o.OfType<GudumluKalkti>().Any() && o.OfType<GudumluIndi>().Any());

        [UnityTest]
        public IEnumerator Renk_kuresi_ardisik_isinlar() => Senaryo(
            d => d.Koy(Orta, TasTuru.RenkKuresi),
            (d, o) => d.Oturum.Kaydir(Orta, Sag, o),
            o => o.OfType<IsinGonderildi>().Count() >= 2 && o.OfType<RenkKuresiTukendi>().Any());

        [UnityTest]
        public IEnumerator Zincirle_vurulan_kure_bekler() => Senaryo(
            d =>
            {
                d.Koy(H(5, 2), TasTuru.Cizgi, Yon.Yatay);
                d.Koy(H(5, 7), TasTuru.RenkKuresi);
            },
            (d, o) => d.Oturum.Dokun(H(5, 2), o),
            o => o.OfType<RenkKuresiTetiklendi>().Any()
                && o.OfType<RenkSecildi>().Any(r => r.Kure != null)
                && o.OfType<IsinGonderildi>().Any());

        [UnityTest]
        public IEnumerator Cift_renk_kuresi_renk_gecisi() => Senaryo(
            d => d.Koy(Orta, TasTuru.RenkKuresi),
            (d, o) => d.Oturum.Dokun(Orta, o),
            o => o.OfType<RenkSecildi>().Any(r => r.RenkSirasi == 2),
            ciftRenk: true);

        // ------------------------------------------------------------------ On kombinasyon

        [UnityTest]
        public IEnumerator Cizgi_cizgi() => Kombinasyon(TasTuru.Cizgi, TasTuru.Cizgi, KombinasyonTuru.CizgiCizgi);

        [UnityTest]
        public IEnumerator Cizgi_bomba() => Kombinasyon(TasTuru.Cizgi, TasTuru.Bomba, KombinasyonTuru.BombaCizgi);

        [UnityTest]
        public IEnumerator Bomba_bomba() => Kombinasyon(TasTuru.Bomba, TasTuru.Bomba, KombinasyonTuru.BombaBomba);

        [UnityTest]
        public IEnumerator Gudumlu_cizgi() => Kombinasyon(TasTuru.Gudumlu, TasTuru.Cizgi, KombinasyonTuru.GudumluCizgi);

        [UnityTest]
        public IEnumerator Gudumlu_bomba() => Kombinasyon(TasTuru.Gudumlu, TasTuru.Bomba, KombinasyonTuru.GudumluBomba);

        [UnityTest]
        public IEnumerator Gudumlu_gudumlu() => Kombinasyon(TasTuru.Gudumlu, TasTuru.Gudumlu, KombinasyonTuru.GudumluGudumlu);

        [UnityTest]
        public IEnumerator Kure_cizgi_donusenler_sirayla_patlar() => Kombinasyon(
            TasTuru.RenkKuresi, TasTuru.Cizgi, KombinasyonTuru.KureCizgi,
            o => o.OfType<OzelTasEtkinlesti>().Count(e => e.Tetik == Tetik.Donusum && e.Tas.Tur == TasTuru.Cizgi) >= 2);

        [UnityTest]
        public IEnumerator Kure_bomba() => Kombinasyon(
            TasTuru.RenkKuresi, TasTuru.Bomba, KombinasyonTuru.KureBomba,
            o => o.OfType<OzelTasEtkinlesti>().Count(e => e.Tetik == Tetik.Donusum && e.Tas.Tur == TasTuru.Bomba) >= 2);

        [UnityTest]
        public IEnumerator Kure_gudumlu() => Kombinasyon(
            TasTuru.RenkKuresi, TasTuru.Gudumlu, KombinasyonTuru.KureGudumlu,
            o => o.OfType<GudumluKalkti>().Count() >= 2);

        [UnityTest]
        public IEnumerator Kure_kure_tahta_temizleme_halkalari() => Kombinasyon(
            TasTuru.RenkKuresi, TasTuru.RenkKuresi, KombinasyonTuru.KureKure,
            o => o.OfType<HucreVuruldu>().Where(v => v.Tur == VurusTuru.TahtaTemizleme).Select(v => v.Adim).Distinct().Count() >= 4);

        [UnityTest]
        public IEnumerator Cift_renk_kure_kure_iki_tur() => Kombinasyon(
            TasTuru.RenkKuresi, TasTuru.RenkKuresi, KombinasyonTuru.KureKure,
            o => o.OfType<HucreVuruldu>().Count(v => v.Tur == VurusTuru.TahtaTemizleme && v.Konum == Sag) >= 2,
            ciftRenk: true);

        private IEnumerator Kombinasyon(
            TasTuru a, TasTuru b, KombinasyonTuru tur, Func<List<Olay>, bool> ek = null, bool ciftRenk = false) =>
            Senaryo(
                d =>
                {
                    d.Koy(Orta, a, a == TasTuru.Cizgi ? Yon.Yatay : (Yon?)null);
                    d.Koy(Sag, b, b == TasTuru.Cizgi ? Yon.Dikey : (Yon?)null);
                },
                (d, o) => d.Oturum.Kaydir(Orta, Sag, o),
                o => o.OfType<KombinasyonCalisti>().Any(k => k.Tur == tur) && (ek == null || ek(o)),
                ciftRenk);

        // ------------------------------------------------------------------ Ortak akış

        private IEnumerator Senaryo(
            Action<AnimasyonDuzenegi> kur,
            Func<AnimasyonDuzenegi, List<Olay>, HamleSonucu> hamle,
            Func<List<Olay>, bool> beklenen,
            bool ciftRenk = false)
        {
            _d = new AnimasyonDuzenegi(ciftRenk);
            kur(_d);
            _d.Gorunum.Esitle();
            yield return _d.UyumuDogrula("başlangıç");

            var olaylar = new List<Olay>();
            Assert.That(hamle(_d, olaylar), Is.EqualTo(HamleSonucu.Gecerli), "Hamle geçerli olmalı");
            Assert.That(beklenen(olaylar), Is.True, "Çekirdek beklenen olayları üretmedi: " +
                string.Join(", ", olaylar.Select(o => o.GetType().Name).Distinct()));

            var once = _d.NesneKimlikleri();
            int uyari = 0;
            void Dinle(string ileti, string iz, LogType tur)
            {
                if (ileti.StartsWith(TahtaGorunumu.UyusmazlikUyarisiBasi)) uyari++;
            }

            Application.logMessageReceived += Dinle;
            try
            {
                yield return OynatVeDenetle(_d, olaylar);
                yield return _d.UyumuDogrula("hamle sonu");
            }
            finally
            {
                Application.logMessageReceived -= Dinle;
            }

            var (olusturulan, yokEdilen) = AnimasyonDuzenegi.NesneFarki(once, _d.NesneKimlikleri());
            TestContext.Out.WriteLine($"hamle: {olusturulan} nesne oluşturuldu (havuz ısınması), {yokEdilen} yok edildi; havuzda {_d.Gorunum.HavuzdakiNesne}");
            Assert.That(yokEdilen, Is.EqualTo(0), "Hamle boyunca nesne yok edilmemeli (havuz)");
            Assert.That(_d.Gorunum.UyusmazlikUyarisi, Is.EqualTo(0), "Uyuşmazlık uyarısı çıkmamalı");
            Assert.That(uyari, Is.EqualTo(0), "Günlükte uyuşmazlık uyarısı çıkmamalı");
        }

        /// <summary>
        /// Olayları görünümde oynatır; her karede eşlemeyi denetler. Sonunda her olayın bir kez, sırayla ve çizelgedeki
        /// başlangıcında (en geç bir kare sonra) bildirildiğini doğrular.
        /// </summary>
        internal static IEnumerator OynatVeDenetle(AnimasyonDuzenegi d, List<Olay> olaylar)
        {
            var cizelge = d.Gorunum.Zamanlayici.Hesapla(olaylar);
            int ilkDusme = olaylar.FindIndex(OlayZamanlayici.DusmeOlayi);
            TestContext.Out.WriteLine(
                $"{olaylar.Count} olay, {olaylar.OfType<GrupPatladi>().Count(g => g.Kaskad)} kaskad grubu; çizelge {cizelge.ToplamSure:0.00} sn" +
                (ilkDusme >= 0 ? $", ilk düşme {cizelge[ilkDusme].Baslangic:0.00} sn" : ""));
            var bildirilen = new List<(Olay Olay, double Saat)>();
            void Dinle(Olay olay) => bildirilen.Add((olay, d.Gorunum.OynatmaSaati));
            d.Gorunum.OlayBasladi += Dinle;

            float enUzunKare = 0f;
            float bitis = Time.realtimeSinceStartup + 30f;
            d.Gorunum.StartCoroutine(d.Gorunum.Oynat(olaylar));
            while (d.Gorunum.Mesgul)
            {
                d.EslemeyiDenetle("oynatma, " + d.Gorunum.OynatmaSaati.ToString("0.000") + " sn");
                if (Time.realtimeSinceStartup > bitis) Assert.Fail("Oynatma 30 sn'de bitmedi");
                yield return null;
                enUzunKare = Mathf.Max(enUzunKare, Time.deltaTime);
            }

            d.Gorunum.OlayBasladi -= Dinle;

            Assert.That(bildirilen.Select(b => b.Olay), Is.EqualTo(olaylar), "Her olay bir kez, liste sırasıyla bildirilmeli");
            for (int i = 0; i < olaylar.Count; i++)
            {
                double fark = bildirilen[i].Saat - cizelge[i].Baslangic;
                Assert.That(fark, Is.GreaterThanOrEqualTo(-1e-6), $"{i}. olay ({olaylar[i].GetType().Name}) erken bildirildi");
                Assert.That(fark, Is.LessThanOrEqualTo(enUzunKare + 1e-4), $"{i}. olay ({olaylar[i].GetType().Name}) geç bildirildi");
            }

            Assert.That(bildirilen.Last().Saat, Is.LessThanOrEqualTo(cizelge.ToplamSure));
        }
    }
}
