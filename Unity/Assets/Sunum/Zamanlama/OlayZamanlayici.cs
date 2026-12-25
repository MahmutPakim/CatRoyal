using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;

namespace CatRoyal.Sunum.Zamanlama
{
    /// <summary>
    /// Bir hamlenin olay listesinden her olayın oynatma zamanını hesaplar (S1-26). UnityEngine kullanmaz.
    ///
    /// Sıra çekirdeğindir, süreler sunumundur (GDD 0.4). Zamanlama liste sırasını korur:
    /// <list type="bullet">
    /// <item>Ardışık adımlı olaylar mantıksal adımlarına (<see cref="AdimliOlay.Adim"/>) göre gruplanır; aynı
    /// adımdakiler aynı anda başlar. İki adım arası, sonraki adımın içeriğine göre sunum_ parametrelerinden
    /// seçilen bekleme(ler)in en büyüğüdür; hiçbiri yoksa çizgi kanadının bir hücre ilerlemesidir.</item>
    /// <item>Ardışık düşme olayları (<see cref="TasDustu"/>, <see cref="TasGirdi"/>, <see cref="TasCaprazKaydi"/>)
    /// birlikte oynar; her taş durgun başlar, ivme ve azami hızla iner (GDD 5.1.4, 5.1.7).</item>
    /// <item>Diğer olaylar sırayla, <see cref="SabitSureler"/>'deki sürelerle oynar.</item>
    /// </list>
    /// </summary>
    public sealed class OlayZamanlayici
    {
        private readonly SabitSureler _sabit;

        public OlayZamanlayici(ISunumParametreKaynagi kaynak, SabitSureler sabitSureler = null)
            : this(new SunumSureleri(kaynak), sabitSureler)
        {
        }

        public OlayZamanlayici(SunumSureleri sureler, SabitSureler sabitSureler = null)
        {
            Sureler = sureler ?? throw new ArgumentNullException(nameof(sureler));
            _sabit = sabitSureler ?? new SabitSureler
            {
                InisEsnemesi = Sureler.DusmeEsnemeSuresi,
                InisEsnemeGenligi = Sureler.DusmeEsnemeGenligi,
            };
        }

        /// <summary>Okunan sunum_ parametreleri; düşme kinematiği de buradadır.</summary>
        public SunumSureleri Sureler { get; }

        public SabitSureler SabitSureler => _sabit;

        /// <summary>Olay listesinin zamanlaması. Liste değişmez; sonuç aynı sırada bir kayıt içerir.</summary>
        public ZamanCizelgesi Hesapla(IReadOnlyList<Olay> olaylar)
        {
            if (olaylar == null) throw new ArgumentNullException(nameof(olaylar));

            var kayitlar = new OlayZamani[olaylar.Count];

            // Zincirle vurulan kürenin (kimliğine göre) rengini seçebileceği en erken an (GDD 3.5.3). AK-09 A'da
            // seçim düşmeden sonraki dalgadadır; bu yüzden bekleme bütün liste boyunca taşınır.
            var kureBeklemeleri = new Dictionary<int, double>();
            double saat = 0;

            // Son oturan taşın iniş esnemesinin bittiği an (S1-28); görünüm ondan önce eşitlenmez.
            double esnemeSonu = 0;
            int i = 0;
            while (i < olaylar.Count)
            {
                var olay = olaylar[i];
                int son = i + 1;

                if (DusmeOlayi(olay))
                {
                    while (son < olaylar.Count && DusmeOlayi(olaylar[son])) son++;
                    saat = DusmeleriZamanla(olaylar, i, son, saat, kayitlar);
                    esnemeSonu = Math.Max(esnemeSonu, saat + Math.Max(0, _sabit.InisEsnemesi));
                }
                else if (olay is AdimliOlay)
                {
                    while (son < olaylar.Count && (olaylar[son] is AdimliOlay || AradakiOlay(olaylar[son]))) son++;
                    saat = AdimlariZamanla(olaylar, i, son, saat, kayitlar, kureBeklemeleri);
                }
                else
                {
                    double sure = _sabit.Sure(olay);
                    kayitlar[i] = new OlayZamani(i, olay, saat, sure);
                    saat += sure;
                }

                i = son;
            }

            return new ZamanCizelgesi(kayitlar, Math.Max(saat + _sabit.Bitis, esnemeSonu));
        }

        public static bool DusmeOlayi(Olay olay) => olay is TasDustu || olay is TasGirdi || olay is TasCaprazKaydi;

        /// <summary>
        /// Patlamaların arasına yazılan sayaç olayı: kendi adımı yoktur, bağlı olduğu patlamanın anında bildirilir.
        /// Dalgayı bölmez; bölseydi her hedef öğesi aynı halkadaki sonraki patlamayı geciktirirdi.
        /// </summary>
        private static bool AradakiOlay(Olay olay) => olay is HedefIlerledi || olay is KazanmaBasladi;

        // ------------------------------------------------------------------ Adımlı olaylar

        private sealed class Adim
        {
            public Adim(long numara, int ilk, int son)
            {
                Numara = numara;
                Ilk = ilk;
                Son = son;
            }

            public long Numara { get; }
            public int Ilk { get; }
            public int Son { get; }
            public double Baslangic { get; set; }
        }

        private double AdimlariZamanla(
            IReadOnlyList<Olay> olaylar, int ilk, int son, double saat, OlayZamani[] kayitlar,
            Dictionary<int, double> kureBeklemeleri)
        {
            // Aynı mantıksal adımdaki ardışık olaylar aynı anda olmuş sayılır (GDD 3.2.3, 3.3.2).
            var adimlar = new List<Adim>();
            for (int i = ilk; i < son;)
            {
                long numara = ((AdimliOlay)olaylar[i]).Adim;
                int j = i + 1;
                while (j < son && (!(olaylar[j] is AdimliOlay a) || a.Adim == numara)) j++;
                adimlar.Add(new Adim(numara, i, j));
                i = j;
            }

            // Bomba etkisinin merkezi ve başladığı adım: halkalar sonraki adımlardadır (GDD 3.3.2, 4.3.3, 4.3.5).
            var bombaMerkezleri = new HashSet<(long Adim, Konum Merkez)>();
            var bombaAdimlari = new HashSet<long>();
            double sonrakiEnErken = double.NegativeInfinity;
            double engelleyenBitis = double.NegativeInfinity;

            for (int a = 0; a < adimlar.Count; a++)
            {
                var adim = adimlar[a];
                foreach (var olay in Icerik(olaylar, adim))
                {
                    var merkez = BombaMerkezi(olay);
                    if (merkez.HasValue)
                    {
                        bombaMerkezleri.Add((adim.Numara, merkez.Value));
                        bombaAdimlari.Add(adim.Numara);
                    }
                }

                double baslangic = a == 0
                    ? saat
                    : adimlar[a - 1].Baslangic + Aralik(olaylar, adim, adimlar[a - 1], bombaMerkezleri, bombaAdimlari);

                // Çift renk geçişi: ikinci renk seçildikten sonraki adım, renk değiştirme bitince başlar (GDD 3.6.3).
                baslangic = Math.Max(baslangic, sonrakiEnErken);
                sonrakiEnErken = double.NegativeInfinity;

                // Zincirle vurulan küre, tetik beklemesi bitmeden rengini seçmez ya da tükenmez (GDD 3.5.3).
                foreach (var olay in Icerik(olaylar, adim))
                {
                    var kure = olay is RenkSecildi secim && secim.RenkSirasi == 1 ? secim.Kure
                        : olay is RenkKuresiTukendi tukenme ? tukenme.Kure
                        : null;
                    if (kure != null && kureBeklemeleri.TryGetValue(kure.Kimlik, out double enErken))
                    {
                        baslangic = Math.Max(baslangic, enErken);
                        kureBeklemeleri.Remove(kure.Kimlik);
                    }
                }

                adim.Baslangic = baslangic;

                foreach (var olay in Icerik(olaylar, adim))
                {
                    if (olay is RenkKuresiTetiklendi tetik)
                    {
                        kureBeklemeleri[tetik.Kure.Kimlik] = baslangic + Sureler.RenkKuresiTetikBeklemesi;
                    }
                    else if (olay is RenkSecildi secim && secim.RenkSirasi >= 2)
                    {
                        sonrakiEnErken = Math.Max(sonrakiEnErken, baslangic + Sureler.CiftRenkGecisSuresi);
                        engelleyenBitis = Math.Max(engelleyenBitis, baslangic + Sureler.CiftRenkGecisSuresi);
                    }
                }
            }

            // Süreler: olay, bir sonraki adıma kadar sürer; ayrı animasyonu olanlar kendi süresiyle.
            for (int a = 0; a < adimlar.Count; a++)
            {
                var adim = adimlar[a];
                double adimSuresi = a + 1 < adimlar.Count
                    ? adimlar[a + 1].Baslangic - adim.Baslangic
                    : Sureler.CizgiAdimi;

                for (int i = adim.Ilk; i < adim.Son; i++)
                {
                    var olay = olaylar[i];
                    double sure = adimSuresi;
                    switch (olay)
                    {
                        case HedefIlerledi _:
                        case KazanmaBasladi _:
                            sure = _sabit.Sure(olay);
                            break;
                        case RenkKuresiTetiklendi _:
                            sure = Sureler.RenkKuresiTetikBeklemesi;
                            break;
                        case RenkSecildi secim when secim.RenkSirasi >= 2:
                            sure = Sureler.CiftRenkGecisSuresi;
                            break;
                        case GudumluKalkti kalkis when kalkis.Hedef.HasValue:
                            var inis = InisAdimi(olaylar, adimlar, a, kalkis);
                            if (inis != null) sure = inis.Baslangic - adim.Baslangic;
                            break;
                    }

                    kayitlar[i] = new OlayZamani(i, olay, adim.Baslangic, sure);
                }
            }

            var sonAdim = adimlar[adimlar.Count - 1];
            return Math.Max(sonAdim.Baslangic + Sureler.CizgiAdimi, engelleyenBitis);
        }

        private static IEnumerable<Olay> Icerik(IReadOnlyList<Olay> olaylar, Adim adim)
        {
            for (int i = adim.Ilk; i < adim.Son; i++) yield return olaylar[i];
        }

        /// <summary>
        /// Olay bir bomba etkisi başlatıyorsa merkezi: halkaları sonraki adımlardadır (k. halka, olayın adımı + k).
        /// Görünüm halka dalgasını bununla çizer.
        /// </summary>
        public static Konum? BombaMerkezi(Olay olay)
        {
            switch (olay)
            {
                // Kombinasyona harcanan bomba kendi halkalarını patlatmaz (GDD 3.1.5); bomba + bombanın halkaları
                // KombinasyonCalisti'dan, güdümlü + bombanınkiler inişten başlar.
                case OzelTasEtkinlesti e when e.Tas.Tur == TasTuru.Bomba && e.Tetik != Tetik.Kombinasyon:
                    return e.Konum;
                case KombinasyonCalisti k when k.Tur == KombinasyonTuru.BombaBomba:
                    return k.Merkez;
                case GudumluIndi g when g.Yuk == GudumluYuku.Bomba:
                    return g.Hedef;
                default:
                    return null;
            }
        }

        /// <summary>
        /// <paramref name="onceki"/> adımın başlangıcından <paramref name="adim"/>ın başlangıcına bekleme: adımda
        /// bulunan nedenlerin en büyüğü; neden yoksa çizgi kanadının bir hücre ilerlemesi.
        /// </summary>
        private double Aralik(
            IReadOnlyList<Olay> olaylar, Adim adim, Adim onceki,
            HashSet<(long, Konum)> bombaMerkezleri, HashSet<long> bombaAdimlari)
        {
            double enBuyuk = double.NegativeInfinity;
            void Neden(double sure) => enBuyuk = Math.Max(enBuyuk, sure);

            bool oncekindeIsin = Icerik(olaylar, onceki).Any(o => o is IsinGonderildi);
            bool oncekindeKalkis = Icerik(olaylar, onceki).Any(o => o is GudumluKalkti);

            foreach (var olay in Icerik(olaylar, adim))
            {
                switch (olay)
                {
                    case HucreVuruldu v when v.Tur == VurusTuru.Cizgi:
                        // GDD 3.2.3: kanat her adımda bir hücre ilerler.
                        Neden(Sureler.CizgiAdimi);
                        break;

                    case HucreVuruldu v when v.Tur == VurusTuru.Bomba:
                        // Bombanın kendi hücresine vuruşu etkinleştiği adımdadır; halka değildir.
                        if (bombaMerkezleri.Contains((adim.Numara, v.Konum))) break;

                        // GDD 3.3.2: ilk halkadan önce başlangıç gecikmesi, sonra halka arası.
                        Neden(bombaAdimlari.Contains(adim.Numara - 1)
                            ? Sureler.BombaBaslangicGecikmesi
                            : Sureler.BombaHalkaArasi);
                        break;

                    case HucreVuruldu v when v.Tur == VurusTuru.TahtaTemizleme:
                        // GDD 4.3.10, 4.4.2: halkalar arası (çift renkte ikinci tur da).
                        Neden(Sureler.TahtaTemizlemeHalkaArasi);
                        break;

                    case IsinGonderildi _ when oncekindeIsin:
                        // GDD 3.5.4: ardışık iki ışın arası.
                        Neden(Sureler.RenkIsinAraligi);
                        break;

                    case GudumluIndi _:
                        // GDD 3.4.3: iniş, kalkıştan bir adım sonradır; arada uçuş görünür.
                        Neden(Sureler.GudumluUcusSuresi);
                        break;

                    case GudumluKalkti _ when oncekindeKalkis:
                        // GDD 4.3.9: ardışık iki kalkış arası.
                        Neden(Sureler.RenkGudumluKalkisArasi);
                        break;

                    case OzelTasEtkinlesti e when e.Tetik == Tetik.Donusum && e.Tas.Tur == TasTuru.Cizgi:
                        // GDD 4.3.7: dönüşen çizgiler dönüşüm sırasıyla birer birer etkinleşir.
                        Neden(Sureler.RenkCizgiPatlamaArasi);
                        break;

                    case OzelTasEtkinlesti e when e.Tetik == Tetik.Donusum && e.Tas.Tur == TasTuru.Bomba:
                        // GDD 4.3.8: dönüşümden patlamaya bekleme.
                        Neden(Sureler.RenkBombaBeklemesi);
                        break;
                }
            }

            return double.IsNegativeInfinity(enBuyuk) ? Sureler.CizgiAdimi : enBuyuk;
        }

        /// <summary>Güdümlünün indiği adım: kalkıştan bir adım sonra, aynı kalkış ve hedefle (GDD 3.4.3).</summary>
        private static Adim InisAdimi(IReadOnlyList<Olay> olaylar, List<Adim> adimlar, int kalkisAdimi, GudumluKalkti kalkis)
        {
            for (int a = kalkisAdimi + 1; a < adimlar.Count && adimlar[a].Numara <= adimlar[kalkisAdimi].Numara + 1; a++)
            {
                foreach (var olay in Icerik(olaylar, adimlar[a]))
                {
                    if (olay is GudumluIndi inis && inis.Kalkis == kalkis.Kalkis && inis.Hedef == kalkis.Hedef.Value)
                    {
                        return adimlar[a];
                    }
                }
            }

            return null;
        }

        // ------------------------------------------------------------------ Düşme

        /// <summary>
        /// GDD 5.1.4, 5.1.7: düşme mantıkta güncellemelerle ilerler. Bir güncellemenin bütün taşları aynı anda,
        /// durgun başlar: düz düşen taş kendi hücresinden, girişten çıkan taş giriş kuyruğundaki yerinden (sıra
        /// kadar yukarıdan); böylece bir sütun bir bütün olarak iner. Sonraki güncelleme (çapraz kaymanın açtığı
        /// boşluklar) öncekinin bütün taşları oturunca başlar; çekirdekte de onun başlangıç adımı öncekinin en geç
        /// oturma adımıdır.
        /// </summary>
        private double DusmeleriZamanla(IReadOnlyList<Olay> olaylar, int ilk, int son, double saat, OlayZamani[] kayitlar)
        {
            long guncelleme = 0;
            long enGecOturma = long.MinValue;
            double guncellemeZamani = saat;
            double enGecInis = saat;

            for (int i = ilk; i < son; i++)
            {
                var olay = olaylar[i];
                long aday;
                long oturma;
                switch (olay)
                {
                    case TasDustu d:
                        aday = d.BaslangicAdimi;
                        oturma = d.OturmaAdimi;
                        break;
                    case TasGirdi g:
                        // Girişten her adımda bir taş çıkar: sıra k olan taşın giriş adımı, güncellemenin
                        // başlangıcı + k'dir. İlk taş (k = 1) aynı girişin sonrakilerinden önce listededir.
                        aday = g.GirisAdimi - 1;
                        oturma = g.OturmaAdimi;
                        break;
                    default:
                        var c = (TasCaprazKaydi)olay;
                        aday = c.OturmaAdimi - 1;
                        oturma = c.OturmaAdimi;
                        break;
                }

                // Yeni güncelleme, öncekinin bütün taşları oturduktan sonra başlar. Aynı güncellemenin giriş
                // kuyruğundaki taşların adayı ise henüz oturmamış ilk taşın oturma adımından küçüktür.
                if (i == ilk || (aday >= enGecOturma && aday > guncelleme))
                {
                    guncellemeZamani = i == ilk ? saat : enGecInis;
                    guncelleme = aday;
                }

                double mesafe = oturma - guncelleme;
                double sure = Sureler.DusmeSuresi(mesafe);
                kayitlar[i] = new OlayZamani(i, olay, guncellemeZamani, sure, mesafe);
                enGecOturma = Math.Max(enGecOturma, oturma);
                enGecInis = Math.Max(enGecInis, guncellemeZamani + sure);
            }

            return enGecInis;
        }
    }
}
