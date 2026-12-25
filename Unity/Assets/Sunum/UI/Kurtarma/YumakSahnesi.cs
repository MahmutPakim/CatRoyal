using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Yumak Kazası (hedef: kırmızı yumak taşları). D: kurmalı süpürge soldan yaklaşır. P: toplanan yumaklar ipi yerdeki
    /// yumağa sarar; kralı sütuna bağlayan on iki ilmek yukarıdan aşağı çözülür (göğüs, bel, ayaklar). Kurtuluşta kral
    /// süpürgeye atlayıp biner; kayıpta süpürge onu ağzına yapıştırıp silkeler, tozlu ve kabarmış bırakır.
    /// </summary>
    public sealed class YumakSahnesi : KurtarmaSahnesi
    {
        private const int IlmekSayisi = 12;
        private const float CozulmeSuresi = 0.62f;

        /// <summary>Süpürgenin çizildiği yere göre kayması: uzakta, kralın dibinde ve kayıpta krala yapışınca.</summary>
        private const float Uzak = -190f;
        private const float Dibinde = 92f;
        private const float Yapisik = 176f;

        /// <summary>Süpürgenin tekerlek hizası; sallanma ve şaha kalkma eksenidir.</summary>
        private static readonly Vector2 Eksen = new Vector2(-385f, 112f);

        private const float TekerYaricapi = 51f;

        private sealed class Ilmek
        {
            public Image Resim;
            public Vector2 Yer;
            public float Zaman = -1f;
            public float Yon;
        }

        private readonly Ilmek[] _ilmekler = new Ilmek[IlmekSayisi];
        private readonly IpEgrisi[] _ipler = new IpEgrisi[2];
        private RectTransform _arkaGrup, _onGrup;
        private Image _torba, _anahtar, _teker1, _teker2, _goz1, _goz2, _bebek1, _bebek2, _biyik, _yumak;
        private RectTransform _hedef;
        private SahneParcaciklari _toz, _tuy, _pul;
        private Vector2 _yumakYeri;
        private float _kayma = Uzak, _yol, _torbaBoyu = 1f;
        private float _yumakAcisi, _yumakHizi, _yumakVurgu;
        private float _tozBirikimi, _carpmaAni, _cozulmeAni, _ipKalan;
        private int _cozulen, _ipSirasi;
        private float _tozlu;
        private float _soluk;

        protected override float KralX => 190f;

        protected override Vector2 TehlikeninYonu => new Vector2(-1f, -0.25f);

        public override float KazanmaSuresi => 4.2f;

        public override float KaybetmeSuresi => 3.3f;

        public override float KurtulmaAni => 1.3f;

        public override Sprite TehlikeSimgesi => Tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/simge_supurge");

        public override RectTransform UcusHedefi => _hedef;

        public override Color ZeminRengi => new Color(0.14f, 0.04f, 0.16f, 0.62f);

        public override (string ad, float hacim, float perde) OrtamSesi =>
            ("supurge_motor", Mathf.Lerp(0.16f, 0.52f, D), 0.92f + (0.22f * D) + (0.25f * Tepme));

        // ------------------------------------------------------------------ Kurulum

        protected override void Olustur()
        {
            Katmanlar.Kur(Govde, "arka");
            Golge("SupurgeGolgesi", new Vector2(-330f, 112f), new Vector2(520f, 70f), out _supurgeGolgesi);

            // Süpürge iki gruptur: kral kurtulunca torba ile gövdenin arasına, sırtına oturur.
            _arkaGrup = Grup("SupurgeArka", Eksen);
            _torba = Parca(_arkaGrup, Eksen, "supurge_torba", new Vector2(0.55f, 0.04f));
            KraliKur();
            _onGrup = Grup("SupurgeOn", Eksen);
            Parca(_onGrup, Eksen, "supurge");
            _anahtar = Parca(_onGrup, Eksen, "supurge_anahtar");
            _teker1 = Parca(_onGrup, Eksen, "supurge_teker");
            _teker1.rectTransform.anchoredPosition += new Vector2(-123.3f, 8.6f);
            _teker2 = Parca(_onGrup, Eksen, "supurge_teker");
            _goz2 = Parca(_onGrup, Eksen, "supurge_goz");
            _goz2.rectTransform.anchoredPosition += new Vector2(77f, 10.8f);
            _bebek2 = Bebek("Bebek2", _goz2);
            _goz1 = Parca(_onGrup, Eksen, "supurge_goz");
            _bebek1 = Bebek("Bebek1", _goz1);
            _biyik = Parca(_onGrup, Eksen, "supurge_biyik", new Vector2(0.52f, 0.72f));

            // İlmekler alttan üste çizilir: üstteki hep öndedir ve önce o çözülür.
            string[] bolge = { "ip_gogus_", "ip_bel_", "ip_ayak_" };
            for (int i = IlmekSayisi - 1; i >= 0; i--)
            {
                var resim = Katmanlar.Kur(Govde, bolge[i / 4] + ((i % 4) + 1));
                _ilmekler[i] = new Ilmek { Resim = resim, Yer = resim.rectTransform.anchoredPosition, Yon = i % 2 == 0 ? 1f : -1f };
            }

            for (int i = 0; i < _ipler.Length; i++)
            {
                _ipler[i] = IpEgrisi.Kur(Govde, "Ip" + i);
                _ipler[i].color = new Color(1f, 1f, 1f, 0f);
            }

            var yumakYeri = Katmanlar.Yer("yumak");
            _yumakYeri = yumakYeri.center;
            Golge("YumakGolgesi", new Vector2(_yumakYeri.x, yumakYeri.yMin + 8f), new Vector2(190f, 44f), out _);
            _yumak = Katmanlar.Kur(Govde, "yumak");
            _hedef = Nokta("YumakHedefi", _yumakYeri);
            _toz = Parcaciklar("Toz", SunumDokulari.YumusakNokta, 90);
            _tuy = Parcaciklar("Tuyler", SunumDokulari.YumusakNokta, 60);
            _pul = Parcaciklar("Pullar", SunumDokulari.YumusakNokta, 70);
            Katmanlar.Kur(Govde, "on");
        }

        private Image _supurgeGolgesi;

        private void Golge(string ad, Vector2 yer, Vector2 boy, out Image golge)
        {
            golge = Resim(ad, SunumDokulari.YumusakNokta, yer, boy);
            golge.color = new Color(0.12f, 0.02f, 0.14f, 0.42f);
        }

        private Image Bebek(string ad, Image goz)
        {
            var bebek = Resim(ad, SunumDokulari.GozBebegi, Vector2.zero, new Vector2(36f, 36f), goz.rectTransform);
            bebek.rectTransform.anchorMin = bebek.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            return bebek;
        }

        // ------------------------------------------------------------------ Olaylar

        protected override void HedefKondu()
        {
            // Yumak bir tur daha sarılır; bağın tamamı çekilip titrer.
            _yumakHizi = Mathf.Min(1500f, _yumakHizi + 620f);
            _yumakVurgu = 1f;
            _ipKalan = 0.4f;
            _pul.At(
                new ParcacikAtisi
                {
                    Konum = _yumakYeri, Yayilma = new Vector2(40f, 40f), Aci = 90f, AciYayilma = 180f, Hiz = 170f, HizYayilma = 80f, Omur = 0.45f,
                    OmurYayilma = 0.12f, Boy = 24f, BoyYayilma = 9f, Yercekimi = 200f, Direnc = 2f, SonBoy = 0.2f,
                    Renk = new Color(1f, 0.62f, 0.55f), SonRenk = new Color(1f, 0.25f, 0.3f, 0f),
                }, 6);
            Ses(Sesler.Tik, 1.1f + (0.12f * Asama), 0.5f);
        }

        protected override void AsamaGecti(int asama, bool son)
        {
            if (son)
            {
                Ses("ip_cozulme", 1f + (0.08f * asama), 0.9f);
            }
        }

        protected override void GeriItildi(float guc)
        {
            SeyrekSes(ref _carpmaAni, "supurge_carpma", 0.3f, Random.Range(0.94f, 1.08f), 0.32f + (0.4f * guc));
            _toz.At(
                new ParcacikAtisi
                {
                    Konum = new Vector2(Agiz.x - 40f, 128f), Yayilma = new Vector2(50f, 8f), Aci = 150f, AciYayilma = 34f, Hiz = 170f, HizYayilma = 80f,
                    Omur = 0.6f, OmurYayilma = 0.2f, Boy = 60f, BoyYayilma = 20f, Yercekimi = -30f, Direnc = 2.4f, SonBoy = 1.8f,
                    Renk = new Color(0.93f, 0.86f, 0.9f, 0.55f), SonRenk = new Color(0.9f, 0.84f, 0.9f, 0f),
                }, 5);
        }

        protected override void SonBasladi(bool kazandi)
        {
            _cozulmeAni = Zaman;
            if (!kazandi)
            {
                Ses("supurge_yakala", 1f, 1f);
            }
        }

        /// <summary>Süpürgenin ağzı (sahne koordinatı).</summary>
        private Vector2 Agiz => new Vector2(-155f + _kayma, 185f);

        // ------------------------------------------------------------------ Çizim

        protected override void Ciz(float dt)
        {
            IpleriCiz(dt);
            switch (Evre)
            {
                case SahneEvresi.Kazanma:
                    KazanmayiCiz(dt);
                    break;
                case SahneEvresi.Kaybetme:
                    KaybetmeyiCiz(dt);
                    break;
                default:
                    // Perde açılınca soldan homurdanarak girer; giriş kısa kesilirse kalan yolu hızla alır.
                    _girisKaymasi = Evre == SahneEvresi.Giris ? 330f * (1f - Yumusat(Mathf.Clamp01((EvreZamani - 0.35f) / 1.1f)))
                        : Evre == SahneEvresi.Oyun ? Mathf.Lerp(_girisKaymasi, 0f, 1f - Mathf.Exp(-dt * 8f)) : 0f;
                    Yuru(Mathf.Lerp(Uzak, Dibinde, Yakinlik) - (78f * Tepme) - _girisKaymasi);
                    break;
            }

            SupurgeyiCiz(dt);
            Emis(dt);
            _toz.Ilerlet(dt);
            _tuy.Ilerlet(dt);
            _pul.Ilerlet(dt);
            if (Kral != null)
            {
                Kral.Renk = Color.Lerp(Color.white, new Color(0.74f, 0.70f, 0.74f), _tozlu);
            }
        }

        private void Yuru(float kayma)
        {
            _yol += kayma - _kayma;
            _kayma = kayma;
        }

        private void SupurgeyiCiz(float dt)
        {
            // Motor titretir, ilerlerken burnu havalanır; itilince şaha kalkıp geri düşer.
            float motor = Mathf.Sin(Zaman * 47f) * 0.9f;
            float sallan = Mathf.Sin(Zaman * 7.4f);
            float aci = (0.9f * sallan) + (13f * Tepme) + _ekAci;
            var yer = Eksen + new Vector2(_kayma, (2.5f * Mathf.Abs(sallan)) + motor + (22f * Tepme) + _ekY);
            var donus = Quaternion.Euler(0f, 0f, aci);
            _arkaGrup.anchoredPosition = _onGrup.anchoredPosition = yer;
            _arkaGrup.localRotation = _onGrup.localRotation = donus;
            float en = 1f + (0.05f * Tepme) + _ekEsneme;
            _arkaGrup.localScale = _onGrup.localScale = new Vector3(1f / en, en, 1f);
            _supurgeGolgesi.rectTransform.anchoredPosition = new Vector2(-330f + _kayma, 110f);

            var don = Quaternion.Euler(0f, 0f, -_yol / TekerYaricapi * Mathf.Rad2Deg);
            _teker1.rectTransform.localRotation = _teker2.rectTransform.localRotation = don;

            // Kurma anahtarı kendi ekseninde döner: yandan bakınca daralıp açılır.
            _kurma += dt * Mathf.Lerp(4f, 9f, D);
            float kurma = Mathf.Cos(_kurma);
            _anahtar.rectTransform.localScale = new Vector3(Mathf.Sign(kurma) * Mathf.Max(0.12f, Mathf.Abs(kurma)), 1f, 1f);

            // Torba soluk alıp verir; yaklaştıkça iştahı artar.
            _soluk += dt * Mathf.Lerp(3.2f, 7.5f, D);
            float s = Mathf.Sin(_soluk) * (0.035f + (0.03f * D));
            _torba.rectTransform.localScale = new Vector3(_torbaBoyu * (1f + s), _torbaBoyu * (1f - (s * 0.7f)), 1f);
            _torba.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_soluk * 0.5f) * 2.5f);

            GozleriCiz(dt);
            _biyik.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Zaman * 23f) * (1.6f + (2.6f * D)));
            float hopur = 1f + (0.07f * Mathf.Sin(Zaman * 31f) * (0.4f + D));
            _biyik.rectTransform.localScale = new Vector3(hopur, 2f - hopur, 1f);
        }

        private float _ekAci, _ekY, _ekEsneme, _girisKaymasi, _kurma;
        private Vector2 _bakis = Vector2.zero;
        private float _gozBoyu = 1f;

        private void GozleriCiz(float dt)
        {
            // Gözleri kralda; itilince şaşı bakar ve bebekleri küçülür.
            var hedef = new Vector2(11f, -4f + (3f * Mathf.Sin(Zaman * 1.7f)));
            float boy = Evre == SahneEvresi.Kazanma && EvreZamani > 1.1f ? 1.18f : Mathf.Lerp(1.05f, 1.25f, D);
            float sasi = 0f;
            if (Tepme > 0.25f)
            {
                sasi = 9f * Tepme;
                boy = 0.62f;
            }

            _bakis = Vector2.Lerp(_bakis, hedef, 1f - Mathf.Exp(-dt * 9f));
            _gozBoyu = Mathf.Lerp(_gozBoyu, boy, 1f - Mathf.Exp(-dt * 14f));
            _bebek1.rectTransform.anchoredPosition = _bakis + new Vector2(sasi, -3f);
            _bebek2.rectTransform.anchoredPosition = _bakis + new Vector2(-sasi, -3f);
            _bebek1.rectTransform.localScale = _bebek2.rectTransform.localScale = Vector3.one * _gozBoyu;

            // Sevimli bir göz kırpma.
            float kirp = Mathf.Repeat(Zaman, 3.7f);
            float k = kirp < 0.16f ? Mathf.Abs((kirp / 0.08f) - 1f) : 1f;
            _bebek1.rectTransform.localScale = new Vector3(_gozBoyu, _gozBoyu * k, 1f);
            _bebek2.rectTransform.localScale = new Vector3(_gozBoyu, _gozBoyu * k, 1f);
        }

        /// <summary>Ağza çekilen toz ve yakınlaşınca kralın üstünden kopan tüyler.</summary>
        private void Emis(float dt)
        {
            if (Evre == SahneEvresi.Kazanma)
            {
                return;
            }

            _tozBirikimi += dt * Mathf.Lerp(8f, 26f, D);
            while (_tozBirikimi >= 1f)
            {
                _tozBirikimi -= 1f;
                float uzak = Random.Range(90f, 220f);
                var yer = Agiz + new Vector2(uzak, Random.Range(-62f, 70f));
                var yon = Agiz - yer;
                _toz.At(
                    new ParcacikAtisi
                    {
                        Konum = yer, Aci = Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg, Hiz = yon.magnitude / 0.42f, Omur = 0.42f, Boy = 13f, BoyYayilma = 6f,
                        SonBoy = 0.5f, YoneBak = true, Renk = new Color(1f, 0.96f, 0.9f, 0f), SonRenk = new Color(1f, 0.94f, 0.86f, 0.95f),
                    }, 1);

                if (D > 0.6f && Random.value < 0.35f)
                {
                    var kral = new Vector2(KralX - 90f, Ayak + Random.Range(60f, 260f));
                    yon = Agiz - kral;
                    _tuy.At(
                        new ParcacikAtisi
                        {
                            Konum = kral, Aci = Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg, AciYayilma = 6f, Hiz = yon.magnitude / 0.5f, Omur = 0.5f, Boy = 20f,
                            BoyYayilma = 6f, SonBoy = 0.4f, YoneBak = true, Renk = new Color(1f, 0.74f, 0.42f, 0.9f), SonRenk = new Color(1f, 0.85f, 0.6f, 0.9f),
                        }, 1);
                }
            }
        }

        // ------------------------------------------------------------------ İp

        private void IpleriCiz(float dt)
        {
            int cozulecek = P >= 0.999f ? IlmekSayisi : Mathf.Min(IlmekSayisi - 1, Mathf.FloorToInt((P * IlmekSayisi) + 0.02f));
            while (_cozulen < cozulecek && Zaman >= _cozulmeAni)
            {
                var ilmek = _ilmekler[_cozulen];
                ilmek.Zaman = 0f;
                _cozulen++;

                // Kurtulunca kalan bütün ilmekler kral sıçramadan önce gevşer.
                _cozulmeAni = Evre == SahneEvresi.Kazanma ? _cozulmeAni + 0.02f : Zaman + (cozulecek - _cozulen > 3 ? 0.045f : 0.11f);
                var ip = _ipler[_ipSirasi];
                _ipSirasi = (_ipSirasi + 1) % _ipler.Length;
                if (ip.color.a < 0.05f)
                {
                    ip.Bas = ilmek.Yer + new Vector2(150f, 0f);
                }

                _ipKalan = Mathf.Max(_ipKalan, CozulmeSuresi);
                Ses("ip_cozulme", Random.Range(1.1f, 1.3f), 0.45f);
            }

            float gergin = Mathf.Clamp01(_ipKalan / 0.4f);
            _ipKalan = Mathf.Max(0f, _ipKalan - dt);
            for (int i = 0; i < IlmekSayisi; i++)
            {
                var ilmek = _ilmekler[i];
                var alan = ilmek.Resim.rectTransform;
                if (ilmek.Zaman < 0f)
                {
                    // Kral asıldıkça ilmekler esner; yumak çekince titrer.
                    float es = Mathf.Sin((Zaman * 4.4f) + (i * 0.12f));
                    alan.anchoredPosition = ilmek.Yer + new Vector2(es * 3.2f, Mathf.Sin((Zaman * 2.1f) + (i * 0.5f)) * 1.2f)
                        + new Vector2(Mathf.Sin(Zaman * 60f) * 2.2f * gergin, 0f);
                    alan.localScale = new Vector3(1f + (0.012f * es), 1f + (0.03f * es), 1f);
                    continue;
                }

                if (!ilmek.Resim.enabled)
                {
                    continue;
                }

                // Gevşer, genişler, aşağı kayarak yumağa doğru çekilir.
                ilmek.Zaman += dt;
                float t = Mathf.Clamp01(ilmek.Zaman / CozulmeSuresi);
                float g = Yumusat(t);
                alan.localScale = new Vector3(1f + (0.22f * Mathf.Sin(t * Mathf.PI)) - (0.35f * g * g), 1f + (0.5f * Mathf.Sin(t * Mathf.PI * 0.8f)), 1f);
                alan.anchoredPosition = ilmek.Yer + new Vector2(120f * g * g, (26f * Mathf.Sin(t * Mathf.PI)) - ((ilmek.Yer.y - 130f) * g * g));
                alan.localRotation = Quaternion.Euler(0f, 0f, ilmek.Yon * 9f * Mathf.Sin(t * Mathf.PI));
                Saydamlik(ilmek.Resim, 1f - Mathf.Clamp01((t - 0.62f) / 0.38f));
                ilmek.Resim.enabled = t < 1f;
            }

            foreach (var ip in _ipler)
            {
                float a = Mathf.MoveTowards(ip.color.a, _ipKalan > 0f && _cozulen > 0 ? 1f : 0f, dt * 9f);
                ip.color = new Color(1f, 1f, 1f, a);
                ip.Son = _yumakYeri + new Vector2(-30f, 46f);
                ip.Sarkma = Mathf.Lerp(34f, 6f, gergin);
                ip.Dalga = 12f * gergin;
                ip.Bas = Vector2.Lerp(ip.Bas, new Vector2(KralX + 130f, 170f), 1f - Mathf.Exp(-dt * 3f));
                ip.Ilerlet(dt);
            }

            // Yumak sarıldıkça büyür ve yerinde döner.
            _yumakHizi = Mathf.Lerp(_yumakHizi, 0f, 1f - Mathf.Exp(-dt * 2.2f));
            _yumakAcisi -= _yumakHizi * dt;
            _yumakVurgu = Mathf.MoveTowards(_yumakVurgu, 0f, dt / 0.3f);
            float boy = Mathf.Lerp(0.72f, 1.16f, P) * (1f + (0.12f * Mathf.Sin(_yumakVurgu * Mathf.PI)));
            _yumak.rectTransform.localScale = new Vector3(boy, boy, 1f);
            _yumak.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _yumakAcisi);
            _yumak.rectTransform.anchoredPosition = _yumakYeri + new Vector2(0f, (boy - 1f) * 70f);
        }

        // ------------------------------------------------------------------ Son gösterileri

        /// <summary>
        /// Son ilmekler dökülür; süpürge saldırırken kral zıplayıp sırtına konar, kornaya basar, süpürge uysallaşıp onu
        /// salonun ortasına taşır.
        /// </summary>
        private void KazanmayiCiz(float dt)
        {
            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Korku);
            }

            if (Gecti(0.55f))
            {
                Ses("zip", 1f, 0.9f);
                KralaHal(KralHali.Sevinc);
            }

            // Süpürge hamle yapar, kral üstünden aşar.
            float saldiri = Yumusat(Pay(0.35f, 0.5f));
            float gezinti = Yumusat(Pay(1.75f, 1.9f));
            float bas0 = Mathf.Lerp(Uzak, Dibinde, Yakinlik) - (78f * Tepme) - _girisKaymasi;
            float kayma = Mathf.Lerp(Mathf.Lerp(bas0, 60f, saldiri), 330f, gezinti);
            float konma = Pay(1.1f, 0.45f);
            _ekEsneme = -0.12f * Mathf.Sin(konma * Mathf.PI * 2f) * (1f - konma);
            _ekY = 26f * Mathf.Abs(Mathf.Sin(gezinti * Mathf.PI * 3f)) * (1f - gezinti);
            _ekAci = 9f * Mathf.Sin(gezinti * Mathf.PI) * Mathf.Cos(gezinti * 7f);
            Yuru(kayma);

            var sirt = new Vector2(-352f + kayma, 262f + _ekY + (_ekEsneme * 160f));
            float ucus = Pay(0.55f, 0.55f);
            if (EvreZamani < 0.55f)
            {
                KralAlani.anchoredPosition = new Vector2(KralX, Ayak);
            }
            else if (ucus < 1f)
            {
                var bas = new Vector2(KralX, Ayak);
                var p = Vector2.Lerp(bas, sirt, ucus);
                p.y += 4f * 210f * ucus * (1f - ucus);
                KralAlani.anchoredPosition = p;
                KralAlani.localRotation = Quaternion.Euler(0f, 0f, 24f * Mathf.Sin(ucus * Mathf.PI));
            }

            if (Gecti(1.1f))
            {
                // Torbanın önüne, gövdenin arkasına oturur.
                KralAlani.SetSiblingIndex(_onGrup.GetSiblingIndex() - 1);
                KralAlani.localRotation = Quaternion.identity;
                Sars(10f);
                Ses("supurge_carpma", 0.8f, 0.8f);
                TozBulutu(new Vector2(sirt.x, 130f), 10);
            }

            if (Gecti(1.5f))
            {
                Ses("korna", 1f, 0.9f);
                KralaHal(KralHali.Selam);
            }

            if (Gecti(2.7f))
            {
                Ses("korna", 1.12f, 0.6f);
                KralaHal(KralHali.Tesekkur);
            }

            if (ucus >= 1f)
            {
                KralAlani.anchoredPosition = sirt;
                KralAlani.localRotation = _onGrup.localRotation;
                _torbaBoyu = Mathf.Lerp(_torbaBoyu, 1.12f, dt * 3f);
                _pulBirikimi += dt * 26f;
                while (_pulBirikimi >= 1f)
                {
                    // Torbadan renkli yün parçaları savrulur.
                    _pulBirikimi -= 1f;
                    _pul.At(
                        new ParcacikAtisi
                        {
                            Konum = new Vector2(-462f + kayma, 560f), Yayilma = new Vector2(20f, 10f), Aci = 105f, AciYayilma = 34f, Hiz = 420f, HizYayilma = 130f,
                            Omur = 1.2f, OmurYayilma = 0.3f, Boy = 24f, BoyYayilma = 8f, Yercekimi = 620f, Direnc = 0.6f, SonBoy = 0.7f,
                            Renk = Color.HSVToRGB(Random.value, 0.62f, 1f), SonRenk = Color.HSVToRGB(Random.value, 0.5f, 1f),
                        }, 1);
                }
            }

            _tozlu = Mathf.MoveTowards(_tozlu, 0f, dt);
        }

        private float _pulBirikimi;

        private void TozBulutu(Vector2 yer, int adet)
        {
            _toz.At(
                new ParcacikAtisi
                {
                    Konum = yer, Yayilma = new Vector2(70f, 20f), Aci = 90f, AciYayilma = 88f, Hiz = 190f, HizYayilma = 90f, Omur = 0.85f, OmurYayilma = 0.25f,
                    Boy = 74f, BoyYayilma = 26f, Yercekimi = -40f, Direnc = 2.2f, SonBoy = 1.8f, Renk = new Color(0.88f, 0.82f, 0.88f, 0.46f),
                    SonRenk = new Color(0.86f, 0.82f, 0.88f, 0f),
                }, adet);
        }

        /// <summary>
        /// Süpürge atılır, kralı ağzına yapıştırıp silkeler; "şlup" diye bırakınca kral toz içinde, tüyleri kabarmış, sersem
        /// kalır. Süpürge memnun geri çekilir.
        /// </summary>
        private void KaybetmeyiCiz(float dt)
        {
            float atil = Yumusat(Pay(0f, 0.22f));
            float birak = Yumusat(Pay(1.45f, 0.7f));
            Yuru(Mathf.Lerp(Mathf.Lerp(Dibinde, Yapisik, atil), -40f, birak));
            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Panik);
            }

            if (Gecti(0.22f))
            {
                Sars(16f);
            }

            float yapisma = Yumusat(Pay(0.12f, 0.25f)) * (1f - Yumusat(Pay(1.30f, 0.12f)));
            float titre = yapisma * Mathf.Sin(Zaman * 62f);
            _ekAci = 5f * titre;
            _torbaBoyu = 1f + (0.34f * yapisma) + (0.06f * Mathf.Sin(Zaman * 40f) * yapisma);

            if (EvreZamani > 0.2f && EvreZamani < 1.35f)
            {
                _tozBirikimi2 += dt * 34f;
                while (_tozBirikimi2 >= 1f)
                {
                    _tozBirikimi2 -= 1f;
                    TozBulutu(Agiz + new Vector2(40f, Random.Range(0f, 160f)), 1);
                }
            }

            _tozlu = Mathf.MoveTowards(_tozlu, EvreZamani > 0.3f ? 1f : 0f, dt * 1.6f);
            if (Gecti(1.36f))
            {
                KralaHal(KralHali.Sersem);
                TozBulutu(new Vector2(KralX - 40f, 240f), 22);
                Ses("supurge_carpma", 0.75f, 0.9f);
                Sars(12f);
            }

            if (Gecti(2.35f))
            {
                // Hapşırır: üstündeki tozun bir kısmı uçar.
                KralaHal(KralHali.Uzgun);
                TozBulutu(new Vector2(KralX + 10f, 300f), 12);
            }

            // Yapışınca ağza doğru uzayıp yatar; bırakınca yaylanıp yerine döner, kabarık kalır.
            float geri = Yaylan(Pay(1.36f, 0.55f), 3.2f);
            float cekim = Yumusat(Pay(0.12f, 0.25f)) * (1f - geri);
            float x = KralX - (74f * cekim) + (5f * titre);
            float kabarik = 0.13f * Yumusat(Pay(1.36f, 0.15f)) * (1f - (0.4f * Pay(2.35f, 0.5f)));
            KralAlani.anchoredPosition = new Vector2(x, Ayak + (30f * cekim));
            KralAlani.localRotation = Quaternion.Euler(0f, 0f, (24f * cekim) + (4f * titre));
            KralAlani.localScale = new Vector3(1f + (0.10f * cekim) + kabarik + (0.02f * titre), 1f - (0.06f * cekim) + (kabarik * 0.4f), 1f);

            // İpler tutar ama ilmekler çekilen kralla kayar.
            for (int i = _cozulen; i < IlmekSayisi; i++)
            {
                _ilmekler[i].Resim.rectTransform.anchoredPosition += new Vector2((-26f * cekim) + (4f * titre), 0f);
            }
        }

        private float _tozBirikimi2;
    }
}
