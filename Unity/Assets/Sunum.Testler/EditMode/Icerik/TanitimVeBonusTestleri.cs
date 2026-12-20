using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using NUnit.Framework;

namespace CatRoyal.Sunum.Testler.Icerik
{
    /// <summary>S1-32, S1-33: bonus işareti, engel tanıtım kayıtları ve deneme paketi durakları.</summary>
    public class TanitimVeBonusTestleri
    {
        private OyunVerisi _veri;
        private IReadOnlyList<string> _ornekler;
        private ParametreTablosu P => _veri.Parametreler;

        [SetUp]
        public void Kur()
        {
            _veri = OyunVerisi.Yukle();
            _ornekler = _veri.BolumMetinleri();
        }

        private BolumVerisi Bolum(int no) =>
            no >= 1 && no <= _ornekler.Count ? BolumYukleyici.JsondanOku(_ornekler[no - 1], P) : null;

        private BolumTanimi Tanim(int no, KurtarmaBolumuDurumu durum = KurtarmaBolumuDurumu.NormalAkis) =>
            new BolumTanimi(no, BolumErisimi.Hazir, durum, Bolum(no), ZorlukEtiketi.Normal);

        [Test]
        public void Bonus_isareti_bonus_takviminden_okunur()
        {
            var isaret = new BonusIsareti(P);
            int ilk = P.TamSayi(TasarimParametreAdlari.AcilisBonusBolumleri);
            Assert.That(isaret.Mi(ilk), Is.True);
            Assert.That(isaret.Mi(ilk - 1), Is.False);
            Assert.That(isaret.Mi(Tanim(ilk)), Is.True);
            Assert.That(isaret.Mi((BolumTanimi)null), Is.False);

            // Kurtarma bölümü bonus sayılmaz.
            Assert.That(isaret.Mi(Tanim(ilk, KurtarmaBolumuDurumu.KurtarmaBolumu)), Is.False);
            Assert.That(IcerikMetinleri.Bonus(Tanim(ilk), isaret), Is.EqualTo(Metinler.Al("icerik.bonus_bolumu")));
            Assert.That(IcerikMetinleri.Bonus(Tanim(ilk - 1), isaret), Is.Null);
        }

        [Test]
        public void Tanitim_bolumunde_yeni_turler_kuyruga_girer_baska_bolumde_girmez()
        {
            var tanitimlar = new EngelTanitimlari(P, Bolum);
            int ilk = P.TamSayi(TasarimParametreAdlari.TanitimIlkBolum);
            Assert.That(ilk, Is.LessThanOrEqualTo(_ornekler.Count), "Örnek bölümler tanıtım bölümünü kapsamalı.");
            Assert.That(tanitimlar.TanitimBolumuMu(ilk), Is.True);
            Assert.That(tanitimlar.TanitimBolumuMu(ilk + 1), Is.False);

            var kuyruk = new PencereKuyrugu();
            Assert.That(tanitimlar.Ekle(kuyruk, Tanim(ilk + 1)), Is.EqualTo(0));

            var yeni = tanitimlar.YeniTurler(Tanim(ilk));
            Assert.That(yeni, Is.Not.Empty);
            Assert.That(yeni, Has.None.EqualTo("engel:ParaTasi"));
            Assert.That(tanitimlar.Ekle(kuyruk, Tanim(ilk)), Is.EqualTo(yeni.Count));
            Assert.That(tanitimlar.Ekle(kuyruk, Tanim(ilk)), Is.EqualTo(0), "Bekleyen tanıtım ikinci kez girmez.");

            // Hepsi gösterilince (biri atlanarak) yeniden girmez.
            bool atla = true;
            while (kuyruk.Ac() != null)
            {
                Assert.That(kuyruk.Acik.Tur, Is.EqualTo(PencereTuru.Tanitim));
                Assert.That(kuyruk.Acik.Oncelik, Is.EqualTo(Pencere.EngelOnceligi));
                if (atla)
                {
                    Assert.That(kuyruk.Atla(), Is.True);
                }
                else
                {
                    kuyruk.Kapat();
                }

                atla = false;
            }

            Assert.That(tanitimlar.Ekle(kuyruk, Tanim(ilk)), Is.EqualTo(0));
        }

        [Test]
        public void Oynanamayan_ya_da_kurtarma_bolumu_tanitim_vermez()
        {
            var tanitimlar = new EngelTanitimlari(P, Bolum);
            int ilk = P.TamSayi(TasarimParametreAdlari.TanitimIlkBolum);
            Assert.That(tanitimlar.YeniTurler(null), Is.Empty);
            Assert.That(tanitimlar.YeniTurler(new BolumTanimi(ilk, BolumErisimi.Yayimlanmadi, KurtarmaBolumuDurumu.NormalAkis, null, ZorlukEtiketi.Normal)), Is.Empty);
            Assert.That(tanitimlar.YeniTurler(Tanim(ilk, KurtarmaBolumuDurumu.KurtarmaBolumu)), Is.Empty);
        }

        [Test]
        public void Engel_adi_tablodan_gelir_tabloda_yoksa_ayrilir()
        {
            Assert.That(EngelTanitimlari.Ad("engel:SertBlok"), Is.EqualTo("Sert blok"));
            Assert.That(EngelTanitimlari.Ad("engel:BilinmeyenYeniEngel"), Is.EqualTo("Bilinmeyen yeni engel"));
        }

        [Test]
        public void Deneme_duraklari_tanitim_kurtarma_bonus_ve_paket_sonunu_verir()
        {
            var tam = DenemePaketi.Duraklar(P);
            Assert.That(tam.Tanitim, Is.EqualTo(P.TamSayi(TasarimParametreAdlari.TanitimIlkBolum)));
            Assert.That(tam.Kurtarma, Is.EqualTo(P.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum)));
            Assert.That(tam.Bonus, Is.EqualTo(P.TamSayi(TasarimParametreAdlari.AcilisBonusBolumleri)));
            Assert.That(tam.Yakinda, Is.EqualTo(0), "Tam paket kısa değil.");

            var kisa = DenemePaketi.Duraklar(P, tam.Kurtarma + 2);
            Assert.That(kisa.Yakinda, Is.EqualTo(tam.Kurtarma + 3));
        }
    }
}
