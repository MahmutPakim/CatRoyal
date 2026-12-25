using System;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler.Oyun
{
    /// <summary>Hedef simgeleri (kart, gösterge, sonuç) ve can sayacı: her bölümde görsel ve sayı yerinde.</summary>
    public class HedefVeCanTestleri
    {
        private RectTransform _alan;

        [SetUp]
        public void Kur() => _alan = new GameObject("Alan", typeof(RectTransform)).GetComponent<RectTransform>();

        [TearDown]
        public void Topla() => UnityEngine.Object.DestroyImmediate(_alan.gameObject);

        [Test]
        public void Her_bolumun_her_hedefi_gorseliyle_ve_adediyle_kurulur()
        {
            var veri = OyunVerisi.Yukle();
            for (int sira = 0; sira < veri.BolumDosyalari.Count; sira++)
            {
                var bolum = veri.BolumOku(sira);
                var satir = UiAraclari.Ac("Bolum_" + bolum.Kimlik, _alan);
                HedefGorseli.SimgeleriKur(satir, UiTema.Varsayilan, bolum, ozet => ozet.Adet);

                var simgeler = satir.GetComponentsInChildren<HedefSimgesi>();
                Assert.That(simgeler.Select(s => s.Tur), Is.EqualTo(bolum.Hedefler.Select(h => h.Tur).Distinct()), "bölüm " + bolum.Kimlik);
                foreach (var simge in simgeler)
                {
                    Assert.That(simge.Sprite, Is.Not.Null, $"bölüm {bolum.Kimlik}: {simge.Tur}");
                    Assert.That(simge.GosterilenSayi, Is.GreaterThan(0), $"bölüm {bolum.Kimlik}: {simge.Tur}");
                }
            }
        }

        [Test]
        public void Can_sayaci_doluyu_kalan_sureyi_ve_sinirsizi_gosterir()
        {
            var simdi = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            var can = new CanSistemi(OyunVerisi.Yukle().Parametreler, simdi);
            var sayac = CanSayaci.Kur(_alan, UiTema.Varsayilan);

            sayac.Yaz(can, simdi);
            Assert.That(sayac.SayiMetni, Is.EqualTo(can.Azami.ToString()));
            Assert.That(sayac.SureMetni, Is.EqualTo(Metinler.Al("can.dolu")));

            can.BolumKaybi(simdi);
            sayac.Yaz(can, simdi.AddSeconds(65));
            var kalan = can.DolumSuresi - TimeSpan.FromSeconds(65);
            Assert.That(sayac.SayiMetni, Is.EqualTo((can.Azami - 1).ToString()));
            Assert.That(sayac.SureMetni, Is.EqualTo(Metinler.Al("can.sure", kalan.Minutes, kalan.Seconds)));

            can.SinirsizEkle(TimeSpan.FromMinutes(90), simdi);
            sayac.Yaz(can, simdi);
            Assert.That(sayac.SayiMetni, Is.EqualTo("∞"));
            Assert.That(sayac.SureMetni, Is.EqualTo(Metinler.Al("can.sure_saat", 1, 30, 0)));
        }
    }
}
