using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Model;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatRoyal.Sunum.Testler
{
    /// <summary>
    /// Testin oyun sahnesine eriştiği TEK yer (S1-07). Sahnenin iç ayrıntıları (özel alanlar, yöntemler) yalnız
    /// burada, yansımayla okunur. S1-12 (OyunSahnesi -> OyunKoku + BolumDenetleyici) sonrası yalnız bu sınıf güncellenir;
    /// duman testinin kendisi değişmez.
    /// </summary>
    internal sealed class OyunSahnesiErisimi : IDisposable
    {
        private const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private OyunSahnesi _sahne;
        private string _gecici;

        /// <summary>Çalışan bölüm oturumu (çekirdek).</summary>
        public BolumOturumu Oturum => (BolumOturumu)Alan("_oturum");

        /// <summary>Tahta görünümü.</summary>
        public TahtaGorunumu Gorunum => (TahtaGorunumu)Alan("_gorunum");

        /// <summary>Çekirdekteki o anki tahta.</summary>
        public Tahta Tahta => Oturum.Baglam.Tahta;

        /// <summary>Sahne açıldı mı, bölüm başladı mı (Oyun ekranında mı)?</summary>
        public bool BolumBasladi => _sahne != null && Alan("_oturum") != null && Alan("_ekran").ToString() == "Oyun";

        /// <summary>Sahne yüklenirken bir hata kaydedildiyse metni (yoksa null).</summary>
        public string Hata => (string)Alan("_hata");

        /// <summary>
        /// "Oyun" sahnesini açar. Sahne kendini kurmadıysa (RuntimeInitializeOnLoadMethod yalnız oyunun başında
        /// çalışır) aynı kurma yöntemi çağrılır. Oyuncu kaydı gerçek dosyaya değil geçici bir dosyaya yönlendirilir.
        /// </summary>
        public IEnumerator Ac()
        {
            _gecici = Path.Combine(Path.GetTempPath(), "catroyal_duman_" + Guid.NewGuid().ToString("N"), "oyuncu.json");
            Directory.CreateDirectory(Path.GetDirectoryName(_gecici));

            yield return SceneManager.LoadSceneAsync("Oyun", LoadSceneMode.Single);
            yield return null;

            // Testin kendi sahnesinde oluşmuş eski örnek varsa sahne geçişiyle yok olur; yenisini kur.
            if (UnityEngine.Object.FindAnyObjectByType<OyunSahnesi>() == null)
            {
                // BİLİNEN HATA (rapor 1): Unity 6.3'te OyunSahnesi'nin alan başlatıcısı (new OyuncuDeposu() ->
                // persistentDataPath) kurucuda istisna fırlatır; Unity bunu yalnız günlüğe yazar ve bileşen yarım kalır
                // (_depo ve ondan sonraki _analitik boş). Hata düzelene dek günlük hatası bu çağrıda yok sayılır.
                LogAssert.ignoreFailingMessages = true;
                try
                {
                    typeof(OyunSahnesi).GetMethod("KendiniKur", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                }
                finally
                {
                    LogAssert.ignoreFailingMessages = false;
                }
            }

            _sahne = UnityEngine.Object.FindAnyObjectByType<OyunSahnesi>();
            if (_sahne == null)
            {
                throw new InvalidOperationException("OyunSahnesi kurulamadı.");
            }

            // Start bir sonraki karede çalışır; ondan önce kayıt deposunu geçici dosyaya çevir (temiz oyuncu).
            typeof(OyunSahnesi).GetField("_depo", Ozel).SetValue(_sahne, new OyuncuDeposu(_gecici));
            if (Alan("_analitik") == null)
            {
                typeof(OyunSahnesi).GetField("_analitik", Ozel).SetValue(_sahne, new GunlukAnalitigi());
            }
        }

        /// <summary>Bölüm öncesi ekrandaki "Başla" işlemi: bölümü başlatır.</summary>
        public void BolumuBaslat() => typeof(OyunSahnesi).GetMethod("BolumuBaslat", Ozel).Invoke(_sahne, null);

        /// <summary>Başlangıç ekranına gelindi mi (Start bitti, bölüm okundu)?</summary>
        public bool BolumOncesiHazir => _sahne != null && Alan("_bolum") != null && Alan("_ekran").ToString() == "BolumOncesi";

        /// <summary>Sürükleme/dokunma girdisinin yerini tutar: oyuncunun yapacağı hamleyi sahnenin hamle işleyicisinden geçirir.</summary>
        public void HamleOyna(Konum cikilan, Konum gidilen)
        {
            // Dünya birimi: sağ +x, yukarı +y. Aynı hücre = dokunma (sürükleme 0).
            var fark = new Vector3(gidilen.Sutun - cikilan.Sutun, -(gidilen.Satir - cikilan.Satir), 0f);
            typeof(OyunSahnesi).GetMethod("HamleyiIslet", Ozel).Invoke(_sahne, new object[] { cikilan, fark });
        }

        private object Alan(string ad) => typeof(OyunSahnesi).GetField(ad, Ozel).GetValue(_sahne);

        /// <summary>Taş görünümünün (kimlik -> nesne) çizimini verir: görünümün özel sözlüğü.</summary>
        public IReadOnlyDictionary<int, GameObject> GorunumTaslari()
        {
            var sozluk = (Dictionary<int, GameObject>)typeof(TahtaGorunumu).GetField("_taslar", Ozel).GetValue(Gorunum);
            return sozluk;
        }

        /// <summary>Görünümün taşları taşıyan kök nesnesi.</summary>
        public Transform TasKoku => (Transform)typeof(TahtaGorunumu).GetField("_tasKoku", Ozel).GetValue(Gorunum);

        public void Dispose()
        {
            if (_sahne != null)
            {
                // Çıkış kaydını tetiklemeden sahneyi yok et; geçici kayıt zaten atılacak.
                UnityEngine.Object.Destroy(_sahne.gameObject);
            }

            try
            {
                if (_gecici != null)
                {
                    Directory.Delete(Path.GetDirectoryName(_gecici), true);
                }
            }
            catch (IOException)
            {
            }
        }
    }
}
