using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// İki nokta arasında gerilen ip: ağırlığıyla sarkar, çekilince dalgalanır. Kenarları koyu, ortası açık çizilir;
    /// üstünde büküm çizgileri akar. Noktalar sahne koordinatıdır.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class IpEgrisi : MaskableGraphic
    {
        private const int Dilim = 28;

        private float _akis;

        public Vector2 Bas { get; set; }

        public Vector2 Son { get; set; }

        /// <summary>Ortasının aşağı sarkması.</summary>
        public float Sarkma { get; set; }

        /// <summary>Dalganın yüksekliği.</summary>
        public float Dalga { get; set; }

        public float Kalinlik { get; set; } = 15f;

        /// <summary>İpin görünen payı: baştan sona doğru 0–1.</summary>
        public float Uzunluk { get; set; } = 1f;

        /// <summary>Yumağa doğru akma hızı, tuval birimi/sn.</summary>
        public float Hiz { get; set; } = 900f;

        public Color Acik { get; set; } = new Color(0.93f, 0.26f, 0.26f);

        public Color Koyu { get; set; } = new Color(0.58f, 0.08f, 0.14f);

        public static IpEgrisi Kur(RectTransform sahne, string ad)
        {
            var alan = UiAraclari.Ac(ad, sahne);
            alan.pivot = new Vector2(0.5f, 0f);
            alan.offsetMin = alan.offsetMax = Vector2.zero;
            var ip = alan.gameObject.AddComponent<IpEgrisi>();
            ip.raycastTarget = false;
            return ip;
        }

        public void Ilerlet(float dt)
        {
            _akis += dt * Hiz;
            SetVerticesDirty();
        }

        private Vector2 Nokta(float t)
        {
            var orta = ((Bas + Son) * 0.5f) - new Vector2(0f, Sarkma * 2f);
            float u = 1f - t;
            var p = (u * u * Bas) + (2f * u * t * orta) + (t * t * Son);
            var d = (Son - Bas).normalized;
            var dik = new Vector2(-d.y, d.x);
            return p + (dik * (Dalga * Mathf.Sin((t * 11f) - (_akis * 0.02f)) * Mathf.Sin(t * Mathf.PI)));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Uzunluk <= 0.01f || color.a <= 0.01f)
            {
                return;
            }

            float yol = 0f;
            var once = Nokta(0f);
            for (int i = 0; i <= Dilim; i++)
            {
                float t = i / (float)Dilim * Mathf.Clamp01(Uzunluk);
                var p = Nokta(t);
                var yon = (Nokta(Mathf.Min(1f, t + 0.01f)) - Nokta(Mathf.Max(0f, t - 0.01f))).normalized;
                var dik = new Vector2(-yon.y, yon.x) * (Kalinlik * 0.5f);
                yol += (p - once).magnitude;
                once = p;

                // Büküm: açıklık ip boyunca dalgalanır.
                float bukum = 0.5f + (0.5f * Mathf.Sin((yol - _akis) * 0.32f));
                var orta = Color.Lerp(Color.Lerp(Koyu, Acik, 0.55f), Color.Lerp(Acik, Color.white, 0.16f), bukum) * color;
                var kenar = Koyu * color;
                orta.a = kenar.a = color.a;
                vh.AddVert(p - dik, kenar, Vector2.zero);
                vh.AddVert(p + (dik * 0.15f), orta, Vector2.zero);
                vh.AddVert(p + dik, kenar, Vector2.zero);
                if (i == 0)
                {
                    continue;
                }

                int n = vh.currentVertCount - 6;
                for (int k = 0; k < 2; k++)
                {
                    vh.AddTriangle(n + k, n + k + 1, n + k + 4);
                    vh.AddTriangle(n + k, n + k + 4, n + k + 3);
                }
            }
        }
    }
}
