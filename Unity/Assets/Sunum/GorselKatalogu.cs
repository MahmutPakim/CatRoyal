using System;
using System.Collections.Generic;
using System.Text;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Yapilandirma;
using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>Bir görselin ana şekline eklenen küçük parça (örneğin bombanın fitili). Yalnızca yer tutucularda olur.</summary>
    public sealed class GorselParcasi
    {
        public GorselParcasi(string ad, Sprite sprite, Color renk, float olcek, int siraArtisi)
        {
            Ad = ad;
            Sprite = sprite;
            Renk = renk;
            Olcek = olcek;
            SiraArtisi = siraArtisi;
        }

        public string Ad { get; }
        public Sprite Sprite { get; }
        public Color Renk { get; }

        /// <summary>Ana şeklin yerel ölçeğine göre ölçek.</summary>
        public float Olcek { get; }

        /// <summary>Ana şeklin çizim sırasına eklenen değer.</summary>
        public int SiraArtisi { get; }
    }

    /// <summary>
    /// Bir anahtarın çözümü: dosya varsa dosyanın sprite'ı, yoksa kodla çizilen yer tutucu (S1-08). Değişmezdir;
    /// önbellekten paylaşılır.
    /// </summary>
    public sealed class GorselKarsiligi
    {
        private static readonly IReadOnlyList<GorselParcasi> BosParcalar = new GorselParcasi[0];

        public GorselKarsiligi(
            string anahtar, Sprite sprite, Color renk, float olcek, bool dosyaVar, bool katmanliDosya,
            bool dokuzDilim, IReadOnlyList<GorselParcasi> parcalar = null)
        {
            Anahtar = anahtar;
            Sprite = sprite;
            Renk = renk;
            Olcek = olcek;
            DosyaVar = dosyaVar;
            KatmanliDosya = katmanliDosya;
            DokuzDilim = dokuzDilim;
            Parcalar = parcalar ?? BosParcalar;
        }

        /// <summary>Çözülen anahtar: dosya bulunduysa dosyanın, yoksa istenen ilk anahtar.</summary>
        public string Anahtar { get; }

        public Sprite Sprite { get; }

        /// <summary>SpriteRenderer.color değeri. Dosyada beyazdır (çizim kendi rengindedir); yer tutucuda taşın rengidir.</summary>
        public Color Renk { get; }

        /// <summary>Nesnenin yerel ölçeği. Dosyada 1'dir: ölçü şartnamedeki piksel boyutundan gelir.</summary>
        public float Olcek { get; }

        /// <summary>Görsel bir dosyadan mı geldi? False ise kodla çizilen yer tutucudur.</summary>
        public bool DosyaVar { get; }

        /// <summary>
        /// Dosya katman sayısını kendisi gösteriyor (anahtarın sonunda katman numarası var). True ise katman noktaları
        /// eklenmez; false ise (yer tutucu ya da katmansız tek dosya) kalan katman küçük noktalarla gösterilir.
        /// </summary>
        public bool KatmanliDosya { get; }

        /// <summary>Dokuz dilimli (Sliced) çizilir; boyut SpriteRenderer.size ile verilir.</summary>
        public bool DokuzDilim { get; }

        public IReadOnlyList<GorselParcasi> Parcalar { get; }
    }

    /// <summary>Anahtar şemasındaki bir görselin şartname bilgisi (piksel ölçüsü, pivot, kenar payı).</summary>
    public sealed class GorselTanimi
    {
        public GorselTanimi(
            string anahtar, string grup, string aciklama, int genislik, int yukseklik, float ppu, int kenarPayi,
            Vector2 pivot, Vector4 cerceve, bool yerTutucuVar = true)
        {
            Anahtar = anahtar;
            Grup = grup;
            Aciklama = aciklama;
            Genislik = genislik;
            Yukseklik = yukseklik;
            Ppu = ppu;
            KenarPayi = kenarPayi;
            Pivot = pivot;
            Cerceve = cerceve;
            YerTutucuVar = yerTutucuVar;
        }

        public string Anahtar { get; }
        public string Grup { get; }
        public string Aciklama { get; }
        public int Genislik { get; }
        public int Yukseklik { get; }

        /// <summary>Dünya biriminin kaç pikselden oluştuğu (Pixels Per Unit).</summary>
        public float Ppu { get; }

        /// <summary>Çizimin kenarlardan bırakacağı saydam pay (piksel).</summary>
        public int KenarPayi { get; }

        /// <summary>Pivot, görselin boyutuna oranla (0..1); sol-alt (0,0).</summary>
        public Vector2 Pivot { get; }

        /// <summary>Dokuz dilim kenarlıkları, piksel: sol, alt, sağ, üst. Sıfırsa dokuz dilim yoktur.</summary>
        public Vector4 Cerceve { get; }

        /// <summary>Kodla çizilen yer tutucusu var mı? Yoksa anahtar ileri bir iş için ayrılmıştır.</summary>
        public bool YerTutucuVar { get; }

        public bool DokuzDilim => Cerceve != Vector4.zero;

        /// <summary>Proje içindeki dosya yolu (PNG).</summary>
        public string VarlikYolu => GorselKatalogu.VarlikKlasoru + "/" + Anahtar + ".png";
    }

    /// <summary>Çizim yer tutucusunun rengini belirleyen nokta çeşitleri.</summary>
    public enum NoktaTuru
    {
        Engel,
        UstKatman,
        AltKatman,
    }

    /// <summary>
    /// Görsel kataloğu (S1-08): anahtara karşılık <c>Resources/Gorseller/&lt;anahtar&gt;.png</c> dosyası varsa onu, yoksa
    /// kodla çizilen yer tutucuyu verir. Renk, şekil ve ölçek bilgisi yalnızca buradadır; görünüm sınıfları anahtarı
    /// ister, sonucu çizer. Anahtar şeması ve ölçüler docs/gorsel_sartnamesi.md'dedir.
    /// </summary>
    public static class GorselKatalogu
    {
        /// <summary>Resources altındaki klasör adı.</summary>
        public const string KaynakKlasoru = "Gorseller";

        /// <summary>Proje içindeki klasör yolu.</summary>
        public const string VarlikKlasoru = "Assets/Resources/Gorseller";

        public const int TasRenkSayisi = 6;
        public const int MiniOyunSeviyeSayisi = 8;

        /// <summary>Tahtada bir hücrenin piksel karşılığı (PPU).</summary>
        public const float HucrePikseli = 128f;

        private const float MiniOyunPikseli = 256f;

        private static readonly Dictionary<string, Sprite> Dosyalar = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, GorselKarsiligi> Cozumler = new Dictionary<string, GorselKarsiligi>();
        private static readonly HashSet<string> YerTutucuKullanilanlar = new HashSet<string>();
        private static IReadOnlyList<GorselTanimi> _tanimlar;

        private static readonly Color[] TasRenkleri =
        {
            new Color(0.90f, 0.26f, 0.26f),
            new Color(0.26f, 0.52f, 0.95f),
            new Color(0.30f, 0.78f, 0.38f),
            new Color(0.97f, 0.82f, 0.22f),
            new Color(0.68f, 0.40f, 0.90f),
            new Color(0.98f, 0.58f, 0.20f),
        };

        private static readonly Color[] SeviyeRenkleri =
        {
            new Color(0.95f, 0.45f, 0.45f), new Color(0.98f, 0.70f, 0.35f), new Color(0.97f, 0.88f, 0.40f),
            new Color(0.55f, 0.85f, 0.45f), new Color(0.40f, 0.80f, 0.85f), new Color(0.45f, 0.60f, 0.95f),
            new Color(0.70f, 0.50f, 0.92f), new Color(0.93f, 0.52f, 0.80f),
        };

        /// <summary>Engel arketipleri: anahtar adı ve azami katmanı veren parametre (yoksa 1).</summary>
        private static readonly (EngelArketipi Arketip, string Ad, string AzamiParametre)[] EngelArketipleri =
        {
            (EngelArketipi.KatmanliBlok, "katmanli_blok", "katman_azami_katmanli_blok"),
            (EngelArketipi.SertBlok, "sert_blok", "katman_azami_sert_blok"),
            (EngelArketipi.DusenKirilabilir, "dusen_kirilabilir", "katman_azami_dusen_kirilabilir"),
            (EngelArketipi.AsagiInenToplanabilir, "toplanabilir", null),
            (EngelArketipi.CokluVurusBlogu, "coklu_vurus", "katman_azami_coklu_vurus"),
            (EngelArketipi.KaydirilamayanDusenBlok, "kaydirilamayan_dusen", null),
            (EngelArketipi.ParaTasi, "para_tasi", null),
            (EngelArketipi.Uretici, "uretici", "katman_azami_uretici"),
            (EngelArketipi.YayilanTehlike, "yayilan_tehlike", null),
            (EngelArketipi.HamleSonuHareketli, "hamle_sonu_hareketli", null),
        };

        private static readonly (KatmanArketipi Arketip, string Ad, string AzamiParametre)[] KatmanArketipleri =
        {
            (KatmanArketipi.Zemin, "zemin", "katman_azami_zemin"),
            (KatmanArketipi.YayilanZemin, "yayilan_zemin", null),
            (KatmanArketipi.YapiskanKaplama, "yapiskan_kaplama", null),
            (KatmanArketipi.Kilit, "kilit", "katman_azami_kilit"),
            (KatmanArketipi.Ortu, "ortu", "katman_azami_ortu"),
            (KatmanArketipi.SertKaplama, "sert_kaplama", "katman_azami_sert_kaplama"),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OynatmadaSifirla() => OnbellegiSifirla();

        /// <summary>Dosya ve çözüm önbelleklerini boşaltır (klasöre dosya eklenince editör çağırır).</summary>
        public static void OnbellegiSifirla()
        {
            Dosyalar.Clear();
            Cozumler.Clear();
            YerTutucuKullanilanlar.Clear();
        }

        // ------------------------------------------------------------------ Anahtar üretimi

        /// <summary>Türkçe ada (bölüm dosyasındaki engel/katman adı) karşılık gelen ASCII anahtar parçası.</summary>
        public static string Sadelestir(string ad)
        {
            var sb = new StringBuilder(ad.Length);
            foreach (char c in ad)
            {
                switch (c)
                {
                    case 'ı': case 'İ': sb.Append('i'); break;
                    case 'ş': case 'Ş': sb.Append('s'); break;
                    case 'ğ': case 'Ğ': sb.Append('g'); break;
                    case 'ü': case 'Ü': sb.Append('u'); break;
                    case 'ö': case 'Ö': sb.Append('o'); break;
                    case 'ç': case 'Ç': sb.Append('c'); break;
                    default:
                        if (c >= 'A' && c <= 'Z') sb.Append(char.ToLowerInvariant(c));
                        else if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                        else if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
                        break;
                }
            }

            return sb.ToString().Trim('_');
        }

        public static string TasAnahtari(int renk) => "tas/renk_" + (((renk % TasRenkSayisi) + TasRenkSayisi) % TasRenkSayisi);

        public static string OzelAnahtari(TasTuru tur)
        {
            switch (tur)
            {
                case TasTuru.Cizgi: return "ozel/cizgi";
                case TasTuru.Bomba: return "ozel/bomba";
                case TasTuru.Gudumlu: return "ozel/gudumlu";
                case TasTuru.RenkKuresi: return "ozel/renk_kuresi";
                default: return null;
            }
        }

        public static string MiniOyunNesneAnahtari(int seviye) => "minioyun/nesne_" + Mathf.Max(1, seviye);

        private static string EngelArketipAdi(EngelArketipi arketip)
        {
            foreach (var kayit in EngelArketipleri)
            {
                if (kayit.Arketip == arketip) return kayit.Ad;
            }

            return Sadelestir(arketip.ToString());
        }

        private static string KatmanArketipAdi(KatmanArketipi arketip)
        {
            foreach (var kayit in KatmanArketipleri)
            {
                if (kayit.Arketip == arketip) return kayit.Ad;
            }

            return Sadelestir(arketip.ToString());
        }

        // ------------------------------------------------------------------ Dosya erişimi

        /// <summary>Anahtarın dosyası varsa sprite'ı, yoksa null.</summary>
        public static Sprite DosyaSprite(string anahtar)
        {
            if (Dosyalar.TryGetValue(anahtar, out var sprite) && (sprite != null || ReferenceEquals(sprite, null)))
            {
                // Canlı sprite ya da kaydedilmiş "dosya yok" (null); yok edilmiş eski nesne yeniden yüklenir.
                return sprite;
            }

            sprite = Resources.Load<Sprite>(KaynakKlasoru + "/" + anahtar);
            Dosyalar[anahtar] = sprite;
            return sprite;
        }

        public static bool DosyaVarMi(string anahtar) => DosyaSprite(anahtar) != null;

        /// <summary>Bu oturumda yer tutucuyla çizilen anahtarlar (menü, oyun sırasında sayar).</summary>
        public static IReadOnlyCollection<string> YerTutucuylaCizilenler => YerTutucuKullanilanlar;

        // ------------------------------------------------------------------ Çözüm

        /// <summary>Anahtarın kendisi (katmansız): dosya varsa dosya, yoksa kayıtlı yer tutucu; kayıt yoksa null.</summary>
        public static GorselKarsiligi Al(string anahtar)
        {
            return Coz(anahtar, new[] { (anahtar, false) }, () => YerTutucu(anahtar));
        }

        public static GorselKarsiligi Tas(int renk)
        {
            string anahtar = TasAnahtari(renk);
            return Al(anahtar);
        }

        public static GorselKarsiligi Ozel(TasTuru tur)
        {
            string anahtar = OzelAnahtari(tur);
            return anahtar == null ? null : Al(anahtar);
        }

        /// <summary>
        /// Engel: <c>engel/&lt;ad&gt;/&lt;katman&gt;</c>, bulunamazsa <c>engel/&lt;ad&gt;</c>, sonra
        /// <c>engel/_&lt;arketip&gt;/&lt;katman&gt;</c> ve <c>engel/_&lt;arketip&gt;</c>; hiçbiri yoksa arketipin yer tutucusu.
        /// </summary>
        public static GorselKarsiligi Engel(EngelTanimi tanim, int katman)
        {
            string ad = Sadelestir(tanim.Ad);
            string ark = "_" + EngelArketipAdi(tanim.Arketip);
            string anahtar = "engel/" + ad + "/" + katman;
            return Coz(
                anahtar + "|" + ark,
                new[]
                {
                    (anahtar, true), ("engel/" + ad, false),
                    ("engel/" + ark + "/" + katman, true), ("engel/" + ark, false),
                },
                () => EngelYerTutucusu("engel/" + ark + "/" + katman, tanim.Arketip));
        }

        /// <summary>Hücre katmanı (zemin ya da üst katman); anahtar zinciri engelinkiyle aynıdır (<c>katman/...</c>).</summary>
        public static GorselKarsiligi Katman(KatmanTanimi tanim, int katman)
        {
            string ad = Sadelestir(tanim.Ad);
            string ark = "_" + KatmanArketipAdi(tanim.Arketip);
            string anahtar = "katman/" + ad + "/" + katman;
            return Coz(
                anahtar + "|" + ark,
                new[]
                {
                    (anahtar, true), ("katman/" + ad, false),
                    ("katman/" + ark + "/" + katman, true), ("katman/" + ark, false),
                },
                () => KatmanYerTutucusu("katman/" + ark + "/" + katman, tanim.Arketip));
        }

        public static GorselKarsiligi HucreZemini() => Al("hucre/zemin");

        public static GorselKarsiligi Parlama() => Al("efekt/parlama");

        public static GorselKarsiligi Isin() => Al("efekt/isin");

        public static GorselKarsiligi UcanGudumlu() => Al("efekt/gudumlu");

        public static GorselKarsiligi MiniOyunNesnesi(int seviye)
        {
            string anahtar = MiniOyunNesneAnahtari(seviye);
            return Coz(anahtar, new[] { (anahtar, false) }, () => SeviyeYerTutucusu(anahtar, Mathf.Max(1, seviye)));
        }

        /// <summary>Mini oyun nesnesinin seviyesine ait renk (yer tutucu ve parçacıklar).</summary>
        public static Color SeviyeRengi(int seviye) => SeviyeRenkleri[(Mathf.Max(1, seviye) - 1) % SeviyeRenkleri.Length];

        public static GorselKarsiligi MiniOyunGizli() => Al("minioyun/gizli");

        public static GorselKarsiligi MiniOyunMasasi() => Al("minioyun/masa");

        public static GorselKarsiligi MiniOyunKaybetmeCizgisi() => Al("minioyun/kaybetme_cizgisi");

        public static GorselKarsiligi MiniOyunIpucu() => Al("minioyun/ipucu");

        /// <summary>Katman sayısını gösteren küçük nokta (dosya katmanlı değilse); dosyası yoktur, yalnız yer tutucudur.</summary>
        public static GorselKarsiligi Nokta(NoktaTuru tur)
        {
            string anahtar = "nokta/" + tur;
            if (Cozumler.TryGetValue(anahtar, out var onceki) && onceki.Sprite != null)
            {
                return onceki;
            }

            var renk = tur == NoktaTuru.AltKatman ? new Color(1f, 0.95f, 0.8f, 0.9f) : Color.white;
            var karsilik = new GorselKarsiligi(anahtar, SekilUretici.Daire, renk, 0.16f, false, false, false);
            Cozumler[anahtar] = karsilik;
            return karsilik;
        }

        private static GorselKarsiligi Coz(string onbellekAnahtari, (string Anahtar, bool Katmanli)[] adaylar, Func<GorselKarsiligi> yerTutucu)
        {
            // Aynı çözüm sürekli aranmasın; ama klasöre eklenen dosya OnbellegiSifirla ile görünür.
            if (Cozumler.TryGetValue(onbellekAnahtari, out var onceki) && (onceki.Sprite != null))
            {
                return onceki;
            }

            foreach (var aday in adaylar)
            {
                var sprite = DosyaSprite(aday.Anahtar);
                if (sprite != null)
                {
                    var tanim = TanimBul(aday.Anahtar);
                    var karsilik = new GorselKarsiligi(aday.Anahtar, sprite, Color.white, 1f, true, aday.Katmanli, tanim != null && tanim.DokuzDilim);
                    Cozumler[onbellekAnahtari] = karsilik;
                    return karsilik;
                }
            }

            var yer = yerTutucu();
            if (yer != null)
            {
                Cozumler[onbellekAnahtari] = yer;
                YerTutucuKullanilanlar.Add(yer.Anahtar);
            }

            return yer;
        }

        // ------------------------------------------------------------------ Yer tutucular

        private static GorselKarsiligi Yer(string anahtar, Sprite sprite, Color renk, float olcek, params GorselParcasi[] parcalar) =>
            new GorselKarsiligi(anahtar, sprite, renk, olcek, false, false, false, parcalar);

        private static GorselKarsiligi YerTutucu(string anahtar)
        {
            if (anahtar.StartsWith("tas/renk_", StringComparison.Ordinal) && int.TryParse(anahtar.Substring(9), out int renk))
            {
                return Yer(anahtar, SekilUretici.Daire, TasRenkleri[renk % TasRenkleri.Length], 0.82f);
            }

            switch (anahtar)
            {
                case "ozel/cizgi":
                    return Yer(anahtar, SekilUretici.Kare, new Color(0.95f, 0.95f, 1f), 0.8f,
                        new GorselParcasi("Yon", SekilUretici.Serit, new Color(0.15f, 0.2f, 0.45f), 1f, 1));
                case "ozel/bomba":
                    return Yer(anahtar, SekilUretici.Daire, new Color(0.18f, 0.18f, 0.2f), 0.84f,
                        new GorselParcasi("Fitil", SekilUretici.Daire, new Color(1f, 0.4f, 0.2f), 0.4f, 1));
                case "ozel/gudumlu":
                    return Yer(anahtar, SekilUretici.Elmas, new Color(0.3f, 0.9f, 0.95f), 0.95f);
                case "ozel/renk_kuresi":
                    return Yer(anahtar, SekilUretici.Halka, Color.white, 0.9f,
                        new GorselParcasi("Cekirdek", SekilUretici.Daire, new Color(0.95f, 0.3f, 0.85f), 0.45f, 1));
                case "hucre/zemin":
                    return Yer(anahtar, SekilUretici.Kare, new Color(0.16f, 0.18f, 0.24f), 0.96f);
                case "efekt/parlama":
                    return Yer(anahtar, SekilUretici.Kare, new Color(1f, 1f, 1f, 0.7f), 0.96f);
                case "efekt/isin":
                    return Yer(anahtar, SekilUretici.Elmas, new Color(1f, 0.6f, 0.95f), 0.25f);
                case "efekt/gudumlu":
                    return Yer(anahtar, SekilUretici.Elmas, new Color(0.3f, 0.9f, 0.95f), 0.5f);
                case "minioyun/gizli":
                    return Yer(anahtar, SekilUretici.Daire, new Color(0.42f, 0.44f, 0.50f), 1f);
                case "minioyun/masa":
                    return Yer(anahtar, SekilUretici.Kare, new Color(0.15f, 0.17f, 0.23f), 1f);
                case "minioyun/kaybetme_cizgisi":
                    return Yer(anahtar, SekilUretici.Kare, new Color(0.95f, 0.30f, 0.30f, 0.8f), 1f);
                case "minioyun/ipucu":
                    return Yer(anahtar, SekilUretici.Halka, new Color(1f, 1f, 1f, 0.9f), 1f);
                default:
                    if (anahtar.StartsWith("minioyun/nesne_", StringComparison.Ordinal) && int.TryParse(anahtar.Substring(15), out int seviye))
                    {
                        return SeviyeYerTutucusu(anahtar, seviye);
                    }

                    return null;
            }
        }

        private static GorselKarsiligi SeviyeYerTutucusu(string anahtar, int seviye) =>
            Yer(anahtar, SekilUretici.Daire, SeviyeRengi(seviye), 1f);

        private static GorselKarsiligi EngelYerTutucusu(string anahtar, EngelArketipi arketip)
        {
            Sprite sekil = SekilUretici.Kare;
            Color renk;
            float olcek = 0.9f;
            switch (arketip)
            {
                case EngelArketipi.SertBlok: renk = new Color(0.5f, 0.52f, 0.58f); break;
                case EngelArketipi.DusenKirilabilir: renk = new Color(0.25f, 0.62f, 0.6f); olcek = 0.74f; break;
                case EngelArketipi.AsagiInenToplanabilir: renk = new Color(1f, 0.78f, 0.2f); sekil = SekilUretici.Elmas; olcek = 0.86f; break;
                case EngelArketipi.CokluVurusBlogu: renk = new Color(0.62f, 0.36f, 0.3f); break;
                case EngelArketipi.KaydirilamayanDusenBlok: renk = new Color(0.4f, 0.42f, 0.5f); olcek = 0.8f; break;
                case EngelArketipi.ParaTasi: renk = new Color(1f, 0.84f, 0.3f); sekil = SekilUretici.Halka; break;
                case EngelArketipi.Uretici: renk = new Color(0.58f, 0.34f, 0.7f); break;
                case EngelArketipi.YayilanTehlike: renk = new Color(0.18f, 0.4f, 0.22f); break;
                default: renk = new Color(0.58f, 0.42f, 0.28f); break;
            }

            return Yer(anahtar, sekil, renk, olcek);
        }

        private static GorselKarsiligi KatmanYerTutucusu(string anahtar, KatmanArketipi arketip)
        {
            switch (arketip)
            {
                case KatmanArketipi.Zemin: return Yer(anahtar, SekilUretici.Kare, new Color(0.55f, 0.43f, 0.26f), 0.96f);
                case KatmanArketipi.YayilanZemin: return Yer(anahtar, SekilUretici.Kare, new Color(0.20f, 0.42f, 0.30f), 0.96f);
                case KatmanArketipi.Kilit: return Yer(anahtar, SekilUretici.Cerceve, new Color(0.85f, 0.88f, 0.95f, 1f), 0.98f);
                case KatmanArketipi.YapiskanKaplama: return Yer(anahtar, SekilUretici.Kare, new Color(1f, 0.55f, 0.75f, 0.55f), 0.98f);
                case KatmanArketipi.Ortu: return Yer(anahtar, SekilUretici.Kare, new Color(0.20f, 0.26f, 0.45f, 1f), 0.98f);
                default: return Yer(anahtar, SekilUretici.Kare, new Color(1f, 1f, 1f, 0.55f), 0.98f);
            }
        }

        // ------------------------------------------------------------------ Şartname kayıtları

        /// <summary>
        /// Şartnamedeki bütün anahtarlar. Engel ve katman satırlarının katman sayısı parametrelerden
        /// (<c>katman_azami_*</c>) gelir; tablo verilmezse bir katman varsayılır.
        /// </summary>
        public static IReadOnlyList<GorselTanimi> Tanimlar(ParametreTablosu parametreler = null)
        {
            if (parametreler == null && _tanimlar != null)
            {
                return _tanimlar;
            }

            var liste = new List<GorselTanimi>();
            var orta = new Vector2(0.5f, 0.5f);
            Vector4 yok = Vector4.zero;

            for (int i = 0; i < TasRenkSayisi; i++)
            {
                liste.Add(new GorselTanimi("tas/renk_" + i, "tas", "Normal taş, renk " + i + "; her rengin siluet şekli de ayrı olmalı (renk körlüğü).",
                    128, 128, HucrePikseli, 8, orta, yok));
            }

            liste.Add(new GorselTanimi("ozel/cizgi", "ozel", "Çizgi taşı; yatay çizilir, dikey için oyunda 90° döndürülür.", 128, 128, HucrePikseli, 6, orta, yok));
            liste.Add(new GorselTanimi("ozel/bomba", "ozel", "Bomba taşı.", 128, 128, HucrePikseli, 6, orta, yok));
            liste.Add(new GorselTanimi("ozel/gudumlu", "ozel", "Güdümlü taş.", 128, 128, HucrePikseli, 6, orta, yok));
            liste.Add(new GorselTanimi("ozel/renk_kuresi", "ozel", "Renk küresi.", 128, 128, HucrePikseli, 6, orta, yok));

            foreach (var kayit in EngelArketipleri)
            {
                int azami = Azami(parametreler, kayit.AzamiParametre);
                for (int k = 1; k <= azami; k++)
                {
                    liste.Add(new GorselTanimi("engel/_" + kayit.Ad + "/" + k, "engel",
                        "Engel (" + kayit.Ad + "), kalan katman " + k + "; belirli bir engel adı için engel/<ad>/" + k + " ezer.",
                        128, 128, HucrePikseli, 6, orta, yok));
                }
            }

            foreach (var kayit in KatmanArketipleri)
            {
                int azami = Azami(parametreler, kayit.AzamiParametre);
                bool alt = kayit.Arketip == KatmanArketipi.Zemin || kayit.Arketip == KatmanArketipi.YayilanZemin;
                for (int k = 1; k <= azami; k++)
                {
                    liste.Add(new GorselTanimi("katman/_" + kayit.Ad + "/" + k, "katman",
                        (alt ? "Hücre zemini katmanı (taşın altında)" : "Hücre üst katmanı (taşın üstünde)") + " (" + kayit.Ad + "), kalan katman " + k + "; belirli bir katman adı için katman/<ad>/" + k + " ezer.",
                        128, 128, HucrePikseli, 4, orta, yok));
                }
            }

            liste.Add(new GorselTanimi("hucre/zemin", "hucre", "Tahtanın her oynanabilir hücresinin zemini.", 128, 128, HucrePikseli, 4, orta, yok));
            liste.Add(new GorselTanimi("efekt/parlama", "efekt", "Vurulan hücrenin kısa parlaması (oyunda kararır).", 128, 128, HucrePikseli, 4, orta, yok));
            liste.Add(new GorselTanimi("efekt/isin", "efekt", "Renk küresinin ışını: kürenin hücresinden hedefe uçan parça.", 64, 64, HucrePikseli, 4, orta, yok));
            liste.Add(new GorselTanimi("efekt/gudumlu", "efekt", "Güdümlü taşın kalkıştan hedefe uçan hâli.", 64, 64, HucrePikseli, 4, orta, yok));

            for (int s = 1; s <= MiniOyunSeviyeSayisi; s++)
            {
                liste.Add(new GorselTanimi("minioyun/nesne_" + s, "minioyun", "Fırlat-birleştir nesnesi, seviye " + s + "; daire çapı 236 piksel (yarıçap 0,46 birim).",
                    256, 256, MiniOyunPikseli, 10, orta, yok));
            }

            liste.Add(new GorselTanimi("minioyun/gizli", "minioyun", "Gizli nesne (seviyesi görünmez).", 256, 256, MiniOyunPikseli, 10, orta, yok));
            liste.Add(new GorselTanimi("minioyun/ipucu", "minioyun", "Birleşebilecek nesneyi gösteren halka.", 256, 256, MiniOyunPikseli, 10, orta, yok));
            liste.Add(new GorselTanimi("minioyun/masa", "minioyun", "Masa zemini; dokuz dilimli, masaya göre uzar.", 128, 128, HucrePikseli, 0, orta, new Vector4(32, 32, 32, 32)));
            liste.Add(new GorselTanimi("minioyun/kaybetme_cizgisi", "minioyun", "Kaybetme çizgisi; yatayda uzar, dikeyde ince kalır.", 64, 16, HucrePikseli, 0, orta, new Vector4(8, 0, 8, 0)));

            // Arayüz görselleri (UI çatısı; S1-13): yer tutucuları yoktur, dosya yoksa tema düz renk çizer.
            liste.Add(new GorselTanimi("ui/dugme", "ui", "Altın çerçeveli yeşil düğme; dokuz dilimli (Araclar/GorselUret/arayuz_takimi.py).", 256, 256, HucrePikseli, 0, orta, new Vector4(92, 92, 92, 92), false));
            foreach (var ad in new[] { "arac_tek_hucre", "arac_satir", "arac_sutun", "arac_karistir", "simge_kilit", "simge_onay", "simge_kupa", "simge_hamle" })
            {
                liste.Add(new GorselTanimi("ui/" + ad, "ui", "Oyun içi araç ve durum simgesi.", 128, 128, HucrePikseli, 4, orta, yok, false));
            }

            liste.Add(new GorselTanimi("ui/kral_parcalar", "ui", "Eklemli kral kedinin parçaları; Araclar/GorselUret/kral_parcala.py üretir, yerleşimi yanındaki json'dadır.", 2048, 1024, HucrePikseli, 0, orta, yok, false));

            foreach (var renk in new[] { "kirmizi", "mavi", "turuncu", "gri" })
            {
                liste.Add(new GorselTanimi("ui/dugme_" + renk, "ui", "Düğmenin renk çeşidi; dokuz dilimli.", 256, 256, HucrePikseli, 0, orta, new Vector4(92, 92, 92, 92), false));
            }

            liste.Add(new GorselTanimi("ui/panel", "ui", "Panel ve pencere çerçevesi; dokuz dilimli.", 256, 256, HucrePikseli, 0, orta, new Vector4(96, 96, 96, 96), false));
            liste.Add(new GorselTanimi("ui/ic_kutu", "ui", "Panelin içindeki çukur kutu; dokuz dilimli.", 128, 128, HucrePikseli, 0, orta, new Vector4(44, 44, 44, 44), false));
            liste.Add(new GorselTanimi("ui/plaket", "ui", "Oyun göstergesinde hedeflerin krem plaketi; dokuz dilimli.", 256, 256, HucrePikseli, 0, orta, new Vector4(96, 96, 96, 96), false));
            liste.Add(new GorselTanimi("ui/gosterge_zemin", "ui", "Oyun göstergesinin gri tonlu zemini; rengi zorluk çeşidi verir, dokuz dilimli.", 256, 256, HucrePikseli, 0, orta, new Vector4(96, 96, 96, 0), false));
            liste.Add(new GorselTanimi("ui/gosterge_kenar", "ui", "Oyun göstergesinin altın kenarı; dokuz dilimli.", 256, 256, HucrePikseli, 0, orta, new Vector4(96, 96, 96, 0), false));
            liste.Add(new GorselTanimi("ui/madalyon", "ui", "Hamle sayacının ve kralın yuvarlak çerçevesi.", 320, 320, HucrePikseli, 0, orta, yok, false));
            liste.Add(new GorselTanimi("ui/madalyon_on", "ui", "Madalyonun kralın önünde kalan alt yarısı.", 320, 320, HucrePikseli, 0, orta, yok, false));
            liste.Add(new GorselTanimi("ui/madalyon_maske", "ui", "Kralın madalyondan taşma maskesi: altı yuvarlak, üstü açık.", 480, 480, HucrePikseli, 0, orta, yok, false));
            liste.Add(new GorselTanimi("ui/rozet", "ui", "Küçük etiket (zorluk rozeti); gri tonlu, rengi oyunda verilir, dokuz dilimli.", 96, 48, HucrePikseli, 0, orta, new Vector4(23, 23, 23, 23), false));
            liste.Add(new GorselTanimi("ui/cubuk_yuva", "ui", "Dolum çubuğunun yuvası; dokuz dilimli.", 128, 64, HucrePikseli, 0, orta, new Vector4(31, 31, 31, 31), false));
            liste.Add(new GorselTanimi("ui/cubuk_dolgu", "ui", "Dolum çubuğunun dolgusu; dokuz dilimli.", 96, 48, HucrePikseli, 0, orta, new Vector4(23, 23, 23, 23), false));
            liste.Add(new GorselTanimi("ui/simge_para", "ui", "Para simgesi.", 96, 96, HucrePikseli, 4, orta, yok, false));
            liste.Add(new GorselTanimi("ui/logo", "ui", "Oyun logosu (giriş ve ana ekran).", 1024, 512, HucrePikseli, 8, orta, yok, false));
            liste.Add(new GorselTanimi("ui/arkaplan", "ui", "Giriş ve ana ekranın saray arka planı; ekranı kaplar, kenarları kırpılabilir.", 1528, 2720, HucrePikseli, 0, orta, yok, false));
            liste.Add(new GorselTanimi("ui/serit", "ui", "Başlık şeridi (kurdele).", 512, 128, HucrePikseli, 2, orta, yok, false));
            liste.Add(new GorselTanimi("ui/hap", "ui", "Sayaç zemini (can, para, yıldız); yatayda uzar.", 288, 96, HucrePikseli, 0, orta, new Vector4(48, 0, 48, 0), false));
            liste.Add(new GorselTanimi("ui/yuvarlak_dugme", "ui", "Simgeli yuvarlak düğme zemini.", 160, 160, HucrePikseli, 2, orta, yok, false));
            foreach (var simge in new[] { "kalp", "yildiz", "ayar", "geri", "kapat", "muzik", "ses", "titresim" })
            {
                liste.Add(new GorselTanimi("ui/simge_" + simge, "ui", "Arayüz simgesi: " + simge + ".", 96, 96, HucrePikseli, 4, orta, yok, false));
            }

            // Ana ekran (Araclar/SahneUret/simgeler_ana.py). Büyük çizilir; küçülünce mip zinciri kullanılır.
            foreach (var simge in new[]
            {
                "sekme_magaza", "sekme_saray", "sekme_ana", "sekme_oyunlar", "sekme_oduller",
                "ana_gunluk", "ana_sezon", "ana_haftalik", "ana_sandik", "ana_sandik_acik", "ana_cekic", "ana_sonsuz_can",
            })
            {
                liste.Add(new GorselTanimi("ui/" + simge, "ui", "Ana ekran simgesi: " + simge + ".", 128, 128, HucrePikseli, 4, orta, yok, false));
            }

            liste.Add(new GorselTanimi("ui/kart_firlat", "ui", "Fırlat-birleştir mini oyununun kapağı.", 768, 432, HucrePikseli, 0, orta, yok, false));
            foreach (var sahne in new[] { "zindan", "yumak", "darphane", "bal", "pelikan" })
            {
                liste.Add(new GorselTanimi("ui/kapak_" + sahne, "ui", "Kurtarma sahnesinin kapağı (KapakCekici çeker): " + sahne + ".", 768, 432, HucrePikseli, 0, orta, yok, false));
            }

            liste.Add(new GorselTanimi("ui/kart_kurtarma", "ui", "Kurtarma bölümlerinin kapağı.", 768, 432, HucrePikseli, 0, orta, yok, false));

            if (parametreler == null)
            {
                _tanimlar = liste;
            }

            return liste;
        }

        private static int Azami(ParametreTablosu parametreler, string parametre)
        {
            if (parametre == null || parametreler == null || !parametreler.Var(parametre))
            {
                return 1;
            }

            return Mathf.Max(1, parametreler.TamSayi(parametre));
        }

        /// <summary>
        /// Anahtarın şartname bilgisi: kayıtlı anahtarlar kendi bilgisini, ad belirtilen engel/katman anahtarları ve
        /// seviyesi 8'den büyük mini oyun nesneleri şablonunu alır; hiçbiri değilse null.
        /// </summary>
        public static GorselTanimi TanimBul(string anahtar)
        {
            var tanimlar = Tanimlar();
            foreach (var tanim in tanimlar)
            {
                if (tanim.Anahtar == anahtar) return tanim;
            }

            string sablon;
            if (anahtar.StartsWith("engel/", StringComparison.Ordinal)) sablon = "engel/_katmanli_blok/1";
            else if (anahtar.StartsWith("katman/", StringComparison.Ordinal)) sablon = "katman/_kilit/1";
            else if (anahtar.StartsWith("minioyun/nesne_", StringComparison.Ordinal)) sablon = "minioyun/nesne_1";
            else return null;

            foreach (var tanim in tanimlar)
            {
                if (tanim.Anahtar == sablon) return tanim;
            }

            return null;
        }
    }
}
