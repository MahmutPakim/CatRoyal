using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Bal Tuzağı (hedef: bal). D: arı sürüsü kovandan kralın yanına gelir; bulutken ok olur, dibine gelince kıpırdanır.
    /// P: temizlenen bal kovana döner; kralın üstündeki bal göğüsten ayağa doğru erir. Kurtuluşta arılar kalp olup
    /// papatya getirir; kayıpta kralın üstüne sakal ve çizgili yelek gibi konarlar (iğnesizdirler).
    /// </summary>
    public sealed class BalSahnesi : KurtarmaSahnesi
    {
        private const int BalSayisi = 3;

        /// <summary>Sürünün ucu tehlike 1 iken kralın sağ yanındadır.</summary>
        private static readonly Vector2 Yanasma = new Vector2(178f, 380f);

        private sealed class Bal
        {
            public Image Resim;
            public Vector2 Yer;
            public float Kopma = -1f, Vurgu, Erime, ErimeBasi;
        }

        private readonly Bal[] _ballar = new Bal[BalSayisi];
        private AriSurusu _suru;
        private Image _kovan, _isik, _papatya, _birikinti;
        private Vector2 _kovanYeri, _kapi;
        private RectTransform _hedef;
        private SahneParcaciklari _damla, _pul, _toz;
        private float _kovanVurgu, _damlaBirikimi, _tozBirikimi, _kacisAni, _unlem;
        private int _oncekiBant;
        private float _golcuk = 1f;

        protected override float KralX => -110f;

        protected override Vector2 TehlikeninYonu => new Vector2(1f, 0.55f);

        protected override bool BalonSolda => true;

        public override float KazanmaSuresi => 4.3f;

        public override float KaybetmeSuresi => 3.4f;

        public override float KurtulmaAni => 1.35f;

        public override Sprite TehlikeSimgesi => Tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/simge_ari");

        public override Sprite UcanGorsel => Katmanlar.Gorsel("damla");

        public override RectTransform UcusHedefi => _hedef;

        public override Color ZeminRengi => new Color(0.16f, 0.09f, 0.03f, 0.58f);

        public override (string ad, float hacim, float perde) OrtamSesi =>
            ("ari_vizilti", Evre == SahneEvresi.Kazanma ? 0.16f : Mathf.Lerp(0.14f, 0.5f, D), 0.95f + (0.25f * D) + (0.4f * Tepme));

        // ------------------------------------------------------------------ Kurulum

        protected override void Olustur()
        {
            Katmanlar.Kur(Govde, "arka");
            _isik = Resim("KovanIsigi", SunumDokulari.YumusakNokta, Vector2.zero, new Vector2(420f, 420f));
            _isik.color = new Color(1f, 0.84f, 0.35f, 0f);
            _kovan = Katmanlar.Kur(Govde, "kovan", new Vector2(0.5f, 0.98f));
            _kovanYeri = _kovan.rectTransform.anchoredPosition;
            var kovan = Katmanlar.Yer("kovan");
            _kapi = new Vector2(kovan.center.x + 12f, kovan.yMin + (kovan.height * 0.34f));
            _isik.rectTransform.anchoredPosition = _kapi;

            Katmanlar.Kur(Govde, "kup");
            _birikinti = Katmanlar.Kur(Govde, "bal_birikinti", new Vector2(0.5f, 0.3f));
            KraliKur();
            string[] ad = { "bal_gogus", "bal_bel", "bal_ayak" };
            for (int i = BalSayisi - 1; i >= 0; i--)
            {
                var resim = Katmanlar.Kur(Govde, ad[i], new Vector2(0.5f, i == 2 ? 0.1f : 0.9f));
                _ballar[i] = new Bal { Resim = resim, Yer = resim.rectTransform.anchoredPosition };
            }

            Katmanlar.Kur(Govde, "kasik");
            _damla = Parcaciklar("Damlalar", Katmanlar.Gorsel("damla"), 60);
            _toz = Parcaciklar("Polen", SunumDokulari.YumusakNokta, 50);
            _suru = AriSurusu.Kur(Govde, Katmanlar.Gorsel("ari"), Katmanlar.Gorsel("ari_kanat"), _kapi);
            _papatya = Katmanlar.Kur(Govde, "papatya");
            _papatya.gameObject.SetActive(false);
            _pul = Parcaciklar("Pullar", SunumDokulari.YumusakNokta, 70);
            Katmanlar.Kur(Govde, "on");
            _hedef = Nokta("KovanHedefi", _kapi);
        }

        // ------------------------------------------------------------------ Olaylar

        protected override void HedefKondu()
        {
            // Kovan balını geri alır; kralın üstünden de bir damla kopup ona uçar.
            _kovanVurgu = 1f;
            var bal = _ballar[Mathf.Min(Asama, BalSayisi - 1)];
            bal.Vurgu = 1f;
            _pul.At(
                new ParcacikAtisi
                {
                    Konum = _kapi, Yayilma = new Vector2(22f, 22f), Aci = 90f, AciYayilma = 180f, Hiz = 180f, HizYayilma = 80f, Omur = 0.45f,
                    OmurYayilma = 0.12f, Boy = 26f, BoyYayilma = 9f, Yercekimi = 160f, Direnc = 2f, SonBoy = 0.2f,
                    Renk = new Color(1f, 0.94f, 0.55f), SonRenk = new Color(1f, 0.7f, 0.15f, 0f),
                }, 6);

            const float Sure = 0.62f;
            const float Agirlik = 900f;
            var bas = bal.Yer + new Vector2(Random.Range(-60f, 100f), -30f);
            var hiz = (_kapi - bas + new Vector2(0f, 0.5f * Agirlik * Sure * Sure)) / Sure;
            _damla.At(
                new ParcacikAtisi
                {
                    Konum = bas, Aci = Mathf.Atan2(hiz.y, hiz.x) * Mathf.Rad2Deg, Hiz = hiz.magnitude, Omur = Sure, Boy = 42f, Yercekimi = Agirlik,
                    SonBoy = 0.55f, YoneBak = true, Renk = Color.white, SonRenk = Color.white,
                }, 1);
            Ses("bal_damla", 1f + (0.1f * Asama) + Random.Range(-0.05f, 0.05f), 0.55f);
        }

        protected override void AsamaGecti(int asama, bool son)
        {
            var bal = _ballar[asama - 1];
            bal.Kopma = 0f;
            bal.ErimeBasi = bal.Erime;
            if (son)
            {
                Sars(5f);
                Ses("bal_kopma", 1f, 0.95f);
                Dok(bal.Yer, 14);
            }
        }

        private void Dok(Vector2 yer, int adet)
        {
            _damla.At(
                new ParcacikAtisi
                {
                    Konum = yer, Yayilma = new Vector2(120f, 26f), Aci = 90f, AciYayilma = 62f, Hiz = 260f, HizYayilma = 120f, Omur = 0.85f,
                    OmurYayilma = 0.2f, Boy = 30f, BoyYayilma = 11f, Yercekimi = 1150f, SonBoy = 0.7f, YoneBak = true, Taban = 96f, Renk = Color.white,
                    SonRenk = Color.white,
                }, adet);
        }

        protected override void GeriItildi(float guc)
        {
            _suru.Dagit(new Vector2(KralX, 330f), 620f * guc);
            SeyrekSes(ref _kacisAni, "ari_kacis", 0.35f, Random.Range(0.94f, 1.08f), 0.35f + (0.35f * guc));
        }

        // ------------------------------------------------------------------ Çizim

        protected override void Ciz(float dt)
        {
            KovaniCiz(dt);
            BallariCiz(dt);
            switch (Evre)
            {
                case SahneEvresi.Kazanma:
                    KazanmayiCiz(dt);
                    break;
                case SahneEvresi.Kaybetme:
                    KaybetmeyiCiz(dt);
                    break;
                default:
                    SuruyuYonet(dt);
                    KralAlani.anchoredPosition = new Vector2(KralX, Ayak);
                    break;
            }

            _suru.Ilerlet(dt);
            Havalandir(dt);
            _damla.Ilerlet(dt);
            _toz.Ilerlet(dt);
            _pul.Ilerlet(dt);
        }

        private void SuruyuYonet(float dt)
        {
            if (Evre == SahneEvresi.Giris && EvreZamani < 1.5f)
            {
                // Kovandan fırlayıp "orada!" diye ünlem olurlar.
                bool cikti = EvreZamani > 0.35f;
                _suru.Sekil = cikti ? SuruSekli.Unlem : SuruSekli.Bulut;
                _suru.Olcek = cikti ? 140f : 12f;
                _suru.Merkez = cikti ? new Vector2(190f, 600f) : _kapi;
                _suru.Aci = 0f;
                if (Gecti(0.35f))
                {
                    _kovanVurgu = 1f;
                    Ses("ari_kacis", 1.25f, 0.7f);
                }

                return;
            }

            if (Bant > _oncekiBant && Evre == SahneEvresi.Oyun)
            {
                _unlem = 0.7f;
            }

            _oncekiBant = Bant;
            _unlem = Mathf.Max(0f, _unlem - dt);
            float y = Yakinlik;
            var uzak = new Vector2(232f, 606f);

            // Yol kovandan sarkıp kralın başının hizasına iner; süzülürken dalgalanır.
            var merkez = Vector2.Lerp(uzak, Yanasma, y) + new Vector2(0f, 46f * Mathf.Sin(y * Mathf.PI));
            merkez += new Vector2(Mathf.Sin(Zaman * 1.3f) * 9f, Mathf.Sin(Zaman * 1.9f) * 8f);
            merkez += new Vector2(64f, 34f) * Tepme;

            // Dibine gelince saplanır gibi ileri geri yapar.
            merkez.x -= Bant == 2 ? 16f * Mathf.Max(0f, Mathf.Sin(Zaman * 7f)) : 0f;
            _suru.Sekil = _unlem > 0f ? SuruSekli.Unlem : D < 0.16f ? SuruSekli.Bulut : SuruSekli.Ok;
            _suru.Olcek = Mathf.Lerp(112f, 142f, D);
            _suru.Aci = _suru.Sekil == SuruSekli.Ok ? Mathf.Lerp(34f, 4f, y) : 0f;
            _suru.Cekim = Mathf.Lerp(22f, 40f, D) * (1f - (0.8f * Tepme));
            _suru.Merkez = merkez;
        }

        private void KovaniCiz(float dt)
        {
            _kovanVurgu = Mathf.MoveTowards(_kovanVurgu, 0f, dt / 0.42f);
            float v = Mathf.Sin(_kovanVurgu * Mathf.PI);
            var alan = _kovan.rectTransform;
            alan.anchoredPosition = _kovanYeri;
            alan.localRotation = Quaternion.Euler(0f, 0f, (Mathf.Sin(Zaman * 1.5f) * 2.2f) + (6f * _kovanVurgu * Mathf.Sin(_kovanVurgu * 26f)));
            alan.localScale = new Vector3(1f + (0.07f * v), 1f - (0.05f * v), 1f);
            Saydamlik(_isik, 0.18f + (0.35f * P) + (0.35f * v));
        }

        private void BallariCiz(float dt)
        {

            // Bal kovana döndükçe gölcük de çekilir; kral kurtulunca küçücük kalır.
            float hedefBoy = Evre == SahneEvresi.Kazanma ? Mathf.Lerp(0.78f, 0.46f, Yumusat(Pay(0.4f, 1f))) : Mathf.Lerp(1f, 0.78f, P);
            _golcuk = Mathf.Lerp(_golcuk, hedefBoy, 1f - Mathf.Exp(-dt * 4f));
            _birikinti.rectTransform.localScale = new Vector3(
                _golcuk * (1f + (0.012f * Mathf.Sin(Zaman * 1.8f))), Mathf.Lerp(0.6f, 1f, _golcuk) * (1f + (0.02f * Mathf.Sin((Zaman * 1.8f) + 1f))), 1f);
            for (int i = 0; i < BalSayisi; i++)
            {
                var bal = _ballar[i];
                var alan = bal.Resim.rectTransform;
                bal.Vurgu = Mathf.MoveTowards(bal.Vurgu, 0f, dt / 0.4f);
                float hedef = Mathf.Clamp01((P * BalSayisi) - i);
                bal.Erime = Mathf.Lerp(bal.Erime, hedef, 1f - Mathf.Exp(-dt * 6f));
                float jole = Mathf.Sin((Zaman * 4.4f) + i) * 0.014f;
                float v = 0.09f * Mathf.Sin(bal.Vurgu * 18f) * bal.Vurgu;
                if (bal.Kopma < 0f)
                {
                    // Eridikçe incelir ve kayar; kral asıldıkça jöle gibi salınır.
                    alan.localScale = new Vector3(1f - (0.10f * bal.Erime) + jole + v, 1f - (0.34f * bal.Erime) - jole - v, 1f);
                    alan.anchoredPosition = bal.Yer + new Vector2(Mathf.Sin(Zaman * 4.4f) * 2.5f, i == 2 ? 0f : -10f * bal.Erime);
                    continue;
                }

                if (!bal.Resim.enabled)
                {
                    continue;
                }

                bal.Kopma += dt;
                float t = Mathf.Clamp01(bal.Kopma / 0.55f);
                float g = t * t;
                float bas = bal.ErimeBasi;
                alan.localScale = new Vector3(Mathf.Lerp(1f - (0.10f * bas), 1.25f, g), Mathf.Lerp(1f - (0.34f * bas), 0.12f, g), 1f);
                float y0 = bal.Yer.y - (i == 2 ? 0f : 10f * bas);
                alan.anchoredPosition = new Vector2(bal.Yer.x, Mathf.Lerp(y0, 118f, g));
                Saydamlik(bal.Resim, 1f - Mathf.Clamp01((t - 0.6f) / 0.4f));
                bal.Resim.enabled = t < 1f;
            }
        }

        /// <summary>Kralın üstünden damlayan bal ve havada süzülen polen.</summary>
        private void Havalandir(float dt)
        {
            _damlaBirikimi += dt * 1.7f;
            if (_damlaBirikimi >= 1f && Asama < BalSayisi)
            {
                _damlaBirikimi = 0f;
                var bal = _ballar[Asama];
                _damla.At(
                    new ParcacikAtisi
                    {
                        Konum = new Vector2(bal.Yer.x, bal.Yer.y - 70f), Yayilma = new Vector2(120f, 8f), Aci = 270f, Hiz = 20f, Omur = 0.9f, Boy = 22f,
                        BoyYayilma = 6f, Yercekimi = 520f, SonBoy = 0.9f, YoneBak = true, Taban = 104f, Renk = Color.white, SonRenk = Color.white,
                    }, 1);
            }

            _tozBirikimi += dt * 5f;
            while (_tozBirikimi >= 1f)
            {
                _tozBirikimi -= 1f;
                _toz.At(
                    new ParcacikAtisi
                    {
                        Konum = new Vector2(Random.Range(-640f, 640f), Random.Range(140f, 760f)), Aci = 30f, AciYayilma = 60f, Hiz = 26f, HizYayilma = 12f,
                        Omur = 3.4f, OmurYayilma = 1f, Boy = 12f, BoyYayilma = 5f, SonBoy = 1f, Renk = new Color(1f, 0.98f, 0.75f, 0.75f),
                        SonRenk = new Color(1f, 0.95f, 0.7f, 0f),
                    }, 1);
            }
        }

        // ------------------------------------------------------------------ Son gösterileri

        /// <summary>
        /// Son bal da kopar; kral hoplayıp gölcükten çıkar. Arılar dağılıp kocaman bir kalp olur, krala papatya getirir,
        /// en sonunda başının üstünde taç olur.
        /// </summary>
        private void KazanmayiCiz(float dt)
        {
            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Korku);
                _suru.Dagit(new Vector2(KralX, 330f), 700f);
            }

            if (Gecti(0.5f))
            {
                KralaHal(KralHali.Rahat);
            }

            if (Gecti(0.85f))
            {
                Ses("ari_sevinc", 1f, 0.95f);
            }

            if (Gecti(1.35f))
            {
                KralaHal(KralHali.Sevinc);
            }

            if (Gecti(2.55f))
            {
                Ses("ari_sevinc", 1.2f, 0.6f);
                KralaHal(KralHali.Tesekkur);
            }

            float hop = Pay(1.35f, 0.9f);
            const float SonX = 30f;
            float x = Mathf.Lerp(KralX, SonX, Yumusat(hop));
            KralAlani.anchoredPosition = new Vector2(x, Ayak + (62f * Mathf.Abs(Mathf.Sin(hop * Mathf.PI * 2f))));

            float t = EvreZamani;
            _suru.Cekim = 46f;
            _suru.Aci = 0f;
            if (t < 0.5f)
            {
                _suru.Sekil = SuruSekli.Bulut;
                _suru.Olcek = 190f;
                _suru.Merkez = new Vector2(120f, 560f);
            }
            else if (t < 2.9f)
            {
                float nabiz = 1f + (0.10f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 4.2f)), 3f));
                _suru.Sekil = SuruSekli.Kalp;
                _suru.Olcek = 150f * nabiz;
                _suru.Merkez = new Vector2(x - 236f, 548f + (8f * Mathf.Sin(t * 2f)));
            }
            else
            {
                _suru.Sekil = SuruSekli.Tac;
                _suru.Olcek = 122f;
                _suru.Merkez = new Vector2(x, 650f + (6f * Mathf.Sin(t * 3f)));
            }

            // Papatya kovandan süzülüp kralın patisine iner.
            float p = Pay(1.55f, 0.95f);
            _papatya.gameObject.SetActive(p > 0f);
            if (p > 0f)
            {
                float e = Yumusat(p);
                var el = new Vector2(x + 118f, Ayak + 300f);
                var yer = Vector2.Lerp(_kapi, el, e) + new Vector2(0f, 90f * Mathf.Sin(p * Mathf.PI));
                _papatya.rectTransform.anchoredPosition = yer;
                _papatya.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (420f * (1f - e)) + (Mathf.Sin(t * 5f) * 8f));
                float b = Yaylan(Pay(1.55f, 0.4f), 2.4f) * (1f + (0.25f * Mathf.Sin(Pay(2.45f, 0.35f) * Mathf.PI)));
                _papatya.rectTransform.localScale = new Vector3(b, b, 1f);
                if (Gecti(2.45f))
                {
                    Ses(Sesler.Toplama, 1.2f, 0.8f);
                    _pul.At(
                        new ParcacikAtisi
                        {
                            Konum = el, Yayilma = new Vector2(12f, 12f), Aci = 90f, AciYayilma = 180f, Hiz = 260f, HizYayilma = 110f, Omur = 0.7f,
                            OmurYayilma = 0.2f, Boy = 30f, BoyYayilma = 10f, Yercekimi = 240f, Direnc = 2f, SonBoy = 0.2f,
                            Renk = new Color(1f, 1f, 0.85f), SonRenk = new Color(1f, 0.8f, 0.3f, 0f),
                        }, 14);
                }
            }
        }

        /// <summary>
        /// Arılar bir anda üstüne konar: çizgili yelek ve sakal. Kral önce gıdıklanıp çırpınır, sonra sersemler; hapşırınca
        /// hepsi havalanıp geri konar.
        /// </summary>
        private void KaybetmeyiCiz(float dt)
        {
            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Korku);
                Ses("ari_kacis", 0.8f, 0.9f);
            }

            if (Gecti(0.5f))
            {
                Sars(12f);
                KralaHal(KralHali.Cirpinma);
            }

            if (Gecti(1.35f))
            {
                KralaHal(KralHali.Sersem);
            }

            if (Gecti(2.25f))
            {
                KralaHal(KralHali.Uzgun);
                _suru.Dagit(new Vector2(KralX, 200f), 900f);
                Ses("ari_kacis", 1.1f, 0.8f);
                Sars(8f);
            }

            KralAlani.anchoredPosition = new Vector2(KralX, Ayak);
            _suru.Sekil = SuruSekli.Yelek;
            _suru.Olcek = 1f;
            _suru.Aci = 0f;
            _suru.Cekim = 90f;
            _suru.Merkez = new Vector2(KralX, Ayak);
            _suru.Boy = Mathf.Lerp(62f, 58f, Pay(0f, 0.4f));
        }
    }
}
