using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Gelistirici;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler.Akis
{
    /// <summary>F-Akış prefablarının kök bileşenleri ve metin anahtarları (S1-20, 21, 22, 24).</summary>
    public class AkisPrefabTesti
    {
        [TestCase(UiPrefablari.EkranKlasoru, "BolumOncesiEkrani", typeof(BolumOncesiEkrani))]
        [TestCase(UiPrefablari.EkranKlasoru, "SonucEkrani", typeof(SonucEkrani))]
        [TestCase(UiPrefablari.PencereKlasoru, "CikisOnayiPenceresi", typeof(CikisOnayiPenceresi))]
        [TestCase(UiPrefablari.PencereKlasoru, "EkHamleTeklifiPenceresi", typeof(EkHamleTeklifiPenceresi))]
        [TestCase(UiPrefablari.PencereKlasoru, "OlasiHamleKalmadiPenceresi", typeof(OlasiHamleKalmadiPenceresi))]
        [TestCase(UiPrefablari.PencereKlasoru, "GelistiriciPaneli", typeof(GelistiriciPaneli))]
        public void Prefabin_koku_yer_tutucu_degil_kendi_sinifi(string klasor, string ad, System.Type tur)
        {
            var prefab = UiPrefablari.Yukle(klasor, ad);
            Assert.That(prefab, Is.Not.Null, ad + " prefabı yok");
            Assert.That(prefab.GetComponent(tur), Is.Not.Null, ad + " kökünde " + tur.Name + " yok");
            Assert.That(prefab.GetComponent<YerTutucuEkrani>(), Is.Null);
            Assert.That(prefab.GetComponent<YerTutucuPenceresi>(), Is.Null);
            Assert.That(prefab.transform.Find(UiGorunumu.IcerikAdi), Is.Not.Null, "Icerik çocuğu yok");
        }

        [Test]
        public void Gelistirici_paneli_editorde_etkin()
        {
            Assert.That(GelistiriciArayuzu.Etkin, Is.True);
        }

        [TestCase("bolum.oynanamaz")]
        [TestCase("bolum.carpan_baslik")]
        [TestCase("bolum.carpan_yok")]
        [TestCase("bolum.carpan_duzey")]
        [TestCase("sonuc.dokun_atla")]
        [TestCase("gelistirici.kapat")]
        public void Yeni_metin_anahtarlari_tabloda(string anahtar)
        {
            Assert.That(Metinler.Var(anahtar), Is.True);
        }
    }
}
