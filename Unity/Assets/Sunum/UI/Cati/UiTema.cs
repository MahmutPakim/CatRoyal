using System;
using TMPro;
using UnityEngine;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Arayüz görsellerinin anahtarları (GorselKatalogu şeması: <c>ui/&lt;ad&gt;</c>, K3). Çerçeveler dokuz dilimlidir.
    /// Yeni bir arayüz görseli gerektiğinde anahtar buraya ve katalogdaki tanımlar listesine eklenir.
    /// </summary>
    public static class UiAnahtarlari
    {
        public const string Dugme = "ui/dugme";
        public const string DugmeKirmizi = "ui/dugme_kirmizi";
        public const string DugmeMavi = "ui/dugme_mavi";
        public const string DugmeTuruncu = "ui/dugme_turuncu";
        public const string DugmeGri = "ui/dugme_gri";

        // Araclar/GorselUret/arayuz_takimi.py çizer.
        public const string IcKutu = "ui/ic_kutu";
        public const string Plaket = "ui/plaket";
        public const string GostergeZemin = "ui/gosterge_zemin";
        public const string GostergeKenar = "ui/gosterge_kenar";
        public const string Madalyon = "ui/madalyon";
        public const string MadalyonOn = "ui/madalyon_on";
        public const string MadalyonMaske = "ui/madalyon_maske";
        public const string CubukYuva = "ui/cubuk_yuva";
        public const string CubukDolgu = "ui/cubuk_dolgu";
        public const string Rozet = "ui/rozet";
        public const string AracTekHucre = "ui/arac_tek_hucre";
        public const string AracSatir = "ui/arac_satir";
        public const string AracSutun = "ui/arac_sutun";
        public const string AracKaristir = "ui/arac_karistir";
        public const string SimgeKilit = "ui/simge_kilit";
        public const string SimgeOnay = "ui/simge_onay";
        public const string SimgeKupa = "ui/simge_kupa";
        public const string SimgeHamle = "ui/simge_hamle";
        public const string Panel = "ui/panel";
        public const string SimgePara = "ui/simge_para";

        /// <summary>Eklemli kralın parça dokusu.</summary>
        public const string KralParcalar = "ui/kral_parcalar";
        public const string Logo = "ui/logo";
        public const string Arkaplan = "ui/arkaplan";
        public const string Serit = "ui/serit";
        public const string Hap = "ui/hap";
        public const string YuvarlakDugme = "ui/yuvarlak_dugme";
        public const string SimgeKalp = "ui/simge_kalp";
        public const string SimgeYildiz = "ui/simge_yildiz";
        public const string SimgeAyar = "ui/simge_ayar";
        public const string SimgeGeri = "ui/simge_geri";
        public const string SimgeKapat = "ui/simge_kapat";
        public const string SimgeMuzik = "ui/simge_muzik";
        public const string SimgeSes = "ui/simge_ses";
        public const string SimgeTitresim = "ui/simge_titresim";

        // Araclar/SahneUret/simgeler_ana.py çizer.
        public const string SekmeMagaza = "ui/sekme_magaza";
        public const string SekmeSaray = "ui/sekme_saray";
        public const string SekmeAna = "ui/sekme_ana";
        public const string SekmeOyunlar = "ui/sekme_oyunlar";
        public const string SekmeOduller = "ui/sekme_oduller";
        public const string AnaGunluk = "ui/ana_gunluk";
        public const string AnaSezon = "ui/ana_sezon";
        public const string AnaHaftalik = "ui/ana_haftalik";
        public const string AnaSandik = "ui/ana_sandik";
        public const string AnaSandikAcik = "ui/ana_sandik_acik";
        public const string AnaCekic = "ui/ana_cekic";
        public const string AnaSonsuzCan = "ui/ana_sonsuz_can";
        public const string KartFirlat = "ui/kart_firlat";
        public const string KartKurtarma = "ui/kart_kurtarma";

        /// <summary>Kurtarma sahnesinin kapak resmi: önek + sahne adı.</summary>
        public const string KurtarmaKapagi = "ui/kapak_";
    }

    /// <summary>
    /// Yer tutucu arayüz teması (S1-13): renkler, yazı tipi, yazı boyutları, boşluklar ve çerçeve görselleri. Ekranlar
    /// renk ve görseli doğrudan yazmaz, buradan alır; sanat geldiğinde yalnız bu sınıf ya da
    /// <see cref="GorselKaynagi"/> değişir. Ölçüler tuval birimidir (1080 genişlik, K4).
    ///
    /// Görseller tek bir noktadan gelir: <see cref="Gorsel"/> → <see cref="GorselKaynagi"/>. Kaynak bağlı değilse ya
    /// da dosya yoksa <see cref="Boya"/> düz renkli yer tutucu çizer. <see cref="Varsayilan"/> tema GorselKatalogu'na
    /// bağlıdır (<c>GorselKatalogu.DosyaSprite</c>); <c>new UiTema()</c> bağsız, yalnız yer tutucu çizer.
    /// </summary>
    public sealed class UiTema
    {
        /// <summary>Oyunun kullandığı tema. <see cref="EkranYoneticisi.Kur"/> başka bir tema verilmezse bunu kullanır.</summary>
        public static UiTema Varsayilan { get; } = new UiTema { GorselKaynagi = GorselKatalogu.DosyaSprite };

        // ------------------------------------------------------------------ Renkler (yer tutucu)

        public Color Arkaplan { get; set; } = new Color(0.11f, 0.07f, 0.17f, 1f);
        public Color Panel { get; set; } = new Color(0.26f, 0.14f, 0.36f, 1f);
        public Color PanelKenari { get; set; } = new Color(0.55f, 0.40f, 0.68f, 1f);
        public Color Dugme { get; set; } = new Color(0.27f, 0.70f, 0.30f, 1f);
        public Color DugmeBasili { get; set; } = new Color(0.19f, 0.52f, 0.22f, 1f);
        public Color DugmePasif { get; set; } = new Color(0.35f, 0.37f, 0.42f, 1f);
        public Color DugmeMetni { get; set; } = Color.white;
        public Color Metin { get; set; } = new Color(0.95f, 0.95f, 0.97f, 1f);
        public Color SolukMetin { get; set; } = new Color(0.70f, 0.72f, 0.78f, 1f);
        public Color Vurgu { get; set; } = new Color(1f, 0.80f, 0.25f, 1f);
        public Color Olumlu { get; set; } = new Color(0.35f, 0.80f, 0.45f, 1f);
        public Color Olumsuz { get; set; } = new Color(0.92f, 0.33f, 0.33f, 1f);

        /// <summary>Pencerelerin arkasındaki karartma.</summary>
        public Color Karartma { get; set; } = new Color(0f, 0f, 0f, 0.6f);

        public Color BildirimArkaplani { get; set; } = new Color(0.08f, 0.04f, 0.12f, 0.9f);

        // ------------------------------------------------------------------ Yazı

        /// <summary>Yazı tipi varlığının <c>Resources</c> yolu (S1-15): Türkçe karakterli (ğ, ş, ı, İ, ç, ö, ü) SDF yazı tipi.</summary>
        public const string YaziTipiYolu = "CatRoyal/UiYazisi SDF";

        private TMP_FontAsset _yaziTipi;
        private bool _yaziTipiYuklendi;

        /// <summary>
        /// Arayüz yazı tipi. Atanmadıysa <see cref="YaziTipiYolu"/>'ndaki Türkçe karakterli varlık yüklenir (prefab üretici
        /// ya da <c>CatRoyal → Arayüz → Yazı Tipini Üret</c> yaratır); o da yoksa null kalır ve TextMesh Pro'nun varsayılanı
        /// kullanılır. Yazı tipi statik atlaslıdır (ASCII, Türkçe harfler ve yaygın noktalama); listede olmayan harf TextMesh Pro'nun varsayılanına düşer.
        /// </summary>
        public TMP_FontAsset YaziTipi
        {
            get
            {
                if (_yaziTipi == null && !_yaziTipiYuklendi)
                {
                    _yaziTipiYuklendi = true;
                    _yaziTipi = Resources.Load<TMP_FontAsset>(YaziTipiYolu);
                }

                return _yaziTipi;
            }
            set
            {
                _yaziTipi = value;
                _yaziTipiYuklendi = value != null;
            }
        }

        public float BaslikBoyutu { get; set; } = 64f;
        public float GovdeBoyutu { get; set; } = 44f;
        public float KucukBoyut { get; set; } = 34f;

        // ------------------------------------------------------------------ Ölçüler (tuval birimi)

        /// <summary>Ekran kenarından içeriğe boşluk.</summary>
        public float KenarBoslugu { get; set; } = 32f;

        /// <summary>Öğeler arası boşluk.</summary>
        public float Aralik { get; set; } = 24f;

        public float DugmeYuksekligi { get; set; } = 128f;

        /// <summary>Pencere panelinin genişliği.</summary>
        public float PencereGenisligi { get; set; } = 900f;

        // ------------------------------------------------------------------ Görseller

        /// <summary>
        /// Arayüz görsellerinin TEK kaynağı: <c>ui/&lt;ad&gt;</c> anahtarından sprite; yoksa null. Bağlı değilse
        /// bütün çerçeveler düz renkli yer tutucudur.
        /// </summary>
        public Func<string, Sprite> GorselKaynagi { get; set; }

        /// <summary>Anahtarın sprite'ı; kaynak bağlı değilse ya da dosya yoksa null.</summary>
        public Sprite Gorsel(string anahtar) => GorselKaynagi?.Invoke(anahtar);

        /// <summary>
        /// Görüntüyü anahtarın görseliyle boyar: dosya varsa sprite (kenarlıysa dokuz dilimli) ve beyaz renk; yoksa
        /// sprite'sız, <paramref name="yerTutucuRengi"/> renginde düz dikdörtgen.
        /// </summary>
        /// <returns>Dosyadan bir görsel konduysa true.</returns>
        public bool Boya(UnityEngine.UI.Image hedef, string anahtar, Color yerTutucuRengi)
        {
            var sprite = Gorsel(anahtar);
            if (sprite == null)
            {
                hedef.sprite = null;
                hedef.type = UnityEngine.UI.Image.Type.Simple;
                hedef.color = yerTutucuRengi;
                return false;
            }

            hedef.sprite = sprite;
            hedef.type = sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            hedef.color = Color.white;
            DilimUyumu.Ekle(hedef);
            return true;
        }

        /// <summary>Metne temanın yazı tipini ve rengini verir (yazı tipi null ise TMP varsayılanı kalır).</summary>
        public void Yazdir(TMP_Text hedef, float boyut, Color renk)
        {
            if (YaziTipi != null)
            {
                hedef.font = YaziTipi;
            }

            hedef.fontSize = boyut;
            hedef.color = renk;
        }
    }
}
