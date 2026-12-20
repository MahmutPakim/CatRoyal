using System.Collections.Generic;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>
    /// Türkçe arayüz metinleri (S1-15): <see cref="Metinler"/> tablosunun tek dolu dili. Yeni metin buraya anahtarıyla
    /// eklenir; anahtar şeması <see cref="Metinler"/>'in açıklamasındadır. Biçimli metinlerde {0}, {1} yerleri
    /// çağıranın verdiği değerlerle dolar. Başka dil eklemek: aynı anahtarlarla bir tablo yazıp
    /// <see cref="Metinler.DilKaydet"/> ile kaydetmek.
    /// </summary>
    public static class TurkceMetinler
    {
        /// <summary>Anahtar → Türkçe metin.</summary>
        public static readonly IReadOnlyDictionary<string, string> Tablo = new Dictionary<string, string>
        {
            // ---- Genel ve hatalar
            ["hata.onek"] = "Hata: {0}",
            ["hata.bolum_yok"] = "StreamingAssets/CatRoyal/veri/bolumler altında bölüm dosyası yok.",

            // ---- Para, can, yıldız satırı
            ["ust.para_can"] = "Para: {0}    Can: {1}    Yıldız: {2}",
            ["can.sinirsiz"] = "sınırsız",
            ["can.oran"] = "{0}/{1}",
            ["can.sonraki"] = " (+1: {0}:{1:00})",
            ["can.sayac_sure"] = "{0} <size=70%>{1}:{2:00}</size>",

            // ---- Giriş ve ana ekran, ayarlar
            ["giris.dokun"] = "Başlamak için dokun",
            ["ana.bolum"] = "Bölüm {0}",
            ["ana.oyna"] = "Oyna",
            ["ana.ekran"] = "Ana ekran",
            ["ayar.baslik"] = "Ayarlar",
            ["ayar.muzik"] = "Müzik",
            ["ayar.ses"] = "Ses efektleri",
            ["ayar.titresim"] = "Titreşim",
            ["ayar.acik"] = "Açık",
            ["ayar.kapali"] = "Kapalı",

            // ---- Bölüm öncesi
            ["bolum.baslik"] = "Bölüm {0}",
            ["bolum.hamle_hedef"] = "Hamle: {0}    Hedef: {1}",
            ["bolum.takviyeler"] = "Başlangıç takviyeleri",
            ["bolum.cift_renk_hazir"] = "Çift renk takviyesi hazır: bölüm çift renk modunda başlar.",
            ["bolum.seri_takviyesi"] = "Seri takviyesi: {0}. kademe",
            ["bolum.oyna"] = "Oyna",
            ["bolum.hedefler"] = "Hedefler",
            ["bolum.hamle"] = "{0} hamle",
            ["bolum.can_yok"] = "Can yok",
            ["bolum.canlari_doldur"] = "Canları doldur ({0} para)",

            // ---- Sezon ve haftalık hat (bölüm öncesi)
            ["hat.sezon"] = "Sezon hattı: basamak {0}/{1} ({2}/{3})",
            ["hat.haftalik"] = "Haftalık hat: basamak {0}/{1} ({2}/{3})",
            ["hat.hazne"] = "hazne",

            // ---- Geliştirici kısayolları
            ["gelistirici.baslik"] = "Geliştirici",
            ["gelistirici.en_yuksek_bolum"] = "Geliştirici — ulaşılan en yüksek bölüm: {0}",
            ["gelistirici.mini_oyun"] = "Mini oyunu dene",
            ["gelistirici.onceki_bolum"] = "Önceki bölüm",
            ["gelistirici.sonraki_bolum"] = "Sonraki bölüm",
            ["gelistirici.kapilari_ac"] = "Kapıları aç",
            ["gelistirici.kaydi_sil"] = "Kaydı sil",

            // ---- Başlangıç takviyesi satırları
            ["takviye.kilitli"] = "Kilitli",
            ["takviye.adetli"] = "x{1}",
            ["takviye.adetli_secili"] = "Seçili x{1}",
            ["takviye.sinirsiz"] = "sınırsız",
            ["takviye.odul_yok"] = "Ödülle gelir",
            ["takviye.satin_al"] = "   {1}",

            // ---- Takviye ve araç adları
            ["takviye.ad.cizgi"] = "Çizgi taşı",
            ["takviye.ad.bomba"] = "Bomba taşı",
            ["takviye.ad.renk_kuresi"] = "Renk küresi",
            ["takviye.ad.gudumlu"] = "Güdümlü taş",
            ["takviye.ad.tek_hucre"] = "Tek hücre",
            ["takviye.ad.satir"] = "Satır",
            ["takviye.ad.sutun"] = "Sütun",
            ["takviye.ad.karistir"] = "Karıştır",

            // ---- Oyun göstergesi
            ["oyun.kalan_hamle"] = "Kalan hamle: {0}",
            ["oyun.hedef"] = "Hedef — {0}",
            ["oyun.hedef_ogesi"] = "{0}: {1}",
            ["oyun.ekran"] = "Ekran {0}/{1}   ",
            ["oyun.cik"] = "Çık",
            ["oyun.dolum"] = "Dolum göstergesi: {0:0}/{1:0}",

            // ---- Araç çubuğu
            ["arac.kilitli"] = "Kilitli",
            ["arac.satin_al"] = "   {1}",
            ["arac.adetli"] = "x{1}",
            ["arac.sinirsiz"] = "∞",
            ["arac.hucreye_dokun"] = "Aracı uygulamak için bir hücreye dokun.",

            // ---- Pencereler: çıkış onayı
            ["pencere.cikis.baslik"] = "Bölümden çık?",
            ["pencere.cikis.metin"] = "Çıkarsan bölüm kaybedilmiş sayılır ve bir can gider.",
            ["pencere.cikis.devam"] = "Devam et",
            ["pencere.cikis.cik"] = "Çık",

            // ---- Pencereler: ikinci uyarı
            ["pencere.emin.baslik"] = "Emin misin?",
            ["pencere.emin.metin"] = "Vazgeçersen bölüm kaybedilir ve bir can gider.",
            ["pencere.emin.geri"] = "Geri dön",
            ["pencere.emin.vazgec"] = "Vazgeç",

            // ---- Pencereler: ek hamle teklifi
            ["pencere.ek_hamle.baslik"] = "Hamlen bitti",
            ["pencere.ek_hamle.metin"] = "{0} ek hamle: {1} para.\nParan: {2}",
            ["pencere.ek_hamle.metin_tasli"] = "{0} ek hamle ve {1} özel taş: {2} para.\nParan: {3}",
            ["pencere.ek_hamle.satin_al"] = "Satın al ({0})",
            ["pencere.ek_hamle.vazgec"] = "Vazgeç",

            // ---- Kombo yazıları (art arda patlayan seri)
            ["kombo.2"] = "Güzel!",
            ["kombo.3"] = "Harika!",
            ["kombo.4"] = "Süper!",
            ["kombo.5"] = "Muhteşem!",
            ["kombo.6"] = "İnanılmaz!",

            // ---- Sonuç ekranı
            ["sonuc.kazanildi"] = "Bölüm tamamlandı!",
            ["sonuc.hamle_yok"] = "Olası hamle kalmadı",
            ["sonuc.kaybedildi"] = "Bölüm kaybedildi",
            ["sonuc.kalan_hamle"] = "Kalan hamle: {0}",
            ["sonuc.para"] = "+{0}",
            ["sonuc.yildiz"] = "+{0}",
            ["sonuc.sezon_puani"] = "Sezon hattı: +{0} puan",
            ["sonuc.haftalik_puani"] = "Haftalık hat: +{0} puan",
            ["sonuc.seri"] = "Kazanma serisi: {0}",
            ["sonuc.bastan_aciklama"] = "Bölüm, can düşürülmeden baştan başlatılır.",
            ["sonuc.can_gitti"] = "Bir can gitti.",
            ["sonuc.can_gitmedi"] = "Can düşmedi.",
            ["sonuc.sonraki"] = "Sonraki bölüm",
            ["sonuc.yeniden_oyna"] = "Yeniden oyna",
            ["sonuc.bastan_baslat"] = "Baştan başlat",
            ["sonuc.yeniden_dene"] = "Yeniden dene",

            // ---- Hedef adları ("renk:N" için hedef.renk.N)
            ["hedef.adetli"] = "{0} {1}",
            ["hedef.butun"] = "bütün {0}",
            ["hedef.renk.0"] = "kırmızı",
            ["hedef.renk.1"] = "mavi",
            ["hedef.renk.2"] = "yeşil",
            ["hedef.renk.3"] = "sarı",
            ["hedef.renk.4"] = "mor",
            ["hedef.renk.5"] = "turuncu",
            ["hedef.katmanli_blok"] = "blok",
            ["hedef.zemin"] = "zemin",
            ["hedef.para_tasi"] = "para taşı",
            ["hedef.toplanabilir"] = "toplanabilir",

            // ---- Zorluk etiketleri
            ["zorluk.normal"] = "Normal",
            ["zorluk.zor"] = "Zor",
            ["zorluk.cok_zor"] = "Çok zor",
            ["zorluk.asiri_zor"] = "Aşırı zor",

            // ---- Bildirimler
            ["bildirim.yetersiz_para"] = "Yetersiz para.",
            ["bildirim.can_yok"] = "Canın yok. Dolmasını bekle ya da can doldur.",
            ["bildirim.mini_oyun_denemesi"] = "Mini oyun denemesi: {0}.",
            ["bildirim.mini_oyun.kazanildi"] = "kazanıldı",
            ["bildirim.mini_oyun.kaybedildi"] = "kaybedildi",
            ["bildirim.mini_oyun.cikildi"] = "çıkıldı",

            // ---- Prefab iskeletlerindeki yer tutucular (S1-16)
            ["yertutucu.baslik"] = "Başlık",
            ["yertutucu.metin"] = "Metin",
            ["yertutucu.dugme"] = "Düğme",

            // --- F-Akis ---
            ["bolum.oynanamaz"] = "Bölüm henüz hazır değil",
            ["bolum.carpan_baslik"] = "Çarpan düzeyi: x{0}",
            ["bolum.carpan_yok"] = "Etkin çarpan yok.",
            ["bolum.carpan_duzey"] = "x{0}",
            ["sonuc.dokun_atla"] = "Atlamak için dokun",
            ["gelistirici.kapat"] = "Kapat",

            // --- H-Icerik ---
            ["icerik.paket_kurulamadi"] = "Bölüm paketi kurulamadı: {0}",
            ["icerik.yeni_bolumler_yakinda"] = "Yeni bölümler yakında!",
            ["icerik.paket_iniyor"] = "Bölümler indiriliyor…",
            ["icerik.kurtarma_bolumu"] = "Kurtarma bölümü",
            ["icerik.kurtarma_mini_oyun"] = "Kurtarma bölümü: mini oyun",
            ["icerik.bonus_bolumu"] = "Bonus bölümü",
            ["icerik.deneme_kuruldu"] = "Deneme paketi kuruldu. Tanıtım: {0}. bölüm, kurtarma: {1}., bonus: {2}.",
            ["icerik.tanitim_baslik_engel"] = "Yeni engel!",
            ["icerik.tanitim_baslik_ozellik"] = "Yeni özellik!",
            ["icerik.tanitim_govde_engel"] = "Bu bölümde yeni bir engelle tanışıyorsun: {0}.",
            ["icerik.tanitim_govde_ozellik"] = "Yeni bir özellik açıldı: {0}.",
            ["icerik.tanitim_tamam"] = "Anladım",
            ["icerik.tanitim_devam"] = "Devam",
            ["icerik.tanitim_atla"] = "Atla",
            ["icerik.engel_ad.KatmanliBlok"] = "Katmanlı blok",
            ["icerik.engel_ad.SertBlok"] = "Sert blok",
            ["icerik.engel_ad.DusenKirilabilir"] = "Düşen kırılabilir blok",
            ["icerik.engel_ad.AsagiInenToplanabilir"] = "Aşağı inen toplanabilir",
            ["icerik.engel_ad.CokluVurusBlogu"] = "Çoklu vuruş bloğu",
            ["icerik.engel_ad.KaydirilamayanDusenBlok"] = "Kaydırılamayan düşen blok",
            ["icerik.engel_ad.ParaTasi"] = "Para taşı",
            ["icerik.engel_ad.Uretici"] = "Üretici",
            ["icerik.engel_ad.YayilanTehlike"] = "Yayılan tehlike",
            ["icerik.engel_ad.HamleSonuHareketli"] = "Hamle sonunda hareket eden engel",
            ["icerik.engel_ad.Zemin"] = "Zemin",
            ["icerik.engel_ad.YayilanZemin"] = "Yayılan zemin",
            ["icerik.engel_ad.YapiskanKaplama"] = "Yapışkan kaplama",
            ["icerik.engel_ad.Kilit"] = "Kilit",
            ["icerik.engel_ad.Ortu"] = "Örtü",
            ["icerik.engel_ad.SertKaplama"] = "Sert kaplama",

            // --- E-Oyun ---
            ["oyun.hamle_etiketi"] = "Hamle",
            ["oyun.ekran_sayaci"] = "Ekran {0}/{1}",
            ["oyun.para"] = "{0}",
            ["oyun.can"] = "{0}",

            // --- Orkestrator (Dalga 2 birlestirmesi) ---
            ["gelistirici.deneme_paketi"] = "Deneme paketi kur",
            ["gelistirici.durak_tanitim"] = "Tanıtım",
            ["gelistirici.durak_kurtarma"] = "Kurtarma",
            ["gelistirici.durak_bonus"] = "Bonus",
            ["gelistirici.durak_yakinda"] = "Yakında",

            // --- I-MiniOyun (S1-25) ---
            ["minioyun.siparis"] = "Siparişler",
            ["minioyun.siparis_ogesi"] = "S{0}: {1}/{2}",
            ["minioyun.siparis_tamam"] = "S{0}: tamam",
            ["minioyun.gizli"] = "Gizli: {0}",
            ["minioyun.atis_satiri"] = "Atış: {0}    Sıradaki: S{1}    Sonraki: S{2}",
            ["minioyun.otomatik"] = "Otomatik atış: {0} sn",
            ["minioyun.cik"] = "Çık",
            ["minioyun.kazanildi"] = "Siparişler tamamlandı!",
            ["minioyun.kaybedildi"] = "Masa taştı",
            ["minioyun.atis_sayisi"] = "Atış sayısı: {0}",
            ["minioyun.devam"] = "Devam",
        };
    }
}
