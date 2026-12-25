using System;

namespace CatRoyal.Cekirdek.Bolum
{
    /// <summary>
    /// Kurtarma bölümünün tehlikesi (GDD 10.2.9): bölüm dosyasındaki <c>tehlike</c> nesnesi. Süreler oyuncunun
    /// oynayabildiği saniyelerdir; animasyon, pencere ve arka plan zamanı sayılmaz.
    /// </summary>
    public sealed class TehlikeTanimi
    {
        /// <param name="sahne">Sahnenin adı; sunum sahneyi bu adla kurar.</param>
        /// <param name="sure">Hiç eşleşme yapılmazsa tehlikenin krala ulaşma süresi, saniye.</param>
        /// <param name="geriEslesme">Patlayan her eşleşme grubunun geri aldığı yol payı: 0,18 = o ana kadar gelinen yolun %18'i.</param>
        /// <param name="geriOzel">Etkinleşen her özel taşın geri aldığı yol payı (kombinasyon iki özel taş sayılır).</param>
        public TehlikeTanimi(string sahne, double sure, double geriEslesme, double geriOzel)
        {
            if (string.IsNullOrEmpty(sahne))
            {
                throw new ArgumentException("Tehlikenin sahnesi yazılmalı.", nameof(sahne));
            }

            if (!(sure > 0) || double.IsInfinity(sure) || !(geriEslesme >= 0 && geriEslesme < 1) || !(geriOzel >= 0 && geriOzel < 1))
            {
                throw new ArgumentOutOfRangeException(nameof(sure), "Tehlikenin süresi pozitif, geri itme payları 0 ile 1 arasında olmalı.");
            }

            Sahne = sahne;
            Sure = sure;
            GeriEslesme = geriEslesme;
            GeriOzel = geriOzel;
        }

        public string Sahne { get; }
        public double Sure { get; }
        public double GeriEslesme { get; }
        public double GeriOzel { get; }
    }

    /// <summary>
    /// Oynanan kurtarma bölümünde tehlikenin durumu (GDD 10.2.9–10.2.12). Değer 0 (uzakta) ile 1 (krala ulaştı)
    /// arasındadır. Zamanı yalnız <see cref="BolumOturumu.ZamanGecir"/> ilerletir; eşleşmeler geri iter.
    /// </summary>
    public sealed class Tehlike
    {
        private double _bekleme;

        /// <param name="tanim">Bölüm dosyasındaki tanım.</param>
        /// <param name="baslamaPayi">Oyuncu hiç hamle yapmazsa tehlikenin kıpırdamadan bekleyeceği süre, saniye.</param>
        public Tehlike(TehlikeTanimi tanim, double baslamaPayi)
        {
            Tanim = tanim ?? throw new ArgumentNullException(nameof(tanim));
            _bekleme = Math.Max(0, baslamaPayi);
        }

        public TehlikeTanimi Tanim { get; }

        /// <summary>0: uzakta; 1: krala ulaştı.</summary>
        public double Deger { get; private set; }

        /// <summary>
        /// Hız çarpanı: kaybedilen denemelerden sonra 1'in altına iner (yardım), içerik tekrar dönünce 1'in üstüne
        /// çıkar. Bölüm başlarken meta katman koyar.
        /// </summary>
        public double Hiz { get; private set; } = 1;

        /// <summary>Tehlike harekete geçti mi? İlk hamleyle ya da başlama payı dolunca başlar.</summary>
        public bool Basladi => _bekleme <= 0;

        public bool Ulasti => Deger >= 1;

        /// <summary>Hiç hamle yapılmazsa krala ulaşmasına kalan süre, saniye.</summary>
        public double KalanSaniye => _bekleme + ((1 - Deger) * Tanim.Sure / Hiz);

        public void HizAyarla(double hiz)
        {
            if (!(hiz > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(hiz), "Tehlikenin hızı pozitif olmalı.");
            }

            Hiz = hiz;
        }

        /// <summary>İlk hamle yapıldı: başlama payı biter.</summary>
        internal void Baslat() => _bekleme = 0;

        /// <summary>Oynanabilir zaman geçti. Başlama payından artan süre tehlikeye işler.</summary>
        /// <returns>Tehlike bu çağrıda krala ulaştıysa true.</returns>
        internal bool Ilerlet(double saniye)
        {
            if (_bekleme > 0)
            {
                double pay = Math.Min(_bekleme, saniye);
                _bekleme -= pay;
                saniye -= pay;
            }

            if (saniye <= 0 || Ulasti)
            {
                return false;
            }

            Deger = Math.Min(1, Deger + (saniye * Hiz / Tanim.Sure));
            return Ulasti;
        }

        /// <summary>
        /// Tehlikeyi geldiği yolun payı kadar geri iter (GDD 10.2.11). Pay sabit saniye değildir: tehlike krala ne kadar
        /// yakınsa eşleşme o kadar çok geri iter; yavaş oyuncu geri dönebilir, hızlı oyuncu da tehlikeyi görür.
        /// </summary>
        /// <returns>Değerin azaldığı miktar.</returns>
        internal double GeriIt(double pay)
        {
            double once = Deger;
            Deger = Math.Max(0, Deger * (1 - pay));
            return once - Deger;
        }
    }
}
