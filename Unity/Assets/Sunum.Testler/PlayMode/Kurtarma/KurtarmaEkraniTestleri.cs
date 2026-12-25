using System.Collections;
using System.Collections.Generic;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Kurtarma;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Kurtarma
{
    /// <summary>
    /// Uygulamayla gelen beş kurtarma bölümü gerçek ekranla baştan sona oynanır: giriş, hamleler, kurtuluş ya da kayıp,
    /// sonuç, tekrar ve ardından gelen olağan bölüm (GDD 10.2). Kare süresi sabittir; test gerçek saatten hızlı akar.
    /// </summary>
    public class KurtarmaEkraniTestleri
    {
        private const int EnCokKare = 6000;

        private OyunSahnesiErisimi _oyun;
        private OyunKoku _koku;

        private static readonly int[] Bolumler = { 6, 12, 18, 24, 30 };

        private BolumDenetleyici Denetleyici => _koku.Denetleyici;
        private int Can => _koku.Oyuncu.Can.Mevcut(_koku.Simdi);
        private static KurtarmaEkrani Ekran => Object.FindAnyObjectByType<KurtarmaEkrani>(FindObjectsInactive.Include);

        [SetUp]
        public void Hizlandir() => Time.captureDeltaTime = 0.04f;

        [TearDown]
        public void Temizle()
        {
            Time.captureDeltaTime = 0f;
            _oyun?.Dispose();
            _oyun = null;
        }

        private IEnumerator Ac(int bolum)
        {
            _oyun = new OyunSahnesiErisimi();
            yield return _oyun.Ac();
            _koku = Object.FindAnyObjectByType<OyunKoku>();
            yield return Bekle(() => _oyun.BolumOncesiHazir, "bölüm öncesi ekranı");
            BolumeGel(bolum);
        }

        private void BolumeGel(int bolum)
        {
            _koku.Oyuncu.EnYuksekBolum = bolum;
            _koku.Oyuncu.SiradakiBolum = bolum;
            Denetleyici.BolumuYenile();
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(bolum));
        }

        private static IEnumerator Bekle(System.Func<bool> kosul, string ne)
        {
            for (int kare = 0; !kosul(); kare++)
            {
                Assert.That(kare, Is.LessThan(EnCokKare), $"Beklenen gelmedi: {ne}");
                yield return null;
            }
        }

        private static IEnumerator Kareler(int adet)
        {
            for (int i = 0; i < adet; i++)
            {
                yield return null;
            }
        }

        /// <summary>Bölümü başlatır ve sahnenin girişinin bitmesini bekler.</summary>
        private IEnumerator Baslat()
        {
            Assert.That(Denetleyici.Tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
            Assert.That(Denetleyici.BolumuBaslat(), Is.True);
            yield return null;
            Assert.That(Ekran, Is.Not.Null);
            Assert.That(Ekran.Acik, Is.True, "Kurtarma bölümünde kurtarma ekranı açılır.");
            Assert.That(Ekran.Sahne, Is.Not.Null);
            Assert.That(Ekran.Sahne.Evre, Is.EqualTo(SahneEvresi.Giris));
            Assert.That(Ekran.Sahne.D, Is.EqualTo(0f).Within(1e-4f), "Sahne her denemede baştan başlar.");
            Assert.That(Ekran.Sahne.P, Is.EqualTo(0f));
            yield return Bekle(() => Ekran.Sahne.Evre == SahneEvresi.Oyun, "girişin bitmesi");
            Assert.That(Denetleyici.Oturum.Tehlike.Deger, Is.EqualTo(0), "Giriş oynarken tehlike işlemez.");
        }

        [UnityTest]
        public IEnumerator Bes_bolum_oynanir_kral_kurtulur_odul_bir_kez_verilir([ValueSource(nameof(Bolumler))] int bolum)
        {
            yield return Ac(bolum);
            int para = _koku.Oyuncu.Cuzdan.Bakiye;
            int can = Can;
            yield return Baslat();
            string sahne = Denetleyici.Oturum.Tehlike.Tanim.Sahne;
            Assert.That(sahne, Is.EqualTo(KurtarmaSahneleri.Adlar[System.Array.IndexOf(Bolumler, bolum)]));

            float oncekiP = 0f;
            int oncekiAsama = 0;
            bool kazanma = false;
            for (int kare = 0; Denetleyici.Asama == BolumAsamasi.Oyun; kare++)
            {
                Assert.That(kare, Is.LessThan(EnCokKare), "Bölüm bitmedi.");
                var s = Ekran.Sahne;
                Assert.That(s.D, Is.InRange(0f, 1f));
                Assert.That(s.P, Is.GreaterThanOrEqualTo(oncekiP), "Kurtuluş geri gitmez.");
                Assert.That(s.Asama, Is.GreaterThanOrEqualTo(oncekiAsama), "Aşama geri gitmez.");
                oncekiP = s.P;
                oncekiAsama = s.Asama;
                kazanma |= s.Evre == SahneEvresi.Kazanma;
                if (Denetleyici.Oturum.Durum == BolumDurumu.Oynaniyor)
                {
                    // Oyuncu düşünürken tehlike yaklaşır, sonra hedefe yarayan hamleyi yapar.
                    if (kare % 12 == 0)
                    {
                        Denetleyici.GelistiriciHamleOyna(-1);
                    }
                }

                yield return null;
            }

            Assert.That(kazanma, Is.True, "Kurtuluş gösterisi oynadı.");
            Assert.That(oncekiP, Is.EqualTo(1f).Within(1e-3f), "Bütün hedefler yerine indi.");
            Assert.That(Denetleyici.Sonuc.Kazanildi, Is.True);
            int odul = _koku.Veri.Parametreler.TamSayi(TasarimParametreAdlari.KurtarmaKazanmaParasi);
            Assert.That(_koku.Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + odul));
            Assert.That(Can, Is.EqualTo(can));
            yield return Kareler(20);
            Assert.That(_koku.Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + odul), "Ödül bir kez verilir.");
            Assert.That(Ekran.Acik, Is.False, "Sonuç gelince kurtarma ekranı kapanır.");
            Assert.That(Ekran.Sahne, Is.Null);

            // Ardından gelen bölüm olağandır: hamle sayacı ve olağan gösterge geri gelir.
            Denetleyici.SonrakiBolumeGec();
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(bolum + 1));
            Assert.That(Denetleyici.Tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.NormalAkis));
            Assert.That(Denetleyici.BolumuBaslat(), Is.True);
            yield return Kareler(5);
            Assert.That(Ekran.Acik, Is.False);
            Assert.That(Denetleyici.Oturum.Tehlike, Is.Null);
            Assert.That(Denetleyici.Oturum.KalanHamle, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator Hamle_yapilmazsa_tehlike_ulasir_can_gitmez_ve_bolum_bastan_yavas_baslar([ValueSource(nameof(Bolumler))] int bolum)
        {
            yield return Ac(bolum);
            int can = Can;
            int para = _koku.Oyuncu.Cuzdan.Bakiye;
            yield return Baslat();
            double hiz = Denetleyici.Oturum.Tehlike.Hiz;

            float onceki = 0f;
            bool kaybetme = false;
            for (int kare = 0; Denetleyici.Asama == BolumAsamasi.Oyun; kare++)
            {
                Assert.That(kare, Is.LessThan(EnCokKare), "Tehlike ulaşmadı.");
                var s = Ekran.Sahne;
                Assert.That(s.D, Is.GreaterThanOrEqualTo(onceki - 1e-4f), "Hamle yokken tehlike geri gitmez.");
                onceki = s.D;
                if (s.Evre == SahneEvresi.Kaybetme)
                {
                    kaybetme = true;
                }
                else
                {
                    Assert.That(Denetleyici.Oturum.Tehlike.Ulasti && s.Evre != SahneEvresi.Oyun, Is.False);
                }

                yield return null;
            }

            Assert.That(kaybetme, Is.True, "Kayıp gösterisi oynadı.");
            Assert.That(Denetleyici.Sonuc.Kaybedildi, Is.True);
            Assert.That(Denetleyici.Sonuc.CanDustu, Is.False);
            Assert.That(Can, Is.EqualTo(can));
            Assert.That(_koku.Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para));

            Denetleyici.BolumuYinele();
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(bolum));
            yield return Baslat();
            Assert.That(Denetleyici.Oturum.Tehlike.Hiz, Is.LessThan(hiz), "Kayıptan sonra tehlike yavaşlar.");
        }

        [UnityTest]
        public IEnumerator Cikis_penceresi_acikken_tehlike_durur_ve_cikinca_can_gitmez()
        {
            yield return Ac(6);
            int can = Can;
            yield return Baslat();
            Denetleyici.Oturum.ZamanGecir(16, new List<Olay>());
            yield return Kareler(3);
            double deger = Denetleyici.Oturum.Tehlike.Deger;
            Assert.That(deger, Is.GreaterThan(0.2));

            Denetleyici.CikisIste();
            yield return null;
            double acilista = Denetleyici.Oturum.Tehlike.Deger;
            yield return Kareler(60);
            Assert.That(Denetleyici.Oturum.Tehlike.Deger, Is.EqualTo(acilista), "Pencere açıkken saat durur.");

            Denetleyici.CikistanVazgec();
            yield return Kareler(30);
            Assert.That(Denetleyici.Oturum.Tehlike.Deger, Is.GreaterThan(acilista), "Pencere kapanınca saat sürer.");

            Denetleyici.CikisIste();
            Denetleyici.CikisiOnayla();
            yield return Kareler(3);
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.Sonuc));
            Assert.That(Can, Is.EqualTo(can));
            Assert.That(Ekran.Acik, Is.False);
        }

        [UnityTest]
        public IEnumerator Tehlike_kralin_dibindeyken_kazandiran_hamle_kazandirir()
        {
            yield return Ac(12);
            yield return Baslat();
            var oturum = Denetleyici.Oturum;

            // Tehlike krala bir adım kala bekler; hedefte tek yumak kalmıştır.
            double sure = oturum.Tehlike.KalanSaniye;
            Assert.That(oturum.ZamanGecir(sure - 0.05, new List<Olay>()), Is.False);
            Assert.That(oturum.Tehlike.Deger, Is.GreaterThan(0.99));
            string tur = Hedef.RenkTuru(0);
            while (oturum.Hedefler.Kalan(tur) > 1)
            {
                oturum.Hedefler.Say(tur, new List<Olay>());
            }

            Assert.That(Denetleyici.GelistiriciHamleOyna(-1), Is.True);
            yield return Bekle(() => Denetleyici.Asama == BolumAsamasi.Sonuc, "sonuç");
            Assert.That(Denetleyici.Sonuc.Kazanildi, Is.True);
        }

        [UnityTest]
        public IEnumerator Kurtulus_gosterisinde_uygulama_arka_plana_gecerse_kazanim_kaydedilir_ve_bir_kez_odenir()
        {
            yield return Ac(6);
            int para = _koku.Oyuncu.Cuzdan.Bakiye;
            int odul = _koku.Veri.Parametreler.TamSayi(TasarimParametreAdlari.KurtarmaKazanmaParasi);
            yield return Baslat();
            _koku.SendMessage("OnApplicationPause", true);
            Assert.That(_koku.Oyuncu.SiradakiBolum, Is.EqualTo(6), "Süren bölüm arka plana geçince bitmez.");

            for (int kare = 0; Ekran.Sahne.Evre != SahneEvresi.Kazanma; kare++)
            {
                Assert.That(kare, Is.LessThan(EnCokKare), "Bölüm kazanılmadı.");
                if (kare % 6 == 0)
                {
                    Denetleyici.GelistiriciHamleOyna(-1);
                }

                yield return null;
            }

            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.Oyun), "Gösteri sürüyor.");
            Assert.That(_koku.Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para));
            _koku.SendMessage("OnApplicationPause", true);
            Assert.That(_koku.Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + odul));
            Assert.That(_koku.Oyuncu.SiradakiBolum, Is.EqualTo(7));

            yield return Bekle(() => Denetleyici.Asama == BolumAsamasi.Sonuc, "sonuç");
            Assert.That(Denetleyici.Sonuc.Kazanildi, Is.True);
            Assert.That(Denetleyici.Sonuc.Para, Is.EqualTo(odul), "Sonuç ekranı ödülü yine gösterir.");
            Assert.That(_koku.Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + odul), "Ödül iki kez verilmez.");
        }

        [UnityTest]
        public IEnumerator Atlanan_son_gosterisi_izlenenle_ayni_yerde_biter(
            [ValueSource(typeof(KurtarmaSahneleri), nameof(KurtarmaSahneleri.Adlar))] string ad, [Values] bool kazanma)
        {
            yield return Ac(6);
            var izlenen = SonuOynat(ad, kazanma, float.MaxValue);
            foreach (float an in new[] { 0.1f, 0.75f, 1.6f })
            {
                var atlanan = SonuOynat(ad, kazanma, an);
                Assert.That(atlanan.hal, Is.EqualTo(izlenen.hal), $"{an} sn'de atlanınca kralın hali");

                // Zindanda kral dalgayla sallanır; pay onun içindir. Yanlış yerde kalan kral yüzlerce birim uzaktadır.
                Assert.That(Vector2.Distance(atlanan.yer, izlenen.yer), Is.LessThan(130f), $"{an} sn'de atlanınca kralın yeri");
                Assert.That(atlanan.gorunur, Is.EqualTo(izlenen.gorunur));
            }
        }

        /// <summary>Sahneyi tek başına kurar, son gösterisini oynatır; <paramref name="atla"/> saniyede atlar.</summary>
        private (KralHali hal, Vector2 yer, bool gorunur) SonuOynat(string ad, bool kazanma, float atla)
        {
            var alan = UiAraclari.Ac("SahneDenemesi", _koku.Ekranlar.Katman(UiKatmani.Ekran));
            var sahne = KurtarmaSahnesi.Kur(alan, UiTema.Varsayilan, ad);
            sahne.GirisiBaslat(false);
            for (int i = 0; i < 90; i++)
            {
                sahne.TehlikeyiAyarla(0.6f);
                sahne.Guncelle(0.04f);
            }

            Assert.That(sahne.Evre, Is.EqualTo(SahneEvresi.Oyun));
            sahne.SonuBaslat(kazanma);
            while (!sahne.SonBitti)
            {
                if (sahne.EvreZamani >= atla)
                {
                    sahne.SonuAtla();
                }

                sahne.Guncelle(0.04f);
            }

            // Kralın kendi salınımı değil, sahnedeki alanı ölçülür.
            var kral = (RectTransform)sahne.transform.Find("Govde/Kral");
            var sonuc = (sahne.Kral.Hal, kral.anchoredPosition, kral.gameObject.activeInHierarchy);
            Object.DestroyImmediate(alan.gameObject);
            return sonuc;
        }
    }
}
