using CatRoyal.Cekirdek.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Dinamik;
using CatRoyal.Cekirdek.Hamle;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Sunucu;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Testler.Ortak;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;
using NUnit.Framework;
using static CatRoyal.Cekirdek.Testler.Ortak.TahtaKurucu;

namespace CatRoyal.Testler.Kurallar
{
    /// <summary>Kurtarma bölümünün tehlikesi (GDD 10.2.9–10.2.15).</summary>
    [TestFixture]
    public class KurtarmaTehlikesiTestleri
    {
        private static readonly ParametreTablosu P = ProjeDosyalari.Parametreler;
        private static readonly DateTime Simdi = new DateTime(2026, 12, 24, 12, 0, 0, DateTimeKind.Utc);
        private static double Pay => P.Sayi(ParametreAdlari.KurtarmaBaslamaPayi);

        private static string Json(int hedef, string ek = "", double sure = 40) => @"{ ""kimlik"": 1, ""genislik"": 4, ""yukseklik"": 3,
            ""tehlike"": { ""sahne"": ""zindan"", ""sure"": " + sure + @", ""geriEslesme"": 0.2, ""geriOzel"": 0.3 }," + ek + @"
            ""renkler"": 4, ""hucreler"": [""r0 r0 r1 r0"", ""r2 r3 r2 r3"", ""r2 r3 r2 r3""],
            ""hedefler"": [{ ""tur"": ""renk:0"", ""adet"": " + hedef + @" }] }";

        private static BolumOturumu Kur(int hedef = 99, bool adimli = false)
        {
            var oturum = BolumKurucu.Kur(BolumYukleyici.JsondanOku(Json(hedef), P), AkBayraklari.Varsayilan, P, 7, new List<Olay>());
            oturum.AdimliDurulma = adimli;
            return oturum;
        }

        private static readonly Konum Cikilan = new Konum(1, 4);
        private static readonly Konum Gidilen = new Konum(1, 3);

        [Test]
        [Property("GDD", "10.2.9")]
        public void Tehlikeli_bolumde_hamle_siniri_yoktur()
        {
            var oturum = Kur();
            var olaylar = new List<Olay>();

            Assert.That(oturum.KalanHamle, Is.EqualTo(0));
            Assert.That(oturum.Kaydir(Cikilan, Gidilen, olaylar), Is.EqualTo(HamleSonucu.Gecerli));

            Assert.That(oturum.YapilanHamle, Is.EqualTo(1));
            Assert.That(oturum.Durum, Is.EqualTo(BolumDurumu.Oynaniyor), "Hamle bitti akışı ve ek hamle teklifi çalışmaz.");
            Assert.That(olaylar.OfType<HamleSayaciDegisti>(), Is.Empty);
            Assert.That(olaylar.OfType<EkHamleTeklifiAcildi>(), Is.Empty);
        }

        [Test]
        [Property("GDD", "10.2.10")]
        public void Tehlike_baslama_payi_dolunca_ya_da_ilk_hamleyle_baslar()
        {
            var bekleyen = Kur();
            var olaylar = new List<Olay>();
            Assert.That(bekleyen.ZamanGecir(Pay - 0.5, olaylar), Is.False);
            Assert.That(bekleyen.Tehlike!.Deger, Is.EqualTo(0));
            Assert.That(bekleyen.Tehlike.Basladi, Is.False);

            // Paydan artan yarım saniye tehlikeye işler; zaman kaybolmaz.
            bekleyen.ZamanGecir(1, olaylar);
            Assert.That(bekleyen.Tehlike.Deger, Is.EqualTo(0.5 / 40).Within(1e-9));

            var oynayan = Kur();
            oynayan.Kaydir(Cikilan, Gidilen, olaylar);
            Assert.That(oynayan.Tehlike!.Basladi, Is.True);
            oynayan.ZamanGecir(4, olaylar);
            Assert.That(oynayan.Tehlike.Deger, Is.EqualTo(4.0 / 40).Within(1e-9));
        }

        [Test]
        [Property("GDD", "10.2.12")]
        public void Tehlike_krala_ulasinca_teklifsiz_kaybedilir_ve_bir_kez_bildirilir()
        {
            var oturum = Kur();
            var olaylar = new List<Olay>();
            Assert.That(oturum.Tehlike!.KalanSaniye, Is.EqualTo(Pay + 40).Within(1e-9));

            Assert.That(oturum.ZamanGecir(Pay + 39.9, olaylar), Is.False);
            Assert.That(oturum.ZamanGecir(0.2, olaylar), Is.True);

            Assert.That(oturum.Durum, Is.EqualTo(BolumDurumu.Kaybedildi));
            Assert.That(olaylar.Select(o => o.GetType()), Is.EqualTo(new[] { typeof(TehlikeUlasti), typeof(BolumKaybedildi) }));
            Assert.That(oturum.Tehlike.Deger, Is.EqualTo(1));
            Assert.That(oturum.ZamanGecir(5, olaylar), Is.False);
            Assert.That(olaylar, Has.Count.EqualTo(2));
            Assert.That(oturum.Kaydir(Cikilan, Gidilen, olaylar), Is.EqualTo(HamleSonucu.Reddedildi));
        }

        [Test]
        [Property("GDD", "10.2.11")]
        public void Eslesmeler_ve_ozel_taslar_tehlikeyi_geri_iter()
        {
            var oturum = Kur();
            var olaylar = new List<Olay>();
            oturum.ZamanGecir(Pay + 20, olaylar);
            Assert.That(oturum.Tehlike!.Deger, Is.EqualTo(0.5).Within(1e-9));

            oturum.Kaydir(Cikilan, Gidilen, olaylar);

            // Her grup o anki yolun %20'sini, her özel taş %30'unu geri alır; paylar üst üste çarpılır.
            int ozel = olaylar.OfType<OzelTasEtkinlesti>().Count(e => e.Tetik != Tetik.Kombinasyon)
                + (olaylar.OfType<KombinasyonCalisti>().Count() * 2);
            int grup = olaylar.OfType<GrupPatladi>().Count();
            Assert.That(grup, Is.GreaterThanOrEqualTo(1));
            Assert.That(oturum.Tehlike.Deger, Is.EqualTo(0.5 * Math.Pow(0.8, grup) * Math.Pow(0.7, ozel)).Within(1e-9));
            var geri = olaylar.OfType<TehlikeGeriledi>().Single();
            Assert.That(geri.Deger, Is.EqualTo(oturum.Tehlike.Deger));
            Assert.That(geri.Miktar, Is.EqualTo(0.5 - oturum.Tehlike.Deger).Within(1e-9));
        }

        [Test]
        [Property("GDD", "10.2.11, 2.3.9")]
        public void Adimli_durulmada_geri_itme_tek_cagriyla_ayni_toplami_verir()
        {
            var tek = Kur();
            var adimli = Kur(adimli: true);
            foreach (var oturum in new[] { tek, adimli })
            {
                var olaylar = new List<Olay>();
                oturum.ZamanGecir(Pay + 30, olaylar);
                oturum.Kaydir(Cikilan, Gidilen, olaylar);
                while (oturum.DurulmaSuruyor)
                {
                    // Tahta durulurken geçen zaman tehlikeye işlemez (10.2.10).
                    Assert.That(oturum.ZamanGecir(100, olaylar), Is.False);
                    oturum.Ilerle(olaylar);
                }
            }

            Assert.That(adimli.Durum, Is.EqualTo(BolumDurumu.Oynaniyor));
            Assert.That(adimli.Tehlike!.Deger, Is.LessThan(0.75).And.GreaterThan(0));
        }

        [Test]
        [Property("GDD", "10.2.12, 7.3.2")]
        public void Kazandiran_hamle_suruyorken_tehlike_kaybettiremez()
        {
            var oturum = Kur(hedef: 3, adimli: true);
            var olaylar = new List<Olay>();
            oturum.ZamanGecir(Pay + 39.99, olaylar);
            Assert.That(oturum.Kaydir(Cikilan, Gidilen, olaylar), Is.EqualTo(HamleSonucu.Gecerli));
            Assert.That(oturum.Hedefler.HepsiTamam, Is.True);

            Assert.That(oturum.ZamanGecir(60, olaylar), Is.False);
            while (oturum.DurulmaSuruyor)
            {
                oturum.Ilerle(olaylar);
                Assert.That(oturum.ZamanGecir(60, olaylar), Is.False);
            }

            Assert.That(oturum.Durum, Is.EqualTo(BolumDurumu.Kazanildi));
            Assert.That(olaylar.OfType<TehlikeUlasti>(), Is.Empty);
            Assert.That(olaylar.OfType<BolumKazanildi>().Single().KalanHamle, Is.EqualTo(0));

            // Artan hamle gösterisi yoktur, ama "artan hamleler bitti" bilgisi yine gider (7.6.3).
            var gosteri = new List<Olay>();
            Assert.That(oturum.ArtanHamleGosterisi(gosteri), Is.True);
            Assert.That(gosteri.Select(o => o.GetType()), Is.EqualTo(new[] { typeof(ArtanHamlelerBitti) }));
        }

        [Test]
        [Property("GDD", "10.2.11")]
        public void Tehlike_yaklastikca_ayni_eslesme_daha_cok_geri_iter()
        {
            double Miktar(double gecen)
            {
                var oturum = Kur();
                var olaylar = new List<Olay>();
                oturum.ZamanGecir(Pay + gecen, olaylar);
                oturum.Kaydir(Cikilan, Gidilen, olaylar);
                return olaylar.OfType<TehlikeGeriledi>().Single().Miktar;
            }

            Assert.That(Miktar(38), Is.EqualTo(Miktar(19) * 2).Within(1e-9));
        }

        [Test]
        [Property("GDD", "10.2.9")]
        public void Tehlike_dosyadan_okunur_ve_hamleyle_birlikte_yazilamaz()
        {
            var veri = BolumYukleyici.JsondanOku(Json(5), P);
            Assert.That(veri.Tehlike!.Sahne, Is.EqualTo("zindan"));
            Assert.That(veri.Tehlike.Sure, Is.EqualTo(40));
            Assert.That(veri.Hamle, Is.EqualTo(0));

            Assert.That(() => BolumYukleyici.JsondanOku(Json(5, @"""hamle"": 20,"), P), Throws.TypeOf<BolumVerisiHatasi>());
            Assert.That(() => BolumYukleyici.JsondanOku(Json(5, sure: 0), P), Throws.TypeOf<BolumVerisiHatasi>());
            Assert.That(() => BolumYukleyici.JsondanOku(Json(5).Replace(@"""geriOzel"": 0.3", @"""x"": 0.3"), P), Throws.TypeOf<BolumVerisiHatasi>());
            Assert.That(() => BolumYukleyici.JsondanOku(Json(5).Replace(@"""geriOzel"": 0.3", @"""geriOzel"": 3"), P), Throws.TypeOf<BolumVerisiHatasi>(), "Pay saniye değildir; 1'den küçük olmalı.");
            Assert.That(() => BolumYukleyici.JsondanOku(Json(5).Replace("NaN", "0").Replace(@"""tehlike""", @"""tehlikex"""), P), Throws.TypeOf<BolumVerisiHatasi>(), "Ne hamle ne tehlike var.");
        }

        [Test]
        [Property("GDD", "10.2.9, 10.2.11")]
        public void Dogrulayici_tehlikeyi_denetler()
        {
            IEnumerable<string> Kurallar(string json, BolumRolu rol) =>
                BolumDogrulayici.Dogrula(BolumYukleyici.JsondanOku(json, P), P, rol).Select(s => s.Kural).Where(k => k.StartsWith("10.2") || k.StartsWith("8.3"));

            Assert.That(Kurallar(Json(5), BolumRolu.Kurtarma), Is.Empty, "Hamle bandı tehlikeli bölüme uygulanmaz.");
            Assert.That(Kurallar(Json(5), BolumRolu.Ilerleme), Is.EqualTo(new[] { "10.2.9" }));
            Assert.That(Kurallar(Json(5).Replace("zindan", "yok"), BolumRolu.Kurtarma), Is.EqualTo(new[] { "10.2.9" }));
            Assert.That(Kurallar(Json(5).Replace(@"""geriEslesme"": 0.2", @"""geriEslesme"": 0.9"), BolumRolu.Kurtarma), Is.EqualTo(new[] { "10.2.11" }));
        }

        [Test]
        [Property("GDD", "10.2.3")]
        public void Takvimdeki_her_temanin_bir_sahnesi_vardir()
        {
            var temalar = new KurtarmaTakvimi(P).Eslemeler(400).Select(e => e.Tema).Distinct().OrderBy(t => t).ToList();
            Assert.That(temalar, Is.EqualTo(Enumerable.Range(0, KurtarmaSahneleri.Adlar.Count)));
        }

        private static BolumAkisi Akis(Oyuncu oyuncu, int tekrar = 0) =>
            new BolumAkisi(oyuncu, new ZorlukEtiketTablosu(), 6) { Kurtarma = true, KurtarmaTekrari = tekrar };

        private static BolumOturumu Baslat(BolumAkisi akis, params TakviyeTuru[] takviyeler) =>
            akis.Baslat(BolumYukleyici.JsondanOku(Json(99), P), AkBayraklari.Varsayilan, 7, Simdi, takviyeler, new List<Olay>())!;

        [Test]
        [Property("GDD", "10.2.8, 10.2.13")]
        public void Kayip_cezasizdir_ve_tehlike_yavaslar_kazaninca_yardim_biter()
        {
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = 6 };
            var ilk = new BolumAkisi(oyuncu, new ZorlukEtiketTablosu(), 1) { Kurtarma = true };
            ilk.Baslat(BolumYukleyici.JsondanOku(Json(3), P), AkBayraklari.Varsayilan, 7, Simdi, Enumerable.Empty<TakviyeTuru>(), new List<Olay>())!
                .Kaydir(Cikilan, Gidilen, new List<Olay>());
            Assert.That(ilk.SonucuIsle(Simdi).Kazanildi, Is.True);
            int can = oyuncu.Can.Mevcut(Simdi);
            double onceki = double.MaxValue;
            for (int i = 0; i < 12; i++)
            {
                var akis = Akis(oyuncu);
                var oturum = Baslat(akis);
                Assert.That(oturum.Tehlike!.Hiz, Is.LessThanOrEqualTo(onceki));
                Assert.That(oturum.Tehlike.Hiz, Is.GreaterThanOrEqualTo(P.Sayi(TasarimParametreAdlari.KurtarmaAsgariHiz)));
                onceki = oturum.Tehlike.Hiz;
                oturum.ZamanGecir(1000, new List<Olay>());
                var sonuc = akis.SonucuIsle(Simdi);
                Assert.That(sonuc.Kaybedildi, Is.True);
                Assert.That(sonuc.CanDustu, Is.False);
            }

            Assert.That(onceki, Is.EqualTo(P.Sayi(TasarimParametreAdlari.KurtarmaAsgariHiz)));
            Assert.That(oyuncu.Can.Mevcut(Simdi), Is.EqualTo(can));
            Assert.That(oyuncu.KazanmaSerisi, Is.EqualTo(1));

            oyuncu.Zorluk.KazanimKaydet(6);
            Assert.That(Akis(oyuncu).TehlikeHizi, Is.EqualTo(1));
        }

        [Test]
        [Property("GDD", "10.2.14")]
        public void Tekrar_donen_sahnede_tehlike_sinira_kadar_hizlanir()
        {
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = 6 };
            double adim = P.Sayi(TasarimParametreAdlari.KurtarmaTekrarHizlanma);
            Assert.That(Akis(oyuncu, 1).TehlikeHizi, Is.EqualTo(1 + adim).Within(1e-9));
            Assert.That(Akis(oyuncu, 99).TehlikeHizi, Is.EqualTo(P.Sayi(TasarimParametreAdlari.KurtarmaAzamiHiz)));
        }

        [Test]
        [Property("GDD", "10.2.8, 10.2.15")]
        public void Cansiz_oyuncu_girer_ve_takviyeler_harcanmaz()
        {
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = 60 };
            oyuncu.Envanter.Ekle(TakviyeTuru.Bomba, 1);
            while (oyuncu.Can.Mevcut(Simdi) > 0)
            {
                oyuncu.Can.BolumKaybi(Simdi);
            }

            var olagan = new BolumAkisi(oyuncu, new ZorlukEtiketTablosu(), 6);
            Assert.That(olagan.Girilebilir(Simdi), Is.False);

            var akis = Akis(oyuncu);
            Assert.That(akis.Girilebilir(Simdi), Is.True);
            var oturum = Baslat(akis, TakviyeTuru.Bomba);
            Assert.That(oturum, Is.Not.Null);
            Assert.That(oyuncu.Envanter.Adet(TakviyeTuru.Bomba), Is.EqualTo(1));
            Assert.That(oturum.Baglam.Tahta.TumKonumlar().Any(k => oturum.Baglam.Tahta[k].Tas?.Tur == TasTuru.Bomba), Is.False);
            Assert.That(oturum.DolumGostergesiAcik, Is.False);
        }

        [Test]
        [Property("GDD", "10.2.15")]
        public void Kurtarmada_arac_kullanilmaz_ve_harcanmaz()
        {
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = 60 };
            foreach (var tur in new[] { TakviyeTuru.TekHucre, TakviyeTuru.Karistirma })
            {
                oyuncu.Envanter.Ekle(tur, 1);
                var kurtarma = Akis(oyuncu);
                Baslat(kurtarma);
                Assert.That(kurtarma.AracKullan(tur, H(1, 1), Simdi, new List<Olay>()), Is.False);
                Assert.That(oyuncu.Envanter.Adet(tur), Is.EqualTo(1));
            }
        }

        [Test]
        [Property("GDD", "10.2.2, 10.2.3, 10.2.14")]
        public void Takvim_once_altida_sonra_on_ikide_bir_gelir_sahneler_sirayla_doner()
        {
            var takvim = new KurtarmaTakvimi(P);
            var ilk = takvim.Eslemeler(100).ToList();
            Assert.That(ilk.Select(e => e.IlerlemeBolumu), Is.EqualTo(new[] { 6, 12, 18, 24, 30, 36, 42, 48, 54, 60, 72, 84, 96 }));
            Assert.That(ilk.Select(e => e.KurtarmaNo), Is.EqualTo(Enumerable.Range(1, 13)));
            Assert.That(ilk.Select(e => e.Tema), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 0, 1, 2, 3, 4, 0, 1, 2 }));
            Assert.That(ilk.Select(e => e.Tekrar), Is.EqualTo(new[] { 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 2, 2, 2 }));

            Assert.That(takvim.Siradaki(1).IlerlemeBolumu, Is.EqualTo(6));
            Assert.That(takvim.Siradaki(6).IlerlemeBolumu, Is.EqualTo(6));
            Assert.That(takvim.Siradaki(7).IlerlemeBolumu, Is.EqualTo(12));
            Assert.That(takvim.Siradaki(61).IlerlemeBolumu, Is.EqualTo(72));
            Assert.That(takvim.Siradaki(5000).IlerlemeBolumu, Is.EqualTo(5004));
        }

        [Test]
        [Property("GDD", "10.2.4")]
        public void Kazanilan_kurtarma_bir_kez_odenir_ve_siradaki_bolume_gecirir()
        {
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = 6, SiradakiBolum = 6 };
            int bakiye = oyuncu.Cuzdan.Bakiye;
            var akis = Akis(oyuncu);
            var oturum = akis.Baslat(BolumYukleyici.JsondanOku(Json(3), P), AkBayraklari.Varsayilan, 7, Simdi, Enumerable.Empty<TakviyeTuru>(), new List<Olay>())!;
            oturum.ZamanGecir(Pay + 39.9, new List<Olay>());
            Assert.That(oturum.Tehlike!.Deger, Is.GreaterThan(0.99).And.LessThan(1), "Tehlike kralın dibinde.");
            oturum.Kaydir(Cikilan, Gidilen, new List<Olay>());

            var sonuc = akis.SonucuIsle(Simdi);
            Assert.That(sonuc.Kazanildi, Is.True);
            Assert.That(oyuncu.SiradakiBolum, Is.EqualTo(7));
            Assert.That(oyuncu.Cuzdan.Bakiye, Is.EqualTo(bakiye + P.TamSayi(TasarimParametreAdlari.KurtarmaKazanmaParasi)));
        }

        /// <summary>Kırmızının en yaygın renk olduğu, hazır eşleşmesi olmayan 6x5 tahta.</summary>
        private static BolumOturumu KirmiziTahta()
        {
            var oturum = BolumKurucu.Kur(BolumYukleyici.JsondanOku(@"{ ""kimlik"": 1, ""genislik"": 6, ""yukseklik"": 5,
                ""tehlike"": { ""sahne"": ""yumak"", ""sure"": 40, ""geriEslesme"": 0.2, ""geriOzel"": 0.3 }, ""renkler"": 4,
                ""hucreler"": [""r0 r0 r1 r0 r0 r2"", ""r2 r3 r0 r3 r1 r0"", ""r0 r0 r2 r1 r0 r0"", ""r1 r2 r0 r3 r2 r1"", ""r0 r0 r3 r0 r0 r3""],
                ""hedefler"": [{ ""tur"": ""renk:0"", ""adet"": 99 }] }", P), AkBayraklari.Varsayilan, P, 7, new List<Olay>());
            return oturum;
        }

        [TestCase(TasTuru.Cizgi)]
        [TestCase(TasTuru.Bomba)]
        [TestCase(TasTuru.Gudumlu)]
        [Property("GDD", "7.1.3, 4.3.7, 4.3.8, 4.3.9")]
        public void Kurenin_ozel_tasa_donusturdugu_taslar_renk_hedefinden_duser(TasTuru ozel)
        {
            var oturum = KirmiziTahta();
            var tahta = oturum.Baglam.Tahta;
            tahta[new Konum(3, 3)].Tas = tahta.OzelTasUret(TasTuru.RenkKuresi);
            tahta[new Konum(3, 4)].Tas = tahta.OzelTasUret(ozel, ozel == TasTuru.Cizgi ? Yon.Yatay : (Yon?)null);
            int kirmizi = tahta.TumKonumlar().Count(k => tahta[k].Tas?.Tur == TasTuru.Normal && tahta[k].Tas!.Renk == 0);
            var olaylar = new List<Olay>();

            Assert.That(oturum.Kaydir(new Konum(3, 3), new Konum(3, 4), olaylar), Is.EqualTo(HamleSonucu.Gecerli));

            var donusenler = Enumerable.Range(0, olaylar.Count).Where(i => olaylar[i] is TasDonustu d && d.EskiTas != null).ToList();
            Assert.That(donusenler, Has.Count.EqualTo(kirmizi), "Küre tahtadaki bütün kırmızıları dönüştürür.");
            Assert.That(donusenler.Select(i => olaylar[i + 1]), Is.All.TypeOf<HedefIlerledi>(), "Her dönüşen taş kendi anında sayılır.");
            Assert.That(oturum.Hedefler.Kalan("renk:0"), Is.LessThanOrEqualTo(99 - kirmizi));
        }

        [Test]
        [Property("GDD", "10.2.11, 3.5.3")]
        public void Zincirle_calisan_kure_de_tehlikeyi_ozel_tas_kadar_geri_iter()
        {
            var oturum = KirmiziTahta();
            var tahta = oturum.Baglam.Tahta;
            tahta[new Konum(3, 3)].Tas = tahta.OzelTasUret(TasTuru.Bomba);
            tahta[new Konum(3, 4)].Tas = tahta.OzelTasUret(TasTuru.RenkKuresi);
            var olaylar = new List<Olay>();
            oturum.ZamanGecir(Pay + 20, olaylar);

            Assert.That(oturum.Dokun(new Konum(3, 3), olaylar), Is.EqualTo(HamleSonucu.Gecerli));

            Assert.That(olaylar.OfType<RenkKuresiTetiklendi>(), Is.Not.Empty);
            int ozel = olaylar.OfType<OzelTasEtkinlesti>().Count(e => e.Tetik != Tetik.Kombinasyon) + olaylar.OfType<RenkKuresiTetiklendi>().Count();
            int grup = olaylar.OfType<GrupPatladi>().Count();
            Assert.That(oturum.Tehlike!.Deger, Is.EqualTo(0.5 * Math.Pow(0.7, ozel) * Math.Pow(0.8, grup)).Within(1e-9));
        }

        [Test]
        [Property("GDD", "7.3.1, 9.1.3")]
        public void Kazanilmis_bolumun_gosterisinde_uygulama_kapanirsa_sonuc_galibiyettir()
        {
            var oyuncu = new Oyuncu(P, Simdi) { EnYuksekBolum = 6, SiradakiBolum = 6 };
            var akis = Akis(oyuncu);
            var oturum = akis.Baslat(BolumYukleyici.JsondanOku(Json(3), P), AkBayraklari.Varsayilan, 7, Simdi, Enumerable.Empty<TakviyeTuru>(), new List<Olay>())!;
            oturum.Kaydir(Cikilan, Gidilen, new List<Olay>());

            var sonuc = akis.SonucuIsle(Simdi, cikildi: true);

            Assert.That(sonuc.Kazanildi, Is.True);
            Assert.That(oyuncu.SiradakiBolum, Is.EqualTo(7));
            Assert.That(oyuncu.Zorluk.DenemeSayaci(6), Is.EqualTo(0));
        }

        [Test]
        [Property("GDD", "10.2.12")]
        public void Bolum_sirasi_saklanmayan_eski_kaydin_denemeleri_ilk_kurtarmayi_yavaslatmaz()
        {
            var oyuncu = new Oyuncu(P, Simdi) { SiradakiBolum = 6 };
            oyuncu.Zorluk.BasarisizlikKaydet(6);
            string kayit = OyuncuKaydi.Yaz(oyuncu);
            Assert.That(OyuncuKaydi.Yukle(kayit, P, Simdi).Zorluk.DenemeSayaci(6), Is.EqualTo(1));

            string eski = System.Text.RegularExpressions.Regex.Replace(kayit, "\"siradaki_bolum\"\\s*:\\s*6\\s*,", string.Empty);
            Assert.That(eski, Is.Not.EqualTo(kayit));
            Assert.That(OyuncuKaydi.Yukle(eski, P, Simdi).Zorluk.DenemeSayaci(6), Is.EqualTo(0));
        }

        private static IEnumerable<int> Dosyalar => Enumerable.Range(1, 5);

        [TestCaseSource(nameof(Dosyalar))]
        [Property("GDD", "10.2.1, 10.2.9")]
        public void Uygulamayla_gelen_kurtarma_bolumu_gecerlidir_ve_her_dizilimde_kazanilir(int no)
        {
            string metin = ProjeDosyalari.Oku("veri", "kurtarma", $"kurtarma_{no:000}.json");
            Assert.That(metin, Is.EqualTo(ProjeDosyalari.Oku("Unity", "Assets", "StreamingAssets", "CatRoyal", "veri", "kurtarma", $"kurtarma_{no:000}.json")));
            var veri = BolumYukleyici.JsondanOku(metin, P);
            Assert.That(veri.Kimlik, Is.EqualTo(no));
            Assert.That(veri.Tehlike!.Sahne, Is.EqualTo(KurtarmaSahneleri.Adlar[no - 1]), "Sahne, takvimdeki temanın sahnesidir.");
            Assert.That(BolumDogrulayici.Dogrula(veri, P, BolumRolu.Kurtarma), Is.Empty);

            for (ulong tohum = 1; tohum <= 25; tohum++)
            {
                var oturum = BolumKurucu.Kur(veri, AkBayraklari.Varsayilan, P, tohum, new List<Olay>());
                int hamle = 0;
                for (; hamle < 120 && oturum.Durum == BolumDurumu.Oynaniyor; hamle++)
                {
                    var secilen = HedefIpucusu.Bul(oturum);
                    Assert.That(secilen, Is.Not.Null, $"tohum {tohum}: oynanacak hamle kalmadı.");
                    var h = secilen!.Value;
                    var sonuc = h.Tur == OlasiHamleTuru.OzelTasDokunma
                        ? oturum.Dokun(h.Cikilan, new List<Olay>())
                        : oturum.Kaydir(h.Cikilan, h.Gidilen, new List<Olay>());
                    Assert.That(sonuc, Is.EqualTo(HamleSonucu.Gecerli), $"tohum {tohum}: ipucu geçersiz hamle gösterdi.");
                }

                Assert.That(oturum.Durum, Is.EqualTo(BolumDurumu.Kazanildi), $"tohum {tohum}: {hamle} hamlede kazanılamadı.");
            }
        }
    }
}
