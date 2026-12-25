using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Sağ kenarındaki menteşeden derinliğe doğru açılan levha (kapı kanadı): açıldıkça daralır, uzak kenarı küçülür ve
    /// gölgelenir. Resmin kendisi değişmez.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MenteseliLevha : MaskableGraphic
    {
        private const int Dilim = 12;
        private const float Odak = 900f;

        private Sprite _sprite;
        private float _aci;

        public override Texture mainTexture => _sprite != null ? _sprite.texture : s_WhiteTexture;

        /// <summary>Açıklık, derece: 0 kapalı, 90 yandan görünür.</summary>
        public float Aci
        {
            get => _aci;
            set
            {
                if (!Mathf.Approximately(_aci, value))
                {
                    _aci = value;
                    SetVerticesDirty();
                }
            }
        }

        /// <summary>Var olan resmi levhaya çevirir (yerini ve boyunu korur).</summary>
        public static MenteseliLevha Cevir(Image resim)
        {
            var nesne = resim.gameObject;
            var sprite = resim.sprite;
            DestroyImmediate(resim);
            var levha = nesne.AddComponent<MenteseliLevha>();
            levha._sprite = sprite;
            levha.raycastTarget = false;
            levha.enabled = sprite != null;
            return levha;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_sprite == null)
            {
                return;
            }

            var r = GetPixelAdjustedRect();
            var uv = DataUtility.GetOuterUV(_sprite);
            float s = Mathf.Sin(_aci * Mathf.Deg2Rad), c = Mathf.Cos(_aci * Mathf.Deg2Rad);
            float orta = r.yMin + (r.height * 0.55f);
            for (int i = 0; i <= Dilim; i++)
            {
                float u = i / (float)Dilim;
                float uzak = (1f - u) * r.width;
                float olcek = Odak / (Odak + (uzak * s));
                float x = r.xMax - (uzak * c * olcek);
                var renk = color * Color.Lerp(Color.white, new Color(0.42f, 0.36f, 0.50f), s * (0.55f + (0.45f * (1f - u))));
                renk.a = color.a;
                vh.AddVert(new Vector3(x, orta + ((r.yMin - orta) * olcek)), renk, new Vector2(Mathf.Lerp(uv.x, uv.z, u), uv.y));
                vh.AddVert(new Vector3(x, orta + ((r.yMax - orta) * olcek)), renk, new Vector2(Mathf.Lerp(uv.x, uv.z, u), uv.w));
            }

            for (int i = 0; i < Dilim; i++)
            {
                int n = i * 2;
                vh.AddTriangle(n, n + 1, n + 3);
                vh.AddTriangle(n, n + 3, n + 2);
            }
        }
    }
}
