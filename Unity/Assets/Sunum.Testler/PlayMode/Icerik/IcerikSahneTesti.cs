using System;
using System.Collections;
using System.IO;
using System.Reflection;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Sunum.Icerik;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Icerik
{
    /// <summary>
    /// S1-30, S1-31 sahnede: oyun kökü sahte sunucuya bağlı; deneme paketi sunucuya konup <c>SunucuylaEsitle</c> ile
    /// iner. Eski arayüz bu testlerde kapatılır (yeni durumları çizmiyor; ekranlar F/E'nin). Oyuncu kaydı ve indirilen
    /// paketler geçici klasöre yazılır.
    /// </summary>
    public class IcerikSahneTesti
    {
        private OyunSahnesiErisimi _oyun;
        private OyunKoku _koku;
        private string _paketKlasoru;

        private BolumDenetleyici Denetleyici => _koku.Denetleyici;
        private DateTime Simdi => _koku.Simdi;
        private int Can => _koku.Oyuncu.Can.Mevcut(Simdi);
        private int IlkKurtarma => _koku.Veri.Parametreler.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);

        private IEnumerator Ac()
        {
            _oyun = new OyunSahnesiErisimi();
            yield return _oyun.Ac();

            // Start'tan önce: indirilen paketler geçici klasöre.
            _koku = UnityEngine.Object.FindAnyObjectByType<OyunKoku>();
            _paketKlasoru = Path.Combine(Path.GetTempPath(), "catroyal_icerik_" + Guid.NewGuid().ToString("N"));
            _koku.PaketDeposu = new IndirilenPaketDeposu(_paketKlasoru);

            float bitis = Time.realtimeSinceStartup + 5f;
            while (!_oyun.BolumOncesiHazir && _oyun.Hata == null)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(bitis), "Bölüm öncesi ekranı gelmedi");
                yield return null;
            }

            Assert.That(_oyun.Hata, Is.Null);
            _koku.GetComponent<EskiArayuz>().enabled = false;
        }

        /// <summary>Deneme paketini sahte sunucuya koyar ve eşitler (dosya yazılmaz; veri/bolumler değişmez).</summary>
        private void DenemePaketiniIndir(int? sonBolum = null, int[] miniOyunlu = null)
        {
            Assert.That(_koku.PaketKaynagi.PaketVar, Is.False, "Depoda paket yok: örnek dosyalarla açıldı.");
            _koku.Sunucu.PaketYayimla(DenemePaketi.Kur(_koku.Veri, sonBolum: sonBolum, miniOyunluKurtarmalar: miniOyunlu));
            Assert.That(_koku.SunucuylaEsitle(), Is.True);
            Assert.That(_koku.PaketKaynagi.PaketVar, Is.True);
            Assert.That(ReferenceEquals(_koku.BolumKaynagi, _koku.PaketKaynagi), Is.True);
        }

        private void BolumeGel(int bolum)
        {
            _koku.Oyuncu.EnYuksekBolum = bolum;
            Denetleyici.BolumuYenile();
        }

        [TearDown]
        public void Temizle()
        {
            var masa = UnityEngine.Object.FindAnyObjectByType<FirlatBirlestirSahnesi>();
            if (masa != null)
            {
                UnityEngine.Object.Destroy(masa.gameObject);
            }

            _oyun?.Dispose();
            _oyun = null;
            if (_paketKlasoru != null && Directory.Exists(_paketKlasoru))
            {
                Directory.Delete(_paketKlasoru, true);
            }
        }

        [UnityTest]
        public IEnumerator Inen_paket_diske_yazilir_ve_kurtarma_bolumunde_kayipta_can_ayni_kalir()
        {
            yield return Ac();
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(1), "Paket yokken ilk örnek dosya.");

            DenemePaketiniIndir();
            Assert.That(Directory.GetFiles(_paketKlasoru, "paket_001.json").Length, Is.EqualTo(1), "İnen paket diske yazıldı.");

            // Karşılaştırma: kurtarmadan önceki olağan bölümden çıkmak bir can düşürür.
            BolumeGel(IlkKurtarma - 1);
            Assert.That(Denetleyici.Tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.NormalAkis));
            int can = Can;
            Assert.That(Denetleyici.BolumuBaslat(), Is.True);
            yield return null;
            Denetleyici.CikisiOnayla();
            Assert.That(Denetleyici.Sonuc.CanDustu, Is.True);
            Assert.That(Can, Is.EqualTo(can - 1));

            // 12. bölüm: kurtarma bölümü açılır; kayıpta can aynı kalır ve aynı bölüm tekrarlanır.
            BolumeGel(IlkKurtarma);
            var tanim = Denetleyici.Tanim;
            Assert.That(tanim.Numara, Is.EqualTo(IlkKurtarma));
            Assert.That(tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
            Assert.That(tanim.Oynanabilir, Is.True);

            can = Can;
            Assert.That(Denetleyici.BolumuBaslat(), Is.True);
            Assert.That(Denetleyici.Akis.Kurtarma, Is.True);
            yield return null;
            Denetleyici.CikisiOnayla();
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.Sonuc));
            Assert.That(Denetleyici.Sonuc.Kaybedildi, Is.True);
            Assert.That(Denetleyici.Sonuc.CanDustu, Is.False);
            Assert.That(Can, Is.EqualTo(can), "Kurtarma bölümünde kayıpta can düşmez.");

            Denetleyici.BolumuYinele();
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(IlkKurtarma));
            Assert.That(Denetleyici.Tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
        }

        [UnityTest]
        public IEnumerator Mini_oyunlu_kurtarma_bolumu_masayi_acar_kayipta_can_ayni_kazaninca_ilerler()
        {
            yield return Ac();
            DenemePaketiniIndir(miniOyunlu: new[] { 1 });

            BolumeGel(IlkKurtarma);
            var tanim = Denetleyici.Tanim;
            Assert.That(KurtarmaMiniOyunu.Oynanir(tanim), Is.True);

            // Gerçek masa açılır; oyuncu çıkar (oyun sürerken kapanış). Kurtarma bölümünde can düşmez.
            var mini = new KurtarmaMiniOyunu(_koku);
            BolumSonucu sonuc = null;
            int can = Can;
            Assert.That(mini.Baslat(tanim, (akis, s) => sonuc = s), Is.True);
            Assert.That(mini.Acik, Is.True);
            yield return null;
            var masa = UnityEngine.Object.FindAnyObjectByType<FirlatBirlestirSahnesi>();
            Assert.That(masa, Is.Not.Null, "Masa açılmadı.");
            typeof(FirlatBirlestirSahnesi).GetMethod("Kapat", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(masa, null);
            yield return null;

            Assert.That(mini.Acik, Is.False);
            Assert.That(sonuc, Is.Not.Null);
            Assert.That(sonuc.Kaybedildi, Is.True);
            Assert.That(sonuc.CanDustu, Is.False);
            Assert.That(Can, Is.EqualTo(can));
            Assert.That(_koku.Oyuncu.EnYuksekBolum, Is.EqualTo(IlkKurtarma));

            // Kazanma: sahte masa hemen "kazanıldı" ile kapanır. Kurtarma parası ve ilerleme.
            int para = _koku.Oyuncu.Cuzdan.Bakiye;
            var kazanan = new KurtarmaMiniOyunu(_koku, (veri, p, tohum, kapandi) => kapandi(MiniOyunDurumu.Kazanildi));
            sonuc = null;
            Assert.That(kazanan.Baslat(Denetleyici.Tanim, (akis, s) => sonuc = s), Is.True);
            Assert.That(sonuc.Kazanildi, Is.True);
            int kurtarmaParasi = _koku.Veri.Parametreler.TamSayi(TasarimParametreAdlari.KurtarmaKazanmaParasi);
            Assert.That(sonuc.Para, Is.EqualTo(kurtarmaParasi));
            Assert.That(_koku.Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + kurtarmaParasi));
            Assert.That(_koku.Oyuncu.EnYuksekBolum, Is.EqualTo(IlkKurtarma + 1));

            // Kazanınca sıradaki bölüm ilerlemeden gelir.
            Denetleyici.SonrakiBolumeGec();
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(IlkKurtarma + 1));
            Assert.That(Denetleyici.Tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.NormalAkis));
            Assert.That(Denetleyici.Tanim.Oynanabilir, Is.True);
        }

        [UnityTest]
        public IEnumerator Paket_bitince_yeni_bolumler_yakinda_bolum_baslamaz()
        {
            yield return Ac();
            DenemePaketiniIndir(sonBolum: 14);

            BolumeGel(14);
            Assert.That(Denetleyici.Tanim.Erisim, Is.EqualTo(BolumErisimi.Hazir));

            BolumeGel(15);
            var tanim = Denetleyici.Tanim;
            Assert.That(tanim.Numara, Is.EqualTo(15));
            Assert.That(tanim.Erisim, Is.EqualTo(BolumErisimi.Yayimlanmadi));
            Assert.That(tanim.Veri, Is.Null);
            Assert.That(Denetleyici.Hata, Is.Null);
            Assert.That(Denetleyici.BolumuBaslat(), Is.False);
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.BolumOncesi));
            yield return null;
        }
    }
}
