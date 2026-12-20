using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using CatRoyal.Sunum.MiniOyun;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.MiniOyun
{
    /// <summary>
    /// S1-25: mini oyun göstergesi yeni çatıda. Masa açılınca gösterge ekranı gelir (siparişler, atış, çıkış), çıkış ve
    /// sonuç penceresindeki "Devam" masayı kapatır ve önceki ekrana (kurtarma bölümünde sonuç ekranına) dönülür.
    /// Sunum'da OnGUI kalmamıştır. Bölüm dosyası yazılmaz; deneme paketi çalışma anında kurulur.
    /// </summary>
    public class MiniOyunArayuzuTestleri
    {
        private OyunSahnesiErisimi _oyun;
        private OyunKoku _koku;
        private string _paketKlasoru;

        private BolumDenetleyici Denetleyici => _koku.Denetleyici;

        private EkranYoneticisi Yonetici => _koku.Ekranlar;

        private static FirlatBirlestirSahnesi Masa => UnityEngine.Object.FindAnyObjectByType<FirlatBirlestirSahnesi>();

        [TearDown]
        public void Temizle()
        {
            if (Masa != null)
            {
                UnityEngine.Object.Destroy(Masa.gameObject);
            }

            _oyun?.Dispose();
            _oyun = null;
            if (_paketKlasoru != null && Directory.Exists(_paketKlasoru))
            {
                Directory.Delete(_paketKlasoru, true);
            }

            _paketKlasoru = null;
        }

        private IEnumerator Ac()
        {
            _oyun = new OyunSahnesiErisimi();
            yield return _oyun.Ac();
            _koku = UnityEngine.Object.FindAnyObjectByType<OyunKoku>();
            _paketKlasoru = Path.Combine(Path.GetTempPath(), "catroyal_minioyun_" + Guid.NewGuid().ToString("N"));
            _koku.PaketDeposu = new IndirilenPaketDeposu(_paketKlasoru);
            yield return Bekle(() => _oyun.BolumOncesiHazir || _oyun.Hata != null, 10f, "Bölüm öncesi gelmedi");
            Assert.That(_oyun.Hata, Is.Null);
            yield return null;
        }

        private static IEnumerator Bekle(Func<bool> kosul, float saniye, string mesaj)
        {
            float bitis = Time.realtimeSinceStartup + saniye;
            while (!kosul())
            {
                if (Time.realtimeSinceStartup > bitis)
                {
                    Assert.Fail(mesaj + " (" + saniye + " sn)");
                }

                yield return null;
            }
        }

        /// <summary>Masadaki bir nesneyi kaybetme bölgesinde tutup zamanı ilerletir: oyun kaybedilir (GDD 10.8.2).</summary>
        private static void Kaybettir(FirlatBirlestirSahnesi masa)
        {
            var oyun = masa.Oyun;
            int kimlik = oyun.Nesneler.First().Kimlik;
            oyun.KaybetmeBolgesi(kimlik, true);
            oyun.Ilerle(1000);
            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Kaybedildi));
        }

        [Test]
        public void Sunumda_OnGUI_kalmadi()
        {
            var ongui = typeof(OyunKoku).Assembly.GetTypes()
                .Where(t => typeof(MonoBehaviour).IsAssignableFrom(t))
                .Where(t => t.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) != null)
                .Select(t => t.Name)
                .ToList();
            Assert.That(ongui, Is.Empty, "OnGUI kullanan Sunum bileşeni kaldı");
        }

        [UnityTest]
        public IEnumerator Masa_acilinca_gosterge_gelir_cikinca_onceki_ekrana_donulur()
        {
            yield return Ac();
            var onceki = Yonetici.GecerliEkran;
            Assert.That(onceki, Is.InstanceOf<BolumOncesiEkrani>());

            Denetleyici.GelistiriciMiniOyunuDene();
            yield return null;
            yield return null;

            var ekran = Yonetici.GecerliEkran as MiniOyunEkrani;
            Assert.That(ekran, Is.Not.Null, "Mini oyun göstergesi açılmadı");
            Assert.That(ekran.Sahne, Is.SameAs(Masa));
            Assert.That(Yonetici.Tuval.Tuval.enabled, Is.True, "Mini oyun açıkken tuval kapanmamalı");
            Assert.That(ekran.SiparisMetni, Does.StartWith("S"), "Siparişler yazılmadı");
            Assert.That(ekran.AtisMetni, Is.EqualTo(Metinler.Al("minioyun.atis_satiri", 0, Masa.Oyun.SiradakiSeviye, Masa.Oyun.SonrakiSeviye)));
            Assert.That(ekran.OtomatikGorunur, Is.True);
            Assert.That(ekran.UstSeritPiksel, Is.GreaterThan(0f));

            ekran.CikisDugmesi.onClick.Invoke();
            yield return null;

            Assert.That(Masa, Is.Null, "Çıkış masayı kapatmadı");
            Assert.That(Denetleyici.MiniOyunAcik, Is.False);
            Assert.That(Denetleyici.enabled, Is.True);
            Assert.That(Yonetici.GecerliEkran, Is.SameAs(onceki), "Önceki ekrana dönülmedi");
        }

        [UnityTest]
        public IEnumerator Oyun_bitince_sonuc_penceresi_acilir_devam_masayi_kapatir()
        {
            yield return Ac();
            var onceki = Yonetici.GecerliEkran;
            Denetleyici.GelistiriciMiniOyunuDene();
            yield return null;
            var ekran = (MiniOyunEkrani)Yonetici.GecerliEkran;

            Kaybettir(Masa);
            yield return null;
            yield return null;

            var pencere = ekran.SonucPenceresi;
            Assert.That(pencere, Is.Not.Null, "Sonuç penceresi açılmadı");
            Assert.That(pencere.BaslikMetni, Is.EqualTo(Metinler.Al("minioyun.kaybedildi")));
            Assert.That(ekran.OtomatikGorunur, Is.False);
            Assert.That(Masa, Is.Not.Null, "Masa pencere kapanmadan kapanmamalı");

            pencere.DevamDugmesi.onClick.Invoke();
            yield return null;

            Assert.That(Masa, Is.Null);
            Assert.That(Yonetici.PencereAcik, Is.False);
            Assert.That(Yonetici.GecerliEkran, Is.SameAs(onceki));
        }

        [UnityTest]
        public IEnumerator Kurtarma_bolumunde_devam_sonuc_ekranini_acar_can_dusmez()
        {
            yield return Ac();
            _koku.Sunucu.PaketYayimla(DenemePaketi.Kur(_koku.Veri, miniOyunluKurtarmalar: new[] { 1 }));
            Assert.That(_koku.SunucuylaEsitle(), Is.True);
            int ilkKurtarma = _koku.Veri.Parametreler.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);
            _koku.Oyuncu.EnYuksekBolum = ilkKurtarma;
            Denetleyici.BolumuYenile();
            Assert.That(KurtarmaMiniOyunu.Oynanir(Denetleyici.Tanim), Is.True);
            yield return null;

            int can = _koku.Oyuncu.Can.Mevcut(_koku.Simdi);
            Assert.That(Denetleyici.BolumuBaslat(), Is.True);
            yield return null;
            var ekran = Yonetici.GecerliEkran as MiniOyunEkrani;
            Assert.That(ekran, Is.Not.Null, "Kurtarma bölümünde mini oyun göstergesi açılmadı");

            Kaybettir(Masa);
            yield return null;
            yield return null;
            ekran.SonucPenceresi.DevamDugmesi.onClick.Invoke();
            yield return null;

            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.Sonuc));
            Assert.That(Denetleyici.Sonuc.Kaybedildi, Is.True);
            Assert.That(Yonetici.GecerliEkran, Is.InstanceOf<SonucEkrani>(), "Sonuç ekranı açılmadı");
            Assert.That(_koku.Oyuncu.Can.Mevcut(_koku.Simdi), Is.EqualTo(can), "Kurtarma bölümünde kayıpta can düşmez");
        }
    }
}
