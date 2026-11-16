using System.Linq;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Testler.Ortak;
using CatRoyal.Cekirdek.Testler.Vakalar;
using CatRoyal.Cekirdek.Yapilandirma;
using NUnit.Framework;
using static CatRoyal.Cekirdek.Testler.Ortak.TahtaKurucu;

namespace CatRoyal.Cekirdek.Testler.Kurallar
{
    /// <summary>
    /// Sunum zamanlamasının (S1-26) olaylardan okuduğu alanlar. Kural değişmez; olay yalnızca hangi küreye ait
    /// olduğunu ve kaçıncı renk olduğunu taşır (GDD 0.4, 3.5.3, 3.6.3).
    /// </summary>
    [TestFixture]
    [Category("Kural")]
    public class SunumOlayAlanlariTestleri
    {
        private const string KureCizgiTahtasi = @"
               1 2 3 4 5
            1  M K M Y S
            2  K M S M K
            3  M Y R - M
            4  S K M Y S
            5  Y M K M Y";

        [Test]
        [Property("GDD", "3.6.3, 3.6.4")]
        public void Cift_renk_kuresinin_iki_secimi_ayni_kureyi_ve_renk_sirasini_tasir()
        {
            var test = TahtaKurucu.Kur(BVakalari.B07Tahtasi);
            var kure = test.Tahta[3, 3].Tas;

            var d = HamleDenemesi.Dokun(test, H(3, 3), ciftRenk: true);

            var secimler = d.SecilenRenkler;
            Assert.That(secimler, Has.Count.EqualTo(2));
            Assert.That(secimler.Select(s => s.RenkSirasi), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(secimler.Select(s => s.Kure), Has.All.SameAs(kure));
            Assert.That(d.Olaylar.OfType<RenkKuresiTukendi>().Single().Kure, Is.SameAs(kure));
        }

        [Test]
        [Property("GDD", "3.5.3, 3.6.3")]
        public void Tek_renk_kuresinin_secimi_ilk_renktir()
        {
            var test = TahtaKurucu.Kur(BVakalari.B07Tahtasi);
            var kure = test.Tahta[3, 3].Tas;

            var secim = HamleDenemesi.Dokun(test, H(3, 3)).SecilenRenkler.Single();

            Assert.That(secim.RenkSirasi, Is.EqualTo(1));
            Assert.That(secim.Kure, Is.SameAs(kure));
        }

        [TestCase(Varyant.A)]
        [TestCase(Varyant.B)]
        [Property("GDD", "3.5.3")]
        [Property("AK", "AK-09")]
        public void Zincirle_vurulan_kurenin_secimi_tetiklenen_kureyi_tasir(Varyant ak09)
        {
            var d = HamleDenemesi.TamKaydir(
                TahtaKurucu.Kur(BVakalari.B09Tahtasi),
                H(3, 1),
                H(3, 2),
                AkBayraklari.Varsayilan.Ile(Ak.RenkKuresiZincirSecimi, ak09),
                notrDolgu: false);

            var tetik = d.Olaylar.OfType<RenkKuresiTetiklendi>().Single();
            var secim = d.SecilenRenkler.Single();
            Assert.That(secim.Kure, Is.SameAs(tetik.Kure));
            Assert.That(secim.RenkSirasi, Is.EqualTo(1));
        }

        [Test]
        [Property("GDD", "4.3.7, 4.4.1")]
        [Property("AK", "AK-15 A")]
        public void Kombinasyonda_kure_yoktur_ve_cift_renkte_ikinci_secim_ikinci_renktir()
        {
            var d = HamleDenemesi.Kaydir(KureCizgiTahtasi, H(3, 3), H(3, 4), ciftRenk: true);

            Assert.That(d.Olaylar.OfType<KombinasyonCalisti>().Single().Tur, Is.EqualTo(KombinasyonTuru.KureCizgi));
            var secimler = d.SecilenRenkler;
            Assert.That(secimler, Has.Count.EqualTo(2));
            Assert.That(secimler.Select(s => s.Kure), Has.All.Null);
            Assert.That(secimler.Select(s => s.RenkSirasi), Is.EqualTo(new[] { 1, 2 }));
        }
    }
}
