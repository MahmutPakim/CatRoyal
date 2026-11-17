using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Oyun
{
    /// <summary>
    /// S1-19 (duman testi madde 4) ve S1-23: araç çubuğu ve zor bölüm görünümü gerçek sahnede. Eski arayüz devre dışı,
    /// gösterge <see cref="OyunArayuzu.Baglan"/> ile bağlı; araçlar gerçek düğmelerden ve gerçek hücre dokunuşundan geçer.
    /// </summary>
    public class AracCubuguTestleri
    {
        private OyunSahnesiErisimi _oyun;
        private OyunKoku _koku;
        private OyunGostergesiEkrani _ekran;

        private BolumDenetleyici Denetleyici => _koku.Denetleyici;

        private Oyuncu Oyuncu => _koku.Oyuncu;

        private AracCubugu Cubuk => _ekran.AracCubugu;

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
            var eski = _koku.GetComponent<EskiArayuz>();
            if (eski != null)
            {
                eski.enabled = false;
            }

            _ekran = OyunArayuzu.Baglan(_koku);
            yield return Bekle(() => _oyun.BolumOncesiHazir || _oyun.Hata != null, 5f, "Bölüm öncesi gelmedi");
            Assert.That(_oyun.Hata, Is.Null);
        }

        private IEnumerator BolumuBaslat()
        {
            _oyun.BolumuBaslat();
            Assert.That(_oyun.BolumBasladi, Is.True, "Bölüm başlamadı");
            yield return null;
            yield return null;
        }

        private IEnumerator OynatmaBitsin() =>
            Bekle(() => !_oyun.Gorunum.Mesgul, 30f, "Oynatma bitmedi");

        /// <summary>Çubuk durumunu hemen tazeler ve bir kare bekler.</summary>
        private IEnumerator Tazele()
        {
            Cubuk.Yenile();
            yield return null;
        }

        /// <summary>Araçla seçilebilen ilk hücre: oynanabilir, taşı olan ve engel olmayan.</summary>
        private Konum SecilebilirHucre()
        {
            var tahta = _oyun.Tahta;
            foreach (var konum in tahta.TumKonumlar())
            {
                var hucre = tahta[konum];
                if (hucre.Oynanabilir && hucre.Tas != null && hucre.Tas.Tur != TasTuru.Engel)
                {
                    return konum;
                }
            }

            Assert.Inconclusive("Bölümde araçla seçilebilir hücre yok");
            return default;
        }

        /// <summary>Araçla seçilemeyen hücre: oynanmayan ya da seçilemeyen engel; yoksa tahtanın dışı.</summary>
        private Konum SecilemezHucre(out string tur)
        {
            var tahta = _oyun.Tahta;
            foreach (var konum in tahta.TumKonumlar())
            {
                var hucre = tahta[konum];
                if (!hucre.Oynanabilir)
                {
                    tur = "oynanmayan hücre";
                    return konum;
                }

                if (hucre.Tas != null && hucre.Tas.Tur == TasTuru.Engel && !hucre.Tas.Engel.AraclaSecilebilir)
                {
                    tur = "seçilemeyen engel";
                    return konum;
                }
            }

            tur = "tahtanın dışı";
            return new Konum(0, 0);
        }

        [UnityTest]
        public IEnumerator Arac_cubugu_kilit_adet_fiyat_ve_secimi_gosterir()
        {
            yield return BolumuAc();
            yield return BolumuBaslat();
            Assert.That(Cubuk, Is.Not.Null);
            Assert.That(Cubuk.transform.IsChildOf(_ekran.Icerik), Is.True);
            Assert.That(Cubuk.transform, Is.SameAs(_ekran.AracCubuguAlani));

            // Kapılar kapalı (yeni oyuncu): dört araç da kilitli ve basılamaz.
            Oyuncu.EnYuksekBolum = 1;
            yield return Tazele();
            foreach (var tur in AracCubugu.Araclar)
            {
                Assert.That(Cubuk.Durum(tur).Gorunum, Is.EqualTo(AracGorunumu.Kilitli), tur.ToString());
                Assert.That(Cubuk.DugmeOlarak(tur).interactable, Is.False, tur + " kilitliyken basılabilir");
                Assert.That(Cubuk.Metin(tur), Does.Contain(Metinler.Al("arac.kilitli")), tur.ToString());
            }

            // Kapılar açılınca: eldeki → hazır ve adetli; eldeki yok → satın alma ve fiyat.
            _koku.GelistiriciKapilariAc();
            int tekAdet = Oyuncu.Envanter.Adet(TakviyeTuru.TekHucre);
            Oyuncu.Envanter.Ekle(TakviyeTuru.TekHucre, 2 - tekAdet);
            Oyuncu.Envanter.Ekle(TakviyeTuru.Karistirma, 1 - Oyuncu.Envanter.Adet(TakviyeTuru.Karistirma));
            Assume.That(Oyuncu.Envanter.Adet(TakviyeTuru.Satir), Is.EqualTo(0), "yeni oyuncuda satır aracı yok varsayılır");
            yield return Tazele();

            var tek = Cubuk.Durum(TakviyeTuru.TekHucre);
            Assert.That(tek.Gorunum, Is.EqualTo(AracGorunumu.Hazir));
            Assert.That(Cubuk.Metin(TakviyeTuru.TekHucre), Is.EqualTo(Metinler.Al("arac.adetli", MetinAdlari.Takviye(TakviyeTuru.TekHucre), "2")));
            var satir = Cubuk.Durum(TakviyeTuru.Satir);
            Assert.That(satir.Gorunum, Is.EqualTo(AracGorunumu.SatinAl));
            Assert.That(satir.Fiyat, Is.EqualTo(Oyuncu.Magaza.Fiyat(TakviyeTuru.Satir)));
            Assert.That(Cubuk.Metin(TakviyeTuru.Satir), Is.EqualTo(Metinler.Al("arac.satin_al", MetinAdlari.Takviye(TakviyeTuru.Satir), satir.Fiyat.Value)));
            Assert.That(Cubuk.DugmeOlarak(TakviyeTuru.TekHucre).interactable, Is.True);
            Assert.That(Cubuk.YonlendirmeGorunur, Is.False, "araç seçili değilken yönlendirme görünmemeli");

            // Seçme: yönlendirme çıkar, düğme seçili görünür; yeniden basınca seçim kalkar.
            Cubuk.DugmeOlarak(TakviyeTuru.TekHucre).onClick.Invoke();
            Assert.That(Denetleyici.SeciliArac, Is.EqualTo(TakviyeTuru.TekHucre));
            yield return Tazele();
            Assert.That(Cubuk.Durum(TakviyeTuru.TekHucre).Gorunum, Is.EqualTo(AracGorunumu.Secili));
            Assert.That(Cubuk.YonlendirmeGorunur, Is.True, "bir hücreye dokun yönlendirmesi çıkmalı");
            Assert.That(Cubuk.Metin(TakviyeTuru.TekHucre), Does.Contain(Metinler.Al("takviye.adetli_secili", MetinAdlari.Takviye(TakviyeTuru.TekHucre), "2")));
            Assert.That(Cubuk.Renk(TakviyeTuru.TekHucre), Is.Not.EqualTo(Cubuk.Renk(TakviyeTuru.Sutun)), "seçili düğme ayırt edilmeli");

            // Başka araç seçilince önceki bırakılır.
            Cubuk.DugmeOlarak(TakviyeTuru.Karistirma).onClick.Invoke();
            yield return OynatmaBitsin();
            yield return Tazele();
            Assert.That(Denetleyici.SeciliArac, Is.EqualTo(TakviyeTuru.TekHucre), "karıştırma seçim değiştirmemeli (hemen kullanılır)");
            Cubuk.DugmeOlarak(TakviyeTuru.TekHucre).onClick.Invoke();
            Assert.That(Denetleyici.SeciliArac, Is.Null);
            yield return Tazele();
            Assert.That(Cubuk.YonlendirmeGorunur, Is.False);
        }

        [UnityTest]
        public IEnumerator Duman_testi_madde_4_secme_uygulama_secilemeyen_hucre_ve_satin_alma()
        {
            yield return BolumuAc();
            yield return BolumuBaslat();
            var oturum = _oyun.Oturum;
            _koku.GelistiriciKapilariAc();
            Oyuncu.Envanter.Ekle(TakviyeTuru.TekHucre, 1 - Oyuncu.Envanter.Adet(TakviyeTuru.TekHucre));
            Oyuncu.Cuzdan.Ekle(5000);
            yield return Tazele();
            int hamle = oturum.KalanHamle;

            var olaylar = new List<Olay>();
            void Topla(Olay olay) => olaylar.Add(olay);
            Denetleyici.OlayOynatildi += Topla;

            // 1) Seç.
            Cubuk.DugmeOlarak(TakviyeTuru.TekHucre).onClick.Invoke();
            Assert.That(Denetleyici.SeciliArac, Is.EqualTo(TakviyeTuru.TekHucre));

            // 2) Seçilemeyen hücreye dokun: araç harcanmaz, seçim kalır.
            var secilemez = SecilemezHucre(out string secilemezTur);
            _oyun.HamleOyna(secilemez, secilemez);
            Assert.That(Oyuncu.Envanter.Adet(TakviyeTuru.TekHucre), Is.EqualTo(1), "seçilemeyen hücrede araç harcandı (" + secilemezTur + ")");
            Assert.That(Denetleyici.SeciliArac, Is.EqualTo(TakviyeTuru.TekHucre), "başarısız uygulamada seçim kalmalı");
            Assert.That(olaylar.OfType<AracKullanildi>().Count(), Is.EqualTo(0));
            Debug.Log($"S1-19: seçilemeyen hücre türü = {secilemezTur}, konum = {secilemez}");

            // 3) Seçilebilir hücreye uygula: adet bir azalır, hamle harcanmaz, seçim kalkar, olay oynatılır.
            var hucre = SecilebilirHucre();
            _oyun.HamleOyna(hucre, hucre);
            Assert.That(Oyuncu.Envanter.Adet(TakviyeTuru.TekHucre), Is.EqualTo(0), "uygulanan araç harcanmadı");
            Assert.That(Denetleyici.SeciliArac, Is.Null);
            Assert.That(olaylar.OfType<AracKullanildi>().Count(), Is.EqualTo(1));
            Assert.That(oturum.KalanHamle, Is.EqualTo(hamle), "araç hamle harcamamalı (GDD 3.9.5)");
            Denetleyici.OlayOynatildi -= Topla;

            // Oynatma sürerken çubuk basılamaz; bitince eldeki sıfır → satın alma düğmesi.
            yield return null;
            Assert.That(Cubuk.Etkin, Is.False, "oynatma sürerken çubuk dokunma almamalı");
            yield return OynatmaBitsin();
            yield return Tazele();
            Assume.That(oturum.Durum, Is.EqualTo(BolumDurumu.Oynaniyor), "araç bölümü bitirdi");
            var durum = Cubuk.Durum(TakviyeTuru.TekHucre);
            Assert.That(durum.Gorunum, Is.EqualTo(AracGorunumu.SatinAl));
            Assert.That(Cubuk.DugmeOlarak(TakviyeTuru.TekHucre).interactable, Is.True);

            // 4) Eldeki bitince satın al: para fiyat kadar düşer, adet bir olur, düğme hazır olur.
            int bakiye = Oyuncu.Cuzdan.Bakiye;
            Cubuk.DugmeOlarak(TakviyeTuru.TekHucre).onClick.Invoke();
            Assert.That(Oyuncu.Envanter.Adet(TakviyeTuru.TekHucre), Is.EqualTo(1));
            Assert.That(Oyuncu.Cuzdan.Bakiye, Is.EqualTo(bakiye - durum.Fiyat.Value));
            yield return Tazele();
            Assert.That(Cubuk.Durum(TakviyeTuru.TekHucre).Gorunum, Is.EqualTo(AracGorunumu.Hazir));
            Assert.That(Cubuk.Metin(TakviyeTuru.TekHucre), Does.Contain("1"));
        }

        [UnityTest]
        public IEnumerator Satir_sutun_ve_karistirma_gercek_kullanimda_adet_dusurur()
        {
            yield return BolumuAc();
            yield return BolumuBaslat();
            _koku.GelistiriciKapilariAc();
            foreach (var tur in AracCubugu.Araclar)
            {
                Oyuncu.Envanter.Ekle(tur, 1 - Oyuncu.Envanter.Adet(tur));
            }

            yield return Tazele();

            // Karıştırma hücre istemez: tek basışla hemen kullanılır.
            var olaylar = new List<Olay>();
            void Topla(Olay olay) => olaylar.Add(olay);
            Denetleyici.OlayOynatildi += Topla;
            Cubuk.DugmeOlarak(TakviyeTuru.Karistirma).onClick.Invoke();
            Denetleyici.OlayOynatildi -= Topla;
            Assert.That(olaylar.OfType<AracKullanildi>().Select(o => o.Tur), Is.EqualTo(new[] { AracTuru.Karistirma }));
            Assert.That(Oyuncu.Envanter.Adet(TakviyeTuru.Karistirma), Is.EqualTo(0));
            Assert.That(Denetleyici.SeciliArac, Is.Null, "karıştırma seçim bırakmamalı");
            yield return OynatmaBitsin();

            // Satır ve sütun aracı: seç, hücreye uygula.
            foreach (var tur in new[] { TakviyeTuru.Satir, TakviyeTuru.Sutun })
            {
                yield return Tazele();
                Assume.That(_oyun.Oturum.Durum, Is.EqualTo(BolumDurumu.Oynaniyor));
                Cubuk.DugmeOlarak(tur).onClick.Invoke();
                Assert.That(Denetleyici.SeciliArac, Is.EqualTo(tur));
                var hucre = SecilebilirHucre();
                _oyun.HamleOyna(hucre, hucre);
                Assert.That(Oyuncu.Envanter.Adet(tur), Is.EqualTo(0), tur + " uygulanınca harcanmadı");
                yield return OynatmaBitsin();
            }
        }

        [UnityTest]
        public IEnumerator Zor_bolum_gorunumu_etikete_gore_ayirt_edilir()
        {
            yield return BolumuAc();
            int numara = Denetleyici.Tanim.Numara;
            var gorunumler = new Dictionary<ZorlukEtiketi, (Color arkaplan, Color serit, Color rozet, string metin, bool rozetGorunur)>();

            foreach (var etiket in new[] { ZorlukEtiketi.Normal, ZorlukEtiketi.Zor, ZorlukEtiketi.CokZor, ZorlukEtiketi.AsiriZor })
            {
                _koku.Etiketler.Degistir(numara, etiket);
                Denetleyici.BolumuYenile();
                yield return Bekle(() => _oyun.BolumOncesiHazir, 5f, "Bölüm öncesi gelmedi");
                Assert.That(Denetleyici.Tanim.Etiket, Is.EqualTo(etiket));
                yield return BolumuBaslat();

                Assert.That(_ekran.Cesit.Etiket, Is.EqualTo(etiket));
                gorunumler[etiket] = (_ekran.ArkaplanRengi, _ekran.SeritRengi, _ekran.RozetRengi, _ekran.RozetMetni, _ekran.RozetGorunur);
                Debug.Log($"S1-23 {etiket}: arka plan {gorunumler[etiket].arkaplan}, şerit {gorunumler[etiket].serit}, rozet {gorunumler[etiket].rozet} '{gorunumler[etiket].metin}' görünür={gorunumler[etiket].rozetGorunur}");
            }

            Assert.That(gorunumler[ZorlukEtiketi.Normal].rozetGorunur, Is.False, "normal bölümde rozet olmamalı");
            foreach (var etiket in new[] { ZorlukEtiketi.Zor, ZorlukEtiketi.CokZor, ZorlukEtiketi.AsiriZor })
            {
                Assert.That(gorunumler[etiket].rozetGorunur, Is.True, etiket.ToString());
                Assert.That(gorunumler[etiket].metin, Is.EqualTo(MetinAdlari.Zorluk(etiket)));
            }

            var etiketler = gorunumler.Keys.ToList();
            for (int i = 0; i < etiketler.Count; i++)
            {
                for (int j = i + 1; j < etiketler.Count; j++)
                {
                    var a = gorunumler[etiketler[i]];
                    var b = gorunumler[etiketler[j]];
                    string ad = etiketler[i] + " / " + etiketler[j];
                    Assert.That(a.arkaplan, Is.Not.EqualTo(b.arkaplan), ad + " arka plan aynı");
                    Assert.That(a.serit, Is.Not.EqualTo(b.serit), ad + " şerit aynı");
                }
            }

            // Ekranın uyguladığı renkler tablodakilerin ta kendisi.
            foreach (var etiket in etiketler)
            {
                var beklenen = ZorlukGorunumu.Cesit(etiket, UiTema.Varsayilan);
                Assert.That(gorunumler[etiket].serit, Is.EqualTo(beklenen.Serit), etiket.ToString());
                if (beklenen.RozetGorunur)
                {
                    Assert.That(gorunumler[etiket].arkaplan, Is.EqualTo(beklenen.Arkaplan), etiket.ToString());
                }
            }

            // Bölümden çıkınca arka plan eski rengine döner (sonraki ekranlar etkilenmez).
            Denetleyici.BolumuYenile();
            yield return Bekle(() => _oyun.BolumOncesiHazir, 5f, "Bölüm öncesi gelmedi");
            Assert.That(_ekran.ArkaplanRengi, Is.EqualTo(gorunumler[ZorlukEtiketi.Normal].arkaplan), "çıkışta arka plan geri verilmedi");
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
