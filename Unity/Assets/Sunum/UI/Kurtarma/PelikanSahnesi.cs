using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Obur Pelikan (hedef: mama kavanozları). D: pelikanın boynu uzar, gagası açılarak krala yaklaşır. P: kırılan
    /// kavanozların kurabiyeleri gagasına uçar; lokma boynundan iner, kesesi ve göbeği büyür. Kurtuluşta geğirir, simit
    /// patlayıp uçar; kayıpta kralı yutup tadını beğenmez, tükürür.
    /// </summary>
    public sealed class PelikanSahnesi : KurtarmaSahnesi
    {
        private const int BoyunSayisi = 14;

        /// <summary>Çizimin eklemleri: çene menteşesi, boynun kafaya ve gövdeye bağlandığı yerler.</summary>
        private static readonly Vector2 Mentese = new Vector2(362f, 592f);
        private static readonly Vector2 Ense = new Vector2(398f, 572f);
        private static readonly Vector2 Omuz = new Vector2(330f, 470f);

        private readonly RectTransform[] _boyun = new RectTransform[BoyunSayisi];
        private RectTransform _kafa, _cene, _hedef;
        private Image _govde, _kanat, _kese, _bebek1, _bebek2, _kapak1, _kapak2, _simitArka, _simitOn, _balik;
        private IpEgrisi _halat;
        private Vector2 _govdeEkseni, _simitArkaYeri, _simitOnYeri, _babaUcu;
        private SahneParcaciklari _damla, _tuy, _pul, _nefes;

        // Kuklanın o anki duruşu; hedefe yumuşakça akar.
        private Vector2 _yer;
        private float _aci, _ac = 8f, _kapak = 0.12f;
        private float _lokma = -1f, _isir, _keseVurgu, _cirp, _sakirti, _gobek;
        private float _pirilti;
        private float _birikim;
        private Vector2 _tukurmeYeri;
        private bool _mamaSirasi;
        private float _islak;

        protected override float KralX => -210f;

        protected override Vector2 TehlikeninYonu => new Vector2(1f, 0.45f);

        protected override bool BalonSolda => true;

        protected override Vector2 BalonUcu => new Vector2(-92f, 384f);

        public override float KazanmaSuresi => 4.4f;

        public override float KaybetmeSuresi => 3.8f;

        public override float KurtulmaAni => 1.95f;

        public override Sprite TehlikeSimgesi => Tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/simge_pelikan");

        /// <summary>Kavanozdan sırayla balık ve pati kurabiyesi uçar.</summary>
        public override Sprite UcanGorsel
        {
            get
            {
                _mamaSirasi = !_mamaSirasi;
                return Katmanlar.Gorsel(_mamaSirasi ? "mama_balik" : "mama_pati");
            }
        }

        public override RectTransform UcusHedefi => _hedef;

        public override Color ZeminRengi => new Color(0.02f, 0.10f, 0.18f, 0.58f);

        public override (string ad, float hacim, float perde) OrtamSesi => ("dalga_dongu", 0.32f, 1f);

        // ------------------------------------------------------------------ Kurulum

        protected override void Olustur()
        {
            Katmanlar.Kur(Govde, "arka");
            Katmanlar.Kur(Govde, "baba");
            var baba = Katmanlar.Yer("baba");
            _babaUcu = new Vector2(baba.center.x + 20f, baba.yMin + (baba.height * 0.62f));
            Katmanlar.Kur(Govde, "kazik");

            _simitArka = Katmanlar.Kur(Govde, "simit_arka");
            _simitArkaYeri = _simitArka.rectTransform.anchoredPosition;
            KraliKur();
            _halat = IpEgrisi.Kur(Govde, "Halat");
            _halat.Acik = new Color(0.95f, 0.80f, 0.52f);
            _halat.Koyu = new Color(0.52f, 0.33f, 0.16f);
            _halat.Kalinlik = 16f;
            _halat.Hiz = 0f;
            _halat.Bas = _babaUcu;
            _halat.enabled = Katmanlar.Var("baba");
            _simitOn = Katmanlar.Kur(Govde, "simit_on");
            _simitOnYeri = _simitOn.rectTransform.anchoredPosition;
            _balik = Resim("BasindakiBalik", Katmanlar.Gorsel("mama_balik"), Vector2.zero, new Vector2(118f, 118f), KralAlani);
            _balik.rectTransform.anchorMin = _balik.rectTransform.anchorMax = new Vector2(0.5f, 0.93f);
            _balik.gameObject.SetActive(false);

            _govde = Katmanlar.Kur(Govde, "govde", new Vector2(0.5f, 0.06f));
            _govdeEkseni = _govde.rectTransform.anchoredPosition;
            var boyun = Katmanlar.Yer("boyun");
            for (int i = 0; i < BoyunSayisi; i++)
            {
                _boyun[i] = Resim("Boyun" + i, Katmanlar.Gorsel("boyun"), Omuz, boyun.size).rectTransform;
            }

            _kanat = Katmanlar.Kur(Govde, "kanat", new Vector2(0.32f, 0.82f));
            _kafa = Grup("Kafa", Mentese);
            _cene = UiAraclari.Ac("Cene", _kafa);
            _cene.anchorMin = _cene.anchorMax = new Vector2(0.5f, 0f);
            _cene.sizeDelta = Vector2.zero;
            _kese = Parca(_cene, Mentese, "kese", new Vector2(0.55f, 0.92f));
            Parca(_cene, Mentese, "alt_gaga");
            Parca(_kafa, Mentese, "kafa");
            var goz = Katmanlar.Yer("goz_kapagi");
            var yakin = goz.center - Mentese;
            var uzak = yakin + new Vector2(-72f, 3f);
            _bebek2 = Resim("Bebek2", SunumDokulari.GozBebegi, uzak, new Vector2(30f, 30f), _kafa);
            _bebek1 = Resim("Bebek1", SunumDokulari.GozBebegi, yakin, new Vector2(35f, 35f), _kafa);
            _kapak2 = Kapak("Kapak2", uzak, goz.size * 0.80f);
            _kapak1 = Kapak("Kapak1", yakin, goz.size);
            _hedef = UiAraclari.Ac("GagaHedefi", _cene);
            _hedef.anchorMin = _hedef.anchorMax = new Vector2(0.5f, 0f);
            _hedef.sizeDelta = Vector2.zero;
            _hedef.anchoredPosition = new Vector2(-150f, 14f);

            _damla = Parcaciklar("Damlalar", SunumDokulari.Damla, 70);
            _tuy = Parcaciklar("Tuyler", Katmanlar.Gorsel("tuy"), 30);
            _nefes = Parcaciklar("Nefes", SunumDokulari.YumusakNokta, 60);
            _pul = Parcaciklar("Pullar", SunumDokulari.YumusakNokta, 60);
            Katmanlar.Kur(Govde, "on");
        }

        private Image Kapak(string ad, Vector2 yer, Vector2 boy)
        {
            var kapak = Resim(ad, Katmanlar.Gorsel("goz_kapagi"), yer, boy, _kafa);
            kapak.type = Image.Type.Filled;
            kapak.fillMethod = Image.FillMethod.Vertical;
            kapak.fillOrigin = (int)Image.OriginVertical.Top;
            return kapak;
        }

        // ------------------------------------------------------------------ Olaylar

        protected override void HedefKondu()
        {
            // "Hop": gaga kapanır, lokma boyundan aşağı iner, kese şişer.
            _isir = 1f;
            _lokma = 0f;
            _keseVurgu = 1f;
            var agiz = AgizYeri;
            _pul.At(
                new ParcacikAtisi
                {
                    Konum = agiz, Yayilma = new Vector2(30f, 14f), Aci = 90f, AciYayilma = 120f, Hiz = 230f, HizYayilma = 90f, Omur = 0.5f,
                    OmurYayilma = 0.12f, Boy = 17f, BoyYayilma = 6f, Yercekimi = 700f, SonBoy = 0.6f,
                    Renk = new Color(1f, 0.76f, 0.4f), SonRenk = new Color(0.95f, 0.55f, 0.3f, 0.4f),
                }, 7);
            Ses("yutkunma", 1f + (0.06f * Asama) + Random.Range(-0.05f, 0.05f), 0.6f);
        }

        /// <summary>Gaganın içi (sahne koordinatı).</summary>
        private Vector2 AgizYeri =>
            Mentese + _yer + (Vector2)(Quaternion.Euler(0f, 0f, _aci + (_ac * 0.5f)) * new Vector2(-190f, -14f));

        protected override void AsamaGecti(int asama, bool son)
        {
            if (son)
            {
                _cirp = 1f;
                Ses("gaklama", 1.05f, 0.6f);
                TuySac(4);
            }
        }

        private void TuySac(int adet)
        {
            _tuy.At(
                new ParcacikAtisi
                {
                    Konum = new Vector2(430f, 460f), Yayilma = new Vector2(110f, 60f), Aci = 100f, AciYayilma = 60f, Hiz = 190f, HizYayilma = 80f,
                    Omur = 1.9f, OmurYayilma = 0.4f, Boy = 46f, BoyYayilma = 14f, Yercekimi = 130f, Direnc = 1.4f, Donme = 150f, SonBoy = 0.9f,
                    Renk = Color.white, SonRenk = new Color(1f, 1f, 1f, 0.8f),
                }, adet);
        }

        protected override void GeriItildi(float guc)
        {
            _cirp = Mathf.Max(_cirp, guc);
            SeyrekSes(ref _sakirti, "gaga_sakirti", 0.3f, Random.Range(0.92f, 1.08f), 0.35f + (0.35f * guc));
            if (guc > 0.8f)
            {
                TuySac(3);
            }
        }

        // ------------------------------------------------------------------ Çizim

        protected override void Ciz(float dt)
        {
            Vector2 yer;
            float aci, ac, kapak;
            switch (Evre)
            {
                case SahneEvresi.Kazanma:
                    KazanmayiCiz(dt, out yer, out aci, out ac, out kapak);
                    break;
                case SahneEvresi.Kaybetme:
                    KaybetmeyiCiz(dt, out yer, out aci, out ac, out kapak);
                    break;
                default:
                    OyundaDur(dt, out yer, out aci, out ac, out kapak);
                    break;
            }

            float hiz = Evre == SahneEvresi.Kaybetme || Evre == SahneEvresi.Kazanma ? 18f : 11f;
            float k = 1f - Mathf.Exp(-dt * hiz);
            if (dt <= 0f)
            {
                k = 1f;
            }

            _yer = Vector2.Lerp(_yer, yer, k);
            _aci = Mathf.Lerp(_aci, aci, k);
            _ac = Mathf.Lerp(_ac, ac, k);
            _kapak = Mathf.Lerp(_kapak, kapak, k);
            KuklayiCiz(dt);
            Parla(dt);
            _damla.Ilerlet(dt);
            _tuy.Ilerlet(dt);
            _nefes.Ilerlet(dt);
            _pul.Ilerlet(dt);
            _halat.Ilerlet(dt);
            if (Kral != null)
            {
                Kral.Renk = Color.Lerp(Color.white, new Color(0.78f, 0.88f, 1f), _islak);
            }
        }

        private void OyundaDur(float dt, out Vector2 yer, out float aci, out float ac, out float kapak)
        {
            // Boynu yılan gibi salınarak uzar; yaklaştıkça gagası açılır.
            float y = Yakinlik;
            yer = Vector2.Lerp(new Vector2(92f, 34f), new Vector2(-92f, -86f), y);
            yer += new Vector2(Mathf.Sin(Zaman * 1.7f) * 9f, Mathf.Sin(Zaman * 2.3f) * 8f);
            yer += new Vector2(96f, 44f) * Tepme;
            aci = Mathf.Lerp(-4f, 7f, y) + (Mathf.Sin(Zaman * 1.3f) * 2f) - (15f * Tepme);
            ac = Mathf.Lerp(5f, 30f, Yumusat(y)) + (3f * Mathf.Sin(Zaman * 5.1f) * y);
            kapak = Mathf.Lerp(0.30f, 0.04f, D);
            if (Bant == 2)
            {
                // Dibindeyken şap şap: ağzı sulanır.
                ac += 7f * Mathf.Max(0f, Mathf.Sin(Zaman * 9f));
            }

            if (Evre == SahneEvresi.Giris)
            {
                float giris = Yumusat(Mathf.Clamp01((EvreZamani - 0.3f) / 0.9f));
                yer = Vector2.Lerp(new Vector2(330f, 120f), yer, giris);
                if (Gecti(0.95f))
                {
                    Ses("gaklama", 1f, 0.8f);
                    _cirp = 1f;
                    TuySac(3);
                }

                float gak = Mathf.Sin(Pay(0.95f, 0.45f) * Mathf.PI);
                ac += 24f * gak;
                aci -= 10f * gak;
            }

            _isir = Mathf.MoveTowards(_isir, 0f, dt / 0.26f);
            ac *= 1f - Mathf.Clamp01(Mathf.Sin(_isir * Mathf.PI) * 1.3f);

            KralAlani.anchoredPosition = new Vector2(KralX, Ayak);
            float asil = Mathf.Sin(Zaman * 4.4f);
            SimidiKoy(new Vector2(asil * 4f, 0f), asil * 1.6f, 1f);
            _halat.Son = new Vector2(_simitOnYeri.x - 150f + (asil * 4f), _simitOnYeri.y + 14f);
            _halat.Sarkma = 16f - (5f * asil);
        }

        private void SimidiKoy(Vector2 kay, float aci, float boy)
        {
            var donus = Quaternion.Euler(0f, 0f, aci);
            _simitArka.rectTransform.anchoredPosition = _simitArkaYeri + kay;
            _simitOn.rectTransform.anchoredPosition = _simitOnYeri + kay;
            _simitArka.rectTransform.localRotation = _simitOn.rectTransform.localRotation = donus;
            _simitArka.rectTransform.localScale = _simitOn.rectTransform.localScale = new Vector3(boy, boy, 1f);
        }

        /// <summary>Kuklayı duruşa göre dizer: gövde, boyun dilimleri, kafa, çene, göz ve kanat.</summary>
        private void KuklayiCiz(float dt)
        {
            _cirp = Mathf.MoveTowards(_cirp, 0f, dt / 0.7f);
            _keseVurgu = Mathf.MoveTowards(_keseVurgu, 0f, dt / 0.45f);
            _gobek = Mathf.Lerp(_gobek, P, 1f - Mathf.Exp(-dt * 5f));

            // Göbek mamayla büyür, soluk alıp verir.
            float soluk = Mathf.Sin(Zaman * 2.2f) * 0.012f;
            float sis = 0.05f * Mathf.Sin(Mathf.Clamp01((_lokma - 0.8f) / 0.4f) * Mathf.PI);
            float en = 1f + (0.24f * _gobek) + soluk + sis;
            float boy = 1f + (0.10f * _gobek) - soluk + (sis * 0.5f);
            _govde.rectTransform.localScale = new Vector3(en, boy, 1f);
            var omuz = _govdeEkseni + Vector2.Scale(Omuz - _govdeEkseni, new Vector2(en, boy));

            _kafa.anchoredPosition = Mentese + _yer;
            _kafa.localRotation = Quaternion.Euler(0f, 0f, _aci);
            _cene.localRotation = Quaternion.Euler(0f, 0f, _ac);
            float kv = Mathf.Sin(_keseVurgu * Mathf.PI);
            _kese.rectTransform.localScale = new Vector3(1f + (0.05f * _gobek) + (0.05f * kv), Mathf.Lerp(0.72f, 1.16f, _gobek) + (0.20f * kv) + _keseEk, 1f);
            _kese.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (Mathf.Sin(Zaman * 3.1f) * 2f) + _keseAcisi);

            var ense = Mentese + _yer + (Vector2)(Quaternion.Euler(0f, 0f, _aci) * (Vector3)(Ense - Mentese));
            float uzak = Mathf.Clamp01(((ense - omuz).magnitude - 120f) / 240f);
            var c1 = omuz + Vector2.Lerp(new Vector2(-75f, 45f), new Vector2(-60f, 75f), uzak);
            var c2 = ense + Vector2.Lerp(new Vector2(-40f, -60f), new Vector2(95f, -45f), uzak);
            if (_lokma >= 0f)
            {
                _lokma += dt / 0.55f;
                if (_lokma > 1.4f)
                {
                    _lokma = -1f;
                }
            }

            for (int i = 0; i < BoyunSayisi; i++)
            {
                float s = i / (float)(BoyunSayisi - 1);
                float u = 1f - s;
                _boyun[i].anchoredPosition = (u * u * u * omuz) + (3f * u * u * s * c1) + (3f * u * s * s * c2) + (s * s * s * ense);

                // Lokma kafadan gövdeye iner.
                float l = _lokma >= 0f ? Mathf.Exp(-Mathf.Pow((s - (1f - _lokma)) * 6f, 2f)) : 0f;
                float b = Mathf.Lerp(1.02f, 0.92f, s) * (1f + (0.24f * l));
                _boyun[i].localScale = new Vector3(b, b, 1f);
            }

            float cirp = _cirp * Mathf.Sin(_cirp * 26f);
            _kanat.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (cirp * 24f) + (Mathf.Sin(Zaman * 2.2f) * 1.4f) + _kanatEk);

            GozuCiz();
        }

        private float _keseEk, _keseAcisi, _kanatEk;
        private float _sasi = 1f;

        private void GozuCiz()
        {
            // Hafif şaşı: iki göz de kralda; itilince gözleri döner.
            var bak = new Vector2(-9f, Mathf.Lerp(-2f, -7f, D));
            if (Tepme > 0.25f)
            {
                float a = Zaman * 22f;
                bak = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 9f;
            }

            _bebek1.rectTransform.anchoredPosition = _kapak1.rectTransform.anchoredPosition + bak + new Vector2(-3f * _sasi, 0f);
            _bebek2.rectTransform.anchoredPosition = _kapak2.rectTransform.anchoredPosition + (bak * 0.8f) + new Vector2(6f * _sasi, 0f);
            float iri = Mathf.Lerp(0.9f, 1.22f, D);
            _bebek1.rectTransform.localScale = _bebek2.rectTransform.localScale = new Vector3(iri, iri, 1f);

            float kirp = Mathf.Repeat(Zaman, 4.1f);
            float kapali = kirp < 0.18f ? 1f - Mathf.Abs((kirp / 0.09f) - 1f) : 0f;
            _kapak1.fillAmount = Mathf.Max(_kapak, kapali);
            _kapak2.fillAmount = Mathf.Max(_kapak, kapali);
        }

        /// <summary>Denizde ışıltılar; ağzı sulanan pelikandan damlalar.</summary>
        private void Parla(float dt)
        {
            _pirilti += dt * 7f;
            while (_pirilti >= 1f)
            {
                _pirilti -= 1f;
                _pul.At(
                    new ParcacikAtisi
                    {
                        Konum = new Vector2(Random.Range(-640f, 640f), Random.Range(225f, 330f)), Aci = 0f, Hiz = 8f, Omur = 0.9f, OmurYayilma = 0.3f,
                        Boy = 15f, BoyYayilma = 7f, SonBoy = 1f, Renk = new Color(1f, 1f, 1f, 0.8f), SonRenk = new Color(1f, 1f, 1f, 0f),
                    }, 1);

                if (Evre == SahneEvresi.Oyun && D > 0.5f && Random.value < 0.6f)
                {
                    _damla.At(
                        new ParcacikAtisi
                        {
                            Konum = AgizYeri + new Vector2(Random.Range(-90f, 30f), -20f), Aci = 270f, Hiz = 30f, Omur = 0.8f, Boy = 17f, BoyYayilma = 5f,
                            Yercekimi = 780f, SonBoy = 0.9f, YoneBak = true, Taban = 130f, Renk = Color.white, SonRenk = Color.white,
                        }, 1);
                }
            }
        }

        // ------------------------------------------------------------------ Son gösterileri

        /// <summary>
        /// Son lokmayla karnı doyar: göbeği gerilir, koca bir geğirti gelir, esintisiyle simit patlayıp balon gibi uçar.
        /// Kral hoplar; pelikan gözleri yarı kapalı, karnını okşar.
        /// </summary>
        private void KazanmayiCiz(float dt, out Vector2 yer, out float aci, out float ac, out float kapak)
        {
            float t = EvreZamani;
            float sis = Yumusat(Pay(0.1f, 0.55f)) * (1f - Yumusat(Pay(0.78f, 0.2f)));
            float gegir = Pay(0.78f, 0.55f);
            float g = Mathf.Sin(gegir * Mathf.PI);
            yer = Vector2.Lerp(new Vector2(40f, 40f), new Vector2(110f, 6f), Yumusat(Pay(1.4f, 0.8f)));
            yer += new Vector2(60f * sis, 30f * sis) + new Vector2(-150f * g, -24f * g);
            aci = (-12f * sis) + (5f * g) + (Mathf.Sin(t * 2f) * 2f);
            ac = 4f + (36f * g);
            kapak = t < 0.78f ? 0f : Mathf.Lerp(0f, 0.62f, Pay(1.3f, 0.5f));
            _keseEk = 0.30f * sis;
            _kanatEk = Yumusat(Pay(1.7f, 0.35f)) * (12f + (9f * Mathf.Sin(t * 7f)));
            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Korku);
            }

            if (Gecti(0.8f))
            {
                Ses("gegirme", 1f, 1f);
                Sars(12f);
                TuySac(6);
            }

            if (t > 0.86f && t < 1.26f)
            {
                // Soluk, atılan gaganın ucundan sürekli çıkar ve krala eser.
                _birikim += dt * 75f;
                while (_birikim >= 1f)
                {
                    _birikim -= 1f;
                    _nefes.At(
                        new ParcacikAtisi
                        {
                            Konum = AgizYeri + new Vector2(-30f, 0f), Yayilma = new Vector2(16f, 26f), Aci = 194f, AciYayilma = 15f, Hiz = 900f,
                            HizYayilma = 260f, Omur = 0.75f, OmurYayilma = 0.2f, Boy = 62f, BoyYayilma = 24f, Direnc = 1.5f, SonBoy = 2f,
                            Renk = new Color(0.96f, 1f, 0.86f, 0.62f), SonRenk = new Color(1f, 1f, 0.95f, 0f),
                        }, 1);
                }
            }

            // Esinti kralı geriye yatırır; simit çekilen bir balon gibi kıvrıla kıvrıla uçar.
            float ruzgar = Mathf.Sin(Pay(0.85f, 0.6f) * Mathf.PI);
            float ucus = Mathf.Max(0f, t - 1.05f);
            if (Gecti(1.05f))
            {
                Ses("simit_patlama", 1f, 0.95f);
                _halat.color = new Color(1f, 1f, 1f, 0f);
                _pul.At(
                    new ParcacikAtisi
                    {
                        Konum = _simitOnYeri, Yayilma = new Vector2(120f, 20f), Aci = 90f, AciYayilma = 180f, Hiz = 420f, HizYayilma = 160f, Omur = 0.6f,
                        OmurYayilma = 0.15f, Boy = 34f, BoyYayilma = 12f, Direnc = 2f, Yercekimi = 300f, SonBoy = 0.3f, Renk = Color.white,
                        SonRenk = new Color(1f, 0.4f, 0.4f, 0f),
                    }, 20);
            }

            if (ucus <= 0f)
            {
                SimidiKoy(new Vector2(-14f * ruzgar, 0f), -6f * ruzgar, 1f + (0.10f * Mathf.Sin(Pay(0.85f, 0.2f) * Mathf.PI)));
                _halat.Son = new Vector2(_simitOnYeri.x - 150f, _simitOnYeri.y + 14f);
            }
            else
            {
                SimidiKoy(
                    new Vector2((-190f * ucus) + (70f * Mathf.Sin(ucus * 9f)), (900f * ucus) + (46f * Mathf.Sin(ucus * 13f))),
                    ucus * 620f, Mathf.Max(0.05f, 1f - (0.75f * ucus)));
                bool gorunur = ucus < 1.1f;
                _simitArka.enabled = gorunur && _simitArka.sprite != null;
                _simitOn.enabled = gorunur && _simitOn.sprite != null;
            }

            if (Gecti(1.3f))
            {
                KralaHal(KralHali.Rahat);
            }

            if (Gecti(1.95f))
            {
                KralaHal(KralHali.Sevinc);
            }

            if (Gecti(3.1f))
            {
                KralaHal(KralHali.Tesekkur);
                Ses("gaklama", 0.85f, 0.4f);
            }

            float hop = Pay(1.95f, 0.8f);
            KralAlani.anchoredPosition = new Vector2(
                Mathf.Lerp(KralX, -120f, Yumusat(hop)) - (20f * ruzgar), Ayak + (56f * Mathf.Abs(Mathf.Sin(hop * Mathf.PI * 2f))));
            KralAlani.localRotation = Quaternion.Euler(0f, 0f, 8f * ruzgar);
        }

        /// <summary>
        /// Geri çekilip atılır, kralı kepçeler; kesesi debelenir. Tadını beğenmez, yüzünü buruşturur ve onu iskeleye tükürür:
        /// kral ıslak, başında balık kurabiyesi.
        /// </summary>
        private void KaybetmeyiCiz(float dt, out Vector2 yer, out float aci, out float ac, out float kapak)
        {
            const float Yutma = 0.46f;
            const float Tukurme = 1.95f;
            float t = EvreZamani;
            kapak = 0f;
            if (t < 0.24f)
            {
                yer = new Vector2(-10f, 70f);
                aci = -14f;
                ac = 44f;
            }
            else if (t < Yutma)
            {
                yer = new Vector2(-232f, -96f);
                aci = 10f;
                ac = t < 0.36f ? 40f : 4f;
            }
            else if (t < 1.45f)
            {
                // Kafasını kaldırır, kese içinde kral debelenir.
                yer = new Vector2(10f, 66f) + new Vector2(10f * Mathf.Sin(t * 19f), 7f * Mathf.Sin(t * 23f));
                aci = -20f + (5f * Mathf.Sin(t * 17f));
                ac = 6f + (4f * Mathf.Abs(Mathf.Sin(t * 21f)));
                kapak = 0.45f;
            }
            else if (t < Tukurme - 0.12f)
            {
                // "Iyy": gözleri faltaşı, geri yaslanır.
                yer = new Vector2(58f, 84f) + new Vector2(5f * Mathf.Sin(t * 44f), 0f);
                aci = -24f;
                ac = 3f;
            }
            else if (t < Tukurme + 0.3f)
            {
                // Kafa öne savrulur, gaga açılır; kral tam o anda çıkar.
                yer = new Vector2(-116f, 4f);
                aci = 4f;
                ac = 46f;
            }
            else
            {
                yer = new Vector2(84f, 30f);
                aci = -3f + (2f * Mathf.Sin(t * 2f));
                ac = 5f;
                kapak = 0.5f;
            }

            _sasi = t > 1.45f && t < Tukurme ? 2.6f : 1f;
            bool icinde = t >= Yutma && t < Tukurme;
            float dolu = icinde ? 1f : 0f;
            _keseEk = Mathf.MoveTowards(_keseEk, dolu * (0.75f + (0.12f * Mathf.Sin(t * 26f))), dt * 7f);
            _keseAcisi = dolu * 9f * Mathf.Sin(t * 18f);

            if (Gecti(0.02f))
            {
                KralaHal(KralHali.Korku);
                Ses("gaklama", 1.1f, 0.8f);
            }

            if (Gecti(Yutma))
            {
                Ses("gaga_sakirti", 0.9f, 1f);
                Ses("yutkunma", 0.8f, 1f);
                Sars(18f);
                KralAlani.gameObject.SetActive(false);
                _simitArka.gameObject.SetActive(false);
                _simitOn.gameObject.SetActive(false);
                _halat.color = new Color(1f, 1f, 1f, 0f);
                TuySac(5);
            }

            if (t < Yutma)
            {
                // Gaga kapanırken ağza çekilir.
                float cek = Yumusat(Pay(0.30f, 0.12f));
                KralAlani.anchoredPosition = Vector2.Lerp(new Vector2(KralX, Ayak), AgizYeri - new Vector2(0f, 47f), cek);
                float b = Mathf.Lerp(1f, 0.22f, cek);
                KralAlani.localScale = new Vector3(b, b, 1f);

                // Simit de kralla birlikte küçülüp ağza girer; halatı gevşeyip silinir.
                var ayak = new Vector2(KralX, Ayak);
                _simitArka.rectTransform.anchoredPosition = KralAlani.anchoredPosition + ((_simitArkaYeri - ayak) * b);
                _simitOn.rectTransform.anchoredPosition = KralAlani.anchoredPosition + ((_simitOnYeri - ayak) * b);
                _simitArka.rectTransform.localScale = _simitOn.rectTransform.localScale = new Vector3(b, b, 1f);
                _halat.Son = _simitOn.rectTransform.anchoredPosition + (new Vector2(-150f, 14f) * b);
                _halat.color = new Color(1f, 1f, 1f, 1f - cek);
            }

            if (Gecti(1.0f))
            {
                Ses("yutkunma", 1.2f, 0.5f);
            }

            if (Gecti(Tukurme))
            {
                Ses("tukurme", 1f, 1f);
                _tukurmeYeri = AgizYeri - new Vector2(0f, 100f);
                KralAlani.gameObject.SetActive(true);
                _balik.gameObject.SetActive(_balik.sprite != null);
                KralaHal(KralHali.Korku);
                _islak = 1f;
            }

            if (t > Tukurme + 0.04f && t < Tukurme + 0.3f)
            {
                _birikim += dt * 130f;
                while (_birikim >= 1f)
                {
                    _birikim -= 1f;
                    _damla.At(
                        new ParcacikAtisi
                        {
                            Konum = AgizYeri + new Vector2(-40f, 0f), Yayilma = new Vector2(20f, 20f), Aci = 188f, AciYayilma = 24f, Hiz = 620f,
                            HizYayilma = 240f, Omur = 0.8f, OmurYayilma = 0.2f, Boy = 27f, BoyYayilma = 10f, Yercekimi = 1300f, SonBoy = 0.7f, YoneBak = true,
                            Taban = 118f, Renk = Color.white, SonRenk = Color.white,
                        }, 1);
                }
            }

            if (t >= Tukurme)
            {
                float u = Pay(Tukurme, 0.5f);
                var bas = _tukurmeYeri;
                var son = new Vector2(KralX - 20f, Ayak);
                var p = Vector2.Lerp(bas, son, u);
                p.y += 4f * 90f * u * (1f - u);
                float b = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(u * 1.6f));

                // Ayaklarının değil gövdesinin çevresinde takla atar.
                var donus = Quaternion.Euler(0f, 0f, 360f * u);
                var govde = new Vector3(0f, 200f * b);
                KralAlani.anchoredPosition = p + (Vector2)(govde - (donus * govde));
                KralAlani.localRotation = donus;
                float ez = Mathf.Sin(Pay(Tukurme + 0.5f, 0.3f) * Mathf.PI) * 0.16f;
                KralAlani.localScale = new Vector3(b * (1f + ez), b * (1f - ez), 1f);
                _balik.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f + (6f * Mathf.Sin(t * 6f)));
                if (Gecti(Tukurme + 0.5f))
                {
                    KralaHal(KralHali.Sersem);
                    Ses("su_damla", 0.8f, 0.9f);
                    Sars(10f);
                }

                if (Gecti(Tukurme + 1.25f))
                {
                    KralaHal(KralHali.Uzgun);
                }
            }
        }
    }
}
