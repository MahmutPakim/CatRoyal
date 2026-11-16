using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Tasarim;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// <see cref="IBolumKaynagi"/>'nın ilk uygulaması: bölüm dosyalarını (<see cref="OyunVerisi.BolumDosyalari"/>)
    /// ada göre sırayla verir; sonuncudan sonra ilkine döner. Oyuncunun ilerlemesine bakmaz, paket ve kurtarma
    /// bölümü bilmez: her bölüm hazırdır ve normal akıştadır.
    /// </summary>
    public sealed class DosyaSirasiBolumKaynagi : IBolumKaynagi
    {
        private readonly OyunVerisi _veri;
        private readonly ZorlukEtiketTablosu _etiketler;
        private int _sira;

        public DosyaSirasiBolumKaynagi(OyunVerisi veri, ZorlukEtiketTablosu etiketler)
        {
            _veri = veri;
            _etiketler = etiketler;
        }

        public event Action Degisti;

        /// <summary>Sıradaki bölüm dosyasının 0 tabanlı sırası.</summary>
        public int Sira => _sira;

        public BolumTanimi SiradakiBolum()
        {
            var bolum = _veri.BolumOku(_sira);
            return new BolumTanimi(
                bolum.Kimlik,
                BolumErisimi.Hazir,
                KurtarmaBolumuDurumu.NormalAkis,
                bolum,
                _etiketler.Etiket(bolum.Kimlik));
        }

        public void Ilerle() => Git(_sira + 1);

        public void GelistiriciAtla(int fark) => Git(_sira + fark);

        /// <summary>Dosya sırasında özel bölüm türü yoktur; akış olduğu gibi kalır.</summary>
        public void AkisiHazirla(BolumAkisi akis)
        {
        }

        private void Git(int sira)
        {
            int sayi = _veri.BolumDosyalari.Count;
            _sira = (sira + sayi) % sayi;
            Degisti?.Invoke();
        }
    }
}
