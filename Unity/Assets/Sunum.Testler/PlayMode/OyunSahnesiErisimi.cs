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
    /// Testin oyuna eriştiği TEK yer (S1-07). Oyunun iç ayrıntıları yalnız burada okunur: kök ve denetleyicinin
    /// derleme içi (internal) üyeleri doğrudan, tahta görünümünün özel alanları yansımayla. S1-12 ile OyunSahnesi,
    /// OyunKoku + BolumDenetleyici'ye ayrıldı; yalnız bu sınıf güncellendi, duman testinin kendisi değişmedi.
    /// </summary>
    internal sealed class OyunSahnesiErisimi : IDisposable
    {
        private const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private OyunKoku _koku;
        private string _gecici;

        /// <summary>Çalışan bölüm oturumu (çekirdek).</summary>
        public BolumOturumu Oturum => Denetleyici.Oturum;

        /// <summary>Tahta görünümü.</summary>
        public TahtaGorunumu Gorunum => Denetleyici.Gorunum;

        /// <summary>Çekirdekteki o anki tahta.</summary>
        public Tahta Tahta => Oturum.Baglam.Tahta;

        /// <summary>Sahne açıldı mı, bölüm başladı mı (Oyun ekranında mı)?</summary>
        public bool BolumBasladi => _koku != null && Denetleyici.Oturum != null && Denetleyici.Asama == BolumAsamasi.Oyun;

        /// <summary>Sahne yüklenirken bir hata kaydedildiyse metni (yoksa null).</summary>
        public string Hata => _koku.Hata ?? Denetleyici.Hata;

        /// <summary>
        /// "Oyun" sahnesini açar. Oyun kökü kendini kurmadıysa (RuntimeInitializeOnLoadMethod yalnız oyunun başında
        /// çalışır) aynı kurma yöntemi çağrılır. Oyuncu kaydı gerçek dosyaya değil geçici bir dosyaya yönlendirilir.
        /// </summary>
        public IEnumerator Ac()
        {
            _gecici = Path.Combine(Path.GetTempPath(), "catroyal_duman_" + Guid.NewGuid().ToString("N"), "oyuncu.json");
            Directory.CreateDirectory(Path.GetDirectoryName(_gecici));

            // Giriş/ana ekran kaplaması akışı örter; testler akışı doğrudan sınar.
            CatRoyal.Sunum.AnaEkran.AnaEkranArayuzu.Etkin = false;
            yield return SceneManager.LoadSceneAsync("Oyun", LoadSceneMode.Single);
            yield return null;

            // Testin kendi sahnesinde oluşmuş eski örnek varsa sahne geçişiyle yok olur; yenisini kur.
            if (UnityEngine.Object.FindAnyObjectByType<OyunKoku>() == null)
            {
                typeof(OyunKoku).GetMethod("KendiniKur", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            }

            _koku = UnityEngine.Object.FindAnyObjectByType<OyunKoku>();
            if (_koku == null)
            {
                throw new InvalidOperationException("OyunKoku kurulamadı.");
            }

            // Start bir sonraki karede çalışır; ondan önce kayıt deposunu geçici dosyaya çevir (temiz oyuncu).
            _koku.Depo = new OyuncuDeposu(_gecici);
        }

        /// <summary>Bölüm öncesi ekrandaki "Başla" işlemi: bölümü başlatır.</summary>
        public void BolumuBaslat() => Denetleyici.BolumuBaslat();

        /// <summary>Başlangıç ekranına gelindi mi (Start bitti, bölüm okundu)?</summary>
        public bool BolumOncesiHazir => _koku != null && Denetleyici.Tanim != null && Denetleyici.Asama == BolumAsamasi.BolumOncesi;

        /// <summary>Sürükleme/dokunma girdisinin yerini tutar: oyuncunun yapacağı hamleyi denetleyicinin hamle işleyicisinden geçirir.</summary>
        public void HamleOyna(Konum cikilan, Konum gidilen)
        {
            // Dünya birimi: sağ +x, yukarı +y. Aynı hücre = dokunma (sürükleme 0).
            var fark = new Vector3(gidilen.Sutun - cikilan.Sutun, -(gidilen.Satir - cikilan.Satir), 0f);
            Denetleyici.HamleyiIslet(cikilan, fark);
        }

        private BolumDenetleyici Denetleyici => _koku.Denetleyici;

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
            if (_koku != null)
            {
                // Çıkış kaydını tetiklemeden oyun kökünü yok et; geçici kayıt zaten atılacak.
                UnityEngine.Object.Destroy(_koku.gameObject);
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
