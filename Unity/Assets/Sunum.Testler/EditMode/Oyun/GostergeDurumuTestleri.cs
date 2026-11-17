using System.Collections.Generic;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Sunum.Oyun;
using NUnit.Framework;

namespace CatRoyal.Sunum.Testler.Oyun
{
    /// <summary>
    /// S1-17, S1-18: göstergenin sayaçları olaylardan güncellenir; hamle ve dolum olay gelince, hedef sayacı uçuş
    /// inince değişir. <see cref="GostergeDurumu"/> Unity'siz sınanır.
    /// </summary>
    public class GostergeDurumuTestleri
    {
        private const string Kirmizi = "renk:0";
        private const string Blok = "katmanli_blok";

        private static GostergeDurumu Kur(int hamle = 20, int kirmizi = 10, int blok = 5)
        {
            var durum = new GostergeDurumu();
            durum.Kur(hamle, 0, 100, new[]
            {
                new KeyValuePair<string, int>(Kirmizi, kirmizi),
                new KeyValuePair<string, int>(Blok, blok),
            });
            durum.Degisti = false;
            return durum;
        }

        private static Tas KirmiziTas() => new Tahta(3, 3).NormalTasUret(0);

        [Test]
        public void Hamle_sayaci_olay_gelince_degisir()
        {
            var durum = Kur(hamle: 20);
            var istek = durum.OlayiIsle(new HamleSayaciDegisti(19, 1));
            Assert.That(istek, Is.Null);
            Assert.That(durum.KalanHamle, Is.EqualTo(19));
            Assert.That(durum.Degisti, Is.True);
        }

        [Test]
        public void Dolum_olay_gelince_degisir()
        {
            var durum = Kur();
            durum.OlayiIsle(new DolumGostergesiDegisti(35, 120));
            Assert.That(durum.Dolum, Is.EqualTo(35));
            Assert.That(durum.DolumKapasitesi, Is.EqualTo(120));
        }

        [Test]
        public void Hedef_sayaci_ucus_inmeden_degismez()
        {
            var durum = Kur(kirmizi: 10);
            var konum = new Konum(2, 3);
            Assert.That(durum.OlayiIsle(new TasPatladi(konum, KirmiziTas(), VurusTuru.Bomba, 0)), Is.Null);

            var istek = durum.OlayiIsle(new HedefIlerledi(Kirmizi, 9));
            Assert.That(istek.HasValue, Is.True, "kaynağı bilinen ilerleme uçuş istemeli");
            Assert.That(istek.Value.Kaynak, Is.EqualTo(konum));
            Assert.That(istek.Value.Kalan, Is.EqualTo(9));
            Assert.That(durum.HedefKalan(Kirmizi), Is.EqualTo(10), "uçuş inmeden sayaç değişti");
            Assert.That(durum.BekleyenUcus, Is.EqualTo(1));

            durum.UcusIndi(istek.Value);
            Assert.That(durum.HedefKalan(Kirmizi), Is.EqualTo(9));
            Assert.That(durum.BekleyenUcus, Is.EqualTo(0));
        }

        [Test]
        public void Kaynagi_olmayan_ilerleme_hemen_sayilir()
        {
            var durum = Kur(blok: 5);
            var istek = durum.OlayiIsle(new HedefIlerledi(Blok, 4));
            Assert.That(istek, Is.Null);
            Assert.That(durum.HedefKalan(Blok), Is.EqualTo(4));
        }

        [Test]
        public void Her_ilerleme_kendi_kaynagina_baglanir()
        {
            var durum = Kur(kirmizi: 10, blok: 5);
            var a = new Konum(1, 1);
            var b = new Konum(4, 2);
            var c = new Konum(5, 5);

            durum.OlayiIsle(new TasPatladi(a, KirmiziTas(), VurusTuru.Bomba, 0));
            var ilk = durum.OlayiIsle(new HedefIlerledi(Kirmizi, 9));
            durum.KaynakBildir(Blok, c);
            var blok = durum.OlayiIsle(new HedefIlerledi(Blok, 4));
            durum.OlayiIsle(new TasPatladi(b, KirmiziTas(), VurusTuru.Bomba, 0));
            var ikinci = durum.OlayiIsle(new HedefIlerledi(Kirmizi, 8));

            Assert.That(ilk.Value.Kaynak, Is.EqualTo(a));
            Assert.That(blok.Value.Kaynak, Is.EqualTo(c));
            Assert.That(ikinci.Value.Kaynak, Is.EqualTo(b));
            Assert.That(durum.TurunBekleyenUcusu(Kirmizi), Is.EqualTo(2));
            Assert.That(durum.TurunBekleyenUcusu(Blok), Is.EqualTo(1));
        }

        [Test]
        public void Ayni_turden_yeni_kaynak_kullanilmamis_eskiyi_siler()
        {
            // Hedefi sayılmayan bir taşın (ör. tamamlanmış tür) kaynağı sonraki ilerlemeye yanlışlıkla bağlanmasın.
            var durum = Kur();
            durum.KaynakBildir(Kirmizi, new Konum(1, 1));
            durum.KaynakBildir(Kirmizi, new Konum(2, 2));
            var istek = durum.OlayiIsle(new HedefIlerledi(Kirmizi, 9));
            Assert.That(istek.Value.Kaynak, Is.EqualTo(new Konum(2, 2)));
            Assert.That(durum.OlayiIsle(new HedefIlerledi(Kirmizi, 8)), Is.Null, "kaynak kalmadı; ilerleme hemen sayılmalı");
            Assert.That(durum.HedefKalan(Kirmizi), Is.EqualTo(8));
        }

        [Test]
        public void Sayac_yukselmez_ve_sifirin_altina_inmez()
        {
            var durum = Kur(kirmizi: 2);
            durum.KaynakBildir(Kirmizi, new Konum(1, 1));
            var ilk = durum.OlayiIsle(new HedefIlerledi(Kirmizi, 1)).Value;
            durum.KaynakBildir(Kirmizi, new Konum(1, 2));
            var ikinci = durum.OlayiIsle(new HedefIlerledi(Kirmizi, 0)).Value;

            durum.UcusIndi(ikinci);
            Assert.That(durum.HedefKalan(Kirmizi), Is.EqualTo(0));
            durum.UcusIndi(ilk);
            Assert.That(durum.HedefKalan(Kirmizi), Is.EqualTo(0), "geç inen uçuş sayacı yükseltmemeli");
        }

        [Test]
        public void Gosterilmeyen_tur_yok_sayilir()
        {
            var durum = Kur();
            durum.KaynakBildir("renk:4", new Konum(1, 1));
            Assert.That(durum.OlayiIsle(new HedefIlerledi("renk:4", 3)), Is.Null);
            Assert.That(durum.TurVar("renk:4"), Is.False);
            Assert.That(durum.BekleyenUcus, Is.EqualTo(0));
        }

        [Test]
        public void Esitleme_ucus_surerken_bir_sey_yapmaz()
        {
            var durum = Kur(hamle: 20, kirmizi: 10);
            durum.KaynakBildir(Kirmizi, new Konum(1, 1));
            var istek = durum.OlayiIsle(new HedefIlerledi(Kirmizi, 9)).Value;

            var turler = new List<string> { Kirmizi, Blok };
            Assert.That(durum.Esitle(18, 0, turler, tur => tur == Kirmizi ? 9 : 5), Is.False);
            Assert.That(durum.HedefKalan(Kirmizi), Is.EqualTo(10), "eşitleme uçuş inmeden sayacı değiştirdi");
            Assert.That(durum.KalanHamle, Is.EqualTo(20));

            durum.UcusIndi(istek);
            durum.Esitle(18, 0, turler, tur => tur == Kirmizi ? 9 : 5);
            Assert.That(durum.HedefKalan(Kirmizi), Is.EqualTo(9));
            Assert.That(durum.KalanHamle, Is.EqualTo(18));
        }

        [Test]
        public void Ekran_degisince_hedefler_eslemede_yeniden_kurulur()
        {
            var durum = Kur();
            durum.OlayiIsle(new EkranDegisti(2, 0));
            Assert.That(durum.HedeflerYenilenecek, Is.True);

            bool yenilendi = durum.Esitle(20, 0, new List<string> { "renk:3" }, tur => 7);
            Assert.That(yenilendi, Is.True);
            Assert.That(durum.Turler, Is.EqualTo(new[] { "renk:3" }));
            Assert.That(durum.HedefKalan("renk:3"), Is.EqualTo(7));
            Assert.That(durum.HedeflerYenilenecek, Is.False);
        }
    }
}
