using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Oyuncunun oynayacağı sıradaki bölümün nereden geldiğini saklar (S1-12). <see cref="BolumDenetleyici"/> ve
    /// ekranlar bölümü yalnız bu arayüzden öğrenir; bölüm dosyalarını, paketleri ya da kurtarma takvimini bilmezler.
    ///
    /// Uygulamaları: bölüm paketleriyle <see cref="Icerik.PaketBolumKaynagi"/>, paket yokken yerleşik dosyalarla
    /// <see cref="YerlesikBolumKaynagi"/>. Kök <see cref="OyunKoku.BolumKaynagi"/> olarak bağlar.
    /// </summary>
    public interface IBolumKaynagi
    {
        /// <summary>
        /// Sıradaki bölümün tanımı. Her çağrıda yeniden kurulur (bölüm verisi yeniden okunur); okunamazsa hata
        /// fırlatır. Ekranlar çoğu zaman bunu çağırmaz, denetleyicinin tuttuğu <see cref="BolumDenetleyici.Tanim"/>
        /// değerini okur.
        /// </summary>
        BolumTanimi SiradakiBolum();

        /// <summary>Verilen ilerleme bölümünün tanımı (kazanılan bölümü yeniden oynamak için).</summary>
        BolumTanimi Tanimla(int numara);

        /// <summary>
        /// Kazanılan bölümden sonra "sonraki bölüm" istendi. Sıra oyuncunun ilerlemesinden çıkar ve kazanınca zaten
        /// artmıştır; yalnız geliştirici seçimi bir ilerler.
        /// </summary>
        void Ilerle();

        /// <summary>Geliştirici kısayolu: sırayı <paramref name="fark"/> kadar kaydırır (önceki −1, sonraki +1).</summary>
        void GelistiriciAtla(int fark);

        /// <summary>
        /// Bölüm başlamadan hemen önce akışı sıradaki bölümün türüne göre ayarlar (kurtarma bölümünde özel ödül ve
        /// can kuralı, bonus işareti vb.). Kural çekirdektedir; burada yalnız çekirdekteki işaretler konur.
        /// </summary>
        void AkisiHazirla(BolumAkisi akis);

        /// <summary>
        /// Sıradaki bölüm değişti: <see cref="Ilerle"/> ya da <see cref="GelistiriciAtla"/> çağrıldı, ya da kaynak
        /// kendiliğinden değişti (ör. beklenen paket indi). Denetleyici bu olayı dinlemez; kendiliğinden değişimde
        /// dinleyen, <see cref="BolumDenetleyici.BolumuYenile"/> ile bölüm öncesini tazeler.
        /// </summary>
        event Action Degisti;
    }

    /// <summary>Sıradaki bölümün ekranların ve denetleyicinin okuduğu tanımı. Değişmez.</summary>
    public sealed class BolumTanimi
    {
        public BolumTanimi(
            int numara,
            BolumErisimi erisim,
            KurtarmaBolumuDurumu kurtarma,
            BolumVerisi veri,
            ZorlukEtiketi etiket,
            FirlatBirlestirVerisi miniOyun = null)
        {
            Numara = numara;
            Erisim = erisim;
            Kurtarma = kurtarma;
            Veri = veri;
            Etiket = etiket;
            MiniOyun = miniOyun;
        }

        /// <summary>Oyuncuya gösterilen ve meta katmana işlenen bölüm numarası (ilerleme bölümü).</summary>
        public int Numara { get; }

        /// <summary>Erişim (GDD 8.11): hazır, paketi bekleniyor ya da henüz yayımlanmadı (içeriğin sonu).</summary>
        public BolumErisimi Erisim { get; }

        /// <summary>Kurtarma durumu (GDD 10.2): normal akış, kurtarma bölümü, paket bekleniyor ya da yedek bölüm.</summary>
        public KurtarmaBolumuDurumu Kurtarma { get; }

        /// <summary>Oynanacak bölümün verisi; bölüm oynanamıyorsa (erişim hazır değilse) null.</summary>
        public BolumVerisi Veri { get; }

        /// <summary>Zorluk etiketi (GDD 8.8).</summary>
        public ZorlukEtiketi Etiket { get; }

        /// <summary>
        /// Bölüm eşleştirme tahtası yerine fırlat-birleştir mini oyunuyla oynanacaksa (GDD 10.2.7) masanın verisi;
        /// değilse null.
        /// </summary>
        public FirlatBirlestirVerisi MiniOyun { get; }

        /// <summary>Bölüm eşleştirme tahtasıyla başlatılabilir mi?</summary>
        public bool Oynanabilir => Erisim == BolumErisimi.Hazir && Veri != null;
    }
}
