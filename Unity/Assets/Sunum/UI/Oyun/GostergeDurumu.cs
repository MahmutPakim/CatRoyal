using System;
using System.Collections.Generic;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>Hedef öğesinin tahtadan hedef simgesine uçuşu için istek (GDD 7.1.5).</summary>
    public readonly struct UcusIstegi
    {
        public UcusIstegi(string tur, int kalan, Konum kaynak)
        {
            Tur = tur;
            Kalan = kalan;
            Kaynak = kaynak;
        }

        /// <summary>Hedef türü (simge).</summary>
        public string Tur { get; }

        /// <summary>Uçuş inince sayacın göstereceği kalan adet (olaydaki değer).</summary>
        public int Kalan { get; }

        /// <summary>Öğenin kırıldığı ya da toplandığı tahta hücresi.</summary>
        public Konum Kaynak { get; }
    }

    /// <summary>
    /// Oyun göstergesinin GÖSTERDİĞİ sayaçlar (S1-17, S1-18): kalan hamle, dolum göstergesi, hedeflerin kalan adedi.
    /// Unity'ye dayanmaz; EditMode'da sınanır. Kural içermez: değerler çekirdeğin olaylarından okunur, burada yalnız
    /// ne zaman gösterileceklerine karar verilir.
    ///
    /// Zamanlama varsayımı: olay, animasyonu başladığı anda gelir (bkz. <see cref="BolumDenetleyici.OlayOynatildi"/>).
    /// Hamle sayacı ve dolum göstergesi olay gelince değişir (GDD 7.2.1: hamle, kaydırma anında düşer). Hedef sayacı
    /// ise öğe simgeye uçup indiğinde düşer (7.1.5): <see cref="HedefIlerledi"/> gelince bir <see cref="UcusIstegi"/>
    /// üretilir, sayaç <see cref="UcusIndi"/> çağrılana dek değişmez.
    ///
    /// Uçuşun kaynağı: çekirdek <see cref="HedefIlerledi"/>'yi, öğenin kendi olayından (taş patladı, engel kırıldı,
    /// katman temizlendi, zemin yayıldı, öğe toplandı) hemen sonra ekler; grup patlamasında grubun bütün renk
    /// sayımları grup olayının ardından gelir. Bu yüzden her tür için "son kaynak olayının hücreleri" bir kuyrukta
    /// tutulur; aynı türden yeni bir kaynak olayı eski kuyruğu siler. Kaynağı bulunamayan ilerleme uçuşsuz, hemen
    /// sayılır.
    /// </summary>
    public sealed class GostergeDurumu
    {
        private readonly List<string> _turler = new List<string>();
        private readonly Dictionary<string, int> _kalan = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _bekleyen = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, Queue<Konum>> _kaynaklar = new Dictionary<string, Queue<Konum>>(StringComparer.Ordinal);
        private int _toplamBekleyen;

        /// <summary>Gösterilen kalan hamle.</summary>
        public int KalanHamle { get; private set; }

        /// <summary>Gösterilen dolum değeri.</summary>
        public double Dolum { get; private set; }

        /// <summary>Dolum göstergesinin kapasitesi (olaydan ya da kurulumdan).</summary>
        public double DolumKapasitesi { get; private set; }

        /// <summary>Gösterilen hedef türleri (geçerli ekranın), bölüm verisindeki sırayla.</summary>
        public IReadOnlyList<string> Turler => _turler;

        /// <summary>Henüz inmemiş uçuşların toplamı.</summary>
        public int BekleyenUcus => _toplamBekleyen;

        /// <summary>Ekran değişti (çok ekranlı bölüm); hedef listesi uçuşlar bitince yeniden kurulmalı.</summary>
        public bool HedeflerYenilenecek { get; private set; }

        /// <summary>Gösterilen bir değer değişti (gösterge yeniden yazılmalı). Okuyan sıfırlar.</summary>
        public bool Degisti { get; set; }

        /// <summary>Türün gösterilen kalan adedi; tür listede yoksa 0.</summary>
        public int HedefKalan(string tur) => tur != null && _kalan.TryGetValue(tur, out int kalan) ? kalan : 0;

        /// <summary>Türün henüz inmemiş uçuş sayısı.</summary>
        public int TurunBekleyenUcusu(string tur) => tur != null && _bekleyen.TryGetValue(tur, out int sayi) ? sayi : 0;

        /// <summary>Tür gösterilen listede mi?</summary>
        public bool TurVar(string tur) => tur != null && _kalan.ContainsKey(tur);

        /// <summary>Bütün değerleri verilenlerle kurar; bekleyen uçuşları ve kaynakları unutur (bölüm başı).</summary>
        public void Kur(int kalanHamle, double dolum, double kapasite, IEnumerable<KeyValuePair<string, int>> hedefler)
        {
            KalanHamle = kalanHamle;
            Dolum = dolum;
            DolumKapasitesi = kapasite;
            _bekleyen.Clear();
            _kaynaklar.Clear();
            _toplamBekleyen = 0;
            HedefleriKur(hedefler);
            Degisti = true;
        }

        private void HedefleriKur(IEnumerable<KeyValuePair<string, int>> hedefler)
        {
            _turler.Clear();
            _kalan.Clear();
            foreach (var hedef in hedefler)
            {
                if (hedef.Key != null && !_kalan.ContainsKey(hedef.Key))
                {
                    _turler.Add(hedef.Key);
                    _kalan[hedef.Key] = hedef.Value;
                }
            }

            HedeflerYenilenecek = false;
        }

        /// <summary>
        /// Gösterilenleri gerçek durumla eşitler (güvenlik ağı). Yalnız oynatma bittiğinde ve uçuş kalmadığında
        /// çağrılmalı; uçuş sürerken bir şey yapmaz (sayaç uçuş inmeden değişmesin).
        /// </summary>
        /// <returns>Hedef listesi (türler) değiştiyse true: simgeler yeniden kurulmalı.</returns>
        public bool Esitle(int kalanHamle, double dolum, IReadOnlyList<string> turler, Func<string, int> kalan)
        {
            if (_toplamBekleyen > 0)
            {
                return false;
            }

            if (KalanHamle != kalanHamle || Math.Abs(Dolum - dolum) > 1e-9)
            {
                KalanHamle = kalanHamle;
                Dolum = dolum;
                Degisti = true;
            }

            bool ayni = turler.Count == _turler.Count;
            for (int i = 0; ayni && i < turler.Count; i++)
            {
                ayni = turler[i] == _turler[i];
            }

            if (!ayni)
            {
                var yeni = new List<KeyValuePair<string, int>>(turler.Count);
                foreach (string tur in turler)
                {
                    yeni.Add(new KeyValuePair<string, int>(tur, kalan(tur)));
                }

                HedefleriKur(yeni);
                _kaynaklar.Clear();
                Degisti = true;
                return true;
            }

            HedeflerYenilenecek = false;
            foreach (string tur in _turler)
            {
                int gercek = kalan(tur);
                if (_kalan[tur] != gercek)
                {
                    _kalan[tur] = gercek;
                    Degisti = true;
                }
            }

            return false;
        }

        /// <summary>
        /// Bir çekirdek olayını işler. Hedef ilerlemesi bir kaynağa bağlanabildiyse uçuş isteği döner (sayaç
        /// <see cref="UcusIndi"/>'ye dek değişmez); öteki olaylarda null.
        /// </summary>
        public UcusIstegi? OlayiIsle(Olay olay)
        {
            switch (olay)
            {
                case HamleSayaciDegisti hamle:
                    KalanHamle = hamle.KalanHamle;
                    Degisti = true;
                    return null;

                case DolumGostergesiDegisti dolum:
                    Dolum = dolum.Deger;
                    DolumKapasitesi = dolum.Kapasite;
                    Degisti = true;
                    return null;

                case EkranDegisti _:
                    HedeflerYenilenecek = true;
                    return null;

                case HedefIlerledi ilerleme:
                    return IlerlemeyiIsle(ilerleme.Tur, ilerleme.Kalan);

                case GrupPatladi grup:
                {
                    var kuyruk = KaynakKuyrugu(Hedef.RenkTuru(grup.Grup.Renk));
                    foreach (var konum in grup.Grup.TumHucreler)
                    {
                        kuyruk.Enqueue(konum);
                    }

                    return null;
                }

                case TasPatladi tas when tas.Tas.Tur == TasTuru.Normal:
                    KaynakBildir(Hedef.RenkTuru(tas.Tas.Renk), tas.Konum);
                    return null;

                case TasDonustu donusen when donusen.EskiTas != null && donusen.EskiTas.Tur == TasTuru.Normal:
                    KaynakBildir(Hedef.RenkTuru(donusen.EskiTas.Renk), donusen.Konum);
                    return null;

                case EngelHasarAldi engel when engel.Kirildi:
                    KaynakBildir(engel.Engel.Engel?.HedefTuru, engel.Konum);
                    return null;

                case KatmanHasarAldi katman when katman.KalanKatman == 0:
                    KaynakBildir(katman.Tanim.HedefTuru, katman.Konum);
                    return null;

                case ZeminYayildi zemin:
                    KaynakBildir(zemin.Tanim.HedefTuru, zemin.Konum);
                    return null;

                case OgeToplandi oge:
                    KaynakBildir(oge.Oge.Engel?.HedefTuru, oge.Konum);
                    return null;

                default:
                    return null;
            }
        }

        /// <summary>
        /// Türün öğesi bu hücrede kırıldı ya da toplandı: türün bekleyen kaynaklarını bununla değiştirir. Olaylar
        /// bunu kendiliğinden çağırır; dışarıdan yalnız deneme için.
        /// </summary>
        public void KaynakBildir(string tur, Konum konum)
        {
            if (tur == null)
            {
                return;
            }

            KaynakKuyrugu(tur).Enqueue(konum);
        }

        private Queue<Konum> KaynakKuyrugu(string tur)
        {
            if (!_kaynaklar.TryGetValue(tur, out var kuyruk))
            {
                kuyruk = new Queue<Konum>();
                _kaynaklar[tur] = kuyruk;
            }

            // Aynı türden yeni kaynak olayı: önceki olayın kullanılmamış hücreleri (ör. gruptaki özel taşlar) atılır.
            kuyruk.Clear();
            return kuyruk;
        }

        private UcusIstegi? IlerlemeyiIsle(string tur, int kalan)
        {
            if (!TurVar(tur))
            {
                // Gösterilmeyen tür (ör. ekran değişiminden sonra gelen yeni ekran hedefi): eşitleme gösterir.
                return null;
            }

            if (_kaynaklar.TryGetValue(tur, out var kuyruk) && kuyruk.Count > 0)
            {
                var kaynak = kuyruk.Dequeue();
                _bekleyen[tur] = TurunBekleyenUcusu(tur) + 1;
                _toplamBekleyen++;
                return new UcusIstegi(tur, kalan, kaynak);
            }

            // Kaynağı bilinmiyor: uçuşsuz, hemen sayılır.
            SayaciDusur(tur, kalan);
            return null;
        }

        /// <summary>Uçuş simgeye indi: sayaç olaydaki kalan değere iner (hiç yükselmez).</summary>
        public void UcusIndi(UcusIstegi istek)
        {
            int bekleyen = TurunBekleyenUcusu(istek.Tur);
            if (bekleyen > 0)
            {
                _bekleyen[istek.Tur] = bekleyen - 1;
                _toplamBekleyen--;
            }

            SayaciDusur(istek.Tur, istek.Kalan);
        }

        /// <summary>Bütün uçuşlar iptal edildi (gösterge kapandı): bekleyenler sayılmaz, eşitleme düzeltir.</summary>
        public void UcuslariUnut()
        {
            _bekleyen.Clear();
            _toplamBekleyen = 0;
        }

        private void SayaciDusur(string tur, int kalan)
        {
            if (_kalan.TryGetValue(tur, out int simdiki) && kalan < simdiki)
            {
                _kalan[tur] = Math.Max(0, kalan);
                Degisti = true;
            }
        }
    }
}
