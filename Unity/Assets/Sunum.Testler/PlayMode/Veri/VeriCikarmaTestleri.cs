using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler.Veri
{
    /// <summary>
    /// S1-34: Android'de StreamingAssets bir adrestir ve dosya olarak okunamaz; veri dizine göre
    /// <c>UnityWebRequest</c> ile okunup kalıcı klasöre çıkarılır. Masaüstünde aynı yol <c>file://</c> adresiyle
    /// denenir: çıkarılan kopya kaynakla aynıdır, güncel kopya yeniden çıkarılmaz, içerik değişince eski kopya
    /// bütünüyle yenilenir, eksik dosya hata verir.
    /// </summary>
    public class VeriCikarmaTestleri
    {
        private string _kaynak;
        private string _hedef;

        [SetUp]
        public void Kur()
        {
            string kok = Path.Combine(Path.GetTempPath(), "catroyal_cikarma_" + Guid.NewGuid().ToString("N"));
            _kaynak = Path.Combine(kok, "kaynak");
            _hedef = Path.Combine(kok, "kopya", "CatRoyal");
            Directory.CreateDirectory(Path.Combine(_kaynak, "veri", "paket_001"));
            File.WriteAllText(Path.Combine(_kaynak, "parametreler.csv"), "ad,deger\nçğışöü,1");
            File.WriteAllText(Path.Combine(_kaynak, "veri", "paket_001", "bolum_001.json"), "{\"kimlik\": 1}");
            File.WriteAllText(Path.Combine(_kaynak, "veri", "paket_001", "eski.json"), "{}");
            DiziniYaz();
        }

        [TearDown]
        public void Temizle()
        {
            string kok = Path.GetDirectoryName(_kaynak);
            if (Directory.Exists(kok)) Directory.Delete(kok, true);
        }

        private void DiziniYaz() =>
            File.WriteAllText(Path.Combine(_kaynak, VeriHazirlayici.DizinDosyasi), VeriHazirlayici.DizinUret(_kaynak));

        private string Adres => new Uri(_kaynak).AbsoluteUri;

        private IEnumerator Cikar(string kaynak, Action<string> sonuc)
        {
            bool bitti = false;
            yield return VeriHazirlayici.Cikar(kaynak, _hedef, h =>
            {
                bitti = true;
                sonuc(h);
            });
            Assert.That(bitti, Is.True, "Çıkarma bitti bildirimi gelmedi");
        }

        private void AyniMi(string kaynak, string hedef)
        {
            foreach (string yol in VeriHazirlayici.DizinOku(File.ReadAllText(Path.Combine(kaynak, VeriHazirlayici.DizinDosyasi))).Yollar)
            {
                string k = Path.Combine(kaynak, yol), h = Path.Combine(hedef, yol);
                Assert.That(File.Exists(h), Is.True, yol + " çıkarılmadı");
                Assert.That(File.ReadAllBytes(h), Is.EqualTo(File.ReadAllBytes(k)), yol + " farklı");
            }
        }

        [UnityTest]
        public IEnumerator Adresten_cikarilan_kopya_kaynakla_ayni_ve_guncelse_yeniden_cikarilmaz()
        {
            Assert.That(VeriHazirlayici.AdresMi(Adres), Is.True);
            string hata = "yok";
            yield return Cikar(Adres, h => hata = h);
            Assert.That(hata, Is.Null);
            AyniMi(_kaynak, _hedef);

            // Güncel kopyaya dokunulmaz: kopyaya eklenen işaret dosyası yerinde kalır.
            string isaret = Path.Combine(_hedef, "isaret.txt");
            File.WriteAllText(isaret, "dokunulmadı");
            yield return Cikar(Adres, h => hata = h);
            Assert.That(hata, Is.Null);
            Assert.That(File.Exists(isaret), Is.True, "Güncel kopya yeniden çıkarıldı");
        }

        [UnityTest]
        public IEnumerator Icerik_degisince_kopya_butunuyle_yenilenir()
        {
            string hata = "yok";
            yield return Cikar(Adres, h => hata = h);
            Assert.That(hata, Is.Null);

            File.Delete(Path.Combine(_kaynak, "veri", "paket_001", "eski.json"));
            File.WriteAllText(Path.Combine(_kaynak, "veri", "paket_001", "bolum_001.json"), "{\"kimlik\": 2}");
            DiziniYaz();
            yield return Cikar(Adres, h => hata = h);

            Assert.That(hata, Is.Null);
            AyniMi(_kaynak, _hedef);
            Assert.That(File.Exists(Path.Combine(_hedef, "veri", "paket_001", "eski.json")), Is.False, "Silinen dosya kopyada kaldı");
            Assert.That(Directory.Exists(_hedef + ".yeni"), Is.False);
        }

        [UnityTest]
        public IEnumerator Eksik_dosya_hata_verir_ve_kopya_tamam_sayilmaz()
        {
            File.Delete(Path.Combine(_kaynak, "parametreler.csv"));
            string hata = null;
            yield return Cikar(Adres, h => hata = h);

            Assert.That(hata, Does.Contain("parametreler.csv"));
            Assert.That(File.Exists(Path.Combine(_hedef, VeriHazirlayici.TamamDosyasi)), Is.False);
        }

        [UnityTest]
        public IEnumerator Gercek_StreamingAssets_adresten_cikarilir()
        {
            string kaynak = VeriHazirlayici.KaynakKok;
            string hata = "yok";
            yield return Cikar(new Uri(kaynak).AbsoluteUri, h => hata = h);

            Assert.That(hata, Is.Null);
            AyniMi(kaynak, _hedef);
            Assert.That(Directory.GetFiles(Path.Combine(_hedef, "veri", "bolumler"), "bolum_*.json").Length, Is.GreaterThan(0));
        }
    }
}
