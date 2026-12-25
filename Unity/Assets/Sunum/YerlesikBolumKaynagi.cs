using System;
using System.Linq;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.Yapilandirma;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// <see cref="IBolumKaynagi"/>'nın paketsiz uygulaması: bölüm sırası oyuncunun ilerlemesinden
    /// (<see cref="Oyuncu.SiradakiBolum"/>) çıkar. Kurtarma takvimindeki bölümlerde (GDD 10.2.2) uygulamayla gelen
    /// kurtarma bölümü, ötekilerde örnek bölüm dosyaları (<see cref="OyunVerisi.BolumDosyalari"/>) sırayla oynanır;
    /// sonuncu örnekten sonra ilkine dönülür. Paket kurulunca yerini <see cref="Icerik.PaketBolumKaynagi"/> alır.
    /// </summary>
    public sealed class YerlesikBolumKaynagi : IBolumKaynagi
    {
        private readonly OyunVerisi _veri;
        private readonly Func<Oyuncu> _oyuncu;
        private readonly ZorlukEtiketTablosu _etiketler;
        private readonly KurtarmaTakvimi _takvim;
        private int? _secili;

        /// <param name="veri">Bölüm dosyaları.</param>
        /// <param name="oyuncu">Oyuncu; kayıt silinince değişir, her seferinde okunur.</param>
        /// <param name="etiketler">Zorluk etiketi tablosu (GDD 8.8.1a).</param>
        public YerlesikBolumKaynagi(OyunVerisi veri, Func<Oyuncu> oyuncu, ZorlukEtiketTablosu etiketler)
        {
            _veri = veri;
            _oyuncu = oyuncu;
            _etiketler = etiketler;
            _takvim = new KurtarmaTakvimi(veri.Parametreler);
        }

        public event Action Degisti;

        /// <summary>Sıradaki bölümün numarası: oyuncunun ilerlemesi, ya da geliştirici bir bölüm seçtiyse o.</summary>
        public int SiradakiNumara => _secili ?? Math.Max(1, _oyuncu().SiradakiBolum);

        /// <summary>Kurtarma takvimi (ana ekrandaki "kurtarmaya N bölüm" bilgisi için).</summary>
        public KurtarmaTakvimi Takvim => _takvim;

        public BolumTanimi SiradakiBolum() => Tanimla(SiradakiNumara);

        /// <summary>Verilen ilerleme bölümünün tanımı.</summary>
        public BolumTanimi Tanimla(int numara)
        {
            var esleme = Kurtarma(numara);
            return new BolumTanimi(
                numara,
                BolumErisimi.Hazir,
                esleme != null ? KurtarmaBolumuDurumu.KurtarmaBolumu : KurtarmaBolumuDurumu.NormalAkis,
                esleme != null ? _veri.KurtarmaOku(esleme.Tema) : OlaganBolum(numara),
                _etiketler.Etiket(numara));
        }

        /// <summary>İlerleme bölümünün oynanan verisi (engel tanıtımları önceki bölümlerin türlerine bakar).</summary>
        public BolumVerisi Bolum(int numara) => Tanimla(numara).Veri;

        /// <summary>İlerleme kazanınca çekirdekte artar; geliştirici bir bölüm seçtiyse seçim bir ilerler.</summary>
        public void Ilerle() => GelistiriciSec(_secili.HasValue ? _secili + 1 : null);

        public void GelistiriciAtla(int fark) => GelistiriciSec(SiradakiNumara + fark);

        /// <summary>
        /// Geliştirici kısayolu: oyuncunun ilerlemesine dokunmadan oynanacak bölümü seçer; null ya da ilerlemeye eşit
        /// numara seçimi bırakır.
        /// </summary>
        public void GelistiriciSec(int? numara)
        {
            _secili = numara.HasValue ? Math.Max(1, numara.Value) : (int?)null;
            if (_secili == _oyuncu().SiradakiBolum)
            {
                _secili = null;
            }

            Degisti?.Invoke();
        }

        /// <summary>Kurtarma bölümünün ödül, can ve tehlike kurallarını açar (GDD 10.2.4, 10.2.8, 10.2.14).</summary>
        public void AkisiHazirla(BolumAkisi akis)
        {
            var esleme = Kurtarma(akis.Bolum);
            akis.Kurtarma = esleme != null;
            akis.KurtarmaTekrari = esleme?.Tekrar ?? 0;
        }

        /// <summary>Bölüme bağlı ve dosyası uygulamayla gelen kurtarma bölümü; yoksa null (olağan bölüm oynanır).</summary>
        private KurtarmaEslemesi Kurtarma(int numara)
        {
            var esleme = _takvim.Bagli(numara);
            return esleme != null && esleme.Tema < _veri.KurtarmaDosyalari.Count ? esleme : null;
        }

        /// <summary>Örnek dosyalar kurtarma bölümlerini atlayarak sayılır: hiçbir örnek kurtarma bölümünün altında kalmaz.</summary>
        private BolumVerisi OlaganBolum(int numara)
        {
            int kurtarmalar = _takvim.Eslemeler(numara).Count(e => e.Tema < _veri.KurtarmaDosyalari.Count);
            return _veri.BolumOku((numara - 1 - kurtarmalar) % _veri.BolumDosyalari.Count);
        }
    }
}
