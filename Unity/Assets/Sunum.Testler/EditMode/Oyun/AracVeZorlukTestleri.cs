using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler.Oyun
{
    /// <summary>S1-19, S1-23: araç düğmesi durumu ve zorluk görünümü tablosu (Unity sahnesiz).</summary>
    public class AracVeZorlukTestleri
    {
        private const TakviyeTuru Tek = TakviyeTuru.TekHucre;

        [Test]
        public void Kapi_kapaliysa_arac_kilitli()
        {
            var d = AracDurumu.Hesapla(Tek, kapiAcik: false, adet: 3, sinirsiz: false, fiyat: 100, bakiye: 999, secili: true);
            Assert.That(d.Gorunum, Is.EqualTo(AracGorunumu.Kilitli));
        }

        [Test]
        public void Eldeki_arac_hazir_secilince_secili()
        {
            Assert.That(AracDurumu.Hesapla(Tek, true, 2, false, 100, 0, false).Gorunum, Is.EqualTo(AracGorunumu.Hazir));
            Assert.That(AracDurumu.Hesapla(Tek, true, 2, false, 100, 0, true).Gorunum, Is.EqualTo(AracGorunumu.Secili));
        }

        [Test]
        public void Sinirsiz_arac_adet_sifirken_de_hazir()
        {
            var d = AracDurumu.Hesapla(TakviyeTuru.Satir, true, 0, true, 100, 0, false);
            Assert.That(d.Gorunum, Is.EqualTo(AracGorunumu.Hazir));
            Assert.That(d.Sinirsiz, Is.True);
        }

        [Test]
        public void Karistirma_secili_olmaz()
        {
            var d = AracDurumu.Hesapla(TakviyeTuru.Karistirma, true, 1, false, 100, 0, secili: true);
            Assert.That(d.Gorunum, Is.EqualTo(AracGorunumu.Hazir));
            Assert.That(d.HemenKullanilir, Is.True);
            Assert.That(AracDurumu.Hesapla(Tek, true, 1, false, 100, 0, false).HemenKullanilir, Is.False);
        }

        [Test]
        public void Eldeki_bitince_satin_alma_ve_yetmeyen_bakiye()
        {
            var yeter = AracDurumu.Hesapla(Tek, true, 0, false, 120, 120, false);
            Assert.That(yeter.Gorunum, Is.EqualTo(AracGorunumu.SatinAl));
            Assert.That(yeter.Fiyat, Is.EqualTo(120));
            Assert.That(yeter.FiyatYetmiyor, Is.False);
            Assert.That(AracDurumu.Hesapla(Tek, true, 0, false, 120, 119, false).FiyatYetmiyor, Is.True);
        }

        [Test]
        public void Satilmayan_ve_elde_olmayan_arac_hazir_sifir()
        {
            var d = AracDurumu.Hesapla(Tek, true, 0, false, null, 999, false);
            Assert.That(d.Gorunum, Is.EqualTo(AracGorunumu.Hazir));
            Assert.That(d.Adet, Is.EqualTo(0));
        }

        [Test]
        public void Esitlik_her_alani_karsilastirir()
        {
            var a = AracDurumu.Hesapla(Tek, true, 2, false, 100, 0, false);
            Assert.That(a.Equals(AracDurumu.Hesapla(Tek, true, 2, false, 100, 0, false)), Is.True);
            Assert.That(a.Equals(AracDurumu.Hesapla(Tek, true, 1, false, 100, 0, false)), Is.False);
        }

        [Test]
        public void Zorluk_etiketleri_farkli_arkaplan_serit_ve_rozet_verir()
        {
            var tema = new UiTema();
            var etiketler = new[] { ZorlukEtiketi.Normal, ZorlukEtiketi.Zor, ZorlukEtiketi.CokZor, ZorlukEtiketi.AsiriZor };
            for (int i = 0; i < etiketler.Length; i++)
            {
                for (int j = i + 1; j < etiketler.Length; j++)
                {
                    var a = ZorlukGorunumu.Cesit(etiketler[i], tema);
                    var b = ZorlukGorunumu.Cesit(etiketler[j], tema);
                    string ad = etiketler[i] + " / " + etiketler[j];
                    Assert.That(Uzaklik(a.Arkaplan, b.Arkaplan), Is.GreaterThan(0.04f), ad + " arka plan");
                    Assert.That(Uzaklik(a.Serit, b.Serit), Is.GreaterThan(0.06f), ad + " şerit");
                    if (a.RozetGorunur && b.RozetGorunur)
                    {
                        Assert.That(Uzaklik(a.Rozet, b.Rozet), Is.GreaterThan(0.3f), ad + " rozet");
                    }
                }
            }
        }

        [Test]
        public void Normal_bolum_temanin_renklerini_ve_rozetsiz_gorunum_verir()
        {
            var tema = new UiTema();
            var normal = ZorlukGorunumu.Cesit(ZorlukEtiketi.Normal, tema);
            Assert.That(normal.RozetGorunur, Is.False);
            Assert.That(normal.Arkaplan, Is.EqualTo(tema.Arkaplan));
            Assert.That(normal.Serit, Is.EqualTo(tema.Panel));
            foreach (var etiket in new[] { ZorlukEtiketi.Zor, ZorlukEtiketi.CokZor, ZorlukEtiketi.AsiriZor })
            {
                Assert.That(ZorlukGorunumu.Cesit(etiket, tema).RozetGorunur, Is.True, etiket.ToString());
            }
        }

        [Test]
        public void Zorluk_arttikca_sapma_artar()
        {
            var tema = new UiTema();
            float onceki = 0f;
            foreach (var etiket in new[] { ZorlukEtiketi.Zor, ZorlukEtiketi.CokZor, ZorlukEtiketi.AsiriZor })
            {
                float sapma = Uzaklik(ZorlukGorunumu.Cesit(etiket, tema).Arkaplan, tema.Arkaplan);
                Assert.That(sapma, Is.GreaterThan(onceki), etiket.ToString());
                onceki = sapma;
            }
        }

        [Test]
        public void Tanimsiz_etiket_hata_verir()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ZorlukGorunumu.Cesit((ZorlukEtiketi)99, new UiTema()));
        }

        private static float Uzaklik(Color a, Color b) =>
            Mathf.Sqrt(((a.r - b.r) * (a.r - b.r)) + ((a.g - b.g) * (a.g - b.g)) + ((a.b - b.b) * (a.b - b.b)));
    }
}
