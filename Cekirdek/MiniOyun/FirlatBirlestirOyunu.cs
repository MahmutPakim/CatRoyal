using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Rastgelelik;
using CatRoyal.Cekirdek.Yapilandirma;

namespace CatRoyal.Cekirdek.MiniOyun
{
    public enum MiniOyunDurumu
    {
        Oynaniyor,
        Kazanildi,
        Kaybedildi,
    }

    /// <summary>Masadaki bir nesne. Yeri fizik motorundadır; çekirdek yalnızca kimliğini, seviyesini ve gizliliğini bilir.</summary>
    public sealed class MasaNesnesi
    {
        internal MasaNesnesi(int kimlik, int seviye, bool gizli, double x, double? y)
        {
            Kimlik = kimlik;
            Seviye = seviye;
            Gizli = gizli;
            X = x;
            Y = y;
        }

        public int Kimlik { get; }
        public int Seviye { get; }

        /// <summary>Gizli nesne ortaya çıkarılana kadar birleşmez (GDD 10.8.3).</summary>
        public bool Gizli { get; internal set; }

        /// <summary>Nesnenin masaya girdiği yatay konum: başlangıç nesnesinde verideki yer, atılan nesnede nişan.</summary>
        public double X { get; }

        /// <summary>Başlangıç nesnesinin verideki yüksekliği; atılan ve birleşmeyle doğan nesnede null (yeri sunum belirler).</summary>
        public double? Y { get; }
    }

    /// <summary>Sipariş listesinin bir satırının ilerlemesi (GDD 10.8.3).</summary>
    public sealed class SiparisDurumu
    {
        internal SiparisDurumu(int seviye, int istenen)
        {
            Seviye = seviye;
            Istenen = istenen;
        }

        public int Seviye { get; }
        public int Istenen { get; }
        public int Uretilen { get; internal set; }
        public bool Tamam => Uretilen >= Istenen;
    }

    /// <summary>Bir birleşmenin sonucu.</summary>
    public sealed class BirlesmeSonucu
    {
        internal BirlesmeSonucu(MasaNesnesi yeni, IReadOnlyList<int> ortayaCikanlar)
        {
            Yeni = yeni;
            OrtayaCikanlar = ortayaCikanlar;
        }

        /// <summary>Birleşen iki nesnenin yerine gelen bir üst seviyedeki nesne.</summary>
        public MasaNesnesi Yeni { get; }

        /// <summary>Bu birleşmeyle ortaya çıkan gizli nesnelerin kimlikleri.</summary>
        public IReadOnlyList<int> OrtayaCikanlar { get; }
    }

    /// <summary>
    /// Fırlat-birleştir mini oyununun kuralları (GDD 10.8). Fizik sunum katmanındadır: sunum nesneleri düşürür,
    /// çarpışmaları ve kaybetme bölgesine giriş çıkışı bildirir, zamanı <see cref="Ilerle"/> ile akıtır. Hangi
    /// temasın birleşme olduğu, siparişler, gizli nesneler, atış sırası, otomatik atış ve oyunun bitişi buradadır.
    ///
    /// GDD'nin açık bıraktığı ve burada karara bağlanan noktalar:
    /// - "Üretmek" birleştirmekle olur: sipariş, o seviyede bir nesne birleşmeyle doğunca ilerler; atılan ya da
    ///   masada hazır duran nesne sayılmaz. Üretilen nesne sonradan birleşip kaybolsa da sipariş geri gitmez.
    /// - Gizli nesne birleşmez. Kendisine değen iki nesne birleşince ortaya çıkar.
    /// - Kazanmak için bütün siparişler tamamlanmış ve bütün gizli nesneler ortaya çıkarılmış olmalıdır.
    /// - En yüksek seviyedeki iki nesne birleşmez.
    /// - "Takılı kalmak": bir nesne kaybetme bölgesinde kesintisiz parametre: mini_oyun_kaybetme_bekleme_sn kadar
    ///   kalırsa oyun biter. Böylece yukarıdan düşerken bölgeden geçen nesne oyunu bitirmez.
    /// - Bekleme süresi atışla sıfırlanır; nişanı oynatmak sıfırlamaz. Otomatik atış son nişan alınan yere yapılır.
    /// </summary>
    public sealed class FirlatBirlestirOyunu
    {
        private readonly FirlatBirlestirVerisi _veri;
        private readonly IRastgele _rastgele;
        private readonly Dictionary<int, MasaNesnesi> _nesneler = new Dictionary<int, MasaNesnesi>();
        private readonly Dictionary<int, double> _bolgedeSure = new Dictionary<int, double>();
        private readonly List<SiparisDurumu> _siparisler;
        private readonly List<int> _atisSeviyeleri;
        private readonly double _otomatikAtis;
        private readonly double _ipucu;
        private readonly double _kaybetmeBekleme;
        private readonly double _atisAraligi;
        private int _sonKimlik;
        private double _sonAtistanBeri;

        public FirlatBirlestirOyunu(FirlatBirlestirVerisi veri, ParametreTablosu p, ulong tohum)
        {
            if (FirlatBirlestirDogrulayici.Dogrula(veri).Any(s => s.Duzey == Tasarim.SorunDuzeyi.Hata))
            {
                throw new ArgumentException("Mini oyun verisi geçersiz; önce FirlatBirlestirDogrulayici ile denetlenmeli.", nameof(veri));
            }

            _veri = veri;
            _rastgele = new TohumluRastgele(tohum);
            _otomatikAtis = p.Sayi(MiniOyunParametreAdlari.OtomatikAtisSn);
            _ipucu = p.Sayi(MiniOyunParametreAdlari.NisanIpucuSn);
            _kaybetmeBekleme = p.Sayi(MiniOyunParametreAdlari.KaybetmeBeklemeSn);
            _atisAraligi = p.Sayi(MiniOyunParametreAdlari.AtisAraligiSn);
            _sonAtistanBeri = _atisAraligi;

            _siparisler = veri.Siparisler.OrderBy(s => s.Seviye).Select(s => new SiparisDurumu(s.Seviye, s.Adet)).ToList();
            _atisSeviyeleri = Enumerable.Range(1, veri.AtisAgirliklari.Count).Where(s => veri.AtisAgirliklari[s - 1] > 0).ToList();
            foreach (var n in veri.Nesneler)
            {
                Ekle(n.Seviye, n.Gizli, n.X, n.Y);
            }

            Nisan = veri.MasaGenisligi / 2;
            SiradakiSeviye = SeviyeCek();
            SonrakiSeviye = SeviyeCek();
        }

        public FirlatBirlestirVerisi Veri => _veri;
        public MiniOyunDurumu Durum { get; private set; } = MiniOyunDurumu.Oynaniyor;

        /// <summary>Yapılan atış sayısı; otomatik atışlar dahil (GDD 10.8.4).</summary>
        public int AtisSayisi { get; private set; }

        /// <summary>Şimdi atılacak nesnenin seviyesi.</summary>
        public int SiradakiSeviye { get; private set; }

        /// <summary>Ondan sonra atılacak nesnenin seviyesi; önceden gösterilir (GDD 10.8.1).</summary>
        public int SonrakiSeviye { get; private set; }

        /// <summary>Nişanın yatay konumu; sıradaki nesne masaya sığacak biçimde sınırlanır.</summary>
        public double Nisan { get; private set; }

        /// <summary>Son atıştan (ya da oyunun başından) beri atış yapılmadan geçen süre.</summary>
        public double BeklemeSuresi { get; private set; }

        /// <summary>Otomatik atışa kalan süre (GDD 10.8.4).</summary>
        public double OtomatikAtisaKalan => Math.Max(0, _otomatikAtis - BeklemeSuresi);

        /// <summary>Oyuncu bir süredir atmadıysa nişan ipucu gösterilir (GDD 10.8.4; parametre: mini_oyun_nisan_ipucu_sn).</summary>
        public bool IpucuGosterilir => Durum == MiniOyunDurumu.Oynaniyor && BeklemeSuresi >= _ipucu && IpucuNesnesi != null;

        /// <summary>
        /// Nişan ipucunun gösterdiği nesne: sıradaki nesneyle birleşebilecek, masadaki en eski nesne. Yoksa null.
        /// Yeri fizik motorunda olduğu için ipucunu oraya sunum çizer.
        /// </summary>
        public MasaNesnesi? IpucuNesnesi =>
            SiradakiSeviye >= _veri.AzamiSeviye
                ? null
                : _nesneler.Values.Where(n => !n.Gizli && n.Seviye == SiradakiSeviye).OrderBy(n => n.Kimlik).FirstOrDefault();

        /// <summary>Atış yapılabilir mi? İki atış arasında parametre: mini_oyun_atis_araligi_sn kadar beklenir.</summary>
        public bool AtisHazir => Durum == MiniOyunDurumu.Oynaniyor && _sonAtistanBeri >= _atisAraligi;

        public IReadOnlyCollection<MasaNesnesi> Nesneler => _nesneler.Values;
        public IReadOnlyList<SiparisDurumu> Siparisler => _siparisler;

        /// <summary>Henüz ortaya çıkarılmamış gizli nesne sayısı (GDD 10.8.3).</summary>
        public int KalanGizli => _nesneler.Values.Count(n => n.Gizli);

        public MasaNesnesi? Nesne(int kimlik) => _nesneler.TryGetValue(kimlik, out var nesne) ? nesne : null;

        /// <summary>Oyuncu nişanı yatayda oynatır (GDD 10.8.1).</summary>
        public void NisanAl(double x)
        {
            double r = _veri.Yaricap(SiradakiSeviye);
            Nisan = Math.Min(Math.Max(x, r), _veri.MasaGenisligi - r);
        }

        /// <summary>Sıradaki nesneyi nişan alınan yerden masaya atar (GDD 10.8.1).</summary>
        /// <returns>Atılan nesne; atış yapılamıyorsa null.</returns>
        public MasaNesnesi? At()
        {
            if (!AtisHazir)
            {
                return null;
            }

            NisanAl(Nisan);
            var atilan = Ekle(SiradakiSeviye, false, Nisan, null);
            AtisSayisi++;
            BeklemeSuresi = 0;
            _sonAtistanBeri = 0;
            SiradakiSeviye = SonrakiSeviye;
            SonrakiSeviye = SeviyeCek();
            NisanAl(Nisan);
            return atilan;
        }

        /// <summary>
        /// Sunum iki nesnenin değdiğini bildirir. Aynı seviyedeki iki açık nesne birleşip bir üst seviyeye çıkar
        /// (GDD 10.8.1); o seviyenin siparişi ilerler ve birleşenlere değen gizli nesneler ortaya çıkar (10.8.3).
        /// </summary>
        /// <param name="a">Değen nesnelerden biri.</param>
        /// <param name="b">Değen öteki nesne.</param>
        /// <param name="degenler">Birleşme anında bu iki nesneden birine değen öteki nesneler.</param>
        /// <returns>Temas bir birleşme değilse null.</returns>
        public BirlesmeSonucu? Birlestir(int a, int b, IEnumerable<int>? degenler = null)
        {
            if (Durum != MiniOyunDurumu.Oynaniyor || a == b
                || !_nesneler.TryGetValue(a, out var ilk) || !_nesneler.TryGetValue(b, out var ikinci)
                || ilk.Gizli || ikinci.Gizli || ilk.Seviye != ikinci.Seviye || ilk.Seviye >= _veri.AzamiSeviye)
            {
                return null;
            }

            Cikar(a);
            Cikar(b);
            var yeni = Ekle(ilk.Seviye + 1, false, (ilk.X + ikinci.X) / 2, null);

            var siparis = _siparisler.FirstOrDefault(s => s.Seviye == yeni.Seviye);
            if (siparis != null && !siparis.Tamam)
            {
                siparis.Uretilen++;
            }

            var ortayaCikanlar = new List<int>();
            foreach (int kimlik in degenler ?? Enumerable.Empty<int>())
            {
                if (_nesneler.TryGetValue(kimlik, out var komsu) && komsu.Gizli)
                {
                    komsu.Gizli = false;
                    ortayaCikanlar.Add(kimlik);
                }
            }

            if (_siparisler.All(s => s.Tamam) && KalanGizli == 0)
            {
                Durum = MiniOyunDurumu.Kazanildi;
            }

            return new BirlesmeSonucu(yeni, ortayaCikanlar);
        }

        /// <summary>Sunum bir nesnenin kaybetme bölgesine girdiğini ya da bölgeden çıktığını bildirir (GDD 10.8.2).</summary>
        public void KaybetmeBolgesi(int nesne, bool icinde)
        {
            if (!icinde)
            {
                _bolgedeSure.Remove(nesne);
            }
            else if (_nesneler.ContainsKey(nesne) && !_bolgedeSure.ContainsKey(nesne))
            {
                _bolgedeSure[nesne] = 0;
            }
        }

        /// <summary>
        /// Zamanı ilerletir: kaybetme bölgesinde takılı kalan nesne oyunu bitirir (GDD 10.8.2), bekleme süresi
        /// dolunca otomatik atış yapılır (10.8.4; parametre: mini_oyun_otomatik_atis_sn).
        /// </summary>
        /// <returns>Otomatik atışla atılan nesne; atış olmadıysa null.</returns>
        public MasaNesnesi? Ilerle(double saniye)
        {
            if (Durum != MiniOyunDurumu.Oynaniyor || saniye <= 0)
            {
                return null;
            }

            foreach (int kimlik in _bolgedeSure.Keys.ToList())
            {
                _bolgedeSure[kimlik] += saniye;
                if (_bolgedeSure[kimlik] >= _kaybetmeBekleme)
                {
                    Durum = MiniOyunDurumu.Kaybedildi;
                    return null;
                }
            }

            BeklemeSuresi += saniye;
            _sonAtistanBeri += saniye;
            return BeklemeSuresi >= _otomatikAtis ? At() : null;
        }

        private MasaNesnesi Ekle(int seviye, bool gizli, double x, double? y)
        {
            var nesne = new MasaNesnesi(++_sonKimlik, seviye, gizli, x, y);
            _nesneler.Add(nesne.Kimlik, nesne);
            return nesne;
        }

        private void Cikar(int kimlik)
        {
            _nesneler.Remove(kimlik);
            _bolgedeSure.Remove(kimlik);
        }

        private int SeviyeCek()
        {
            double hedef = _rastgele.SonrakiOran() * _atisSeviyeleri.Sum(s => _veri.AtisAgirliklari[s - 1]);
            foreach (int seviye in _atisSeviyeleri)
            {
                hedef -= _veri.AtisAgirliklari[seviye - 1];
                if (hedef < 0)
                {
                    return seviye;
                }
            }

            return _atisSeviyeleri[_atisSeviyeleri.Count - 1];
        }
    }
}
