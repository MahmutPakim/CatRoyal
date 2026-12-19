using System;
using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Ekran ve pencere prefablarını yükleyip yöneticiye bağlar (S1-16, K2). Prefablar prefab üretici betiğinin
    /// (<c>CatRoyal → Arayüz → Prefabları Üret</c>) yarattığı iskeletlerdir; çalışma anında <c>Resources</c>'tan okunur,
    /// sahneye bağlama gerekmez. Yollar: <c>CatRoyal/Arayuz/Ekranlar/&lt;Ad&gt;</c>, <c>CatRoyal/Arayuz/Pencereler/&lt;Ad&gt;</c>,
    /// <c>CatRoyal/Arayuz/Yapitaslari/&lt;Ad&gt;</c>. Ad varsayılan olarak bileşen sınıfının adıdır.
    ///
    /// <code>
    /// var ekran = UiPrefablari.EkranOrnekle&lt;OyunGostergesiEkrani&gt;(yonetici);   // kayıtlı, gizli
    /// yonetici.EkranaGec(ekran);
    /// UiPrefablari.PencereAc&lt;CikisOnayiPenceresi&gt;(yonetici, p =&gt; p.Hazirla(...));
    /// </code>
    /// </summary>
    public static class UiPrefablari
    {
        public const string EkranKlasoru = "CatRoyal/Arayuz/Ekranlar";
        public const string PencereKlasoru = "CatRoyal/Arayuz/Pencereler";
        public const string YapiTasiKlasoru = "CatRoyal/Arayuz/Yapitaslari";

        /// <summary>Resources yolundaki prefab; yoksa null.</summary>
        public static GameObject Yukle(string klasor, string ad) => Resources.Load<GameObject>(klasor + "/" + ad);

        /// <summary>Ekran prefabını örnekler, yöneticiye kaydeder ve gizli bırakır (geçişi çağıran yapar).</summary>
        public static T EkranOrnekle<T>(EkranYoneticisi yonetici, string ad = null) where T : UiEkrani
        {
            var ekran = Ornekle<T>(yonetici, EkranKlasoru, ad, UiKatmani.Ekran);
            yonetici.EkranEkle(ekran);
            return ekran;
        }

        /// <summary>Pencere prefabını örnekler, <paramref name="hazirla"/> ile doldurulmasına izin verir ve en üste açar.</summary>
        public static T PencereAc<T>(EkranYoneticisi yonetici, Action<T> hazirla = null, string ad = null) where T : UiPencere
        {
            var pencere = Ornekle<T>(yonetici, PencereKlasoru, ad, UiKatmani.Pencere);
            pencere.Bagla(yonetici, yonetici.Katman(UiKatmani.Pencere));
            hazirla?.Invoke(pencere);
            yonetici.PencereAc(pencere);
            return pencere;
        }

        /// <summary>
        /// Yapı taşı prefabını (<c>UiPanel</c>, <c>UiDugme</c>, <c>UiBaslik</c>, <c>UiMetin</c>) örnekler: tema ile boyalı,
        /// yazı tipi bağlı. Kodla kurulan ekranlar düğme ve yazıyı sıfırdan boyamak yerine bunu kullanabilir.
        /// </summary>
        public static GameObject YapiTasiOrnekle(string ad, Transform ebeveyn)
        {
            var prefab = Yukle(YapiTasiKlasoru, ad);
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    $"Yapı taşı prefabı yok: Resources/{YapiTasiKlasoru}/{ad}. Menüden CatRoyal → Arayüz → Prefabları Üret çalıştırın.");
            }

            var nesne = UnityEngine.Object.Instantiate(prefab, ebeveyn, false);
            CerceveyiTazele(nesne, ad, UiTema.Varsayilan);
            return nesne;
        }

        /// <summary>
        /// Prefab üretildiğinde görsel dosyası yoksa çerçeve düz renkli kaydedilir. Dosya sonradan geldiyse panel ve
        /// düğme çerçevesi örneklenirken temadan yeniden boyanır; prefabı yeniden üretmek gerekmez.
        /// </summary>
        private static void CerceveyiTazele(GameObject nesne, string ad, UiTema tema)
        {
            string anahtar = ad == "UiPanel" ? UiAnahtarlari.Panel : ad == "UiDugme" ? UiAnahtarlari.Dugme : null;
            var resim = anahtar != null ? nesne.GetComponent<UnityEngine.UI.Image>() : null;
            if (resim != null && resim.sprite == null)
            {
                tema.Boya(resim, anahtar, resim.color);
            }
        }

        private static T Ornekle<T>(EkranYoneticisi yonetici, string klasor, string ad, UiKatmani katman) where T : UiGorunumu
        {
            if (yonetici == null)
            {
                throw new ArgumentNullException(nameof(yonetici));
            }

            ad = ad ?? typeof(T).Name;
            var prefab = Yukle(klasor, ad);
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    $"Prefab yok: Resources/{klasor}/{ad}. Menüden CatRoyal → Arayüz → Prefabları Üret çalıştırın.");
            }

            var nesne = UnityEngine.Object.Instantiate(prefab, yonetici.Katman(katman), false);
            nesne.name = ad;
            nesne.SetActive(false);
            var bilesen = nesne.GetComponent<T>();
            if (bilesen == null)
            {
                UnityEngine.Object.Destroy(nesne);
                throw new InvalidOperationException(
                    $"{ad} prefabının kökünde {typeof(T).Name} bileşeni yok (iskelette YerTutucu bileşeni durur; yerine {typeof(T).Name} ekleyin).");
            }

            return bilesen;
        }
    }
}
