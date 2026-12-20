using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler.Veri
{
    /// <summary>
    /// S1-34: veri klasörünün dizini. Dizin <c>.meta</c>, gizli dosya ve kendisini içermez; yollar / ile ve sıralıdır;
    /// özet içerik değişince değişir. Güvensiz yol okunmaz. Depodaki StreamingAssets dizini günceldir.
    /// </summary>
    public class VeriDiziniTestleri
    {
        private string _klasor;

        [SetUp]
        public void Kur()
        {
            _klasor = Path.Combine(Path.GetTempPath(), "catroyal_dizin_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_klasor, "veri", "bolumler"));
            File.WriteAllText(Path.Combine(_klasor, "parametreler.csv"), "a,b");
            File.WriteAllText(Path.Combine(_klasor, "parametreler.csv.meta"), "meta");
            File.WriteAllText(Path.Combine(_klasor, "veri", "bolumler", "bolum_002.json"), "{2}");
            File.WriteAllText(Path.Combine(_klasor, "veri", "bolumler", "bolum_001.json"), "{1}");
            File.WriteAllText(Path.Combine(_klasor, ".DS_Store"), "x");
            File.WriteAllText(Path.Combine(_klasor, VeriHazirlayici.DizinDosyasi), "eski");
        }

        [TearDown]
        public void Temizle()
        {
            if (Directory.Exists(_klasor)) Directory.Delete(_klasor, true);
        }

        [Test]
        public void Dizin_veri_dosyalarini_sirali_ve_bolu_ile_listeler()
        {
            var (ozet, yollar) = VeriHazirlayici.DizinOku(VeriHazirlayici.DizinUret(_klasor));

            Assert.That(yollar, Is.EqualTo(new[]
            {
                "parametreler.csv",
                "veri/bolumler/bolum_001.json",
                "veri/bolumler/bolum_002.json",
            }));
            Assert.That(ozet, Has.Length.EqualTo(64));
        }

        [Test]
        public void Ozet_icerik_degisince_degisir_ayni_icerikte_ayni_kalir()
        {
            string ilk = VeriHazirlayici.DizinOku(VeriHazirlayici.DizinUret(_klasor)).Ozet;
            Assert.That(VeriHazirlayici.DizinOku(VeriHazirlayici.DizinUret(_klasor)).Ozet, Is.EqualTo(ilk));

            File.WriteAllText(Path.Combine(_klasor, "veri", "bolumler", "bolum_001.json"), "{1 degisti}");
            Assert.That(VeriHazirlayici.DizinOku(VeriHazirlayici.DizinUret(_klasor)).Ozet, Is.Not.EqualTo(ilk));
        }

        [TestCase("ozet:abc\n../disari.txt")]
        [TestCase("ozet:abc\nveri/../../disari.txt")]
        [TestCase("ozet:abc\n/mutlak.txt")]
        [TestCase("parametreler.csv")]
        [TestCase("")]
        public void Gecersiz_ya_da_guvensiz_dizin_okunmaz(string metin)
        {
            Assert.Throws<FormatException>(() => VeriHazirlayici.DizinOku(metin));
        }

        [Test]
        public void Adres_ve_yol_ayrimi()
        {
            Assert.That(VeriHazirlayici.AdresMi("jar:file:///data/app/base.apk!/assets"), Is.True);
            Assert.That(VeriHazirlayici.AdresMi("http://localhost/StreamingAssets"), Is.True);
            Assert.That(VeriHazirlayici.AdresMi("/Users/x/StreamingAssets"), Is.False);
            Assert.That(VeriHazirlayici.CikarmaGerekli, Is.False, "Editörde StreamingAssets düz klasördür");
            Assert.That(VeriHazirlayici.VeriKoku, Is.EqualTo(VeriHazirlayici.KaynakKok));
        }

        [Test]
        public void Depodaki_StreamingAssets_dizini_guncel()
        {
            string kok = VeriHazirlayici.KaynakKok;
            string yol = Path.Combine(kok, VeriHazirlayici.DizinDosyasi);
            Assert.That(File.Exists(yol), Is.True, "dizin.txt yok: CatRoyal → Veriyi Eşitle");
            Assert.That(File.ReadAllText(yol), Is.EqualTo(VeriHazirlayici.DizinUret(kok)),
                "dizin.txt içerikle uyuşmuyor: CatRoyal → Veriyi Eşitle");
            Assert.That(VeriHazirlayici.DizinOku(File.ReadAllText(yol)).Yollar, Has.Member("parametreler.csv"));
        }
    }
}
