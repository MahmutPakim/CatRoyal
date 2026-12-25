using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using NUnit.Framework;
using UnityEngine;

namespace CatRoyal.Sunum.Testler.Akis
{
    /// <summary>Ödül hattı göstergesi: kartta durum, kazanma panelinde dolan çubuk (GDD 9.8.2, 9.8.8).</summary>
    public class HatGostergesiTestleri
    {
        private RectTransform _alan;

        [SetUp]
        public void Kur() => _alan = new GameObject("Alan", typeof(RectTransform)).GetComponent<RectTransform>();

        [TearDown]
        public void Topla() => Object.DestroyImmediate(_alan.gameObject);

        [Test]
        public void Kazanc_cubugu_eski_yerinden_doldurur_basamak_gecilince_onu_yazar()
        {
            var hat = OdulHatti.Sezon(OyunVerisi.Yukle().Parametreler);
            var gosterge = new HatGostergesi(_alan, "Hat", UiTema.Varsayilan, "hat.sezon");

            // İlk basamakların hedefi bir iki puandır; çubuğun ara değerleri için yeterince büyük olana kadar ilerlenir.
            while (hat.SiradakiHedef < 5)
            {
                hat.PuanEkle(hat.SiradakiHedef.Value);
            }

            int hedef = hat.SiradakiHedef.Value;
            int gecilen = hat.Basamak;
            hat.PuanEkle(1);

            // Basamağın içinde kalan kazanım.
            var kazanim = hat.PuanEkle(hedef - 2);
            Denetle(gosterge, kazanim, 0f, Metinler.Al("hat.kazanilan", hedef - 2), Oran(1, hedef));
            Denetle(gosterge, kazanim, 1f, Metinler.Al("hat.kazanilan", hedef - 2), Oran(hedef - 1, hedef));

            // Basamağı geçiren kazanım: çubuk geçilen basamağın hedefinde dolu kalır, yeni basamağın başına düşmez.
            kazanim = hat.PuanEkle(3);
            Denetle(gosterge, kazanim, 0f, Metinler.Al("hat.kazanilan", 3), Oran(hedef - 1, hedef));
            Denetle(gosterge, kazanim, 1f, Metinler.Al("hat.basamak_gecildi", gecilen + 1), Oran(hedef, hedef));

            // Kart yeni durumu gösterir.
            gosterge.Ciz(hat);
            Assert.That(gosterge.BasamakMetni, Is.EqualTo(Metinler.Al("hat.oran", gecilen + 1, hat.BasamakSayisi)));
            Assert.That(gosterge.PuanMetni, Is.EqualTo(Oran(2, hat.SiradakiHedef.Value)));

            // Bütün basamaklar geçildi: puan hazneye akar.
            hat.PuanEkle(100000);
            gosterge.Ciz(hat);
            Assert.That(gosterge.PuanMetni, Is.EqualTo(Metinler.Al("hat.hazne")));
            Denetle(gosterge, hat.PuanEkle(5), 1f, Metinler.Al("hat.kazanilan", 5), Metinler.Al("hat.hazne"));
        }

        private static string Oran(int puan, int hedef) => Metinler.Al("hat.oran", puan, hedef);

        private static void Denetle(HatGostergesi gosterge, HatKazanimi kazanim, float ilerleme, string basamak, string puan)
        {
            gosterge.KazanciCiz(kazanim, ilerleme);
            Assert.That(gosterge.BasamakMetni, Is.EqualTo(basamak));
            Assert.That(gosterge.PuanMetni, Is.EqualTo(puan));
        }
    }
}
