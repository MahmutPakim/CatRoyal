using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>Düğme zemininin renk türü: her biri <c>ui/dugme*</c> görsellerinden birine karşılık gelir.</summary>
    public enum DugmeTuru
    {
        Yesil,
        Kirmizi,
        Mavi,
        Turuncu,
        Gri,
    }

    /// <summary>
    /// Ekranların ortak süsleri: saray arka planı, kurdeleli başlık, renkli düğme zemini, yuvarlak simge düğmesi,
    /// sayaç hapı ve oyun tarzı (kenarlı) yazı. Görsel dosyası yoksa düz renge ya da yazıya düşer. Kural içermez.
    /// </summary>
    public static class UiSusu
    {
        /// <summary>Yazı kenarının rengi (koyu mor): açık zeminlerde de okunur.</summary>
        public static readonly Color32 KenarRengi = new Color32(48, 18, 66, 255);

        /// <summary>
        /// Kameranın çizdiği sahnenin (tahta, masa) arkasındaki saray görseli: kameraya bağlı ayrı bir tuval, her
        /// şeyin en arkasında çizilir. Dönen nesne açılıp kapatılır; karartmanın resmi <paramref name="karartmaResmi"/>.
        /// </summary>
        public static GameObject KameraArkaPlani(Camera kamera, UiTema tema, float karartma, out Image karartmaResmi)
        {
            var nesne = new GameObject("SahneArkaplaniTuvali", typeof(RectTransform), typeof(Canvas)) { layer = 5 };
            var tuval = nesne.GetComponent<Canvas>();
            tuval.renderMode = RenderMode.ScreenSpaceCamera;
            tuval.worldCamera = kamera;
            tuval.planeDistance = Mathf.Max(kamera.nearClipPlane + 1f, kamera.farClipPlane * 0.9f);
            tuval.sortingOrder = -1000;
            var kok = ArkaPlan(nesne.transform, tema, karartma);
            var ort = kok.Find("Karartma");
            karartmaResmi = ort != null ? ort.GetComponent<Image>() : null;
            return nesne;
        }

        /// <summary>Saray arka planı ve üstünde karartma; ebeveynin en arkasına konur, dokunmayı yakalamaz.</summary>
        public static RectTransform ArkaPlan(Transform ebeveyn, UiTema tema, float karartma)
        {
            var kok = UiAraclari.Ac("SahneArkaplani", ebeveyn);
            // Ekranın kendi zemininin üstünde, içeriğin hemen altında dursun.
            var icerik = ebeveyn.Find(UiGorunumu.IcerikAdi);
            if (icerik != null)
            {
                kok.SetSiblingIndex(icerik.GetSiblingIndex());
            }
            else
            {
                kok.SetAsFirstSibling();
            }
            var zemin = kok.gameObject.AddComponent<Image>();
            zemin.color = tema.Arkaplan;
            zemin.raycastTarget = false;

            var sprite = tema.Gorsel(UiAnahtarlari.Arkaplan);
            if (sprite != null)
            {
                var alan = UiAraclari.Ac("Resim", kok);
                var resim = alan.gameObject.AddComponent<Image>();
                resim.sprite = sprite;
                resim.raycastTarget = false;
                var oran = alan.gameObject.AddComponent<AspectRatioFitter>();
                oran.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                oran.aspectRatio = sprite.rect.width / sprite.rect.height;
            }

            if (karartma > 0f)
            {
                var ort = UiAraclari.Ac("Karartma", kok);
                var o = ort.gameObject.AddComponent<Image>();
                o.color = new Color(0.08f, 0.03f, 0.12f, karartma);
                o.raycastTarget = false;
            }

            return kok;
        }

        private static readonly System.Collections.Generic.Dictionary<(TMP_FontAsset, int), Material> KenarMalzemeleri =
            new System.Collections.Generic.Dictionary<(TMP_FontAsset, int), Material>();

        /// <summary>
        /// Oyun tarzı yazı: kalın, koyu kenarlı, hafif gölgeli. Kenar, yazı tipi ve kalınlık başına bir kez kurulan
        /// ortak malzemeyle verilir (yazı başına malzeme kopyası açılmaz; henüz etkinleşmemiş yazıda da çalışır).
        /// </summary>
        public static void Kenarla(TMP_Text yazi, float kalinlik = 0.22f)
        {
            if (yazi == null)
            {
                return;
            }

            yazi.fontStyle |= FontStyles.Bold;
            var font = yazi.font != null ? yazi.font : TMP_Settings.defaultFontAsset;
            if (font == null || font.material == null)
            {
                return;
            }

            var anahtar = (font, Mathf.RoundToInt(kalinlik * 100f));
            if (!KenarMalzemeleri.TryGetValue(anahtar, out var malzeme) || malzeme == null)
            {
                malzeme = new Material(font.material) { name = font.name + " Kenar " + anahtar.Item2 };
                malzeme.EnableKeyword(ShaderUtilities.Keyword_Outline);
                malzeme.SetFloat(ShaderUtilities.ID_OutlineWidth, kalinlik);
                malzeme.SetColor(ShaderUtilities.ID_OutlineColor, KenarRengi);
                malzeme.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                malzeme.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.12f, 0.03f, 0.18f, 0.8f));
                malzeme.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
                malzeme.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
                KenarMalzemeleri[anahtar] = malzeme;
            }

            yazi.font = font;
            yazi.fontSharedMaterial = malzeme;
        }

        /// <summary>Düğmenin zeminini renk türüne göre değiştirir (görsel yoksa düz renk).</summary>
        public static void Boya(Button dugme, UiTema tema, DugmeTuru tur)
        {
            var resim = dugme != null ? dugme.GetComponent<Image>() : null;
            if (resim == null)
            {
                return;
            }

            var sprite = tema.Gorsel(DugmeAnahtari(tur));
            if (sprite != null)
            {
                resim.sprite = sprite;
                resim.type = Image.Type.Sliced;
                resim.color = Color.white;
                DilimUyumu.Ekle(resim);
            }
            else
            {
                resim.color = YedekRenk(tema, tur);
            }
        }

        public static string DugmeAnahtari(DugmeTuru tur)
        {
            switch (tur)
            {
                case DugmeTuru.Kirmizi: return UiAnahtarlari.DugmeKirmizi;
                case DugmeTuru.Mavi: return UiAnahtarlari.DugmeMavi;
                case DugmeTuru.Turuncu: return UiAnahtarlari.DugmeTuruncu;
                case DugmeTuru.Gri: return UiAnahtarlari.DugmeGri;
                default: return UiAnahtarlari.Dugme;
            }
        }

        /// <summary>Temanın renginden düğme türü: eski "renkle boya" çağrıları görsel seçer.</summary>
        public static DugmeTuru TurBul(UiTema tema, Color renk)
        {
            if (Yakin(renk, tema.Olumsuz))
            {
                return DugmeTuru.Kirmizi;
            }

            if (Yakin(renk, tema.DugmePasif))
            {
                return DugmeTuru.Gri;
            }

            if (Yakin(renk, tema.Olumlu))
            {
                return DugmeTuru.Mavi;
            }

            if (Yakin(renk, tema.Vurgu))
            {
                return DugmeTuru.Turuncu;
            }

            return DugmeTuru.Yesil;
        }

        private static bool Yakin(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.03f;

        private static Color YedekRenk(UiTema tema, DugmeTuru tur)
        {
            switch (tur)
            {
                case DugmeTuru.Kirmizi: return tema.Olumsuz;
                case DugmeTuru.Mavi: return new Color(0.25f, 0.55f, 0.90f, 1f);
                case DugmeTuru.Turuncu: return new Color(0.95f, 0.55f, 0.15f, 1f);
                case DugmeTuru.Gri: return tema.DugmePasif;
                default: return tema.Dugme;
            }
        }

        /// <summary>
        /// Kurdeleli başlık: düzen grubunda <paramref name="yukseklik"/> kadar yer kaplar; kurdele yanlardan biraz
        /// taşar. Dönen yazı başlığın metnidir.
        /// </summary>
        public static TMP_Text SeritBaslik(Transform ebeveyn, UiTema tema, string ad, float yukseklik, float tasma = 60f)
        {
            var kok = new GameObject(ad + "Kurdelesi", typeof(RectTransform), typeof(LayoutElement)) { layer = 5 };
            kok.transform.SetParent(ebeveyn, false);
            var yer = kok.GetComponent<LayoutElement>();
            yer.minHeight = yukseklik;
            yer.preferredHeight = yukseklik;

            var serit = UiAraclari.Ac("Serit", kok.transform);
            serit.offsetMin = new Vector2(-tasma, -yukseklik * 0.1f);
            serit.offsetMax = new Vector2(tasma, yukseklik * 0.1f);
            var sprite = tema.Gorsel(UiAnahtarlari.Serit);
            if (sprite != null)
            {
                var resim = serit.gameObject.AddComponent<Image>();
                resim.sprite = sprite;
                resim.raycastTarget = false;
            }

            var yaziAlani = UiAraclari.Ac(ad, serit);
            yaziAlani.anchorMin = new Vector2(0.14f, 0.22f);
            yaziAlani.anchorMax = new Vector2(0.86f, 0.86f);
            var yazi = yaziAlani.gameObject.AddComponent<TextMeshProUGUI>();
            tema.Yazdir(yazi, tema.BaslikBoyutu, tema.Metin);
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 28f;
            yazi.fontSizeMax = tema.BaslikBoyutu;
            yazi.raycastTarget = false;
            Kenarla(yazi, 0.25f);
            return yazi;
        }

        /// <summary>Simge resmi; görsel yoksa null.</summary>
        public static Image Simge(RectTransform alan, UiTema tema, string anahtar)
        {
            var sprite = tema.Gorsel(anahtar);
            if (sprite == null)
            {
                return null;
            }

            var resim = alan.gameObject.AddComponent<Image>();
            resim.sprite = sprite;
            resim.preserveAspect = true;
            resim.raycastTarget = false;
            return resim;
        }

        /// <summary>
        /// Yuvarlak simge düğmesi: <paramref name="alan"/>'ın içinde kare kalır (oran ayarlayıcısı bir alt nesnede,
        /// alanın kendi çapaları bozulmaz). Simge yoksa <paramref name="yedekYazi"/> yazılır.
        /// </summary>
        public static Button YuvarlakDugme(RectTransform alan, UiTema tema, string simge, string yedekYazi, Action tikla)
        {
            var kare = UiAraclari.Ac("Dugme", alan);
            var oran = kare.gameObject.AddComponent<AspectRatioFitter>();
            oran.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            oran.aspectRatio = 1f;
            var zemin = kare.gameObject.AddComponent<Image>();
            if (!tema.Boya(zemin, UiAnahtarlari.YuvarlakDugme, tema.Dugme))
            {
                tema.Boya(zemin, UiAnahtarlari.Dugme, tema.Dugme);
            }

            zemin.preserveAspect = true;
            var dugme = kare.gameObject.AddComponent<Button>();
            BasmaEfekti.Ekle(dugme);
            if (tikla != null)
            {
                dugme.onClick.AddListener(() => tikla());
            }

            var ic = UiAraclari.Ac("Simge", kare);
            ic.anchorMin = new Vector2(0.22f, 0.22f);
            ic.anchorMax = new Vector2(0.78f, 0.78f);
            if (Simge(ic, tema, simge) == null)
            {
                var yazi = ic.gameObject.AddComponent<TextMeshProUGUI>();
                tema.Yazdir(yazi, tema.GovdeBoyutu, tema.DugmeMetni);
                yazi.text = yedekYazi;
                yazi.alignment = TextAlignmentOptions.Center;
                yazi.raycastTarget = false;
                Kenarla(yazi);
            }

            return dugme;
        }

        /// <summary>Üst çubuğun yüksekliği (referans piksel).</summary>
        public const float UstCubukYuksekligi = 116f;

        /// <summary>
        /// Üst çubuk: isteğe bağlı sol düğme, can / para / yıldız sayaçları, isteğe bağlı sağ düğme. Güvenli alanın
        /// tepesine yapışır, yüksekliği sabittir; sayaçlar kalan genişliği eşit paylaşır.
        /// </summary>
        public static RectTransform UstCubuk(
            RectTransform ebeveyn, UiTema tema, out CanSayaci can, out TMP_Text para, out TMP_Text yildiz,
            string solSimge = null, Action solTikla = null, string sagSimge = null, Action sagTikla = null)
        {
            var cubuk = UiAraclari.Ac("UstCubuk", ebeveyn);
            cubuk.anchorMin = new Vector2(0f, 1f);
            cubuk.anchorMax = new Vector2(1f, 1f);
            cubuk.pivot = new Vector2(0.5f, 1f);
            cubuk.sizeDelta = new Vector2(0f, UstCubukYuksekligi);
            cubuk.anchoredPosition = new Vector2(0f, -20f);
            var grup = cubuk.gameObject.AddComponent<HorizontalLayoutGroup>();
            grup.padding = new RectOffset(20, 20, 0, 0);
            grup.spacing = 34f;
            grup.childAlignment = TextAnchor.MiddleCenter;
            grup.childControlWidth = true;
            grup.childControlHeight = true;
            grup.childForceExpandWidth = false;
            grup.childForceExpandHeight = true;

            if (solSimge != null)
            {
                CubukDugmesi(cubuk, tema, "SolDugme", solSimge, "<", solTikla);
            }

            can = CanSayaci.Kur(CubukHapi(cubuk, "Can", solSimge != null ? 30f : 0f), tema);
            para = Sayac(CubukHapi(cubuk, "Para", 30f), tema, UiAnahtarlari.SimgePara, tema.Vurgu);
            yildiz = Sayac(CubukHapi(cubuk, "Yildiz", 30f), tema, UiAnahtarlari.SimgeYildiz, tema.Vurgu);
            if (sagSimge != null)
            {
                CubukDugmesi(cubuk, tema, "Ayarlar", sagSimge, "...", sagTikla);
            }

            return cubuk;
        }

        private static void CubukDugmesi(RectTransform cubuk, UiTema tema, string ad, string simge, string yedek, Action tikla)
        {
            var alan = UiAraclari.Ac(ad, cubuk);
            var yer = alan.gameObject.AddComponent<LayoutElement>();
            yer.preferredWidth = UstCubukYuksekligi;
            yer.minWidth = UstCubukYuksekligi;
            var dugme = YuvarlakDugme(alan, tema, simge, yedek, tikla);
            dugme.name = ad;
        }

        /// <summary>Üst çubukta bir sayacın hapı; kalan genişliği öteki sayaçlarla eşit paylaşır.</summary>
        private static RectTransform CubukHapi(RectTransform cubuk, string ad, float solPay)
        {
            var dis = UiAraclari.Ac(ad, cubuk);
            var yer = dis.gameObject.AddComponent<LayoutElement>();
            yer.flexibleWidth = 1f;
            yer.minWidth = 120f;
            var alan = UiAraclari.Ac("Hap", dis);
            alan.offsetMin = new Vector2(solPay, 12f);
            alan.offsetMax = new Vector2(0f, -12f);
            return alan;
        }

        /// <summary>
        /// Kısa süre basılamayan düğme sönmez: zincir sürerken her hamlede sönüp yanan düğme göz yorar. Gerçekten
        /// kapalı düğme gri zeminle (<see cref="DugmeTuru.Gri"/>) ayrılır.
        /// </summary>
        public static void Sonmesin(Button dugme)
        {
            var renkler = dugme.colors;
            renkler.disabledColor = renkler.normalColor;
            dugme.colors = renkler;
        }

        /// <summary>Hap biçimli sayaç (simge solda taşar, değer sağda). Değerin yazısını döndürür.</summary>
        public static TMP_Text Sayac(RectTransform alan, UiTema tema, string simge, Color yedekRenk)
        {
            var zemin = alan.gameObject.AddComponent<Image>();
            zemin.raycastTarget = false;
            if (!tema.Boya(zemin, UiAnahtarlari.Hap, tema.Panel))
            {
                zemin.color = tema.Panel;
            }

            var simgeAlani = UiAraclari.Ac("Simge", alan);
            simgeAlani.anchorMin = new Vector2(0f, 0.5f);
            simgeAlani.anchorMax = new Vector2(0f, 0.5f);
            simgeAlani.pivot = new Vector2(0.5f, 0.5f);
            simgeAlani.sizeDelta = new Vector2(100f, 100f);
            var oran = simgeAlani.gameObject.AddComponent<SayacSimgesiBoyu>();
            oran.Carpan = 1.25f;
            if (Simge(simgeAlani, tema, simge) == null)
            {
                var nokta = simgeAlani.gameObject.AddComponent<Image>();
                nokta.color = yedekRenk;
                nokta.raycastTarget = false;
                oran.Carpan = 0.6f;
            }

            var yaziAlani = UiAraclari.Ac("Deger", alan);
            yaziAlani.anchorMin = new Vector2(0.3f, 0.08f);
            yaziAlani.anchorMax = new Vector2(0.94f, 0.92f);
            var yazi = yaziAlani.gameObject.AddComponent<TextMeshProUGUI>();
            tema.Yazdir(yazi, tema.GovdeBoyutu, tema.Metin);
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 18f;
            yazi.fontSizeMax = tema.GovdeBoyutu;
            yazi.raycastTarget = false;
            Kenarla(yazi, 0.2f);
            return yazi;
        }
    }

    /// <summary>
    /// Dokuz dilimli görselin köşelerini kutuya sığdırır: kutu iki kenar payından küçükse köşeler oranını koruyarak
    /// küçülür (Unity yalnız kısa ekseni ezer, köşe yamulur).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class DilimUyumu : UIBehaviour
    {
        private Image _resim;

        /// <summary>Kenar paylı görsele uyumu bir kez ekler ve hemen uygular.</summary>
        public static void Ekle(Image resim)
        {
            if (resim == null || resim.sprite == null || resim.sprite.border == Vector4.zero)
            {
                return;
            }

            if (!resim.TryGetComponent(out DilimUyumu uyum))
            {
                uyum = resim.gameObject.AddComponent<DilimUyumu>();
            }

            uyum.Uygula();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Uygula();
        }

        protected override void OnRectTransformDimensionsChange() => Uygula();

        private void Uygula()
        {
            if (_resim == null)
            {
                _resim = GetComponent<Image>();
            }

            var sprite = _resim.sprite;
            var kutu = _resim.rectTransform.rect;
            if (sprite == null || kutu.width < 1f || kutu.height < 1f)
            {
                return;
            }

            float birim = 100f / sprite.pixelsPerUnit;
            var pay = sprite.border * birim;
            float carpan = Mathf.Max(1f, Mathf.Max((pay.x + pay.z) / kutu.width, (pay.y + pay.w) / kutu.height));
            if (!Mathf.Approximately(_resim.pixelsPerUnitMultiplier, carpan))
            {
                _resim.pixelsPerUnitMultiplier = carpan;
            }
        }
    }

    /// <summary>Ana düğmenin üstünden arada bir geçen eğik ışık şeridi; düğmenin yüzünde kalır.</summary>
    public sealed class ParlamaEfekti : MonoBehaviour
    {
        private const float Dongu = 3.4f;
        private const float Gecis = 0.75f;
        private const float IsikEni = 190f;
        private RectTransform _isik;
        private RectTransform _alan;

        /// <summary>Düğmeye parlamayı bir kez ekler; yazı önünde kalır.</summary>
        public static void Ekle(Button dugme, UiTema tema)
        {
            if (dugme == null || dugme.GetComponent<ParlamaEfekti>() != null)
            {
                return;
            }

            var alan = UiAraclari.Ac("Parlama", dugme.transform);
            alan.SetAsFirstSibling();
            // Kabarık yüzün içi: çerçeve ve alt dudak dışarıda kalır. Yuvarlak köşelere ışık yumuşayarak yaklaşır.
            alan.anchorMin = new Vector2(0f, 0.19f);
            alan.offsetMin = new Vector2(20f, 0f);
            alan.offsetMax = new Vector2(-20f, -14f);
            alan.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            alan.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(70, 8);
            var isik = UiAraclari.Ac("Isik", alan);
            isik.anchorMin = new Vector2(0f, -0.4f);
            isik.anchorMax = new Vector2(0f, 1.4f);
            isik.sizeDelta = new Vector2(IsikEni, 0f);
            isik.localRotation = Quaternion.Euler(0f, 0f, -20f);
            var isikResmi = isik.gameObject.AddComponent<Image>();
            isikResmi.sprite = SunumDokulari.IsikSeridi;
            isikResmi.color = new Color(1f, 1f, 1f, 0.5f);
            isikResmi.raycastTarget = false;
            var efekt = dugme.gameObject.AddComponent<ParlamaEfekti>();
            efekt._isik = isik;
            efekt._alan = alan;
        }

        private void Update()
        {
            float o = Mathf.Repeat(Time.unscaledTime, Dongu) / Gecis;
            bool gorunur = o < 1f;
            if (_isik.gameObject.activeSelf != gorunur)
            {
                _isik.gameObject.SetActive(gorunur);
            }

            if (gorunur)
            {
                _isik.anchoredPosition = new Vector2(Mathf.Lerp(-IsikEni, _alan.rect.width + IsikEni, o), 0f);
            }
        }
    }

    /// <summary>Sayaç simgesini hapın yüksekliğine göre kare tutar ve sol kenarın üstüne ortalar.</summary>
    [ExecuteAlways]
    public sealed class SayacSimgesiBoyu : MonoBehaviour
    {
        public float Carpan = 1.25f;

        private void LateUpdate()
        {
            var rt = (RectTransform)transform;
            var ebeveyn = rt.parent as RectTransform;
            if (ebeveyn == null)
            {
                return;
            }

            float boy = ebeveyn.rect.height * Carpan;
            var hedef = new Vector2(boy, boy);
            if (rt.sizeDelta != hedef)
            {
                rt.sizeDelta = hedef;
            }

            var konum = new Vector2(ebeveyn.rect.height * 0.45f, 0f);
            if (rt.anchoredPosition != konum)
            {
                rt.anchoredPosition = konum;
            }
        }
    }

    /// <summary>Basılan düğme hafifçe küçülür, bırakınca yaylanarak geri gelir (dokunma hissi).</summary>
    public sealed class BasmaEfekti : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float BasiliOlcek = 0.93f;
        private float _hedef = 1f;
        private float _olcek = 1f;
        private Selectable _secilebilir;

        /// <summary>Düğmeye efekti bir kez ekler.</summary>
        public static void Ekle(Component dugme)
        {
            if (dugme != null && dugme.GetComponent<BasmaEfekti>() == null)
            {
                dugme.gameObject.AddComponent<BasmaEfekti>();
            }
        }

        private void Awake() => _secilebilir = GetComponent<Selectable>();

        public void OnPointerDown(PointerEventData veri)
        {
            if (_secilebilir == null || _secilebilir.IsInteractable())
            {
                _hedef = BasiliOlcek;
                Sesler.Cal(Sesler.Tik, 1f, 0.6f);
            }
        }

        public void OnPointerUp(PointerEventData veri) => _hedef = 1f;

        public void OnPointerExit(PointerEventData veri) => _hedef = 1f;

        private void OnDisable()
        {
            _hedef = _olcek = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (Mathf.Approximately(_olcek, _hedef))
            {
                return;
            }

            _olcek = Mathf.MoveTowards(_olcek, _hedef, Time.unscaledDeltaTime * 1.2f);
            transform.localScale = new Vector3(_olcek, _olcek, 1f);
        }
    }
}
