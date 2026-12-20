using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Zamanlama;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler.Zamanlama
{
    /// <summary>
    /// S1-27: oynatma saati. Her olay çizelgedeki başlangıcına ulaşılan ilk adımda tam bir kez başlar; kesilen ya da
    /// atlanan oynatmada başlamamış olaylar sırayla bildirilir. Görünümün OlayBasladi sözleşmesi buna dayanır.
    /// </summary>
    public class OynatmaAkisiTestleri
    {
        private static ParametreTablosu _tablo;

        private static ParametreTablosu Tablo =>
            _tablo ??= ParametreTablosu.CsvdenOku(File.ReadAllText(
                Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "parametreler.csv"))));

        private static OlayZamanlayici Zamanlayici() => new OlayZamanlayici(new ParametreTablosuKaynagi(Tablo));

        private static Konum H(int satir, int sutun) => new Konum(satir, sutun);

        /// <summary>Kaydırma, sayaç, bomba halkaları, düşme ve bir ışın: bütün olay türü gruplarından.</summary>
        private static List<Olay> KarisikOlaylar()
        {
            var tahta = new Tahta(9, 9);
            var bomba = tahta.OzelTasUret(TasTuru.Bomba);
            var kure = tahta.OzelTasUret(TasTuru.RenkKuresi);
            var dusen = tahta.NormalTasUret(1);
            return new List<Olay>
            {
                new TaslarYerDegistirdi(H(5, 5), H(5, 6)),
                new HamleSayaciDegisti(19, 1),
                new OzelTasEtkinlesti(H(5, 6), bomba, Tetik.Kaydirma, 0),
                new HucreVuruldu(H(5, 6), VurusTuru.Bomba, 0),
                new HucreVuruldu(H(4, 5), VurusTuru.Bomba, 1),
                new RenkKuresiTetiklendi(H(4, 5), kure, 1),
                new HucreVuruldu(H(3, 4), VurusTuru.Bomba, 2),
                new TasDustu(dusen, H(1, 1), H(4, 1), 0, 3),
                new RenkSecildi(H(4, 5), 2, 1, 10, kure),
                new IsinGonderildi(H(4, 5), H(9, 9), 11),
                new RenkKuresiTukendi(H(4, 5), kure, 12),
                new HedefIlerledi("renk:1", 3),
            };
        }

        private sealed class Kayit
        {
            public readonly List<(OlayZamani Kayit, double Saat, bool Atlandi)> Gelenler = new List<(OlayZamani, double, bool)>();
        }

        private static void Kosu(OynatmaAkisi akis, Kayit kayit, double adim, int enCok = 100000)
        {
            akis.Ilerle(0, k => kayit.Gelenler.Add((k, akis.Saat, false)), k => kayit.Gelenler.Add((k, akis.Saat, true)));
            for (int i = 0; i < enCok && !akis.Bitti; i++)
            {
                akis.Ilerle(adim, k => kayit.Gelenler.Add((k, akis.Saat, false)), k => kayit.Gelenler.Add((k, akis.Saat, true)));
            }
        }

        private static void HepsiBirKezSirayla(List<Olay> olaylar, Kayit kayit)
        {
            Assert.That(kayit.Gelenler.Select(g => g.Kayit.Olay), Is.EqualTo(olaylar), "Her olay bir kez, liste sırasıyla.");
        }

        [Test]
        public void Her_olay_baslangic_anina_ulasilan_ilk_adimda_bir_kez_baslar()
        {
            var olaylar = KarisikOlaylar();
            var cizelge = Zamanlayici().Hesapla(olaylar);
            const double kare = 1.0 / 60;
            var akis = new OynatmaAkisi(cizelge);
            var kayit = new Kayit();

            Kosu(akis, kayit, kare);

            Assert.That(akis.Bitti, Is.True);
            Assert.That(akis.Atlandi, Is.False);
            HepsiBirKezSirayla(olaylar, kayit);
            foreach (var (k, saat, atlandi) in kayit.Gelenler)
            {
                Assert.That(atlandi, Is.False);
                Assert.That(saat, Is.GreaterThanOrEqualTo(k.Baslangic - 1e-9), $"{k.Olay.GetType().Name} erken başladı");
                Assert.That(saat - k.Baslangic, Is.LessThan(kare + 1e-9), $"{k.Olay.GetType().Name} bir kareden geç başladı");
            }

            Assert.That(akis.Saat, Is.GreaterThanOrEqualTo(cizelge.ToplamSure), "Oynatma toplam süre dolmadan bitmez.");
            Assert.That(akis.Saat - cizelge.ToplamSure, Is.LessThan(kare + 1e-9));
        }

        [Test]
        public void Baslangici_sifir_olan_olaylar_ilk_cagrida_baslar()
        {
            var olaylar = KarisikOlaylar();
            var akis = new OynatmaAkisi(Zamanlayici().Hesapla(olaylar));
            var gelen = new List<Olay>();
            akis.Ilerle(0, k => gelen.Add(k.Olay), k => Assert.Fail("Atlanmamalı"));
            Assert.That(gelen, Is.EqualTo(new[] { olaylar[0] }), "Kaydırma hemen başlar; sayaç kaydırma bitince.");
        }

        [Test]
        public void Uzun_bir_kare_aradaki_butun_olaylari_sirayla_baslatir()
        {
            var olaylar = KarisikOlaylar();
            var akis = new OynatmaAkisi(Zamanlayici().Hesapla(olaylar));
            var kayit = new Kayit();
            Kosu(akis, kayit, 10.0);
            Assert.That(akis.Bitti, Is.True);
            HepsiBirKezSirayla(olaylar, kayit);
        }

        [Test]
        public void Atlanan_oynatmada_kalan_olaylar_sirayla_bir_kez_bildirilir()
        {
            var olaylar = KarisikOlaylar();
            var akis = new OynatmaAkisi(Zamanlayici().Hesapla(olaylar));
            var kayit = new Kayit();
            akis.Ilerle(0, k => kayit.Gelenler.Add((k, akis.Saat, false)), null);
            akis.Ilerle(0.13, k => kayit.Gelenler.Add((k, akis.Saat, false)), null);
            int baslayan = kayit.Gelenler.Count;
            Assert.That(baslayan, Is.GreaterThan(0).And.LessThan(olaylar.Count));

            akis.Atla(k => kayit.Gelenler.Add((k, akis.Saat, true)));
            akis.Atla(k => kayit.Gelenler.Add((k, akis.Saat, true)));
            akis.Ilerle(5, k => kayit.Gelenler.Add((k, akis.Saat, false)), k => kayit.Gelenler.Add((k, akis.Saat, true)));

            Assert.That(akis.Bitti, Is.True);
            Assert.That(akis.Atlandi, Is.True);
            HepsiBirKezSirayla(olaylar, kayit);
            Assert.That(kayit.Gelenler.Skip(baslayan).All(g => g.Atlandi), Is.True);
        }

        [Test]
        public void Dinleyen_baslama_aninda_atlatirsa_olaylar_iki_kez_gelmez()
        {
            var olaylar = KarisikOlaylar();
            var akis = new OynatmaAkisi(Zamanlayici().Hesapla(olaylar));
            var gelen = new List<Olay>();
            void Atla(OlayZamani k) => gelen.Add(k.Olay);
            void Basla(OlayZamani k)
            {
                gelen.Add(k.Olay);
                if (k.Olay is OzelTasEtkinlesti)
                {
                    akis.Atla(Atla);
                }
            }

            akis.Ilerle(0, Basla, Atla);
            while (!akis.Bitti) akis.Ilerle(0.01, Basla, Atla);
            Assert.That(gelen, Is.EqualTo(olaylar));
        }

        [Test]
        public void Kesimden_sonraki_olaylar_oynatilmaz_kesim_aninda_sirayla_bildirilir()
        {
            var tahta = new Tahta(9, 9);
            var olaylar = new List<Olay>
            {
                new TaslarYerDegistirdi(H(5, 5), H(5, 6)),
                new EkranDegisti(2, 4),
                new TasGirdi(tahta.NormalTasUret(0), H(1, 1), H(9, 1), 1, 9),
                new HedefIlerledi("renk:0", 2),
            };
            var cizelge = Zamanlayici().Hesapla(olaylar);
            var akis = new OynatmaAkisi(cizelge);
            var basladi = new List<Olay>();
            var atlandi = new List<(Olay Olay, double Saat)>();
            void Basla(OlayZamani k)
            {
                basladi.Add(k.Olay);
                if (k.Olay is EkranDegisti) akis.KesimKoy(k.Bitis);
            }

            akis.Ilerle(0, Basla, k => atlandi.Add((k.Olay, akis.Saat)));
            while (!akis.Bitti) akis.Ilerle(1.0 / 60, Basla, k => atlandi.Add((k.Olay, akis.Saat)));

            Assert.That(basladi, Is.EqualTo(olaylar.Take(2)));
            Assert.That(atlandi.Select(a => a.Olay), Is.EqualTo(olaylar.Skip(2)));
            Assert.That(atlandi[0].Saat, Is.GreaterThanOrEqualTo(cizelge[1].Bitis - 1e-9));
            Assert.That(atlandi[0].Saat, Is.LessThan(cizelge[1].Bitis + (1.0 / 60) + 1e-9), "Geçiş biter bitmez.");
        }

        [Test]
        public void Bos_liste_bitis_beklemesinden_sonra_biter()
        {
            var akis = new OynatmaAkisi(Zamanlayici().Hesapla(new List<Olay>()));
            akis.Ilerle(0, null, null);
            Assert.That(akis.Bitti, Is.False);
            akis.Ilerle(1, null, null);
            Assert.That(akis.Bitti, Is.True);
        }

        // ------------------------------------------------------------------ Görünümde zamanlama sabiti kalmadı

        /// <summary>
        /// S1-27 kabulü: TahtaGorunumu süre okumaz ve bekleme yazmaz; süreler zamanlayıcıdan (13 sunum_ parametresi) ve
        /// SabitSureler'den gelir. Kaynak dosyada sunum_ adı, WaitForSeconds ve saniye sabiti aranır.
        /// </summary>
        [Test]
        public void Tahta_gorunumunde_zamanlama_sabiti_yok()
        {
            string yol = Path.Combine(Application.dataPath, "Sunum", "TahtaGorunumu.cs");
            string kaynak = File.ReadAllText(yol);

            Assert.That(kaynak, Does.Not.Contain("\"sunum_"), "Parametreler zamanlayıcıda okunur.");
            Assert.That(kaynak, Does.Not.Contain("WaitForSeconds"));
            Assert.That(kaynak, Does.Contain("new OlayZamanlayici(new ParametreTablosuKaynagi(parametreler))"));

            // Süre adı taşıyan yerel sabit ya da alan yok (const float sure = 0.12f gibi).
            Assert.That(Regex.IsMatch(kaynak, @"const\s+(float|double)\s+\w*"), Is.False, "Görünümde süre sabiti tanımlı.");
            Assert.That(Regex.IsMatch(kaynak, @"(sure|Sure|bekle|Bekle)\w*\s*=\s*[0-9.]+f?\s*;"), Is.False, "Görünümde elle yazılmış süre.");
        }
    }
}
