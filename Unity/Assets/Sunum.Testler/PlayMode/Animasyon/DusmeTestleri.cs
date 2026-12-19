using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Animasyon
{
    /// <summary>
    /// S1-28: düşme ivme ve azami hızla oynar, oturunca esner. Görünüm kare kare ölçülür (kare süresi sabit 1/60 sn):
    /// uzun düşen taş kısa düşenden sonra iner, hiçbir karede hız <c>sunum_dusme_azami_hizi</c>'nı aşmaz, oturan taş
    /// kısa bir an yayılıp basılır ve dinlenme ölçeğine döner.
    /// </summary>
    public class DusmeTestleri
    {
        private const float Kare = 1f / 60f;

        private AnimasyonDuzenegi _d;
        private float _eskiKare;

        [SetUp]
        public void Kur()
        {
            _eskiKare = Time.captureDeltaTime;
            Time.captureDeltaTime = Kare;
        }

        [TearDown]
        public void Temizle()
        {
            Time.captureDeltaTime = _eskiKare;
            _d?.Dispose();
            _d = null;
        }

        private static Konum H(int satir, int sutun) => new Konum(satir, sutun);

        private sealed class Olcum
        {
            public double Saat;
            public float UzunY;
            public float KisaY;
            public Vector3 KisaOlcek;
        }

        [UnityTest]
        public IEnumerator Uzun_dusen_kisa_dusenden_sonra_iner_hiz_siniri_asilmaz_oturunca_esner()
        {
            _d = new AnimasyonDuzenegi();
            var tahta = _d.Tahta;

            // Önce: 1. sütunda yalnız en üstte taş (uzun düşecek, 8 hücre); 2. sütunda 8. satır boş (kısa, 1 hücre).
            var uzun = tahta[1, 1].Tas;
            for (int s = 2; s <= 9; s++) tahta[s, 1].Tas = null;
            var kisa = tahta[7, 2].Tas;
            tahta[8, 2].Tas = null;
            _d.Gorunum.Esitle();

            // Sonra: çekirdeğin düşme sonrası tahtası.
            tahta[1, 1].Tas = null;
            tahta[9, 1].Tas = uzun;
            tahta[7, 2].Tas = null;
            tahta[8, 2].Tas = kisa;
            var olaylar = new List<Olay>
            {
                new TasDustu(uzun, H(1, 1), H(9, 1), 20, 28),
                new TasDustu(kisa, H(7, 2), H(8, 2), 20, 21),
            };

            var cizelge = _d.Gorunum.Zamanlayici.Hesapla(olaylar);
            var sureler = _d.Gorunum.Zamanlayici.Sureler;
            var sabit = _d.Gorunum.Zamanlayici.SabitSureler;
            var uzunNesne = _d.Taslar[uzun.Kimlik];
            var kisaNesne = _d.Taslar[kisa.Kimlik];
            var dinlenme = kisaNesne.transform.localScale;
            float uzunHedef = _d.Gorunum.DunyaKonumu(H(9, 1)).y;
            float kisaHedef = _d.Gorunum.DunyaKonumu(H(8, 2)).y;

            var olcumler = new List<Olcum>();
            _d.Gorunum.StartCoroutine(_d.Gorunum.Oynat(olaylar));
            while (_d.Gorunum.Mesgul)
            {
                olcumler.Add(new Olcum
                {
                    Saat = _d.Gorunum.OynatmaSaati,
                    UzunY = uzunNesne.transform.position.y,
                    KisaY = kisaNesne.transform.position.y,
                    KisaOlcek = kisaNesne.transform.localScale,
                });
                if (olcumler.Count > 600) Assert.Fail("Oynatma 10 sn'de bitmedi");
                yield return null;
            }

            // Kare kare tablo (test çıktısında görülür).
            var tablo = new StringBuilder("kare  saat(sn)  uzun.y   hız(h/sn)  kısa.y   hız(h/sn)  kısa.ölçek(x,y)\n");
            double enBuyukHiz = 0;
            for (int i = 0; i < olcumler.Count; i++)
            {
                var o = olcumler[i];
                double uzunHiz = 0, kisaHiz = 0;
                if (i > 0)
                {
                    double dt = o.Saat - olcumler[i - 1].Saat;
                    Assert.That(dt, Is.GreaterThan(0), "Saat her karede ilerlemeli");
                    uzunHiz = (olcumler[i - 1].UzunY - o.UzunY) / dt;
                    kisaHiz = (olcumler[i - 1].KisaY - o.KisaY) / dt;
                    enBuyukHiz = System.Math.Max(enBuyukHiz, System.Math.Max(uzunHiz, kisaHiz));
                    Assert.That(uzunHiz, Is.GreaterThanOrEqualTo(-1e-3), $"{i}. kare: uzun düşen taş yukarı çıktı");
                    Assert.That(kisaHiz, Is.GreaterThanOrEqualTo(-1e-3), $"{i}. kare: kısa düşen taş yukarı çıktı");
                }

                tablo.AppendLine($"{i,4}  {o.Saat,8:0.0000}  {o.UzunY,6:0.000}  {uzunHiz,9:0.00}  {o.KisaY,6:0.000}  {kisaHiz,9:0.00}  " +
                                 $"{o.KisaOlcek.x / dinlenme.x:0.000},{o.KisaOlcek.y / dinlenme.y:0.000}");
            }

            TestContext.Out.WriteLine(tablo.ToString());
            TestContext.Out.WriteLine($"azami hız {sureler.DusmeAzamiHizi} h/sn, ölçülen en büyük {enBuyukHiz:0.000} h/sn; " +
                                      $"çizelge: uzun iner {cizelge[0].Bitis:0.000} sn, kısa iner {cizelge[1].Bitis:0.000} sn");

            // Hız sınırı: hiçbir karede aşılmaz; 8 hücrelik düşme sınıra ulaşır (ölçüm boş değil).
            Assert.That(enBuyukHiz, Is.LessThanOrEqualTo(sureler.DusmeAzamiHizi + 1e-3), "Hız sınırı aşıldı");
            Assert.That(enBuyukHiz, Is.GreaterThan(sureler.DusmeAzamiHizi * 0.95), "Uzun düşme azami hıza ulaşmalı");

            // İniş kareleri: taşın hedefe vardığı ilk kare.
            int Inis(System.Func<Olcum, float> y, float hedef) =>
                olcumler.FindIndex(o => Mathf.Abs(y(o) - hedef) < 1e-4f);
            int uzunInis = Inis(o => o.UzunY, uzunHedef);
            int kisaInis = Inis(o => o.KisaY, kisaHedef);
            Assert.That(kisaInis, Is.GreaterThan(0), "Kısa düşen taş oynatma içinde inmeli");
            Assert.That(uzunInis, Is.GreaterThan(kisaInis), "Uzun düşen taş kısa düşenden sonra iner");
            Assert.That(olcumler[uzunInis].Saat, Is.EqualTo(cizelge[0].Bitis).Within(Kare + 1e-4), "Uzun taş çizelgedeki anda iner");
            Assert.That(olcumler[kisaInis].Saat, Is.EqualTo(cizelge[1].Bitis).Within(Kare + 1e-4), "Kısa taş çizelgedeki anda iner");

            // Hedefe varan taş orada kalır (zıplamaz, geçmez).
            for (int i = kisaInis; i < olcumler.Count; i++)
            {
                Assert.That(olcumler[i].KisaY, Is.EqualTo(kisaHedef).Within(1e-4), $"{i}. kare: kısa taş indikten sonra yerinde kalmalı");
            }

            // Esneme: inmeden önce ölçek değişmez; indikten sonra yayılıp basılır; sonunda dinlenme ölçeği.
            for (int i = 0; i < kisaInis; i++)
            {
                Assert.That(Vector3.Distance(olcumler[i].KisaOlcek, dinlenme), Is.LessThan(1e-4f), $"{i}. kare: inmeden esnememeli");
            }

            var esneme = olcumler.Skip(kisaInis).Where(o => o.Saat <= cizelge[1].Bitis + sabit.InisEsnemesi).ToList();
            float enBasik = esneme.Min(o => o.KisaOlcek.y / dinlenme.y);
            float enYayik = esneme.Max(o => o.KisaOlcek.x / dinlenme.x);
            Assert.That(enBasik, Is.LessThan(1f - (0.5f * (float)sabit.InisEsnemeGenligi)), "Oturunca basılmalı");
            Assert.That(enYayik, Is.GreaterThan(1f + (0.5f * (float)sabit.InisEsnemeGenligi)), "Oturunca yayılmalı");
            Assert.That(enBasik, Is.GreaterThanOrEqualTo(1f - (float)sabit.InisEsnemeGenligi - 1e-4f), "Esneme genliği aşılmamalı");

            Assert.That(cizelge.ToplamSure, Is.GreaterThanOrEqualTo(cizelge[0].Bitis + sabit.InisEsnemesi - 1e-9),
                "Son oturan taşın esnemesi bitmeden oynatma bitmez");
            Assert.That(Vector3.Distance(kisaNesne.transform.localScale, dinlenme), Is.LessThan(1e-4f), "Sonunda dinlenme ölçeği");
            Assert.That(Vector3.Distance(uzunNesne.transform.localScale, dinlenme), Is.LessThan(1e-4f), "Sonunda dinlenme ölçeği");
            Assert.That(_d.Gorunum.UyusmazlikUyarisi, Is.EqualTo(0));
            yield return _d.UyumuDogrula("düşme sonu");
        }

        /// <summary>
        /// Arka arkaya iki düşme: ilki esnerken ikincisi başlarsa taş dinlenme ölçeğine döner, ölçek esnemeyle
        /// birikmez (sonraki güncelleme önceki oturunca başlar, esneme ondan kısa sürmeyebilir).
        /// </summary>
        [UnityTest]
        public IEnumerator Esnerken_yeniden_dusen_tas_kuculmus_kalmaz()
        {
            _d = new AnimasyonDuzenegi();
            var tahta = _d.Tahta;
            var tas = tahta[1, 1].Tas;
            for (int s = 2; s <= 9; s++) tahta[s, 1].Tas = null;
            _d.Gorunum.Esitle();
            var dinlenme = _d.Taslar[tas.Kimlik].transform.localScale;

            tahta[1, 1].Tas = null;
            tahta[9, 1].Tas = tas;

            // Aynı taş önce 2 hücre, sonraki güncellemede (çapraz kaymanın açtığı boşluk gibi) 6 hücre daha düşer.
            var olaylar = new List<Olay>
            {
                new TasDustu(tas, H(1, 1), H(3, 1), 10, 12),
                new TasDustu(tas, H(3, 1), H(9, 1), 12, 18),
            };

            var cizelge = _d.Gorunum.Zamanlayici.Hesapla(olaylar);
            Assert.That(cizelge[1].Baslangic, Is.LessThan(cizelge[0].Bitis + _d.Gorunum.Zamanlayici.SabitSureler.InisEsnemesi),
                "Deneme ikinci düşmenin esneme sürerken başlamasını gerektirir");

            _d.Gorunum.StartCoroutine(_d.Gorunum.Oynat(olaylar));
            var nesne = _d.Taslar[tas.Kimlik];
            float enKucuk = float.MaxValue;
            bool ikinciBasladi = false;
            while (_d.Gorunum.Mesgul)
            {
                if (_d.Gorunum.OynatmaSaati >= cizelge[1].Baslangic && !ikinciBasladi)
                {
                    ikinciBasladi = true;
                    Assert.That(Vector3.Distance(nesne.transform.localScale, dinlenme), Is.LessThan(1e-4f),
                        "İkinci düşme başlayınca taş dinlenme ölçeğinde olmalı");
                }

                enKucuk = Mathf.Min(enKucuk, nesne.transform.localScale.y / dinlenme.y);
                yield return null;
            }

            Assert.That(ikinciBasladi, Is.True);
            Assert.That(Vector3.Distance(nesne.transform.localScale, dinlenme), Is.LessThan(1e-4f));
            Assert.That(enKucuk, Is.LessThan(1f), "Esneme görüldü");
            yield return _d.UyumuDogrula("iki düşme sonu");
        }
    }
}
