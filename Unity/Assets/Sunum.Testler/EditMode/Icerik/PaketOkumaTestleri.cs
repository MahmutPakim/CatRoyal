using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Icerik;
using NUnit.Framework;

namespace CatRoyal.Sunum.Testler.Icerik
{
    /// <summary>
    /// S1-30: paket klasörü (K6), indirilen paketin diske yazılması ve deneme paketi. Dosyalar yalnız geçici
    /// klasöre yazılır; veri/ altına yazılmaz.
    /// </summary>
    public class PaketOkumaTestleri
    {
        private OyunVerisi _veri;
        private string _gecici;

        [SetUp]
        public void Kur()
        {
            _veri = OyunVerisi.Yukle();
            _gecici = Path.Combine(Path.GetTempPath(), "catroyal_paket_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_gecici);
        }

        [TearDown]
        public void Temizle()
        {
            if (Directory.Exists(_gecici))
            {
                Directory.Delete(_gecici, true);
            }
        }

        [Test]
        public void Paket_klasoru_dogrulayicinin_dosya_adlariyla_okunur_ve_kurulur()
        {
            var deneme = DenemePaketi.Kur(_veri, miniOyunluKurtarmalar: new[] { 2 });
            string klasor = Path.Combine(_gecici, "paket_001");
            Directory.CreateDirectory(klasor);
            foreach (var c in deneme.Bolumler) File.WriteAllText(Path.Combine(klasor, $"bolum_{c.Key:000}.json"), c.Value);
            foreach (var c in deneme.KurtarmaBolumleri) File.WriteAllText(Path.Combine(klasor, $"kurtarma_{c.Key:000}.json"), c.Value);
            foreach (var c in deneme.MiniOyunBolumleri) File.WriteAllText(Path.Combine(klasor, $"minioyun_{c.Key:000}.json"), c.Value);
            Directory.CreateDirectory(Path.Combine(_gecici, "bolumler"));
            Directory.CreateDirectory(Path.Combine(_gecici, "paket_002"));
            Directory.CreateDirectory(Path.Combine(_gecici, "paket_x"));

            var klasorler = PaketKlasoru.Klasorler(_gecici);
            Assert.That(klasorler.Select(Path.GetFileName), Is.EqualTo(new[] { "paket_001", "paket_002" }));

            var paket = PaketKlasoru.Oku(klasorler[0]);
            Assert.That(paket.Paket, Is.EqualTo(1));
            Assert.That(paket.Surum, Is.EqualTo(PaketKlasoru.GomuluSurum));
            Assert.That(paket.Bolumler.Keys, Is.EquivalentTo(deneme.Bolumler.Keys));
            var takvim = new KurtarmaTakvimi(_veri.Parametreler).Eslemeler(50).Select(e => e.KurtarmaNo).Where(no => no != 2);
            Assert.That(paket.KurtarmaBolumleri.Keys, Is.EquivalentTo(takvim));
            Assert.That(paket.MiniOyunBolumleri.Keys, Is.EquivalentTo(new[] { 2 }));

            var kitaplik = new BolumKitapligi(_veri.Parametreler);
            Assert.That(kitaplik.Kur(paket), Is.True);
            Assert.That(kitaplik.YayimlananEnYuksekBolum, Is.EqualTo(50));
            Assert.That(kitaplik.KurtarmaMiniOyunu(2), Is.Not.Null);
        }

        [Test]
        public void Dosya_adi_ile_kimligi_uyusmayan_paket_kurulmaz()
        {
            string klasor = Path.Combine(_gecici, "paket_001");
            Directory.CreateDirectory(klasor);
            File.WriteAllText(Path.Combine(klasor, "bolum_002.json"), File.ReadAllText(_veri.BolumDosyalari[0]));

            var kitaplik = new BolumKitapligi(_veri.Parametreler);
            Assert.That(() => kitaplik.Kur(PaketKlasoru.Oku(klasor)), Throws.TypeOf<BolumVerisiHatasi>());
            Assert.That(kitaplik.KuruluPaketler, Is.Empty);

            File.WriteAllText(Path.Combine(klasor, "bolum_iki.json"), "{}");
            Assert.That(() => PaketKlasoru.Oku(klasor), Throws.TypeOf<BolumVerisiHatasi>());
        }

        [Test]
        public void Indirilen_paket_diske_yazilir_ve_geri_okunur()
        {
            var depo = new IndirilenPaketDeposu(_gecici);
            var paket = DenemePaketi.Kur(_veri, paket: 2, sonBolum: 55, surum: 3);
            depo.Yaz(paket);
            depo.Yaz(paket);
            File.WriteAllText(Path.Combine(_gecici, "paket_009.json"), "bozuk");

            var uyarilar = new List<string>();
            var okunan = depo.Oku(uyarilar);
            Assert.That(okunan.Count, Is.EqualTo(1));
            Assert.That(okunan[0].Paket, Is.EqualTo(2));
            Assert.That(okunan[0].Surum, Is.EqualTo(3));
            Assert.That(okunan[0].Bolumler.Keys, Is.EquivalentTo(Enumerable.Range(51, 5)));
            Assert.That(uyarilar.Count, Is.EqualTo(1), "Bozuk dosya atlanır ve bildirilir.");
        }

        [Test]
        public void Deneme_paketi_ornek_bolumlerden_kurulur_veri_degismez()
        {
            var once = _veri.BolumDosyalari.Select(File.ReadAllText).ToList();

            var paket = DenemePaketi.Kur(_veri);
            Assert.That(paket.Bolumler.Keys, Is.EqualTo(Enumerable.Range(1, 50)));
            var takvim = new KurtarmaTakvimi(_veri.Parametreler).Eslemeler(50).Select(e => e.KurtarmaNo).ToList();
            Assert.That(paket.KurtarmaBolumleri.Keys, Is.EquivalentTo(takvim));
            Assert.That(new BolumKitapligi(_veri.Parametreler).Kur(paket), Is.True, "Çekirdek paketi doğrulayıp kuruyor.");

            var ikinci = DenemePaketi.Kur(_veri, paket: 2, sonBolum: 60);
            Assert.That(ikinci.Bolumler.Keys, Is.EqualTo(Enumerable.Range(51, 10)));

            Assert.That(_veri.BolumDosyalari.Select(File.ReadAllText), Is.EqualTo(once));
            Assert.That(OyunVerisi.Yukle().BolumDosyalari.Count, Is.EqualTo(_veri.BolumDosyalari.Count));
        }
    }
}
