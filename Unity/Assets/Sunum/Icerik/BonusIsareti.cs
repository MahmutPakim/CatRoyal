using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Yapilandirma;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>
    /// Bonus bölümü işareti (S1-32; GDD 8.7). Bölümün bonus olup olmadığı çekirdekteki bonus takviminden
    /// (<see cref="BonusTakvimi"/>) okunur; sunum kural koymaz. Ekranlar bölüm tanımına bakarak bonus rozetini
    /// göstermek için bunu kullanır. <see cref="BolumTanimi"/>'ne üye eklemek gerekirse bu sınıf onun yerini alır.
    /// </summary>
    public sealed class BonusIsareti
    {
        private readonly BonusTakvimi _takvim;

        public BonusIsareti(ParametreTablosu parametreler)
        {
            _takvim = new BonusTakvimi(parametreler);
        }

        /// <summary>İlerleme bölümü bonus takviminde mi?</summary>
        public bool Mi(int numara) => numara >= 1 && _takvim.BonusMu(numara);

        /// <summary>Bölüm tanımı bonus bölümü mü? Kurtarma bölümü bonus sayılmaz (GDD 10.2.1).</summary>
        public bool Mi(BolumTanimi tanim) =>
            tanim != null && tanim.Kurtarma != KurtarmaBolumuDurumu.KurtarmaBolumu && Mi(tanim.Numara);
    }
}
