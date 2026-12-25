using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>Arı sürüsünün dizildiği şekiller.</summary>
    public enum SuruSekli
    {
        /// <summary>Dağınık bulut.</summary>
        Bulut,

        /// <summary>Ucu solda ok: krala doğru.</summary>
        Ok,

        /// <summary>Ünlem: "orada!".</summary>
        Unlem,

        Kalp,
        Tac,

        /// <summary>Kralın sakalı ve çizgili yeleği (ölçek 1: kralın kendi boyu, merkez ayakları).</summary>
        Yelek,
    }

    /// <summary>
    /// Kovandan çıkan arılar: her arı şekildeki yerine yayla çekilir, vızıldayarak titrer, gittiği yöne bakar. Bütün
    /// sürü iki çizimdir (gövdeler ve kanatlar); oynarken bellek ayırmaz. Koordinatlar sahneninkidir.
    /// </summary>
    public sealed class AriSurusu
    {
        public const int Adet = 26;

        private struct Ari
        {
            public Vector2 Konum, Hiz;
            public float Faz, Cap, Yon;
        }

        private readonly Ari[] _arilar = new Ari[Adet];
        private readonly Vector2[] _yerler = new Vector2[Adet];
        private AriCizimi _govdeler, _kanatlar;
        private SuruSekli _sekil = SuruSekli.Bulut;
        private float _zaman;

        /// <summary>Şeklin ortası.</summary>
        public Vector2 Merkez { get; set; }

        /// <summary>Şeklin yarıçapı.</summary>
        public float Olcek { get; set; } = 90f;

        /// <summary>Şeklin eğimi, derece.</summary>
        public float Aci { get; set; }

        /// <summary>Yerine çekilme gücü: büyükse şekil çabuk ve düzgün kurulur.</summary>
        public float Cekim { get; set; } = 26f;

        /// <summary>Arının eni, tuval birimi.</summary>
        public float Boy { get; set; } = 62f;

        public SuruSekli Sekil
        {
            get => _sekil;
            set
            {
                if (_sekil != value)
                {
                    _sekil = value;
                    YerleriKur();
                }
            }
        }

        public static AriSurusu Kur(RectTransform sahne, Sprite govde, Sprite kanat, Vector2 kovan)
        {
            var s = new AriSurusu { Merkez = kovan };
            for (int i = 0; i < Adet; i++)
            {
                s._arilar[i] = new Ari
                {
                    Konum = kovan, Faz = i * 1.7f, Cap = 0.86f + (0.28f * Mathf.Repeat(i * 0.618f, 1f)), Yon = 1f,
                };
            }

            s._govdeler = AriCizimi.Kur(sahne, "Arilar", govde, s, false);
            s._kanatlar = AriCizimi.Kur(sahne, "ArilarinKanatlari", kanat, s, true);
            s.YerleriKur();
            return s;
        }

        /// <summary>Sürüyü bir noktadan savurur: geri itme ya da sevinç patlaması.</summary>
        public void Dagit(Vector2 kaynak, float guc)
        {
            for (int i = 0; i < Adet; i++)
            {
                ref var a = ref _arilar[i];
                var yon = (a.Konum - kaynak).normalized + (Random.insideUnitCircle * 0.7f);
                a.Hiz += yon * (guc * Random.Range(0.6f, 1.25f));
            }
        }

        public void Ilerlet(float dt)
        {
            _zaman += dt;
            float r = Aci * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            float sonum = Mathf.Exp(-dt * 7.5f);
            for (int i = 0; i < Adet; i++)
            {
                ref var a = ref _arilar[i];
                var y = _yerler[i] * Olcek;
                float t = _zaman + a.Faz;
                var titre = new Vector2(Mathf.Sin(t * 5.3f) + Mathf.Sin(t * 8.9f), Mathf.Cos(t * 6.1f) + Mathf.Sin(t * 10.3f)) * 4.2f;
                var hedef = Merkez + new Vector2((y.x * c) - (y.y * s), (y.x * s) + (y.y * c)) + titre;
                var fark = hedef - a.Konum;
                a.Hiz = (a.Hiz + (fark * (Cekim * dt))) * sonum;
                a.Konum += (a.Hiz * dt) + (fark * Mathf.Min(1f, dt * 1.5f));
                if (Mathf.Abs(a.Hiz.x) > 26f)
                {
                    a.Yon = Mathf.MoveTowards(a.Yon, a.Hiz.x > 0f ? -1f : 1f, dt * 9f);
                }
            }

            _govdeler.SetVerticesDirty();
            _kanatlar.SetVerticesDirty();
        }

        private void YerleriKur()
        {
            for (int i = 0; i < Adet; i++)
            {
                _yerler[i] = Yer(_sekil, i);
            }
        }

        private static Vector2 Yer(SuruSekli sekil, int i)
        {
            float o = i / (float)Adet;
            switch (sekil)
            {
                case SuruSekli.Ok:
                {
                    // Baş: iki kanat ve uç (14); gövde: iki sıra (12).
                    if (i < 14)
                    {
                        float t = i / 2 / 6f;
                        float yan = i % 2 == 0 ? 1f : -1f;
                        return new Vector2(-1f + (t * 0.95f), yan * t * 0.80f);
                    }

                    int k = i - 14;
                    return new Vector2(-0.30f + (k / 2 * 0.27f), k % 2 == 0 ? 0.17f : -0.17f);
                }

                case SuruSekli.Unlem:
                {
                    if (i < 20)
                    {
                        float t = i / 2 / 9f;
                        return new Vector2((i % 2 == 0 ? 1f : -1f) * Mathf.Lerp(0.10f, 0.26f, t), Mathf.Lerp(-0.30f, 1f, t));
                    }

                    float a = (i - 20) / 6f * Mathf.PI * 2f;
                    return new Vector2(Mathf.Cos(a) * 0.17f, -0.80f + (Mathf.Sin(a) * 0.17f));
                }

                case SuruSekli.Kalp:
                {
                    float a = o * Mathf.PI * 2f;
                    float s = Mathf.Sin(a);
                    float y = (13f * Mathf.Cos(a)) - (5f * Mathf.Cos(2f * a)) - (2f * Mathf.Cos(3f * a)) - Mathf.Cos(4f * a);
                    return new Vector2(s * s * s, (y + 2f) / 16f);
                }

                case SuruSekli.Tac:
                {
                    // Taban (10) ve üç sivri uç (16).
                    if (i < 10)
                    {
                        return new Vector2(Mathf.Lerp(-0.85f, 0.85f, i / 9f), -0.50f);
                    }

                    float t = (i - 10) / 15f * 6f;
                    int kol = Mathf.Min(5, (int)t);
                    float[] x = { -0.95f, -0.42f, 0f, 0.42f, 0.95f };
                    float[] yk = { 0.55f, -0.02f, 0.85f, -0.02f, 0.55f };
                    if (kol == 0)
                    {
                        return Vector2.Lerp(new Vector2(-0.85f, -0.5f), new Vector2(x[0], yk[0]), t);
                    }

                    if (kol == 5)
                    {
                        return Vector2.Lerp(new Vector2(x[4], yk[4]), new Vector2(0.85f, -0.5f), t - 5f);
                    }

                    return Vector2.Lerp(new Vector2(x[kol - 1], yk[kol - 1]), new Vector2(x[kol], yk[kol]), t - kol);
                }

                case SuruSekli.Yelek:
                {
                    // Çeneden göbeğe daralan sakal: 6, 6, 5, 4, 3, 2.
                    int[] sira = { 6, 6, 5, 4, 3, 2 };
                    float[] yari = { 92f, 86f, 72f, 56f, 38f, 18f };
                    int k = i, s = 0;
                    while (k >= sira[s])
                    {
                        k -= sira[s++];
                    }

                    float t = sira[s] == 1 ? 0.5f : k / (float)(sira[s] - 1);
                    float u = (t * 2f) - 1f;
                    return new Vector2(u * yari[s], 236f - (s * 31f) + (u * u * 26f));
                }

                default:
                {
                    // Ayçiçeği dizilimi: eşit dağılmış bulut.
                    float r = Mathf.Sqrt((i + 0.5f) / Adet);
                    float a = i * 2.39996f;
                    return new Vector2(Mathf.Cos(a) * r * 1.15f, Mathf.Sin(a) * r * 0.8f);
                }
            }
        }

        /// <summary>Bütün arıların gövdelerini ya da kanatlarını tek çizimde çizer.</summary>
        [RequireComponent(typeof(CanvasRenderer))]
        private sealed class AriCizimi : MaskableGraphic
        {
            private AriSurusu _suru;
            private Sprite _sprite;
            private bool _kanat;
            private Vector4 _uv;
            private float _oran;

            public override Texture mainTexture => _sprite != null ? _sprite.texture : s_WhiteTexture;

            public static AriCizimi Kur(RectTransform sahne, string ad, Sprite sprite, AriSurusu suru, bool kanat)
            {
                var alan = UiAraclari.Ac(ad, sahne);
                alan.pivot = new Vector2(0.5f, 0f);
                alan.offsetMin = alan.offsetMax = Vector2.zero;
                var c = alan.gameObject.AddComponent<AriCizimi>();
                c.raycastTarget = false;
                c._suru = suru;
                c._sprite = sprite;
                c._kanat = kanat;
                if (sprite != null)
                {
                    c._uv = DataUtility.GetOuterUV(sprite);
                    c._oran = sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
                }

                return c;
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_suru == null || _sprite == null)
                {
                    return;
                }

                Color32 renk = _kanat ? new Color(1f, 1f, 1f, 0.78f) * color : color;
                for (int i = 0; i < Adet; i++)
                {
                    ref var a = ref _suru._arilar[i];
                    float en = _suru.Boy * a.Cap;
                    float don = Mathf.Clamp(a.Hiz.y * 0.05f, -26f, 26f) * -a.Yon * Mathf.Deg2Rad;
                    float c = Mathf.Cos(don), s = Mathf.Sin(don);
                    float yon = Mathf.Sign(a.Yon) * Mathf.Max(0.35f, Mathf.Abs(a.Yon));
                    var merkez = a.Konum;
                    float gx = en * 0.5f, gy = en * _oran * 0.5f;
                    float alt = -gy, ust = gy;
                    if (_kanat)
                    {
                        // Kanat sırttan çıkar, çırptıkça kısalıp uzar.
                        float cirp = 0.45f + (0.55f * Mathf.Abs(Mathf.Sin((_suru._zaman * 58f) + a.Faz)));
                        gx = en * 0.29f;
                        alt = en * 0.22f;
                        ust = alt + (gx * 2f * _oran * cirp);
                    }

                    float kay = _kanat ? en * 0.10f : 0f;
                    int n = vh.currentVertCount;
                    Kose(vh, merkez, (-gx + kay) * yon, alt, c, s, renk, new Vector2(_uv.x, _uv.y));
                    Kose(vh, merkez, (-gx + kay) * yon, ust, c, s, renk, new Vector2(_uv.x, _uv.w));
                    Kose(vh, merkez, (gx + kay) * yon, ust, c, s, renk, new Vector2(_uv.z, _uv.w));
                    Kose(vh, merkez, (gx + kay) * yon, alt, c, s, renk, new Vector2(_uv.z, _uv.y));
                    vh.AddTriangle(n, n + 1, n + 2);
                    vh.AddTriangle(n, n + 2, n + 3);
                }
            }

            private static void Kose(VertexHelper vh, Vector2 m, float x, float y, float c, float s, Color32 renk, Vector2 uv) =>
                vh.AddVert(m + new Vector2((x * c) - (y * s), (x * s) + (y * c)), renk, uv);
        }
    }
}
