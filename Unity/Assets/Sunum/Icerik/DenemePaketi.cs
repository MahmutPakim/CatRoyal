using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Cati;

namespace CatRoyal.Sunum.Icerik
{
    /// <summary>Geliştirici panelinden kurulan deneme paketinin kipi (S1-33).</summary>
    public enum DenemeKipi
    {
        /// <summary>Paket 1'in tamamı; ilk kurtarma bölümü eşleştirme tahtasıyla oynanır.</summary>
        Tam,

        /// <summary>Paket 1'in tamamı; ilk kurtarma bölümü fırlat-birleştir mini oyunuyla oynanır (GDD 10.2.7).</summary>
        MiniOyunluKurtarma,

        /// <summary>Paket kurtarma bölümünden iki bölüm sonra biter; sonrası "yeni bölümler yakında".</summary>
        KisaPaket,
    }

    /// <summary>Deneme paketinde S1-30…32 durumlarının görüldüğü bölüm numaraları (geliştirici paneli bu bölümlere gider).</summary>
    public readonly struct DenemeDuraklari
    {
        public DenemeDuraklari(int tanitim, int kurtarma, int bonus, int yakinda)
        {
            Tanitim = tanitim;
            Kurtarma = kurtarma;
            Bonus = bonus;
            Yakinda = yakinda;
        }

        /// <summary>İlk engel tanıtım bölümü (GDD 8.6).</summary>
        public int Tanitim { get; }

        /// <summary>İlk kurtarma bölümü (GDD 10.2.2).</summary>
        public int Kurtarma { get; }

        /// <summary>İlk bonus bölümü (GDD 8.7).</summary>
        public int Bonus { get; }

        /// <summary>Paketin bittiği yer: ilk yayımlanmamış bölüm ("yeni bölümler yakında"); paket uzunsa 0.</summary>
        public int Yakinda { get; }
    }

    /// <summary>
    /// Gerçek içerik gelmeden paket akışını denemek için çalışma anında kurulan bölüm paketi (S1-31 testleri, S1-33
    /// geliştirici paneli). Dosya yazılmaz, <c>veri/bolumler</c> değişmez: paket bellekte, örnek bölümlerin metninden
    /// kurulur. Oyun içeriği değildir; zorluk ve tasarım kurallarını karşılamaz.
    ///
    /// Paketin her bölümü örneklerden sırayla alınır (n. bölüm, (n−1) mod örnek sayısı'ncı örnek) ve kimliği o bölümün
    /// numarası yapılır. Paket aralığındaki her kurtarma bölümü (kurtarma takvimi, GDD 10.2.2) de örneklerden kurulur;
    /// istenen kurtarma bölümleri eşleştirme yerine deneme masasıyla mini oyuna bağlanır (GDD 10.2.7).
    /// </summary>
    public static class DenemePaketi
    {
        /// <summary>Deneme masası: yalnız akışı denemek için; oyun içeriği değildir. Kimlik kurulurken değişir.</summary>
        public const string DenemeMasasi = @"{ ""kimlik"": 1,
            ""masa"": { ""genislik"": 6, ""yukseklik"": 9, ""kaybetmeCizgisi"": 7.2 },
            ""yaricaplar"": [0.32, 0.42, 0.54, 0.68, 0.84, 1.02],
            ""atisAgirliklari"": [5, 3, 1],
            ""siparisler"": [{ ""seviye"": 4, ""adet"": 2 }, { ""seviye"": 5, ""adet"": 1 }],
            ""nesneler"": [{ ""seviye"": 2, ""x"": 1.2, ""y"": 0.42, ""gizli"": true }, { ""seviye"": 3, ""x"": 4.6, ""y"": 0.54, ""gizli"": true }] }";

        /// <summary>Örnek bölüm metinlerinden deneme paketi kurar.</summary>
        /// <param name="ornekBolumler">Örnek bölüm dosyalarının metinleri (ör. <see cref="OyunVerisi.BolumMetinleri"/>).</param>
        /// <param name="p">Parametreler (paket uzunluğu, kurtarma takvimi).</param>
        /// <param name="paket">1 tabanlı paket numarası.</param>
        /// <param name="sonBolum">Paketin son bölümü; verilmezse paket aralığının sonu. Küçük verilirse paket erken biter ("yeni bölümler yakında" denemesi).</param>
        /// <param name="miniOyunluKurtarmalar">Mini oyuna bağlanacak kurtarma bölümü numaraları (1 tabanlı; 1 = ilk kurtarma bölümü).</param>
        /// <param name="surum">Paket sürümü (sunucu güncellemesi denemesi için).</param>
        public static BolumPaketiVerisi Kur(
            IReadOnlyList<string> ornekBolumler,
            ParametreTablosu p,
            int paket = 1,
            int? sonBolum = null,
            IEnumerable<int> miniOyunluKurtarmalar = null,
            int surum = 1)
        {
            if (ornekBolumler == null || ornekBolumler.Count == 0)
            {
                throw new ArgumentException("Deneme paketi için en az bir örnek bölüm gerekir.", nameof(ornekBolumler));
            }

            var duzen = new PaketDuzeni(p);
            int ilk = duzen.IlkBolum(paket);
            int son = Math.Min(duzen.SonBolum(paket), sonBolum ?? int.MaxValue);
            var miniOyunlu = new HashSet<int>(miniOyunluKurtarmalar ?? Enumerable.Empty<int>());

            var veri = new BolumPaketiVerisi(paket, surum);
            for (int no = ilk; no <= son; no++)
            {
                veri.Bolumler[no] = KimligiDegistir(Ornek(ornekBolumler, no), no);
            }

            foreach (var esleme in new KurtarmaTakvimi(p).Eslemeler(son).Where(e => e.IlerlemeBolumu >= ilk))
            {
                int no = esleme.KurtarmaNo;
                if (miniOyunlu.Contains(no))
                {
                    veri.MiniOyunBolumleri[no] = KimligiDegistir(DenemeMasasi, no);
                }
                else
                {
                    veri.KurtarmaBolumleri[no] = KimligiDegistir(Ornek(ornekBolumler, no), no);
                }
            }

            return veri;
        }

        /// <summary>Oyunun örnek bölüm dosyalarından (<c>veri/bolumler</c>) deneme paketi kurar.</summary>
        public static BolumPaketiVerisi Kur(
            OyunVerisi oyunVerisi,
            int paket = 1,
            int? sonBolum = null,
            IEnumerable<int> miniOyunluKurtarmalar = null,
            int surum = 1) =>
            Kur(oyunVerisi.BolumMetinleri(), oyunVerisi.Parametreler, paket, sonBolum, miniOyunluKurtarmalar, surum);

        /// <summary>
        /// Geliştirici panelinden (S1-33) deneme paketini çalışma anında kurar: paket sahte sunucuya konur ve kitaplığa
        /// iner; diske yazılmaz, <c>veri/bolumler</c> değişmez, oyuncunun ilerlemesine dokunulmaz. Yeniden çağrılırsa
        /// öncekinin yerine geçer (sürüm artırılır). Sonra bölümlere <see cref="BolumeGit"/> ile gidilir.
        /// </summary>
        /// <returns>Denenecek bölümlerin numaraları; veri yüklenmediyse ya da paket kurulamadıysa null.</returns>
        public static DenemeDuraklari? GelistiriciIcinKur(OyunKoku koku, DenemeKipi kipi = DenemeKipi.Tam)
        {
            if (koku == null || koku.Veri == null || koku.Sunucu == null || koku.Kitaplik == null || koku.Veri.BolumDosyalari.Count == 0)
            {
                return null;
            }

            var p = koku.Veri.Parametreler;
            int ilkKurtarma = p.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum);
            int? son = kipi == DenemeKipi.KisaPaket ? ilkKurtarma + 2 : (int?)null;
            int[] miniOyunlu = kipi == DenemeKipi.MiniOyunluKurtarma ? new[] { 1 } : null;
            koku.Kitaplik.KuruluPaketler.TryGetValue(1, out int kurulu);

            var paket = Kur(koku.Veri, 1, son, miniOyunlu, kurulu + 1);
            if (koku.Veri.KurtarmaDosyalari.Count > 0)
            {
                // Örneklerden kurulan yer tutucular yerine uygulamayla gelen gerçek kurtarma bölümleri oynansın.
                paket.KurtarmaBolumleri.Clear();
            }

            koku.Sunucu.PaketYayimla(paket);
            koku.SunucuylaEsitle(diskeYaz: false);
            if (!koku.PaketKaynagi.PaketVar)
            {
                return null;
            }

            var duraklar = Duraklar(p, son);
            koku.Bildir(Metinler.Al("icerik.deneme_kuruldu", duraklar.Tanitim, duraklar.Kurtarma, duraklar.Bonus));
            return duraklar;
        }

        /// <summary>Deneme paketinin durak bölümleri (<paramref name="sonBolum"/> verilirse paket orada biter).</summary>
        public static DenemeDuraklari Duraklar(ParametreTablosu p, int? sonBolum = null)
        {
            var bonus = new BonusTakvimi(p);
            var kurtarma = new KurtarmaTakvimi(p);
            int paketSonu = new PaketDuzeni(p).SonBolum(1);
            int son = Math.Min(paketSonu, sonBolum ?? int.MaxValue);
            int tanitim = new TanitimTakvimi(p, bonus, kurtarma).Bolumler(son).FirstOrDefault();
            return new DenemeDuraklari(
                tanitim,
                p.TamSayi(TasarimParametreAdlari.KurtarmaIlkBolum),
                p.TamSayi(TasarimParametreAdlari.AcilisBonusBolumleri),
                son < paketSonu ? son + 1 : 0);
        }

        /// <summary>
        /// Geliştirici kısayolu: oyuncunun ilerlemesine dokunmadan verilen bölümü sıradaki bölüm yapar ve bölüm
        /// öncesini tazeler. Paket kipinde (deneme paketi kurulduktan sonra) çalışır.
        /// </summary>
        public static void BolumeGit(OyunKoku koku, int numara)
        {
            if (koku == null || koku.PaketKaynagi == null || koku.Denetleyici == null)
            {
                return;
            }

            koku.PaketKaynagi.GelistiriciSec(numara);
            koku.Denetleyici.BolumuYenile();
        }

        /// <summary>JSON metnindeki <c>kimlik</c> alanını değiştirir; öteki alanlar ve sıraları korunur.</summary>
        public static string KimligiDegistir(string json, int kimlik)
        {
            if (!(Json.Ayristir(json) is Dictionary<string, object> kok))
            {
                throw new BolumVerisiHatasi("Deneme paketi: örnek bölümün kökü bir nesne olmalı.");
            }

            kok["kimlik"] = kimlik;
            return Json.Yaz(kok);
        }

        private static string Ornek(IReadOnlyList<string> ornekler, int no) => ornekler[(no - 1) % ornekler.Count];
    }
}
