using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Gelistirici;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Akis
{
    /// <summary>
    /// F-Akış ekranlarının PlayMode denemesi (S1-20, 21, 22, 24): gerçek sahne açılır, eski arayüz devre dışı
    /// bırakılır, <see cref="AkisArayuzu.Baglan"/> çağrılır ve ekran ile pencereler denetleyicinin durumu sürülerek
    /// denenir. Oturumun özel durum alanlarına yalnız bu sınıf yansımayla erişir (bölümü gerçekten bitirmeden
    /// hamle bitti, kazanma ve olası hamle kalmadı durumlarına gelmek için).
    /// </summary>
    public class AkisEkranlariTesti
    {
        private const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private OyunSahnesiErisimi _oyun;
        private OyunKoku _koku;
        private AkisArayuzu _arayuz;

        private BolumDenetleyici Denetleyici => _koku.Denetleyici;

        private EkranYoneticisi Yonetici => _koku.Ekranlar;

        [TearDown]
        public void Temizle()
        {
            _oyun?.Dispose();
            _oyun = null;
        }

        private IEnumerator Kur()
        {
            _oyun = new OyunSahnesiErisimi();
            yield return _oyun.Ac();
            yield return Bekle(() => _oyun.BolumOncesiHazir || _oyun.Hata != null, 10f, "Bölüm öncesi gelmedi");
            Assert.That(_oyun.Hata, Is.Null);

            _koku = UnityEngine.Object.FindAnyObjectByType<OyunKoku>();
            _arayuz = AkisArayuzu.Baglan(_koku);
            yield return null;
            yield return null;
        }

        private IEnumerator BolumuBaslat()
        {
            _koku.Oyuncu.Cuzdan.Ekle(100000);
            _arayuz.BolumOncesi.OynaDugmesi.onClick.Invoke();
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.Oyun), "Bölüm başlamadı");
            yield return null;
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

        private static void OturumAlani(BolumOturumu oturum, string ozellik, object deger) =>
            typeof(BolumOturumu).GetField("<" + ozellik + ">k__BackingField", Ozel).SetValue(oturum, deger);

        // ------------------------------------------------------------------ S1-20

        [UnityTest]
        public IEnumerator Bolum_oncesi_ekrani_acilir_ve_carpan_duzeyi_secilir()
        {
            yield return Kur();

            // Ekran aşama olayı kaçırılsa da ilk veriyle açılır.
            Assert.That(Yonetici.GecerliEkran, Is.SameAs(_arayuz.BolumOncesi));
            var ekran = _arayuz.BolumOncesi;
            Assert.That(ekran.BaslikMetni, Is.EqualTo(Metinler.Al("bolum.baslik", Denetleyici.Tanim.Numara)));
            Assert.That(ekran.ZorlukMetni, Is.EqualTo(MetinAdlari.Zorluk(Denetleyici.Tanim.Etiket)));
            Assert.That(ekran.HataMetni, Is.Null);

            // Başlangıçta kapı kapalı: çarpan seçimi yok.
            Assert.That(ekran.CarpanSecimiGorunuyor, Is.False);

            _koku.GelistiriciKapilariAc();
            _koku.Oyuncu.Carpan.BiletKullan(_koku.Simdi);
            int aktif = _koku.Oyuncu.Carpan.AktifCarpan(_koku.Simdi);
            Assert.That(aktif, Is.GreaterThan(1), "Çarpan bileti çarpan vermedi");
            yield return null;
            yield return null;

            Assert.That(ekran.CarpanSecimiGorunuyor, Is.True);
            Assert.That(ekran.CarpanDugmeleri.Count, Is.EqualTo(aktif));
            Assert.That(ekran.SeciliCarpanDuzeyi, Is.EqualTo(aktif), "Seçilmemişken tam çarpan seçili görünmeli");

            ekran.CarpanDugmeleri[0].onClick.Invoke();
            yield return null;
            Assert.That(_koku.Oyuncu.Carpan.SecilenDuzey, Is.EqualTo(1));
            Assert.That(ekran.SeciliCarpanDuzeyi, Is.EqualTo(1));

            // Seçim çekirdekte: bölüme girerken işaret seçilen düzeyle konur.
            ekran.OynaDugmesi.onClick.Invoke();
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.Oyun));
            Assert.That(Denetleyici.Akis.CarpanIsareti, Is.EqualTo(1));
            yield return null;
            Assert.That(Yonetici.GecerliEkran, Is.InstanceOf<CatRoyal.Sunum.Oyun.OyunGostergesiEkrani>(),
                "Oyun aşamasında bölüm öncesi ekranı kalmamalı, oyun göstergesi açılmalı");
        }

        [UnityTest]
        public IEnumerator Takviyeler_kilitli_eldeki_ve_satin_alinan()
        {
            yield return Kur();
            var ekran = _arayuz.BolumOncesi;
            var oyuncu = _koku.Oyuncu;

            Assert.That(oyuncu.Kapilar.TakviyeAcik(TakviyeTuru.Cizgi, oyuncu.EnYuksekBolum), Is.False, "Başlangıçta kapı açık olmamalıydı");
            Assert.That(ekran.TakviyeDugmesi(TakviyeTuru.Cizgi).interactable, Is.False, "Kilitli takviye tıklanamaz olmalı");

            _koku.GelistiriciKapilariAc();
            oyuncu.Cuzdan.Ekle(100000);
            yield return null;
            yield return null;
            var dugme = ekran.TakviyeDugmesi(TakviyeTuru.Cizgi);
            Assert.That(dugme.interactable, Is.True);
            Assert.That(oyuncu.Envanter.Adet(TakviyeTuru.Cizgi), Is.EqualTo(0));

            // Satın alınan: envanterde yokken tıklamak satın alır.
            dugme.onClick.Invoke();
            Assert.That(oyuncu.Envanter.Adet(TakviyeTuru.Cizgi), Is.EqualTo(1));
            Assert.That(Denetleyici.TakviyeSecili(TakviyeTuru.Cizgi), Is.False);

            // Eldeki: tıklamak seçer, yeniden tıklamak kaldırır.
            dugme.onClick.Invoke();
            Assert.That(Denetleyici.TakviyeSecili(TakviyeTuru.Cizgi), Is.True);
            dugme.onClick.Invoke();
            Assert.That(Denetleyici.TakviyeSecili(TakviyeTuru.Cizgi), Is.False);
        }

        [UnityTest]
        public IEnumerator Can_yoksa_oyna_kapali_ve_can_doldurulur()
        {
            yield return Kur();
            var ekran = _arayuz.BolumOncesi;
            var oyuncu = _koku.Oyuncu;
            Assert.That(ekran.OynaDugmesi.interactable, Is.True);
            Assert.That(ekran.DoldurDugmesi.gameObject.activeSelf, Is.False);

            oyuncu.Can.CanAyarla(0, _koku.Simdi);
            yield return null;
            yield return null;
            Assert.That(ekran.OynaDugmesi.interactable, Is.False);
            Assert.That(ekran.DoldurDugmesi.gameObject.activeSelf, Is.True);

            oyuncu.Cuzdan.Ekle(100000);
            ekran.DoldurDugmesi.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(ekran.OynaDugmesi.interactable, Is.True);
            Assert.That(ekran.DoldurDugmesi.gameObject.activeSelf, Is.False);
        }

        // ------------------------------------------------------------------ S1-21 (duman testi 5, 6, 7)

        [UnityTest]
        public IEnumerator Cikis_onayi_penceresi_denetleyici_durumunu_izler()
        {
            yield return Kur();
            yield return BolumuBaslat();
            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.Yok));

            Denetleyici.CikisIste();
            yield return null;
            yield return null;
            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.CikisOnayi));
            Assert.That(Yonetici.PencereAcik, Is.True);

            // Geri tuşu "devam et"tir; pencere kapanır, bölüm sürer.
            Yonetici.GeriTusu();
            yield return null;
            yield return null;
            Assert.That(Denetleyici.CikisOnayiAcik, Is.False);
            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.Yok));
            Assert.That(Yonetici.PencereAcik, Is.False);
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.Oyun));

            // Çık: bölüm kayıp sayılır, sonuç ekranı kayıp görünümüyle açılır, pencere kapanır.
            int can = _koku.Oyuncu.Can.Mevcut(_koku.Simdi);
            Denetleyici.CikisIste();
            yield return null;
            yield return null;
            ((CikisOnayiPenceresi)_arayuz.Pencere).CikDugmesi.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.Sonuc));
            Assert.That(Yonetici.GecerliEkran, Is.SameAs(_arayuz.Sonuc));
            Assert.That(_arayuz.Sonuc.Gorunum, Is.EqualTo(SonucGorunumu.Kaybedildi));
            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.Yok));
            Assert.That(Yonetici.PencereAcik, Is.False);
            Assert.That(_koku.Oyuncu.Can.Mevcut(_koku.Simdi), Is.LessThan(can), "Çıkış can düşürmeliydi");
            Assert.That(_arayuz.Sonuc.BaslikMetni, Is.EqualTo(Metinler.Al("sonuc.kaybedildi")));
            var hedefler = Denetleyici.Oturum.Hedefler;
            Assert.That(_arayuz.Sonuc.KalanHedefler.Select(h => h.Tur), Is.EqualTo(hedefler.Turler));
            Assert.That(_arayuz.Sonuc.KalanHedefler.All(h => h.GosterilenSayi == hedefler.Kalan(h.Tur)), Is.True);

            // Yeniden dene: bölüm öncesine dönülür.
            _arayuz.Sonuc.BirinciDugme.onClick.Invoke();
            yield return null;
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.BolumOncesi));
            Assert.That(Yonetici.GecerliEkran, Is.SameAs(_arayuz.BolumOncesi));
        }

        [UnityTest]
        public IEnumerator Ek_hamle_teklifi_satin_alma_ve_ikinci_uyari()
        {
            yield return Kur();
            yield return BolumuBaslat();
            var oturum = Denetleyici.Oturum;

            // Satın alma: hamle bitti, teklif açılır; satın alınca bölüm sürer, pencere kapanır.
            OturumAlani(oturum, "Durum", BolumDurumu.EkHamleTeklifi);
            yield return Bekle(() => _arayuz.AcikPencere == AkisPenceresi.EkHamleTeklifi, 5f, "Teklif penceresi açılmadı");
            var pencere = (EkHamleTeklifiPenceresi)_arayuz.Pencere;
            Assert.That(pencere.IkinciUyariKipinde, Is.False);
            Assert.That(pencere.BaslikMetni, Is.EqualTo(Metinler.Al("pencere.ek_hamle.baslik")));
            int hamle = oturum.KalanHamle;
            pencere.IlkDugme.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(oturum.Durum, Is.EqualTo(BolumDurumu.Oynaniyor));
            Assert.That(oturum.KalanHamle, Is.GreaterThan(hamle));
            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.Yok));
            yield return Bekle(() => !Denetleyici.Mesgul, 10f, "Satın alma sonrası animasyon bitmedi");

            // Vazgeçme: ikinci uyarı gelir, geri dönülür, yine vazgeçilince bölüm kaybedilir.
            OturumAlani(oturum, "Durum", BolumDurumu.EkHamleTeklifi);
            yield return Bekle(() => _arayuz.AcikPencere == AkisPenceresi.EkHamleTeklifi, 5f, "Teklif penceresi yeniden açılmadı");
            pencere = (EkHamleTeklifiPenceresi)_arayuz.Pencere;
            pencere.IkinciDugme.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Denetleyici.IkinciUyariAcik, Is.True, "Erken bölümde ikinci uyarı gelmeliydi");
            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.EkHamleTeklifi));
            Assert.That(pencere.IkinciUyariKipinde, Is.True);
            Assert.That(pencere.BaslikMetni, Is.EqualTo(Metinler.Al("pencere.emin.baslik")));

            pencere.IlkDugme.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Denetleyici.IkinciUyariAcik, Is.False);
            Assert.That(pencere.BaslikMetni, Is.EqualTo(Metinler.Al("pencere.ek_hamle.baslik")));

            pencere.IkinciDugme.onClick.Invoke();
            yield return null;
            pencere.IkinciDugme.onClick.Invoke();
            yield return Bekle(() => Denetleyici.Asama == BolumAsamasi.Sonuc, 10f, "Teklif reddedilince sonuç gelmedi");
            yield return null;
            Assert.That(_arayuz.Sonuc.Gorunum, Is.EqualTo(SonucGorunumu.Kaybedildi));
            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.Yok));
            Assert.That(Yonetici.PencereAcik, Is.False);
        }

        [UnityTest]
        public IEnumerator Olasi_hamle_kalmadi_penceresi_ve_bastan_baslatma()
        {
            yield return Kur();
            yield return BolumuBaslat();
            int can = _koku.Oyuncu.Can.Mevcut(_koku.Simdi);

            OturumAlani(Denetleyici.Oturum, "Durum", BolumDurumu.BastanBaslatilmali);
            yield return Bekle(() => Denetleyici.Asama == BolumAsamasi.Sonuc, 10f, "Sonuç aşaması gelmedi");
            yield return null;
            yield return null;

            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.OlasiHamleKalmadi));
            Assert.That(_arayuz.Sonuc.Gorunum, Is.EqualTo(SonucGorunumu.BastanBaslatilacak));
            Assert.That(_arayuz.Sonuc.BaslikMetni, Is.EqualTo(Metinler.Al("sonuc.hamle_yok")));
            Assert.That(_arayuz.Sonuc.BirinciDugme.gameObject.activeInHierarchy, Is.False, "Pencerenin arkasında aynı düğme ikinci kez görünüyor");
            Assert.That(_koku.Oyuncu.Can.Mevcut(_koku.Simdi), Is.EqualTo(can), "Baştan başlatma can düşürmemeli");

            ((OlasiHamleKalmadiPenceresi)_arayuz.Pencere).BastanDugmesi.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.BolumOncesi));
            Assert.That(_arayuz.AcikPencere, Is.EqualTo(AkisPenceresi.Yok));
            Assert.That(Yonetici.GecerliEkran, Is.SameAs(_arayuz.BolumOncesi));
        }

        // ------------------------------------------------------------------ S1-22

        [UnityTest]
        public IEnumerator Sonuc_kazanma_gosterisi_dokunarak_atlanir_ve_uc_gorunum_ayrisir()
        {
            yield return Kur();
            yield return BolumuBaslat();
            var oturum = Denetleyici.Oturum;

            // Tahtadaki patlama gösterisi atlanmış gibi: doğrudan kazanılmış, 25 hamle kalmış bölüm.
            OturumAlani(oturum, "KalanHamle", 25);
            OturumAlani(oturum, "Durum", BolumDurumu.Kazanildi);
            OturumAlani(oturum, "ArtanHamlelerBildirildi", true);
            yield return Bekle(() => Denetleyici.Asama == BolumAsamasi.Sonuc, 10f, "Sonuç aşaması gelmedi");
            yield return null;

            var sonuc = _arayuz.Sonuc;
            Assert.That(Yonetici.GecerliEkran, Is.SameAs(sonuc));
            Assert.That(sonuc.Gorunum, Is.EqualTo(SonucGorunumu.Kazanildi));
            Assert.That(sonuc.BaslikMetni, Is.EqualTo(Metinler.Al("sonuc.kazanildi")));
            Assert.That(sonuc.GosteriSuruyor, Is.True);
            Assert.That(sonuc.GosterilenKalanHamle, Is.GreaterThan(0));
            Assert.That(sonuc.BirinciDugme.gameObject.activeSelf, Is.False, "Gösteri sürerken ileri düğmesi görünmemeli");

            // Dokunarak atla: sayaç hemen sona gelir, ödül satırları ve düğmeler görünür.
            sonuc.DokunmaYuzeyi.onClick.Invoke();
            yield return null;
            Assert.That(sonuc.GosteriSuruyor, Is.False);
            Assert.That(sonuc.GosterilenKalanHamle, Is.EqualTo(0));
            Assert.That(sonuc.ParaMetni, Is.EqualTo(Metinler.Al("sonuc.para", Denetleyici.Sonuc.Para)));
            Assert.That(sonuc.BirinciDugme.gameObject.activeSelf, Is.True);
            Assert.That(sonuc.IkinciDugme.gameObject.activeSelf, Is.True);

            // Sonraki bölüm: bölüm öncesine geçilir.
            sonuc.BirinciDugme.onClick.Invoke();
            yield return null;
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.BolumOncesi));
            Assert.That(Yonetici.GecerliEkran, Is.SameAs(_arayuz.BolumOncesi));
        }

        [UnityTest]
        public IEnumerator Yeniden_oyna_kazanilan_bolumu_acar_vazgecince_siradaki_bolum_gelir()
        {
            yield return Kur();
            yield return BolumuBaslat();
            int oynanan = Denetleyici.Tanim.Numara;
            int siradaki = _koku.Oyuncu.SiradakiBolum;
            OturumAlani(Denetleyici.Oturum, "KalanHamle", 0);
            OturumAlani(Denetleyici.Oturum, "Durum", BolumDurumu.Kazanildi);
            OturumAlani(Denetleyici.Oturum, "ArtanHamlelerBildirildi", true);
            yield return Bekle(() => Denetleyici.Asama == BolumAsamasi.Sonuc, 10f, "Sonuç aşaması gelmedi");
            yield return null;

            _arayuz.Sonuc.IkinciDugme.onClick.Invoke();
            yield return null;
            Assert.That(Denetleyici.Asama, Is.EqualTo(BolumAsamasi.BolumOncesi));
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(oynanan), "Sıradaki değil, kazanılan bölüm yeniden açılır.");

            Denetleyici.YenidenOynamayiBirak();
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(System.Math.Max(siradaki, oynanan + 1)));
        }

        // ------------------------------------------------------------------ S1-24

        [UnityTest]
        public IEnumerator Gelistirici_paneli_bolum_atlar_kapilari_acar_kaydi_siler()
        {
            yield return Kur();
            var ekran = _arayuz.BolumOncesi;
            var dugme = ekran.transform.Find("Icerik/Alt/Gelistirici");
            Assert.That(dugme, Is.Not.Null, "Editörde geliştirici düğmesi olmalı");
            dugme.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;

            var panel = Yonetici.UstPencere as GelistiriciPaneli;
            Assert.That(panel, Is.Not.Null, "Geliştirici paneli açılmadı");

            int ilk = Denetleyici.Tanim.Numara;
            panel.SonrakiDugmesi.onClick.Invoke();
            yield return null;
            Assert.That(Denetleyici.Tanim.Numara, Is.Not.EqualTo(ilk), "Sonraki bölüm");
            Assert.That(Yonetici.UstPencere, Is.SameAs(panel), "Panel art arda atlamak için açık kalmalı");
            Assert.That(ekran.BaslikMetni, Is.EqualTo(Metinler.Al("bolum.baslik", Denetleyici.Tanim.Numara)));
            panel.OncekiDugmesi.onClick.Invoke();
            yield return null;
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(ilk), "Önceki bölüm");

            panel.KapilariAcDugmesi.onClick.Invoke();
            Assert.That(_koku.Oyuncu.EnYuksekBolum, Is.EqualTo(500));
            var eskiOyuncu = _koku.Oyuncu;
            panel.KaydiSilDugmesi.onClick.Invoke();
            Assert.That(_koku.Oyuncu, Is.Not.SameAs(eskiOyuncu));
            Assert.That(_koku.Oyuncu.EnYuksekBolum, Is.LessThan(500));

            panel.KapatDugmesi.onClick.Invoke();
            yield return null;
            Assert.That(Yonetici.PencereAcik, Is.False);
        }
    }
}
