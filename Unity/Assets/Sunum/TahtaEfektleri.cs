using System.Collections.Generic;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Tahtanın süs efektleri: patlama parçacıkları ve yıldızcıklar, parlama, halka dalgası, kombo yazısı ve ekran
    /// sarsıntısı. Tahta görünümünün taş nesnelerinden ve animasyon çizelgesinden bağımsızdır: oynatma bitse de
    /// efektler kendi süreleriyle söner, taş sayısını ve eşitlemeyi etkilemez. Kural içermez.
    /// </summary>
    public sealed class TahtaEfektleri : MonoBehaviour
    {
        private const int AzamiParcacik = 300;
        private const int ParcacikSirasi = 40;
        private const int YaziSirasi = 60;

        private sealed class Parcacik
        {
            public Transform Govde;
            public SpriteRenderer Cizici;
            public Vector3 Hiz;
            public float Yercekimi;
            public float Surtunme;
            public float Omur;
            public float Yas;
            public float IlkOlcek;
            public float SonOlcek;
            public float DonmeHizi;
            public float IlkSaydamlik;
            public Color Renk;

            /// <summary>Ölçek önce hızla büyür (parlama, halka); yoksa baştan küçülür (parça).</summary>
            public bool Buyuyen;
        }

        private static Sprite _nokta;
        private static Sprite _yildiz;
        private static Sprite _halka;
        private static Sprite _isik;

        private readonly List<Parcacik> _canli = new List<Parcacik>();
        private readonly Stack<Parcacik> _havuz = new Stack<Parcacik>();
        private Transform _kok;
        private Material _malzeme;

        private TextMeshPro _kombo;
        private float _komboYas = -1f;
        private Vector3 _komboKonumu;

        private Camera _kamera;
        private Vector3 _sarsintiOfseti;
        private float _sarsintiGucu;
        private float _sarsintiSuresi;
        private float _sarsintiYas;

        /// <summary>Taş rengine göre parçacık rengi (taş görsellerinin baskın tonu).</summary>
        public static Color TasRengi(int renk)
        {
            switch (((renk % 6) + 6) % 6)
            {
                case 0: return new Color(0.95f, 0.3f, 0.32f);
                case 1: return new Color(0.35f, 0.7f, 1f);
                case 2: return new Color(0.5f, 0.85f, 0.3f);
                case 3: return new Color(1f, 0.8f, 0.25f);
                case 4: return new Color(0.78f, 0.45f, 0.85f);
                default: return new Color(1f, 0.62f, 0.25f);
            }
        }

        public void Kur(Material malzeme)
        {
            _malzeme = malzeme;
            if (_kok == null)
            {
                _kok = new GameObject("Parcaciklar").transform;
                _kok.SetParent(transform, false);
            }

            SpritelariHazirla();

            // Havuz kurulumda dolar: hamleler sırasında nesne oluşturulmaz (S1-29), sınırda en eski parçacık döner.
            while (_havuz.Count + _canli.Count < AzamiParcacik)
            {
                var p = YeniParcacik();
                p.Govde.gameObject.SetActive(false);
                _havuz.Push(p);
            }

            KomboYazisiniKur();
        }

        private Parcacik YeniParcacik()
        {
            var nesne = new GameObject("Parcacik");
            nesne.transform.SetParent(_kok, false);
            var p = new Parcacik { Govde = nesne.transform, Cizici = nesne.AddComponent<SpriteRenderer>() };
            if (_malzeme != null)
            {
                p.Cizici.sharedMaterial = _malzeme;
            }

            return p;
        }

        // ------------------------------------------------------------------ Efektler

        /// <summary>Taş patlaması: beyaz parlama, taş renginde saçılan parçalar, yıldızcıklar ve halka.</summary>
        public void Patlat(Vector3 konum, Color renk, float guc = 1f)
        {
            Ekle(_isik, konum, Color.Lerp(renk, Color.white, 0.6f), 0.7f, 0.22f, 0.6f, 1.9f * guc, Vector3.zero, 0f, buyuyen: true);
            Ekle(_halka, konum, Color.Lerp(renk, Color.white, 0.35f), 1f, 0.34f, 0.4f, 1.6f * guc, Vector3.zero, 0f, buyuyen: true);

            int parca = Mathf.RoundToInt(10 * guc);
            for (int i = 0; i < parca; i++)
            {
                float aci = Random.Range(0f, Mathf.PI * 2f);
                float hiz = Random.Range(3.2f, 6.5f) * Mathf.Sqrt(guc);
                var yon = new Vector3(Mathf.Cos(aci), Mathf.Sin(aci) + 0.35f, 0f) * hiz;
                var ton = Color.Lerp(renk, Color.white, Random.Range(0f, 0.35f));
                var p = Ekle(_nokta, konum, ton, 1f, Random.Range(0.45f, 0.7f), Random.Range(0.2f, 0.34f), 0.04f, yon,
                    Random.Range(-200f, 200f));
                p.Yercekimi = 14f;
                p.Surtunme = 1.5f;
            }

            for (int i = 0; i < 4; i++)
            {
                float aci = Random.Range(0f, Mathf.PI * 2f);
                var yon = new Vector3(Mathf.Cos(aci), Mathf.Sin(aci), 0f) * Random.Range(1.6f, 3.2f);
                var p = Ekle(_yildiz, konum, new Color(1f, 0.97f, 0.75f), 1f, Random.Range(0.5f, 0.7f), 0.7f, 0.1f, yon,
                    Random.Range(-260f, 260f));
                p.Surtunme = 3f;
            }
        }

        /// <summary>Özel taş doğdu: altın halka ve etrafa dağılan yıldızcıklar.</summary>
        public void Pirilti(Vector3 konum, Color renk)
        {
            Ekle(_isik, konum, Color.Lerp(renk, Color.white, 0.5f), 0.9f, 0.35f, 0.5f, 2.2f, Vector3.zero, 0f, buyuyen: true);
            Ekle(_halka, konum, new Color(1f, 0.9f, 0.45f), 0.9f, 0.45f, 0.3f, 1.9f, Vector3.zero, 0f, buyuyen: true);
            for (int i = 0; i < 8; i++)
            {
                float aci = (i / 8f) * Mathf.PI * 2f;
                var yon = new Vector3(Mathf.Cos(aci), Mathf.Sin(aci), 0f) * 3.2f;
                var p = Ekle(_yildiz, konum, new Color(1f, 0.95f, 0.6f), 1f, 0.6f, 0.6f, 0.08f, yon, 220f);
                p.Surtunme = 4f;
            }
        }

        /// <summary>Özel taşın üstünde yanıp sönen tek yıldız.</summary>
        public void Isilti(Vector3 konum)
        {
            var yer = konum + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.25f, 0.32f), 0f);
            var p = Ekle(_yildiz, yer, new Color(1f, 0.98f, 0.8f), 1f, 0.55f, 0.15f, 0.62f, Vector3.up * 0.25f, 120f, buyuyen: true);
            p.Surtunme = 1f;
        }

        /// <summary>Güdümlünün arkasında bıraktığı yıldız kuyruğu (uçuş boyunca her karede bir parça).</summary>
        public void UcusIzi(Vector3 konum)
        {
            var yer = konum + new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(-0.14f, 0.14f), 0f);
            bool yildiz = Random.value < 0.4f;
            Ekle(yildiz ? _yildiz : _nokta, yer, yildiz ? new Color(1f, 0.85f, 0.3f) : new Color(0.75f, 0.45f, 1f), 1f,
                Random.Range(0.3f, 0.55f), yildiz ? 0.5f : 0.24f, 0.04f, Vector3.down * 0.4f, Random.Range(-200f, 200f));
        }

        /// <summary>Çizgi taşı: iki uca fırlayan parlak başlık ve arkasında kıvılcım kuyruğu.</summary>
        public void Roket(Vector3 konum, bool yatay)
        {
            var eksen = yatay ? Vector3.right : Vector3.up;
            var dik = yatay ? Vector3.up : Vector3.right;
            for (int yon = -1; yon <= 1; yon += 2)
            {
                var hiz = eksen * (yon * 17f);
                Ekle(_isik, konum, new Color(1f, 0.97f, 0.7f), 1f, 0.5f, 1.15f, 0.7f, hiz, 0f);
                Ekle(_nokta, konum, Color.white, 1f, 0.5f, 0.42f, 0.3f, hiz, 0f);
                for (int i = 0; i < 12; i++)
                {
                    // Kuyruk: baştan yavaş giden, yana saçılan kıvılcımlar.
                    float oran = (i + 1) / 13f;
                    var yana = dik * Random.Range(-1.1f, 1.1f);
                    var p = Ekle(i % 3 == 0 ? _yildiz : _nokta, konum, Color.Lerp(new Color(1f, 0.62f, 0.2f), new Color(1f, 0.95f, 0.6f), oran),
                        1f, Random.Range(0.35f, 0.6f), i % 3 == 0 ? 0.55f : 0.26f, 0.04f, (hiz * oran) + yana, Random.Range(-300f, 300f));
                    p.Surtunme = 1.2f;
                }
            }
        }

        /// <summary>Bomba: kor parçalar ve yükselen duman.</summary>
        public void Duman(Vector3 konum)
        {
            for (int i = 0; i < 10; i++)
            {
                float aci = Random.Range(0f, Mathf.PI * 2f);
                var yon = new Vector3(Mathf.Cos(aci), Mathf.Sin(aci), 0f);
                var duman = Ekle(_isik, konum + (yon * 0.3f), new Color(0.36f, 0.26f, 0.34f), 0.5f, Random.Range(0.6f, 0.95f), 0.7f, 2.1f,
                    (yon * Random.Range(1.5f, 3.2f)) + (Vector3.up * 0.8f), 40f, buyuyen: true);
                duman.Surtunme = 2.6f;
                var kor = Ekle(_nokta, konum, new Color(1f, Random.Range(0.45f, 0.85f), 0.15f), 1f, Random.Range(0.5f, 0.85f), 0.3f, 0.03f,
                    yon * Random.Range(6f, 10f), 0f);
                kor.Yercekimi = 9f;
                kor.Surtunme = 2.2f;
            }
        }

        /// <summary>Büyük vuruş (bomba, kombinasyon): geniş halka ve parlama.</summary>
        public void Dalga(Vector3 konum, Color renk, float boyut)
        {
            Ekle(_isik, konum, renk, 0.8f, 0.4f, 0.6f, boyut * 1.1f, Vector3.zero, 0f, buyuyen: true);
            Ekle(_halka, konum, Color.Lerp(renk, Color.white, 0.3f), 0.9f, 0.5f, 0.5f, boyut, Vector3.zero, 0f, buyuyen: true);
        }

        /// <summary>Ekranı kısa süre sarsar; güçlü olan sürer.</summary>
        public void Sars(float guc, float sure)
        {
            float kalan = _sarsintiGucu * (1f - Mathf.Clamp01(_sarsintiYas / Mathf.Max(_sarsintiSuresi, 1e-3f)));
            if (guc < kalan)
            {
                return;
            }

            _sarsintiGucu = guc;
            _sarsintiSuresi = sure;
            _sarsintiYas = 0f;
        }

        /// <summary>Kombo yazısı (Harika!, Süper! ...): tahtanın ortasında zıplayarak belirir, yükselip söner.</summary>
        public void KomboGoster(string metin, int seviye, Vector3 konum, float azamiGenislik)
        {
            KomboYazisiniKur();
            _kombo.text = metin;

            // Seri büyüdükçe yazı büyür ama tahtanın genişliğini aşmaz.
            _kombo.rectTransform.sizeDelta = new Vector2(Mathf.Max(2f, azamiGenislik), 3f);
            _kombo.fontSizeMax = 9f + (Mathf.Min(seviye, 6) * 0.6f);
            _kombo.fontSize = _kombo.fontSizeMax;
            _kombo.gameObject.SetActive(true);
            _komboKonumu = konum;
            _komboYas = 0f;
            KomboAdimi();
        }

        private void KomboYazisiniKur()
        {
            if (_kombo == null)
            {
                var nesne = new GameObject("KomboYazisi");
                nesne.transform.SetParent(transform, false);
                _kombo = nesne.AddComponent<TextMeshPro>();
                _kombo.alignment = TextAlignmentOptions.Center;
                _kombo.textWrappingMode = TextWrappingModes.NoWrap;
                _kombo.fontStyle = FontStyles.Bold;
                if (UiTema.Varsayilan.YaziTipi != null)
                {
                    _kombo.font = UiTema.Varsayilan.YaziTipi;
                }

                _kombo.rectTransform.sizeDelta = new Vector2(7f, 3f);
                _kombo.enableAutoSizing = true;
                _kombo.fontSizeMin = 4f;
                _kombo.enableVertexGradient = true;
                _kombo.colorGradient = new VertexGradient(
                    new Color(1f, 0.98f, 0.7f), new Color(1f, 0.98f, 0.7f), new Color(1f, 0.62f, 0.12f), new Color(1f, 0.62f, 0.12f));
                UiSusu.Kenarla(_kombo, 0.22f);
                _kombo.sortingOrder = YaziSirasi;
                nesne.SetActive(false);
            }
        }

        /// <summary>Süren bütün efektleri hemen kaldırır (yeni bölüm).</summary>
        public void Temizle()
        {
            for (int i = _canli.Count - 1; i >= 0; i--)
            {
                Birak(_canli[i]);
            }

            _canli.Clear();
            if (_kombo != null)
            {
                _kombo.gameObject.SetActive(false);
            }

            _komboYas = -1f;
            _sarsintiGucu = 0f;
        }

        // ------------------------------------------------------------------ Döngü

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = _canli.Count - 1; i >= 0; i--)
            {
                var p = _canli[i];
                p.Yas += dt;
                float oran = p.Yas / p.Omur;
                if (oran >= 1f || p.Govde == null)
                {
                    Birak(p);
                    _canli.RemoveAt(i);
                    continue;
                }

                p.Hiz += Vector3.down * (p.Yercekimi * dt);
                p.Hiz *= Mathf.Max(0f, 1f - (p.Surtunme * dt));
                p.Govde.localPosition += p.Hiz * dt;
                p.Govde.localRotation *= Quaternion.Euler(0f, 0f, p.DonmeHizi * dt);

                float olcek;
                float saydam;
                if (p.Buyuyen)
                {
                    float e = 1f - Mathf.Pow(1f - oran, 3f);
                    olcek = Mathf.Lerp(p.IlkOlcek, p.SonOlcek, e);
                    saydam = p.IlkSaydamlik * (1f - oran);
                }
                else
                {
                    olcek = Mathf.Lerp(p.IlkOlcek, p.SonOlcek, oran * oran);
                    saydam = p.IlkSaydamlik * (oran < 0.6f ? 1f : 1f - ((oran - 0.6f) / 0.4f));
                }

                p.Govde.localScale = Vector3.one * olcek;
                p.Cizici.color = new Color(p.Renk.r, p.Renk.g, p.Renk.b, saydam);
            }

            if (_komboYas >= 0f)
            {
                _komboYas += Time.deltaTime;
                KomboAdimi();
            }
        }

        private void LateUpdate()
        {
            if (_kamera == null)
            {
                _kamera = Camera.main;
            }

            if (_kamera == null)
            {
                return;
            }

            var kamera = _kamera.transform;
            kamera.position -= _sarsintiOfseti;
            _sarsintiOfseti = Vector3.zero;
            if (_sarsintiGucu <= 0f)
            {
                return;
            }

            _sarsintiYas += Time.deltaTime;
            float oran = _sarsintiYas / Mathf.Max(_sarsintiSuresi, 1e-3f);
            if (oran >= 1f)
            {
                _sarsintiGucu = 0f;
                return;
            }

            float guc = _sarsintiGucu * (1f - oran) * (1f - oran);
            float t = _sarsintiYas * 38f;
            _sarsintiOfseti = new Vector3((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f, 0f) * guc;
            kamera.position += _sarsintiOfseti;
        }

        private void OnDisable()
        {
            if (_kamera != null)
            {
                _kamera.transform.position -= _sarsintiOfseti;
            }

            _sarsintiOfseti = Vector3.zero;
            _sarsintiGucu = 0f;
            Temizle();
        }

        private void KomboAdimi()
        {
            // Zincirleme patlamalar yarım saniyede bir yeni yazı getirebilir: yazı kısa kalır, tahtayı uzun örtmez.
            const float Giris = 0.22f;
            const float Bekleme = 0.3f;
            const float Cikis = 0.28f;
            float y = _komboYas;
            float olcek;
            float saydam = 1f;
            float yukselme = 0f;
            if (y < Giris)
            {
                // Arkadan taşan zıplama (ease-out-back).
                float o = y / Giris;
                const float c = 2.4f;
                olcek = 1f + ((c + 1f) * Mathf.Pow(o - 1f, 3f)) + (c * Mathf.Pow(o - 1f, 2f));
            }
            else if (y < Giris + Bekleme)
            {
                olcek = 1f + (Mathf.Sin((y - Giris) * 9f) * 0.025f);
                yukselme = (y - Giris) / Bekleme * 0.25f;
            }
            else if (y < Giris + Bekleme + Cikis)
            {
                // Yukarı süzülürken hızlanır ve saydamlaşır.
                float o = (y - Giris - Bekleme) / Cikis;
                olcek = 1f + (o * 0.1f);
                saydam = 1f - (o * o);
                yukselme = 0.25f + (o * o * 1.1f);
            }
            else
            {
                _kombo.gameObject.SetActive(false);
                _komboYas = -1f;
                return;
            }

            _kombo.transform.position = _komboKonumu + (Vector3.up * yukselme);
            _kombo.transform.localScale = Vector3.one * Mathf.Max(0f, olcek);
            _kombo.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(y * 6f) * 3f * (1f - Mathf.Clamp01(y)));
            _kombo.alpha = saydam;
        }

        // ------------------------------------------------------------------ Havuz

        private Parcacik Ekle(Sprite sprite, Vector3 konum, Color renk, float saydamlik, float omur, float ilkOlcek, float sonOlcek,
            Vector3 hiz, float donme, bool buyuyen = false)
        {
            if (_kok == null)
            {
                Kur(_malzeme);
            }

            Parcacik p;
            if (_canli.Count >= AzamiParcacik)
            {
                // Sınıra gelince en eski parçacık yeniden kullanılır.
                p = _canli[0];
                _canli.RemoveAt(0);
            }
            else if (_havuz.Count > 0)
            {
                p = _havuz.Pop();
                p.Govde.gameObject.SetActive(true);
            }
            else
            {
                p = YeniParcacik();
            }

            p.Cizici.sprite = sprite;
            p.Cizici.sortingOrder = ParcacikSirasi + (buyuyen ? 0 : 2);
            p.Govde.position = new Vector3(konum.x, konum.y, transform.position.z);
            p.Govde.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            p.Hiz = hiz;
            p.Yercekimi = 0f;
            p.Surtunme = 0f;
            p.Omur = omur;
            p.Yas = 0f;
            p.IlkOlcek = ilkOlcek;
            p.SonOlcek = sonOlcek;
            p.DonmeHizi = donme;
            p.Renk = renk;
            p.IlkSaydamlik = saydamlik;
            p.Buyuyen = buyuyen;
            p.Govde.localScale = Vector3.one * ilkOlcek;
            p.Cizici.color = new Color(renk.r, renk.g, renk.b, saydamlik);
            _canli.Add(p);
            return p;
        }

        private void Birak(Parcacik p)
        {
            if (p.Govde == null)
            {
                return;
            }

            p.Govde.gameObject.SetActive(false);
            _havuz.Push(p);
        }

        // ------------------------------------------------------------------ Sprite'lar (koddan çizilir)

        private static void SpritelariHazirla()
        {
            if (_nokta != null)
            {
                return;
            }

            _nokta = Ciz("nokta", 64, (x, y) =>
            {
                float r = Mathf.Sqrt((x * x) + (y * y));
                float govde = 1f - Gecis(0.72f, 1f, r);
                return govde;
            }, (x, y) =>
            {
                // Sol üstte parlak benek: şekerli parça görünümü.
                float d = Mathf.Sqrt(((x + 0.3f) * (x + 0.3f)) + ((y - 0.3f) * (y - 0.3f)));
                float r = Mathf.Sqrt((x * x) + (y * y));
                float kenar = Mathf.Lerp(1f, 0.55f, Gecis(0.55f, 0.85f, r));
                return Mathf.Clamp01(kenar * Mathf.Lerp(0.9f, 1.25f, 1f - Gecis(0f, 0.4f, d)));
            });
            _yildiz = Ciz("yildiz", 64, (x, y) =>
            {
                float ax = Mathf.Abs(x);
                float ay = Mathf.Abs(y);
                float kol = Mathf.Max(Mathf.Exp(-ax * 9f) * Mathf.Exp(-ay * 1.6f), Mathf.Exp(-ay * 9f) * Mathf.Exp(-ax * 1.6f));
                float merkez = Mathf.Exp(-((x * x) + (y * y)) * 12f);
                return Mathf.Clamp01((kol * 1.1f) + merkez) * (1f - Gecis(0.9f, 1f, Mathf.Max(ax, ay)));
            }, null);
            _halka = Ciz("halka", 128, (x, y) =>
            {
                float r = Mathf.Sqrt((x * x) + (y * y));
                float d = Mathf.Abs(r - 0.86f);
                return Mathf.Exp(-(d * d) / 0.004f);
            }, null);
            _isik = Ciz("isik", 64, (x, y) =>
            {
                float r = Mathf.Sqrt((x * x) + (y * y));
                return Mathf.Clamp01(Mathf.Exp(-r * r * 4.5f) - 0.012f) * (1f - Gecis(0.85f, 1f, r));
            }, null);
        }

        /// <summary>GLSL smoothstep: <paramref name="x"/> a'da 0, b'de 1, arası yumuşak.</summary>
        private static float Gecis(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - (2f * t));
        }

        /// <param name="alfa">(-1..1, -1..1) noktasında saydamlık.</param>
        /// <param name="parlaklik">İsteğe bağlı; renk çarpanı (1 = beyaz).</param>
        private static Sprite Ciz(string ad, int boyut, System.Func<float, float, float> alfa, System.Func<float, float, float> parlaklik)
        {
            var doku = new Texture2D(boyut, boyut, TextureFormat.RGBA32, false) { name = "efekt_" + ad, wrapMode = TextureWrapMode.Clamp };
            var renkler = new Color32[boyut * boyut];
            for (int j = 0; j < boyut; j++)
            {
                for (int i = 0; i < boyut; i++)
                {
                    float x = (((i + 0.5f) / boyut) * 2f) - 1f;
                    float y = (((j + 0.5f) / boyut) * 2f) - 1f;
                    float a = Mathf.Clamp01(alfa(x, y));
                    float p = parlaklik != null ? Mathf.Clamp01(parlaklik(x, y)) : 1f;
                    byte c = (byte)(p * 255f);
                    renkler[(j * boyut) + i] = new Color32(c, c, c, (byte)(a * 255f));
                }
            }

            doku.SetPixels32(renkler);
            doku.Apply(false, true);
            var sprite = Sprite.Create(doku, new Rect(0, 0, boyut, boyut), new Vector2(0.5f, 0.5f), boyut);
            sprite.name = "efekt_" + ad;
            return sprite;
        }
    }
}
