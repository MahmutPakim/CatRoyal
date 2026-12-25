using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Dinamik;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Sunucu;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using NUnit.Framework;

namespace CatRoyal.Sunum.Testler.Icerik
{
    /// <summary>
    /// S1-30, S1-31: bölüm kitaplığına dayanan kaynak. Paket çalışma anında örnek bölümlerden kurulur
    /// (<see cref="DenemePaketi"/>); dosya yazılmaz, veri/bolumler değişmez.
    /// </summary>
    public class PaketBolumKaynagiTestleri
    {
        private static readonly DateTime Simdi = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

        private OyunVerisi _veri;
        private ParametreTablosu P => _veri.Parametreler;
        private IReadOnlyList<string> _ornekler;
        private Oyuncu _oyuncu;
        private ZorlukEtiketTablosu _etiketler;
        private BolumKitapligi _kitaplik;
        private PaketBolumKaynagi _kaynak;
        private int _degisti;

        [SetUp]
        public void Kur()
        {
            _veri = OyunVerisi.Yukle();
            _ornekler = _veri.BolumMetinleri();
            _oyuncu = new Oyuncu(P, Simdi);
            _etiketler = new ZorlukEtiketTablosu();
            _kaynak = Kaynak();
        }

        private PaketBolumKaynagi Kaynak(Func<int, bool> temaPaketiVar = null, bool yerlesikKurtarma = false)
        {
            _kitaplik = new BolumKitapligi(P);
            var kaynak = new PaketBolumKaynagi(
                _kitaplik,
                () => _oyuncu,
                _etiketler,
                P,
                new YerlesikBolumKaynagi(_veri, () => _oyuncu, _etiketler),
                temaPaketiVar,
                yerlesikKurtarma ? _veri.KurtarmaOku : (Func<int, BolumVerisi>)null);
            _degisti = 0;
            kaynak.Degisti += () => _degisti++;
            return kaynak;
        }

        private int IlkKurtarma => P.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);

        private BolumTanimi Bolum(int enYuksek)
        {
            _oyuncu.EnYuksekBolum = enYuksek;
            return _kaynak.SiradakiBolum();
        }

        // ------------------------------------------------------------------ S1-30

        [Test]
        public void Paket_yokken_bolum_ilerlemeden_gelir_ve_ornekler_kurtarmayi_atlayarak_doner()
        {
            Assert.That(_kaynak.PaketVar, Is.False);
            Assert.That(_kaynak.SiradakiBolum().Numara, Is.EqualTo(1));

            _oyuncu.EnYuksekBolum = 500;
            Assert.That(_kaynak.SiradakiBolum().Numara, Is.EqualTo(1), "Kapıları açmak bölüm sırasını bozmaz.");

            // 1–5 örneklerin ilk beşi, 6 kurtarma, 7 altıncı örnek, 8 yeniden ilk örnek.
            var ornekler = new List<string>();
            for (int no = 1; no <= 8; no++)
            {
                _oyuncu.SiradakiBolum = no;
                var tanim = _kaynak.SiradakiBolum();
                Assert.That(tanim.Numara, Is.EqualTo(no));
                Assert.That(tanim.Oynanabilir, Is.True);
                bool kurtarma = no == IlkKurtarma;
                Assert.That(tanim.Kurtarma, Is.EqualTo(kurtarma ? KurtarmaBolumuDurumu.KurtarmaBolumu : KurtarmaBolumuDurumu.NormalAkis));
                Assert.That(tanim.Veri.Tehlike != null, Is.EqualTo(kurtarma));
                ornekler.Add(kurtarma ? "k" : tanim.Veri.Kimlik.ToString());
            }

            Assert.That(ornekler, Is.EqualTo(new[] { "1", "2", "3", "4", "5", "k", "6", "1" }));
        }

        [Test]
        public void Uygulamayla_gelen_her_kurtarma_sahnesi_kendi_temasinda_oynanir()
        {
            Assert.That(_veri.KurtarmaDosyalari.Count, Is.EqualTo(KurtarmaSahneleri.Adlar.Count));
            foreach (bool paketli in new[] { false, true })
            {
                _kaynak = Kaynak(yerlesikKurtarma: true);
                if (paketli)
                {
                    var paket = DenemePaketi.Kur(_ornekler, P);
                    paket.KurtarmaBolumleri.Clear();
                    _kaynak.PaketKur(paket);
                }

                foreach (var esleme in new KurtarmaTakvimi(P).Eslemeler(48))
                {
                    _oyuncu.EnYuksekBolum = _oyuncu.SiradakiBolum = esleme.IlerlemeBolumu;
                    var tanim = _kaynak.SiradakiBolum();
                    Assert.That(tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
                    Assert.That(tanim.Veri.Tehlike.Sahne, Is.EqualTo(KurtarmaSahneleri.Adlar[esleme.Tema]));

                    var akis = new BolumAkisi(_oyuncu, _etiketler, tanim.Numara);
                    _kaynak.AkisiHazirla(akis);
                    Assert.That(akis.Kurtarma, Is.True);
                    Assert.That(akis.KurtarmaTekrari, Is.EqualTo(esleme.Tekrar));
                }
            }
        }

        [Test]
        public void Paket_kurulunca_bolum_oyuncunun_ilerlemesinden_secilir()
        {
            Assert.That(_kaynak.PaketKur(DenemePaketi.Kur(_ornekler, P)), Is.True);
            Assert.That(_kaynak.PaketVar, Is.True);
            Assert.That(_degisti, Is.EqualTo(1));

            var tanim = Bolum(7);
            Assert.That(tanim.Numara, Is.EqualTo(7));
            Assert.That(tanim.Erisim, Is.EqualTo(BolumErisimi.Hazir));
            Assert.That(tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.NormalAkis));
            Assert.That(tanim.Veri.Kimlik, Is.EqualTo(7));
            Assert.That(tanim.Oynanabilir, Is.True);
            Assert.That(IcerikMetinleri.Engel(tanim), Is.Null);
        }

        [Test]
        public void Kazaninca_siradaki_bolum_ilerlemeden_gelir()
        {
            // Kolay deneme bölümü: tek renk hedefi, bol hamle. Kazanma çekirdeğin kendi akışıyla olur.
            string kolay = KolayBolum(_ornekler[0]);
            _kaynak.PaketKur(DenemePaketi.Kur(new[] { kolay }, P));

            var tanim = Bolum(3);
            Assert.That(tanim.Numara, Is.EqualTo(3));
            var akis = new BolumAkisi(_oyuncu, _etiketler, tanim.Numara);
            _kaynak.AkisiHazirla(akis);
            var olaylar = new List<Olay>();
            var oturum = akis.Baslat(tanim.Veri, _veri.Bayraklar, 7UL, Simdi, Array.Empty<TakviyeTuru>(), olaylar);
            Assert.That(oturum, Is.Not.Null);

            for (int i = 0; i < 200 && oturum.Durum == BolumDurumu.Oynaniyor; i++)
            {
                var hamle = OlasiHamleBulucu.Bul(oturum.Baglam.Tahta, yalnizIlki: true).First();
                if (hamle.Cikilan.Equals(hamle.Gidilen))
                {
                    oturum.Dokun(hamle.Cikilan, olaylar);
                }
                else
                {
                    oturum.Kaydir(hamle.Cikilan, hamle.Gidilen, olaylar);
                }
            }

            Assert.That(oturum.Durum, Is.EqualTo(BolumDurumu.Kazanildi));
            Assert.That(akis.SonucuIsle(Simdi).Kazanildi, Is.True);
            Assert.That(_oyuncu.EnYuksekBolum, Is.EqualTo(4), "Çekirdek ilerlemeyi artırdı.");

            _kaynak.Ilerle();
            var sonraki = _kaynak.SiradakiBolum();
            Assert.That(sonraki.Numara, Is.EqualTo(4));
            Assert.That(sonraki.Veri.Kimlik, Is.EqualTo(4));
        }

        [Test]
        public void Paket_bitince_yeni_bolumler_yakinda()
        {
            _kaynak.PaketKur(DenemePaketi.Kur(_ornekler, P, sonBolum: 14));

            Assert.That(Bolum(14).Erisim, Is.EqualTo(BolumErisimi.Hazir));

            var tanim = Bolum(15);
            Assert.That(tanim.Numara, Is.EqualTo(15));
            Assert.That(tanim.Erisim, Is.EqualTo(BolumErisimi.Yayimlanmadi));
            Assert.That(tanim.Veri, Is.Null);
            Assert.That(tanim.Oynanabilir, Is.False);
            Assert.That(IcerikMetinleri.Engel(tanim), Is.EqualTo(Metinler.Al("icerik.yeni_bolumler_yakinda")));
        }

        [Test]
        public void Sunucu_yeni_bolum_yayimlayinca_paket_bekleniyor_inince_hazir()
        {
            var sunucu = new YerelSahteSunucu(new AyarliSaat(Simdi));

            // Paket yokken sunucudan inen paket kaynağı paket kipine geçirir.
            sunucu.PaketYayimla(DenemePaketi.Kur(_ornekler, P));
            Assert.That(_kaynak.Esitle(sunucu).Count, Is.EqualTo(1));
            Assert.That(_kaynak.PaketVar, Is.True);
            Assert.That(_degisti, Is.EqualTo(1));
            Assert.That(Bolum(51).Erisim, Is.EqualTo(BolumErisimi.Yayimlanmadi), "Sunucu bildirmediyse kurulu bölümlerin sonu.");

            // Sunucu 60. bölüme kadar yayımladı ama 2. paket henüz inmedi: bölüm iniyor.
            sunucu.Ayarlar.YayimlananEnYuksekBolum = 60;
            Assert.That(_kaynak.Esitle(sunucu), Is.Empty);
            Assert.That(_degisti, Is.EqualTo(2), "Yayımlanan bölüm değişti.");
            var bekleyen = Bolum(51);
            Assert.That(bekleyen.Erisim, Is.EqualTo(BolumErisimi.PaketBekleniyor));
            Assert.That(bekleyen.Veri, Is.Null);
            Assert.That(bekleyen.Oynanabilir, Is.False);
            Assert.That(IcerikMetinleri.Engel(bekleyen), Is.EqualTo(Metinler.Al("icerik.paket_iniyor")));

            // Paket sunucuda ama bağlantı yok: değişen bir şey olmaz.
            sunucu.PaketYayimla(DenemePaketi.Kur(_ornekler, P, paket: 2, sonBolum: 60));
            sunucu.Cevrimdisi = true;
            Assert.That(_kaynak.Esitle(sunucu), Is.Empty);
            Assert.That(Bolum(51).Erisim, Is.EqualTo(BolumErisimi.PaketBekleniyor));

            // Paket indi.
            sunucu.Cevrimdisi = false;
            Assert.That(_kaynak.Esitle(sunucu).Select(k => k.Paket), Is.EqualTo(new[] { 2 }));
            Assert.That(_degisti, Is.EqualTo(3));
            var inen = Bolum(51);
            Assert.That(inen.Erisim, Is.EqualTo(BolumErisimi.Hazir));
            Assert.That(inen.Veri.Kimlik, Is.EqualTo(51));
            Assert.That(Bolum(61).Erisim, Is.EqualTo(BolumErisimi.Yayimlanmadi));
        }

        [Test]
        public void Gelistirici_atlamasi_ilerlemeye_dokunmaz()
        {
            _kaynak.PaketKur(DenemePaketi.Kur(_ornekler, P));
            _oyuncu.EnYuksekBolum = 5;

            _kaynak.GelistiriciAtla(+2);
            Assert.That(_kaynak.SiradakiBolum().Numara, Is.EqualTo(7));
            Assert.That(_oyuncu.EnYuksekBolum, Is.EqualTo(5));
            _kaynak.Ilerle();
            Assert.That(_kaynak.SiradakiBolum().Numara, Is.EqualTo(8), "Seçimle oynanan bölümden sonra seçim ilerler.");

            _kaynak.GelistiriciAtla(-3);
            Assert.That(_kaynak.GelistiriciSecimi, Is.Null, "İlerlemeye eşitlenen seçim bırakılır.");
            Assert.That(_kaynak.SiradakiBolum().Numara, Is.EqualTo(5));
        }

        // ------------------------------------------------------------------ S1-31

        [Test]
        public void Ilk_kurtarma_bolumu_ilerleme_bolumunde_acilir()
        {
            _kaynak.PaketKur(DenemePaketi.Kur(_ornekler, P));
            Assert.That(Bolum(IlkKurtarma - 1).Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.NormalAkis));

            var tanim = Bolum(IlkKurtarma);
            Assert.That(tanim.Numara, Is.EqualTo(IlkKurtarma), "Numara ilerleme bölümüdür.");
            Assert.That(tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
            Assert.That(tanim.Veri.Kimlik, Is.EqualTo(1), "Oynanan, 1. kurtarma bölümünün dosyası.");
            Assert.That(tanim.MiniOyun, Is.Null);
            Assert.That(tanim.Oynanabilir, Is.True);
            Assert.That(IcerikMetinleri.Tur(tanim), Is.EqualTo(Metinler.Al("icerik.kurtarma_bolumu")));

            var akis = new BolumAkisi(_oyuncu, _etiketler, tanim.Numara);
            _kaynak.AkisiHazirla(akis);
            Assert.That(akis.Kurtarma, Is.True);
            Assert.That(akis.KayiptaCanDusmez, Is.True);

            Assert.That(Bolum(IlkKurtarma + 1).Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.NormalAkis));
        }

        [Test]
        public void Kurtarma_bolumunde_kayipta_can_dusmez_ve_ayni_bolum_tekrarlanir()
        {
            _kaynak.PaketKur(DenemePaketi.Kur(_ornekler, P));

            // Karşılaştırma: olağan bölümde çıkış bir can düşürür (GDD 9.1.3).
            int can = _oyuncu.Can.Mevcut(Simdi);
            var olagan = BaslatVeCik(IlkKurtarma - 1);
            Assert.That(olagan.CanDustu, Is.True);
            Assert.That(_oyuncu.Can.Mevcut(Simdi), Is.EqualTo(can - 1));

            can = _oyuncu.Can.Mevcut(Simdi);
            var kurtarma = BaslatVeCik(IlkKurtarma);
            Assert.That(kurtarma.Kaybedildi, Is.True);
            Assert.That(kurtarma.CanDustu, Is.False);
            Assert.That(_oyuncu.Can.Mevcut(Simdi), Is.EqualTo(can), "GDD 10.2.8: kurtarma bölümünde can düşmez.");

            _kaynak.Ilerle();
            var tekrar = _kaynak.SiradakiBolum();
            Assert.That(tekrar.Numara, Is.EqualTo(IlkKurtarma));
            Assert.That(tekrar.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
        }

        private BolumSonucu BaslatVeCik(int bolum)
        {
            var tanim = Bolum(bolum);
            var akis = new BolumAkisi(_oyuncu, _etiketler, tanim.Numara);
            _kaynak.AkisiHazirla(akis);
            Assert.That(akis.Baslat(tanim.Veri, _veri.Bayraklar, 1UL, Simdi, Array.Empty<TakviyeTuru>(), new List<Olay>()), Is.Not.Null);
            return akis.SonucuIsle(Simdi, cikildi: true);
        }

        [Test]
        public void Tema_paketi_yoksa_yedek_bolum_olagan_bolum_gibi_oynanir()
        {
            var ikinci = new KurtarmaTakvimi(P).Eslemeler(50).ElementAt(1);
            Assert.That(ikinci.AnaTema, Is.False, "İkinci kurtarma bölümü dönüşümlü temada.");
            _kaynak.PaketKur(DenemePaketi.Kur(_ornekler, P));

            var tanim = Bolum(ikinci.IlerlemeBolumu);
            Assert.That(tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.YedekBolum));
            Assert.That(tanim.Veri.Kimlik, Is.EqualTo(ikinci.IlerlemeBolumu), "Yedek, ilerleme bölümünün olağan dosyası.");
            var akis = new BolumAkisi(_oyuncu, _etiketler, tanim.Numara);
            _kaynak.AkisiHazirla(akis);
            Assert.That(akis.Kurtarma, Is.False, "Yedek bölümde olağan ödül ve can kuralı.");

            // Tema paketi indirilmiş olsaydı kurtarma bölümü oynanırdı.
            _kaynak = Kaynak(temaPaketiVar: _ => true);
            _kaynak.PaketKur(DenemePaketi.Kur(_ornekler, P));
            var temali = Bolum(ikinci.IlerlemeBolumu);
            Assert.That(temali.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
            Assert.That(temali.Veri.Kimlik, Is.EqualTo(ikinci.KurtarmaNo));
        }

        [Test]
        public void Kurtarma_icerigi_pakette_yoksa_yedek_bolum()
        {
            var paket = DenemePaketi.Kur(_ornekler, P);
            paket.KurtarmaBolumleri.Clear();
            _kaynak.PaketKur(paket);

            var tanim = Bolum(IlkKurtarma);
            Assert.That(tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.YedekBolum));
            Assert.That(tanim.Veri.Kimlik, Is.EqualTo(IlkKurtarma));
        }

        [Test]
        public void Mini_oyuna_bagli_kurtarma_bolumu_masayi_verir()
        {
            _kaynak.PaketKur(DenemePaketi.Kur(_ornekler, P, miniOyunluKurtarmalar: new[] { 1 }));

            var tanim = Bolum(IlkKurtarma);
            Assert.That(tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
            Assert.That(tanim.MiniOyun, Is.Not.Null);
            Assert.That(tanim.MiniOyun.Kimlik, Is.EqualTo(1));
            Assert.That(tanim.Veri, Is.Null, "Mini oyunda eşleştirme tahtası yok.");
            Assert.That(tanim.Oynanabilir, Is.False, "Eşleştirme tahtasıyla başlatılmaz.");
            Assert.That(KurtarmaMiniOyunu.Oynanir(tanim), Is.True);
            Assert.That(IcerikMetinleri.Engel(tanim), Is.Null);
            Assert.That(IcerikMetinleri.Tur(tanim), Is.EqualTo(Metinler.Al("icerik.kurtarma_mini_oyun")));

            var akis = new BolumAkisi(_oyuncu, _etiketler, tanim.Numara);
            _kaynak.AkisiHazirla(akis);
            Assert.That(akis.MiniOyunuBaslat(Simdi), Is.True);
            int can = _oyuncu.Can.Mevcut(Simdi);
            var sonuc = akis.MiniOyunSonucunuIsle(CatRoyal.Cekirdek.MiniOyun.MiniOyunDurumu.Kaybedildi, Simdi);
            Assert.That(sonuc.Kaybedildi, Is.True);
            Assert.That(_oyuncu.Can.Mevcut(Simdi), Is.EqualTo(can));

            Assert.That(KurtarmaMiniOyunu.Oynanir(Bolum(IlkKurtarma - 1)), Is.False);
        }

        // ------------------------------------------------------------------ Yardımcılar

        /// <summary>Örnek bölümü tek renk hedefli (3 adet) ve bol hamleli yapar; yalnız testte.</summary>
        private static string KolayBolum(string ornek)
        {
            var kok = (Dictionary<string, object>)Json.Ayristir(ornek);
            kok["hamle"] = 60;
            kok["hedefler"] = new List<object> { new Dictionary<string, object> { ["tur"] = "renk:0", ["adet"] = 3 } };
            return Json.Yaz(kok);
        }
    }
}
