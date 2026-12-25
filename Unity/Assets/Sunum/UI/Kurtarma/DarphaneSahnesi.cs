using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Darphane Presi (hedef: kasalar). D: pres yukarıdan tık tık iner. P: kırılan kasaların tahtaları duvardaki çarklara
    /// saplanır; her üçte birde bir çark kilitlenir. Kurtuluşta pres geri fırlar, darphane altın saçar; kayıpta kral
    /// yassılıp kendi resminin basıldığı dev bir sikke olur, dönüp sersem hâline geri açılır.
    /// </summary>
    public sealed class DarphaneSahnesi : KurtarmaSahnesi
    {
        private const int CarkSayisi = 3;
        private const int TahtaSayisi = 3;

        /// <summary>Presin alt kenarının kralın tacına değdiği ve kalıba vurduğu yükseklik.</summary>
        private const float TacDibi = 512f;
        private const float Zemin = 150f;

        /// <summary>Pres en uzaktayken alt kenarı bundan yukarıda başlamaz.</summary>
        private const float EnUzak = 800f;

        private sealed class Cark
        {
            public Image Resim;
            public Vector2 Yer;
            public float Yaricap, Yon, Aci, Hiz = 1f, Vurgu;
            public bool Durdu;
            public readonly Image[] Tahtalar = new Image[TahtaSayisi];
            public readonly Vector2[] TahtaYeri = new Vector2[TahtaSayisi];
            public readonly float[] TahtaAcisi = new float[TahtaSayisi];
            public readonly float[] TahtaZamani = { -1f, -1f, -1f };
        }

        private readonly Cark[] _carklar = new Cark[CarkSayisi];
        private RectTransform _pres, _ibre1, _ibre2, _hedef;
        private Image _mil, _kelepce, _golge, _ates, _sikkeKral, _parlak;
        private Vector2 _presYeri, _milYeri, _kelepceYeri;
        private float _presAlti;
        private float _altKenar = EnUzak;
        private float _ibre;
        private float _buhar, _sikkeBirikimi, _tepmeAni;
        private SahneParcaciklari _duman, _kiymik, _sikke, _pul;

        protected override float KralX => 0f;

        protected override Vector2 TehlikeninYonu => new Vector2(0f, 1f);

        public override float KazanmaSuresi => 4.2f;

        public override float KaybetmeSuresi => 3.7f;

        public override float KurtulmaAni => 1.35f;

        public override Sprite TehlikeSimgesi => Tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/simge_pres");

        public override Sprite UcanGorsel => Katmanlar.Gorsel("tahta");

        public override RectTransform UcusHedefi => _hedef;

        public override Color ZeminRengi => new Color(0.14f, 0.04f, 0.05f, 0.64f);

        public override (string ad, float hacim, float perde) OrtamSesi =>
            ("makine_dongu", Evre == SahneEvresi.Kazanma || Evre == SahneEvresi.Kaybetme ? 0f : Mathf.Lerp(0.30f, 0.62f, D), 1f + (0.18f * D));

        private static readonly (KralHali, float)[] Tedirgin =
        {
            (KralHali.Imdat, 2.4f), (KralHali.Endise, 3.2f), (KralHali.Cirpinma, 1.7f), (KralHali.Endise, 2.6f),
        };

        private static readonly (KralHali, float)[] Panikte =
        {
            (KralHali.Itme, 2.2f), (KralHali.Imdat, 2.2f), (KralHali.Panik, 1.8f),
        };

        private static readonly (KralHali, float)[] Dehsette =
        {
            (KralHali.Itme, 2.4f), (KralHali.Korku, 1.2f), (KralHali.Itme, 2.0f), (KralHali.Imdat, 1.4f),
        };

        protected override (KralHali hal, float sure)[] Hareketler(int bant) =>
            bant == 0 ? Tedirgin : bant == 1 ? Panikte : Dehsette;

        // ------------------------------------------------------------------ Kurulum

        protected override void Olustur()
        {
            Katmanlar.Kur(Govde, "arka");
            _ates = Resim("AtesIsigi", SunumDokulari.YumusakNokta, new Vector2(410f, 200f), new Vector2(520f, 420f));
            _ates.color = new Color(1f, 0.55f, 0.18f, 0.3f);

            _mil = Katmanlar.Kur(Govde, "pres_mil", new Vector2(0.5f, 0f));
            _milYeri = _mil.rectTransform.anchoredPosition;
            float[] yon = { 1f, -1f, 1f };
            for (int i = 0; i < CarkSayisi; i++)
            {
                var yer = Katmanlar.Yer("cark_" + (i + 1));
                _carklar[i] = new Cark
                {
                    Resim = Katmanlar.Kur(Govde, "cark_" + (i + 1)), Yer = yer.center, Yaricap = yer.width * 0.5f, Yon = yon[i],
                };
            }

            for (int i = 0; i < CarkSayisi; i++)
            {
                TahtalariKur(_carklar[i], i);
            }

            _golge = Resim("PresGolgesi", SunumDokulari.YumusakNokta, new Vector2(0f, 120f), new Vector2(470f, 96f));
            Katmanlar.Kur(Govde, "kalip");
            _parlak = Resim("Parlak", SunumDokulari.Isinlar, new Vector2(0f, 330f), new Vector2(900f, 900f));
            _parlak.color = new Color(1f, 0.9f, 0.55f, 0f);
            KraliKur();
            _sikkeKral = Katmanlar.Kur(Govde, "kral_sikke");
            _sikkeKral.gameObject.SetActive(false);
            _kelepce = Katmanlar.Kur(Govde, "kelepce");
            _kelepceYeri = _kelepce.rectTransform.anchoredPosition;

            // Pres kralın önündedir; göz gibi iki göstergesinin ibreleri tehlikeyi gösterir.
            var presAlani = Katmanlar.Yer("pres");
            _presYeri = presAlani.center;
            _presAlti = presAlani.yMin;
            _pres = Grup("Pres", _presYeri);
            Parca(_pres, _presYeri, "pres");
            _ibre1 = Ibre(new Vector2(-86f, 32f));
            _ibre2 = Ibre(new Vector2(86f, 32f));

            _duman = Parcaciklar("Buhar", SunumDokulari.YumusakNokta, 110);
            _kiymik = Parcaciklar("Kiymik", Katmanlar.Gorsel("kiymik"), 50);
            _sikke = Parcaciklar("Sikkeler", Katmanlar.Gorsel("sikke"), 130);
            _pul = Parcaciklar("Pullar", SunumDokulari.YumusakNokta, 60);
            Katmanlar.Kur(Govde, "on");
            _hedef = Nokta("CarkHedefi", _carklar[0].Yer);
        }

        private void TahtalariKur(Cark cark, int sira)
        {
            float[] aci = { 214f, 322f, 78f };
            var boy = Katmanlar.Yer("tahta").size;
            for (int j = 0; j < TahtaSayisi; j++)
            {
                float a = aci[j] + (sira * 17f);
                var yon = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                cark.TahtaYeri[j] = cark.Yer + (yon * (cark.Yaricap * 0.80f));
                cark.TahtaAcisi[j] = a + 62f + (j * 11f);
                var tahta = Resim("Tahta" + (sira + 1) + (j + 1), Katmanlar.Gorsel("tahta"), cark.TahtaYeri[j], boy);
                tahta.gameObject.SetActive(false);
                cark.Tahtalar[j] = tahta;
            }
        }

        private RectTransform Ibre(Vector2 yer)
        {
            var ibre = Resim("Ibre", null, yer, new Vector2(8f, 34f), _pres);
            ibre.enabled = true;
            ibre.color = new Color(0.78f, 0.10f, 0.16f);
            ibre.rectTransform.pivot = new Vector2(0.5f, 0.12f);
            var gobek = Resim("Gobek", SunumDokulari.GozBebegi, yer, new Vector2(24f, 24f), _pres);
            gobek.rectTransform.SetAsLastSibling();
            return ibre.rectTransform;
        }

        // ------------------------------------------------------------------ Olaylar

        protected override void HedefKondu()
        {
            var cark = _carklar[Mathf.Min(Asama, CarkSayisi - 1)];
            cark.Vurgu = 1f;
            KiymikSac(cark.Yer, 7);
            Ses("tahta_sikisma", Random.Range(1.05f, 1.25f), 0.45f);
        }

        private void KiymikSac(Vector2 yer, int adet)
        {
            _kiymik.At(
                new ParcacikAtisi
                {
                    Konum = yer, Yayilma = new Vector2(40f, 40f), Aci = 90f, AciYayilma = 110f, Hiz = 380f, HizYayilma = 160f, Omur = 0.8f,
                    OmurYayilma = 0.2f, Boy = 40f, BoyYayilma = 14f, Yercekimi = 1300f, Donme = 700f, SonBoy = 0.6f, Renk = Color.white,
                    SonRenk = Color.white,
                }, adet);
        }

        protected override void AsamaGecti(int asama, bool son)
        {
            _carklar[asama - 1].Durdu = true;
            _carklar[asama - 1].Vurgu = 1f;
            if (_hedef != null && asama < CarkSayisi)
            {
                _hedef.anchoredPosition = _carklar[asama].Yer;
            }

            if (son)
            {
                Sars(9f);
                KiymikSac(_carklar[asama - 1].Yer, 14);
                Kivilcim(_carklar[asama - 1].Yer, 14);
                Ses("cark_durdu", 1f, 0.95f);
            }
        }

        private void Kivilcim(Vector2 yer, int adet)
        {
            _pul.At(
                new ParcacikAtisi
                {
                    Konum = yer, Yayilma = new Vector2(30f, 30f), Aci = 90f, AciYayilma = 180f, Hiz = 420f, HizYayilma = 180f, Omur = 0.5f,
                    OmurYayilma = 0.15f, Boy = 20f, BoyYayilma = 8f, Yercekimi = 700f, Direnc = 1f, SonBoy = 0.3f, YoneBak = true,
                    Renk = new Color(1f, 0.95f, 0.65f), SonRenk = new Color(1f, 0.5f, 0.1f, 0f),
                }, adet);
        }

        protected override void GeriItildi(float guc)
        {
            SeyrekSes(ref _tepmeAni, "pres_tepme", 0.3f, Random.Range(0.95f, 1.08f), 0.35f + (0.4f * guc));
            BuharFiskirt(guc);
        }

        /// <summary>Presin iki yanından buhar.</summary>
        private void BuharFiskirt(float guc)
        {
            for (int yan = -1; yan <= 1; yan += 2)
            {
                _duman.At(
                    new ParcacikAtisi
                    {
                        Konum = new Vector2(yan * 225f, _altKenar + 90f), Yayilma = new Vector2(10f, 26f), Aci = yan > 0 ? 12f : 168f, AciYayilma = 16f,
                        Hiz = 330f * guc, HizYayilma = 110f, Omur = 0.75f, OmurYayilma = 0.2f, Boy = 64f, BoyYayilma = 22f, Yercekimi = -120f,
                        Direnc = 2.8f, SonBoy = 2f, Renk = new Color(1f, 1f, 1f, 0.75f), SonRenk = new Color(1f, 0.96f, 0.92f, 0f),
                    }, Mathf.RoundToInt(3f + (5f * guc)));
            }
        }

        // ------------------------------------------------------------------ Çizim

        protected override void Ciz(float dt)
        {
            CarklariCiz(dt);
            float uzak = Mathf.Min(EnUzak, GorunenBoy - 78f);
            switch (Evre)
            {
                case SahneEvresi.Kazanma:
                    KazanmayiCiz(dt, uzak);
                    break;
                case SahneEvresi.Kaybetme:
                    KaybetmeyiCiz(dt, uzak);
                    break;
                default:
                    // Her vuruşta bir diş iner: kısa bir düşüş ve titreyen duruş.
                    float vurus = Mathf.Repeat(Zaman * 2f, 1f);
                    float tik = Mathf.Exp(-vurus * 7f);
                    float alt = Mathf.Lerp(Mathf.Max(uzak, TacDibi + 60f), TacDibi, Yakinlik) + (86f * Tepme) - (7f * tik);
                    if (Evre == SahneEvresi.Giris)
                    {
                        _girisYuksekligi = 260f * (1f - Yaylan(Mathf.Clamp01((EvreZamani - 0.45f) / 0.5f), 0.6f));
                        if (Gecti(0.75f))
                        {
                            Sars(11f);
                            Ses("pres_vurus", 1.25f, 0.55f);
                            BuharFiskirt(1f);
                        }
                    }
                    else
                    {
                        // Giriş kısa kesildiyse pres kalan yolu hızla iner.
                        _girisYuksekligi = Evre == SahneEvresi.Oyun ? Mathf.Lerp(_girisYuksekligi, 0f, 1f - Mathf.Exp(-dt * 8f)) : 0f;
                    }

                    _altKenar = alt + _girisYuksekligi;
                    KraliSikistir();
                    break;
            }

            PresiCiz(dt);
            Buharla(dt);
            _ates.color = new Color(1f, 0.55f, 0.18f, 0.26f + (0.05f * Mathf.Sin(Zaman * 11f)) + (0.04f * Mathf.Sin(Zaman * 17.3f)));
            _duman.Ilerlet(dt);
            _kiymik.Ilerlet(dt);
            _sikke.Ilerlet(dt);
            _pul.Ilerlet(dt);
        }

        /// <summary>Pres tacına yaklaşınca kral çömelir: boyu hep presin altına sığar.</summary>
        private float _girisYuksekligi;

        private void KraliSikistir()
        {
            float bosluk = _altKenar - 24f - Ayak;
            float boy = Mathf.Clamp(bosluk / KralBoyu, 0.82f, 1f);
            KralAlani.anchoredPosition = new Vector2(KralX, Ayak);
            KralAlani.localScale = new Vector3(1f + ((1f - boy) * 0.55f), boy, 1f);
        }

        private void PresiCiz(float dt)
        {
            float titre = Evre == SahneEvresi.Oyun ? Mathf.Sin(Zaman * 41f) * (0.5f + (1.6f * D)) : 0f;
            float y = _altKenar - _presAlti;
            _pres.anchoredPosition = _presYeri + new Vector2(titre, y);
            _pres.localScale = new Vector3(1f + (0.03f * Tepme), 1f - (0.04f * Tepme), 1f);
            _mil.rectTransform.anchoredPosition = new Vector2(_milYeri.x + (titre * 0.4f), _presYeri.y + y + 92f);

            float yakin = Mathf.InverseLerp(EnUzak, Zemin, _altKenar);
            _golge.color = new Color(0.05f, 0f, 0.05f, Mathf.Lerp(0.10f, 0.62f, yakin));
            _golge.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(600f, 450f, yakin), 96f);

            float hedef = Evre == SahneEvresi.Kazanma ? Zaman * 900f : Mathf.Lerp(66f, -74f, D) + (4f * Mathf.Sin(Zaman * 23f)) + (46f * Tepme);
            _ibre = Evre == SahneEvresi.Kazanma ? hedef : Mathf.LerpAngle(_ibre, hedef, 1f - Mathf.Exp(-dt * 10f));
            _ibre1.localRotation = _ibre2.localRotation = Quaternion.Euler(0f, 0f, _ibre);
        }

        private void CarklariCiz(float dt)
        {
            for (int i = 0; i < CarkSayisi; i++)
            {
                var c = _carklar[i];
                float pay = Mathf.Clamp01((P * CarkSayisi) - i);
                float hiz = c.Durdu ? 0f : 1f - (0.62f * pay);
                if (Evre == SahneEvresi.Kaybetme)
                {
                    hiz *= 2.4f * (1f - Pay(0.1f, 0.4f));
                }

                c.Hiz = Mathf.Lerp(c.Hiz, hiz, 1f - Mathf.Exp(-dt * (c.Durdu ? 9f : 4f)));
                c.Aci += c.Yon * c.Hiz * (52f + (95f * D)) * (1f - (1.6f * Tepme)) * dt * (150f / Mathf.Max(60f, c.Yaricap));
                c.Vurgu = Mathf.MoveTowards(c.Vurgu, 0f, dt / 0.45f);

                // Kilitlenen çark zorlanır: yerinde titrer.
                float zor = c.Durdu ? 1.1f * Mathf.Sin((Zaman * 44f) + i) * Mathf.PerlinNoise(Zaman * 1.3f, i * 7f) : 0f;
                float sarsinti = 8f * c.Vurgu * Mathf.Sin(c.Vurgu * 40f);
                c.Resim.rectTransform.localRotation = Quaternion.Euler(0f, 0f, c.Aci + zor + sarsinti);
                float buyu = 1f + (0.08f * Mathf.Sin(c.Vurgu * Mathf.PI));
                c.Resim.rectTransform.localScale = new Vector3(buyu, buyu, 1f);

                for (int j = 0; j < TahtaSayisi; j++)
                {
                    float esik = (j + 0.7f) / TahtaSayisi;
                    if (c.TahtaZamani[j] < 0f)
                    {
                        if (pay + 0.001f < Mathf.Min(esik, 0.99f))
                        {
                            continue;
                        }

                        c.TahtaZamani[j] = 0f;
                        c.Tahtalar[j].gameObject.SetActive(true);
                    }

                    c.TahtaZamani[j] += dt;
                    float g = Yaylan(c.TahtaZamani[j] / 0.28f, 2.6f);
                    var alan = c.Tahtalar[j].rectTransform;
                    alan.localScale = new Vector3(Mathf.Lerp(1.8f, 0.92f, g), Mathf.Lerp(1.8f, 0.92f, g), 1f);
                    alan.anchoredPosition = c.TahtaYeri[j] + new Vector2(sarsinti * 0.4f, zor);

                    // Dönen çarkın dişleri tahtaya vurur.
                    float dis = c.Hiz * 3.4f * Mathf.Sin((c.Aci * 0.21f) + (j * 2f));
                    alan.localRotation = Quaternion.Euler(0f, 0f, c.TahtaAcisi[j] + dis + sarsinti);
                }
            }
        }

        private void Buharla(float dt)
        {
            if (Evre == SahneEvresi.Kaybetme)
            {
                return;
            }

            _buhar += dt * (2.4f + (4f * D));
            while (_buhar >= 1f)
            {
                _buhar -= 1f;
                float yan = Random.value < 0.5f ? -1f : 1f;
                _duman.At(
                    new ParcacikAtisi
                    {
                        Konum = new Vector2(yan * Random.Range(180f, 230f), _altKenar + Random.Range(70f, 150f)), Aci = 90f, AciYayilma = 26f, Hiz = 90f,
                        HizYayilma = 34f, Omur = 1.1f, OmurYayilma = 0.3f, Boy = 46f, BoyYayilma = 16f, Yercekimi = -40f, Direnc = 1f, SonBoy = 2.1f,
                        Renk = new Color(1f, 0.97f, 0.94f, 0.34f), SonRenk = new Color(1f, 1f, 1f, 0f),
                    }, 1);
            }
        }

        // ------------------------------------------------------------------ Son gösterileri

        /// <summary>Üç çark kilitli: pres zorlanıp titrer, yukarı fırlar; kelepçe kopar, darphane altın yağdırır.</summary>
        private void KazanmayiCiz(float dt, float uzak)
        {
            float bas = Mathf.Lerp(Mathf.Max(uzak, TacDibi + 60f), TacDibi, Yakinlik) + (86f * Tepme) + _girisYuksekligi;
            float zor = Pay(0.05f, 0.45f);
            float firla = Pay(0.5f, 0.28f);
            _altKenar = bas + (zor < 1f ? Mathf.Sin(Zaman * 70f) * 7f * zor : 0f) + (620f * Yumusat(firla));
            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Itme);
            }

            if (Gecti(0.5f))
            {
                Ses("pres_tepme", 0.85f, 1f);
                BuharFiskirt(1.6f);
                BuharFiskirt(1f);
                Sars(18f);
            }

            if (Gecti(0.62f))
            {
                Ses("kilit_acildi", 1f, 0.9f);
                Kivilcim(_kelepceYeri, 16);
                KralaHal(KralHali.Rahat);
            }

            // Kelepçe açılıp dönerek yana düşer.
            float k = Mathf.Max(0f, EvreZamani - 0.62f);
            if (k > 0f)
            {
                var alan = _kelepce.rectTransform;
                alan.anchoredPosition = _kelepceYeri + new Vector2(300f * k, (560f * k) - (1500f * k * k));
                alan.localRotation = Quaternion.Euler(0f, 0f, -420f * k);
                Saydamlik(_kelepce, 1f - Mathf.Clamp01((k - 0.35f) / 0.3f));
            }

            if (Gecti(1.15f))
            {
                Ses("sikke_sacilma", 1f, 0.95f);
            }

            if (Gecti(1.5f))
            {
                KralaHal(KralHali.Sevinc);
            }

            if (Gecti(2.3f))
            {
                Ses("sikke_sacilma", 1.12f, 0.7f);
            }

            if (Gecti(3.0f))
            {
                KralaHal(KralHali.Tesekkur);
            }

            if (EvreZamani > 1.05f && EvreZamani < 3.6f)
            {
                _sikkeBirikimi += dt * 52f;
                while (_sikkeBirikimi >= 1f)
                {
                    _sikkeBirikimi -= 1f;
                    SikkeAt(Random.value < 0.5f ? -1f : 1f);
                }
            }

            Saydamlik(_parlak, 0.5f * Yumusat(Pay(1.1f, 0.6f)));
            _parlak.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Zaman * 20f);
            KraliSikistir();
        }

        /// <summary>Yandaki borulardan fışkırıp dökülen sikke.</summary>
        private void SikkeAt(float yan)
        {
            _sikke.At(
                new ParcacikAtisi
                {
                    Konum = new Vector2(yan * 470f, 250f), Yayilma = new Vector2(20f, 14f), Aci = yan > 0f ? 112f : 68f, AciYayilma = 15f, Hiz = 1080f,
                    HizYayilma = 210f, Omur = 1.75f, OmurYayilma = 0.3f, Boy = 62f, BoyYayilma = 16f, Yercekimi = 1650f, Donme = 260f, Takla = 13f, SonBoy = 1f,
                    Renk = Color.white, SonRenk = Color.white,
                }, 1);
        }

        /// <summary>Pres güm diye iner; kalkınca kral yerine sikkesi vardır: sıçrar, döne döne yavaşlar, "pop" diye kral geri açılır.</summary>
        private void KaybetmeyiCiz(float dt, float uzak)
        {
            float in_ = Pay(0.05f, 0.15f);
            float kalk = Yumusat(Pay(0.72f, 0.5f));
            _altKenar = Mathf.Lerp(Mathf.Lerp(TacDibi, Zemin, in_ * in_), Mathf.Max(uzak, 640f), kalk);
            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Korku);
            }

            if (Gecti(0.2f))
            {
                Ses("pres_vurus", 1f, 1f);
                Sars(30f);
                KralAlani.gameObject.SetActive(false);
                _kelepce.gameObject.SetActive(false);
                for (int yan = -1; yan <= 1; yan += 2)
                {
                    _duman.At(
                        new ParcacikAtisi
                        {
                            Konum = new Vector2(yan * 210f, 130f), Yayilma = new Vector2(20f, 14f), Aci = yan > 0 ? 14f : 166f, AciYayilma = 16f, Hiz = 620f,
                            HizYayilma = 220f, Omur = 0.8f, OmurYayilma = 0.2f, Boy = 92f, BoyYayilma = 26f, Direnc = 3.4f, Yercekimi = -60f, SonBoy = 1.9f,
                            Renk = new Color(1f, 0.93f, 0.84f, 0.8f), SonRenk = new Color(1f, 0.95f, 0.9f, 0f),
                        }, 12);
                }

                Kivilcim(new Vector2(0f, Zemin), 18);
            }

            if (EvreZamani < 0.2f)
            {
                KraliSikistir();
                return;
            }

            // Yassı sikke presin altında belirir, pres kalkınca fırlayıp ekseninde döner.
            float zipla = Pay(0.86f, 0.5f);
            float donme = Mathf.Max(0f, EvreZamani - 0.86f);
            bool acildi = EvreZamani >= 2.35f;
            _sikkeKral.gameObject.SetActive(!acildi && EvreZamani > 0.7f);
            var alan = _sikkeKral.rectTransform;
            float r = alan.sizeDelta.y * 0.5f;
            float yat = Yumusat(Pay(0.86f, 0.25f));
            float tur = 1f - Mathf.Pow(1f - Mathf.Clamp01(donme / 1.35f), 2.2f);
            float aci = tur * Mathf.PI * 10f;
            float en = Mathf.Cos(aci);
            alan.localScale = new Vector3(Mathf.Sign(en) * Mathf.Max(0.07f, Mathf.Abs(en)), Mathf.Lerp(0.14f, 1f, yat), 1f);
            alan.anchoredPosition = new Vector2(0f, 126f + (r * Mathf.Lerp(0.14f, 1f, yat)) + (150f * Mathf.Sin(zipla * Mathf.PI)));
            alan.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(donme * 9f) * (1f - tur));
            _sikkeKral.color = Color.Lerp(new Color(0.72f, 0.60f, 0.48f), Color.white, Mathf.Lerp(0.35f, 1f, Mathf.Abs(en)));
            if (Gecti(0.88f))
            {
                Ses("sikke_donme", 1f, 1f);
            }

            if (Gecti(2.35f))
            {
                Ses("zip", 1.1f, 0.9f);
                KralAlani.gameObject.SetActive(true);
                KralaHal(KralHali.Sersem);
                Kivilcim(new Vector2(0f, 320f), 26);
                for (int i = 0; i < 9; i++)
                {
                    SikkeSac(new Vector2(0f, 300f));
                }
            }

            if (acildi)
            {
                float ac = Yaylan(Pay(2.35f, 0.4f), 3f);
                KralAlani.anchoredPosition = new Vector2(KralX, Ayak);
                KralAlani.localScale = new Vector3(Mathf.Lerp(0.2f, 1f, ac), Mathf.Lerp(1.25f, 1f, ac), 1f);
            }
        }

        private void SikkeSac(Vector2 yer)
        {
            _sikke.At(
                new ParcacikAtisi
                {
                    Konum = yer, Yayilma = new Vector2(30f, 30f), Aci = 90f, AciYayilma = 70f, Hiz = 620f, HizYayilma = 200f, Omur = 1.1f, OmurYayilma = 0.2f,
                    Boy = 50f, BoyYayilma = 12f, Yercekimi = 1600f, Donme = 300f, Takla = 14f, SonBoy = 1f, Renk = Color.white, SonRenk = Color.white,
                }, 1);
        }
    }
}
