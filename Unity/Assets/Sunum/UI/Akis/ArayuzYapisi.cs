using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>
    /// F-Akış ekranlarının ve pencerelerinin ortak kurma yardımcıları: yapı taşı prefablarından (UiMetin, UiDugme,
    /// UiPanel) yazı, düğme ve düzen satırları kurar. Kural içermez.
    /// </summary>
    internal static class ArayuzYapisi
    {
        /// <summary>Prefab iskeletinin içeriğini boşaltır (kök bileşen kalır); içerik kodla yeniden kurulur.</summary>
        public static void IcerigiTemizle(RectTransform icerik)
        {
            for (int i = icerik.childCount - 1; i >= 0; i--)
            {
                var cocuk = icerik.GetChild(i).gameObject;
                cocuk.SetActive(false);
                UnityEngine.Object.Destroy(cocuk);
            }
        }

        public static RectTransform Dikey(Transform ebeveyn, string ad, float aralik, RectOffset pay, bool sigdir)
        {
            var rt = YeniSatir(ebeveyn, ad);
            var grup = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            grup.padding = pay;
            grup.spacing = aralik;
            grup.childAlignment = TextAnchor.UpperCenter;
            grup.childControlWidth = true;
            grup.childControlHeight = true;
            grup.childForceExpandWidth = true;
            grup.childForceExpandHeight = false;
            if (sigdir)
            {
                rt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            return rt;
        }

        public static RectTransform Yatay(Transform ebeveyn, string ad, float aralik)
        {
            var rt = YeniSatir(ebeveyn, ad);
            var grup = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            grup.spacing = aralik;
            grup.childAlignment = TextAnchor.MiddleCenter;
            grup.childControlWidth = true;
            grup.childControlHeight = true;
            grup.childForceExpandWidth = true;
            grup.childForceExpandHeight = false;
            return rt;
        }

        private static RectTransform YeniSatir(Transform ebeveyn, string ad)
        {
            var nesne = new GameObject(ad, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)nesne.transform;
            rt.SetParent(ebeveyn, false);
            return rt;
        }

        /// <summary>Üstte yapışık, genişliği ebeveynine eşit, yüksekliği içeriğine uyan sütun.</summary>
        public static void UstteYapistir(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        /// <summary>Altta yapışık, genişliği ebeveynine eşit, yüksekliği içeriğine uyan sütun.</summary>
        public static void AltaYapistir(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        /// <summary>Metin kurar. Tablo anahtarı bağlanmaz: metni çağıran koyar (<c>text</c>).</summary>
        public static TMP_Text Yazi(Transform ebeveyn, string ad, UiTema tema, float boyut, Color renk, bool kalin = false)
        {
            var nesne = UiPrefablari.YapiTasiOrnekle("UiMetin", ebeveyn);
            nesne.name = ad;
            var baglayici = nesne.GetComponent<MetinBaglayici>();
            if (baglayici != null)
            {
                baglayici.Anahtar = null;
            }

            var yazi = nesne.GetComponent<TMP_Text>();
            tema.Yazdir(yazi, boyut, renk);
            yazi.fontStyle = kalin ? FontStyles.Bold : FontStyles.Normal;
            yazi.text = string.Empty;
            return yazi;
        }

        /// <summary>Düğme kurar; yazısı <see cref="DugmeYazisi"/> ile okunur.</summary>
        public static Button Dugme(Transform ebeveyn, string ad, UiTema tema, float yukseklik, float boyut, UnityAction tikla)
        {
            var nesne = UiPrefablari.YapiTasiOrnekle("UiDugme", ebeveyn);
            nesne.name = ad;
            var yerlesim = nesne.GetComponent<LayoutElement>();
            if (yerlesim != null)
            {
                yerlesim.minHeight = yukseklik;
                yerlesim.preferredHeight = yukseklik;
            }

            var yazi = nesne.GetComponentInChildren<TMP_Text>();
            var baglayici = yazi.GetComponent<MetinBaglayici>();
            if (baglayici != null)
            {
                baglayici.Anahtar = null;
            }

            yazi.fontSize = boyut;
            yazi.text = string.Empty;
            UiSusu.Kenarla(yazi, 0.24f);
            // Yazı alt dudağın değil, kabarık yüzün ortasında durur.
            yazi.margin = new Vector4(0f, 0f, 0f, yukseklik * 0.09f);

            var dugme = nesne.GetComponent<Button>();
            // Pasif düğme rengini görselden alır (gri çeşit); prefabın pasif tonu yalnız hafifçe karartır.
            var renkler = dugme.colors;
            renkler.disabledColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            dugme.colors = renkler;
            BasmaEfekti.Ekle(dugme);
            if (tikla != null)
            {
                dugme.onClick.AddListener(tikla);
            }

            return dugme;
        }

        public static TMP_Text DugmeYazisi(Button dugme) => dugme.GetComponentInChildren<TMP_Text>(true);

        /// <summary>
        /// Düğmenin durum rengi: temadaki renge karşılık gelen düğme görseli (yeşil, kırmızı, mavi, turuncu, gri)
        /// konur; görsel yoksa düz renk.
        /// </summary>
        public static void DugmeRengi(Button dugme, Color renk)
        {
            var tema = UiTema.Varsayilan;
            UiSusu.Boya(dugme, tema, UiSusu.TurBul(tema, renk));
        }

        /// <summary>Ortada, genişliği temadan gelen, yüksekliği içeriğine uyan pencere paneli.</summary>
        public static RectTransform PencerePaneli(RectTransform icerik, UiTema tema)
        {
            var panel = UiPrefablari.YapiTasiOrnekle("UiPanel", icerik);
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(tema.PencereGenisligi, 0f);
            rt.anchoredPosition = Vector2.zero;

            var yerlesim = panel.AddComponent<VerticalLayoutGroup>();
            int kenar = Mathf.RoundToInt(tema.Aralik);
            yerlesim.padding = new RectOffset(kenar * 2, kenar * 2, kenar, kenar * 2);
            yerlesim.spacing = tema.Aralik;
            yerlesim.childAlignment = TextAnchor.UpperCenter;
            yerlesim.childControlWidth = true;
            yerlesim.childControlHeight = true;
            yerlesim.childForceExpandWidth = true;
            yerlesim.childForceExpandHeight = false;
            panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rt;
        }

        /// <summary>Pencerede yan yana ortalanan, kendi boylarını koruyan simgelerin satırı (ödül, kayıp).</summary>
        public static RectTransform SimgeSatiri(Transform panel, string ad, float yukseklik)
        {
            var satir = Yatay(panel, ad, 20f);
            var grup = satir.GetComponent<HorizontalLayoutGroup>();
            grup.childControlWidth = false;
            grup.childControlHeight = false;
            grup.childForceExpandWidth = false;
            var yer = satir.gameObject.AddComponent<LayoutElement>();
            yer.minHeight = yukseklik;
            yer.preferredHeight = yukseklik;
            return satir;
        }

        /// <summary><see cref="SimgeSatiri"/> içinde sabit boylu kutu.</summary>
        public static RectTransform SimgeKutusu(RectTransform satir, string ad, float en, float boy)
        {
            var kutu = UiAraclari.Ac(ad, satir);
            kutu.anchorMin = kutu.anchorMax = new Vector2(0.5f, 0.5f);
            kutu.sizeDelta = new Vector2(en, boy);
            return kutu;
        }

        /// <summary>Oyun göstergesindekiyle aynı hamle madalyonu, <see cref="SimgeSatiri"/> içinde; sayısını döndürür.</summary>
        public static TMP_Text HamleMadalyonu(RectTransform satir, UiTema tema, float boy)
        {
            const float Boy = GostergeParcalari.MadalyonBoyu;
            var alan = UiAraclari.Ac("Alan", SimgeKutusu(satir, "Madalyon", boy, boy));
            alan.anchorMin = alan.anchorMax = new Vector2(0.5f, 0.5f);
            alan.sizeDelta = new Vector2(Boy, Boy);
            alan.localScale = new Vector3(boy / Boy, boy / Boy, 1f);
            var madalyon = alan.gameObject.AddComponent<Image>();
            tema.Boya(madalyon, UiAnahtarlari.Madalyon, tema.Arkaplan);
            madalyon.raycastTarget = false;
            GostergeParcalari.MadalyonEtiketi(madalyon, tema, "HamleEtiketi", Metinler.Al("oyun.hamle_etiketi"));
            return GostergeParcalari.MadalyonSayisi(madalyon, tema, "Hamle");
        }

        /// <summary>Vazgeçmenin bedeli: büyük kalp ve köşesinde "-1".</summary>
        public static RectTransform CanKaybi(Transform panel, UiTema tema)
        {
            var satir = SimgeSatiri(panel, "CanKaybi", 156f);
            var kalp = SimgeKutusu(satir, "Kalp", 156f, 156f);
            UiSusu.Simge(kalp, tema, UiAnahtarlari.SimgeKalp);
            var alan = UiAraclari.Ac("Adet", kalp);
            alan.anchorMin = new Vector2(0.5f, -0.04f);
            alan.anchorMax = new Vector2(1.2f, 0.46f);
            var yazi = GostergeParcalari.Yazi(tema, "Adet", alan, tema.BaslikBoyutu * 1.2f, tema.Metin);
            yazi.fontStyle = FontStyles.Bold;
            yazi.text = Metinler.Al("can.kayip");
            UiSusu.Kenarla(yazi, 0.3f);
            return satir;
        }

        /// <summary>Panelin üst kenarından bakan kral; panelin düzenine girmez. Görseli yoksa null.</summary>
        public static KralKarakteri PencereKrali(RectTransform panel, UiTema tema, KralHali hal, bool dokunulur = false)
        {
            var alan = UiAraclari.Ac("Kral", panel);
            alan.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            alan.anchorMin = alan.anchorMax = new Vector2(0.5f, 1f);
            alan.pivot = new Vector2(0.5f, 0f);
            alan.sizeDelta = new Vector2(520f, 520f);
            alan.anchoredPosition = new Vector2(0f, -22f); // pençeler çerçevenin altın kenarına basar
            var kral = KralKarakteri.Kur(alan, tema, dokunulur);
            if (kral != null)
            {
                kral.TemelHal = hal;
            }

            return kral;
        }

        /// <summary>Pencere panelinin kurdeleli başlığı (panelin ilk öğesi olarak çağrılır).</summary>
        public static TMP_Text PencereBasligi(Transform panel, UiTema tema) => UiSusu.SeritBaslik(panel, tema, "Baslik", 150f);

        public static void Metin(TMP_Text yazi, string metin)
        {
            if (yazi.text != metin)
            {
                yazi.text = metin;
            }
        }

        public static void Goster(Component bilesen, bool goster)
        {
            if (bilesen.gameObject.activeSelf != goster)
            {
                bilesen.gameObject.SetActive(goster);
            }
        }
    }
}
