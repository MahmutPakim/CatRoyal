using System;
using CatRoyal.Cekirdek.Meta;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>Araç düğmesinin görünüşü.</summary>
    public enum AracGorunumu
    {
        /// <summary>İlerleme kapısı henüz açılmadı (GDD 9.4).</summary>
        Kilitli,

        /// <summary>Elde var ya da sınırsız süresi işliyor; kullanılabilir.</summary>
        Hazir,

        /// <summary>Hücreye uygulanmak üzere seçili (GDD 3.9.4).</summary>
        Secili,

        /// <summary>Eldeki bitti; düğme satın alır (GDD 9.3.5).</summary>
        SatinAl,
    }

    /// <summary>
    /// Bir aracın düğmede gösterilen durumu (S1-19, GDD 3.9.4, 9.3.4, 9.3.5). Yalnız verilen değerlerden hesaplanır;
    /// kural içermez: kapı, adet, fiyat ve seçim meta katmandan ve denetleyiciden gelir. Unity'siz sınanır.
    /// </summary>
    public readonly struct AracDurumu : IEquatable<AracDurumu>
    {
        public AracDurumu(TakviyeTuru tur, AracGorunumu gorunum, int adet, bool sinirsiz, int? fiyat, bool fiyatYetmiyor)
        {
            Tur = tur;
            Gorunum = gorunum;
            Adet = adet;
            Sinirsiz = sinirsiz;
            Fiyat = fiyat;
            FiyatYetmiyor = fiyatYetmiyor;
        }

        public TakviyeTuru Tur { get; }

        public AracGorunumu Gorunum { get; }

        /// <summary>Eldeki adet.</summary>
        public int Adet { get; }

        /// <summary>Sınırsız süresi işliyor: adet yazılmaz, sonsuz işareti gösterilir.</summary>
        public bool Sinirsiz { get; }

        /// <summary>Satın alma fiyatı; satılmıyorsa null.</summary>
        public int? Fiyat { get; }

        /// <summary>Satın alma durumunda bakiye fiyata yetmiyor.</summary>
        public bool FiyatYetmiyor { get; }

        /// <summary>Hücre istemeyen araç (karıştırma): düğmeye basınca hemen kullanılır, seçilmez.</summary>
        public bool HemenKullanilir => Tur == TakviyeTuru.Karistirma;

        /// <summary>
        /// Durumu hesaplar. Sıra: kilit, eldeki (adet ya da sınırsız), satın alma. Satılmayan ve elde olmayan araç
        /// "hazır, adet 0" görünür.
        /// </summary>
        public static AracDurumu Hesapla(TakviyeTuru tur, bool kapiAcik, int adet, bool sinirsiz, int? fiyat, int bakiye, bool secili)
        {
            if (!kapiAcik)
            {
                return new AracDurumu(tur, AracGorunumu.Kilitli, adet, sinirsiz, fiyat, false);
            }

            if (adet > 0 || sinirsiz)
            {
                bool secilebilir = secili && tur != TakviyeTuru.Karistirma;
                return new AracDurumu(tur, secilebilir ? AracGorunumu.Secili : AracGorunumu.Hazir, adet, sinirsiz, fiyat, false);
            }

            if (fiyat.HasValue)
            {
                return new AracDurumu(tur, AracGorunumu.SatinAl, adet, false, fiyat, bakiye < fiyat.Value);
            }

            return new AracDurumu(tur, AracGorunumu.Hazir, adet, false, null, false);
        }

        public bool Equals(AracDurumu baska) =>
            Tur == baska.Tur && Gorunum == baska.Gorunum && Adet == baska.Adet && Sinirsiz == baska.Sinirsiz
            && Fiyat == baska.Fiyat && FiyatYetmiyor == baska.FiyatYetmiyor;

        public override bool Equals(object nesne) => nesne is AracDurumu baska && Equals(baska);

        public override int GetHashCode() => ((int)Tur * 397) ^ ((int)Gorunum * 31) ^ Adet;
    }
}
