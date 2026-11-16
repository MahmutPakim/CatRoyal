using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.Yapilandirma;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Fırlat-birleştir mini oyununun sahnesi (GDD 10.8). Fizik buradadır (2B fizik motoru); kurallar çekirdektedir
    /// (<see cref="FirlatBirlestirOyunu"/>). Sahne nesneleri düşürür, temasları ve kaybetme bölgesini çekirdeğe
    /// bildirir, çekirdeğin kararlarını (birleşme, ortaya çıkma, otomatik atış, bitiş) gösterir.
    ///
    /// Masa birimi dünya birimidir: masanın sol alt köşesi (0, 0). Geçici olan: gösterge IMGUI ile çizilir, nesneler
    /// renkli dairelerdir.
    /// </summary>
    public sealed class FirlatBirlestirSahnesi : MonoBehaviour
    {
        private const float UstSerit = 96f;

        /// <summary>Temas eden komşuları ararken yarıçapa eklenen pay.</summary>
        private const float DegmePayi = 0.04f;

        private static readonly Color[] SeviyeRenkleri =
        {
            new Color(0.95f, 0.45f, 0.45f), new Color(0.98f, 0.70f, 0.35f), new Color(0.97f, 0.88f, 0.40f),
            new Color(0.55f, 0.85f, 0.45f), new Color(0.40f, 0.80f, 0.85f), new Color(0.45f, 0.60f, 0.95f),
            new Color(0.70f, 0.50f, 0.92f), new Color(0.93f, 0.52f, 0.80f),
        };

        private static readonly Color GizliRenk = new Color(0.42f, 0.44f, 0.50f);

        private readonly Dictionary<int, MasaNesnesiGorunumu> _gorunumler = new Dictionary<int, MasaNesnesiGorunumu>();
        private readonly Collider2D[] _yakinlar = new Collider2D[32];

        private FirlatBirlestirOyunu _oyun;
        private FirlatBirlestirVerisi _veri;
        private Action<MiniOyunDurumu> _kapandi;
        private Camera _kamera;
        private float _oncekiBoyut;
        private Vector3 _oncekiKonum;
        private Transform _onizleme;
        private SpriteRenderer _onizlemeGovde;
        private TextMesh _onizlemeYazi;
        private Transform _ipucu;
        private bool _basildi;
        private GUIStyle _baslik;
        private GUIStyle _metin;

        /// <summary>Mini oyunu açar. Oyun bitince ya da oyuncu çıkınca <paramref name="kapandi"/> son durumla çağrılır.</summary>
        public static FirlatBirlestirSahnesi Ac(FirlatBirlestirVerisi veri, ParametreTablosu p, ulong tohum, Action<MiniOyunDurumu> kapandi)
        {
            var sahne = new GameObject("Fırlat-birleştir").AddComponent<FirlatBirlestirSahnesi>();
            sahne._veri = veri;
            sahne._oyun = new FirlatBirlestirOyunu(veri, p, tohum);
            sahne._kapandi = kapandi;
            sahne.Kur();
            return sahne;
        }

        private static float Olcek => Mathf.Max(1f, Mathf.Min(Screen.width / 420f, Screen.height / 720f));

        private float Genislik => (float)_veri.MasaGenisligi;
        private float Yukseklik => (float)_veri.MasaYuksekligi;

        // ------------------------------------------------------------------ Kurulum

        private void Kur()
        {
            _kamera = Camera.main;
            if (_kamera == null)
            {
                _kamera = new GameObject("Kamera").AddComponent<Camera>();
                _kamera.tag = "MainCamera";
                _kamera.orthographic = true;
            }

            _oncekiBoyut = _kamera.orthographicSize;
            _oncekiKonum = _kamera.transform.position;

            // Zemin ve iki duvar; üst açık kalır.
            const float kalinlik = 1f;
            Duvar(new Vector2(Genislik / 2f, -kalinlik / 2f), new Vector2(Genislik + (2f * kalinlik), kalinlik));
            Duvar(new Vector2(-kalinlik / 2f, Yukseklik), new Vector2(kalinlik, Yukseklik * 2f));
            Duvar(new Vector2(Genislik + (kalinlik / 2f), Yukseklik), new Vector2(kalinlik, Yukseklik * 2f));

            Sekil("Masa", SekilUretici.Kare, new Vector2(Genislik / 2f, Yukseklik / 2f), new Vector2(Genislik + 0.3f, Yukseklik + 0.3f), new Color(0.15f, 0.17f, 0.23f), -2);
            Sekil("Kaybetme çizgisi", SekilUretici.Kare, new Vector2(Genislik / 2f, (float)_veri.KaybetmeCizgisi), new Vector2(Genislik, 0.06f), new Color(0.95f, 0.30f, 0.30f, 0.8f), -1);

            foreach (var nesne in _oyun.Nesneler.OrderBy(n => n.Kimlik))
            {
                Olustur(nesne, new Vector2((float)nesne.X, (float)(nesne.Y ?? 0)), Vector2.zero);
            }

            var onizleme = NesneGovdesi("Sıradaki", out _onizlemeGovde, out _onizlemeYazi);
            _onizleme = onizleme.transform;
            _ipucu = Sekil("İpucu", SekilUretici.Halka, Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0.9f), 3).transform;
            _ipucu.gameObject.SetActive(false);
        }

        private void Duvar(Vector2 merkez, Vector2 boyut)
        {
            var duvar = new GameObject("Duvar");
            duvar.transform.SetParent(transform, false);
            duvar.transform.position = merkez;
            duvar.AddComponent<BoxCollider2D>().size = boyut;
        }

        private SpriteRenderer Sekil(string ad, Sprite sprite, Vector2 merkez, Vector2 boyut, Color renk, int sira)
        {
            var cizici = new GameObject(ad).AddComponent<SpriteRenderer>();
            cizici.transform.SetParent(transform, false);
            cizici.transform.position = merkez;
            cizici.transform.localScale = new Vector3(boyut.x, boyut.y, 1f);
            cizici.sprite = sprite;
            cizici.color = renk;
            cizici.sortingOrder = sira;
            return cizici;
        }

        /// <summary>Daire ve üstündeki seviye yazısı; ölçek ve renk sonradan verilir.</summary>
        private GameObject NesneGovdesi(string ad, out SpriteRenderer govde, out TextMesh yazi)
        {
            var kok = new GameObject(ad);
            kok.transform.SetParent(transform, false);
            govde = kok.AddComponent<SpriteRenderer>();
            govde.sprite = SekilUretici.Daire;
            govde.sortingOrder = 1;

            yazi = new GameObject("Seviye").AddComponent<TextMesh>();
            yazi.transform.SetParent(kok.transform, false);
            yazi.transform.localPosition = new Vector3(0f, 0f, -0.1f);
            yazi.anchor = TextAnchor.MiddleCenter;
            yazi.alignment = TextAlignment.Center;
            yazi.fontSize = 48;
            yazi.characterSize = 0.08f;
            yazi.color = new Color(0.10f, 0.10f, 0.14f);
            yazi.GetComponent<MeshRenderer>().sortingOrder = 2;
            return kok;
        }

        /// <summary>Daire dokusunun yarıçapı 0,46 birimdir; nesne <paramref name="yaricap"/> kadar görünecek biçimde ölçeklenir.</summary>
        private static void Boya(Transform kok, SpriteRenderer govde, TextMesh yazi, int seviye, bool gizli, float yaricap)
        {
            kok.localScale = Vector3.one * (yaricap / 0.46f);
            govde.color = gizli ? GizliRenk : SeviyeRenkleri[(seviye - 1) % SeviyeRenkleri.Length];
            yazi.text = gizli ? "?" : seviye.ToString();
        }

        private void Olustur(MasaNesnesi nesne, Vector2 konum, Vector2 hiz)
        {
            float yaricap = (float)_veri.Yaricap(nesne.Seviye);
            var kok = NesneGovdesi("Nesne " + nesne.Kimlik, out var govde, out var yazi);
            kok.transform.position = konum;

            // Çarpıştırıcı ölçekle birlikte büyür: yerel yarıçap dokunun yarıçapıdır.
            kok.AddComponent<CircleCollider2D>().radius = 0.46f;
            var cisim = kok.AddComponent<Rigidbody2D>();
            cisim.mass = yaricap * yaricap;
            cisim.linearVelocity = hiz;
            cisim.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var gorunum = kok.AddComponent<MasaNesnesiGorunumu>();
            gorunum.Kimlik = nesne.Kimlik;
            gorunum.Yaricap = yaricap;
            gorunum.Sahne = this;
            gorunum.Govde = govde;
            gorunum.Yazi = yazi;
            gorunum.Cisim = cisim;
            Boya(kok.transform, govde, yazi, nesne.Seviye, nesne.Gizli, yaricap);
            _gorunumler[nesne.Kimlik] = gorunum;
        }

        // ------------------------------------------------------------------ Oyun döngüsü

        private void Update()
        {
            if (_oyun == null)
            {
                return;
            }

            KamerayiAyarla();
            if (_oyun.Durum != MiniOyunDurumu.Oynaniyor)
            {
                _onizleme.gameObject.SetActive(false);
                _ipucu.gameObject.SetActive(false);
                return;
            }

            // GDD 10.8.2: kaybetme çizgisinin üstüne taşan nesne bölgededir; ne kadar kalırsa oyunun biteceğine çekirdek karar verir.
            foreach (var gorunum in _gorunumler.Values)
            {
                _oyun.KaybetmeBolgesi(gorunum.Kimlik, gorunum.transform.position.y + gorunum.Yaricap > _veri.KaybetmeCizgisi);
            }

            Girdi();

            // GDD 10.8.4: bekleme süresi dolunca çekirdek otomatik atış yapar.
            var otomatik = _oyun.Ilerle(Time.deltaTime);
            if (otomatik != null)
            {
                Birak(otomatik);
            }

            OnizlemeyiGuncelle();
        }

        private void Girdi()
        {
            var isaretci = Pointer.current;
            if (isaretci == null)
            {
                return;
            }

            Vector2 ekran = isaretci.position.ReadValue();
            bool gostergeUstunde = ekran.y > Screen.height - (UstSerit * Olcek);
            if (isaretci.press.wasPressedThisFrame)
            {
                _basildi = !gostergeUstunde;
            }

            if (!_basildi)
            {
                return;
            }

            // GDD 10.8.1: nişan yalnızca yatayda alınır; parmak kalkınca nesne atılır.
            var dunya = _kamera.ScreenToWorldPoint(new Vector3(ekran.x, ekran.y, -_kamera.transform.position.z));
            _oyun.NisanAl(dunya.x);
            if (isaretci.press.wasReleasedThisFrame)
            {
                _basildi = false;
                var atilan = _oyun.At();
                if (atilan != null)
                {
                    Birak(atilan);
                }
            }
        }

        /// <summary>Atılan nesne masanın üstünden, nişan alınan yerden bırakılır.</summary>
        private void Birak(MasaNesnesi nesne)
        {
            Olustur(nesne, new Vector2((float)nesne.X, Yukseklik - (float)_veri.Yaricap(nesne.Seviye)), Vector2.zero);
        }

        private void OnizlemeyiGuncelle()
        {
            float yaricap = (float)_veri.Yaricap(_oyun.SiradakiSeviye);
            _onizleme.gameObject.SetActive(_oyun.AtisHazir);
            _onizleme.position = new Vector3((float)_oyun.Nisan, Yukseklik - yaricap, 0f);
            Boya(_onizleme, _onizlemeGovde, _onizlemeYazi, _oyun.SiradakiSeviye, false, yaricap);
            _onizlemeGovde.color = new Color(_onizlemeGovde.color.r, _onizlemeGovde.color.g, _onizlemeGovde.color.b, 0.75f);

            // GDD 10.8.4: nişan ipucu, sıradaki nesneyle birleşebilecek nesneyi halkayla gösterir.
            var hedef = _oyun.IpucuGosterilir ? _oyun.IpucuNesnesi : null;
            bool goster = hedef != null && _gorunumler.ContainsKey(hedef.Kimlik);
            _ipucu.gameObject.SetActive(goster);
            if (goster)
            {
                var gorunum = _gorunumler[hedef.Kimlik];
                float nabiz = 1.15f + (0.1f * Mathf.Sin(Time.time * 6f));
                _ipucu.position = gorunum.transform.position;
                _ipucu.localScale = Vector3.one * (gorunum.Yaricap / 0.46f) * nabiz;
            }
        }

        /// <summary>
        /// İki nesne değdi. Birleşme olup olmadığına çekirdek karar verir (GDD 10.8.1); olduysa ikisi kaldırılır, yeni
        /// nesne ortalarında doğar ve değdikleri gizli nesneler ortaya çıkar (10.8.3).
        /// </summary>
        public void Degdi(MasaNesnesiGorunumu a, MasaNesnesiGorunumu b)
        {
            if (_oyun == null || !_gorunumler.ContainsKey(a.Kimlik) || !_gorunumler.ContainsKey(b.Kimlik))
            {
                return;
            }

            var degenler = Degenler(a).Concat(Degenler(b)).Distinct().ToList();
            var sonuc = _oyun.Birlestir(a.Kimlik, b.Kimlik, degenler);
            if (sonuc == null)
            {
                return;
            }

            Vector2 orta = (a.Cisim.position + b.Cisim.position) / 2f;
            Vector2 hiz = (a.Cisim.linearVelocity + b.Cisim.linearVelocity) / 2f;
            Kaldir(a);
            Kaldir(b);
            Olustur(sonuc.Yeni, orta, hiz);

            foreach (int kimlik in sonuc.OrtayaCikanlar)
            {
                if (_gorunumler.TryGetValue(kimlik, out var acilan) && _oyun.Nesne(kimlik) is { } nesne)
                {
                    Boya(acilan.transform, acilan.Govde, acilan.Yazi, nesne.Seviye, false, acilan.Yaricap);
                    acilan.Cisim.WakeUp();
                }
            }
        }

        private IEnumerable<int> Degenler(MasaNesnesiGorunumu gorunum)
        {
            int adet = Physics2D.OverlapCircle(gorunum.Cisim.position, gorunum.Yaricap + DegmePayi, ContactFilter2D.noFilter, _yakinlar);
            for (int i = 0; i < adet; i++)
            {
                var oteki = _yakinlar[i].GetComponent<MasaNesnesiGorunumu>();
                if (oteki != null && oteki != gorunum)
                {
                    yield return oteki.Kimlik;
                }
            }
        }

        private void Kaldir(MasaNesnesiGorunumu gorunum)
        {
            _gorunumler.Remove(gorunum.Kimlik);
            gorunum.Sahne = null;
            gorunum.gameObject.SetActive(false);
            Destroy(gorunum.gameObject);
        }

        private void KamerayiAyarla()
        {
            // Masa, üst gösterge şeridinin altına sığar.
            float seritPayi = Mathf.Clamp01((UstSerit * Olcek) / Screen.height);
            float dikey = ((Yukseklik * 0.5f) + 0.4f) / Mathf.Max(1f - seritPayi, 0.2f);
            float yatay = ((Genislik * 0.5f) + 0.4f) / Mathf.Max(_kamera.aspect, 0.01f);
            _kamera.orthographicSize = Mathf.Max(dikey, yatay);
            float kayma = _kamera.orthographicSize * seritPayi;
            _kamera.transform.position = new Vector3(Genislik / 2f, (Yukseklik / 2f) + kayma, _oncekiKonum.z);
        }

        private void Kapat()
        {
            var durum = _oyun.Durum;
            _kamera.orthographicSize = _oncekiBoyut;
            _kamera.transform.position = _oncekiKonum;
            _oyun = null;
            Destroy(gameObject);
            _kapandi?.Invoke(durum);
        }

        // ------------------------------------------------------------------ Gösterge (GDD 10.8.3–10.8.5)

        private void OnGUI()
        {
            if (_oyun == null)
            {
                return;
            }

            float olcek = Olcek;
            GUI.matrix = Matrix4x4.Scale(new Vector3(olcek, olcek, 1f));
            float genislik = Screen.width / olcek;
            float yukseklik = Screen.height / olcek;
            _baslik = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            _metin = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };

            string siparisler = string.Join("    ", _oyun.Siparisler.Select(s => $"S{s.Seviye}: {s.Uretilen}/{s.Istenen}{(s.Tamam ? " ✓" : string.Empty)}"));
            if (_oyun.KalanGizli > 0)
            {
                siparisler += $"    Gizli: {_oyun.KalanGizli}";
            }

            GUI.Label(new Rect(12, 8, genislik - 100, 28), "Sipariş  " + siparisler, _baslik);
            GUI.Label(
                new Rect(12, 38, genislik - 24, 24),
                $"Atış: {_oyun.AtisSayisi}    Sıradaki: S{_oyun.SiradakiSeviye}    Sonraki: S{_oyun.SonrakiSeviye}",
                _metin);
            if (_oyun.Durum == MiniOyunDurumu.Oynaniyor)
            {
                GUI.Label(new Rect(12, 62, genislik - 24, 24), $"Otomatik atış: {Mathf.CeilToInt((float)_oyun.OtomatikAtisaKalan)} sn", _metin);
                if (GUI.Button(new Rect(genislik - 84, 8, 72, 30), "Çık"))
                {
                    // Süren oyundan çıkmak kayıp sayılır (GDD 9.1.3).
                    Kapat();
                }

                return;
            }

            // GDD 10.8.5: mini oyunun kendi kazanma/kaybetme penceresi.
            var pencere = new Rect((genislik - 280f) / 2f, (yukseklik - 150f) / 2f, 280f, 150f);
            GUI.Box(pencere, string.Empty);
            GUI.Label(
                new Rect(pencere.x + 16, pencere.y + 14, pencere.width - 32, 30),
                _oyun.Durum == MiniOyunDurumu.Kazanildi ? "Siparişler tamamlandı!" : "Masa taştı",
                _baslik);
            GUI.Label(new Rect(pencere.x + 16, pencere.y + 50, pencere.width - 32, 30), $"Atış sayısı: {_oyun.AtisSayisi}", _metin);
            if (GUI.Button(new Rect(pencere.x + 16, pencere.y + 100, pencere.width - 32, 34), "Devam"))
            {
                Kapat();
            }
        }
    }
}
