using System;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.Testler.Ortak;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;
using NUnit.Framework;

namespace CatRoyal.Cekirdek.Testler.Kurallar
{
    /// <summary>Uygulamayla gelen ödül, alan ve dönem içeriği (GDD 9.5, 9.6, 9.8, 9.9).</summary>
    [TestFixture]
    [Category("Kural")]
    public class MetaIcerikTestleri
    {
        private static readonly DateTime Simdi = new DateTime(2026, 5, 6, 12, 0, 0, DateTimeKind.Utc);

        private static ParametreTablosu P => ProjeDosyalari.Parametreler;

        [Test]
        [Property("GDD", "9.5.6")]
        public void Gunluk_odul_penceresi_verilecek_odulu_gosterir()
        {
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = 100 };
            var zaman = Simdi;

            // Üç set boyunca her gün; sonra iki gün kaçırılır.
            for (int i = 0; i < 25; i++)
            {
                var (set, alinan) = oyuncu.GunlukOdul.Hafta(zaman);
                Assert.That(alinan, Is.EqualTo(i % 7));
                Assert.That(set, Is.EqualTo(i / 7 % 3));
                int para = oyuncu.Cuzdan.Bakiye;
                var odul = MetaIcerik.GunlukOduluAl(oyuncu, zaman)!;
                Assert.That(odul.Para, Is.EqualTo(MetaIcerik.GunlukOdul(set, alinan).Para));
                Assert.That(oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + odul.Para));
                Assert.That(oyuncu.GunlukOdul.Hafta(zaman), Is.EqualTo((set, alinan + 1)));
                Assert.That(MetaIcerik.GunlukOduluAl(oyuncu, zaman), Is.Null, "Aynı gün ikinci kez verilmez.");
                zaman = zaman.AddDays(1);
            }

            zaman = zaman.AddDays(2);
            Assert.That(oyuncu.GunlukOdul.Hafta(zaman).Alinan, Is.EqualTo(0));
            MetaIcerik.GunlukOduluAl(oyuncu, zaman);
            Assert.That(oyuncu.GunlukOdul.HaftalikSeri, Is.EqualTo(1));
        }

        [Test]
        [Property("GDD", "9.8.12, 9.9.5")]
        public void Hatlarin_her_basamaginda_ucretsiz_odul_vardir()
        {
            var oyuncu = new Oyuncu(P, Simdi);
            MetaIcerik.HatOdulleriniVer(oyuncu);
            foreach (var hat in new[] { oyuncu.SezonHatti, oyuncu.HaftalikHat })
            {
                Assert.That(Enumerable.Range(0, hat.BasamakSayisi).All(i => hat.UcretsizOdul(i) != null));
                Assert.That(hat.UcretsizOdul(hat.BasamakSayisi), Is.Null);
            }

            Assert.That(MetaIcerik.SezonOdulleri().Sum(o => o!.Para), Is.EqualTo(800));
            Assert.That(MetaIcerik.SezonOdulleri().Sum(o => o!.SinirsizCanDakika), Is.EqualTo(60));
        }

        [Test]
        [Property("GDD", "9.8.11, 9.9.7")]
        public void Donemler_simdiyi_kapsar_ve_ardisiktir()
        {
            for (var gun = new DateTime(2026, 11, 25, 23, 59, 0, DateTimeKind.Utc); gun.Year < 2028; gun = gun.AddDays(1))
            {
                foreach (var donem in new Func<DateTime, DonemBilgisi>[] { MetaIcerik.Sezon, MetaIcerik.Hafta })
                {
                    var bilgi = donem(gun);
                    Assert.That(bilgi.Bitis, Is.GreaterThan(gun));
                    Assert.That(donem(bilgi.Bitis.AddSeconds(-1)).Kimlik, Is.EqualTo(bilgi.Kimlik));
                    Assert.That(donem(bilgi.Bitis).Kimlik, Is.Not.EqualTo(bilgi.Kimlik));
                }

                Assert.That(MetaIcerik.Hafta(gun).Bitis.DayOfWeek, Is.EqualTo(DayOfWeek.Monday));
            }
        }

        [Test]
        [Property("GDD", "9.6.2, 9.6.4, 9.6.7")]
        public void Oyun_odasi_yildizla_biter_ve_sandigi_bir_kez_acilir()
        {
            var gorevler = MetaIcerik.OyunOdasi();
            Assert.That(gorevler, Has.Count.EqualTo(P.TamSayi("alan_gorev_sayisi")));
            Assert.That(gorevler.Sum(g => g.YildizFiyati), Is.EqualTo(P.TamSayi(MetaParametreAdlari.AlanBasinaBolum)));

            var oyuncu = new Oyuncu(P, Simdi) { Yildiz = 3 };
            MetaIcerik.AlaniKur(oyuncu);
            Assert.That(MetaIcerik.InsaEt(oyuncu, "zemin"), Is.False, "Önce dağınıklık toplanır.");
            Assert.That(MetaIcerik.InsaEt(oyuncu, "daginik"), Is.True);
            Assert.That(oyuncu.Yildiz, Is.EqualTo(2));

            // Yeniden kurmak başlanmış alanı bozmaz.
            MetaIcerik.AlaniKur(oyuncu);
            Assert.That(oyuncu.Alan.InsaEdildi("daginik"), Is.True);

            oyuncu.Yildiz = 79;
            oyuncu.Yildiz -= oyuncu.Alan.HepsiniInsaEt(oyuncu.Yildiz);
            Assert.That(oyuncu.Yildiz, Is.EqualTo(0));
            Assert.That(oyuncu.Alan.Durum, Is.EqualTo(AlanDurumu.SandikHazir));

            int para = oyuncu.Cuzdan.Bakiye;
            Assert.That(MetaIcerik.AlanSandiginiAc(oyuncu, Simdi), Is.Not.Null);
            Assert.That(oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + P.TamSayi(MetaParametreAdlari.AlanSandigiPara)));
            Assert.That(MetaIcerik.AlanSandiginiAc(oyuncu, Simdi), Is.Null);
            Assert.That(oyuncu.Alan.Durum, Is.EqualTo(AlanDurumu.Bekliyor));
            MetaIcerik.AlaniKur(oyuncu);
            Assert.That(oyuncu.Alan.Durum, Is.EqualTo(AlanDurumu.Bekliyor));
        }

        [Test]
        [Property("GDD", "9.6.4")]
        public void Yayimlanan_alan_kadar_oda_vardir() =>
            Assert.That(MetaIcerik.AlanSayisi, Is.EqualTo(1), "Yeni alan eklenince AlaniKur onu da vermeli.");

        [TestCase(true)]
        [TestCase(false)]
        [Property("GDD", "10.2.4")]
        public void Keyfine_tekrar_odul_ve_ilerleme_vermez(bool kazan)
        {
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = 60, SiradakiBolum = 20 };
            int para = oyuncu.Cuzdan.Bakiye;
            var akis = new BolumAkisi(oyuncu, new ZorlukEtiketTablosu(), 6) { Kurtarma = true, Odulsuz = true };
            Assert.That(akis.MiniOyunuBaslat(Simdi), Is.True);
            var sonuc = akis.MiniOyunSonucunuIsle(kazan ? MiniOyunDurumu.Kazanildi : MiniOyunDurumu.Kaybedildi, Simdi);

            Assert.That(sonuc.Kazanildi, Is.EqualTo(kazan));
            Assert.That(sonuc.Kaybedildi, Is.EqualTo(!kazan));
            Assert.That(sonuc.Para + sonuc.Yildiz + sonuc.SezonHatPuani + sonuc.HaftalikHatPuani, Is.Zero);
            Assert.That(oyuncu.Cuzdan.Bakiye, Is.EqualTo(para));
            Assert.That(oyuncu.Yildiz, Is.Zero);
            Assert.That(oyuncu.KazanmaSerisi, Is.Zero);
            Assert.That(oyuncu.SezonHatti.BasamakPuani, Is.Zero);
            Assert.That(oyuncu.SiradakiBolum, Is.EqualTo(20));
        }
    }
}
