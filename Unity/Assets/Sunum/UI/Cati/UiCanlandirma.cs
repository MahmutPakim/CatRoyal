using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Cati
{
    /// <summary>Arayüz animasyonlarının saati: zaman ölçeğinden bağımsızdır; kare kare kayıtta kayıt hızına uyar.</summary>
    public static class UiZaman
    {
        public static float Delta => Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Time.unscaledDeltaTime;
    }

    /// <summary>Kodla çizilen küçük ortak dokular (yumuşak nokta, damla); bir kez kurulur.</summary>
    public static class SunumDokulari
    {
        private static Sprite _nokta;
        private static Sprite _damla;
        private static Sprite _daire;
        private static Sprite _gozBebegi;
        private static Sprite _isinlar;
        private static Sprite _isikSeridi;
        private static Sprite _kenarIsigi;

        /// <summary>Ortası saydam, kenarlara doğru koyulaşan çerçeve (alarm kızarması).</summary>
        public static Sprite KenarIsigi => _kenarIsigi != null ? _kenarIsigi : _kenarIsigi = Ciz("KenarIsigi", 128, (u, v) =>
        {
            float x = Mathf.Pow(Mathf.Abs(u), 5.5f), y = Mathf.Pow(Mathf.Abs(v), 5.5f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Pow(x + y, 0.8f)));
        });

        /// <summary>Keskin kenarlı dolu beyaz daire (rozet).</summary>
        public static Sprite Daire => _daire != null ? _daire : _daire = Ciz("Daire", 128, (u, v) =>
            new Color(1f, 1f, 1f, Mathf.Clamp01((0.98f - Mathf.Sqrt((u * u) + (v * v))) * 50f)));

        /// <summary>Kenara doğru sönen beyaz daire.</summary>
        public static Sprite YumusakNokta => _nokta != null ? _nokta : _nokta = Ciz("YumusakNokta", 64, (u, v) =>
        {
            float d = Mathf.Sqrt((u * u) + (v * v));
            float a = Mathf.Clamp01(1f - d);
            return new Color(1f, 1f, 1f, a * a * (3f - (2f * a)));
        });

        /// <summary>Boydan boya ışık şeridi: geniş bir bant ve yanında ince bir çizgi, iki yana doğru söner.</summary>
        public static Sprite IsikSeridi => _isikSeridi != null ? _isikSeridi : _isikSeridi = Ciz("IsikSeridi", 64, (u, v) =>
        {
            float bant = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.30f, Mathf.Abs(u + 0.28f)));
            float cizgi = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.05f, Mathf.Abs(u - 0.66f)));
            return new Color(1f, 1f, 1f, Mathf.Clamp01(bant + (0.7f * cizgi)));
        });

        /// <summary>Ortadan yayılan, dışa doğru sönen ışık hüzmeleri.</summary>
        public static Sprite Isinlar => _isinlar != null ? _isinlar : _isinlar = Ciz("Isinlar", 256, (u, v) =>
        {
            float d = Mathf.Sqrt((u * u) + (v * v));
            float dalga = 0.5f + (0.5f * Mathf.Cos(Mathf.Atan2(v, u) * 12f));
            float huzme = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.75f, dalga));
            float sonme = Mathf.Clamp01(1f - d);
            float a = (huzme * 0.75f * sonme) + (0.9f * Mathf.Pow(sonme, 2.2f));
            return new Color(1f, 0.93f, 0.62f, Mathf.Clamp01(a));
        });

        /// <summary>Çizgi film göz bebeği: keskin kenarlı koyu daire ve sol üstte iki parıltı.</summary>
        public static Sprite GozBebegi => _gozBebegi != null ? _gozBebegi : _gozBebegi = Ciz("GozBebegi", 64, (u, v) =>
        {
            float r = Mathf.Sqrt((u * u) + (v * v));
            float buyuk = Mathf.Clamp01((0.27f - Mathf.Sqrt(((u + 0.30f) * (u + 0.30f)) + ((v - 0.34f) * (v - 0.34f)))) * 22f);
            float kucuk = Mathf.Clamp01((0.12f - Mathf.Sqrt(((u - 0.28f) * (u - 0.28f)) + ((v + 0.32f) * (v + 0.32f)))) * 22f) * 0.7f;
            var renk = Color.Lerp(new Color(0.10f, 0.06f, 0.12f), new Color(0.20f, 0.12f, 0.22f), r);
            renk = Color.Lerp(renk, Color.white, Mathf.Max(buyuk, kucuk));
            renk.a = Mathf.Clamp01((0.94f - r) * 22f);
            return renk;
        });

        /// <summary>Ter ya da gözyaşı damlası.</summary>
        public static Sprite Damla => _damla != null ? _damla : _damla = Ciz("Damla", 64, (u, v) =>
        {
            // Altta daire, yukarı doğru sivrilir.
            float yari = v < -0.25f ? Mathf.Sqrt(Mathf.Max(0f, 0.5f - ((v + 0.25f) * (v + 0.25f)))) : 0.707f * Mathf.Pow(Mathf.Clamp01((0.95f - v) / 1.2f), 1.25f);
            float a = Mathf.Clamp01((yari - Mathf.Abs(u)) * 14f);
            float parlak = Mathf.Clamp01(1f - (Mathf.Sqrt(((u + 0.22f) * (u + 0.22f)) + ((v + 0.2f) * (v + 0.2f))) / 0.28f));
            float kenar = Mathf.Clamp01((yari - Mathf.Abs(u)) * 3f);
            var renk = Color.Lerp(new Color(0.30f, 0.62f, 0.95f), new Color(0.72f, 0.91f, 1f), kenar);
            renk = Color.Lerp(renk, Color.white, parlak);
            renk.a = a;
            return renk;
        });

        private static Sprite Ciz(string ad, int boy, Func<float, float, Color> renk)
        {
            var doku = new Texture2D(boy, boy, TextureFormat.RGBA32, false) { name = ad, wrapMode = TextureWrapMode.Clamp };
            var pikseller = new Color[boy * boy];
            for (int y = 0; y < boy; y++)
            {
                for (int x = 0; x < boy; x++)
                {
                    pikseller[(y * boy) + x] = renk((((x + 0.5f) / boy) * 2f) - 1f, (((y + 0.5f) / boy) * 2f) - 1f);
                }
            }

            doku.SetPixels(pikseller);
            doku.Apply();
            return Sprite.Create(doku, new Rect(0, 0, boy, boy), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }

    /// <summary>
    /// Öğe her etkinleştiğinde yaylanarak büyür (ease-out-back). Düzen grubunu bozmaz (yalnız ölçek). İstenirse
    /// gecikmeli başlar; <see cref="Nabiz"/> verilirse yerleştikten sonra hafifçe atar.
    /// </summary>
    public sealed class BelirmeEfekti : MonoBehaviour
    {
        private const float Sure = 0.34f;

        private float _gecen = -1f;

        /// <summary>Etkinleşmeden sonra bekleme, saniye.</summary>
        public float Gecikme { get; set; }

        /// <summary>Başlangıç ölçeği.</summary>
        public float IlkOlcek { get; set; } = 0.6f;

        /// <summary>Yerleştikten sonraki nabzın büyüklüğü (0: yok).</summary>
        public float Nabiz { get; set; }

        public static BelirmeEfekti Ekle(Component hedef, float gecikme = 0f, float ilkOlcek = 0.6f, float nabiz = 0f)
        {
            var efekt = hedef.GetComponent<BelirmeEfekti>();
            if (efekt == null)
            {
                efekt = hedef.gameObject.AddComponent<BelirmeEfekti>();
            }

            efekt.Gecikme = gecikme;
            efekt.IlkOlcek = ilkOlcek;
            efekt.Nabiz = nabiz;
            efekt.Baslat();
            return efekt;
        }

        public void Baslat()
        {
            _gecen = 0f;
            Uygula();
        }

        private void OnEnable() => Baslat();

        private void OnDisable()
        {
            _gecen = -1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (_gecen < 0f)
            {
                return;
            }

            _gecen += Mathf.Min(UiZaman.Delta, 0.05f);
            Uygula();
        }

        private void Uygula()
        {
            float t = _gecen - Gecikme;
            float olcek;
            if (t <= 0f)
            {
                olcek = Gecikme > 0f ? 0f : IlkOlcek;
            }
            else if (t < Sure)
            {
                float o = (t / Sure) - 1f;
                const float C = 1.9f;
                olcek = Mathf.LerpUnclamped(IlkOlcek, 1f, 1f + ((C + 1f) * o * o * o) + (C * o * o));
            }
            else if (Nabiz > 0f)
            {
                olcek = 1f + (Nabiz * Mathf.Sin((t - Sure) * 3.4f));
            }
            else
            {
                olcek = 1f;
                _gecen = -1f;
            }

            transform.localScale = new Vector3(olcek, olcek, 1f);
        }
    }

    /// <summary>Konfeti ve ışık tozu: tek çizimde yüzlerce küçük parça. Dokunmayı yakalamaz, bellek ayırmaz.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ParcaYagmuru : MaskableGraphic
    {
        private struct Parca
        {
            public Vector2 Konum;
            public Vector2 Hiz;
            public Vector2 Boy;
            public float Aci;
            public float Donme;
            public float Faz;
            public float Yas;
            public float Omur;
            public Color Renk;
        }

        private static readonly Color[] KonfetiRenkleri =
        {
            new Color(1f, 0.80f, 0.22f), new Color(0.95f, 0.28f, 0.36f), new Color(0.42f, 0.78f, 1f),
            new Color(0.55f, 0.88f, 0.36f), new Color(0.80f, 0.48f, 0.95f), new Color(1f, 0.98f, 0.90f),
        };

        private Parca[] _parcalar = Array.Empty<Parca>();
        private int _sayi;
        private bool _toz;

        public override Texture mainTexture => _toz ? SunumDokulari.YumusakNokta.texture : s_WhiteTexture;

        /// <summary>Alanı kaplayan konfeti katmanı; <see cref="Patlat"/> ile atılır.</summary>
        public static ParcaYagmuru KonfetiKur(Transform ebeveyn)
        {
            var p = UiAraclari.Ac("Konfeti", ebeveyn).gameObject.AddComponent<ParcaYagmuru>();
            p.raycastTarget = false;
            p._parcalar = new Parca[180];
            return p;
        }

        /// <summary>Alanı kaplayan, ağır ağır yükselen ışık tozu.</summary>
        public static ParcaYagmuru TozKur(Transform ebeveyn, int sayi = 36)
        {
            var p = UiAraclari.Ac("IsikTozu", ebeveyn).gameObject.AddComponent<ParcaYagmuru>();
            p.raycastTarget = false;
            p._toz = true;
            p._parcalar = new Parca[sayi];
            p._sayi = sayi;
            return p;
        }

        /// <summary>İki alt köşeden ortaya doğru konfeti atar.</summary>
        public void Patlat()
        {
            var alan = rectTransform.rect;
            _sayi = _parcalar.Length;
            for (int i = 0; i < _sayi; i++)
            {
                float yan = i % 2 == 0 ? -1f : 1f;
                float aci = UnityEngine.Random.Range(52f, 86f) * Mathf.Deg2Rad;
                float hiz = UnityEngine.Random.Range(0.9f, 1.75f) * alan.height;
                _parcalar[i] = new Parca
                {
                    Konum = new Vector2(alan.center.x + (yan * alan.width * 0.52f), alan.yMin + (alan.height * 0.22f)),
                    Hiz = new Vector2(-yan * Mathf.Cos(aci) * hiz * 0.75f, Mathf.Sin(aci) * hiz),
                    Boy = new Vector2(UnityEngine.Random.Range(14f, 26f), UnityEngine.Random.Range(22f, 38f)),
                    Aci = UnityEngine.Random.Range(0f, 360f),
                    Donme = UnityEngine.Random.Range(-360f, 360f),
                    Faz = UnityEngine.Random.Range(0f, 6.28f),
                    Yas = -UnityEngine.Random.Range(0f, 0.25f),
                    Omur = UnityEngine.Random.Range(2.6f, 4.2f),
                    Renk = KonfetiRenkleri[i % KonfetiRenkleri.Length],
                };
            }

            SetVerticesDirty();
        }

        public void Temizle()
        {
            _sayi = 0;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (_sayi == 0)
            {
                return;
            }

            float dt = Mathf.Min(UiZaman.Delta, 0.05f);
            var alan = rectTransform.rect;
            bool canli = false;
            for (int i = 0; i < _sayi; i++)
            {
                ref var p = ref _parcalar[i];
                p.Yas += dt;
                if (_toz)
                {
                    if (p.Yas >= p.Omur)
                    {
                        bool ilk = p.Omur <= 0f;
                        float boy = UnityEngine.Random.Range(8f, 26f);
                        p.Omur = UnityEngine.Random.Range(4f, 8f);
                        p.Yas = ilk ? UnityEngine.Random.Range(0f, p.Omur) : 0f;
                        p.Boy = new Vector2(boy, boy);
                        p.Konum = new Vector2(UnityEngine.Random.Range(alan.xMin, alan.xMax), UnityEngine.Random.Range(alan.yMin, alan.yMax));
                        p.Hiz = new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(18f, 52f));
                        p.Faz = UnityEngine.Random.Range(0f, 6.28f);
                        p.Renk = Color.Lerp(new Color(1f, 0.85f, 0.45f), Color.white, UnityEngine.Random.value * 0.5f);
                    }

                    p.Konum += p.Hiz * dt;
                    canli = true;
                    continue;
                }

                if (p.Yas < 0f || p.Yas >= p.Omur)
                {
                    canli |= p.Yas < 0f;
                    continue;
                }

                canli = true;
                // Hava direnci: hızlı fırlar, sonra salınarak düşer.
                p.Hiz.x *= Mathf.Max(0f, 1f - (1.9f * dt));
                p.Hiz.y = Mathf.Max(p.Hiz.y - (alan.height * 1.5f * dt), -alan.height * 0.24f);
                p.Konum += p.Hiz * dt;
                p.Konum.x += Mathf.Sin((p.Yas * 3.2f) + p.Faz) * 70f * dt;
                p.Aci += p.Donme * dt;
            }

            if (!canli)
            {
                _sayi = 0;
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i < _sayi; i++)
            {
                ref var p = ref _parcalar[i];
                if (p.Yas < 0f || p.Yas >= p.Omur)
                {
                    continue;
                }

                float oran = p.Yas / p.Omur;
                var renk = p.Renk;
                float en = p.Boy.x;
                if (_toz)
                {
                    renk.a = Mathf.Sin(oran * Mathf.PI) * (0.35f + (0.3f * Mathf.Sin((p.Yas * 3f) + p.Faz)));
                }
                else
                {
                    // Takla atan kâğıt: eni daralıp genişler, arka yüzü koyudur.
                    float takla = Mathf.Cos((p.Yas * 7f) + p.Faz);
                    en *= Mathf.Abs(takla);
                    if (takla < 0f)
                    {
                        renk = Color.Lerp(renk, Color.black, 0.28f);
                    }

                    renk.a = Mathf.Clamp01((1f - oran) * 4f);
                }

                float r = p.Aci * Mathf.Deg2Rad;
                var ux = new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * (en * 0.5f);
                var uy = new Vector2(-Mathf.Sin(r), Mathf.Cos(r)) * (p.Boy.y * 0.5f);
                renk *= color;
                Color32 c = renk;
                int n = vh.currentVertCount;
                vh.AddVert(p.Konum - ux - uy, c, new Vector2(0f, 0f));
                vh.AddVert(p.Konum - ux + uy, c, new Vector2(0f, 1f));
                vh.AddVert(p.Konum + ux + uy, c, new Vector2(1f, 1f));
                vh.AddVert(p.Konum + ux - uy, c, new Vector2(1f, 0f));
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }

    /// <summary>
    /// Ekran geçişi: yeni ekran, altın kenarlı mor bir perdenin ortasında büyüyen daireden açılır. Dokunmayı tutmaz,
    /// akışı bekletmez; yalnız üstte çizilir.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GecisPerdesi : MaskableGraphic
    {
        private const float Sure = 0.55f;
        private const int Dilim = 56;

        private static readonly Color32 Perde = new Color32(46, 16, 74, 255);
        private static readonly Color32 Altin = new Color32(255, 205, 84, 255);

        private float _gecen = Sure;

        public static GecisPerdesi Kur(Transform katman)
        {
            var perde = UiAraclari.Ac("GecisPerdesi", katman).gameObject.AddComponent<GecisPerdesi>();
            perde.raycastTarget = false;
            return perde;
        }

        /// <summary>Perdeyi kapalıdan açar.</summary>
        public void Ac()
        {
            // Aynı karede iki geçiş (ekran kalkar, yenisi gelir) tek açılıştır.
            _gecen = 0f;
            transform.SetAsLastSibling();
            SetVerticesDirty();
        }

        private void Update()
        {
            if (_gecen >= Sure)
            {
                return;
            }

            _gecen += Mathf.Min(UiZaman.Delta, 0.04f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_gecen >= Sure)
            {
                return;
            }

            var alan = rectTransform.rect;
            float dis = Mathf.Sqrt((alan.width * alan.width) + (alan.height * alan.height));
            float o = _gecen / Sure;
            float r = dis * 0.55f * o * o * (2.2f - (1.2f * o));
            float kenar = Mathf.Lerp(10f, 34f, o);
            for (int i = 0; i <= Dilim; i++)
            {
                float a = i * Mathf.PI * 2f / Dilim;
                var yon = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(alan.center + (yon * r), Altin, Vector2.zero);
                vh.AddVert(alan.center + (yon * (r + kenar)), Altin, Vector2.zero);
                vh.AddVert(alan.center + (yon * (r + kenar)), Perde, Vector2.zero);
                vh.AddVert(alan.center + (yon * (dis + kenar)), Perde, Vector2.zero);
            }

            for (int i = 0; i < Dilim; i++)
            {
                int n = i * 4;
                vh.AddTriangle(n, n + 1, n + 5);
                vh.AddTriangle(n, n + 5, n + 4);
                vh.AddTriangle(n + 2, n + 3, n + 7);
                vh.AddTriangle(n + 2, n + 7, n + 6);
            }
        }
    }

    /// <summary>
    /// Oyun duyurusu ("Son 5 hamle!", "Başardın!"): kurdele soldan yaylanarak girer, kısa durur, sağa çıkar.
    /// Dokunmayı tutmaz, oyunu bekletmez.
    /// </summary>
    public sealed class DuyuruKurdelesi : MonoBehaviour
    {
        private const float Giris = 0.34f;
        private const float Cikis = 0.26f;

        private RectTransform _govde;
        private TMP_Text _yazi;
        private float _gecen = -1f;
        private float _durma;
        private float _yer;
        private float _boy = 1f;

        /// <summary>Şu an görünen duyuru; yoksa null.</summary>
        public string Metin => _gecen >= 0f ? _yazi.text : null;

        /// <param name="boy">Kurdelenin ölçeği (dar yerde küçük durur).</param>
        public static DuyuruKurdelesi Kur(Transform katman, UiTema tema, float boy = 1f)
        {
            var kok = UiAraclari.Ac("Duyuru", katman);
            var duyuru = kok.gameObject.AddComponent<DuyuruKurdelesi>();
            var govde = UiAraclari.Ac("Govde", kok);
            govde.sizeDelta = new Vector2(980f, 270f);
            var sprite = tema.Gorsel(UiAnahtarlari.Serit);
            if (sprite != null)
            {
                var resim = govde.gameObject.AddComponent<Image>();
                resim.sprite = sprite;
                resim.raycastTarget = false;
            }

            var alan = UiAraclari.Ac("Yazi", govde);
            alan.anchorMin = new Vector2(0.15f, 0.24f);
            alan.anchorMax = new Vector2(0.85f, 0.86f);
            var yazi = alan.gameObject.AddComponent<TextMeshProUGUI>();
            tema.Yazdir(yazi, tema.BaslikBoyutu * 1.25f, tema.Metin);
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.enableAutoSizing = true;
            yazi.fontSizeMin = 30f;
            yazi.fontSizeMax = tema.BaslikBoyutu * 1.25f;
            yazi.raycastTarget = false;
            UiSusu.Kenarla(yazi, 0.25f);
            duyuru._govde = govde;
            duyuru._yazi = yazi;
            duyuru._boy = boy;
            govde.gameObject.SetActive(false);
            return duyuru;
        }

        /// <summary>Kurdeleyi soldan geçirir, <paramref name="durma"/> saniye bekletir.</summary>
        /// <param name="ustten">Verilirse kurdele katmanın tepesinden bu kadar aşağıda durur; yoksa ortadadır.</param>
        public void Goster(string metin, float durma = 0.8f, float? ustten = null)
        {
            _yer = -(ustten ?? 0f);
            _govde.anchorMin = _govde.anchorMax = new Vector2(0.5f, ustten.HasValue ? 1f : 0.56f);
            _yazi.text = metin;
            _durma = durma;
            _gecen = 0f;
            _govde.gameObject.SetActive(true);
            Uygula();
        }

        public void Gizle()
        {
            _gecen = -1f;
            _govde.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_gecen < 0f)
            {
                return;
            }

            _gecen += Mathf.Min(UiZaman.Delta, 0.05f);
            Uygula();
        }

        private void Uygula()
        {
            float x = 0f, olcek = 1f;
            float t = _gecen;
            const float Uzak = 1250f;
            if (t < Giris)
            {
                float o = (t / Giris) - 1f;
                const float C = 1.3f;
                x = -Uzak * (1f - (1f + ((C + 1f) * o * o * o) + (C * o * o)));
            }
            else if (t < Giris + _durma)
            {
                float d = t - Giris;
                olcek = 1f + (0.05f * Mathf.Exp(-d * 5f) * Mathf.Sin(d * 18f));
                x = d * 18f;
            }
            else if (t < Giris + _durma + Cikis)
            {
                float o = (t - Giris - _durma) / Cikis;
                x = (_durma * 18f) + (Uzak * o * o);
            }
            else
            {
                Gizle();
                return;
            }

            _govde.anchoredPosition = new Vector2(x, _yer);
            _govde.localScale = new Vector3(_boy * olcek, _boy * olcek, 1f);
        }
    }
}
