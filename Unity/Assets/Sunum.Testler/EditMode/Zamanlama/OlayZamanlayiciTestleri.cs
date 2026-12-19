using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatRoyal.Cekirdek;
using CatRoyal.Cekirdek.Hamle;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Rastgelelik;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Zamanlama;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler.Zamanlama
{
    /// <summary>
    /// S1-26 kabulü: plandaki 9 parametrenin her biri değişince ilgili bekleme değişir. Olay listeleri çekirdeğin
    /// ürettiği biçimde elle kurulur; bir test de olayları gerçek çekirdekten alır.
    /// </summary>
    public class OlayZamanlayiciTestleri
    {
        private const double Pay = 1e-9;

        private static ParametreTablosu _tablo;

        private static ParametreTablosu Tablo =>
            _tablo ??= ParametreTablosu.CsvdenOku(File.ReadAllText(
                Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "parametreler.csv"))));

        private static OlayZamanlayici Zamanlayici(string ad = null, double deger = 0) =>
            new OlayZamanlayici(new ParametreTablosuKaynagi(ad == null ? Tablo : Tablo.Degistir(ad, deger)));

        private static Konum H(int satir, int sutun) => new Konum(satir, sutun);

        /// <summary>İki olayın başlangıçları arasındaki süre.</summary>
        private static double Ara(ZamanCizelgesi cizelge, int once, int sonra) =>
            cizelge[sonra].Baslangic - cizelge[once].Baslangic;

        /// <summary>
        /// Parametre iki değerde denenir; her birinde ölçülen bekleme parametreye eşit olmalı, yani değişmeli.
        /// </summary>
        private static void BeklemeParametreyiIzler(
            string ad, double birinci, double ikinci, Func<OlayZamanlayici, double> olc, Func<double, double> beklenen = null)
        {
            beklenen ??= d => d;
            double a = olc(Zamanlayici(ad, birinci));
            double b = olc(Zamanlayici(ad, ikinci));
            Assert.That(a, Is.EqualTo(beklenen(birinci)).Within(Pay), $"{ad} = {birinci}");
            Assert.That(b, Is.EqualTo(beklenen(ikinci)).Within(Pay), $"{ad} = {ikinci}");
            Assert.That(a, Is.Not.EqualTo(b).Within(Pay), $"{ad} değişince bekleme değişmeli.");
        }

        // ------------------------------------------------------------------ Parametreler

        [Test]
        public void Zamanlayici_16_sunum_parametresinin_hepsini_okur()
        {
            var okunan = new HashSet<string>();
            var kaynak = new KaydedenKaynak(new ParametreTablosuKaynagi(Tablo), okunan);
            var zamanlayici = new OlayZamanlayici(kaynak);

            Assert.That(SunumParametreAdlari.Hepsi.Count, Is.EqualTo(16));
            Assert.That(okunan, Is.EquivalentTo(SunumParametreAdlari.Hepsi));
            Assert.That(SunumParametreAdlari.Hepsi.All(Tablo.Var), Is.True, "Hepsi parametreler.csv'de.");
            Assert.That(zamanlayici.Sureler.CizgiAdimi, Is.EqualTo(1 / Tablo.Sayi("sunum_cizgi_ilerleme_hizi")).Within(Pay));
            Assert.That(zamanlayici.Sureler.IpucuBeklemeSuresi, Is.EqualTo(Tablo.Sayi("sunum_ipucu_bekleme_suresi")).Within(Pay));
        }

        private sealed class KaydedenKaynak : ISunumParametreKaynagi
        {
            private readonly ISunumParametreKaynagi _ic;
            private readonly HashSet<string> _okunan;

            public KaydedenKaynak(ISunumParametreKaynagi ic, HashSet<string> okunan)
            {
                _ic = ic;
                _okunan = okunan;
            }

            public double Sayi(string ad)
            {
                _okunan.Add(ad);
                return _ic.Sayi(ad);
            }
        }

        // ------------------------------------------------------------------ 1. Bomba başlangıç gecikmesi

        private static List<Olay> BombaOlaylari()
        {
            var tahta = new Tahta(9, 9);
            var bomba = tahta.OzelTasUret(TasTuru.Bomba);
            var merkez = H(5, 5);
            return new List<Olay>
            {
                new OzelTasEtkinlesti(merkez, bomba, Tetik.Dokunma, 0),
                new HucreVuruldu(merkez, VurusTuru.Bomba, 0),
                new HucreVuruldu(H(4, 4), VurusTuru.Bomba, 1),
                new HucreVuruldu(H(4, 5), VurusTuru.Bomba, 1),
                new HucreVuruldu(H(3, 3), VurusTuru.Bomba, 2),
                new HucreVuruldu(H(3, 4), VurusTuru.Bomba, 2),
            };
        }

        [Test]
        public void Bomba_baslangic_gecikmesi_ilk_halkadan_onceki_beklemedir()
        {
            BeklemeParametreyiIzler(
                SunumParametreAdlari.BombaBaslangicGecikmesi, 0.08, 0.25,
                z => Ara(z.Hesapla(BombaOlaylari()), 0, 2));
        }

        [Test]
        public void Bomba_halka_arasi_sonraki_halkalarin_beklemesidir()
        {
            BeklemeParametreyiIzler(
                SunumParametreAdlari.BombaHalkaArasi, 0.03, 0.09,
                z => Ara(z.Hesapla(BombaOlaylari()), 2, 4));
        }

        [Test]
        public void Gercek_cekirdekte_dokunulan_bombanin_ilk_halkasi_baslangic_gecikmesi_kadar_sonra_patlar()
        {
            var olaylar = DokunulanBombaOlaylari();
            int etkinlesme = olaylar.FindIndex(o => o is OzelTasEtkinlesti e && e.Tas.Tur == TasTuru.Bomba);
            long adim = ((AdimliOlay)olaylar[etkinlesme]).Adim;
            int ilkHalka = olaylar.FindIndex(o => o is HucreVuruldu v && v.Adim == adim + 1);
            int ikinciHalka = olaylar.FindIndex(o => o is HucreVuruldu v && v.Adim == adim + 2);
            Assert.That(ilkHalka, Is.GreaterThan(etkinlesme));
            Assert.That(ikinciHalka, Is.GreaterThan(ilkHalka));

            BeklemeParametreyiIzler(
                SunumParametreAdlari.BombaBaslangicGecikmesi, 0.08, 0.2,
                z => Ara(z.Hesapla(olaylar), etkinlesme, ilkHalka));

            var cizelge = Zamanlayici().Hesapla(olaylar);
            Assert.That(Ara(cizelge, ilkHalka, ikinciHalka), Is.EqualTo(Zamanlayici().Sureler.BombaHalkaArasi).Within(Pay));
            for (int i = 1; i < cizelge.Adet; i++)
            {
                Assert.That(cizelge[i].Baslangic, Is.GreaterThanOrEqualTo(cizelge[i - 1].Baslangic), "Liste sırası korunur.");
            }
        }

        /// <summary>7×7 eşleşmesiz tahtanın ortasındaki bombaya dokunulur; yalnız patlama adımı.</summary>
        private static List<Olay> DokunulanBombaOlaylari()
        {
            var tahta = new Tahta(7, 7);
            for (int s = 1; s <= 7; s++)
            {
                for (int t = 1; t <= 7; t++)
                {
                    tahta[s, t].Tas = tahta.NormalTasUret((s + (2 * t)) % 4);
                }
            }

            tahta[4, 4].Tas = tahta.OzelTasUret(TasTuru.Bomba);
            var baglam = new OyunBaglami(tahta, AkBayraklari.Varsayilan, Tablo, new TohumluRastgele(1));
            var olaylar = new List<Olay>();
            HamleIsleyici.Dokun(baglam, H(4, 4), olaylar, HamleKapsami.YalnizPatlama);
            return olaylar;
        }

        // ------------------------------------------------------------------ 2. Ardışık ışın aralığı

        [Test]
        public void Renk_isin_araligi_ardisik_iki_isin_arasidir()
        {
            var tahta = new Tahta(9, 9);
            var kure = tahta.OzelTasUret(TasTuru.RenkKuresi);
            var k = H(5, 5);
            var olaylar = new List<Olay>
            {
                new OzelTasEtkinlesti(k, kure, Tetik.Dokunma, 0),
                new RenkSecildi(k, 2, 3, 0, kure),
                new IsinGonderildi(k, H(1, 1), 1),
                new HucreVuruldu(H(1, 1), VurusTuru.RenkIsini, 1),
                new IsinGonderildi(k, H(2, 7), 2),
                new HucreVuruldu(H(2, 7), VurusTuru.RenkIsini, 2),
                new IsinGonderildi(k, H(9, 3), 3),
            };

            BeklemeParametreyiIzler(SunumParametreAdlari.RenkIsinAraligi, 0.04, 0.09, z => Ara(z.Hesapla(olaylar), 2, 4));
            BeklemeParametreyiIzler(SunumParametreAdlari.RenkIsinAraligi, 0.04, 0.09, z => Ara(z.Hesapla(olaylar), 4, 6));
        }

        // ------------------------------------------------------------------ 3. Küre tetik beklemesi

        [Test]
        public void Zincirle_vurulan_kure_tetik_beklemesi_bitmeden_rengini_secmez()
        {
            // AK-09 A: küre bir çizgiyle vurulur, dalga biter, tahta durulur (düşme), sonra küre rengini seçer.
            var tahta = new Tahta(9, 9);
            var kure = tahta.OzelTasUret(TasTuru.RenkKuresi);
            var dusen = tahta.NormalTasUret(1);
            var olaylar = new List<Olay>
            {
                new HucreVuruldu(H(5, 4), VurusTuru.Cizgi, 3),
                new RenkKuresiTetiklendi(H(5, 4), kure, 3),
                new TasDustu(dusen, H(1, 1), H(2, 1), 0, 1),
                new RenkSecildi(H(5, 4), 2, 4, 10, kure),
                new IsinGonderildi(H(5, 4), H(1, 1), 11),
            };

            BeklemeParametreyiIzler(
                SunumParametreAdlari.RenkKuresiTetikBeklemesi, 0.3, 0.8,
                z => Ara(z.Hesapla(olaylar), 1, 3));

            var cizelge = Zamanlayici(SunumParametreAdlari.RenkKuresiTetikBeklemesi, 0.8).Hesapla(olaylar);
            Assert.That(cizelge[1].Sure, Is.EqualTo(0.8).Within(Pay), "Bekleme animasyonunun süresi.");
            Assert.That(cizelge[2].Baslangic, Is.LessThan(cizelge[1].Bitis), "Düşme küreyi beklemez.");
        }

        [Test]
        public void Tetik_beklemesi_baska_kureyi_geciktirmez()
        {
            var tahta = new Tahta(9, 9);
            var vurulan = tahta.OzelTasUret(TasTuru.RenkKuresi);
            var baska = tahta.OzelTasUret(TasTuru.RenkKuresi);
            var olaylar = new List<Olay>
            {
                new RenkKuresiTetiklendi(H(5, 4), vurulan, 0),
                new RenkSecildi(H(2, 2), 1, 1, 1, baska),
            };

            var cizelge = Zamanlayici(SunumParametreAdlari.RenkKuresiTetikBeklemesi, 0.8).Hesapla(olaylar);
            Assert.That(Ara(cizelge, 0, 1), Is.EqualTo(Zamanlayici().Sureler.CizgiAdimi).Within(Pay));
        }

        // ------------------------------------------------------------------ 4. Çift renk geçişi

        [Test]
        public void Cift_renk_gecis_suresi_ikinci_renkten_sonraki_adimi_bekletir()
        {
            var tahta = new Tahta(9, 9);
            var kure = tahta.OzelTasUret(TasTuru.RenkKuresi);
            var k = H(5, 5);
            var olaylar = new List<Olay>
            {
                new RenkSecildi(k, 0, 1, 0, kure, 1),
                new IsinGonderildi(k, H(1, 1), 1),
                new RenkSecildi(k, 1, 1, 2, kure, 2),
                new IsinGonderildi(k, H(9, 9), 3),
                new RenkKuresiTukendi(k, kure, 4),
            };

            BeklemeParametreyiIzler(SunumParametreAdlari.CiftRenkGecisSuresi, 1.0, 0.5, z => Ara(z.Hesapla(olaylar), 2, 3));

            var cizelge = Zamanlayici(SunumParametreAdlari.CiftRenkGecisSuresi, 0.5).Hesapla(olaylar);
            Assert.That(cizelge[2].Sure, Is.EqualTo(0.5).Within(Pay));
            Assert.That(Ara(cizelge, 0, 1), Is.EqualTo(Zamanlayici().Sureler.CizgiAdimi).Within(Pay), "İlk renkte geçiş yok.");
        }

        // ------------------------------------------------------------------ 5. Küre + çizgi

        [Test]
        public void Renk_cizgi_patlama_arasi_donusen_cizgilerin_sirayla_etkinlesme_araligidir()
        {
            var tahta = new Tahta(9, 9);
            var m = H(5, 5);
            var c1 = tahta.OzelTasUret(TasTuru.Cizgi, Yon.Yatay);
            var c2 = tahta.OzelTasUret(TasTuru.Cizgi, Yon.Dikey);
            var olaylar = new List<Olay>
            {
                new KombinasyonCalisti(KombinasyonTuru.KureCizgi, m, 0),
                new RenkSecildi(m, 0, 2, 0),
                new TasDonustu(H(2, 2), tahta.NormalTasUret(0), c1, 0),
                new TasDonustu(H(7, 3), tahta.NormalTasUret(0), c2, 0),
                new OzelTasEtkinlesti(H(2, 2), c1, Tetik.Donusum, 1),
                new HucreVuruldu(H(2, 2), VurusTuru.Cizgi, 1),
                new OzelTasEtkinlesti(H(7, 3), c2, Tetik.Donusum, 2),
                new HucreVuruldu(H(7, 3), VurusTuru.Cizgi, 2),
                new HucreVuruldu(H(2, 1), VurusTuru.Cizgi, 2),
            };

            BeklemeParametreyiIzler(SunumParametreAdlari.RenkCizgiPatlamaArasi, 0.12, 0.3, z => Ara(z.Hesapla(olaylar), 4, 6));
        }

        // ------------------------------------------------------------------ 6. Küre + bomba

        [Test]
        public void Renk_bomba_beklemesi_donusumden_patlamaya_kadar_gecen_suredir()
        {
            var tahta = new Tahta(9, 9);
            var m = H(5, 5);
            var b1 = tahta.OzelTasUret(TasTuru.Bomba);
            var b2 = tahta.OzelTasUret(TasTuru.Bomba);
            var olaylar = new List<Olay>
            {
                new KombinasyonCalisti(KombinasyonTuru.KureBomba, m, 0),
                new RenkSecildi(m, 0, 2, 0),
                new TasDonustu(H(2, 2), tahta.NormalTasUret(0), b1, 0),
                new TasDonustu(H(7, 7), tahta.NormalTasUret(0), b2, 0),
                new OzelTasEtkinlesti(H(2, 2), b1, Tetik.Donusum, 1),
                new HucreVuruldu(H(2, 2), VurusTuru.Bomba, 1),
                new OzelTasEtkinlesti(H(7, 7), b2, Tetik.Donusum, 1),
                new HucreVuruldu(H(7, 7), VurusTuru.Bomba, 1),
                new HucreVuruldu(H(1, 1), VurusTuru.Bomba, 2),
                new HucreVuruldu(H(6, 6), VurusTuru.Bomba, 2),
            };

            BeklemeParametreyiIzler(SunumParametreAdlari.RenkBombaBeklemesi, 0.4, 0.9, z => Ara(z.Hesapla(olaylar), 0, 4));

            // Dönüşen bombalar da kendi halkalarına başlangıç gecikmesiyle geçer.
            var z0 = Zamanlayici();
            Assert.That(Ara(z0.Hesapla(olaylar), 4, 8), Is.EqualTo(z0.Sureler.BombaBaslangicGecikmesi).Within(Pay));
        }

        // ------------------------------------------------------------------ 7. Küre + güdümlü

        [Test]
        public void Renk_gudumlu_kalkis_arasi_ardisik_iki_kalkis_arasidir()
        {
            var tahta = new Tahta(9, 9);
            var g1 = tahta.OzelTasUret(TasTuru.Gudumlu);
            var g2 = tahta.OzelTasUret(TasTuru.Gudumlu);
            var olaylar = new List<Olay>
            {
                new KombinasyonCalisti(KombinasyonTuru.KureGudumlu, H(5, 5), 0),
                new OzelTasEtkinlesti(H(2, 2), g1, Tetik.Donusum, 1),
                new GudumluKalkti(H(2, 2), H(9, 9), GudumluYuku.Yok, 1),
                new OzelTasEtkinlesti(H(3, 6), g2, Tetik.Donusum, 2),
                new GudumluKalkti(H(3, 6), H(8, 1), GudumluYuku.Yok, 2),
                new GudumluIndi(H(2, 2), H(9, 9), GudumluYuku.Yok, 2),
                new HucreVuruldu(H(9, 9), VurusTuru.Gudumlu, 2),
                new GudumluIndi(H(3, 6), H(8, 1), GudumluYuku.Yok, 3),
                new HucreVuruldu(H(8, 1), VurusTuru.Gudumlu, 3),
            };

            // Uçuş süresi kapalıyken kalkış arası ölçülür (açıkken ikisinin büyüğü geçerli; aşağıda).
            var ucussuz = Tablo.Degistir(SunumParametreAdlari.GudumluUcusSuresi, 0);
            OlayZamanlayici Z(double kalkisArasi) => new OlayZamanlayici(new ParametreTablosuKaynagi(
                ucussuz.Degistir(SunumParametreAdlari.RenkGudumluKalkisArasi, kalkisArasi)));
            Assert.That(Ara(Z(0.05).Hesapla(olaylar), 2, 4), Is.EqualTo(0.05).Within(Pay));
            Assert.That(Ara(Z(0.15).Hesapla(olaylar), 2, 4), Is.EqualTo(0.15).Within(Pay));

            // Uçuş inişe kadar sürer.
            var cizelge = Z(0.15).Hesapla(olaylar);
            Assert.That(cizelge[2].Bitis, Is.EqualTo(cizelge[5].Baslangic).Within(Pay));
            Assert.That(cizelge[4].Bitis, Is.EqualTo(cizelge[7].Baslangic).Within(Pay));

            // Oyundaki değerlerle: iniş aynı adımdaki sonraki kalkışı da bekletir; aralık ikisinin büyüğüdür.
            var oyun = Zamanlayici();
            Assert.That(Ara(oyun.Hesapla(olaylar), 2, 4),
                Is.EqualTo(Math.Max(oyun.Sureler.GudumluUcusSuresi, oyun.Sureler.RenkGudumluKalkisArasi)).Within(Pay));
        }

        [Test]
        public void Gudumlu_ucus_suresi_kalkistan_inise_kadardir()
        {
            var tahta = new Tahta(9, 9);
            var g = tahta.OzelTasUret(TasTuru.Gudumlu);
            var olaylar = new List<Olay>
            {
                new OzelTasEtkinlesti(H(5, 5), g, Tetik.Dokunma, 0),
                new HucreVuruldu(H(5, 5), VurusTuru.Gudumlu, 0),
                new GudumluKalkti(H(5, 5), H(1, 1), GudumluYuku.Yok, 0),
                new GudumluIndi(H(5, 5), H(1, 1), GudumluYuku.Yok, 1),
                new HucreVuruldu(H(1, 1), VurusTuru.Gudumlu, 1),
            };

            BeklemeParametreyiIzler(SunumParametreAdlari.GudumluUcusSuresi, 0.2, 0.4, z => Ara(z.Hesapla(olaylar), 2, 3));
            var cizelge = Zamanlayici().Hesapla(olaylar);
            Assert.That(cizelge[2].Bitis, Is.EqualTo(cizelge[3].Baslangic).Within(Pay), "Uçuş inişe kadar sürer.");
        }

        [Test]
        public void Inis_esnemesi_parametre_tablosundan_okunur()
        {
            var z = new OlayZamanlayici(new ParametreTablosuKaynagi(Tablo
                .Degistir(SunumParametreAdlari.DusmeEsnemeSuresi, 0.15)
                .Degistir(SunumParametreAdlari.DusmeEsnemeGenligi, 0.2)));
            Assert.That(z.SabitSureler.InisEsnemesi, Is.EqualTo(0.15).Within(Pay));
            Assert.That(z.SabitSureler.InisEsnemeGenligi, Is.EqualTo(0.2).Within(Pay));
        }

        // ------------------------------------------------------------------ 8. Tahta temizleme

        [Test]
        public void Tahta_temizleme_halka_arasi_kure_kure_halkalari_arasidir()
        {
            var m = H(5, 5);
            var olaylar = new List<Olay>
            {
                new KombinasyonCalisti(KombinasyonTuru.KureKure, m, 0),
                new HucreVuruldu(m, VurusTuru.TahtaTemizleme, 0),
                new HucreVuruldu(H(4, 4), VurusTuru.TahtaTemizleme, 1),
                new HucreVuruldu(H(6, 6), VurusTuru.TahtaTemizleme, 1),
                new HucreVuruldu(H(3, 3), VurusTuru.TahtaTemizleme, 2),
            };

            BeklemeParametreyiIzler(SunumParametreAdlari.TahtaTemizlemeHalkaArasi, 0.06, 0.15, z => Ara(z.Hesapla(olaylar), 1, 2));
            BeklemeParametreyiIzler(SunumParametreAdlari.TahtaTemizlemeHalkaArasi, 0.06, 0.15, z => Ara(z.Hesapla(olaylar), 2, 4));
        }

        // ------------------------------------------------------------------ 9. Düşme ivmesi ve azami hız

        private static List<Olay> DusmeOlaylari(out Tas uzun, out Tas kisa)
        {
            var tahta = new Tahta(9, 9);
            uzun = tahta.NormalTasUret(0);
            kisa = tahta.NormalTasUret(1);
            return new List<Olay>
            {
                new TasDustu(uzun, H(1, 1), H(9, 1), 20, 28),
                new TasDustu(kisa, H(7, 2), H(8, 2), 20, 21),
            };
        }

        [Test]
        public void Dusme_ivmesi_dusme_suresini_degistirir()
        {
            // Bir hücre, azami hıza varmadan alınır: süre = kök(2 / ivme).
            BeklemeParametreyiIzler(
                SunumParametreAdlari.DusmeIvmesi, 40, 20,
                z => z.Hesapla(DusmeOlaylari(out _, out _))[1].Sure,
                ivme => Math.Sqrt(2 / ivme));

            var hizli = Zamanlayici(SunumParametreAdlari.DusmeIvmesi, 80).Hesapla(DusmeOlaylari(out _, out _));
            var yavas = Zamanlayici(SunumParametreAdlari.DusmeIvmesi, 20).Hesapla(DusmeOlaylari(out _, out _));
            Assert.That(hizli[0].Sure, Is.LessThan(yavas[0].Sure));
            Assert.That(hizli.ToplamSure, Is.LessThan(yavas.ToplamSure));
        }

        [Test]
        public void Dusme_azami_hizi_uzun_dusmenin_suresini_degistirir_ve_asilmaz()
        {
            var z = Zamanlayici();
            var s = z.Sureler;

            // 8 hücre azami hıza ulaştıktan sonra sabit hızla biter.
            double Beklenen(double hiz) =>
                (hiz / s.DusmeIvmesi) + ((8 - (hiz * hiz / (2 * s.DusmeIvmesi))) / hiz);
            BeklemeParametreyiIzler(
                SunumParametreAdlari.DusmeAzamiHizi, 15, 8,
                zz => zz.Hesapla(DusmeOlaylari(out _, out _))[0].Sure,
                Beklenen);

            for (double t = 0; t < 2; t += 0.01)
            {
                Assert.That(s.DusmeHizi(t), Is.LessThanOrEqualTo(s.DusmeAzamiHizi + Pay));
                double ileri = s.DusmeMesafesi(t + 0.01) - s.DusmeMesafesi(t);
                Assert.That(ileri / 0.01, Is.LessThanOrEqualTo(s.DusmeAzamiHizi + 1e-6), "Ortalama hız sınırı aşmaz.");
            }

            Assert.That(s.DusmeMesafesi(s.DusmeSuresi(5.5)), Is.EqualTo(5.5).Within(1e-9));
        }

        [Test]
        public void Uzun_dusen_tas_kisa_dusenden_sonra_iner()
        {
            var cizelge = Zamanlayici().Hesapla(DusmeOlaylari(out _, out _));
            Assert.That(cizelge[0].Baslangic, Is.EqualTo(cizelge[1].Baslangic), "Aynı güncellemede birlikte başlarlar.");
            Assert.That(cizelge[0].Mesafe, Is.EqualTo(8));
            Assert.That(cizelge[1].Mesafe, Is.EqualTo(1));
            Assert.That(cizelge[0].Bitis, Is.GreaterThan(cizelge[1].Bitis));
            var sabit = Zamanlayici().SabitSureler;
            Assert.That(
                cizelge.ToplamSure,
                Is.EqualTo(cizelge[0].Bitis + Math.Max(sabit.Bitis, sabit.InisEsnemesi)).Within(Pay),
                "Oynatma son oturan taşın iniş esnemesi bitmeden bitmez (S1-28).");
        }

        [Test]
        public void Giristen_cikan_taslar_kuyrukta_ust_uste_birlikte_iner_sonraki_guncelleme_oturunca_baslar()
        {
            var tahta = new Tahta(9, 9);
            var a = tahta.NormalTasUret(0);
            var b = tahta.NormalTasUret(1);
            var c = tahta.NormalTasUret(2);
            var d = tahta.NormalTasUret(3);
            var olaylar = new List<Olay>
            {
                new TasDustu(a, H(1, 1), H(3, 1), 5, 7),
                new TasGirdi(b, H(1, 1), H(2, 1), 6, 7),
                new TasGirdi(c, H(1, 1), H(1, 1), 7, 7),
                new TasCaprazKaydi(d, H(4, 2), H(5, 3), 6),
                new TasDustu(c, H(1, 1), H(2, 1), 7, 8),
            };

            var cizelge = Zamanlayici().Hesapla(olaylar);
            Assert.That(cizelge.Olaylar.Take(4).Select(o => o.Baslangic).Distinct().Count(), Is.EqualTo(1));
            Assert.That(cizelge.Olaylar.Take(4).Select(o => o.Mesafe), Is.EqualTo(new double[] { 2, 2, 2, 1 }));
            Assert.That(cizelge[0].Bitis, Is.EqualTo(cizelge[2].Bitis).Within(Pay), "Sütun bir bütün olarak iner.");
            Assert.That(
                cizelge[4].Baslangic,
                Is.EqualTo(cizelge.Olaylar.Take(4).Max(o => o.Bitis)).Within(Pay),
                "Sonraki güncelleme öncekiler oturunca başlar.");
            Assert.That(cizelge[4].Mesafe, Is.EqualTo(1));
        }

        // ------------------------------------------------------------------ Genel

        [Test]
        public void Adimsiz_olaylar_sirayla_oynar_ve_adimlar_ardindan_baslar()
        {
            var tahta = new Tahta(9, 9);
            var z = Zamanlayici();
            var olaylar = new List<Olay>
            {
                new TaslarYerDegistirdi(H(1, 1), H(1, 2)),
                new HamleSayaciDegisti(19, 1),
                new OzelTasEtkinlesti(H(1, 2), tahta.OzelTasUret(TasTuru.Cizgi, Yon.Yatay), Tetik.Kaydirma, 0),
                new HucreVuruldu(H(1, 2), VurusTuru.Cizgi, 0),
                new HucreVuruldu(H(1, 3), VurusTuru.Cizgi, 1),
                new OgeToplandi(H(9, 9), tahta.NormalTasUret(2)),
            };

            var cizelge = z.Hesapla(olaylar);
            Assert.That(cizelge[1].Baslangic, Is.EqualTo(z.SabitSureler.YerDegistirme).Within(Pay));
            Assert.That(cizelge[1].Sure, Is.EqualTo(0));
            Assert.That(cizelge[2].Baslangic, Is.EqualTo(z.SabitSureler.YerDegistirme).Within(Pay));
            Assert.That(Ara(cizelge, 3, 4), Is.EqualTo(z.Sureler.CizgiAdimi).Within(Pay), "Çizgi kanadı.");
            Assert.That(cizelge[5].Baslangic, Is.EqualTo(cizelge[4].Baslangic + z.Sureler.CizgiAdimi).Within(Pay));
            Assert.That(
                cizelge.ToplamSure,
                Is.EqualTo(cizelge[5].Bitis + z.SabitSureler.Bitis).Within(Pay));
        }
    }
}
