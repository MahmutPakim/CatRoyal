using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>Bir parçacık atışının ayarları; açı derecedir (0 sağ, 90 yukarı).</summary>
    public struct ParcacikAtisi
    {
        public Vector2 Konum;

        /// <summary>Çıkış noktasının iki yana dağılımı.</summary>
        public Vector2 Yayilma;
        public float Aci, AciYayilma;
        public float Hiz, HizYayilma;
        public float Omur, OmurYayilma;
        public float Boy, BoyYayilma;

        /// <summary>Aşağı doğru ivme (eksi verilirse yükselir).</summary>
        public float Yercekimi;

        /// <summary>Hava direnci: saniyede hızın kaybolan payı.</summary>
        public float Direnc;

        /// <summary>En çok bu hızla döner, derece/sn.</summary>
        public float Donme;

        /// <summary>Ömrünün sonundaki boyunun başındakine oranı (0: küçülerek biter, 2: iki katına açılır).</summary>
        public float SonBoy;
        public Color Renk;
        public Color SonRenk;

        /// <summary>Parça hızının yönüne uzansın mı (damla, kıvılcım)?</summary>
        public bool YoneBak;

        /// <summary>Yazı tura gibi takla atma hızı, radyan/sn (sikke): genişliği daralıp açılır.</summary>
        public float Takla;

        /// <summary>Bu yüksekliğin altına inen parça söner (su yüzeyi, zemin); 0: denetlenmez.</summary>
        public float Taban;
    }

    /// <summary>
    /// Kurtarma sahnelerinin parçacıkları: damla, köpük, toz, kıymık, sikke, tüy. Bir katman tek görselle, tek çizimde
    /// çizilir; parça sayısı kurulurken bellidir, oynarken bellek ayırmaz. Koordinatlar sahneninkidir (x ortadan, y alttan).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SahneParcaciklari : MaskableGraphic
    {
        private struct Parca
        {
            public Vector2 Konum, Hiz;
            public float Yas, Omur, Boy, SonBoy, Aci, Donme, Yercekimi, Direnc, Taban, Takla, TaklaAcisi;
            public Color Renk, SonRenk;
            public bool YoneBak;
        }

        private Parca[] _parcalar;
        private int _siradaki;
        private int _canli;
        private Sprite _sprite;
        private Vector4 _uv = new Vector4(0f, 0f, 1f, 1f);
        private float _oran = 1f;

        public override Texture mainTexture => _sprite != null ? _sprite.texture : s_WhiteTexture;

        /// <summary>Yaşayan parça sayısı.</summary>
        public int Canli => _canli;

        public static SahneParcaciklari Kur(RectTransform sahne, string ad, Sprite sprite, int kapasite)
        {
            var alan = UiAraclari.Ac(ad, sahne);
            alan.pivot = new Vector2(0.5f, 0f);
            alan.offsetMin = alan.offsetMax = Vector2.zero;
            var p = alan.gameObject.AddComponent<SahneParcaciklari>();
            p.raycastTarget = false;
            p._parcalar = new Parca[kapasite];
            p._sprite = sprite;
            if (sprite != null)
            {
                p._uv = DataUtility.GetOuterUV(sprite);
                p._oran = sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
            }

            return p;
        }

        /// <summary><paramref name="adet"/> parça atar; yer kalmadıysa en eskilerin yerine geçer.</summary>
        public void At(in ParcacikAtisi a, int adet)
        {
            if (_sprite == null)
            {
                return; // Çizimi olmayan parçacık beyaz kare görünürdü.
            }

            for (int i = 0; i < adet; i++)
            {
                ref var p = ref _parcalar[_siradaki];
                _siradaki = (_siradaki + 1) % _parcalar.Length;
                float aci = (a.Aci + Random.Range(-a.AciYayilma, a.AciYayilma)) * Mathf.Deg2Rad;
                float hiz = a.Hiz + Random.Range(-a.HizYayilma, a.HizYayilma);
                p.Konum = a.Konum + new Vector2(Random.Range(-a.Yayilma.x, a.Yayilma.x), Random.Range(-a.Yayilma.y, a.Yayilma.y));
                p.Hiz = new Vector2(Mathf.Cos(aci), Mathf.Sin(aci)) * hiz;
                p.Yas = 0f;
                p.Omur = Mathf.Max(0.05f, a.Omur + Random.Range(-a.OmurYayilma, a.OmurYayilma));
                p.Boy = Mathf.Max(1f, a.Boy + Random.Range(-a.BoyYayilma, a.BoyYayilma));
                p.SonBoy = a.SonBoy;
                p.Aci = a.YoneBak ? 0f : (a.Donme != 0f ? Random.Range(0f, 360f) : 0f);
                p.Donme = Random.Range(-a.Donme, a.Donme);
                p.Yercekimi = a.Yercekimi;
                p.Direnc = a.Direnc;
                p.Taban = a.Taban;
                p.Takla = a.Takla * Random.Range(0.7f, 1.3f);
                p.TaklaAcisi = a.Takla != 0f ? Random.Range(0f, 6.28f) : 0f;
                p.Renk = a.Renk;
                p.SonRenk = a.SonRenk;
                p.YoneBak = a.YoneBak;
            }

            _canli = Mathf.Max(_canli, 1);
        }

        public void Temizle()
        {
            for (int i = 0; i < _parcalar.Length; i++)
            {
                _parcalar[i].Omur = 0f;
            }

            _canli = 0;
            SetVerticesDirty();
        }

        /// <summary>Sahne her karede çağırır; sahne durunca parçalar da durur.</summary>
        public void Ilerlet(float dt)
        {
            if (_canli == 0)
            {
                return;
            }

            _canli = 0;
            for (int i = 0; i < _parcalar.Length; i++)
            {
                ref var p = ref _parcalar[i];
                if (p.Omur <= 0f)
                {
                    continue;
                }

                p.Yas += dt;
                p.Hiz *= Mathf.Max(0f, 1f - (p.Direnc * dt));
                p.Hiz.y -= p.Yercekimi * dt;
                p.Konum += p.Hiz * dt;
                p.Aci += p.Donme * dt;
                p.TaklaAcisi += p.Takla * dt;
                if (p.Yas >= p.Omur || (p.Taban > 0f && p.Konum.y < p.Taban && p.Hiz.y < 0f))
                {
                    p.Omur = 0f;
                    continue;
                }

                _canli++;
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_parcalar == null)
            {
                return;
            }

            for (int i = 0; i < _parcalar.Length; i++)
            {
                ref var p = ref _parcalar[i];
                if (p.Omur <= 0f)
                {
                    continue;
                }

                float o = p.Yas / p.Omur;
                float boy = p.Boy * Mathf.Lerp(1f, p.SonBoy, o);
                float aci = p.YoneBak ? Mathf.Atan2(p.Hiz.y, p.Hiz.x) - (Mathf.PI * 0.5f) : p.Aci * Mathf.Deg2Rad;
                var renk = Color.Lerp(p.Renk, p.SonRenk, o) * color;
                renk.a *= Mathf.Clamp01(o * 14f) * Mathf.Clamp01((1f - o) * 5f);
                Color32 c = renk;
                var ux = new Vector2(Mathf.Cos(aci), Mathf.Sin(aci)) * (boy * 0.5f);
                var uy = new Vector2(-Mathf.Sin(aci), Mathf.Cos(aci)) * (boy * _oran * 0.5f);
                if (p.Takla != 0f)
                {
                    ux *= Mathf.Max(0.16f, Mathf.Abs(Mathf.Cos(p.TaklaAcisi)));
                }

                if (p.YoneBak)
                {
                    uy *= 1f + Mathf.Clamp(p.Hiz.magnitude / 900f, 0f, 1.2f);
                }

                int n = vh.currentVertCount;
                vh.AddVert(p.Konum - ux - uy, c, new Vector2(_uv.x, _uv.y));
                vh.AddVert(p.Konum - ux + uy, c, new Vector2(_uv.x, _uv.w));
                vh.AddVert(p.Konum + ux + uy, c, new Vector2(_uv.z, _uv.w));
                vh.AddVert(p.Konum + ux - uy, c, new Vector2(_uv.z, _uv.y));
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
