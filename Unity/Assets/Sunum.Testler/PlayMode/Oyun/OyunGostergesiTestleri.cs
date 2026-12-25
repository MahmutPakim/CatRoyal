using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CatRoyal.Cekirdek.Dinamik;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace CatRoyal.Sunum.Testler.Oyun
{
    /// <summary>
    /// S1-17, S1-18: yeni oyun göstergesi gerçek sahnede. Eski arayüz (OnGUI) devre dışı bırakılır, gösterge
    /// <see cref="OyunArayuzu.Baglan"/> ile bağlanır (birleştirmede orkestratörün yapacağı gibi).
    /// </summary>
    public class OyunGostergesiTestleri
    {
        private OyunSahnesiErisimi _oyun;
        private OyunKoku _koku;
        private OyunGostergesiEkrani _ekran;

        private BolumDenetleyici Denetleyici => _koku.Denetleyici;

        [TearDown]
        public void Temizle()
        {
            _oyun?.Dispose();
            _oyun = null;
            _koku = null;
            _ekran = null;
        }

        private IEnumerator BolumuAc()
        {
            _oyun = new OyunSahnesiErisimi();
            yield return _oyun.Ac();
            _koku = Object.FindAnyObjectByType<OyunKoku>();
            Assert.That(_koku, Is.Not.Null);


            _ekran = OyunArayuzu.Baglan(_koku);
            Assert.That(OyunArayuzu.Baglan(_koku), Is.SameAs(_ekran), "ikinci bağlama yeni gösterge kurmamalı");

            yield return Bekle(() => _oyun.BolumOncesiHazir || _oyun.Hata != null, 5f, "Bölüm öncesi gelmedi");
            Assert.That(_oyun.Hata, Is.Null);
            _oyun.BolumuBaslat();
            Assert.That(_oyun.BolumBasladi, Is.True, "Bölüm başlamadı");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Gosterge_bolumu_gosteriyor_ve_tahta_seritlerin_arasinda()
        {
            yield return BolumuAc();
            var oturum = _oyun.Oturum;

            Assert.That(_koku.Ekranlar.GecerliEkran, Is.SameAs(_ekran));
            Assert.That(Denetleyici.Cerceve, Is.SameAs(_ekran));
            Assert.That(_ekran.BolumMetni, Is.EqualTo(Metinler.Al("bolum.baslik", Denetleyici.Tanim.Numara)));
            Assert.That(_ekran.HamleMetni, Is.EqualTo(oturum.KalanHamle.ToString()));
            Assert.That(_ekran.ParaMetni, Is.EqualTo(Metinler.Al("oyun.para", _koku.Oyuncu.Cuzdan.Bakiye)));
            Assert.That(_ekran.CanMetni, Is.EqualTo(_koku.Oyuncu.Can.Mevcut(_koku.Simdi).ToString()));
            Assert.That(_ekran.DolumGorunur, Is.EqualTo(oturum.DolumGostergesiAcik));
            Assert.That(_ekran.Simgeler.Select(s => s.Tur), Is.EqualTo(oturum.Hedefler.Turler));
            foreach (var simge in _ekran.Simgeler)
            {
                Assert.That(simge.GosterilenSayi, Is.EqualTo(oturum.Hedefler.Kalan(simge.Tur)), simge.Tur);
            }

            // Tahtanın bütün hücreleri iki şeridin arasında ve ekranın içinde (hücre yarım birim payıyla).
            var kamera = Denetleyici.Kamera;
            float pikselBirim = Screen.height / (2f * kamera.orthographicSize);
            float yarim = 0.5f * pikselBirim;
            float ust = Screen.height - _ekran.UstSeritPiksel;
            float alt = _ekran.AltSeritPiksel;
            Assert.That(ust - alt, Is.GreaterThan(0f));
            var tahta = _oyun.Tahta;
            foreach (var konum in tahta.TumKonumlar())
            {
                Vector2 p = Denetleyici.EkranKonumu(konum);
                Assert.That(p.y + yarim, Is.LessThanOrEqualTo(ust + 1f), konum + " üst şeride taşıyor");
                Assert.That(p.y - yarim, Is.GreaterThanOrEqualTo(alt - 1f), konum + " alt şeride taşıyor");
                Assert.That(p.x - yarim, Is.GreaterThanOrEqualTo(-1f), konum + " soldan taşıyor");
                Assert.That(p.x + yarim, Is.LessThanOrEqualTo(Screen.width + 1f), konum + " sağdan taşıyor");
            }

            // Tahta, şeritlerin arasındaki boşluğun ortasında.
            var ilk = Denetleyici.EkranKonumu(new Konum(1, 1));
            var son = Denetleyici.EkranKonumu(new Konum(tahta.SatirSayisi, tahta.SutunSayisi));
            Assert.That((ilk.y + son.y) * 0.5f, Is.EqualTo((ust + alt) * 0.5f).Within(2f), "tahta boşluğa ortalanmadı");
        }

        [UnityTest]
        public IEnumerator Arayuz_ve_pencere_dokunmayi_tahtaya_gecirmez()
        {
            yield return BolumuAc();
            var tahta = _oyun.Tahta;
            var orta = Denetleyici.EkranKonumu(new Konum((tahta.SatirSayisi + 1) / 2, (tahta.SutunSayisi + 1) / 2));
            var seritUstu = new Vector2(Screen.width * 0.5f, Screen.height - (_ekran.UstSeritPiksel * 0.5f));

            Assert.That(Denetleyici.DokunmaTahtayaGecer(orta), Is.True, "tahtanın ortası dokunma almalı");
            Assert.That(_koku.Ekranlar.IsaretciArayuzUstunde(seritUstu), Is.True, "üst şerit arayüz ışınını tutmalı");
            Assert.That(Denetleyici.DokunmaTahtayaGecer(seritUstu), Is.False);

            var pencere = _koku.Ekranlar.PencereAc<YerTutucuPenceresi>();
            yield return null;
            Assert.That(Denetleyici.DokunmaTahtayaGecer(orta), Is.False, "pencere açıkken tahta dokunma almamalı");
            _koku.Ekranlar.PencereKapat(pencere);
            yield return null;
            Assert.That(Denetleyici.DokunmaTahtayaGecer(orta), Is.True);

            // Çıkış düğmesi denetleyiciden onay ister (pencereyi F-Akış açar).
            Assert.That(_ekran.CikisDugmesi.interactable, Is.True);
            _ekran.CikisDugmesi.onClick.Invoke();
            Assert.That(Denetleyici.CikisOnayiAcik, Is.True);
            Denetleyici.CikistanVazgec();
        }

        [UnityTest]
        public IEnumerator Gercek_hamlede_hamle_sayaci_hemen_hedef_sayaci_ucusla_degisir()
        {
            yield return BolumuAc();
            var oturum = _oyun.Oturum;
            var hamleler = OlasiHamleBulucu.Bul(_oyun.Tahta, yalnizIlki: true);
            Assume.That(hamleler.Count, Is.GreaterThan(0));

            // Olaylar animasyonla aynı anda, tek tek yayınlanır (TahtaGorunumu.OlayBasladi). Gösterge yayına bu
            // dinleyiciden önce abone olduğu için, olay geldiği anda göstergenin tepkisi okunabilir.
            string hamleMetni = null;
            int baslayanUcus = 0;
            var erkenInen = new List<string>();
            void Say(Olay olay)
            {
                if (olay is HamleSayaciDegisti)
                {
                    hamleMetni = _ekran.HamleMetni;
                }
                else if (olay is HedefIlerledi ilerleme)
                {
                    baslayanUcus++;

                    // Bu ilerlemenin uçuşu daha inmedi: gösterilen sayı yeni kalandan büyük olmalı.
                    var simge = _ekran.Simgeler.FirstOrDefault(s => s.Tur.Equals(ilerleme.Tur));
                    if (simge != null && simge.GosterilenSayi <= ilerleme.Kalan)
                    {
                        erkenInen.Add($"{ilerleme.Tur}: gösterilen {simge.GosterilenSayi}, kalan {ilerleme.Kalan}");
                    }
                }
            }

            Denetleyici.OlayOynatildi += Say;
            try
            {
                _oyun.HamleOyna(hamleler[0].Cikilan, hamleler[0].Gidilen);
                yield return Bekle(() => !_oyun.Gorunum.Mesgul && _ekran.Ucuslar.UcanSayisi == 0, 30f, "Oynatma ya da uçuşlar bitmedi");
            }
            finally
            {
                Denetleyici.OlayOynatildi -= Say;
            }

            Assert.That(hamleMetni, Is.EqualTo(oturum.KalanHamle.ToString()), "hamle sayacı olayla aynı anda değişmedi");
            Assert.That(erkenInen, Is.Empty, "uçuş inmeden sayaç değişti");
            Debug.Log($"S1-18 gerçek hamle: {baslayanUcus} hedef ilerlemesi");
            yield return null;
            foreach (var simge in _ekran.Simgeler)
            {
                Assert.That(simge.GosterilenSayi, Is.EqualTo(oturum.Hedefler.Kalan(simge.Tur)), simge.Tur + ": uçuşlar indikten sonra sayaç");
            }
        }

        [UnityTest]
        public IEnumerator Ucus_bitmeden_sayac_degismiyor()
        {
            yield return BolumuAc();
            Assume.That(_ekran.Simgeler.Count, Is.GreaterThan(0), "Bölümde hedef yok");
            _ekran.EsitlemeAcik = false;

            var simge = _ekran.Simgeler[0];
            int onceki = simge.GosterilenSayi;
            Assume.That(onceki, Is.GreaterThan(0));
            var tahta = _oyun.Tahta;
            _ekran.Durum.KaynakBildir(simge.Tur, new Konum(tahta.SatirSayisi, 1));
            _ekran.OlayiIsle(new HedefIlerledi(simge.Tur, onceki - 1));
            Assert.That(_ekran.Ucuslar.UcanSayisi, Is.EqualTo(1));

            float sure = _ekran.Ucuslar.UcusSuresi;
            Assert.That(sure, Is.EqualTo((float)OyunVerisi.Yukle().Parametreler.Sayi("sunum_hedef_ucus_suresi")).Within(1e-5f),
                "uçuş süresi parametre tablosundan");
            float baslangic = Time.time;
            while (_ekran.Ucuslar.UcanSayisi > 0)
            {
                Assert.That(simge.GosterilenSayi, Is.EqualTo(onceki), "uçuş inmeden sayaç değişti");
                Assert.That(simge.SayiMetni, Is.EqualTo(onceki.ToString()));
                Assert.That(Time.time - baslangic, Is.LessThan(sure + 1f), "uçuş inmedi");
                yield return null;
            }

            Assert.That(Time.time - baslangic, Is.GreaterThanOrEqualTo(sure - 0.05f), "uçuş süresinden önce indi");
            Assert.That(simge.GosterilenSayi, Is.EqualTo(onceki - 1), "uçuş inince sayaç düşmedi");
        }

        [UnityTest]
        public IEnumerator Cok_sayida_eszamanli_ucus_havuzdan_ve_bellek_ayirmadan()
        {
            yield return BolumuAc();
            Assume.That(_ekran.Simgeler.Count, Is.GreaterThan(0), "Bölümde hedef yok");
            _ekran.EsitlemeAcik = false;

            const int Sayi = 200;
            var tahta = _oyun.Tahta;
            var simge = _ekran.Simgeler[0];
            int onceki = simge.GosterilenSayi;
            var konumlar = tahta.TumKonumlar().ToList();

            void Dalga(int kalanBasi)
            {
                for (int i = 0; i < Sayi; i++)
                {
                    _ekran.Durum.KaynakBildir(simge.Tur, konumlar[i % konumlar.Count]);
                    _ekran.OlayiIsle(new HedefIlerledi(simge.Tur, Mathf.Max(0, kalanBasi - 1 - i)));
                }
            }

            // 1. dalga: havuz eşzamanlı uçuş sayısına dek büyür.
            Dalga(onceki);
            Assert.That(_ekran.Ucuslar.UcanSayisi, Is.EqualTo(Sayi));
            int yaratilan = _ekran.Ucuslar.YaratilanSayisi;
            Assert.That(yaratilan, Is.EqualTo(Sayi), "havuz gereğinden çok öğe yarattı");
            Assert.That(simge.GosterilenSayi, Is.EqualTo(onceki), "uçuş inmeden sayaç değişti");

            // Bir karede 200 uçuşu ilerletmek bellek ayırmaz ve kısa sürer.
            _ekran.Ucuslar.Ilerlet(0f);
            Assert.That(() => _ekran.Ucuslar.Ilerlet(0.001f), UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not));
            var sure = Stopwatch.StartNew();
            _ekran.Ucuslar.Ilerlet(0.001f);
            sure.Stop();
            Debug.Log($"S1-18: {Sayi} uçuşun bir kare ilerletilmesi {sure.Elapsed.TotalMilliseconds:0.000} ms");
            Assert.That(sure.Elapsed.TotalMilliseconds, Is.LessThan(8.0));

            float enUzunKare = 0f;
            yield return Bekle(() =>
            {
                enUzunKare = Mathf.Max(enUzunKare, Time.unscaledDeltaTime);
                return _ekran.Ucuslar.UcanSayisi == 0;
            }, 5f, "uçuşlar inmedi");
            Debug.Log($"S1-18: {Sayi} eşzamanlı uçuş sırasında en uzun kare {enUzunKare * 1000f:0.0} ms");
            Assert.That(simge.GosterilenSayi, Is.EqualTo(Mathf.Max(0, onceki - Sayi)));
            Assert.That(_ekran.Durum.BekleyenUcus, Is.EqualTo(0));

            // 2. dalga: yeni öğe yaratılmaz, havuzdakiler kullanılır.
            Dalga(simge.GosterilenSayi);
            Assert.That(_ekran.Ucuslar.UcanSayisi, Is.EqualTo(Sayi));
            Assert.That(_ekran.Ucuslar.YaratilanSayisi, Is.EqualTo(yaratilan), "ikinci dalgada yeni öğe yaratıldı");
            var ucanKatman = _koku.Ekranlar.Katman(UiKatmani.Ucan);
            Assert.That(ucanKatman.childCount, Is.EqualTo(yaratilan), "uçan katmanda havuz dışı nesne var");
            yield return Bekle(() => _ekran.Ucuslar.UcanSayisi == 0, 5f, "ikinci dalga inmedi");
        }

        private static IEnumerator Bekle(System.Func<bool> kosul, float saniye, string mesaj)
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
    }
}
