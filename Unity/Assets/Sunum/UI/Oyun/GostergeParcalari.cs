using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>
    /// Oyun göstergesi (<see cref="OyunGostergesiEkrani"/>) ile mini oyun göstergesinin ortak parçaları: ekranın üstüne
    /// yapışık altın kenarlı şerit, iki yandaki madalyonlar, başlıklı plaket ve çubuk. Ölçüler tuval birimidir
    /// (1080 genişlik); iki gösterge de aynı yerleşimi kullanır.
    /// </summary>
    internal static class GostergeParcalari
    {
        /// <summary>Gösterge sütununun en geniş hâli (geniş ekranda ortalanır).</summary>
        public const float SutunGenisligi = 1080f;

        /// <summary>Şeridin renkli gövdesinin yüksekliği; madalyonlar ve plaket altından taşar.</summary>
        public const float GovdeYuksekligi = 292f;

        public const float MadalyonBoyu = 262f;

        /// <summary>Plaketin sütundaki sol ve sağ kenarı; uçları madalyonların arkasına girer.</summary>
        public const float PlaketSolu = 226f;
        public const float PlaketSagi = 854f;

        private const float MadalyonUstu = 122f;
        private const float MadalyonKenari = 14f;

        /// <summary>Madalyondaki küçük etiketin rengi.</summary>
        private static readonly Color EtiketRengi = new Color(0.93f, 0.84f, 1f);

        // ------------------------------------------------------------------ Şerit

        /// <summary>
        /// Üst şeridin zeminini ve altın kenarını çizer, ortalı sütununu döndürür. Şeridin tamamı dokunmayı tutar.
        /// <paramref name="zemin"/>: rengi değişebilen gövde (zor bölüm).
        /// </summary>
        public static RectTransform UstSerit(RectTransform serit, UiTema tema, out Image zemin)
        {
            var engel = serit.gameObject.AddComponent<Image>();
            engel.color = Color.clear;
            engel.raycastTarget = true;

            // Renkli gövde çentiğin altına da uzanır; altın kenarı ayrı çizilir, zorluk rengiyle kararmaz.
            zemin = SeritParcasi(serit, tema, "Zemin", UiAnahtarlari.GostergeZemin, GovdeYuksekligi, ustte: true);
            zemin.color = tema.Panel;
            SeritParcasi(serit, tema, "Kenar", UiAnahtarlari.GostergeKenar, GovdeYuksekligi, ustte: true);

            var sutun = UiAraclari.Ac("Sutun", serit);
            sutun.anchorMin = new Vector2(0.5f, 0f);
            sutun.anchorMax = new Vector2(0.5f, 1f);
            sutun.sizeDelta = new Vector2(SutunGenisligi, 0f);
            return sutun;
        }

        /// <summary>Ekranın kenarına yapışık, dışarı doğru uzayan şerit parçası (alt şerit için ters çevrilir).</summary>
        public static Image SeritParcasi(RectTransform serit, UiTema tema, string ad, string anahtar, float yukseklik, bool ustte)
        {
            const float Tasma = 260f;
            var alan = UiAraclari.Ac(ad, serit);
            float y = ustte ? 1f : 0f;
            alan.anchorMin = new Vector2(0f, y);
            alan.anchorMax = new Vector2(1f, y);
            alan.pivot = new Vector2(0.5f, 0.5f);
            alan.sizeDelta = new Vector2(16f, yukseklik + Tasma);
            alan.anchoredPosition = new Vector2(0f, (ustte ? 1f : -1f) * (Tasma - yukseklik) * 0.5f);
            if (!ustte)
            {
                alan.localScale = new Vector3(1f, -1f, 1f);
            }

            var resim = alan.gameObject.AddComponent<Image>();
            if (!tema.Boya(resim, anahtar, tema.Panel) && anahtar == UiAnahtarlari.GostergeKenar)
            {
                resim.enabled = false;
            }

            resim.raycastTarget = false;
            return resim;
        }

        // ------------------------------------------------------------------ Kutular ve yazılar

        /// <summary>Sütunda sol üst köşesi ve boyutu verilen kutu.</summary>
        public static RectTransform Kutu(RectTransform sutun, string ad, float x, float y, float en, float boy)
        {
            var kutu = UiAraclari.Ac(ad, sutun);
            kutu.anchorMin = kutu.anchorMax = new Vector2(0f, 1f);
            kutu.pivot = new Vector2(0f, 1f);
            kutu.sizeDelta = new Vector2(en, boy);
            kutu.anchoredPosition = new Vector2(x, -y);
            return kutu;
        }

        /// <summary>Kutunun dikeyde [alt, ust] oranındaki parçası, tam genişlikte.</summary>
        public static RectTransform ParcaAl(RectTransform kutu, float alt, float ust)
        {
            var parca = UiAraclari.Ac("Parca", kutu);
            parca.anchorMin = new Vector2(0f, alt);
            parca.anchorMax = new Vector2(1f, ust);
            return parca;
        }

        public static TMP_Text Yazi(UiTema tema, string ad, RectTransform alan, float boyut, Color renk)
        {
            alan.name = ad;
            var yazi = alan.gameObject.AddComponent<TextMeshProUGUI>();
            tema.Yazdir(yazi, boyut, renk);
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.overflowMode = TextOverflowModes.Overflow;
            yazi.raycastTarget = false;
            return yazi;
        }

        /// <summary>Şeridin ortasındaki başlık (bölüm adı); kutusuna sığana kadar küçülür.</summary>
        public static TMP_Text SeritBasligi(UiTema tema, RectTransform kutu)
        {
            var yazi = Yazi(tema, kutu.name, kutu, tema.BaslikBoyutu * 0.86f, tema.Metin);
            yazi.fontStyle = FontStyles.Bold;
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 26f;
            yazi.fontSizeMax = tema.BaslikBoyutu * 0.86f;
            UiSusu.Kenarla(yazi, 0.24f);
            return yazi;
        }

        // ------------------------------------------------------------------ Madalyon, plaket, çubuk

        /// <summary>Şeridin solunda ya da sağında duran yuvarlak madalyon.</summary>
        public static Image Madalyon(RectTransform sutun, UiTema tema, string ad, bool sagda)
        {
            float x = sagda ? SutunGenisligi - MadalyonKenari - MadalyonBoyu : MadalyonKenari;
            var resim = Kutu(sutun, ad, x, MadalyonUstu, MadalyonBoyu, MadalyonBoyu).gameObject.AddComponent<Image>();
            tema.Boya(resim, UiAnahtarlari.Madalyon, tema.Arkaplan);
            resim.raycastTarget = false;
            return resim;
        }

        /// <summary>Madalyonun üst yarısındaki küçük etiket ("Hamle").</summary>
        public static void MadalyonEtiketi(Image madalyon, UiTema tema, string ad, string metin)
        {
            var etiket = Yazi(tema, ad, ParcaAl(madalyon.rectTransform, 0.66f, 0.82f), tema.KucukBoyut * 0.95f, EtiketRengi);
            etiket.text = metin;
            UiSusu.Kenarla(etiket, 0.2f);
        }

        /// <summary>Madalyonun ortasındaki büyük sayı.</summary>
        public static TMP_Text MadalyonSayisi(Image madalyon, UiTema tema, string ad)
        {
            var sayi = Yazi(tema, ad, ParcaAl(madalyon.rectTransform, 0.22f, 0.70f), tema.BaslikBoyutu * 1.75f, tema.Vurgu);
            sayi.fontStyle = FontStyles.Bold;
            UiSusu.Kenarla(sayi, 0.28f);
            return sayi;
        }

        /// <summary>
        /// Madalyonların arasındaki plaket: üst kenarına başlığı oturur, <paramref name="ogeler"/> içindeki simgeleri
        /// yan yana ortalar. Başlığı <see cref="PlaketBasligi"/> değiştirir.
        /// </summary>
        public static RectTransform Plaket(RectTransform sutun, UiTema tema, string ad, string baslik, out RectTransform ogeler)
        {
            const float Ustu = 138f, Boyu = 208f;
            var plaket = Kutu(sutun, ad, PlaketSolu, Ustu, PlaketSagi - PlaketSolu, Boyu);
            var zemin = plaket.gameObject.AddComponent<Image>();
            tema.Boya(zemin, UiAnahtarlari.Plaket, tema.Arkaplan);
            zemin.raycastTarget = false;

            ogeler = UiAraclari.Ac("Hedefler", plaket);
            ogeler.offsetMin = new Vector2(20f, 12f);
            ogeler.offsetMax = new Vector2(-20f, -24f);
            var dizilim = ogeler.gameObject.AddComponent<HorizontalLayoutGroup>();
            dizilim.childAlignment = TextAnchor.MiddleCenter;
            dizilim.spacing = 6f;
            dizilim.childControlWidth = false;
            dizilim.childControlHeight = false;
            dizilim.childForceExpandWidth = false;
            dizilim.childForceExpandHeight = false;

            var baslikAlani = UiAraclari.Ac("HedefBasligi", plaket);
            baslikAlani.anchorMin = baslikAlani.anchorMax = new Vector2(0.5f, 1f);
            baslikAlani.sizeDelta = new Vector2(204f, 50f);
            baslikAlani.anchoredPosition = new Vector2(0f, -7f);
            var baslikZemini = baslikAlani.gameObject.AddComponent<Image>();
            tema.Boya(baslikZemini, UiAnahtarlari.CubukYuva, tema.Panel);
            baslikZemini.raycastTarget = false;
            var yazi = Yazi(tema, "Yazi", UiAraclari.Ac("Yazi", baslikAlani), tema.KucukBoyut * 0.88f, tema.Vurgu);
            UiSusu.Kenarla(yazi, 0.2f);
            PlaketBasligi(plaket, baslik);
            return plaket;
        }

        /// <summary>Plaketin başlığını yazar; başlık hapı <paramref name="en"/> genişliğini alır.</summary>
        public static void PlaketBasligi(RectTransform plaket, string baslik, float en = 204f)
        {
            var hap = (RectTransform)plaket.Find("HedefBasligi");
            var yazi = hap.GetComponentInChildren<TMP_Text>(true);
            if (yazi.text != baslik)
            {
                yazi.text = baslik;
                hap.sizeDelta = new Vector2(en, hap.sizeDelta.y);
            }
        }

        /// <summary>
        /// Plaketin altında, madalyonların arasındaki çubuk. Dolgunun sağ çapası oranı gösterir
        /// (<see cref="CubukDoldur"/>); <paramref name="yaziPayi"/> kadar sağ uçta yer bırakılır.
        /// </summary>
        public static RectTransform Cubuk(RectTransform sutun, UiTema tema, string ad, float yaziPayi, out RectTransform dolgu, out TMP_Text deger)
        {
            var cubuk = Kutu(sutun, ad, 278f, 356f, SutunGenisligi - 556f, 50f);
            CubukKur(cubuk, tema, yaziPayi, out dolgu, out deger);
            return cubuk;
        }

        /// <summary>Verilen alanı ilerleme çubuğu yapar: yuva, dolgu ve ortasında değer yazısı.</summary>
        public static void CubukKur(RectTransform cubuk, UiTema tema, float yaziPayi, out RectTransform dolgu, out TMP_Text deger)
        {
            var yuva = cubuk.gameObject.AddComponent<Image>();
            tema.Boya(yuva, UiAnahtarlari.CubukYuva, tema.Arkaplan);
            yuva.raycastTarget = false;
            var ic = UiAraclari.Ac("Ic", cubuk);
            ic.offsetMin = new Vector2(8f, 8f);
            ic.offsetMax = new Vector2(-8f, -8f);
            dolgu = UiAraclari.Ac("Dolgu", ic);
            dolgu.anchorMax = new Vector2(0f, 1f);
            var dolguResmi = dolgu.gameObject.AddComponent<Image>();
            tema.Boya(dolguResmi, UiAnahtarlari.CubukDolgu, tema.Dugme);
            dolguResmi.raycastTarget = false;
            var yaziAlani = UiAraclari.Ac("Yazi", cubuk);
            yaziAlani.offsetMax = new Vector2(-yaziPayi, 0f);
            deger = Yazi(tema, "Deger", yaziAlani, tema.KucukBoyut * 0.84f, tema.Metin);
            UiSusu.Kenarla(deger, 0.2f);
        }

        /// <summary>Çubuğu orana göre doldurur; yuvarlak uçlu dolgu kendi boyundan dar çizilmez.</summary>
        public static void CubukDoldur(RectTransform dolgu, float oran)
        {
            bool dolu = oran > 0.001f;
            if (dolgu.gameObject.activeSelf != dolu)
            {
                dolgu.gameObject.SetActive(dolu);
            }

            dolgu.anchorMax = new Vector2(dolu ? Mathf.Clamp(oran, 0.08f, 1f) : 0f, 1f);
        }
    }
}
