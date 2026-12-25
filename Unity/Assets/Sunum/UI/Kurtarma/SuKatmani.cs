using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>Suyun yüzeyi: sürekli dalga ve sıçramalarla yayılan yay dalgası. Ön ve arka katman aynı yüzeyi çizer.</summary>
    public sealed class SuYuzeyi
    {
        public const int Sutun = 73;
        private const float Sol = -720f;
        private const float Aralik = 1440f / (Sutun - 1);
        private const float Adim = 1f / 90f;

        private readonly float[] _y = new float[Sutun];
        private readonly float[] _hiz = new float[Sutun];
        private float _artan;
        private float _saat;

        /// <summary>Durgun yüzeyin yüksekliği.</summary>
        public float Duzey { get; set; }

        /// <summary>Sürekli dalganın genliği.</summary>
        public float Dalga { get; set; } = 5f;

        public static float X(int sutun) => Sol + (sutun * Aralik);

        /// <summary>Yüzeye çarpan bir şey: <paramref name="x"/> çevresinde dalga başlatır (artı: yukarı).</summary>
        public void Sicrat(float x, float guc, float yaricap = 60f)
        {
            for (int i = 0; i < Sutun; i++)
            {
                float u = (X(i) - x) / yaricap;
                _hiz[i] += guc * Mathf.Exp(-u * u);
            }
        }

        public void Ilerlet(float dt)
        {
            _saat += dt;
            _artan = Mathf.Min(_artan + dt, 0.1f);
            while (_artan >= Adim)
            {
                _artan -= Adim;
                for (int i = 0; i < Sutun; i++)
                {
                    float sol = _y[Mathf.Max(0, i - 1)], sag = _y[Mathf.Min(Sutun - 1, i + 1)];
                    float ivme = (1500f * (sol + sag - (2f * _y[i]))) - (26f * _y[i]) - (2.1f * _hiz[i]);
                    _hiz[i] += ivme * Adim;
                }

                for (int i = 0; i < Sutun; i++)
                {
                    _y[i] = Mathf.Clamp(_y[i] + (_hiz[i] * Adim), -70f, 90f);
                }
            }
        }

        /// <summary>Verilen sütundaki yüzey; <paramref name="faz"/> arka kenarı ön kenardan ayırır.</summary>
        public float Yuzey(int sutun, float faz = 0f)
        {
            float x = X(sutun);
            float dalga = (Mathf.Sin((x * 0.011f) + (_saat * 2.1f) + faz) * 0.6f) + (Mathf.Sin((x * 0.023f) - (_saat * 1.5f) + (faz * 2f)) * 0.4f);
            return Duzey + _y[sutun] + (dalga * Dalga);
        }

        public float Yuzey(float x) => Yuzey(Mathf.Clamp(Mathf.RoundToInt((x - Sol) / Aralik), 0, Sutun - 1));
    }

    /// <summary>
    /// Suyun bir katmanı. Arka katman suyun üst yüzünü (yukarıdan görünen ince düzlem) kralın arkasına, ön katman saydam
    /// gövdesini ve köpüklü kenarını kralın önüne çizer; kral ikisinin arasında suyun içinde görünür.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SuKatmani : MaskableGraphic
    {
        /// <summary>Suyun üst yüzünün yukarıdan görünen derinliği.</summary>
        public const float Derinlik = 46f;

        private SuYuzeyi _yuzey;
        private bool _arka;

        public Color Isik { get; set; } = new Color(0.62f, 0.94f, 1f, 1f);
        public Color Orta { get; set; } = new Color(0.16f, 0.55f, 0.82f, 1f);
        public Color Koyu { get; set; } = new Color(0.05f, 0.20f, 0.48f, 1f);

        /// <summary>Suyun içinde duran gövdenin çevresindeki köpük halkası: yeri ve yarı eni (0: yok).</summary>
        public float HalkaX { get; set; }
        public float HalkaYariEni { get; set; }

        private float _saat;

        public static SuKatmani Kur(RectTransform sahne, string ad, SuYuzeyi yuzey, bool arka)
        {
            var alan = UiAraclari.Ac(ad, sahne);
            alan.pivot = new Vector2(0.5f, 0f);
            alan.offsetMin = alan.offsetMax = Vector2.zero;
            var su = alan.gameObject.AddComponent<SuKatmani>();
            su.raycastTarget = false;
            su._yuzey = yuzey;
            su._arka = arka;
            return su;
        }

        public void Yenile(float dt)
        {
            _saat += dt;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_yuzey == null || _yuzey.Duzey < 1f)
            {
                return;
            }

            if (_arka)
            {
                UstYuz(vh);
            }
            else
            {
                Govde(vh);
                Halka(vh);
            }
        }

        private void UstYuz(VertexHelper vh)
        {
            for (int i = 0; i < SuYuzeyi.Sutun; i++)
            {
                float x = SuYuzeyi.X(i);
                float on = _yuzey.Yuzey(i);
                float arka = _yuzey.Duzey + Derinlik + ((_yuzey.Yuzey(i, 1.7f) - _yuzey.Duzey) * 0.5f);
                float isilti = 0.5f + (0.5f * Mathf.Sin((x * 0.031f) + (_saat * 1.3f)));
                vh.AddVert(new Vector3(x, arka), Renk(Color.Lerp(Orta, Isik, 0.35f + (0.25f * isilti)), 0.86f), Vector2.zero);
                vh.AddVert(new Vector3(x, Mathf.Lerp(on, arka, 0.45f)), Renk(Color.Lerp(Orta, Isik, 0.55f + (0.3f * isilti)), 0.82f), Vector2.zero);
                vh.AddVert(new Vector3(x, on - 6f), Renk(Color.Lerp(Orta, Isik, 0.25f), 0.80f), Vector2.zero);
            }

            Seritler(vh, 0, 3);
        }

        private void Govde(VertexHelper vh)
        {
            for (int i = 0; i < SuYuzeyi.Sutun; i++)
            {
                float x = SuYuzeyi.X(i);
                float y = _yuzey.Yuzey(i);
                float kopuk = 7f + (3f * Mathf.Sin((x * 0.05f) + (_saat * 2.7f)));

                // Derinde ağır ağır gezen ışık.
                float isik = Mathf.Pow(0.5f + (0.5f * Mathf.Sin((x * 0.017f) + (_saat * 0.8f) + (Mathf.Sin((x * 0.006f) - (_saat * 0.5f)) * 2f))), 3f);
                vh.AddVert(new Vector3(x, y + 2f), Renk(Color.white, 0.92f), Vector2.zero);
                vh.AddVert(new Vector3(x, y - kopuk), Renk(Isik, 0.52f), Vector2.zero);
                vh.AddVert(new Vector3(x, Mathf.Max(0f, y - 60f)), Renk(Color.Lerp(Orta, Isik, 0.22f * isik), 0.40f), Vector2.zero);
                vh.AddVert(new Vector3(x, Mathf.Min(Mathf.Max(0f, y - 60f), y * 0.35f)), Renk(Color.Lerp(Color.Lerp(Orta, Koyu, 0.6f), Isik, 0.10f * isik), 0.50f), Vector2.zero);
                vh.AddVert(new Vector3(x, 0f), Renk(Koyu, 0.74f), Vector2.zero);
            }

            Seritler(vh, 0, 5);
        }

        private static void Seritler(VertexHelper vh, int ilk, int satir)
        {
            for (int i = 0; i < SuYuzeyi.Sutun - 1; i++)
            {
                int n = ilk + (i * satir);
                for (int j = 0; j < satir - 1; j++)
                {
                    vh.AddTriangle(n + j, n + satir + j, n + satir + j + 1);
                    vh.AddTriangle(n + j, n + satir + j + 1, n + j + 1);
                }
            }
        }

        /// <summary>Gövdenin önünden geçen iki açılıp sönen köpük yayı.</summary>
        private void Halka(VertexHelper vh)
        {
            if (HalkaYariEni <= 0f)
            {
                return;
            }

            const int Dilim = 22;
            float y = _yuzey.Yuzey(HalkaX) + (Derinlik * 0.42f);
            for (int h = 0; h < 2; h++)
            {
                float o = Mathf.Repeat((_saat * 0.55f) + (h * 0.5f), 1f);
                float rx = HalkaYariEni * (1f + (0.42f * o));
                float ry = Derinlik * (0.42f + (0.24f * o));
                float a = Mathf.Sin(o * Mathf.PI) * 0.7f;
                int ilk = vh.currentVertCount;
                for (int i = 0; i <= Dilim; i++)
                {
                    float aci = Mathf.PI * (1f + (i / (float)Dilim));
                    var yon = new Vector2(Mathf.Cos(aci), Mathf.Sin(aci));
                    float uc = Mathf.Sin((i / (float)Dilim) * Mathf.PI);
                    var renk = Renk(Color.white, a * uc);
                    vh.AddVert(new Vector3(HalkaX + (yon.x * rx), y + (yon.y * ry)), renk, Vector2.zero);
                    vh.AddVert(new Vector3(HalkaX + (yon.x * (rx + 5f)), y + (yon.y * (ry + (6f * uc)))), renk, Vector2.zero);
                }

                for (int i = 0; i < Dilim; i++)
                {
                    int n = ilk + (i * 2);
                    vh.AddTriangle(n, n + 1, n + 3);
                    vh.AddTriangle(n, n + 3, n + 2);
                }
            }
        }

        private Color32 Renk(Color renk, float a)
        {
            renk *= color;
            renk.a = a * color.a;
            return renk;
        }
    }

    /// <summary>Borudan dökülen su: ağızdan çıkıp yer çekimiyle suya inen, içinde çizgiler akan hüzme.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SuHuzmesi : MaskableGraphic
    {
        private const int Dilim = 20;
        private const int Yol = 7;
        private const float Yercekimi = 1700f;

        /// <summary>Borunun ağzı, sahne koordinatı.</summary>
        public Vector2 Agiz { get; set; }

        /// <summary>İndiği yükseklik (su yüzeyi).</summary>
        public float Taban { get; set; }

        /// <summary>Akış, 0–1: 0 kesik.</summary>
        public float Akis { get; set; } = 1f;

        /// <summary>Ağızdaki en, tuval birimi.</summary>
        public float En { get; set; } = 62f;

        /// <summary>Ağızdan çıkış hızı.</summary>
        public Vector2 CikisHizi { get; set; } = new Vector2(120f, -160f);

        private float _saat;

        /// <summary>Hüzmenin suya değdiği yer.</summary>
        public float InisX => Agiz.x + (CikisHizi.x * InisSuresi);

        private float InisSuresi
        {
            get
            {
                float dusus = Mathf.Max(1f, Agiz.y - Taban);
                float v = -CikisHizi.y;
                return (-v + Mathf.Sqrt((v * v) + (2f * Yercekimi * dusus))) / Yercekimi;
            }
        }

        public static SuHuzmesi Kur(RectTransform sahne, string ad)
        {
            var alan = UiAraclari.Ac(ad, sahne);
            alan.pivot = new Vector2(0.5f, 0f);
            alan.offsetMin = alan.offsetMax = Vector2.zero;
            var h = alan.gameObject.AddComponent<SuHuzmesi>();
            h.raycastTarget = false;
            return h;
        }

        public void Yenile(float dt)
        {
            _saat += dt;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Akis <= 0.02f || Agiz.y <= Taban)
            {
                return;
            }

            float sure = InisSuresi;
            for (int i = 0; i <= Dilim; i++)
            {
                float o = i / (float)Dilim;
                float t = o * sure;
                float x = Agiz.x + (CikisHizi.x * t);
                float y = Agiz.y + (CikisHizi.y * t) - (0.5f * Yercekimi * t * t);
                var hiz = new Vector2(CikisHizi.x, CikisHizi.y - (Yercekimi * t)).normalized;
                var yan = new Vector2(-hiz.y, hiz.x);
                float en = En * Akis * (1f + (0.45f * o)) * (1f + (0.05f * Mathf.Sin((_saat * 23f) - (o * 9f))));
                for (int j = 0; j < Yol; j++)
                {
                    float u = (j / (float)(Yol - 1)) - 0.5f;
                    var p = new Vector2(x, y) + (yan * (u * en));
                    // İçinden aşağı akan açık koyu çizgiler; kenarlar parlak ve ince.
                    float cizgi = Mathf.Sin((o * 11f) - (_saat * 26f) + (j * 2.4f) + (Mathf.Sin(j * 7.3f) * 3f));
                    float kenar = Mathf.Abs(u) * 2f;
                    var renk = Color.Lerp(new Color(0.24f, 0.62f, 0.90f), new Color(0.90f, 0.99f, 1f), Mathf.Clamp01(0.42f + (0.38f * cizgi) + (0.25f * kenar)));
                    renk.a = (kenar > 0.95f ? 0.25f : 0.86f) * Mathf.Clamp01(Akis * 3f) * color.a;
                    vh.AddVert(p, renk, Vector2.zero);
                }
            }

            for (int i = 0; i < Dilim; i++)
            {
                for (int j = 0; j < Yol - 1; j++)
                {
                    int n = (i * Yol) + j;
                    vh.AddTriangle(n, n + 1, n + Yol + 1);
                    vh.AddTriangle(n, n + Yol + 1, n + Yol);
                }
            }
        }
    }
}
