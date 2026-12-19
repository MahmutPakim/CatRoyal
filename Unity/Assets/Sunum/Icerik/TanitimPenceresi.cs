using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>
    /// Pencere kuyruğundan gelen tanıtım penceresi (S1-32; GDD 8.6, 9.4.5): engel tanıtımı, özellik tanıtımı ve
    /// kuyruğun öteki kayıtları için ortak, kodla kurulan basit görünüm. Tanıtım atlanabilir ("Atla" kuyrukta
    /// <c>Atla</c> çağırır); çok adımlı tanıtımda "Devam" adımı ilerletir. Özellik pencerelerinin asıl görünümleri
    /// geldiğinde <see cref="KuyrukPenceresiBaglayici"/>'ye verilen üretici onları ayırır; bu sınıf kalan kayıtlar
    /// için yedektir ve kuyruğun takılmasını önler.
    /// </summary>
    public sealed class TanitimPenceresi : KuyrukPenceresi
    {
        /// <summary>Engel tanıtımı kayıtlarının kimlik öneki (<see cref="Pencere.EngelTanitimi"/>).</summary>
        public const string EngelKimligiOnEki = "engel_tanitimi:";

        private TMP_Text _baslik;
        private TMP_Text _govde;
        private TMP_Text _devamEtiketi;

        /// <summary>Başlık metni (testler ve ekran okuyucular için).</summary>
        public string BaslikMetni => _baslik != null ? _baslik.text : null;

        /// <summary>Gövde metni.</summary>
        public string GovdeMetni => _govde != null ? _govde.text : null;

        /// <summary>Tamam / Devam düğmesi.</summary>
        public Button TamamDugmesi { get; private set; }

        /// <summary>Atla düğmesi; atlanamayan kayıtta null.</summary>
        public Button AtlaDugmesi { get; private set; }

        /// <summary>Kayıt bir engel tanıtımı mı?</summary>
        public bool EngelTanitimiMi => Kayit != null && Kayit.Kimlik.StartsWith(EngelKimligiOnEki, System.StringComparison.Ordinal);

        /// <summary>
        /// <see cref="KuyrukPenceresiBaglayici"/>'nin üreticisi: kayıt için pencereyi yaratır (açmaz). Her kayıt için
        /// bir pencere verir; böylece kuyrukta görünümü olmayan kayıt beklemez.
        /// </summary>
        public static KuyrukPenceresi Uret(Pencere kayit)
        {
            var nesne = new GameObject(nameof(TanitimPenceresi), typeof(RectTransform));
            nesne.SetActive(false);
            return nesne.AddComponent<TanitimPenceresi>();
        }

        /// <summary>"Tamam" ya da "Devam": çok adımlıysa sonraki adıma geçer, değilse pencereyi kapatır.</summary>
        public void TamamIstendi()
        {
            if (Kayit != null && Kayit.Adimlar.Count > 0)
            {
                SonrakiAdim();
                return;
            }

            Kapat("tamam");
        }

        /// <summary>"Atla": tanıtımı atlar (GDD 9.4.5); atlanamayan kayıtta bir şey yapmaz.</summary>
        public void AtlaIstendi() => Atla();

        /// <inheritdoc />
        protected override void Olustur()
        {
            var tema = Tema;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            panel.layer = 5;
            var rt = (RectTransform)panel.transform;
            rt.SetParent(Icerik, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(tema.PencereGenisligi, 0f);
            tema.Boya(panel.GetComponent<Image>(), UiAnahtarlari.Panel, tema.Panel);

            var duzen = panel.GetComponent<VerticalLayoutGroup>();
            duzen.padding = new RectOffset((int)tema.KenarBoslugu, (int)tema.KenarBoslugu, (int)tema.KenarBoslugu, (int)tema.KenarBoslugu);
            duzen.spacing = tema.Aralik;
            duzen.childAlignment = TextAnchor.UpperCenter;
            duzen.childControlWidth = true;
            duzen.childControlHeight = true;
            duzen.childForceExpandWidth = true;
            duzen.childForceExpandHeight = false;
            panel.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _baslik = MetinKur("Baslik", rt, tema.BaslikBoyutu, tema.Vurgu);
            _govde = MetinKur("Govde", rt, tema.GovdeBoyutu, tema.Metin);

            TamamDugmesi = DugmeKur("TamamDugmesi", rt, tema.Dugme, out _devamEtiketi);
            TamamDugmesi.onClick.AddListener(TamamIstendi);

            if (Kayit == null || Kayit.Atlanabilir)
            {
                AtlaDugmesi = DugmeKur("AtlaDugmesi", rt, tema.DugmePasif, out var atlaEtiketi);
                atlaEtiketi.text = Metinler.Al("icerik.tanitim_atla");
                AtlaDugmesi.onClick.AddListener(AtlaIstendi);
            }

            Doldur();
        }

        /// <inheritdoc />
        protected override void Gosterildi() => Doldur();

        /// <inheritdoc />
        protected override void AdimDegisti() => Doldur();

        private void Doldur()
        {
            if (_baslik == null || Kayit == null)
            {
                return;
            }

            bool engel = EngelTanitimiMi;
            _baslik.text = Metinler.Al(engel ? "icerik.tanitim_baslik_engel" : "icerik.tanitim_baslik_ozellik");

            string ad = engel
                ? EngelTanitimlari.Ad(Kayit.Kaynak)
                : Kayit.Kaynak.Replace("acilis_", string.Empty).Replace('_', ' ');
            string govde = Metinler.Al(engel ? "icerik.tanitim_govde_engel" : "icerik.tanitim_govde_ozellik", ad);
            if (Kayit.GecerliAdim != null)
            {
                govde += "\n" + Kayit.GecerliAdim.Replace('_', ' ');
            }

            _govde.text = govde;

            bool sonAdim = Kayit.Adimlar.Count == 0 || Kayit.Adim >= Kayit.Adimlar.Count - 1;
            _devamEtiketi.text = Metinler.Al(sonAdim ? "icerik.tanitim_tamam" : "icerik.tanitim_devam");
        }

        private TMP_Text MetinKur(string ad, RectTransform ebeveyn, float boyut, Color renk)
        {
            var nesne = new GameObject(ad, typeof(RectTransform), typeof(TextMeshProUGUI));
            nesne.layer = 5;
            nesne.transform.SetParent(ebeveyn, false);
            var metin = nesne.GetComponent<TextMeshProUGUI>();
            Tema.Yazdir(metin, boyut, renk);
            metin.alignment = TextAlignmentOptions.Center;
            metin.textWrappingMode = TextWrappingModes.Normal;
            metin.raycastTarget = false;
            return metin;
        }

        private Button DugmeKur(string ad, RectTransform ebeveyn, Color renk, out TMP_Text etiket)
        {
            var nesne = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            nesne.layer = 5;
            nesne.transform.SetParent(ebeveyn, false);
            nesne.GetComponent<LayoutElement>().preferredHeight = Tema.DugmeYuksekligi;
            var resim = nesne.GetComponent<Image>();
            Tema.Boya(resim, UiAnahtarlari.Dugme, renk);
            var dugme = nesne.GetComponent<Button>();
            dugme.targetGraphic = resim;

            var yazi = new GameObject("Etiket", typeof(RectTransform), typeof(TextMeshProUGUI));
            yazi.layer = 5;
            var yrt = (RectTransform)yazi.transform;
            yrt.SetParent(nesne.transform, false);
            UiAraclari.Doldur(yrt);
            etiket = yazi.GetComponent<TextMeshProUGUI>();
            Tema.Yazdir(etiket, Tema.GovdeBoyutu, Tema.DugmeMetni);
            etiket.alignment = TextAlignmentOptions.Center;
            etiket.raycastTarget = false;
            return dugme;
        }
    }
}
