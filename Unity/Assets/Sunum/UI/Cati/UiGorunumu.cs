using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Ekranların ve pencerelerin ortak tabanı (S1-14). Kökü (<see cref="Kok"/>) katmanını bütünüyle kaplar; arka plan
    /// ve karartma gibi kenara kadar uzanan şeyler oraya, düğme ve metin <see cref="Icerik"/>'e (güvenli alan) konur.
    /// Girdiyi <see cref="EkranYoneticisi"/> açıp kapatır (<see cref="Grup"/>); türetilen sınıf bununla uğraşmaz.
    ///
    /// Yaşam döngüsü: yönetici görünümü bağlarken bir kez <see cref="Olustur"/> çağrılır (kodla kurulan içerik
    /// burada yapılır; prefabdan gelen içerik zaten vardır). Her gösterilişte <see cref="Gosterildi"/>, her
    /// gizlenişte <see cref="Gizlendi"/>. Gizli görünümün nesnesi etkin değildir. <c>Awake</c>/<c>OnEnable</c> içinde
    /// <see cref="Yonetici"/>'ye dayanmayın: bağlamadan önce çalışabilirler.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public abstract class UiGorunumu : MonoBehaviour
    {
        /// <summary>Güvenli alan çocuğunun adı; prefabda bu adda bir çocuk varsa o kullanılır.</summary>
        public const string IcerikAdi = "Icerik";

        private bool _olusturuldu;

        /// <summary>Görünümü yöneten yönetici; bağlanmadan önce null.</summary>
        public EkranYoneticisi Yonetici { get; private set; }

        /// <summary>Yöneticinin teması.</summary>
        public UiTema Tema => Yonetici != null ? Yonetici.Tema : UiTema.Varsayilan;

        /// <summary>Görünümün kökü; katmanı bütünüyle kaplar.</summary>
        public RectTransform Kok => (RectTransform)transform;

        /// <summary>Güvenli alanı kaplayan içerik kökü. Düğmeler ve metinler buraya.</summary>
        public RectTransform Icerik { get; private set; }

        /// <summary>Girdiyi ve saydamlığı yöneten grup.</summary>
        public CanvasGroup Grup { get; private set; }

        /// <summary>Görünüm şu an gösteriliyor mu?</summary>
        public bool Acik { get; private set; }

        /// <summary>Görünüm girdi alabilir mi (en üstte mi)? Yönetici belirler.</summary>
        public bool GirdiAlir => Grup != null && Grup.interactable;

        /// <summary>Bir kez, ilk bağlanışta: kodla kurulan içerik burada <see cref="Icerik"/> altına yapılır.</summary>
        protected virtual void Olustur()
        {
        }

        /// <summary>Görünüm gösterildi (nesne etkin).</summary>
        protected virtual void Gosterildi()
        {
        }

        /// <summary>Görünüm gizlenmek üzere (nesne bundan sonra etkisizleşir).</summary>
        protected virtual void Gizlendi()
        {
        }

        /// <summary>
        /// Geri tuşu (Android geri, Escape) bu görünüme geldi. İşlendiyse true. Pencerede geri tuşu pencereyi geçmez;
        /// ekranda false dönerse yönetici <see cref="EkranYoneticisi.GeriIslenmedi"/> yayınlar.
        /// </summary>
        public virtual bool GeriIstendi() => false;

        /// <summary>Yönetici çağırır: görünümü katmana yerleştirir, grubu ve içerik kökünü hazırlar.</summary>
        internal void Bagla(EkranYoneticisi yonetici, RectTransform katman)
        {
            Yonetici = yonetici;
            Kok.SetParent(katman, false);
            UiAraclari.Doldur(Kok);
            gameObject.layer = 5;

            Grup = GetComponent<CanvasGroup>();
            if (Grup == null)
            {
                Grup = gameObject.AddComponent<CanvasGroup>();
            }

            var icerik = transform.Find(IcerikAdi) as RectTransform;
            if (icerik == null)
            {
                icerik = UiAraclari.Ac(IcerikAdi, transform);
            }

            var uygulayici = icerik.GetComponent<GuvenliAlanUygulayici>();
            if (uygulayici == null)
            {
                uygulayici = icerik.gameObject.AddComponent<GuvenliAlanUygulayici>();
            }

            Icerik = icerik;
            uygulayici.Bul();

            if (!_olusturuldu)
            {
                _olusturuldu = true;
                Olustur();
            }
        }

        internal void GosterIc()
        {
            gameObject.SetActive(true);
            Acik = true;
            Gosterildi();
        }

        internal void GizleIc()
        {
            if (!Acik)
            {
                gameObject.SetActive(false);
                return;
            }

            Acik = false;
            Gizlendi();
            gameObject.SetActive(false);
        }

        internal void GirdiyeAc(bool acik)
        {
            if (Grup != null)
            {
                Grup.interactable = acik;
                Grup.blocksRaycasts = acik;
            }
        }
    }

    /// <summary>
    /// Tam ekranın tabanı (S1-14): bölüm öncesi, oyun göstergesi, sonuç gibi. <see cref="UiKatmani.Ekran"/>
    /// katmanındadır; aynı anda yalnız biri açıktır (<see cref="EkranYoneticisi.EkranaGec"/>). Üstünde pencere açıkken
    /// girdi almaz.
    /// </summary>
    public abstract class UiEkrani : UiGorunumu
    {
    }
}
