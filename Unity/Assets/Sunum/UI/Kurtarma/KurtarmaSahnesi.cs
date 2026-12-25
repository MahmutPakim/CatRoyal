using System;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>Kurtarma sahnesinin evresi.</summary>
    public enum SahneEvresi
    {
        /// <summary>Kral yardım ister, tehlike kendini gösterir; tehlike işlemez.</summary>
        Giris,
        Oyun,

        /// <summary>Kral kurtuldu; kısa gösteri.</summary>
        Kazanma,

        /// <summary>Tehlike ulaştı; kısa, komik son.</summary>
        Kaybetme,

        /// <summary>Bölüm kartındaki canlı küçük görünüm: kendi kendine döner.</summary>
        Onizleme,
    }

    /// <summary>
    /// Tahtanın üstünde oynayan kurtarma sahnesinin tabanı (GDD 10.2). İki ölçüyü resme çevirir ve bunları
    /// karıştırmaz: <see cref="D"/> tehlikenin yakınlığıdır (yalnız tehlikenin yerini ve kralın ruh hâlini
    /// değiştirir), <see cref="P"/> kırılan hedef payıdır (yalnız kralın kurtuluşunu ilerletir, geri dönmez). Her D her
    /// P ile birlikte geçerli bir resimdir. Kural içermez: ikisi de dışarıdan verilir.
    ///
    /// Sahne kendi saatini tutmaz; sahibi (oyun ekranı ya da bölüm kartı) her karede <see cref="Guncelle"/> çağırır.
    /// Koordinatlar: x sahnenin ortasından, y altından; 1440 x 1200 tuval birimi, kralın ayakları y = 120'dedir.
    /// </summary>
    public abstract class KurtarmaSahnesi : MonoBehaviour
    {
        public const float En = 1440f;
        public const float Boy = 1200f;

        /// <summary>Kralın ayak çizgisi ve tacıyla boyu.</summary>
        public const float Ayak = 120f;
        public const float KralBoyu = 430f;

        /// <summary>Kralın karesi: karakter karesinin %97'sini doldurur, ayakları tabanın biraz üstündedir.</summary>
        private const float KralKaresi = 444f;
        private const float KralTabanPayi = 7f;

        /// <summary>Kaygı bantlarının sınırları (0: tedirgin, 1: panik, 2: dehşet) ve geri dönüş payı.</summary>
        private static readonly float[] BantSiniri = { 0.35f, 0.70f };
        private const float BantPayi = 0.05f;

        /// <summary>Son bu paydan sonra tehlike kralın dibinde yavaşlar: kaybediş ansızın gelmez.</summary>
        private const float SonPay = 0.85f;
        private const float SonPayYakinligi = 0.94f;

        private float _hedefD;
        private float _d;
        private float _p;
        private int _asama;
        private int _bant;
        private int _hareket = -1;
        private float _hareketKalan;
        private bool _balonBekliyor;
        private float _sarsinti;
        private float _oncekiEvreZamani;
        private RectTransform _govde;
        private float _onizlemeSaati;

        // ------------------------------------------------------------------ Durum

        /// <summary>Tehlikenin gösterilen değeri: 0 uzakta, 1 krala ulaştı.</summary>
        public float D => _d;

        /// <summary>Gösterilen kurtuluş payı: 0 hiç hedef kırılmadı, 1 hepsi kırıldı.</summary>
        public float P => _p;

        /// <summary>Kurtuluşun geçilen üçte birleri: 0–3.</summary>
        public int Asama => _asama;

        /// <summary>Kralın kaygı bandı: 0 tedirgin, 1 panik, 2 dehşet.</summary>
        public int Bant => _bant;

        /// <summary>
        /// Tehlikenin resimdeki yakınlığı: D ile artar, son %15'te yavaşlayıp kralın dibinde oyalanır; geri itilince
        /// <see cref="Tepme"/> kadar irkilir.
        /// </summary>
        protected float Yakinlik
        {
            get
            {
                float y = _d < SonPay
                    ? _d * (SonPayYakinligi / SonPay)
                    : SonPayYakinligi + ((_d - SonPay) * ((1f - SonPayYakinligi) / (1f - SonPay)));
                return y;
            }
        }

        /// <summary>Son geri itmenin sönen etkisi, 0–1: tehlike sekince kullanılır.</summary>
        protected float Tepme { get; private set; }

        private float _tepmeHam;

        public SahneEvresi Evre { get; private set; } = SahneEvresi.Giris;

        /// <summary>Evrenin başından geçen süre, saniye.</summary>
        public float EvreZamani { get; private set; }

        /// <summary>Sahnenin kurulmasından beri geçen süre (sallanma, dalga gibi sürekli hareketler için).</summary>
        protected float Zaman { get; private set; }

        /// <summary>Giriş gösterisinin süresi; oyuncu oynayınca ya da dokununca kısalır.</summary>
        public float GirisSuresi { get; private set; } = 2.6f;

        /// <summary>Son gösterisi bitti mi?</summary>
        public bool SonBitti =>
            (Evre == SahneEvresi.Kazanma && EvreZamani >= KazanmaSuresi)
            || (Evre == SahneEvresi.Kaybetme && EvreZamani >= KaybetmeSuresi);

        public KralKarakteri Kral { get; private set; }

        /// <summary>Kralın karesi; taban noktası ayaklarıdır.</summary>
        protected RectTransform KralAlani { get; private set; }

        /// <summary>Bütün katmanların ebeveyni (sarsıntı bunu oynatır).</summary>
        protected RectTransform Govde => _govde;

        protected KurtarmaKatmanlari Katmanlar { get; private set; }

        protected UiTema Tema { get; private set; }

        /// <summary>Kralın yardım çağrısındaki balon.</summary>
        protected KonusmaBalonu Balon { get; private set; }

        /// <summary>Kart önizlemesinde ses çalınmaz.</summary>
        protected bool Sesli { get; private set; } = true;

        /// <summary>Kral yardım istedi, ürktü ya da kurtuldu; ekran sesi ve duyuruyu bundan çalar.</summary>
        public event Action<KralHali> KralSeslendi;

        // ------------------------------------------------------------------ Sahnenin dolduracağı parçalar

        /// <summary>Kralın durduğu yer (sahnenin ortasından).</summary>
        protected abstract float KralX { get; }

        /// <summary>Tehlikenin krala göre yönü (x sağ, y yukarı): tedirgin bakışlar buraya kaçar.</summary>
        protected abstract Vector2 TehlikeninYonu { get; }

        public abstract float KazanmaSuresi { get; }

        public abstract float KaybetmeSuresi { get; }

        /// <summary>Kazanma gösterisinde kralın kurtulduğu an: kurdele, konfeti ve kutlama sesi o an gelir.</summary>
        public abstract float KurtulmaAni { get; }

        /// <summary>Giriş, ekranı açan perde çekildikten sonra başlar.</summary>
        private const float PerdePayi = 0.4f;

        /// <summary>Girişte yardım balonu, "Kralı kurtar!" kurdelesi çekilirken açılır.</summary>
        private const float BalonAni = 0.5f;

        /// <summary>Tehlike göstergesinde kayan simge; yoksa null.</summary>
        public abstract Sprite TehlikeSimgesi { get; }

        /// <summary>Sahnenin sürekli ortam sesi (akan su, motor); her karede okunur. Adı null ise ses yoktur.</summary>
        public virtual (string ad, float hacim, float perde) OrtamSesi => (null, 0f, 1f);

        /// <summary>Sahnenin ekranda görünen yüksekliği, sahne birimi (yukarıdan gelen tehlike buna göre başlar).</summary>
        public float GorunenBoy { get; set; } = 900f;

        /// <summary>Tahtanın arkasındaki karartmanın rengi (sahneyle uyumlu).</summary>
        public virtual Color ZeminRengi => new Color(0.08f, 0.03f, 0.12f, 0.6f);

        /// <summary>
        /// Katmanları <see cref="Govde"/> altına arkadan öne kurar; kralı <see cref="KraliKur"/> ile sırasına koyar.
        /// </summary>
        protected abstract void Olustur();

        /// <summary>Bir karelik resim: <see cref="D"/>, <see cref="P"/> ve <see cref="Evre"/>'ye göre katmanları yerleştirir.</summary>
        protected abstract void Ciz(float dt);

        /// <summary>
        /// Kurtuluşun bir üçte biri tamamlandı (1–3). Tek hamlede birden çok aşama geçildiyse her biri için çağrılır;
        /// yalnız <paramref name="son"/> olanda gösteri yapılır, ötekiler yerine oturur.
        /// </summary>
        protected abstract void AsamaGecti(int asama, bool son);

        /// <summary>Bir hedef öğesi sahneye indi.</summary>
        protected virtual void HedefKondu()
        {
        }

        /// <summary>Tehlike geri itildi; <paramref name="guc"/>: eşleşme 0,5, özel taş 1.</summary>
        protected virtual void GeriItildi(float guc)
        {
        }

        /// <summary>Son gösterisi başladı.</summary>
        protected virtual void SonBasladi(bool kazandi)
        {
        }

        /// <summary>Uçan hedef öğesinin ineceği yer.</summary>
        public abstract RectTransform UcusHedefi { get; }

        /// <summary>Tahtadan sahneye uçan görsel; null ise hedefin kendi simgesi uçar.</summary>
        public virtual Sprite UcanGorsel => null;

        /// <summary>Kaygı bandında kralın sırayla yaptıkları.</summary>
        protected virtual (KralHali hal, float sure)[] Hareketler(int bant)
        {
            switch (bant)
            {
                case 0: return Tedirgin;
                case 1: return Panikte;
                default: return Dehsette;
            }
        }

        private static readonly (KralHali, float)[] Tedirgin =
        {
            (KralHali.Imdat, 2.6f), (KralHali.Endise, 3.4f), (KralHali.Cirpinma, 1.6f), (KralHali.Endise, 2.8f),
        };

        private static readonly (KralHali, float)[] Panikte =
        {
            (KralHali.Panik, 2.2f), (KralHali.Imdat, 2.4f), (KralHali.Cirpinma, 1.8f),
        };

        private static readonly (KralHali, float)[] Dehsette =
        {
            (KralHali.Korku, 1.5f), (KralHali.Imdat, 1.6f), (KralHali.Panik, 1.6f),
        };

        // ------------------------------------------------------------------ Kurulum

        /// <summary>
        /// Adı verilen sahneyi alanın altına, ortalı kurar. Bilinmeyen ad (yeni içerik, eski uygulama) ilk sahneyle
        /// oynanır.
        /// </summary>
        public static KurtarmaSahnesi Kur(RectTransform alan, UiTema tema, string sahne)
        {
            var kok = UiAraclari.Ac("Sahne", alan);
            kok.anchorMin = kok.anchorMax = kok.pivot = new Vector2(0.5f, 0f);
            kok.sizeDelta = new Vector2(En, Boy);
            kok.anchoredPosition = Vector2.zero;
            var s = Ekle(kok.gameObject, ref sahne);
            s.Tema = tema;
            s.Katmanlar = new KurtarmaKatmanlari(sahne, tema);
            s._govde = UiAraclari.Ac("Govde", kok);
            s._govde.pivot = new Vector2(0.5f, 0f);
            s._govde.offsetMin = s._govde.offsetMax = Vector2.zero;
            s.Olustur();
            s.Balon = KonusmaBalonu.Kur(s._govde, tema, s.BalonSolda);
            s.Guncelle(0f);
            return s;
        }

        private static KurtarmaSahnesi Ekle(GameObject nesne, ref string sahne)
        {
            switch (sahne)
            {
                case KurtarmaSahneleri.Yumak: return nesne.AddComponent<YumakSahnesi>();
                case KurtarmaSahneleri.Darphane: return nesne.AddComponent<DarphaneSahnesi>();
                case KurtarmaSahneleri.Bal: return nesne.AddComponent<BalSahnesi>();
                case KurtarmaSahneleri.Pelikan: return nesne.AddComponent<PelikanSahnesi>();
                default:
                    sahne = KurtarmaSahneleri.Zindan;
                    return nesne.AddComponent<ZindanSahnesi>();
            }
        }

        /// <summary>Kralı o anki katman sırasına koyar.</summary>
        protected void KraliKur()
        {
            KralAlani = UiAraclari.Ac("Kral", _govde);
            KralAlani.anchorMin = KralAlani.anchorMax = new Vector2(0.5f, 0f);
            KralAlani.pivot = new Vector2(0.5f, KralTabanPayi / KralKaresi);
            KralAlani.sizeDelta = new Vector2(KralKaresi, KralKaresi);
            KralAlani.anchoredPosition = new Vector2(KralX, Ayak);
            Kral = KralKarakteri.Kur(KralAlani, Tema);
            if (Kral != null)
            {
                Kral.TehlikeYonu = TehlikeninYonu;
                Kral.Sifirla(KralHali.Endise);
            }
        }

        /// <summary>Kralın yardım balonunda gösterilecek hedef.</summary>
        public void HedefiGoster(Sprite sprite, Color renk) => Balon.Icerik(sprite, renk);

        /// <summary>Bölüm başladı: giriş gösterisi. Tekrar denemede kısadır.</summary>
        public void GirisiBaslat(bool kisa)
        {
            GirisSuresi = kisa ? 1.2f : 2.8f;
            EvreyeGec(SahneEvresi.Giris);
            EvreZamani = -PerdePayi;
        }

        /// <summary>Girişi bitirir (oyuncu dokundu ya da oynadı).</summary>
        public void GirisiBitir()
        {
            if (Evre == SahneEvresi.Giris)
            {
                EvreyeGec(SahneEvresi.Oyun);
            }
        }

        /// <summary>Bölüm kartındaki sessiz canlı görünüm.</summary>
        public void OnizlemeyeGec()
        {
            Sesli = false;
            EvreyeGec(SahneEvresi.Onizleme);
        }

        /// <summary>Kazanma ya da kaybetme gösterisini başlatır.</summary>
        public void SonuBaslat(bool kazandi)
        {
            if (Evre == SahneEvresi.Kazanma || Evre == SahneEvresi.Kaybetme)
            {
                return;
            }

            Balon.Gizle();
            if (kazandi)
            {
                KurtulusuAyarla(1f);
            }
            else
            {
                _hedefD = _d = 1f;
            }

            EvreyeGec(kazandi ? SahneEvresi.Kazanma : SahneEvresi.Kaybetme);
            SonBasladi(kazandi);
        }

        /// <summary>
        /// Son gösterisini bitirir (oyuncu dokundu): sonraki karede kalan bütün adımlar sırayla ve sessizce işlenir,
        /// sahne gösterinin son halinde kalır.
        /// </summary>
        public void SonuAtla()
        {
            if (Evre == SahneEvresi.Kazanma || Evre == SahneEvresi.Kaybetme)
            {
                _atla = true;
                Sesli = false;
            }
        }

        private bool _atla;

        private void EvreyeGec(SahneEvresi evre)
        {
            Evre = evre;
            EvreZamani = 0f;
            _oncekiEvreZamani = -1f;
            _hareket = -1;
            _hareketKalan = 0f;
            _balonBekliyor = false;
        }

        // ------------------------------------------------------------------ Dışarıdan gelenler

        /// <summary>Tehlikenin yeni değeri (oturumdan); resim ona akarak gider.</summary>
        public void TehlikeyiAyarla(float d)
        {
            if (Evre == SahneEvresi.Giris || Evre == SahneEvresi.Oyun)
            {
                _hedefD = Mathf.Clamp01(d);
            }
        }

        /// <summary>Kurtuluş payı arttı (hedef öğesi yerine indi); azalmaz.</summary>
        public void KurtulusuAyarla(float p)
        {
            if (p <= _p)
            {
                return;
            }

            _p = Mathf.Min(1f, p);
            int yeni = _p >= 0.999f ? 3 : _p >= 0.666f ? 2 : _p >= 0.333f ? 1 : 0;
            while (_asama < yeni)
            {
                _asama++;
                bool son = _asama == yeni;
                AsamaGecti(_asama, son);
                if (son && _asama < 3 && Kral != null)
                {
                    // Rahatlar ama henüz kurtulmadı.
                    Kral.Tepki(KralHali.Sevinc, 1.2f);
                }
            }
        }

        /// <summary>Uçan hedef öğesi yerine indi.</summary>
        public void HedefIndi() => HedefKondu();

        /// <summary>Tahtada eşleşme ya da özel taş patladı: tehlike irkilir.</summary>
        public void Itil(float guc)
        {
            _tepmeHam = Mathf.Min(1f, _tepmeHam + guc);
            GeriItildi(guc);
        }

        /// <summary>Sahneyi sarsar; <paramref name="guc"/> tuval birimidir.</summary>
        protected void Sars(float guc) => _sarsinti = Mathf.Max(_sarsinti, guc);

        // ------------------------------------------------------------------ Kare

        /// <summary>Sahneyi <paramref name="dt"/> saniye ilerletir.</summary>
        public void Guncelle(float dt)
        {
            Zaman += dt;
            _oncekiEvreZamani = dt > 0f ? EvreZamani : _oncekiEvreZamani;
            EvreZamani += dt;
            if (_atla)
            {
                _atla = false;
                EvreZamani = Mathf.Max(EvreZamani, 60f);
            }

            // İtilme bir iki karede yükselir, sonra söner: tehlike tek karede sıçramaz.
            _tepmeHam *= Mathf.Exp(-dt * 4.5f);
            Tepme = Mathf.Lerp(Tepme, _tepmeHam, 1f - Mathf.Exp(-dt * 30f));

            if (Evre == SahneEvresi.Giris && EvreZamani >= GirisSuresi)
            {
                EvreyeGec(SahneEvresi.Oyun);
            }
            else if (Evre == SahneEvresi.Onizleme)
            {
                _onizlemeSaati += dt;
                _hedefD = 0.30f - (0.24f * Mathf.Cos(_onizlemeSaati * 0.55f));
            }

            TehlikeyiYurut(dt);
            if (Kral != null)
            {
                KraliYonet(dt);
            }

            Ciz(dt);
            if (Balon != null)
            {
                Balon.Yerlestir(BalonYeri, dt);
            }

            Sarsil(dt);
        }

        private void TehlikeyiYurut(float dt)
        {
            if (_hedefD > _d)
            {
                // Oturumun değeri zaten sürekli artar; bir animasyondan sonra kalan fark yumuşakça kapanır.
                _d = Mathf.MoveTowards(_d, _hedefD, dt * Mathf.Max(0.12f, (_hedefD - _d) * 5f));
            }
            else
            {
                _d = Mathf.Lerp(_d, _hedefD, 1f - Mathf.Exp(-dt * 6.5f));
            }
        }

        private void Sarsil(float dt)
        {
            _sarsinti *= Mathf.Exp(-dt * 6f);
            if (_sarsinti < 0.3f)
            {
                _sarsinti = 0f;
                _govde.anchoredPosition = Vector2.zero;
                return;
            }

            // Aşağı doğru oynar: alt kenarda boşluk açılmaz (üst ve yanlarda çizim zaten taşar).
            float x = Mathf.Sin(Zaman * 61f) * _sarsinti;
            float y = -Mathf.Abs(Mathf.Sin(Zaman * 47f)) * _sarsinti;
            _govde.anchoredPosition = new Vector2(x, y);
        }

        /// <summary>Evre saati bu karede <paramref name="t"/> anını geçti mi (tek seferlik işler için)?</summary>
        protected bool Gecti(float t) => _oncekiEvreZamani < t && EvreZamani >= t;

        /// <summary>Evre saatinin [bas, bas + sure] aralığındaki payı, 0–1.</summary>
        protected float Pay(float bas, float sure) => Mathf.Clamp01((EvreZamani - bas) / sure);

        protected void Ses(string ad, float perde = 1f, float hacim = 1f)
        {
            if (Sesli)
            {
                Sesler.Cal(ad, perde, hacim);
            }
        }

        // ------------------------------------------------------------------ Kral

        /// <summary>Tehlike sağdan geliyorsa balon solda açılır, tehlikeyi örtmez.</summary>
        protected virtual bool BalonSolda => false;

        /// <summary>Balonun ucunun kralın ayaklarına göre yeri.</summary>
        protected virtual Vector2 BalonUcu => new Vector2(BalonSolda ? -118f : 118f, 372f);

        private Vector2 BalonYeri => (KralAlani != null ? KralAlani.anchoredPosition : new Vector2(KralX, Ayak)) + BalonUcu;

        /// <summary>Oyun sürerken kralın hâli: kaygı bandının hareketleri sırayla döner.</summary>
        protected virtual void KraliYonet(float dt)
        {
            Kral.Zorlanma = _d;
            bool son = Evre == SahneEvresi.Kazanma || Evre == SahneEvresi.Kaybetme;
            Kral.Bagli = son ? 0f : 0.82f - (0.35f * _p);
            if (son)
            {
                return;
            }

            if (_balonBekliyor && (Evre != SahneEvresi.Giris || EvreZamani > GirisSuresi * BalonAni))
            {
                _balonBekliyor = false;
                Balon.Goster(Mathf.Max(1.2f, _hareketKalan - 0.15f));
            }

            BandiSec();
            _hareketKalan -= dt;
            if (_hareketKalan > 0f)
            {
                return;
            }

            var sira = Hareketler(_bant);
            _hareket = (_hareket + 1) % sira.Length;
            _hareketKalan = sira[_hareket].sure;
            var hal = sira[_hareket].hal;
            Kral.TemelHal = hal;
            _balonBekliyor = hal == KralHali.Imdat;

            if (Sesli)
            {
                KralSeslendi?.Invoke(hal);
            }
        }

        private void BandiSec()
        {
            int yeni = _bant;
            if (_bant < BantSiniri.Length && _d > BantSiniri[_bant] + BantPayi)
            {
                yeni = _bant + 1;
            }
            else if (_bant > 0 && _d < BantSiniri[_bant - 1] - BantPayi)
            {
                yeni = _bant - 1;
            }

            if (yeni != _bant)
            {
                _bant = yeni;
                _hareket = -1;
                _hareketKalan = 0f;
            }
        }

        /// <summary>Son gösterilerinde krala hâl verir ve sesini duyurur.</summary>
        protected void KralaHal(KralHali hal)
        {
            if (Kral != null)
            {
                Kral.Sifirla(hal);
            }

            if (Sesli)
            {
                KralSeslendi?.Invoke(hal);
            }
        }

        // ------------------------------------------------------------------ Eğriler ve küçük yardımcılar

        /// <summary>Yumuşak başlayıp yumuşak biten 0–1.</summary>
        protected static float Yumusat(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - (2f * t));
        }

        /// <summary>Hedefi biraz aşıp yerine oturan 0–1.</summary>
        protected static float Yaylan(float t, float asma = 1.7f)
        {
            float o = Mathf.Clamp01(t) - 1f;
            return 1f + ((asma + 1f) * o * o * o) + (asma * o * o);
        }

        /// <summary>Yere düşüp seken 0–1.</summary>
        protected static float Sek(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < 0.3636f)
            {
                return 7.5625f * t * t;
            }

            if (t < 0.7273f)
            {
                t -= 0.5455f;
                return (7.5625f * t * t) + 0.75f;
            }

            if (t < 0.9091f)
            {
                t -= 0.8182f;
                return (7.5625f * t * t) + 0.9375f;
            }

            t -= 0.9545f;
            return (7.5625f * t * t) + 0.984375f;
        }

        protected static void Saydamlik(Graphic resim, float a)
        {
            var renk = resim.color;
            if (!Mathf.Approximately(renk.a, a))
            {
                renk.a = a;
                resim.color = renk;
            }
        }

        /// <summary>Çizimi olmayan bir nokta (uçuş hedefi, asılma yeri).</summary>
        protected RectTransform Nokta(string ad, Vector2 yer)
        {
            var nokta = UiAraclari.Ac(ad, _govde);
            nokta.anchorMin = nokta.anchorMax = new Vector2(0.5f, 0f);
            nokta.sizeDelta = Vector2.zero;
            nokta.anchoredPosition = yer;
            return nokta;
        }

        protected SahneParcaciklari Parcaciklar(string ad, Sprite sprite, int kapasite) =>
            SahneParcaciklari.Kur(_govde, ad, sprite, kapasite);

        /// <summary>Verilen yerde (sahne koordinatı) bir resim.</summary>
        protected Image Resim(string ad, Sprite sprite, Vector2 yer, Vector2 boy, RectTransform ebeveyn = null)
        {
            var alan = UiAraclari.Ac(ad, ebeveyn != null ? ebeveyn : _govde);
            alan.anchorMin = alan.anchorMax = new Vector2(0.5f, 0f);
            alan.sizeDelta = boy;
            alan.anchoredPosition = yer;
            var resim = alan.gameObject.AddComponent<Image>();
            resim.sprite = sprite;
            resim.enabled = sprite != null;
            resim.raycastTarget = false;
            return resim;
        }

        /// <summary>
        /// Birlikte kıpırdayan katmanların boş ebeveyni; <paramref name="yer"/> dinlenme noktası ve dönme eksenidir.
        /// Boyu sıfırdır: çocuğun yeri <paramref name="yer"/>'e göre ölçülür.
        /// </summary>
        protected RectTransform Grup(string ad, Vector2 yer) => Nokta(ad, yer);

        /// <summary>Katmanı, sahnedeki yerini koruyarak bir gruba kurar.</summary>
        protected Image Parca(RectTransform grup, Vector2 grupYeri, string ad, Vector2? eksen = null)
        {
            var resim = Katmanlar.Kur(grup, ad, eksen);
            resim.rectTransform.anchoredPosition -= grupYeri;
            return resim;
        }

        /// <summary>Sesi en erken <paramref name="aralik"/> saniyede bir çalar: arka arkaya itmelerde üst üste binmez.</summary>
        protected void SeyrekSes(ref float sonrakiAn, string ad, float aralik, float perde = 1f, float hacim = 1f)
        {
            if (Zaman >= sonrakiAn)
            {
                sonrakiAn = Zaman + aralik;
                Ses(ad, perde, hacim);
            }
        }
    }
}
