using System;
using System.Collections;
using System.IO;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Icerik
{
    /// <summary>
    /// S1-32, S1-33 sahnede: deneme paketi geliştirici girişiyle kurulur (dosya yazılmaz); kurtarma bölümü, "yeni
    /// bölümler yakında", bonus işareti ve engel tanıtım penceresine ulaşılır. Eski arayüz kapatılır.
    /// </summary>
    public class TanitimSahneTesti
    {
        private OyunSahnesiErisimi _oyun;
        private OyunKoku _koku;
        private string _paketKlasoru;

        private BolumDenetleyici Denetleyici => _koku.Denetleyici;
        private int Tanitim => _koku.Veri.Parametreler.TamSayi(TasarimParametreAdlari.TanitimIlkBolum);
        private int IlkKurtarma => _koku.Veri.Parametreler.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);

        private IEnumerator Ac()
        {
            _oyun = new OyunSahnesiErisimi();
            yield return _oyun.Ac();
            _koku = UnityEngine.Object.FindAnyObjectByType<OyunKoku>();
            _paketKlasoru = Path.Combine(Path.GetTempPath(), "catroyal_tanitim_" + Guid.NewGuid().ToString("N"));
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

        [TearDown]
        public void Temizle()
        {
            _oyun?.Dispose();
            _oyun = null;
            if (_paketKlasoru != null && Directory.Exists(_paketKlasoru))
            {
                Directory.Delete(_paketKlasoru, true);
            }
        }

        /// <summary>Açık tanıtım pencerelerini sırayla kapatır; ilkini atlar, ötekilerini "tamam" der. Sayıyı verir.</summary>
        private int PencereleriKapat(bool ilkiniAtla = true)
        {
            int say = 0;
            while (_koku.Ekranlar.UstPencere is TanitimPenceresi pencere)
            {
                Assert.That(pencere.EngelTanitimiMi, Is.True);
                Assert.That(pencere.Kayit.Atlanabilir, Is.True);
                if (say == 0 && ilkiniAtla)
                {
                    Assert.That(pencere.AtlaDugmesi, Is.Not.Null);
                    pencere.AtlaDugmesi.onClick.Invoke();
                    Assert.That(pencere.KapanisNedeni, Is.EqualTo("atla"));
                }
                else
                {
                    pencere.TamamDugmesi.onClick.Invoke();
                    Assert.That(pencere.KapanisNedeni, Is.EqualTo("tamam"));
                }

                say++;
                Assert.That(say, Is.LessThan(20), "Pencere kapanmıyor.");
            }

            return say;
        }

        [UnityTest]
        public IEnumerator Tanitim_bolumunde_pencere_bir_kez_cikar_atlanabilir()
        {
            yield return Ac();
            Assert.That(_koku.Ekranlar.PencereAcik, Is.False, "İlk bölümde pencere yok.");
            Assert.That(_koku.PencereBaglayici, Is.Not.Null);

            // Deneme paketi olmadan örnek bölüm dosyalarıyla da tanıtım bölümüne girilir.
            int bolum = Tanitim;
            Assert.That(_koku.EngelTanitimlari.TanitimBolumuMu(bolum), Is.True);
            Denetleyici.GelistiriciBolumAtla(bolum - 1);
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(bolum));

            Assert.That(_koku.Ekranlar.UstPencere, Is.InstanceOf<TanitimPenceresi>());
            var ilk = (TanitimPenceresi)_koku.Ekranlar.UstPencere;
            Assert.That(ilk.BaslikMetni, Is.EqualTo(Metinler.Al("icerik.tanitim_baslik_engel")));
            Assert.That(ilk.GovdeMetni, Is.Not.Empty);
            string kimlik = ilk.Kayit.Kimlik;

            int gosterilen = PencereleriKapat();
            Assert.That(gosterilen, Is.GreaterThan(0));
            Assert.That(_koku.Oyuncu.Pencereler.Gosterildi(kimlik), Is.True, "Atlanan tanıtım da gösterilmiş sayılır.");
            Assert.That(_koku.Ekranlar.PencereAcik, Is.False);

            // İkinci girişte çıkmaz.
            Denetleyici.BolumuYenile();
            yield return null;
            Assert.That(_koku.Ekranlar.PencereAcik, Is.False, "Tanıtım ikinci girişte çıkmamalı.");

            // Başka bölümde de çıkmaz; tanıtım bölümüne dönüşte de çıkmaz.
            Denetleyici.GelistiriciBolumAtla(1);
            Denetleyici.GelistiriciBolumAtla(-1);
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(bolum));
            Assert.That(_koku.Ekranlar.PencereAcik, Is.False);
        }

        [UnityTest]
        public IEnumerator Oyun_sirasinda_pencere_acilmaz_geri_tusu_tanitimi_kapatir()
        {
            yield return Ac();
            Denetleyici.GelistiriciBolumAtla(Tanitim - 1);
            var pencere = (TanitimPenceresi)_koku.Ekranlar.UstPencere;
            Assert.That(pencere, Is.Not.Null);

            Assert.That(_koku.Ekranlar.GeriTusu(), Is.True);
            Assert.That(_koku.Oyuncu.Pencereler.Gosterildi(pencere.Kayit.Kimlik), Is.True);
            PencereleriKapat(ilkiniAtla: false);
            Assert.That(_koku.Ekranlar.PencereAcik, Is.False);

            // Bölüm başlayınca kuyruk durur: Oyun aşamasında yeni pencere açılmaz.
            _koku.Oyuncu.Pencereler.Ekle(Pencere.EngelTanitimi("engel:Deneme"));
            Assert.That(Denetleyici.BolumuBaslat(), Is.True);
            yield return null;
            Assert.That(_koku.Ekranlar.PencereAcik, Is.False);
        }

        [UnityTest]
        public IEnumerator Deneme_paketi_kurtarma_yakinda_bonus_ve_tanitima_ulastirir()
        {
            yield return Ac();
            Assert.That(_koku.PaketKaynagi.PaketVar, Is.False);
            string bolumKlasoru = Path.Combine(Application.streamingAssetsPath, "CatRoyal", "veri", "bolumler");
            int dosyaSayisi = Directory.GetFiles(bolumKlasoru, "*.json").Length;

            var duraklar = DenemePaketi.GelistiriciIcinKur(_koku, DenemeKipi.KisaPaket);
            Assert.That(duraklar, Is.Not.Null);
            Assert.That(_koku.PaketKaynagi.PaketVar, Is.True);
            Assert.That(Directory.Exists(_paketKlasoru) && Directory.GetFiles(_paketKlasoru).Length > 0, Is.False, "Deneme paketi diske yazılmaz.");
            Assert.That(Directory.GetFiles(bolumKlasoru, "*.json").Length, Is.EqualTo(dosyaSayisi), "veri/bolumler değişmez.");
            Assert.That(_koku.GecerliBildirim, Is.Not.Null);

            // Kurtarma bölümü.
            DenemePaketi.BolumeGit(_koku, duraklar.Value.Kurtarma);
            Assert.That(Denetleyici.Tanim.Kurtarma, Is.EqualTo(KurtarmaBolumuDurumu.KurtarmaBolumu));
            Assert.That(Denetleyici.Tanim.Oynanabilir, Is.True);
            Assert.That(IcerikMetinleri.Tur(Denetleyici.Tanim), Is.EqualTo(Metinler.Al("icerik.kurtarma_bolumu")));

            // Bonus işareti.
            DenemePaketi.BolumeGit(_koku, duraklar.Value.Bonus);
            Assert.That(Denetleyici.Tanim.Numara, Is.EqualTo(duraklar.Value.Bonus));
            Assert.That(_koku.BonusMu(Denetleyici.Tanim), Is.True);
            Assert.That(IcerikMetinleri.Bonus(Denetleyici.Tanim, _koku.Bonus), Is.Not.Null);

            // Yeni bölümler yakında.
            Assert.That(duraklar.Value.Yakinda, Is.GreaterThan(0));
            DenemePaketi.BolumeGit(_koku, duraklar.Value.Yakinda);
            Assert.That(Denetleyici.Tanim.Erisim, Is.EqualTo(BolumErisimi.Yayimlanmadi));
            Assert.That(IcerikMetinleri.Engel(Denetleyici.Tanim), Is.EqualTo(Metinler.Al("icerik.yeni_bolumler_yakinda")));
            Assert.That(_koku.BonusMu(Denetleyici.Tanim), Is.False);

            // Tanıtım penceresi (paket kipinde de).
            DenemePaketi.BolumeGit(_koku, duraklar.Value.Tanitim);
            Assert.That(_koku.Ekranlar.UstPencere, Is.InstanceOf<TanitimPenceresi>());
            Assert.That(PencereleriKapat(), Is.GreaterThan(0));
            DenemePaketi.BolumeGit(_koku, duraklar.Value.Tanitim);
            Assert.That(_koku.Ekranlar.PencereAcik, Is.False, "İkinci girişte çıkmaz.");
        }

        [UnityTest]
        public IEnumerator Deneme_paketi_yeniden_kurulabilir_mini_oyunlu_kurtarmayla()
        {
            yield return Ac();
            Assert.That(DenemePaketi.GelistiriciIcinKur(_koku, DenemeKipi.Tam), Is.Not.Null);
            int surum1 = _koku.Kitaplik.KuruluPaketler[1];
            var duraklar = DenemePaketi.GelistiriciIcinKur(_koku, DenemeKipi.MiniOyunluKurtarma);
            Assert.That(duraklar, Is.Not.Null);
            Assert.That(_koku.Kitaplik.KuruluPaketler[1], Is.GreaterThan(surum1));

            DenemePaketi.BolumeGit(_koku, duraklar.Value.Kurtarma);
            Assert.That(KurtarmaMiniOyunu.Oynanir(Denetleyici.Tanim), Is.True);
        }
    }
}
