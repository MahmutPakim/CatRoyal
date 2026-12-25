using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Testler.Ortak;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;
using NUnit.Framework;

namespace CatRoyal.Cekirdek.Testler.Kurallar
{
    /// <summary>Yol haritası Aşama 7: fırlat-birleştir mini oyunu (GDD 10.8) ve kurtarma bölümüne bağlanması (10.2.7).</summary>
    [TestFixture]
    [Category("Kural")]
    public class Asama7Testleri
    {
        private static readonly DateTime Simdi = new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc);

        private static ParametreTablosu P => ProjeDosyalari.Parametreler;

        private static double Sn(string ad) => P.Sayi(ad);

        /// <summary>
        /// Test verisi: 6×9 masa, 5 seviye, 1. ve 2. seviye atılır. Yalnızca kuralları sınamak içindir; oyun içeriği
        /// değildir.
        /// </summary>
        private static string Json(
            int kimlik = 1,
            string siparisler = @"{ ""seviye"": 3, ""adet"": 1 }",
            string nesneler = "",
            string agirliklar = "1, 0",
            string yaricaplar = "0.3, 0.4, 0.5, 0.6, 0.7",
            double kaybetmeCizgisi = 7) =>
            $"{{ \"kimlik\": {kimlik}, \"masa\": {{ \"genislik\": 6, \"yukseklik\": 9, \"kaybetmeCizgisi\": "
            + kaybetmeCizgisi.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + $" }}, \"yaricaplar\": [{yaricaplar}], \"atisAgirliklari\": [{agirliklar}], "
            + $"\"siparisler\": [{siparisler}], \"nesneler\": [{nesneler}] }}";

        private static string Nesne(int seviye, double x, double y, bool gizli = false) =>
            FormattableString.Invariant($"{{ \"seviye\": {seviye}, \"x\": {x}, \"y\": {y}, \"gizli\": {(gizli ? "true" : "false")} }}");

        private static FirlatBirlestirOyunu Oyun(string json, ParametreTablosu? p = null) =>
            new FirlatBirlestirOyunu(FirlatBirlestirVerisi.Oku(json), p ?? P, 11);

        /// <summary>Atış aralığını bekleyip atar.</summary>
        private static MasaNesnesi At(FirlatBirlestirOyunu oyun, double? x = null)
        {
            oyun.Ilerle(Sn(MiniOyunParametreAdlari.AtisAraligiSn));
            if (x.HasValue)
            {
                oyun.NisanAl(x.Value);
            }

            var atilan = oyun.At();
            Assert.That(atilan, Is.Not.Null);
            return atilan!;
        }

        private static List<string> Kurallar(IEnumerable<BolumSorunu> sorunlar, SorunDuzeyi duzey = SorunDuzeyi.Hata) =>
            sorunlar.Where(s => s.Duzey == duzey).Select(s => s.Kural).Distinct().ToList();

        // ------------------------------------------------------------------ Atış ve nişan (10.8.1, 10.8.4)

        [Test]
        [Property("GDD", "10.8.1, 10.8.4")]
        public void Atis_siradaki_nesneyi_nisan_alinan_yere_birakir_sayaci_artirir_ve_sirayi_ilerletir()
        {
            var oyun = Oyun(Json(agirliklar: "1, 1"));
            int siradaki = oyun.SiradakiSeviye;
            int sonraki = oyun.SonrakiSeviye;
            Assert.That(new[] { siradaki, sonraki }, Is.All.InRange(1, 2), "Yalnızca ağırlığı olan seviyeler atılır.");

            oyun.NisanAl(2.5);
            var atilan = oyun.At();

            Assert.That(atilan, Is.Not.Null);
            Assert.That(atilan!.Seviye, Is.EqualTo(siradaki));
            Assert.That(atilan.X, Is.EqualTo(2.5));
            Assert.That(atilan.Gizli, Is.False);
            Assert.That(oyun.AtisSayisi, Is.EqualTo(1));
            Assert.That(oyun.SiradakiSeviye, Is.EqualTo(sonraki), "Önceden gösterilen nesne sıraya girer.");
            Assert.That(oyun.Nesneler.Select(n => n.Kimlik), Does.Contain(atilan.Kimlik));
        }

        [Test]
        [Property("GDD", "10.8.1")]
        public void Nisan_nesne_masaya_sigacak_bicimde_sinirlanir()
        {
            var oyun = Oyun(Json());
            double r = oyun.Veri.Yaricap(oyun.SiradakiSeviye);

            oyun.NisanAl(-3);
            Assert.That(oyun.Nisan, Is.EqualTo(r));

            oyun.NisanAl(100);
            Assert.That(oyun.Nisan, Is.EqualTo(6 - r));
        }

        [Test]
        [Property("GDD", "10.8.1")]
        public void Iki_atis_arasinda_atis_araligi_kadar_beklenir()
        {
            var oyun = Oyun(Json());
            Assert.That(oyun.At(), Is.Not.Null);
            Assert.That(oyun.AtisHazir, Is.False);
            Assert.That(oyun.At(), Is.Null);

            oyun.Ilerle(Sn(MiniOyunParametreAdlari.AtisAraligiSn));
            Assert.That(oyun.At(), Is.Not.Null);
            Assert.That(oyun.AtisSayisi, Is.EqualTo(2));
        }

        [Test]
        [Property("GDD", "10.8.1")]
        public void Ayni_tohum_ayni_atis_sirasini_verir()
        {
            List<int> Sira()
            {
                var oyun = Oyun(Json(agirliklar: "3, 2, 1"));
                return Enumerable.Range(0, 30).Select(_ => At(oyun).Seviye).ToList();
            }

            var ilk = Sira();
            Assert.That(Sira(), Is.EqualTo(ilk));
            Assert.That(ilk.Distinct().Count(), Is.GreaterThan(1));
        }

        [Test]
        [Property("GDD", "10.8.4")]
        public void Bekleme_suresi_dolunca_otomatik_atis_son_nisana_yapilir()
        {
            var oyun = Oyun(Json());
            double sure = Sn(MiniOyunParametreAdlari.OtomatikAtisSn);
            oyun.NisanAl(4);

            Assert.That(oyun.Ilerle(sure - 0.5), Is.Null);
            Assert.That(oyun.OtomatikAtisaKalan, Is.EqualTo(0.5).Within(1e-9));

            // Nişanı oynatmak bekleme süresini sıfırlamaz.
            oyun.NisanAl(1.5);
            var atilan = oyun.Ilerle(0.5);

            Assert.That(atilan, Is.Not.Null);
            Assert.That(atilan!.X, Is.EqualTo(1.5));
            Assert.That(oyun.AtisSayisi, Is.EqualTo(1), "Otomatik atış da sayılır.");
            Assert.That(oyun.BeklemeSuresi, Is.EqualTo(0));
            Assert.That(oyun.Ilerle(sure - 0.1), Is.Null, "Sayaç atışla yeniden başlar.");
        }

        [Test]
        [Property("GDD", "10.8.4")]
        public void Nisan_ipucu_bir_sure_atilmayinca_birlesebilecek_nesneyi_gosterir()
        {
            var oyun = Oyun(Json(nesneler: Nesne(1, 1, 0.3, gizli: true) + ", " + Nesne(2, 3, 0.4) + ", " + Nesne(1, 5, 0.3)));
            Assert.That(oyun.SiradakiSeviye, Is.EqualTo(1));
            Assert.That(oyun.IpucuGosterilir, Is.False);

            oyun.Ilerle(Sn(MiniOyunParametreAdlari.NisanIpucuSn));

            Assert.That(oyun.IpucuGosterilir, Is.True);
            Assert.That(oyun.IpucuNesnesi!.X, Is.EqualTo(5), "Gizli nesne ve başka seviyedeki nesne ipucu olmaz.");

            oyun.At();
            Assert.That(oyun.IpucuGosterilir, Is.False, "Atış ipucunu kapatır.");
        }

        // ------------------------------------------------------------------ Birleşme ve siparişler (10.8.1, 10.8.3)

        [Test]
        [Property("GDD", "10.8.1")]
        public void Ayni_seviyedeki_iki_nesne_birlesip_bir_ust_seviyeye_cikar()
        {
            var oyun = Oyun(Json(siparisler: @"{ ""seviye"": 5, ""adet"": 1 }"));
            var a = At(oyun, 2);
            var b = At(oyun, 4);

            var sonuc = oyun.Birlestir(a.Kimlik, b.Kimlik);

            Assert.That(sonuc, Is.Not.Null);
            Assert.That(sonuc!.Yeni.Seviye, Is.EqualTo(2));
            Assert.That(sonuc.Yeni.X, Is.EqualTo(3), "Yeni nesne ikisinin ortasında doğar.");
            Assert.That(oyun.Nesne(a.Kimlik), Is.Null);
            Assert.That(oyun.Nesne(b.Kimlik), Is.Null);
            Assert.That(oyun.Nesneler.Single().Kimlik, Is.EqualTo(sonuc.Yeni.Kimlik));
            Assert.That(oyun.Birlestir(a.Kimlik, b.Kimlik), Is.Null, "Birleşen nesneler yeniden birleşmez.");
        }

        [Test]
        [Property("GDD", "10.8.1")]
        public void Farkli_seviyeler_ayni_nesne_ve_en_yuksek_seviye_birlesmez()
        {
            var oyun = Oyun(Json(
                siparisler: @"{ ""seviye"": 4, ""adet"": 1 }",
                nesneler: Nesne(1, 0.5, 0.3) + ", " + Nesne(2, 1.5, 0.4) + ", " + Nesne(5, 3, 0.7) + ", " + Nesne(5, 4.6, 0.7)));
            var kimlikler = oyun.Nesneler.OrderBy(n => n.Kimlik).Select(n => n.Kimlik).ToList();

            Assert.That(oyun.Birlestir(kimlikler[0], kimlikler[1]), Is.Null, "Farklı seviye.");
            Assert.That(oyun.Birlestir(kimlikler[0], kimlikler[0]), Is.Null, "Aynı nesne.");
            Assert.That(oyun.Birlestir(kimlikler[2], kimlikler[3]), Is.Null, "En yüksek seviye.");
            Assert.That(oyun.Birlestir(kimlikler[0], 999), Is.Null, "Masada olmayan nesne.");
            Assert.That(oyun.Nesneler.Count, Is.EqualTo(4));
        }

        [Test]
        [Property("GDD", "10.8.3, 10.8.5")]
        public void Siparis_o_seviye_birlesmeyle_uretilince_ilerler_ve_liste_bitince_oyun_kazanilir()
        {
            var oyun = Oyun(Json(
                siparisler: @"{ ""seviye"": 2, ""adet"": 2 }, { ""seviye"": 3, ""adet"": 1 }",
                nesneler: Nesne(2, 1, 0.4)));
            Assert.That(oyun.Siparisler.Select(s => s.Uretilen), Is.All.EqualTo(0), "Masada hazır duran nesne üretim sayılmaz.");

            var ilk = oyun.Birlestir(At(oyun).Kimlik, At(oyun).Kimlik)!;
            Assert.That(oyun.Siparisler[0].Uretilen, Is.EqualTo(1));
            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Oynaniyor));

            var ikinci = oyun.Birlestir(At(oyun).Kimlik, At(oyun).Kimlik)!;
            Assert.That(oyun.Siparisler[0].Tamam, Is.True);
            Assert.That(oyun.Siparisler[1].Tamam, Is.False);

            // Üretilen nesneler birleşip kaybolsa da tamamlanan sipariş geri gitmez.
            oyun.Birlestir(ilk.Yeni.Kimlik, ikinci.Yeni.Kimlik);

            Assert.That(oyun.Siparisler[0].Uretilen, Is.EqualTo(2));
            Assert.That(oyun.Siparisler[1].Tamam, Is.True);
            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Kazanildi));
            Assert.That(oyun.At(), Is.Null, "Biten oyunda atış yapılmaz.");
            Assert.That(oyun.AtisSayisi, Is.EqualTo(4));
        }

        [Test]
        [Property("GDD", "10.8.3")]
        public void Gizli_nesne_birlesmez_yanindaki_birlesmeyle_ortaya_cikar_ve_cikmadan_oyun_kazanilmaz()
        {
            var oyun = Oyun(Json(
                siparisler: @"{ ""seviye"": 2, ""adet"": 1 }",
                nesneler: Nesne(1, 1, 0.3, gizli: true) + ", " + Nesne(1, 5, 0.3, gizli: true)));
            var gizliler = oyun.Nesneler.OrderBy(n => n.Kimlik).ToList();
            Assert.That(oyun.KalanGizli, Is.EqualTo(2));

            var a = At(oyun);
            Assert.That(oyun.Birlestir(a.Kimlik, gizliler[0].Kimlik), Is.Null, "Gizli nesne birleşmez.");

            // Sipariş tamamlanır ama gizli nesneler durduğu için oyun sürer.
            var ilk = oyun.Birlestir(a.Kimlik, At(oyun).Kimlik, new[] { gizliler[0].Kimlik })!;
            Assert.That(ilk.OrtayaCikanlar, Is.EqualTo(new[] { gizliler[0].Kimlik }));
            Assert.That(gizliler[0].Gizli, Is.False);
            Assert.That(oyun.Siparisler[0].Tamam, Is.True);
            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Oynaniyor));

            // Ortaya çıkan nesne artık birleşir; bu birleşme son gizli nesneyi de açar.
            var son = oyun.Birlestir(gizliler[0].Kimlik, At(oyun).Kimlik, new[] { gizliler[1].Kimlik, ilk.Yeni.Kimlik })!;
            Assert.That(son.OrtayaCikanlar, Is.EqualTo(new[] { gizliler[1].Kimlik }), "Açık nesne ortaya çıkanlara girmez.");
            Assert.That(oyun.KalanGizli, Is.EqualTo(0));
            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Kazanildi));
        }

        // ------------------------------------------------------------------ Kaybetme bölgesi (10.8.2)

        [Test]
        [Property("GDD", "10.8.2")]
        public void Kaybetme_bolgesinde_takili_kalan_nesne_oyunu_bitirir_gecip_giden_bitirmez()
        {
            double sure = Sn(MiniOyunParametreAdlari.KaybetmeBeklemeSn);
            var oyun = Oyun(Json());
            var a = At(oyun);

            // Düşerken bölgeden geçen nesne: süre dolmadan çıkar.
            oyun.KaybetmeBolgesi(a.Kimlik, true);
            oyun.Ilerle(sure - 0.1);
            oyun.KaybetmeBolgesi(a.Kimlik, false);
            oyun.Ilerle(sure);
            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Oynaniyor));

            // Yeniden girince süre baştan sayılır.
            oyun.KaybetmeBolgesi(a.Kimlik, true);
            oyun.Ilerle(sure - 0.1);
            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Oynaniyor));
            oyun.Ilerle(0.1);

            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Kaybedildi));
            Assert.That(oyun.At(), Is.Null);
            Assert.That(oyun.Ilerle(100), Is.Null, "Biten oyunda otomatik atış olmaz.");
        }

        [Test]
        [Property("GDD", "10.8.2")]
        public void Bolgedeki_nesne_birlesip_kaybolursa_oyun_bitmez()
        {
            double sure = Sn(MiniOyunParametreAdlari.KaybetmeBeklemeSn);
            var oyun = Oyun(Json(siparisler: @"{ ""seviye"": 4, ""adet"": 1 }"));
            var a = At(oyun);
            var b = At(oyun);
            oyun.KaybetmeBolgesi(a.Kimlik, true);
            oyun.Ilerle(sure - 0.1);

            Assert.That(oyun.Birlestir(a.Kimlik, b.Kimlik), Is.Not.Null);
            oyun.Ilerle(1);

            Assert.That(oyun.Durum, Is.EqualTo(MiniOyunDurumu.Oynaniyor));
        }

        // ------------------------------------------------------------------ Veri ve doğrulama (10.8.5)

        [Test]
        [Property("GDD", "10.8.5")]
        public void Bolum_verisi_yazilip_okununca_ayni_kalir()
        {
            var veri = FirlatBirlestirVerisi.Oku(Json(
                kimlik: 3,
                siparisler: @"{ ""seviye"": 3, ""adet"": 2 }, { ""seviye"": 4, ""adet"": 1 }",
                nesneler: Nesne(2, 1.5, 0.4, gizli: true) + ", " + Nesne(1, 4, 0.3)));

            var okunan = FirlatBirlestirVerisi.Oku(veri.Yaz());

            Assert.That(okunan.Yaz(), Is.EqualTo(veri.Yaz()));
            Assert.That(okunan.Kimlik, Is.EqualTo(3));
            Assert.That(okunan.AzamiSeviye, Is.EqualTo(5));
            Assert.That(okunan.KaybetmeCizgisi, Is.EqualTo(7));
            Assert.That(okunan.Siparisler.Select(s => (s.Seviye, s.Adet)), Is.EqualTo(new[] { (3, 2), (4, 1) }));
            Assert.That(okunan.Nesneler.Select(n => n.Gizli), Is.EqualTo(new[] { true, false }));
            Assert.That(FirlatBirlestirDogrulayici.Dogrula(okunan), Is.Empty);
        }

        [Test]
        [Property("GDD", "10.8.5")]
        public void Bozuk_dosya_bolum_verisi_hatasi_verir()
        {
            Assert.That(() => FirlatBirlestirVerisi.Oku("{ bozuk"), Throws.TypeOf<BolumVerisiHatasi>());
            Assert.That(() => FirlatBirlestirVerisi.Oku("[1, 2]"), Throws.TypeOf<BolumVerisiHatasi>());
            Assert.That(() => FirlatBirlestirVerisi.Oku(@"{ ""kimlik"": 1 }"), Throws.TypeOf<BolumVerisiHatasi>());
            Assert.That(() => FirlatBirlestirVerisi.Oku(Json(siparisler: @"{ ""seviye"": 2.5, ""adet"": 1 }")), Throws.TypeOf<BolumVerisiHatasi>());
        }

        [TestCase(@"""siparisler"": []", "10.8.3", TestName = "Dogrulama_bos_siparis_listesi")]
        [TestCase(@"""siparisler"": [{ ""seviye"": 1, ""adet"": 1 }]", "10.8.3", TestName = "Dogrulama_birinci_seviye_uretilemez")]
        [TestCase(@"""siparisler"": [{ ""seviye"": 6, ""adet"": 1 }]", "10.8.3", TestName = "Dogrulama_olmayan_seviye_siparisi")]
        [TestCase(@"""siparisler"": [{ ""seviye"": 3, ""adet"": 0 }]", "10.8.3", TestName = "Dogrulama_sifir_adetli_siparis")]
        [TestCase(@"""siparisler"": [{ ""seviye"": 3, ""adet"": 1 }, { ""seviye"": 3, ""adet"": 2 }]", "10.8.3", TestName = "Dogrulama_yinelenen_siparis")]
        [TestCase(@"""yaricaplar"": [0.3]", "10.8.1", TestName = "Dogrulama_tek_seviye")]
        [TestCase(@"""yaricaplar"": [0.3, 0.3, 0.5, 0.6, 0.7]", "10.8.1", TestName = "Dogrulama_buyumeyen_yaricap")]
        [TestCase(@"""yaricaplar"": [0.3, 0.4, 0.5, 0.6, 3.5]", "10.8.1", TestName = "Dogrulama_masaya_sigmayan_nesne")]
        [TestCase(@"""atisAgirliklari"": [0, 0]", "10.8.1", TestName = "Dogrulama_agirliksiz_atis")]
        [TestCase(@"""atisAgirliklari"": [1, 1, 1, 1, 1]", "10.8.1", TestName = "Dogrulama_en_yuksek_seviye_atilamaz")]
        [TestCase(@"""masa"": { ""genislik"": 6, ""yukseklik"": 9, ""kaybetmeCizgisi"": 9 }", "10.8.2", TestName = "Dogrulama_masa_disinda_kaybetme_cizgisi")]
        [TestCase(@"""nesneler"": [{ ""seviye"": 1, ""x"": 0.1, ""y"": 0.3 }]", "10.8.1", TestName = "Dogrulama_masadan_tasan_nesne")]
        [TestCase(@"""nesneler"": [{ ""seviye"": 1, ""x"": 3, ""y"": 6.9 }]", "10.8.2", TestName = "Dogrulama_kaybetme_bolgesinde_baslayan_nesne")]
        [TestCase(@"""nesneler"": [{ ""seviye"": 1, ""x"": 3, ""y"": 0.3 }, { ""seviye"": 1, ""x"": 3.2, ""y"": 0.3 }]", "10.8.1", TestName = "Dogrulama_ust_uste_binen_nesneler")]
        [TestCase(@"""nesneler"": [{ ""seviye"": 9, ""x"": 3, ""y"": 0.3 }]", "10.8.3", TestName = "Dogrulama_olmayan_seviyede_nesne")]
        [Property("GDD", "10.8.1, 10.8.2, 10.8.3")]
        public void Dogrulayici_oynanamayan_bolumu_yakalar(string alan, string kural)
        {
            // Geçerli veriden başlanır ve tek bir alan bozulur.
            var kok = (Dictionary<string, object?>)CatRoyal.Cekirdek.Veri.Json.Ayristir(Json())!;
            var degisen = (Dictionary<string, object?>)CatRoyal.Cekirdek.Veri.Json.Ayristir("{" + alan + "}")!;
            foreach (var cift in degisen)
            {
                kok[cift.Key] = cift.Value;
            }

            var veri = FirlatBirlestirVerisi.Oku(CatRoyal.Cekirdek.Veri.Json.Yaz(kok));

            Assert.That(Kurallar(FirlatBirlestirDogrulayici.Dogrula(veri)), Is.EqualTo(new[] { kural }));
            Assert.That(() => new FirlatBirlestirOyunu(veri, P, 1), Throws.ArgumentException, "Geçersiz veriyle oyun kurulmaz.");
        }

        // ------------------------------------------------------------------ Kurtarma bölümüne bağlama (10.2.7)

        [Test]
        [Property("GDD", "10.2.7")]
        public void Paketteki_mini_oyun_dosyasi_kurtarma_bolumunu_mini_oyuna_baglar()
        {
            var paket = new BolumPaketiVerisi(1, 1);
            paket.MiniOyunBolumleri[1] = Json(kimlik: 1);
            var kitaplik = new BolumKitapligi(P);
            Assert.That(kitaplik.Kur(BolumPaketiVerisi.Oku(paket.Yaz())), Is.True, "Mini oyun dosyası paketle birlikte yazılıp okunur.");

            Assert.That(kitaplik.KurtarmaMiniOyunu(1)!.Siparisler.Single().Seviye, Is.EqualTo(3));
            Assert.That(kitaplik.KurtarmaMiniOyunu(2), Is.Null);

            var akis = new KurtarmaAkisi(new KurtarmaTakvimi(P), _ => true, no => kitaplik.KurtarmaMiniOyunu(no) != null);
            int ilk = P.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);

            akis.BolumeGel(ilk - 1);
            Assert.That(akis.MiniOyunOynanir, Is.False, "Normal akışta mini oyun yok.");

            akis.BolumeGel(ilk);
            Assert.That(akis.KurtarmaOynanir, Is.True);
            Assert.That(akis.MiniOyunOynanir, Is.True);

            var ikinci = new KurtarmaTakvimi(P).Eslemeler(500).Skip(1).First();
            akis.BolumeGel(ikinci.IlerlemeBolumu);
            Assert.That(akis.KurtarmaOynanir, Is.True);
            Assert.That(akis.MiniOyunOynanir, Is.False, "Mini oyun dosyası olmayan kurtarma bölümü eşleştirme bölümüdür.");
        }

        [Test]
        [Property("GDD", "10.2.7, 10.8.5")]
        public void Gecersiz_mini_oyun_tasiyan_paket_kurulmaz()
        {
            var kitaplik = new BolumKitapligi(P);

            var yanlisKimlik = new BolumPaketiVerisi(1, 1);
            yanlisKimlik.MiniOyunBolumleri[1] = Json(kimlik: 2);
            Assert.That(() => kitaplik.Kur(yanlisKimlik), Throws.TypeOf<BolumVerisiHatasi>());

            var bozuk = new BolumPaketiVerisi(1, 1);
            bozuk.MiniOyunBolumleri[1] = Json(siparisler: string.Empty);
            Assert.That(() => kitaplik.Kur(bozuk), Throws.TypeOf<BolumVerisiHatasi>());
            Assert.That(kitaplik.KuruluPaketler, Is.Empty);
        }

        [Test]
        [Property("GDD", "10.2.1, 10.2.7")]
        public void Paket_dogrulamasi_mini_oyuna_bagli_kurtarma_bolumunde_eslestirme_dosyasi_aramaz()
        {
            int ilk = P.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);
            var bolumler = Enumerable.Range(1, ilk).Select(Sade).ToList();
            var bos = new Dictionary<int, BolumVerisi>();
            List<BolumSorunu> Kurtarma(Dictionary<int, FirlatBirlestirVerisi> miniOyunlar) =>
                BolumDogrulayici.PaketiDogrula(bolumler, P, bos, null, miniOyunlar)
                    .Where(s => s.Yer.StartsWith("Kurtarma", StringComparison.Ordinal) || s.Yer.StartsWith("Mini oyun", StringComparison.Ordinal))
                    .ToList();

            Assert.That(Kurallar(Kurtarma(new Dictionary<int, FirlatBirlestirVerisi>())), Is.EqualTo(new[] { "10.2.1" }), "Ne bölüm ne mini oyun var.");

            var gecerli = new Dictionary<int, FirlatBirlestirVerisi> { { 1, FirlatBirlestirVerisi.Oku(Json(kimlik: 1)) } };
            Assert.That(Kurtarma(gecerli), Is.Empty);

            // Mini oyunun kendi hataları paket doğrulamasına taşınır.
            var bozuk = new Dictionary<int, FirlatBirlestirVerisi> { { 1, FirlatBirlestirVerisi.Oku(Json(kimlik: 1, siparisler: string.Empty)) } };
            Assert.That(Kurallar(Kurtarma(bozuk)), Is.EqualTo(new[] { "10.8.3" }));

            // Hiçbir bölüme bağlı olmayan mini oyun dosyası uyarıdır.
            var fazla = new Dictionary<int, FirlatBirlestirVerisi>(gecerli) { { 9, FirlatBirlestirVerisi.Oku(Json(kimlik: 9)) } };
            Assert.That(Kurtarma(fazla).Single().Duzey, Is.EqualTo(SorunDuzeyi.Uyari));
        }

        private static BolumVerisi Sade(int kimlik) => BolumYukleyici.JsondanOku(
            "{ \"kimlik\": " + kimlik + ", \"genislik\": 9, \"yukseklik\": 9, \"hamle\": 25, \"renkler\": 4, "
            + "\"hedefler\": [{ \"tur\": \"renk:0\", \"adet\": 20 }], \"hucreler\": ["
            + string.Join(", ", Enumerable.Repeat("\"? ? ? ? ? ? ? ? ?\"", 9)) + "] }",
            P);

        // ------------------------------------------------------------------ Sonucun işlenmesi (10.8.5, 10.2.4, 10.2.8)

        private static BolumAkisi KurtarmaAkisi(Oyuncu oyuncu, int bolum)
        {
            var kurtarma = new KurtarmaAkisi(new KurtarmaTakvimi(P), _ => true, _ => true);
            kurtarma.BolumeGel(bolum);
            Assert.That(kurtarma.MiniOyunOynanir, Is.True);
            var akis = new BolumAkisi(oyuncu, new ZorlukEtiketTablosu(), bolum);
            kurtarma.Uygula(akis);
            return akis;
        }

        [Test]
        [Property("GDD", "10.8.5, 10.2.4, 10.2.8")]
        public void Mini_oyun_kazanilinca_kurtarma_parasi_verilir_kayipta_can_dusmez_ve_bolum_tekrarlanir()
        {
            int bolum = P.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = bolum };
            int can = oyuncu.Can.Mevcut(Simdi);
            int para = oyuncu.Cuzdan.Bakiye;

            // Kayıp: can düşmez, ilerleme değişmez.
            var kayipAkisi = KurtarmaAkisi(oyuncu, bolum);
            Assert.That(kayipAkisi.MiniOyunuBaslat(Simdi), Is.True);
            var kayip = kayipAkisi.MiniOyunSonucunuIsle(MiniOyunDurumu.Kaybedildi, Simdi);
            Assert.That(kayip.Kaybedildi, Is.True);
            Assert.That(kayip.CanDustu, Is.False);
            Assert.That(oyuncu.Can.Mevcut(Simdi), Is.EqualTo(can));
            Assert.That(oyuncu.EnYuksekBolum, Is.EqualTo(bolum));
            Assert.That(oyuncu.Cuzdan.Bakiye, Is.EqualTo(para));

            // Kazanım: sabit kurtarma parası, ilerleme sürer; sonuç iki kez işlenmez.
            var akis = KurtarmaAkisi(oyuncu, bolum);
            Assert.That(akis.MiniOyunuBaslat(Simdi), Is.True);
            var kazanim = akis.MiniOyunSonucunuIsle(MiniOyunDurumu.Kazanildi, Simdi);
            Assert.That(kazanim.Kazanildi, Is.True);
            Assert.That(kazanim.Para, Is.EqualTo(P.TamSayi(TasarimParametreAdlari.KurtarmaKazanmaParasi)));
            Assert.That(oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + kazanim.Para));
            Assert.That(oyuncu.EnYuksekBolum, Is.EqualTo(bolum + 1));

            Assert.That(akis.MiniOyunSonucunuIsle(MiniOyunDurumu.Kazanildi, Simdi).Kazanildi, Is.False);
            Assert.That(oyuncu.Cuzdan.Bakiye, Is.EqualTo(para + kazanim.Para));
        }

        [Test]
        [Property("GDD", "10.8.5, 9.1.3")]
        public void Suren_mini_oyundan_cikmak_kayip_sayilir()
        {
            int bolum = P.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = bolum };
            var akis = KurtarmaAkisi(oyuncu, bolum);
            akis.MiniOyunuBaslat(Simdi);

            var sonuc = akis.MiniOyunSonucunuIsle(MiniOyunDurumu.Oynaniyor, Simdi);

            Assert.That(sonuc.Kaybedildi, Is.True);
            Assert.That(sonuc.CanDustu, Is.False);
            Assert.That(oyuncu.EnYuksekBolum, Is.EqualTo(bolum));
        }

        [Test]
        [Property("GDD", "10.2.7, 9.1.2")]
        public void Mini_oyun_yalnizca_kurtarma_bolumunde_baslar_ve_can_istemez()
        {
            int bolum = P.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = bolum };

            var olagan = new BolumAkisi(oyuncu, new ZorlukEtiketTablosu(), bolum);
            Assert.That(olagan.MiniOyunuBaslat(Simdi), Is.False, "Olağan bölüm mini oyunla oynanmaz.");
            Assert.That(olagan.MiniOyunSonucunuIsle(MiniOyunDurumu.Kazanildi, Simdi).Kazanildi, Is.False, "Başlamamış mini oyunun sonucu işlenmez.");

            var akis = KurtarmaAkisi(oyuncu, bolum);
            Assert.That(akis.MiniOyunuBaslat(Simdi), Is.True);
            Assert.That(akis.MiniOyunuBaslat(Simdi), Is.False, "Aynı akışta ikinci kez başlatılmaz.");

            while (oyuncu.Can.Mevcut(Simdi) > 0)
            {
                oyuncu.Can.BolumKaybi(Simdi);
            }

            Assert.That(KurtarmaAkisi(oyuncu, bolum).MiniOyunuBaslat(Simdi), Is.True, "Kayıpta can düşmeyen bölüm can istemez (GDD 10.2.8).");
        }

        [Test]
        [Property("GDD", "0.4")]
        public void Mini_oyunun_kullandigi_her_parametre_adi_dosyada_vardir()
        {
            var adlar = typeof(MiniOyunParametreAdlari)
                .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Where(a => a.IsLiteral)
                .Select(a => (string)a.GetRawConstantValue()!)
                .ToList();

            Assert.That(adlar, Is.Not.Empty);
            Assert.That(adlar.Where(ad => !P.Var(ad)), Is.Empty);
            Assert.That(
                P.Sayi(MiniOyunParametreAdlari.NisanIpucuSn),
                Is.LessThan(P.Sayi(MiniOyunParametreAdlari.OtomatikAtisSn)),
                "İpucu otomatik atıştan önce görünmeli.");
        }
    }
}
