using System;
using System.Collections;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.AnaEkran;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CatRoyal.Sunum.Testler.AnaEkran
{
    /// <summary>
    /// Ana ekranın işleri gerçek sahnede: sekmeler, günlük ödül, oda görevi, alışveriş ve ödülsüz macera tekrarı.
    /// Kare süresi sabittir; test gerçek saatten hızlı akar.
    /// </summary>
    public class AnaEkranTestleri
    {
        private const int EnCokKare = 600;

        private OyunSahnesiErisimi _oyun;
        private OyunKoku _koku;
        private AnaEkranArayuzu _ana;

        private Oyuncu Oyuncu => _koku.Oyuncu;

        [SetUp]
        public void Hizlandir() => Time.captureDeltaTime = 0.04f;

        [TearDown]
        public void Temizle()
        {
            Time.captureDeltaTime = 0f;
            _oyun?.Dispose();
            _oyun = null;
        }

        private IEnumerator Ac(int bolum, int yildiz = 0, int para = 0)
        {
            _oyun = new OyunSahnesiErisimi();
            yield return _oyun.Ac();
            _koku = Object.FindAnyObjectByType<OyunKoku>();
            yield return Bekle(() => _oyun.BolumOncesiHazir, "bölüm öncesi");
            Oyuncu.EnYuksekBolum = Oyuncu.SiradakiBolum = bolum;
            Oyuncu.OdulVer(new OdulPaketi { Para = para, Yildiz = yildiz }, _koku.Simdi);
            _koku.Denetleyici.BolumuYenile();
            _ana = AnaEkranArayuzu.Baglan(_koku);
            Assert.That(_ana.Durum, Is.EqualTo(AnaEkranArayuzu.Gorunum.Giris));
            Tikla("Dokunma");
            Assert.That(_ana.Durum, Is.EqualTo(AnaEkranArayuzu.Gorunum.Ana));
        }

        private static IEnumerator Bekle(Func<bool> kosul, string ne)
        {
            for (int kare = 0; !kosul(); kare++)
            {
                Assert.That(kare, Is.LessThan(EnCokKare), "Beklenen gelmedi: " + ne);
                yield return null;
            }
        }

        private static void Tikla(string ad)
        {
            var dugme = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == ad);
            Assert.That(dugme, Is.Not.Null, "Düğme yok: " + ad);
            dugme.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator Yeni_oyuncuda_butun_sekmeler_acilir_ve_gunluk_pencere_gelmez()
        {
            yield return Ac(1);
            foreach (AnaSekme sekme in Enum.GetValues(typeof(AnaSekme)))
            {
                _ana.SekmeyeGec(sekme);
                yield return Bekle(() => Object.FindObjectsByType<AnaSayfa>(FindObjectsSortMode.None).Length == 1, "tek sayfa");
                Assert.That(_ana.Sekme, Is.EqualTo(sekme));
            }

            _ana.SekmeyeGec(AnaSekme.Ana);
            for (int i = 0; i < 60; i++)
            {
                yield return null;
            }

            Assert.That(_koku.Ekranlar.PencereAcik, Is.False, "günlük ödül henüz kapalı");
        }

        [UnityTest]
        public IEnumerator Gunluk_odul_kendiliginden_sunulur_bir_kez_verilir()
        {
            yield return Ac(24);
            yield return Bekle(() => _koku.Ekranlar.UstPencere is GunlukOdulPenceresi, "günlük ödül penceresi");
            int para = Oyuncu.Cuzdan.Bakiye;
            Tikla("GunlukTopla");
            yield return Bekle(() => _koku.Ekranlar.UstPencere is OdulPenceresi, "ödül penceresi");
            Assert.That(Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + MetaIcerik.GunlukOdul(0, 0).Para));
            Assert.That(Oyuncu.GunlukOdul.Alinabilir(_koku.Simdi, Oyuncu.EnYuksekBolum), Is.False);
            Tikla("Topla");
            for (int i = 0; i < 80; i++)
            {
                yield return null;
            }

            Assert.That(_koku.Ekranlar.PencereAcik, Is.False);
            Assert.That(_ana.PencereBeklesin, Is.False, "sayaçlar serbest");
        }

        [UnityTest]
        public IEnumerator Oda_gorevi_yildiz_harcar_ve_esyayi_yerlestirir()
        {
            yield return Ac(5, yildiz: 3);
            _ana.SekmeyeGec(AnaSekme.Saray);
            yield return Bekle(() => Object.FindObjectsByType<AnaSayfa>(FindObjectsSortMode.None).Length == 1, "saray");
            int yildiz = Oyuncu.Yildiz;
            Tikla("Yap_daginik");
            Assert.That(Oyuncu.Yildiz, Is.EqualTo(yildiz - 1));
            Assert.That(Oyuncu.Alan.InsaEdildi("daginik"), Is.True);
            var oda = Object.FindAnyObjectByType<SarayOdasi>();
            yield return Bekle(() => oda.InsaSuruyor, "yıldız odaya varsın");
            yield return Bekle(() => !oda.InsaSuruyor, "döküntü kalksın");
            Tikla("Yap_zemin");
            Assert.That(Oyuncu.Alan.InsaEdildi("zemin"), Is.True);
        }

        [UnityTest]
        public IEnumerator Magazadan_takviye_alinir_para_yetmezse_alinmaz()
        {
            yield return Ac(5, para: 100000);
            _ana.SekmeyeGec(AnaSekme.Magaza);
            yield return null;
            int para = Oyuncu.Cuzdan.Bakiye;
            Tikla("Al_Bomba");
            Assert.That(Oyuncu.Envanter.Adet(TakviyeTuru.Bomba), Is.EqualTo(1));
            Assert.That(Oyuncu.Cuzdan.Bakiye, Is.EqualTo(para - Oyuncu.Magaza.Fiyat(TakviyeTuru.Bomba)));
            Oyuncu.Cuzdan.Harca(Oyuncu.Cuzdan.Bakiye, "test");
            Tikla("Al_Bomba");
            Assert.That(Oyuncu.Envanter.Adet(TakviyeTuru.Bomba), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Kazanilan_bolumun_tekrari_odul_vermez_ve_sira_surer()
        {
            yield return Ac(3);
            _ana.Gizle();
            var d = _koku.Denetleyici;
            Assert.That(d.BolumuBaslat(), Is.True);
            // Kazanılmış bölümün sonuç ekranındaki durum.
            Oyuncu.EnYuksekBolum = Oyuncu.SiradakiBolum = 4;
            typeof(BolumDenetleyici).GetMethod("AsamayaGec", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(d, new object[] { BolumAsamasi.Sonuc });
            d.KazanilaniYenidenOyna();
            Assert.That(d.Tanim.Numara, Is.EqualTo(3));
            Assert.That(d.Odulsuz, Is.True);
            Assert.That(d.MaceraTekrari, Is.False);
            Assert.That(d.BolumuBaslat(), Is.True);
            Assert.That(d.Akis.Odulsuz, Is.True);
            d.CikisiOnayla();
            d.SonrakiBolumeGec();
            Assert.That(d.Tanim.Numara, Is.EqualTo(4));
            Assert.That(d.Odulsuz, Is.False);
        }

        [UnityTest]
        public IEnumerator Mini_oyunun_atis_sayisi_kapaninca_bildirilir()
        {
            yield return Ac(5);
            int atis = -1;
            FirlatBirlestirSahnesi masa = null;
            Action<FirlatBirlestirSahnesi> acildi = s => masa = s;
            FirlatBirlestirSahnesi.Acildi += acildi;
            Assert.That(_koku.Denetleyici.MiniOyunuOyna((_, a) => atis = a), Is.True);
            FirlatBirlestirSahnesi.Acildi -= acildi;
            yield return Bekle(() => masa.Oyun.AtisSayisi > 0, "otomatik atış");
            int beklenen = masa.Oyun.AtisSayisi;
            masa.Kapat();
            Assert.That(atis, Is.EqualTo(beklenen));
        }

        private static void Ayarla(object nesne, string ozellik, object deger) =>
            nesne.GetType().GetProperty(ozellik).GetSetMethod(true).Invoke(nesne, new[] { deger });

        [UnityTest]
        public IEnumerator Oyun_acikken_biten_hafta_hemen_yenilenir()
        {
            yield return Ac(45);
            Oyuncu.HaftalikHat.PuanEkle(3);
            Assert.That(Oyuncu.HaftalikHat.Basamak + Oyuncu.HaftalikHat.BasamakPuani, Is.GreaterThan(0));
            Ayarla(Oyuncu.HaftaDonemi, "Kimlik", "eski-hafta");
            Ayarla(Oyuncu.HaftaDonemi, "Bitis", _koku.Simdi.AddMinutes(-1));
            yield return null;
            yield return null;
            Assert.That(Oyuncu.HaftaDonemi.Kimlik, Is.Not.EqualTo("eski-hafta"));
            Assert.That(Oyuncu.HaftaDonemi.Bitis, Is.GreaterThan(_koku.Simdi));
            Assert.That(Oyuncu.HaftalikHat.Basamak + Oyuncu.HaftalikHat.BasamakPuani, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Ileri_alinmis_saat_duzelince_gunluk_odul_kilitli_kalmaz()
        {
            yield return Ac(24);
            Assert.That(Oyuncu.GunlukOdul.Al(_koku.Simdi.AddDays(30), Oyuncu.EnYuksekBolum), Is.True);
            _koku.SunucuylaEsitle();
            Assert.That(Oyuncu.GunlukOdul.Alinabilir(_koku.Simdi.AddDays(1), Oyuncu.EnYuksekBolum), Is.True);
        }

        [UnityTest]
        public IEnumerator Geri_tusu_bolum_oncesinden_ve_sekmelerden_ana_ekrana_doner()
        {
            yield return Ac(3);
            _ana.Gizle();
            yield return null;
            _koku.Ekranlar.GeriTusu();
            Assert.That(_ana.Durum, Is.EqualTo(AnaEkranArayuzu.Gorunum.Ana));
            _ana.SekmeyeGec(AnaSekme.Magaza);
            yield return Bekle(() => Object.FindObjectsByType<AnaSayfa>(FindObjectsSortMode.None).Length == 1, "mağaza");
            _koku.Ekranlar.GeriTusu();
            Assert.That(_ana.Sekme, Is.EqualTo(AnaSekme.Ana));
        }

        [UnityTest]
        public IEnumerator Yukleme_hatasinda_giris_ekraninda_kalinir_ve_neden_yazar()
        {
            yield return Ac(3);
            _ana.Goster(AnaEkranArayuzu.Gorunum.Giris);
            Ayarla(_koku, "Hata", "deneme hatası");
            Tikla("Dokunma");
            Assert.That(_ana.Durum, Is.EqualTo(AnaEkranArayuzu.Gorunum.Giris));
            yield return null;
            Assert.That(Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(y => y.text == "deneme hatası"), Is.True);
        }

        [UnityTest]
        public IEnumerator Macera_tekrari_sirayi_degistirmez()
        {
            yield return Ac(8);
            _ana.SekmeyeGec(AnaSekme.Oyunlar);
            yield return null;
            Tikla("Tekrar0");
            Assert.That(_ana.Durum, Is.EqualTo(AnaEkranArayuzu.Gorunum.Kapali));
            Assert.That(_koku.Denetleyici.Tanim.Numara, Is.EqualTo(6));
            Assert.That(_koku.Denetleyici.BolumuBaslat(), Is.True);
            Assert.That(_koku.Denetleyici.Akis.Odulsuz, Is.True);
            _koku.Denetleyici.CikisiOnayla();
            _koku.Denetleyici.SonrakiBolumeGec();
            Assert.That(_koku.Denetleyici.Tanim.Numara, Is.EqualTo(8));
            Assert.That(_koku.Denetleyici.Odulsuz, Is.False);
        }
    }
}
