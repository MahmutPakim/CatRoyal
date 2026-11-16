using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// Ekran ve pencere prefablarının ilk hâlini üretir (S1-16, K2). Üretilen prefablar iskelettir: kök bileşen,
    /// <c>Icerik</c> çocuğu (<see cref="GuvenliAlanUygulayici"/> taşır), tema ile boyanmış panel, düğme ve yazılar. E-Oyun
    /// ve F-Akış ekranlarını bunların üstüne doldurur; görseller gelince yerleşim editörde elle düzeltilir.
    ///
    /// <b>Var olan prefaba dokunulmaz.</b> Dosya varsa atlanır (ne yazılır, ne yeniden kaydedilir); elle düzenlenmiş
    /// prefab güvendedir. Bir iskeleti baştan üretmek için prefab dosyasını (ve <c>.meta</c>'sını) silip menüyü yeniden
    /// çalıştırın. Prefablar <c>Resources</c> altındadır (<see cref="UiPrefablari"/> oradan yükler); sahne dosyası gerekmez.
    ///
    /// Kök bileşen: prefabla aynı adda, <see cref="UiEkrani"/> ya da <see cref="UiPencere"/>'den türeyen bir sınıf varsa o,
    /// yoksa <see cref="YerTutucuEkrani"/> / <see cref="YerTutucuPenceresi"/>.
    /// </summary>
    public static class PrefabUretici
    {
        /// <summary>Prefabların kök klasörü (<c>Resources/CatRoyal/Arayuz</c>; alt klasörler <see cref="UiPrefablari"/>'ndaki yollarla aynıdır).</summary>
        internal const string Kok = "Assets/Sunum/UI/Prefablar/Resources/CatRoyal/Arayuz";

        internal const string EkranKlasoru = Kok + "/Ekranlar";
        internal const string PencereKlasoru = Kok + "/Pencereler";
        internal const string YapiTasiKlasoru = Kok + "/Yapitaslari";

        private const int UiKatmaniNo = 5;

        /// <summary>Üretilecek bir ekran ya da pencere iskeletinin tanımı.</summary>
        internal sealed class Tanim
        {
            public Tanim(string ad, bool pencere, string baslik, string metin, params string[] dugmeler)
            {
                Ad = ad;
                Pencere = pencere;
                BaslikAnahtari = baslik;
                MetinAnahtari = metin;
                DugmeAnahtarlari = dugmeler;
            }

            public string Ad { get; }

            public bool Pencere { get; }

            public string BaslikAnahtari { get; }

            public string MetinAnahtari { get; }

            public string[] DugmeAnahtarlari { get; }

            public string Yol => (Pencere ? PencereKlasoru : EkranKlasoru) + "/" + Ad + ".prefab";
        }

        /// <summary>Yapı taşları: bütün iskeletlerin ve kodla kurulan ekranların ortak parçaları.</summary>
        internal static readonly string[] YapiTasiAdlari = { "UiPanel", "UiDugme", "UiBaslik", "UiMetin" };

        /// <summary>
        /// Ekran ve pencere iskeletleri (E4: S1-17…S1-24). Adlar, ekranı yazacak sınıfların adıdır; yazılan sınıf
        /// prefabdaki yer tutucunun yerine geçer.
        /// </summary>
        internal static readonly IReadOnlyList<Tanim> Tanimlar = new[]
        {
            new Tanim("OyunGostergesiEkrani", false, "yertutucu.baslik", null, "yertutucu.dugme"),
            new Tanim("BolumOncesiEkrani", false, "yertutucu.baslik", null, "yertutucu.dugme"),
            new Tanim("SonucEkrani", false, "yertutucu.baslik", null, "yertutucu.dugme"),
            new Tanim("CikisOnayiPenceresi", true, "pencere.cikis.baslik", "pencere.cikis.metin", "pencere.cikis.devam", "pencere.cikis.cik"),
            new Tanim("EkHamleTeklifiPenceresi", true, "pencere.ek_hamle.baslik", "yertutucu.metin", "yertutucu.dugme", "pencere.ek_hamle.vazgec"),
            new Tanim("OlasiHamleKalmadiPenceresi", true, "sonuc.hamle_yok", "yertutucu.metin", "yertutucu.dugme"),
            new Tanim("GelistiriciPaneli", true, "gelistirici.baslik", "yertutucu.metin", "yertutucu.dugme"),
        };

        /// <summary>Üretimin sonucu: yeni yazılan ve var olduğu için atlanan yollar.</summary>
        public sealed class Sonuc
        {
            public List<string> Uretilenler { get; } = new List<string>();

            public List<string> Atlananlar { get; } = new List<string>();
        }

        [MenuItem("CatRoyal/Arayüz/Prefabları Üret")]
        public static void UretMenu()
        {
            var sonuc = Uret();
            Debug.Log($"CatRoyal prefabları: {sonuc.Uretilenler.Count} üretildi, {sonuc.Atlananlar.Count} var olduğu için atlandı.");
        }

        /// <summary>Batch giriş (<c>-executeMethod</c>): üretir ve sonucu <c>PREFAB_URETICI</c> satırlarıyla yazar.</summary>
        public static void BatchUret()
        {
            var sonuc = Uret();
            foreach (string yol in sonuc.Uretilenler)
            {
                Debug.Log("PREFAB_URETICI uretildi " + yol);
            }

            foreach (string yol in sonuc.Atlananlar)
            {
                Debug.Log("PREFAB_URETICI atlandi " + yol);
            }

            Debug.Log($"PREFAB_URETICI ozet uretilen={sonuc.Uretilenler.Count} atlanan={sonuc.Atlananlar.Count}");
        }

        /// <summary>Eksik prefabları üretir; var olanlara hiç dokunmaz.</summary>
        public static Sonuc Uret()
        {
            var sonuc = new Sonuc();

            // Yazı tipi tema boyaması için gerekir; yoksa yarım prefab yazılıp kalıcı olmasın diye durulur.
            PrefabYaziTipiUretici.YaziTipiniUret();
            var yazi = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PrefabYaziTipiUretici.YaziTipiYolu);
            if (yazi == null)
            {
                Debug.LogError("CatRoyal: Türkçe yazı tipi varlığı yok; prefablar üretilmedi. CatRoyal → Arayüz → Yazı Tipini Üret çalıştırın.");
                return sonuc;
            }

            var tema = UiTema.Varsayilan;
            tema.YaziTipi = yazi;

            foreach (string klasor in new[] { EkranKlasoru, PencereKlasoru, YapiTasiKlasoru })
            {
                Directory.CreateDirectory(klasor);
            }

            bool degisti = false;
            foreach (string ad in YapiTasiAdlari)
            {
                string yol = YapiTasiKlasoru + "/" + ad + ".prefab";
                if (File.Exists(yol))
                {
                    sonuc.Atlananlar.Add(yol);
                    continue;
                }

                var nesne = YapiTasiKur(ad, tema);
                Kaydet(nesne, yol);
                sonuc.Uretilenler.Add(yol);
                degisti = true;
            }

            foreach (var tanim in Tanimlar)
            {
                if (File.Exists(tanim.Yol))
                {
                    sonuc.Atlananlar.Add(tanim.Yol);
                    continue;
                }

                var nesne = IskeletKur(tanim, tema);
                Kaydet(nesne, tanim.Yol);
                sonuc.Uretilenler.Add(tanim.Yol);
                degisti = true;
            }

            if (degisti)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            return sonuc;
        }

        private static void Kaydet(GameObject kok, string yol)
        {
            PrefabUtility.SaveAsPrefabAsset(kok, yol);
            UnityEngine.Object.DestroyImmediate(kok);
        }

        // ------------------------------------------------------------------ İskeletler

        private static GameObject IskeletKur(Tanim tanim, UiTema tema)
        {
            var kok = Dolduran(tanim.Ad, null);
            kok.AddComponent(KokBilesenTuru(tanim));
            kok.AddComponent<CanvasGroup>();

            if (!tanim.Pencere)
            {
                var arkaplan = Dolduran("Arkaplan", kok.transform);
                var resim = arkaplan.AddComponent<Image>();
                resim.color = tema.Arkaplan;
                resim.raycastTarget = false;
            }

            var icerik = Dolduran(UiGorunumu.IcerikAdi, kok.transform);
            icerik.AddComponent<GuvenliAlanUygulayici>();

            if (tanim.Pencere)
            {
                PencereIcerigiKur(tanim, tema, icerik.transform);
            }
            else
            {
                EkranIcerigiKur(tanim, tema, icerik.transform);
            }

            return kok;
        }

        private static void EkranIcerigiKur(Tanim tanim, UiTema tema, Transform icerik)
        {
            // Üstte başlık, altta bir düğme; gerisi ekranı yazanın.
            var baslik = YapiTasiKur("UiBaslik", tema);
            baslik.transform.SetParent(icerik, false);
            Anahtarla(baslik, tanim.BaslikAnahtari);
            var br = (RectTransform)baslik.transform;
            br.anchorMin = new Vector2(0f, 1f);
            br.anchorMax = new Vector2(1f, 1f);
            br.pivot = new Vector2(0.5f, 1f);
            br.sizeDelta = new Vector2(0f, tema.BaslikBoyutu * 1.6f);
            br.anchoredPosition = new Vector2(0f, -tema.KenarBoslugu);

            foreach (string anahtar in tanim.DugmeAnahtarlari)
            {
                var dugme = YapiTasiKur("UiDugme", tema);
                dugme.transform.SetParent(icerik, false);
                Anahtarla(dugme.GetComponentInChildren<TMP_Text>().gameObject, anahtar);
                var dr = (RectTransform)dugme.transform;
                dr.anchorMin = new Vector2(0f, 0f);
                dr.anchorMax = new Vector2(1f, 0f);
                dr.pivot = new Vector2(0.5f, 0f);
                dr.sizeDelta = new Vector2(-2f * tema.KenarBoslugu, tema.DugmeYuksekligi);
                dr.anchoredPosition = new Vector2(0f, tema.KenarBoslugu);
            }
        }

        private static void PencereIcerigiKur(Tanim tanim, UiTema tema, Transform icerik)
        {
            // Ortada, genişliği temadan gelen, yüksekliği içeriğe uyan panel: başlık, metin, düğmeler alt alta.
            var panel = YapiTasiKur("UiPanel", tema);
            panel.transform.SetParent(icerik, false);
            var pr = (RectTransform)panel.transform;
            pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(tema.PencereGenisligi, 0f);
            pr.anchoredPosition = Vector2.zero;

            var yerlesim = panel.AddComponent<VerticalLayoutGroup>();
            int kenar = Mathf.RoundToInt(tema.Aralik);
            yerlesim.padding = new RectOffset(kenar, kenar, kenar, kenar);
            yerlesim.spacing = tema.Aralik;
            yerlesim.childAlignment = TextAnchor.UpperCenter;
            yerlesim.childControlWidth = true;
            yerlesim.childControlHeight = true;
            yerlesim.childForceExpandWidth = true;
            yerlesim.childForceExpandHeight = false;
            panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var baslik = YapiTasiKur("UiBaslik", tema);
            baslik.transform.SetParent(panel.transform, false);
            Anahtarla(baslik, tanim.BaslikAnahtari);

            if (tanim.MetinAnahtari != null)
            {
                var metin = YapiTasiKur("UiMetin", tema);
                metin.transform.SetParent(panel.transform, false);
                Anahtarla(metin, tanim.MetinAnahtari);
            }

            foreach (string anahtar in tanim.DugmeAnahtarlari)
            {
                var dugme = YapiTasiKur("UiDugme", tema);
                dugme.transform.SetParent(panel.transform, false);
                Anahtarla(dugme.GetComponentInChildren<TMP_Text>().gameObject, anahtar);
            }
        }

        /// <summary>Prefabla aynı adda türetilmiş bir ekran/pencere sınıfı varsa onu, yoksa yer tutucuyu verir.</summary>
        internal static Type KokBilesenTuru(Tanim tanim)
        {
            Type taban = tanim.Pencere ? typeof(UiPencere) : typeof(UiEkrani);
            var bulunan = TypeCache.GetTypesDerivedFrom(taban)
                .FirstOrDefault(t => !t.IsAbstract && t.Name == tanim.Ad);
            if (bulunan != null)
            {
                return bulunan;
            }

            return tanim.Pencere ? typeof(YerTutucuPenceresi) : typeof(YerTutucuEkrani);
        }

        // ------------------------------------------------------------------ Yapı taşları (tema ile boyalı)

        /// <summary>Ad: UiPanel, UiDugme, UiBaslik ya da UiMetin. Sahnede (kök olarak) yeni bir nesne kurar.</summary>
        internal static GameObject YapiTasiKur(string ad, UiTema tema)
        {
            switch (ad)
            {
                case "UiPanel":
                {
                    var nesne = Nesne(ad, null);
                    Boya(nesne.AddComponent<Image>(), tema, UiAnahtarlari.Panel, tema.Panel);
                    ((RectTransform)nesne.transform).sizeDelta = new Vector2(tema.PencereGenisligi, 480f);
                    return nesne;
                }

                case "UiDugme":
                {
                    var nesne = Nesne(ad, null);
                    var resim = nesne.AddComponent<Image>();
                    Boya(resim, tema, UiAnahtarlari.Dugme, tema.Dugme);
                    var dugme = nesne.AddComponent<Button>();
                    dugme.targetGraphic = resim;
                    dugme.transition = Selectable.Transition.ColorTint;
                    var renkler = dugme.colors;
                    renkler.normalColor = Color.white;
                    renkler.highlightedColor = Color.white;
                    renkler.selectedColor = Color.white;
                    renkler.pressedColor = Oran(tema.DugmeBasili, tema.Dugme);
                    renkler.disabledColor = Oran(tema.DugmePasif, tema.Dugme);
                    renkler.fadeDuration = 0.08f;
                    dugme.colors = renkler;

                    var yerlesim = nesne.AddComponent<LayoutElement>();
                    yerlesim.minHeight = tema.DugmeYuksekligi;
                    yerlesim.preferredHeight = tema.DugmeYuksekligi;
                    ((RectTransform)nesne.transform).sizeDelta = new Vector2(tema.PencereGenisligi * 0.6f, tema.DugmeYuksekligi);

                    var yazi = YaziKur("Metin", nesne.transform, tema, tema.GovdeBoyutu, tema.DugmeMetni, "yertutucu.dugme");
                    yazi.fontStyle = FontStyles.Bold;
                    return nesne;
                }

                case "UiBaslik":
                {
                    var yazi = YaziKur(ad, null, tema, tema.BaslikBoyutu, tema.Metin, "yertutucu.baslik");
                    yazi.fontStyle = FontStyles.Bold;
                    return yazi.gameObject;
                }

                case "UiMetin":
                    return YaziKur(ad, null, tema, tema.GovdeBoyutu, tema.Metin, "yertutucu.metin").gameObject;

                default:
                    throw new ArgumentException("Bilinmeyen yapı taşı: " + ad, nameof(ad));
            }
        }

        private static TextMeshProUGUI YaziKur(string ad, Transform ebeveyn, UiTema tema, float boyut, Color renk, string anahtar)
        {
            var nesne = Nesne(ad, ebeveyn);
            if (ebeveyn != null)
            {
                UiAraclari.Doldur((RectTransform)nesne.transform);
            }

            var yazi = nesne.AddComponent<TextMeshProUGUI>();
            tema.Yazdir(yazi, boyut, renk);
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.textWrappingMode = TextWrappingModes.Normal;
            yazi.raycastTarget = false;

            var baglayici = nesne.AddComponent<MetinBaglayici>();
            baglayici.Anahtar = anahtar;
            return yazi;
        }

        /// <summary>Yazının tablo anahtarını değiştirir ve yazıyı yeniler.</summary>
        private static void Anahtarla(GameObject yazi, string anahtar)
        {
            yazi.GetComponent<MetinBaglayici>().Anahtar = anahtar;
        }

        private static void Boya(Image hedef, UiTema tema, string anahtar, Color yerTutucu)
        {
            tema.Boya(hedef, anahtar, yerTutucu);
        }

        private static Color Oran(Color hedef, Color taban)
        {
            float Kanal(float a, float b) => b <= 0.0001f ? 1f : Mathf.Clamp01(a / b);
            return new Color(Kanal(hedef.r, taban.r), Kanal(hedef.g, taban.g), Kanal(hedef.b, taban.b), 1f);
        }

        private static GameObject Nesne(string ad, Transform ebeveyn)
        {
            var nesne = new GameObject(ad, typeof(RectTransform)) { layer = UiKatmaniNo };
            if (ebeveyn != null)
            {
                nesne.transform.SetParent(ebeveyn, false);
            }

            return nesne;
        }

        private static GameObject Dolduran(string ad, Transform ebeveyn)
        {
            var nesne = Nesne(ad, ebeveyn);
            UiAraclari.Doldur((RectTransform)nesne.transform);
            return nesne;
        }
    }
}
