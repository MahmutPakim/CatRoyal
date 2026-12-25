using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Su Basan Zindan (hedef: kilitler). D: kırık borudan dolan su kralın ayaklarından başının üstüne yükselir. P:
    /// tahtada açılan her kilit kapıya bir anahtar yollar; her üçte birde bir asma kilit ve zinciri düşer. Kurtuluşta
    /// kapı açılır, su boşalır; kayıpta su kralı kaldırır, kral ördekli can simidiyle yüzer.
    /// </summary>
    public sealed class ZindanSahnesi : KurtarmaSahnesi
    {
        private const float SuAlt = 130f;

        /// <summary>Tehlike 1'e varmadan su ağzını geçmez: kral suyla yükselir, başını ancak kaybedince dalga aşar.</summary>
        private const float SuUst = 430f;
        private const int KilitSayisi = 3;

        private sealed class Kilit
        {
            public Image Zincir;
            public Image Govde;
            public Vector2 ZincirYeri, Yer;
            public float DususZamani = -1f;
            public float Yon;
            public float Titreme;
            public bool Batti;
        }

        private readonly SuYuzeyi _su = new SuYuzeyi();
        private readonly Kilit[] _kilitler = new Kilit[KilitSayisi];
        private MenteseliLevha _kapi;
        private SuKatmani _suArka, _suOn;
        private SuHuzmesi _huzme;
        private SahneParcaciklari _damla, _kopuk, _pul;
        private Image _simitArka, _simitOn, _isik, _boru;
        private Vector2 _simitYeri;
        private RectTransform _hedef;
        private float _parlama;
        private float _damlaBirikimi, _kabarcik;
        private float _bosalma;
        private float _agizKabarcigi;
        private float _islaklik;
        private float _yuzme;

        protected override float KralX => -90f;

        protected override Vector2 TehlikeninYonu => new Vector2(-0.55f, -0.8f);

        public override float KazanmaSuresi => 4.0f;

        public override float KaybetmeSuresi => 3.2f;

        public override float KurtulmaAni => 1.2f;

        public override Sprite TehlikeSimgesi => Tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/su_damlasi");

        public override Sprite UcanGorsel => Katmanlar.Gorsel("anahtar");

        public override RectTransform UcusHedefi => _hedef;

        public override (string ad, float hacim, float perde) OrtamSesi =>
            ("su_akisi", 0.34f * Mathf.Clamp01(_huzme != null ? _huzme.Akis : 0f), 1f + (0.12f * D));

        public override Color ZeminRengi => new Color(0.05f, 0.05f, 0.18f, 0.66f);

        // ------------------------------------------------------------------ Kurulum

        protected override void Olustur()
        {
            Katmanlar.Kur(Govde, "arka");
            Katmanlar.Kur(Govde, "disari");
            _kapi = MenteseliLevha.Cevir(Katmanlar.Kur(Govde, "kapi"));

            // Açılan kapıdan içeri vuran ışık.
            var kapiYeri = Katmanlar.Yer("kapi");
            _isik = Resim("KapiIsigi", SunumDokulari.YumusakNokta, kapiYeri.center + new Vector2(-40f, -10f), new Vector2(760f, 900f));
            _isik.color = new Color(1f, 0.86f, 0.48f, 0f);

            var kilitYeri = Katmanlar.Yer("kilit");
            for (int i = 0; i < KilitSayisi; i++)
            {
                var zincir = Katmanlar.Kur(Govde, "zincir_" + (i + 1));
                var yer = Katmanlar.Yer("zincir_" + (i + 1)).center;
                _kilitler[i] = new Kilit { Zincir = zincir, ZincirYeri = yer, Yer = new Vector2(kapiYeri.center.x, yer.y - 18f), Yon = i % 2 == 0 ? 1f : -1f };
            }

            for (int i = 0; i < KilitSayisi; i++)
            {
                var govde = Resim("Kilit" + (i + 1), Katmanlar.Gorsel("kilit"), _kilitler[i].Yer, kilitYeri.size);
                govde.rectTransform.pivot = new Vector2(0.5f, 0.86f);
                govde.rectTransform.anchoredPosition = _kilitler[i].Yer + new Vector2(0f, kilitYeri.height * 0.36f);
                _kilitler[i].Govde = govde;
            }

            _boru = Katmanlar.Kur(Govde, "boru", new Vector2(0.2f, 0.9f));
            var boruYeri = Katmanlar.Yer("boru");
            _huzme = SuHuzmesi.Kur(Govde, "Huzme");
            _huzme.Agiz = Katmanlar.Var("boru") ? new Vector2(boruYeri.xMax - (boruYeri.width * 0.24f), boruYeri.yMin + 14f) : new Vector2(-430f, 560f);
            _suArka = SuKatmani.Kur(Govde, "SuArka", _su, arka: true);

            // Can simidi yalnız kayıpta görünür; yarısı kralın arkasında, yarısı önündedir.
            var simitArka = Katmanlar.Yer("simit_arka");
            var simitOn = Katmanlar.Yer("simit_on");
            _simitYeri = new Vector2(KralX, Ayak + 150f);
            _simitArka = Resim("SimitArka", Katmanlar.Gorsel("simit_arka"), _simitYeri, simitArka.size);
            KraliKur();
            _simitOn = Resim("SimitOn", Katmanlar.Gorsel("simit_on"), _simitYeri, simitOn.size);
            _simitFarki = new Vector2(simitOn.center.x - simitArka.center.x, simitOn.center.y - simitArka.center.y);
            _simitArka.gameObject.SetActive(false);
            _simitOn.gameObject.SetActive(false);

            _suOn = SuKatmani.Kur(Govde, "SuOn", _su, arka: false);
            _suOn.HalkaX = KralX;
            _suOn.HalkaYariEni = 128f;
            _damla = Parcaciklar("Damlalar", SunumDokulari.Damla, 110);
            _kopuk = Parcaciklar("Kopuk", SunumDokulari.YumusakNokta, 80);
            _pul = Parcaciklar("Pullar", SunumDokulari.YumusakNokta, 60);
            Katmanlar.Kur(Govde, "on");
            _hedef = Nokta("AnahtarHedefi", _kilitler[0].Yer);
        }

        private Vector2 _simitFarki;

        // ------------------------------------------------------------------ Olaylar

        protected override void HedefKondu()
        {
            var kilit = _kilitler[Mathf.Min(Asama, KilitSayisi - 1)];
            kilit.Titreme = 1f;
            _parlama = 1f;
            _pul.At(
                new ParcacikAtisi
                {
                    Konum = kilit.Yer, Yayilma = new Vector2(24f, 24f), Aci = 90f, AciYayilma = 180f, Hiz = 190f, HizYayilma = 90f,
                    Omur = 0.45f, OmurYayilma = 0.15f, Boy = 26f, BoyYayilma = 10f, Yercekimi = 260f, Direnc = 2f, SonBoy = 0.2f,
                    Renk = new Color(1f, 0.95f, 0.6f), SonRenk = new Color(1f, 0.7f, 0.2f, 0f),
                }, 7);
            Ses(Sesler.Tik, 1.3f + (0.1f * Asama), 0.55f);
        }

        protected override void AsamaGecti(int asama, bool son)
        {
            var kilit = _kilitler[asama - 1];
            kilit.DususZamani = son ? 0f : 0.4f;
            if (Katmanlar.Gorsel("kilit_acik") != null)
            {
                kilit.Govde.sprite = Katmanlar.Gorsel("kilit_acik");
            }

            if (_hedef != null && asama < KilitSayisi)
            {
                _hedef.anchoredPosition = _kilitler[asama].Yer;
            }

            if (son)
            {
                Sars(9f);
                Ses("kilit_acildi", 1f, 0.9f);
                Ses("zincir", 1f, 0.8f);
            }
        }

        protected override void GeriItildi(float guc)
        {
            // Su bir dalgayla çekilir.
            _su.Sicrat(KralX + 40f, -190f * guc, 260f);
            _su.Sicrat(_huzme.InisX, 160f * guc, 90f);
        }

        protected override void SonBasladi(bool kazandi)
        {
            if (!kazandi)
            {
                Ses("su_dalgasi", 1f, 1f);
            }
        }

        // ------------------------------------------------------------------ Çizim

        protected override void Ciz(float dt)
        {
            KilitleriCiz(dt);
            SuyuCiz(dt);
            switch (Evre)
            {
                case SahneEvresi.Kazanma:
                    KazanmayiCiz(dt);
                    break;
                case SahneEvresi.Kaybetme:
                    KaybetmeyiCiz(dt);
                    break;
                default:
                    // Su boynuna gelince ayakları yerden kesilir: çenesini suyun üstünde tutup çırpınarak yüzer.
                    _yuzme = Mathf.Max(0f, _su.Yuzey(KralX) - Ayak - Mathf.Lerp(212f, 230f, D));
                    KralAlani.anchoredPosition = new Vector2(KralX, Ayak + _yuzme);
                    break;
            }

            if (Kral != null)
            {
                Kral.Renk = Color.Lerp(Color.white, new Color(0.80f, 0.88f, 1f), _islaklik);
            }
        }

        private void KilitleriCiz(float dt)
        {
            _parlama = Mathf.MoveTowards(_parlama, 0f, dt / 0.4f);
            for (int i = 0; i < KilitSayisi; i++)
            {
                var k = _kilitler[i];
                k.Titreme = Mathf.MoveTowards(k.Titreme, 0f, dt / 0.45f);
                var g = k.Govde.rectTransform;
                if (k.DususZamani < 0f)
                {
                    float sallanma = Mathf.Sin((Zaman * 1.6f) + i) * 1.8f;
                    float titreme = Mathf.Sin(k.Titreme * 34f) * 13f * k.Titreme;
                    float buyu = 1f + (0.16f * Mathf.Sin(k.Titreme * Mathf.PI));
                    g.localRotation = Quaternion.Euler(0f, 0f, sallanma + titreme);
                    g.localScale = new Vector3(buyu, buyu, 1f);
                    k.Zincir.rectTransform.localRotation = Quaternion.Euler(0f, 0f, titreme * 0.06f);
                    continue;
                }

                k.DususZamani += dt;
                float t = Mathf.Max(0f, k.DususZamani - 0.22f);
                var yer = k.Yer + new Vector2(0f, Katmanlar.Yer("kilit").height * 0.36f);

                // Kilit önce açılıp irkilir, sonra döne döne suya düşer; zincir iki yana kayıp gider.
                float ac = Mathf.Clamp01(k.DususZamani / 0.22f);
                g.localScale = Vector3.one * (1f + (0.22f * Mathf.Sin(ac * Mathf.PI)));
                float dusus = 0.5f * 2300f * t * t;
                g.anchoredPosition = yer + new Vector2(k.Yon * 70f * t, -dusus);
                g.localRotation = Quaternion.Euler(0f, 0f, k.Yon * -300f * t);
                float kilitY = yer.y - dusus;
                float yuzey = _su.Yuzey(k.Yer.x);

                // Su altındaki kilit de önce açılır, sonra batar: solma su içinde inilen yola bağlıdır.
                float batis = dusus - Mathf.Max(0f, yer.y - yuzey);
                Saydamlik(k.Govde, 1f - Mathf.Clamp01(batis / 160f));
                if (!k.Batti && yer.y > yuzey && kilitY < yuzey)
                {
                    k.Batti = true;
                    _su.Sicrat(k.Yer.x, 420f, 50f);
                    Sicrat(new Vector2(k.Yer.x, yuzey), 12, 1f);
                    Ses("su_damla", 0.9f, 0.7f);
                }

                float z = t / 0.32f;
                k.Zincir.rectTransform.anchoredPosition = k.ZincirYeri + new Vector2(0f, -(0.5f * 1900f * t * t));
                k.Zincir.rectTransform.localRotation = Quaternion.Euler(0f, 0f, k.Yon * 38f * t);
                Saydamlik(k.Zincir, 1f - Mathf.Clamp01((z - 0.4f) / 0.8f));
            }
        }

        private void SuyuCiz(float dt)
        {
            if (Evre != SahneEvresi.Kazanma && Evre != SahneEvresi.Kaybetme)
            {
                _su.Duzey = Mathf.Lerp(SuAlt, SuUst, Yakinlik) - (22f * Tepme);
                _huzme.Akis = 0.62f + (0.30f * D) + (0.05f * Mathf.Sin(Zaman * 9f)) - (0.35f * Tepme);
                _islaklik = Mathf.MoveTowards(_islaklik, 0.15f + (0.5f * D), dt * 0.4f);
            }

            _su.Dalga = 3.5f + (6f * D);
            _su.Ilerlet(dt);
            _huzme.Taban = _su.Yuzey(_huzme.InisX);
            _huzme.Yenile(dt);
            _suArka.Yenile(dt);
            _suOn.Yenile(dt);
            _boru.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Zaman * 37f) * 0.35f * _huzme.Akis);

            _damlaBirikimi += dt * 34f * _huzme.Akis;
            while (_damlaBirikimi >= 1f)
            {
                _damlaBirikimi -= 1f;
                if (_huzme.Akis > 0.05f)
                {
                    Sicrat(new Vector2(_huzme.InisX, _huzme.Taban), 1, 0.7f);
                    _su.Sicrat(_huzme.InisX + Random.Range(-26f, 26f), Random.Range(-70f, 60f), 34f);
                }
            }

            _kabarcik += dt * (3f + (5f * D));
            while (_kabarcik >= 1f)
            {
                _kabarcik -= 1f;
                if (_su.Duzey > SuAlt + 40f)
                {
                    float x = Random.value < 0.6f ? _huzme.InisX + Random.Range(-60f, 60f) : KralX + Random.Range(-110f, 110f);
                    float y = Random.Range(60f, _su.Duzey - 40f);
                    float yol = _su.Duzey - y;
                    _kopuk.At(
                        new ParcacikAtisi
                        {
                            Konum = new Vector2(x, y), Aci = 90f, AciYayilma = 8f, Hiz = 90f, HizYayilma = 25f, Omur = yol / 90f, Boy = 15f, BoyYayilma = 7f,
                            SonBoy = 1.4f, Renk = new Color(0.86f, 0.98f, 1f, 0.55f), SonRenk = new Color(1f, 1f, 1f, 0.4f),
                        }, 1);
                }
            }

            AgzindanKabarcik(dt);
            _damla.Ilerlet(dt);
            _kopuk.Ilerlet(dt);
            _pul.Ilerlet(dt);
        }

        /// <summary>Su ağzına gelince "blup blup" kabarcık çıkarır.</summary>
        private void AgzindanKabarcik(float dt)
        {
            if (Evre != SahneEvresi.Oyun || D < 0.8f)
            {
                return;
            }

            _agizKabarcigi += dt * 7f;
            while (_agizKabarcigi >= 1f)
            {
                _agizKabarcigi -= 1f;
                _pul.At(
                    new ParcacikAtisi
                    {
                        Konum = new Vector2(KralAlani.anchoredPosition.x, _su.Duzey - 14f), Yayilma = new Vector2(34f, 6f), Aci = 90f, AciYayilma = 40f,
                        Hiz = 46f, HizYayilma = 20f, Omur = 0.55f, OmurYayilma = 0.2f, Boy = 20f, BoyYayilma = 9f, SonBoy = 1.5f,
                        Renk = new Color(0.92f, 1f, 1f, 0.9f), SonRenk = new Color(1f, 1f, 1f, 0f),
                    }, 1);
            }
        }

        /// <summary>Su yüzeyinden sıçrayan damlalar ve köpük.</summary>
        private void Sicrat(Vector2 yer, int adet, float guc)
        {
            _damla.At(
                new ParcacikAtisi
                {
                    Konum = yer, Yayilma = new Vector2(24f, 4f), Aci = 90f, AciYayilma = 52f, Hiz = 330f * guc, HizYayilma = 170f * guc,
                    Omur = 0.75f, OmurYayilma = 0.2f, Boy = 19f, BoyYayilma = 8f, Yercekimi = 1150f, SonBoy = 0.6f, YoneBak = true,
                    Taban = _su.Duzey - 16f, Renk = new Color(0.84f, 0.97f, 1f, 0.95f), SonRenk = new Color(0.55f, 0.85f, 1f, 0.8f),
                }, adet);
            _kopuk.At(
                new ParcacikAtisi
                {
                    Konum = yer, Yayilma = new Vector2(42f, 5f), Aci = 90f, AciYayilma = 80f, Hiz = 50f, HizYayilma = 30f, Omur = 0.5f,
                    OmurYayilma = 0.15f, Boy = 38f, BoyYayilma = 14f, SonBoy = 1.8f, Renk = new Color(1f, 1f, 1f, 0.7f), SonRenk = new Color(0.8f, 0.95f, 1f, 0f),
                }, Mathf.Max(1, adet / 2));
        }

        /// <summary>
        /// Kapı açılır (0,45 sn), su kapıdan boşalır, ışık içeri vurur; kral rahatlar, sevinçten zıplar, ışığa doğru iki
        /// kez hoplar ve teşekkür eder.
        /// </summary>
        private void KazanmayiCiz(float dt)
        {
            if (Gecti(0.45f))
            {
                Ses("kapi_acildi", 1f, 1f);
                Ses("su_bosalma", 1f, 0.9f);
                Sars(12f);
                _su.Sicrat(_kapi.rectTransform.anchoredPosition.x, -520f, 200f);
            }

            _kapi.Aci = 82f * Yaylan(Pay(0.45f, 0.7f), 1.1f);
            float isik = Yumusat(Pay(0.55f, 0.8f));
            Saydamlik(_isik, isik * (0.62f + (0.06f * Mathf.Sin(Zaman * 2.2f))));

            _bosalma = Yumusat(Pay(0.5f, 1.35f));
            _kopuk.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(_bosalma * 1.6f)); // Su inince havada kabarcık kalmaz.
            _su.Duzey = Mathf.Lerp(_su.Duzey, 0f, _bosalma * Mathf.Min(1f, dt * 9f));
            if (EvreZamani > 1.9f)
            {
                _su.Duzey = Mathf.MoveTowards(_su.Duzey, 0f, dt * 420f);
            }

            _huzme.Akis = Mathf.MoveTowards(_huzme.Akis, 0f, dt / 0.8f);
            _islaklik = Mathf.MoveTowards(_islaklik, 0f, dt / 2.4f);

            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Korku);
            }

            if (Gecti(0.6f))
            {
                KralaHal(KralHali.Rahat);
            }

            if (Gecti(1.65f))
            {
                KralaHal(KralHali.Sevinc);
            }

            if (Gecti(2.95f))
            {
                KralaHal(KralHali.Tesekkur);
            }

            // İki hoplayışla kapının ışığına yaklaşır.
            float hop = Pay(1.75f, 1.1f);
            float x = Mathf.Lerp(KralX, 96f, Yumusat(hop));
            _yuzme = Mathf.Min(_yuzme, Mathf.Max(0f, _su.Duzey - Ayak - 212f));
            KralAlani.anchoredPosition = new Vector2(x, Ayak + _yuzme + (54f * Mathf.Abs(Mathf.Sin(hop * Mathf.PI * 2f))));
            _suOn.HalkaYariEni = _su.Duzey > SuAlt - 20f ? 128f : 0f;
        }

        /// <summary>
        /// Su bir anda başını aşar; kral dalgayla kalkıp ördekli simidin içinde şaşkın şaşkın döner, ağzındaki suyu
        /// püskürtür.
        /// </summary>
        private void KaybetmeyiCiz(float dt)
        {
            float dalga = Yumusat(Pay(0f, 0.34f));
            float durul = Yumusat(Pay(0.34f, 0.7f));
            _su.Duzey = Mathf.Lerp(Mathf.Lerp(SuUst, 640f, dalga), 470f, durul);
            _huzme.Akis = Mathf.MoveTowards(_huzme.Akis, 0.35f, dt);
            _islaklik = Mathf.MoveTowards(_islaklik, 1f, dt * 2f);

            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Korku);
                _su.Sicrat(KralX, 700f, 180f);
            }

            float yuzey = _su.Yuzey(KralAlani.anchoredPosition.x);
            if (Gecti(0.62f))
            {
                _simitArka.gameObject.SetActive(_simitArka.sprite != null);
                _simitOn.gameObject.SetActive(_simitOn.sprite != null);
                _suOn.HalkaYariEni = 210f;
                KralaHal(KralHali.Sersem);
                Sicrat(new Vector2(KralX, yuzey), 26, 1.7f);
                _su.Sicrat(KralX, 620f, 130f);
                Ses("ordek", 1f, 0.9f);
                Ses("su_dalgasi", 1.25f, 0.7f);
            }

            if (Gecti(1.75f))
            {
                KralaHal(KralHali.Uzgun);
                _damla.At(
                    new ParcacikAtisi
                    {
                        Konum = KralAlani.anchoredPosition + new Vector2(26f, 268f), Yayilma = new Vector2(5f, 5f), Aci = 52f, AciYayilma = 7f,
                        Hiz = 560f, HizYayilma = 90f, Omur = 0.9f, OmurYayilma = 0.1f, Boy = 22f, BoyYayilma = 6f, Yercekimi = 1250f, SonBoy = 0.7f,
                        YoneBak = true, Taban = _su.Duzey - 10f, Renk = new Color(0.84f, 0.97f, 1f), SonRenk = new Color(0.55f, 0.85f, 1f),
                    }, 14);
                Ses("su_damla", 1.3f, 0.9f);
            }

            float t = EvreZamani;
            if (t < 0.62f)
            {
                // Dalga kaldırır: başı suyun altında kaybolur.
                KralAlani.anchoredPosition = new Vector2(KralX, Mathf.Lerp(Ayak + _yuzme, Ayak + 60f, dalga));
                return;
            }

            float cik = Yaylan(Pay(0.62f, 0.5f), 2.4f);
            float x = KralX + (Mathf.Sin((t - 0.62f) * 1.5f) * 34f);
            float bel = yuzey - 98f;
            float gir = Yumusat(Pay(0.62f, 0.3f));
            float sis = Yaylan(Pay(0.62f, 0.25f), 2f);
            _simitArka.rectTransform.localScale = _simitOn.rectTransform.localScale = new Vector3(sis, sis, 1f);
            var yer = new Vector2(x, Mathf.Lerp(Ayak + 60f, bel, cik) + (Mathf.Sin(t * 3.1f) * 9f * gir));
            float egim = Mathf.Sin(t * 2.3f) * 7f * gir;
            KralAlani.anchoredPosition = yer;
            KralAlani.localRotation = Quaternion.Euler(0f, 0f, egim);
            _suOn.HalkaX = x;

            var donus = Quaternion.Euler(0f, 0f, egim);
            Vector2 simit = yer + (Vector2)(donus * new Vector2(0f, 158f));
            _simitArka.rectTransform.anchoredPosition = simit;
            _simitArka.rectTransform.localRotation = donus;
            _simitOn.rectTransform.anchoredPosition = simit + (Vector2)(donus * (_simitFarki * sis));
            _simitOn.rectTransform.localRotation = donus;
        }
    }
}
