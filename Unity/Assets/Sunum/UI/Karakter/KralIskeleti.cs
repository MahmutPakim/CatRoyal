using System;
using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Karakter
{
    /// <summary>
    /// Kral kedinin eklemli bedeni. Kafa, kulaklar, taç, göz akı, iris, kapaklar, kaşlar, ağızlar, iki parçalı kollar,
    /// patiler, gövde, bacaklar, kuyruk ve pelerin ayrı parçalardır (<c>ui/kral_parcalar</c>, üreten:
    /// <c>Araclar/GorselUret/kral_parcala.py</c>); hepsi tek ağda, tek çizim çağrısında çizilir. Duruşlar yaylarla
    /// hedefe gider; kulak, taç, kuyruk ve pelerin gövdenin hızına gecikmeli uyar. Koordinatlar çizimin kendi
    /// birimidir: y aşağı, zemin <see cref="Zemin"/>, orta <see cref="Orta"/>.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class KralIskeleti : MaskableGraphic
    {
        private const float Orta = 965.5f;
        private const float Zemin = 1664f;
        private const float KalcaY = 1440f;
        private const float DirsekY = 1097f;

        /// <summary>Çerçevenin yüksekliği, çizim birimi (taç ucundan zemine 1400 + pay).</summary>
        private const float CerceveBoyu = 1468f;

        /// <summary>Doku parçaları; adları kral_parcalar.json ile aynıdır.</summary>
        private enum P
        {
            pelerin, kuyruk, bacak, govde, yaka, kafa, tac, kulak_sol, kulak_sag, kas_sol, kas_sag,
            goz_aki, iris, kapak_ust, kapak_alt, goz_mutlu_sol, goz_mutlu_sag,
            agiz_gulen, agiz_kahkaha, agiz_uzgun, agiz_kapali, agiz_korku,
            ust_kol_sol, ust_kol_sag, on_kol_sol, on_kol_sag, el_sol, el_sag, apolet_sol, apolet_sag, pati, yumruk,
            Sayi,
        }

        private enum El
        {
            Dogal,
            Pati,
            Yumruk,
        }

        /// <summary>Yaylı kanallar.</summary>
        private enum K
        {
            GovdeX, GovdeY, Egim, EnBoy, Gogus,
            BasAci, BasX, BasY, BakX, BakY,
            OmuzSol, DirsekSol, BilekSol, OmuzSag, DirsekSag, BilekSag, OmuzKalk, KolBoy,
            GozX, GozY, IrisBoy, KapakUst, KapakAlt, KapakAci,
            KasY, KasAci, AgizX, AgizY,
            KulakAci, Kuyruk,
            Sayi,
        }

        [Serializable]
        private sealed class ParcaKaydi
        {
            public string ad;
            public float u, v, w, h, x, y;
        }

        [Serializable]
        private sealed class Kayit
        {
            public float en, boy, olcek;
            public ParcaKaydi[] parcalar;
        }

        private struct Parca
        {
            public float X, Y, W, H;
            public Rect Uv;
        }

        /// <summary>2x3 dönüşüm.</summary>
        private struct Don
        {
            public float A, B, C, D, X, Y;

            public static readonly Don Birim = new Don { A = 1f, D = 1f };

            public void Uygula(ref float x, ref float y)
            {
                float nx = (A * x) + (B * y) + X;
                y = (C * x) + (D * y) + Y;
                x = nx;
            }

            /// <summary>Önce <paramref name="ic"/>, sonra <paramref name="dis"/>.</summary>
            public static Don Carp(in Don dis, in Don ic) => new Don
            {
                A = (dis.A * ic.A) + (dis.B * ic.C),
                B = (dis.A * ic.B) + (dis.B * ic.D),
                C = (dis.C * ic.A) + (dis.D * ic.C),
                D = (dis.C * ic.B) + (dis.D * ic.D),
                X = (dis.A * ic.X) + (dis.B * ic.Y) + dis.X,
                Y = (dis.C * ic.X) + (dis.D * ic.Y) + dis.Y,
            };

            /// <summary>Eksen çevresinde ölçek + dönme (artı açı saat yönü), sonra kaydırma.</summary>
            public static Don Eksen(float ex, float ey, float derece, float sx = 1f, float sy = 1f, float dx = 0f, float dy = 0f)
            {
                float r = derece * Mathf.Deg2Rad;
                float s = Mathf.Sin(r), c = Mathf.Cos(r);
                var d = new Don { A = c * sx, B = -s * sy, C = s * sx, D = c * sy };
                d.X = ex + dx - ((d.A * ex) + (d.B * ey));
                d.Y = ey + dy - ((d.C * ex) + (d.D * ey));
                return d;
            }
        }

        private struct Yay
        {
            public float Deger, Hiz;

            /// <summary>Yarı örtük yay adımı: büyük karede de patlamaz.</summary>
            public void Git(float hedef, float frekans, float sonum, float dt)
            {
                float w = frekans * 2f * Mathf.PI;
                float f = 1f + (2f * dt * sonum * w);
                float ww = w * w;
                float dww = dt * ww;
                float ddww = dt * dww;
                float det = 1f / (f + ddww);
                float x = ((f * Deger) + (dt * Hiz) + (ddww * hedef)) * det;
                Hiz = (Hiz + (dww * (hedef - Deger))) * det;
                Deger = x;
            }
        }

        private static readonly float[] KuyrukX = { 1190f, 1300f, 1420f, 1478f };
        private static readonly float[] KuyrukY = { 1535f, 1572f, 1540f, 1440f };

        private Texture _doku;
        private readonly Parca[] _parca = new Parca[(int)P.Sayi];
        private readonly float[] _hedef = new float[(int)K.Sayi];
        private readonly Yay[] _yay = new Yay[(int)K.Sayi];
        private readonly float[] _kuyrukAci = new float[4];

        private Yay _tac, _tacAci, _kulakSol, _kulakSag, _etek, _etekAc, _govdeGecikme;
        private El _elSol, _elSag;
        private float _elPopSol, _elPopSag;
        private bool _kolOnde, _kollarBasOnunde;
        private P _agiz = P.agiz_gulen, _oncekiAgiz = P.agiz_gulen;
        private float _agizGecis = 1f;
        private float _mutluGoz;
        private bool _mutluIstenen;
        private float _titreme;
        private float _oncekiZiplama, _oncekiX;
        private float _t, _h;
        private KralHali _hal;
        private bool _ilk = true;

        // Bakış: göz önce sıçrar, baş arkasından gelir.
        private Vector2 _bakis, _basBakisi;
        private float _bakisaKalan = 1f;
        private float _disBakisKalan;

        // Boştayken arada bir oynanan küçük hareket.
        private int _oyun = -1;
        private float _oyunZamani, _oyuna = 3.5f;

        private Don _kok, _govde, _bas;
        private float _olcek, _solX, _altY;

        /// <summary>Gözler gülerek kapalı ya da kapanıp açılıyor.</summary>
        public bool GozlerGuluyor => _mutluIstenen || _mutluGoz > 0f;

        /// <summary>Göz kapanması 0-1 (kırpma).</summary>
        public float Kirpma { get; set; }

        /// <summary>"Olmaz" baş sallaması: 1'den 0'a söner.</summary>
        public float Hayir { get; set; }

        /// <summary>Kulak seğirmesi başlatır; + sağ, - sol.</summary>
        public void KulakOynat(float yan)
        {
            if (yan > 0f)
            {
                _kulakSag.Hiz += 420f;
            }
            else
            {
                _kulakSol.Hiz += 420f;
            }
        }

        /// <summary>
        /// Madalyon gibi yalnız başı ve göğsü gösteren dar çerçeve: zıplama kısalır, havaya kalkan kollar yana açılmak
        /// yerine başın iki yanında dikilir.
        /// </summary>
        public bool Bust { get; set; }

        /// <summary>Yerden yükseklik, çerçeve boyuna oran.</summary>
        public float Ziplama { get; private set; }

        /// <summary>Çerçevenin kenarı, tuval birimi.</summary>
        public float Boy
        {
            get
            {
                var r = rectTransform.rect;
                return Mathf.Min(r.width, r.height);
            }
        }

        public override Texture mainTexture => _doku != null ? _doku : s_WhiteTexture;

        /// <summary>Parça dokusunu ve yerleşim kaydını bağlar; kayıt eksikse false.</summary>
        public bool Yukle(Texture doku, string json)
        {
            var kayit = JsonUtility.FromJson<Kayit>(json);
            if (doku == null || kayit?.parcalar == null)
            {
                return false;
            }

            int bulunan = 0;
            foreach (var p in kayit.parcalar)
            {
                if (!Enum.TryParse(p.ad, out P ad))
                {
                    continue;
                }

                bulunan++;
                _parca[(int)ad] = new Parca
                {
                    X = p.x / kayit.olcek,
                    Y = p.y / kayit.olcek,
                    W = p.w / kayit.olcek,
                    H = p.h / kayit.olcek,
                    Uv = Rect.MinMaxRect(p.u / kayit.en, 1f - ((p.v + p.h) / kayit.boy), (p.u + p.w) / kayit.en, 1f - (p.v / kayit.boy)),
                };
            }

            _doku = doku;
            SetMaterialDirty();
            return bulunan == (int)P.Sayi;
        }

        /// <summary>Gözünü bir yöne çevirir (x sağ, y yukarı, -1..1); süre bitince kendi hâline döner.</summary>
        public void Bak(Vector2 yon, float sure)
        {
            _bakis = Vector2.ClampMagnitude(yon, 1.2f);
            _basBakisi = _bakis;
            _disBakisKalan = sure;
        }

        /// <summary>Bir gözün altı, bu nesnenin yerel uzayında (gözyaşı için).</summary>
        public Vector2 GozAlti(float yan)
        {
            float x = Orta + (yan * 118f), y = 668f;
            KafaBuk(ref x, ref y);
            _bas.Uygula(ref x, ref y);
            return Yerel(x, y);
        }

        /// <summary>Alnın yanı (ter için).</summary>
        public Vector2 Alin(float yan)
        {
            float x = Orta + (yan * 235f), y = 480f;
            _bas.Uygula(ref x, ref y);
            return Yerel(x, y);
        }

        private Vector2 Yerel(float x, float y) => new Vector2(_solX + ((x - Orta) * _olcek), _altY + ((Zemin - y) * _olcek));

        // ------------------------------------------------------------------ Canlandırma

        public void Ilerlet(KralHali hal, float zaman, float halZamani, float dt)
        {
            if (hal != _hal)
            {
                _hal = hal;
                _oyun = -1;
                _oyuna = UnityEngine.Random.Range(3f, 6f);
                _bakisaKalan = 0f;
            }

            _t = zaman;
            _h = halZamani;
            _hizliSaat += dt * (1f + (0.5f * Mathf.Clamp01(Zorlanma)));
            Hayir = Mathf.MoveTowards(Hayir, 0f, dt / 0.75f);

            BakisiSec(dt);
            Temel();
            switch (_hal)
            {
                case KralHali.Selam: Selam(); break;
                case KralHali.Sevinc: Sevinc(); break;
                case KralHali.Korku: Korku(); break;
                case KralHali.Uzgun: Uzgun(); break;
                case KralHali.Endise: Endise(); break;
                case KralHali.Imdat: Imdat(); break;
                case KralHali.Panik: Panik(); break;
                case KralHali.Usume: Usume(); break;
                case KralHali.Itme: Itme(); break;
                case KralHali.Cirpinma: Cirpinma(); break;
                case KralHali.Sersem: Sersem(); break;
                case KralHali.Rahat: Rahat(); break;
                case KralHali.Tesekkur: Tesekkur(); break;
                default: Bekle(dt); break;
            }

            if (Bust)
            {
                BustaUyarla();
            }

            Ziplama *= 1f - Bagli;

            if (Hayir > 0f)
            {
                float s = Mathf.Sin((1f - Hayir) * Mathf.PI * 5f) * Mathf.Min(1f, Hayir * 2f);
                Koy(K.BakX, s * 1.25f);
                Koy(K.BasAci, s * 3f);
                Koy(K.GozX, 0f);
                Koy(K.KasY, 6f);
                Koy(K.KasAci, -12f);
                AgizSec(P.agiz_kapali);
            }

            YaylariIsle(dt);
            Donusumler();
            SetVerticesDirty();
        }

        private void Koy(K k, float v) => _hedef[(int)k] = v;

        private void Ekle(K k, float v) => _hedef[(int)k] += v;

        private float Al(K k) => _yay[(int)k].Deger;

        private void BakisiSec(float dt)
        {
            if (_disBakisKalan > 0f)
            {
                _disBakisKalan -= dt;
                return;
            }

            _bakisaKalan -= dt;
            if (_bakisaKalan > 0f)
            {
                return;
            }

            // Çoğunlukla oyuncuya, arada çevreye.
            _bakisaKalan = UnityEngine.Random.Range(0.9f, 2.6f);
            _bakis = UnityEngine.Random.value < 0.45f
                ? new Vector2(UnityEngine.Random.Range(-0.12f, 0.12f), UnityEngine.Random.Range(-0.1f, 0.1f))
                : new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-0.45f, 0.5f));
            _basBakisi = _bakis * UnityEngine.Random.Range(0.35f, 0.8f);
        }

        /// <summary>Her hâlin üstüne kurulduğu sakin duruş: nefes, ağırlık aktarma, bakış.</summary>
        private void Temel()
        {
            Array.Clear(_hedef, 0, _hedef.Length);
            float nefes = Mathf.Sin(_t * 2.3f);
            float salinim = Mathf.Sin(_t * 0.85f);
            Koy(K.Gogus, nefes);
            Koy(K.GovdeY, -3f * nefes);
            Koy(K.GovdeX, 7f * salinim);
            Koy(K.Egim, 0.9f * salinim);
            Koy(K.BasAci, (-1.6f * salinim) + (2.2f * Mathf.Sin(_t * 0.53f)) + (3.5f * _basBakisi.x));
            Koy(K.BasY, -2.5f * Mathf.Sin((_t * 2.3f) - 0.7f));
            Koy(K.BakX, _basBakisi.x);
            Koy(K.BakY, -_basBakisi.y);
            Koy(K.GozX, _bakis.x);
            Koy(K.GozY, -_bakis.y);
            Koy(K.OmuzSol, 3f + (3f * Mathf.Sin((_t * 2.3f) - 0.5f)));
            Koy(K.OmuzSag, 3f + (3f * Mathf.Sin((_t * 2.3f) - 0.9f)));
            Koy(K.DirsekSol, -12f + (4f * Mathf.Sin((_t * 2.3f) - 1.1f)));
            Koy(K.DirsekSag, -12f + (4f * Mathf.Sin((_t * 2.3f) - 1.4f)));
            Koy(K.BilekSol, 4f * Mathf.Sin((_t * 2.3f) - 1.9f));
            Koy(K.BilekSag, 4f * Mathf.Sin((_t * 2.3f) - 2.1f));
            Koy(K.IrisBoy, 1f);
            Koy(K.KolBoy, 1f);
            Koy(K.KapakUst, 0.05f);
            Koy(K.KasY, 1.5f * Mathf.Sin(_t * 0.9f));
            Koy(K.AgizX, 1f);
            Koy(K.AgizY, 1f + (0.03f * nefes));
            Koy(K.Kuyruk, 1f);
            _titreme = 0f;
            Ziplama = 0f;
            _mutluIstenen = false;
            _kolOnde = false;
            _kollarBasOnunde = false;
        }

        private void Bekle(float dt)
        {
            Eller(El.Dogal, El.Dogal);
            AgizSec(P.agiz_gulen);

            if (_oyun < 0)
            {
                _oyuna -= dt;
                if (_oyuna <= 0f)
                {
                    _oyun = UnityEngine.Random.Range(0, 4);
                    _oyunZamani = 0f;
                }

                return;
            }

            _oyunZamani += dt;
            float o = _oyunZamani;
            float sure = 2.6f;
            switch (_oyun)
            {
                case 0:
                    // Eller belde, göğüs ileri: gururlu kral.
                    ElBelde(true, true);
                    Koy(K.Gogus, 2.6f);
                    Koy(K.BasY, -9f);
                    Koy(K.BakX, 0.55f * Mathf.Sin(o * 1.9f));
                    Koy(K.BakY, -0.35f);
                    Koy(K.KapakUst, 0.24f);
                    Koy(K.KasY, -8f);
                    AgizSec(P.agiz_kapali);
                    break;
                case 1:
                    // Göbeğini pat patlar.
                    ElOnde(1f, 6f * Mathf.Sin(o * 13f));
                    Eller(El.Yumruk, El.Yumruk);
                    Koy(K.GovdeY, 5f * Mathf.Abs(Mathf.Sin(o * 6.5f)));
                    Koy(K.BasAci, 5f * Mathf.Sin(o * 3.2f));
                    _mutluIstenen = o > 0.35f && o < 2.2f;
                    break;
                case 2:
                    // Müzik varmış gibi iki yana sallanır.
                    float r = Mathf.Sin(o * 5.4f);
                    Koy(K.GovdeX, 20f * r);
                    Koy(K.Egim, 4.5f * r);
                    Koy(K.BasAci, -8f * r);
                    Koy(K.GovdeY, 7f * Mathf.Abs(Mathf.Cos(o * 5.4f)));
                    Koy(K.OmuzSol, 24f + (16f * r));
                    Koy(K.OmuzSag, 24f - (16f * r));
                    Koy(K.DirsekSol, 18f + (20f * r));
                    Koy(K.DirsekSag, 18f - (20f * r));
                    _mutluIstenen = true;
                    sure = 3.2f;
                    break;
                default:
                    // Meraklanıp başını yatırır.
                    float yan = o < 1.4f ? 1f : -1f;
                    Koy(K.BasAci, 11f * yan);
                    Koy(K.BakX, 0.8f * yan);
                    Koy(K.GozX, 1f * yan);
                    Koy(K.GozY, -0.4f);
                    Koy(K.KasY, -9f);
                    Koy(K.KulakAci, -6f);
                    AgizSec(P.agiz_kapali);
                    break;
            }

            if (o > sure)
            {
                _oyun = -1;
                _oyuna = UnityEngine.Random.Range(3.5f, 7f);
            }
        }

        private void Selam()
        {
            // Sağdaki kol havada; ön kol sallanır, bilek geriden gelir, gövde dengeler.
            float s = Mathf.Sin(_h * 11f);
            Koy(K.OmuzSag, 72f + (6f * s));
            Koy(K.DirsekSag, 2f + (27f * s));
            Koy(K.BilekSag, 20f * Mathf.Sin((_h * 11f) - 1.1f));
            Koy(K.OmuzSol, 6f);
            Eller(El.Dogal, El.Pati);
            Koy(K.Egim, -3.5f + (0.8f * s));
            Koy(K.GovdeX, -10f);
            Koy(K.BasAci, 7f + (2.2f * Mathf.Sin(_h * 5.5f)));
            Koy(K.BakX, 0.15f);
            Koy(K.BakY, -0.1f);
            Koy(K.GozX, 0f);
            Koy(K.GozY, 0f);
            Koy(K.GovdeY, 4f * Mathf.Abs(Mathf.Sin(_h * 5.5f)));
            Koy(K.KasY, -7f);
            Koy(K.Kuyruk, 2f);
            Koy(K.AgizY, 1f + (0.05f * Mathf.Sin(_h * 9f)));
            AgizSec(P.agiz_kahkaha);
            _mutluIstenen = _h > 0.55f && _h < 1.35f;
        }

        private void Sevinc()
        {
            // Çömel, sıçra, yaylanarak in; kollar havada yumruk gibi pompalanır.
            float dongu = Mathf.Repeat(_h * 1.55f, 1f);
            int sira = (int)(_h * 1.55f);
            float yan = sira % 2 == 0 ? 1f : -1f;
            float hava = dongu > 0.20f && dongu < 0.76f ? (dongu - 0.20f) / 0.56f : 0f;
            Ziplama = 4f * hava * (1f - hava) * 0.135f;
            if (hava > 0f)
            {
                Koy(K.EnBoy, 0.07f * Mathf.Cos(hava * Mathf.PI * 0.9f));
                Koy(K.Egim, yan * 5f * Mathf.Sin(hava * Mathf.PI));
            }
            else
            {
                Koy(K.EnBoy, dongu <= 0.20f ? -0.10f : -0.08f);
            }

            float pompa = Mathf.Sin(_h * 1.55f * Mathf.PI * 2f);
            Koy(K.OmuzSol, 92f + (16f * pompa));
            Koy(K.OmuzSag, 92f + (16f * pompa));
            Koy(K.DirsekSol, 8f + (18f * Mathf.Sin(_h * 14f)));
            Koy(K.DirsekSag, 8f - (18f * Mathf.Sin(_h * 14f)));
            Koy(K.BilekSol, 12f * Mathf.Sin((_h * 14f) - 1f));
            Koy(K.BilekSag, -12f * Mathf.Sin((_h * 14f) - 1f));
            Koy(K.OmuzKalk, -8f);
            Eller(El.Pati, El.Pati);
            Koy(K.BasAci, yan * 7f * Mathf.Sin(dongu * Mathf.PI));
            Koy(K.BakX, yan * 0.2f);
            Koy(K.BakY, -0.45f);
            Koy(K.KasY, -11f);
            Koy(K.AgizX, 1.05f);
            Koy(K.AgizY, 1.08f + (0.08f * pompa));
            Koy(K.Kuyruk, 2.6f);
            Koy(K.KulakAci, -5f);
            AgizSec(P.agiz_kahkaha);
            _mutluIstenen = Mathf.Repeat(_h, 1.9f) < 1.35f;
        }

        private void Korku()
        {
            // İrkilip havaya sıçrar, çömelip tir tir titrer, gözü çevreyi arar.
            float ilk = Mathf.Clamp01(_h / 0.30f);
            Ziplama = 0.085f * Mathf.Sin(ilk * Mathf.PI);
            bool havada = _h < 0.26f;
            _titreme = havada ? 0f : 1f;
            Koy(K.EnBoy, havada ? 0.13f : -0.055f);
            Koy(K.OmuzKalk, havada ? -22f : -16f);
            if (havada && !Bust)
            {
                Koy(K.OmuzSol, 70f);
                Koy(K.OmuzSag, 70f);
                Koy(K.DirsekSol, 25f);
                Koy(K.DirsekSag, 25f);
                Eller(El.Pati, El.Pati);
            }
            else
            {
                ElAgizda();
                Eller(El.Yumruk, El.Yumruk);
            }

            Koy(K.BasY, havada ? -16f : 12f);
            Koy(K.BasAci, 2f * Mathf.Sin(_h * 3f));
            float ara = Mathf.Sin(_h * 3.4f);
            Koy(K.GozX, havada ? 0f : Mathf.Clamp(ara * 2.2f, -1f, 1f));
            Koy(K.GozY, havada ? 0f : -0.15f);
            Koy(K.BakX, havada ? 0f : 0.35f * ara);
            Koy(K.BakY, 0.1f);
            Koy(K.IrisBoy, 0.66f);
            Koy(K.KapakUst, 0f);
            Koy(K.KasY, -17f);
            Koy(K.KasAci, 15f);
            Koy(K.KulakAci, 26f);
            Koy(K.AgizX, havada ? 1.25f : 1f);
            Koy(K.AgizY, havada ? 1.4f : 1f + (0.08f * Mathf.Sin(_h * 31f)));
            Koy(K.Kuyruk, 0.3f);
            AgizSec(P.agiz_korku);
        }

        private void Uzgun()
        {
            // Omuzlar düşük, baş önde; iç çeker, arada burnunu çeker.
            float ic = Mathf.Sin(_h * 1.6f);
            float cekis = Mathf.Repeat(_h, 3.1f);
            float hick = cekis < 0.45f ? Mathf.Sin(cekis / 0.45f * Mathf.PI * 3f) * (1f - (cekis / 0.45f)) : 0f;
            ElOnde(0.7f, 2f * ic);
            Eller(El.Yumruk, El.Yumruk);
            Koy(K.Gogus, ic * 1.4f);
            Koy(K.EnBoy, -0.025f + (0.006f * ic) + (0.012f * hick));
            Koy(K.GovdeY, 2f);
            Koy(K.OmuzKalk, 8f - (4f * ic) - (9f * hick));
            Koy(K.BasY, 19f - (4f * ic) - (5f * hick));
            Koy(K.BasAci, -6f + (2.4f * Mathf.Sin(_h * 0.9f)));
            Koy(K.BakX, -0.2f + (0.25f * Mathf.Sin(_h * 0.7f)));
            Koy(K.BakY, 0.55f);
            Koy(K.GozX, 0.35f * Mathf.Sin(_h * 0.7f));
            Koy(K.GozY, 0.45f);
            Koy(K.IrisBoy, 1.06f);
            Koy(K.KapakUst, 0.17f + (0.04f * ic));
            Koy(K.KapakAci, 17f);
            Koy(K.KapakAlt, 0.25f);
            Koy(K.KasY, -3f);
            Koy(K.KasAci, 21f);
            Koy(K.KulakAci, 34f);
            Koy(K.Kuyruk, 0.35f);
            Koy(K.AgizX, 1f + (0.05f * hick));
            AgizSec(P.agiz_uzgun);
        }

        /// <summary>
        /// Zorlanma 0-1: tehlike yaklaştıkça artar; titreme, soluk ve hareket hızı ona göre büyür (kurtarma bölümleri).
        /// </summary>
        public float Zorlanma { get; set; }

        /// <summary>Bağlı ya da sıkışmış (0-1): zıplamaları bastırılır, olduğu yerde tepinir.</summary>
        public float Bagli { get; set; }

        /// <summary>
        /// Tehlikenin yönü (x sağ, y yukarı, -1..1): tedirgin bakışlar oraya kaçar.
        /// </summary>
        public Vector2 TehlikeYonu { get; set; } = new Vector2(0f, -1f);

        /// <summary>
        /// Hızı zorlanmayla değişen hareketlerin kendi saati: hız değişince hareket sıçramaz.
        /// </summary>
        private float _hizliSaat;

        /// <summary>Gözü sırayla oyuncuya ve tehlikeye kaçar; baş gecikmeli izler.</summary>
        private void TehlikeyeBak(float dongu, float tehlikePayi)
        {
            bool tehlikede = Mathf.Repeat(_h, dongu) > dongu * (1f - tehlikePayi);
            var y = tehlikede ? TehlikeYonu : Vector2.zero;
            Koy(K.GozX, y.x);
            Koy(K.GozY, -y.y);
            Koy(K.BakX, 0.75f * y.x);
            Koy(K.BakY, -0.7f * y.y);
            Ekle(K.BasAci, 5f * y.x);
        }

        private void Endise()
        {
            // Patilerini ovuşturur, bir oyuncuya bir tehlikeye bakar, yerinde ağırlık değiştirir.
            float r = Mathf.Sin(_hizliSaat * 3.2f);
            float ov = Mathf.Sin(_hizliSaat * 9f);
            ElOnde(1f, 7f * ov);
            Eller(El.Yumruk, El.Yumruk);
            Koy(K.BilekSol, 6f + (9f * ov));
            Koy(K.BilekSag, 6f - (9f * ov));
            Koy(K.GovdeX, 11f * r);
            Koy(K.Egim, 1.8f * r);
            Koy(K.GovdeY, 5f * Mathf.Abs(r));
            Koy(K.BasAci, -3f * r);
            Koy(K.BasY, 7f);
            Koy(K.OmuzKalk, -7f);
            TehlikeyeBak(2.4f, 0.45f);
            Koy(K.IrisBoy, 0.86f);
            Koy(K.KapakUst, 0f);
            Koy(K.KasY, -9f);
            Koy(K.KasAci, 13f);
            Koy(K.KulakAci, 13f + (4f * r));
            Koy(K.Kuyruk, 1.6f);
            Koy(K.AgizX, 0.92f);
            AgizSec(Mathf.Repeat(_h, 3.4f) > 2.5f ? P.agiz_korku : P.agiz_uzgun);
            _titreme = 0.25f * Zorlanma;
        }

        private void Imdat()
        {
            // "İmdat!": iki kolunu birden makas gibi sallar, her sallayışta parmak ucuna kalkar, ağzı açılıp kapanır.
            float s = Mathf.Sin(_hizliSaat * 9f);
            float ses = Mathf.Abs(Mathf.Sin(_hizliSaat * 4.5f));
            Koy(K.OmuzSol, 98f + (24f * s));
            Koy(K.OmuzSag, 98f + (24f * s));
            Koy(K.DirsekSol, -10f + (26f * Mathf.Sin((_hizliSaat * 9f) - 0.8f)));
            Koy(K.DirsekSag, -10f + (26f * Mathf.Sin((_hizliSaat * 9f) - 0.8f)));
            Koy(K.BilekSol, 18f * Mathf.Sin((_hizliSaat * 9f) - 1.7f));
            Koy(K.BilekSag, 18f * Mathf.Sin((_hizliSaat * 9f) - 1.7f));
            Koy(K.OmuzKalk, -14f);
            Eller(El.Pati, El.Pati);
            Ziplama = 0.020f * ses;
            Koy(K.EnBoy, 0.055f * (ses - 0.4f));
            Koy(K.BasAci, 5f * Mathf.Sin(_hizliSaat * 2.25f));
            Koy(K.BasY, -8f);
            Koy(K.BakX, 0f);
            Koy(K.BakY, 0.18f);
            Koy(K.GozX, 0f);
            Koy(K.GozY, 0.1f);
            Koy(K.IrisBoy, 0.8f);
            Koy(K.KapakUst, 0f);
            Koy(K.KasY, -15f);
            Koy(K.KasAci, 18f);
            Koy(K.KulakAci, 10f);
            Koy(K.Kuyruk, 2.2f);
            Koy(K.AgizX, 1.1f);
            Koy(K.AgizY, 0.85f + (0.6f * ses));
            AgizSec(P.agiz_korku);
        }

        private void Panik()
        {
            // Yerinde koşar gibi zıplar, patileri yanaklarında, başını iki yana savurur.
            float d = Mathf.Sin(_hizliSaat * 15f);
            float bas = Mathf.Sin(_hizliSaat * 5f);
            ElAgizda();
            Eller(El.Pati, El.Pati);
            Koy(K.OmuzSol, 60f);
            Koy(K.OmuzSag, 60f);
            Koy(K.DirsekSol, -236f + (5f * d));
            Koy(K.DirsekSag, -236f - (5f * d));
            Ziplama = 0.026f * Mathf.Abs(d);
            Koy(K.GovdeX, 17f * d);
            Koy(K.Egim, 4.5f * d);
            Koy(K.EnBoy, 0.05f * (Mathf.Abs(d) - 0.5f));
            Koy(K.OmuzKalk, -16f);
            Koy(K.BasY, 5f);
            Koy(K.BasAci, 8f * bas);
            Koy(K.BakX, 0.85f * bas);
            Koy(K.BakY, 0.1f);
            Koy(K.GozX, Mathf.Clamp(bas * 1.8f, -1f, 1f));
            Koy(K.GozY, 0f);
            Koy(K.IrisBoy, 0.56f);
            Koy(K.KapakUst, 0f);
            Koy(K.KasY, -20f);
            Koy(K.KasAci, 17f);
            Koy(K.KulakAci, 30f);
            Koy(K.Kuyruk, 3f);
            Koy(K.AgizX, 1.15f);
            Koy(K.AgizY, 1.2f + (0.22f * Mathf.Sin(_hizliSaat * 21f)));
            AgizSec(P.agiz_korku);
            _titreme = 0.5f + (0.5f * Zorlanma);
        }

        private void Usume()
        {
            // Kendine sarılır, dişleri takırdar; arada patilerine üfler.
            float t = 3f + (3f * Zorlanma);
            float tir = Mathf.Sin(_h * 46f);
            bool ufle = Mathf.Repeat(_h, 3.6f) > 2.5f;
            _titreme = 0.6f + (0.8f * Zorlanma);
            if (ufle)
            {
                ElAgizda();
                Koy(K.AgizX, 0.62f);
                Koy(K.AgizY, 0.75f);
                AgizSec(P.agiz_korku);
            }
            else
            {
                _kolOnde = true;
                Koy(K.OmuzSol, 14f + (0.6f * t * tir));
                Koy(K.OmuzSag, 14f - (0.6f * t * tir));
                Koy(K.DirsekSol, -164f);
                Koy(K.DirsekSag, -164f);
                Koy(K.BilekSol, 20f);
                Koy(K.BilekSag, 20f);
                Koy(K.KolBoy, 1.16f);
                Koy(K.AgizY, 0.8f + (0.3f * Mathf.Abs(tir)));
                AgizSec(P.agiz_uzgun);
            }

            Eller(El.Yumruk, El.Yumruk);
            Koy(K.EnBoy, -0.05f);
            Koy(K.OmuzKalk, -20f);
            Koy(K.BasY, 17f);
            Koy(K.BasAci, 3f * Mathf.Sin(_h * 1.3f));
            TehlikeyeBak(3f, 0.35f);
            Koy(K.IrisBoy, 0.82f);
            Koy(K.KapakUst, 0.14f);
            Koy(K.KasY, -6f);
            Koy(K.KasAci, 20f);
            Koy(K.KulakAci, 30f);
            Koy(K.Kuyruk, 0.3f);
        }

        private void Itme()
        {
            // Avuçlar yukarıda, tavanı iter: dizleri titrer, dalga dalga güç toplar.
            float guc = 0.5f + (0.5f * Mathf.Sin(_hizliSaat * 2.6f));
            _titreme = 0.35f + (0.9f * Zorlanma * guc);
            Koy(K.OmuzSol, 122f + (3f * guc));
            Koy(K.OmuzSag, 122f + (3f * guc));
            Koy(K.DirsekSol, 6f - (16f * (1f - guc)));
            Koy(K.DirsekSag, 6f - (16f * (1f - guc)));
            Koy(K.BilekSol, 24f);
            Koy(K.BilekSag, 24f);
            Koy(K.OmuzKalk, -20f + (8f * Zorlanma));
            Eller(El.Pati, El.Pati);
            Koy(K.EnBoy, (0.03f * guc) - (0.05f * Zorlanma));
            Koy(K.BasY, 14f + (10f * Zorlanma));
            Koy(K.BasAci, 4f * Mathf.Sin(_hizliSaat * 1.3f));
            Koy(K.BakX, 0f);
            Koy(K.BakY, -0.35f);
            Koy(K.GozX, 0.3f * Mathf.Sin(_hizliSaat * 1.9f));
            Koy(K.GozY, -0.75f);
            Koy(K.IrisBoy, 0.72f);
            Koy(K.KapakUst, 0.1f * guc);
            Koy(K.KapakAlt, 0.35f * guc);
            Koy(K.KasY, -4f + (7f * guc));
            Koy(K.KasAci, 15f - (24f * guc));
            Koy(K.KulakAci, 32f);
            Koy(K.Kuyruk, 0.5f);
            Koy(K.AgizX, 1f + (0.1f * guc));
            Koy(K.AgizY, 0.85f + (0.15f * Mathf.Sin(_h * 24f) * guc));
            AgizSec(guc > 0.35f ? P.agiz_uzgun : P.agiz_korku);
        }

        private void Cirpinma()
        {
            // Bir yere sıkışmış: iki yana asılır, asılınca uzar, bırakınca yaylanır.
            float d = Mathf.Sin(_hizliSaat * 4.4f);
            float cek = Mathf.Abs(d);
            float yan = Mathf.Sign(d);
            Koy(K.GovdeX, 30f * d);
            Koy(K.Egim, 8f * d);
            Koy(K.EnBoy, 0.075f * cek);
            Koy(K.OmuzSol, 56f + (34f * d));
            Koy(K.OmuzSag, 56f - (34f * d));
            Koy(K.DirsekSol, 14f + (24f * Mathf.Sin(_hizliSaat * 13f)));
            Koy(K.DirsekSag, 14f - (24f * Mathf.Sin(_hizliSaat * 13f)));
            Koy(K.BilekSol, 16f * Mathf.Sin((_hizliSaat * 13f) - 1f));
            Koy(K.BilekSag, -16f * Mathf.Sin((_hizliSaat * 13f) - 1f));
            Koy(K.OmuzKalk, -12f);
            Eller(El.Pati, El.Pati);
            Koy(K.BasAci, -10f * d);
            Koy(K.BasY, -6f * cek);
            TehlikeyeBak(1.9f, 0.4f);
            Koy(K.IrisBoy, 0.7f);
            Koy(K.KapakUst, 0f);
            Koy(K.KapakAlt, 0.3f * cek);
            Koy(K.KasY, -10f);
            Koy(K.KasAci, 16f - (20f * cek));
            Koy(K.KulakAci, 18f + (8f * yan * d));
            Koy(K.Kuyruk, 2.4f);
            Koy(K.AgizY, 0.9f + (0.35f * cek));
            AgizSec(P.agiz_korku);
            _titreme = 0.5f * cek;
        }

        private void Sersem()
        {
            // Başı döner: gövde daire çizer, gözler ters yöne yuvarlanır, kollar sarkar.
            float a = _h * 4.2f;
            float s = Mathf.Sin(a), c = Mathf.Cos(a);
            Koy(K.GovdeX, 20f * s);
            Koy(K.GovdeY, 5f * c);
            Koy(K.Egim, 5f * s);
            Koy(K.EnBoy, -0.045f);
            Koy(K.BasAci, 13f * Mathf.Sin(a - 0.7f));
            Koy(K.BasY, 14f + (5f * c));
            Koy(K.BakX, 0.5f * s);
            Koy(K.BakY, 0.35f * c);
            Koy(K.GozX, Mathf.Sin(_h * 8.5f));
            Koy(K.GozY, Mathf.Cos(_h * 8.5f));
            Koy(K.IrisBoy, 0.62f);
            Koy(K.KapakUst, 0.26f);
            Koy(K.KapakAci, 9f);
            Koy(K.OmuzSol, 12f + (12f * Mathf.Sin(a - 1.2f)));
            Koy(K.OmuzSag, 12f - (12f * Mathf.Sin(a - 1.2f)));
            Koy(K.DirsekSol, 4f);
            Koy(K.DirsekSag, 4f);
            Eller(El.Dogal, El.Dogal);
            Koy(K.KasY, -8f);
            Koy(K.KasAci, 10f);
            Koy(K.KulakAci, 36f);
            Koy(K.Kuyruk, 0.4f);
            Koy(K.AgizX, 0.9f);
            AgizSec(P.agiz_uzgun);
        }

        private void Rahat()
        {
            // "Oh be": alnını siler, derin bir soluk verir, gülümser.
            float sil = Mathf.Clamp01(_h / 1.15f);
            float ver = Mathf.Clamp01((_h - 1.0f) / 0.9f);
            _kolOnde = true;
            _kollarBasOnunde = sil < 1f;
            if (sil < 1f)
            {
                Koy(K.OmuzSag, 92f);
                Koy(K.DirsekSag, Mathf.Lerp(-186f, -150f, sil));
                Koy(K.BilekSag, -10f);
                Koy(K.KolBoy, 1.2f);
                Eller(El.Dogal, El.Yumruk);
            }
            else
            {
                ElOnde(0.6f, 0f);
                Eller(El.Yumruk, El.Yumruk);
            }

            Koy(K.EnBoy, 0.05f * Mathf.Sin(Mathf.Min(1f, _h / 0.9f) * Mathf.PI * 0.5f) * (1f - (1.9f * ver)));
            Koy(K.Gogus, 2.6f * (1f - ver));
            Koy(K.OmuzKalk, Mathf.Lerp(-14f, 9f, ver));
            Koy(K.BasY, Mathf.Lerp(-9f, 9f, ver));
            Koy(K.BasAci, 6f - (4f * ver));
            Koy(K.GozX, 0f);
            Koy(K.GozY, -0.2f);
            Koy(K.BakX, 0f);
            Koy(K.BakY, 0f);
            Koy(K.KasY, -8f);
            Koy(K.KasAci, 6f);
            Koy(K.KulakAci, 8f * (1f - ver));
            Koy(K.AgizX, ver > 0f && ver < 0.85f ? 0.6f : 1f);
            Koy(K.AgizY, ver > 0f && ver < 0.85f ? 0.7f : 1f);
            AgizSec(ver > 0f && ver < 0.85f ? P.agiz_korku : P.agiz_gulen);
            _mutluIstenen = _h > 0.3f && _h < 2.3f;
        }

        private void Tesekkur()
        {
            // Patisi kalbinde eğilir, doğrulup oyuncuya el sallar.
            float e = Mathf.Clamp01(_h / 0.5f) * (1f - Mathf.Clamp01((_h - 1.2f) / 0.4f));
            float s = Mathf.Sin(_h * 11f);
            _kolOnde = true;
            Koy(K.OmuzSol, 6f);
            Koy(K.DirsekSol, -158f);
            Koy(K.BilekSol, 8f);
            Koy(K.KolBoy, 1.08f);
            Koy(K.OmuzSag, Mathf.Lerp(72f + (6f * s), 34f, e));
            Koy(K.DirsekSag, Mathf.Lerp(2f + (27f * s), 8f, e));
            Koy(K.BilekSag, 20f * Mathf.Sin((_h * 11f) - 1.1f) * (1f - e));
            Eller(El.Yumruk, El.Pati);
            Koy(K.EnBoy, -0.075f * e);
            Koy(K.BasY, 26f * e);
            Koy(K.BasAci, (9f * e) + (4f * Mathf.Sin(_h * 5.5f) * (1f - e)));
            Koy(K.BakX, 0f);
            Koy(K.BakY, 0.75f * e);
            Koy(K.GozX, 0f);
            Koy(K.GozY, 0f);
            Koy(K.KasY, -8f);
            Koy(K.Kuyruk, 2f);
            AgizSec(e > 0.4f ? P.agiz_gulen : P.agiz_kahkaha);
            _mutluIstenen = Mathf.Repeat(_h, 2.6f) < 1.7f;
        }

        private void BustaUyarla()
        {
            Ziplama *= 0.32f;
            _hedef[(int)K.GovdeX] *= 0.5f;
            _hedef[(int)K.EnBoy] *= 0.5f;
            if (_hal == KralHali.Sevinc)
            {
                Koy(K.OmuzKalk, -48f);
                DikKol(K.OmuzSol, K.DirsekSol, 92f, 8f);
                DikKol(K.OmuzSag, K.DirsekSag, 92f, 8f);
            }
            else if (_hal == KralHali.Selam)
            {
                Koy(K.OmuzKalk, -36f);
                DikKol(K.OmuzSag, K.DirsekSag, 72f, 2f);
            }
        }

        /// <summary>Kalkık kolun orta açısını dikine taşır, çevresindeki sallanmayı korur.</summary>
        private void DikKol(K omuz, K dirsek, float omuzOrta, float dirsekOrta)
        {
            Koy(omuz, 128f + ((_hedef[(int)omuz] - omuzOrta) * 0.6f));
            Koy(dirsek, -10f + ((_hedef[(int)dirsek] - dirsekOrta) * 0.7f));
        }

        private void ElBelde(bool sol, bool sag)
        {
            _kolOnde = true;
            if (sol)
            {
                Koy(K.OmuzSol, 34f);
                Koy(K.DirsekSol, -128f);
                Koy(K.BilekSol, 0f);
            }

            if (sag)
            {
                Koy(K.OmuzSag, 34f);
                Koy(K.DirsekSag, -128f);
                Koy(K.BilekSag, 0f);
            }

            Eller(El.Yumruk, El.Yumruk);
        }

        /// <summary>Patiler göbeğin önünde kavuşur.</summary>
        private void ElOnde(float sikilik, float oynama)
        {
            _kolOnde = true;
            Koy(K.OmuzSol, 4f);
            Koy(K.OmuzSag, 4f);
            Koy(K.DirsekSol, -148f + oynama);
            Koy(K.DirsekSag, -148f - oynama);
            Koy(K.BilekSol, 6f);
            Koy(K.BilekSag, 6f);
            Koy(K.KolBoy, 1f + (0.12f * sikilik));
        }

        /// <summary>Patiler çenenin önünde, tırnak yer gibi.</summary>
        private void ElAgizda()
        {
            _kolOnde = true;
            _kollarBasOnunde = true;
            float ti = 3f * Mathf.Sin(_h * 38f);
            Koy(K.OmuzSol, 52f);
            Koy(K.OmuzSag, 52f);
            Koy(K.DirsekSol, -249f + ti);
            Koy(K.DirsekSag, -249f - ti);
            Koy(K.BilekSol, -14f);
            Koy(K.BilekSag, -14f);
            Koy(K.KolBoy, 1.22f);
        }

        private void Eller(El sol, El sag)
        {
            if (_elSol != sol)
            {
                _elSol = sol;
                _elPopSol = 1f;
            }

            if (_elSag != sag)
            {
                _elSag = sag;
                _elPopSag = 1f;
            }
        }

        private void AgizSec(P agiz)
        {
            if (_agiz != agiz)
            {
                _oncekiAgiz = _agiz;
                _agiz = agiz;
                _agizGecis = 0f;
            }
        }

        private void YaylariIsle(float dt)
        {
            if (_ilk)
            {
                _ilk = false;
                for (int i = 0; i < _yay.Length; i++)
                {
                    _yay[i].Deger = _hedef[i];
                }
            }

            for (int i = 0; i < _yay.Length; i++)
            {
                float f, z;
                switch ((K)i)
                {
                    case K.GozX:
                    case K.GozY: f = 9f; z = 0.9f; break;
                    case K.KapakUst:
                    case K.KapakAlt:
                    case K.KapakAci:
                    case K.IrisBoy: f = 6f; z = 0.8f; break;
                    case K.BakX:
                    case K.BakY: f = Hayir > 0f ? 7f : 2.3f; z = 0.85f; break;
                    case K.BasAci:
                    case K.BasX:
                    case K.BasY: f = 3f; z = 0.62f; break;
                    case K.OmuzSol:
                    case K.OmuzSag: f = 3.4f; z = 0.68f; break;
                    case K.DirsekSol:
                    case K.DirsekSag: f = 4f; z = 0.66f; break;
                    case K.BilekSol:
                    case K.BilekSag: f = 4.5f; z = 0.5f; break;
                    case K.EnBoy: f = 4.6f; z = 0.42f; break;
                    case K.AgizX:
                    case K.AgizY: f = 6f; z = 0.45f; break;
                    default: f = 3.6f; z = 0.6f; break;
                }

                _yay[i].Git(_hedef[i], f, z, dt);
            }

            _elPopSol = Mathf.MoveTowards(_elPopSol, 0f, dt / 0.22f);
            _elPopSag = Mathf.MoveTowards(_elPopSag, 0f, dt / 0.22f);
            _agizGecis = Mathf.MoveTowards(_agizGecis, 1f, dt / 0.09f);
            _mutluGoz = Mathf.MoveTowards(_mutluGoz, _mutluIstenen ? 1f : 0f, dt / 0.13f);

            // İkincil hareket: gövdenin hızına gecikmeyle uyarlar.
            float yukari = (Ziplama - _oncekiZiplama) / Mathf.Max(dt, 0.001f);
            float x = Al(K.GovdeX) + (Al(K.Egim) * 9f);
            float yana = (x - _oncekiX) / Mathf.Max(dt, 0.001f);
            _oncekiZiplama = Ziplama;
            _oncekiX = x;
            float basHizi = _yay[(int)K.BasAci].Hiz;
            _tac.Git(Mathf.Clamp(yukari * 26f, -30f, 16f), 4.2f, 0.32f, dt);
            _tacAci.Git(Mathf.Clamp(-basHizi * 0.06f, -9f, 9f), 3.6f, 0.3f, dt);
            _kulakSol.Git(Mathf.Clamp((yukari * 16f) - (basHizi * 0.05f), -16f, 18f), 4.6f, 0.26f, dt);
            _kulakSag.Git(Mathf.Clamp((yukari * 16f) + (basHizi * 0.05f), -16f, 18f), 4.6f, 0.26f, dt);
            _etek.Git(Mathf.Clamp(-yana * 0.22f, -46f, 46f), 1.7f, 0.32f, dt);
            _etekAc.Git(Mathf.Clamp(-yukari * 0.16f, -0.10f, 0.22f), 2.2f, 0.35f, dt);
            _govdeGecikme.Git(Mathf.Clamp(yukari * 14f, -14f, 14f), 3.4f, 0.3f, dt);

            float gen = Al(K.Kuyruk);
            float hiz = gen > 1.5f ? 7.5f : 2.7f;
            for (int i = 0; i < 4; i++)
            {
                float dalga = Mathf.Sin((_t * hiz) - (i * 0.85f));
                _kuyrukAci[i] = (dalga * (5f + (2.6f * i)) * Mathf.Min(gen, 1.7f)) + (gen < 0.6f ? 7f : 0f)
                    + (Mathf.Clamp(yukari, -1f, 1f) * 7f);
            }
        }

        private void Donusumler()
        {
            float titX = _titreme * 4.2f * Mathf.Sin(_h * 57f);
            float enBoy = Al(K.EnBoy);
            _kok = Don.Eksen(Orta, Zemin, 0f, 1f - (enBoy * 0.85f), 1f + enBoy, 0f, -Ziplama * CerceveBoyu);

            float gogus = Al(K.Gogus);
            _govde = Don.Carp(_kok, Don.Eksen(Orta, KalcaY, Al(K.Egim), 1f + (0.004f * gogus), 1f + (0.007f * gogus),
                Al(K.GovdeX) + titX, Al(K.GovdeY)));

            float basTit = _titreme * 3.2f * Mathf.Sin((_h * 49f) + 1f);
            _bas = Don.Carp(_govde, Don.Eksen(Orta, 930f, Al(K.BasAci), 1f, 1f,
                Al(K.BasX) + basTit + (Al(K.BakX) * 7f), Al(K.BasY) + (Al(K.BakY) * 9f) + _govdeGecikme.Deger));
        }

        // ------------------------------------------------------------------ Çizim

        private VertexHelper _vh;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_doku == null || _ilk)
            {
                return;
            }

            _vh = vh;
            var alan = rectTransform.rect;
            _olcek = Boy / CerceveBoyu;
            _solX = alan.center.x;
            _altY = alan.yMin + (Boy * 0.022f);

            Pelerin();
            Kuyruk();
            Bacak();
            Izgara(P.govde, _govde, 6, 6, BukmeTuru.Gogus);
            for (int i = 0; i < 2; i++)
            {
                float yan = i == 0 ? -1f : 1f;
                if (_kolOnde)
                {
                    // Ön kol gövdenin önünden geçiyor: üst kolun da önünde kalır.
                    UstKol(yan);
                    if (!_kollarBasOnunde)
                    {
                        OnKol(yan);
                    }
                }
                else
                {
                    OnKol(yan);
                    UstKol(yan);
                }
            }

            Yaka();
            Kafa();
            if (_kollarBasOnunde)
            {
                OnKol(-1f);
                OnKol(1f);
            }

            _vh = null;
        }

        private enum BukmeTuru
        {
            Yok,
            Gogus,
            Kafa,
        }

        private void Kose(float x, float y, float u, float v, Color32 renk) =>
            _vh.AddVert(new Vector3(_solX + ((x - Orta) * _olcek), _altY + ((Zemin - y) * _olcek), 0f), renk, new Vector2(u, v));

        private void Ucgenle(int bas, int nx, int ny)
        {
            int satir = nx + 1;
            for (int j = 0; j < ny; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int a = bas + (j * satir) + i;
                    _vh.AddTriangle(a, a + 1, a + satir + 1);
                    _vh.AddTriangle(a, a + satir + 1, a + satir);
                }
            }
        }

        private Color32 Renk(float saydam)
        {
            Color c = color;
            c.a *= saydam;
            return c;
        }

        /// <summary>Parçayı ızgara olarak, istenirse kendi uzayında bükerek ve aynalayarak çizer.</summary>
        private void Izgara(P ad, in Don don, int nx, int ny, BukmeTuru bukme, float saydam = 1f, bool ayna = false, float kaydirX = 0f)
        {
            if (saydam <= 0.003f)
            {
                return;
            }

            var p = _parca[(int)ad];
            int bas = _vh.currentVertCount;
            var renk = Renk(saydam);
            for (int j = 0; j <= ny; j++)
            {
                float b = j / (float)ny;
                for (int i = 0; i <= nx; i++)
                {
                    float a = i / (float)nx;
                    float x = p.X + (p.W * a), y = p.Y + (p.H * b);
                    if (ayna)
                    {
                        x = (2f * Orta) - x;
                    }

                    x += kaydirX;
                    if (bukme == BukmeTuru.Kafa)
                    {
                        KafaBuk(ref x, ref y);
                    }
                    else if (bukme == BukmeTuru.Gogus)
                    {
                        float g = Mathf.Exp(-((y - 1150f) * (y - 1150f)) / 26000f);
                        x += (x - Orta) * 0.011f * Al(K.Gogus) * g;
                    }

                    don.Uygula(ref x, ref y);
                    Kose(x, y, p.Uv.xMin + (p.Uv.width * a), p.Uv.yMax - (p.Uv.height * b), renk);
                }
            }

            Ucgenle(bas, nx, ny);
        }

        /// <summary>Sahte derinlik: baş dönünce yüzün ortası kenarlarından çok kayar.</summary>
        private void KafaBuk(ref float x, ref float y)
        {
            float dx = (x - Orta) / 352f, dy = (y - 700f) / 290f;
            float n = 1f - ((dx * dx) + (dy * dy));
            if (n <= 0f)
            {
                return;
            }

            n = n * (2f - n);
            x += Al(K.BakX) * 40f * n;
            y += Al(K.BakY) * 30f * n;
        }

        private void Pelerin()
        {
            var p = _parca[(int)P.pelerin];
            int bas = _vh.currentVertCount;
            const int Nx = 6, Ny = 6;
            var renk = Renk(1f);
            for (int j = 0; j <= Ny; j++)
            {
                float b = j / (float)Ny;
                float k = b * b;
                for (int i = 0; i <= Nx; i++)
                {
                    float a = i / (float)Nx;
                    float x = p.X + (p.W * a), y = p.Y + (p.H * b);
                    float dalga = Mathf.Sin((_t * 2.1f) + (a * 5f) - (b * 2f));
                    x += k * (_etek.Deger + (6f * dalga) + ((x - Orta) * (_etekAc.Deger + (0.02f * Mathf.Sin(_t * 1.3f)))));
                    y += k * ((5f * Mathf.Sin((_t * 2.1f) + (a * 7f))) - (Mathf.Abs(_etekAc.Deger) * 130f));
                    _govde.Uygula(ref x, ref y);
                    Kose(x, y, p.Uv.xMin + (p.Uv.width * a), p.Uv.yMax - (p.Uv.height * b), renk);
                }
            }

            Ucgenle(bas, Nx, Ny);
        }

        private void Kuyruk()
        {
            var p = _parca[(int)P.kuyruk];
            int bas = _vh.currentVertCount;
            const int Nx = 14, Ny = 10;
            var renk = Renk(1f);
            for (int j = 0; j <= Ny; j++)
            {
                float b = j / (float)Ny;
                for (int i = 0; i <= Nx; i++)
                {
                    float a = i / (float)Nx;
                    float x = p.X + (p.W * a), y = p.Y + (p.H * b);
                    float s = KuyrukBoyunca(x, y);
                    for (int e = 3; e >= 0; e--)
                    {
                        float w = Gecit(e - 0.45f, e + 0.45f, s);
                        if (w > 0f)
                        {
                            Dondur(ref x, ref y, KuyrukX[e], KuyrukY[e], _kuyrukAci[e] * w);
                        }
                    }

                    // Dibi kalçayla gider.
                    float ty = y, tx = x;
                    _kok.Uygula(ref tx, ref ty);
                    _govde.Uygula(ref x, ref y);
                    Kose((x + tx) * 0.5f, (y + ty) * 0.5f, p.Uv.xMin + (p.Uv.width * a), p.Uv.yMax - (p.Uv.height * b), renk);
                }
            }

            Ucgenle(bas, Nx, Ny);
        }

        /// <summary>Noktanın kuyruk ekseni üstündeki yeri: 0 dip, 3 son eklem, sonrası uç.</summary>
        private static float KuyrukBoyunca(float x, float y)
        {
            float enIyi = float.MaxValue, s = 0f;
            for (int i = 0; i < 3; i++)
            {
                float ex = KuyrukX[i + 1] - KuyrukX[i], ey = KuyrukY[i + 1] - KuyrukY[i];
                float t = (((x - KuyrukX[i]) * ex) + ((y - KuyrukY[i]) * ey)) / ((ex * ex) + (ey * ey));
                float tk = Mathf.Clamp(t, i == 0 ? -1f : 0f, i == 2 ? 2f : 1f);
                float dx = x - (KuyrukX[i] + (ex * tk)), dy = y - (KuyrukY[i] + (ey * tk));
                float d = (dx * dx) + (dy * dy);
                if (d < enIyi)
                {
                    enIyi = d;
                    s = i + tk;
                }
            }

            return s;
        }

        /// <summary>Bacaklar: ayaklar yerde kalır, üstleri kalçayla gider.</summary>
        private void Bacak()
        {
            var p = _parca[(int)P.bacak];
            int bas = _vh.currentVertCount;
            const int Nx = 4, Ny = 7;
            var renk = Renk(1f);
            for (int j = 0; j <= Ny; j++)
            {
                float b = j / (float)Ny;
                for (int i = 0; i <= Nx; i++)
                {
                    float a = i / (float)Nx;
                    float x = p.X + (p.W * a), y = p.Y + (p.H * b);
                    float w = 1f - Gecit(1440f, 1610f, y);
                    float gx = x, gy = y;
                    _kok.Uygula(ref x, ref y);
                    _govde.Uygula(ref gx, ref gy);
                    Kose(Mathf.Lerp(x, gx, w), Mathf.Lerp(y, gy, w), p.Uv.xMin + (p.Uv.width * a), p.Uv.yMax - (p.Uv.height * b), renk);
                }
            }

            Ucgenle(bas, Nx, Ny);
        }

        private void Yaka()
        {
            // Apoletler omuzla birlikte kalkar; yaka üstlerine biner.
            for (int i = 0; i < 2; i++)
            {
                float yan = i == 0 ? -1f : 1f;
                float omuz = Al(yan < 0f ? K.OmuzSol : K.OmuzSag);
                var d = Don.Carp(_govde, Don.Eksen(Orta + (yan * 285f), 940f, -yan * Mathf.Clamp(omuz, -10f, 110f) * 0.16f, 1f, 1f, 0f,
                    Al(K.OmuzKalk) - (Mathf.Max(0f, omuz) * 0.07f)));
                Izgara(yan < 0f ? P.apolet_sol : P.apolet_sag, d, 1, 1, BukmeTuru.Yok);
            }

            var y = Don.Carp(_govde, Don.Eksen(Orta, 940f, Al(K.BasAci) * 0.3f, 1f, 1f, Al(K.BakX) * 3f, Al(K.OmuzKalk) * 0.4f));
            Izgara(P.yaka, y, 1, 1, BukmeTuru.Yok);
        }

        /// <summary>Üst kolun dönüşümü. Açılar dışa ve yukarı artıdır; sağ kol aynadır.</summary>
        private Don UstKolDonusumu(float yan) => Don.Carp(_govde, Don.Eksen(
            Orta + (yan * 343f), 985f, -yan * Al(yan < 0f ? K.OmuzSol : K.OmuzSag), 1f, Al(K.KolBoy), 0f, Al(K.OmuzKalk)));

        private void UstKol(float yan) => Izgara(yan < 0f ? P.ust_kol_sol : P.ust_kol_sag, UstKolDonusumu(yan), 1, 1, BukmeTuru.Yok);

        /// <summary>Dirsek ve bilek: ön kol üst kolun ucuna takılır ama uzamasını miras almaz.</summary>
        private void OnKol(float yan)
        {
            bool sol = yan < 0f;
            float isaret = -yan;
            float dirsekX = Orta + (yan * 400.5f), bilekX = Orta + (yan * 499f);
            float uzat = Al(K.KolBoy);
            float dx = dirsekX, dy = DirsekY;
            UstKolDonusumu(yan).Uygula(ref dx, ref dy);
            float onAci = Al(K.Egim) + (isaret * (Al(sol ? K.OmuzSol : K.OmuzSag) + Al(sol ? K.DirsekSol : K.DirsekSag)));
            var on = Don.Eksen(dirsekX, DirsekY, onAci, uzat, uzat, dx - dirsekX, dy - DirsekY);

            float bx = bilekX, by = 1160f;
            on.Uygula(ref bx, ref by);
            float elAci = onAci + (isaret * Al(sol ? K.BilekSol : K.BilekSag));
            float kalan = sol ? _elPopSol : _elPopSag;
            Elini(sol, sol ? _elSol : _elSag, bx, by, bilekX, elAci, 1f - (0.28f * Mathf.Sin(kalan * Mathf.PI) * kalan));
            Izgara(sol ? P.on_kol_sol : P.on_kol_sag, on, 1, 1, BukmeTuru.Yok);
        }

        private void Elini(bool sol, El tur, float bx, float by, float bilekX, float aci, float pop)
        {
            if (tur == El.Dogal)
            {
                Izgara(sol ? P.el_sol : P.el_sag, Don.Eksen(bilekX, 1160f, aci, pop, pop, bx - bilekX, by - 1160f), 1, 1, BukmeTuru.Yok);
                return;
            }

            // Pati ve yumruk solda çizilidir; bilek noktaları parçanın kutusuna orandır, doğal yönleri yukarı ve sağa.
            var ad = tur == El.Pati ? P.pati : P.yumruk;
            var p = _parca[(int)ad];
            float ox = tur == El.Pati ? 0.52f : 0.08f, oy = tur == El.Pati ? 0.80f : 0.42f;
            // Ön kolun çizimdeki yönü bilekte 159°; yukarı bakan pati için +111, sağa bakan yumruk için -159 fark.
            float dogal = tur == El.Pati ? -69f : 159f;
            float isaret = sol ? 1f : -1f;
            float a = aci + (isaret * dogal);
            float r = a * Mathf.Deg2Rad;
            float s = Mathf.Sin(r) * pop, c = Mathf.Cos(r) * pop;
            int bas = _vh.currentVertCount;
            var renk = Renk(1f);
            for (int j = 0; j <= 1; j++)
            {
                for (int i = 0; i <= 1; i++)
                {
                    float x = (i - ox) * p.W * isaret, y = (j - oy) * p.H;
                    Kose(bx + (x * c) - (y * s), by + (x * s) + (y * c), p.Uv.xMin + (p.Uv.width * i), p.Uv.yMax - (p.Uv.height * j), renk);
                }
            }

            Ucgenle(bas, 1, 1);
        }

        private void Kafa()
        {
            float bakX = Al(K.BakX), bakY = Al(K.BakY);
            float kulak = Al(K.KulakAci);
            Kulak(-1f, kulak + _kulakSol.Deger, bakX, bakY);
            Kulak(1f, kulak + _kulakSag.Deger, bakX, bakY);

            // Önce kapak iner, sonra gülen göz belirir: açık göz saydam görünmez.
            float mutlu = Mathf.Clamp01((_mutluGoz - 0.5f) * 4f);
            if (mutlu < 0.99f)
            {
                Goz(-1f);
                Goz(1f);
            }

            Izgara(P.kafa, _bas, 10, 9, BukmeTuru.Kafa);
            Izgara(P.goz_mutlu_sol, _bas, 3, 3, BukmeTuru.Kafa, mutlu);
            Izgara(P.goz_mutlu_sag, _bas, 3, 3, BukmeTuru.Kafa, mutlu);

            float kasY = Al(K.KasY), kasAci = Al(K.KasAci);
            Kas(P.kas_sol, 854f, kasY, -kasAci);
            Kas(P.kas_sag, 1077f, kasY, kasAci);

            if (_agizGecis < 1f)
            {
                Agiz(_oncekiAgiz, 1f);
            }

            Agiz(_agiz, _agizGecis);

            Izgara(P.tac, Don.Carp(_bas, Don.Eksen(965f, 425f, _tacAci.Deger, 1f, 1f, bakX * 9f, (bakY * 7f) - Mathf.Max(0f, -_tac.Deger))), 1, 1, BukmeTuru.Yok);
        }

        /// <summary>Kulak dibinden bükülür: ucu döner, kafaya ve taca değen iç kenarı yerinde kalır.</summary>
        private void Kulak(float yan, float aci, float bakX, float bakY)
        {
            const float DipX = 788f, DipY = 500f;
            const int N = 6;
            var p = _parca[(int)(yan < 0f ? P.kulak_sol : P.kulak_sag)];
            int bas = _vh.currentVertCount;
            var renk = Renk(1f);
            for (int j = 0; j <= N; j++)
            {
                float b = j / (float)N;
                for (int i = 0; i <= N; i++)
                {
                    float a = i / (float)N;
                    float x = p.X + (p.W * a), y = p.Y + (p.H * b);
                    // Sol kulağın ölçüsünde düşünülür; sağdaki aynadır.
                    float sx = yan < 0f ? x : (2f * Orta) - x;
                    float boyunca = (((sx - DipX) * -0.366f) + ((y - DipY) * -0.93f)) / 150f;
                    float w = Gecit(0.02f, 0.72f, boyunca) * (1f - Gecit(800f, 868f, sx));
                    float sy = y;
                    Dondur(ref sx, ref sy, DipX, DipY, -aci * w);
                    x = (yan < 0f ? sx : (2f * Orta) - sx) - (bakX * 9f * w);
                    y = sy - (bakY * 7f * w);
                    _bas.Uygula(ref x, ref y);
                    Kose(x, y, p.Uv.xMin + (p.Uv.width * a), p.Uv.yMax - (p.Uv.height * b), renk);
                }
            }

            Ucgenle(bas, N, N);
        }

        private void Kas(P ad, float mx, float dy, float aci)
        {
            var p = _parca[(int)ad];
            float x = mx, y = 505f;
            KafaBuk(ref x, ref y);
            Izgara(ad, Don.Carp(_bas, Don.Eksen(p.X + (p.W * 0.5f), p.Y + (p.H * 0.5f), aci, 1f, 1f, x - mx, (y - 505f) + dy)), 1, 1, BukmeTuru.Yok);
        }

        private void Agiz(P ad, float saydam)
        {
            var d = Don.Eksen(965f, 716f, 0f, Al(K.AgizX), Al(K.AgizY));
            // Büküm çizim uzayında yapılır: önce ağız ölçeklenir, sonra kafayla birlikte bükülür.
            var p = _parca[(int)ad];
            if (saydam <= 0.003f)
            {
                return;
            }

            int bas = _vh.currentVertCount;
            var renk = Renk(saydam);
            const int N = 4;
            for (int j = 0; j <= N; j++)
            {
                float b = j / (float)N;
                for (int i = 0; i <= N; i++)
                {
                    float a = i / (float)N;
                    float x = p.X + (p.W * a), y = p.Y + (p.H * b);
                    d.Uygula(ref x, ref y);
                    KafaBuk(ref x, ref y);
                    _bas.Uygula(ref x, ref y);
                    Kose(x, y, p.Uv.xMin + (p.Uv.width * a), p.Uv.yMax - (p.Uv.height * b), renk);
                }
            }

            Ucgenle(bas, N, N);
        }

        /// <summary>Göz akı, iris ve iki kapak; hepsi kafanın göz deliğinin arkasında.</summary>
        private void Goz(float yan)
        {
            bool sag = yan > 0f;
            Izgara(P.goz_aki, _bas, 2, 2, BukmeTuru.Kafa, 1f, sag);

            // İris: parlaması iki gözde de solda kalsın diye aynalanmaz.
            var ir = _parca[(int)P.iris];
            float mx = Orta + (yan * 103f) + (Al(K.GozX) * 21f), my = 621f + (Al(K.GozY) * 17f);
            float yariX = ir.W * 0.5f * Al(K.IrisBoy), yariY = ir.H * 0.5f * Al(K.IrisBoy);
            int bas = _vh.currentVertCount;
            var renk = Renk(1f);
            for (int j = 0; j <= 2; j++)
            {
                for (int i = 0; i <= 2; i++)
                {
                    float x = mx + ((i - 1) * yariX), y = my + ((j - 1) * yariY);
                    KafaBuk(ref x, ref y);
                    _bas.Uygula(ref x, ref y);
                    Kose(x, y, ir.Uv.xMin + (ir.Uv.width * i * 0.5f), ir.Uv.yMax - (ir.Uv.height * j * 0.5f), renk);
                }
            }

            Ucgenle(bas, 2, 2);

            float kapanma = Mathf.Max(Kirpma, Mathf.Clamp01(_mutluGoz * 2f));
            float kapali = Mathf.Lerp(Al(K.KapakUst), 1f, kapanma);
            float egim = Mathf.Tan(Al(K.KapakAci) * Mathf.Deg2Rad);
            var altKapak = _parca[(int)P.kapak_alt];
            float altUst = altKapak.Y + (52f * (1f - Mathf.Max(Al(K.KapakAlt), kapanma * 0.45f)));
            Kapak(altKapak, yan, altUst, altUst + altKapak.H, 0f, 0f);

            var ustKapak = _parca[(int)P.kapak_ust];
            Kapak(ustKapak, yan, ustKapak.Y, Mathf.Lerp(554f, ustKapak.Y + ustKapak.H, kapali), egim, 1f - kapali);
        }

        /// <summary>
        /// Kapağı üst ve alt kenarı verilen yere gerer; <paramref name="egim"/> dış ucunu aşağı çeker. Alttaki kirpik
        /// şeridi (dokunun son %36'sı) uzamaz ve kısalmaz: çizgi kapak kısayken de kalın kalır. Kapalıyken alta bükük olan
        /// kenar <paramref name="aciklik"/> arttıkça üst göz çizgisine koşut olur.
        /// </summary>
        private void Kapak(in Parca p, float yan, float ust, float alt, float egim, float aciklik)
        {
            const float Kirpik = 0.36f;
            const int Satir = 4, Sutun = 8;
            float bant = alt - (p.H * Kirpik);
            ust = Mathf.Min(ust, bant - 2f);
            int bas = _vh.currentVertCount;
            var renk = Renk(1f);
            for (int j = 0; j <= Satir; j++)
            {
                bool son = j == Satir;
                float o = son ? 1f : j / (Satir - 1f);
                float v = son ? 1f : (1f - Kirpik) * o;
                for (int i = 0; i <= Sutun; i++)
                {
                    float a = i / (float)Sutun;
                    float x = p.X + (p.W * a);
                    float q = (x - 852f) / 70f;
                    float y = (son ? alt : Mathf.Lerp(ust, bant, o)) + ((((852f - x) * egim) + (58f * q * q * aciklik)) * v);
                    if (yan > 0f)
                    {
                        x = (2f * Orta) - x;
                    }

                    KafaBuk(ref x, ref y);
                    _bas.Uygula(ref x, ref y);
                    Kose(x, y, p.Uv.xMin + (p.Uv.width * a), p.Uv.yMax - (p.Uv.height * v), renk);
                }
            }

            Ucgenle(bas, Sutun, Satir);
        }

        private static float Gecit(float a, float b, float v)
        {
            float o = Mathf.Clamp01((v - a) / (b - a));
            return o * o * (3f - (2f * o));
        }

        private static void Dondur(ref float x, ref float y, float ex, float ey, float derece)
        {
            float r = derece * Mathf.Deg2Rad;
            float s = Mathf.Sin(r), c = Mathf.Cos(r);
            float dx = x - ex, dy = y - ey;
            x = ex + (dx * c) - (dy * s);
            y = ey + (dx * s) + (dy * c);
        }
    }
}
