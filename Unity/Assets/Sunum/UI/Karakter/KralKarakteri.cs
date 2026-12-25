using CatRoyal.Sunum.Cati;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Karakter
{
    /// <summary>Kral kedinin ruh hâli; her biri bir duruş görseli ve hareket biçimidir.</summary>
    public enum KralHali
    {
        Bekliyor,
        Selam,
        Sevinc,
        Korku,
        Uzgun,

        /// <summary>Tedirgin: patilerini ovuşturur, bir oyuncuya bir tehlikeye bakar.</summary>
        Endise,

        /// <summary>İki koluyla oyuncudan yardım ister.</summary>
        Imdat,

        /// <summary>Patileri yanaklarında, yerinde koşturur.</summary>
        Panik,

        /// <summary>Kendine sarılıp titrer.</summary>
        Usume,

        /// <summary>Avuçlarıyla yukarıdaki bir şeyi iter.</summary>
        Itme,

        /// <summary>Sıkıştığı yerden iki yana asılarak kurtulmaya çalışır.</summary>
        Cirpinma,

        /// <summary>Başı döner.</summary>
        Sersem,

        /// <summary>Alnını siler, derin bir soluk verir.</summary>
        Rahat,

        /// <summary>Patisi kalbinde eğilir, el sallar.</summary>
        Tesekkur,
    }

    /// <summary>
    /// Canlı kral kedi. Parçalı, eklemli beden <see cref="KralIskeleti"/>'ndedir; bu sınıf hangi hâlin ne zaman
    /// oynayacağına karar verir. <see cref="TemelHal"/> sürekli duruştur; <see cref="Tepki"/> kısa süreli bir duruş
    /// oynatıp ona döner. Gölge ile ter ve gözyaşı damlaları da buradadır.
    /// Yalnız sunumdur, kural içermez.
    /// </summary>
    public sealed class KralKarakteri : MonoBehaviour, IPointerClickHandler
    {
        private const int DamlaSayisi = 3;
        private const float KirpmaSuresi = 0.17f;
        private const string ParcaKaydi = "Gorseller/ui/kral_parcalar";

        private KralIskeleti _ag;
        private Image _golge;
        private readonly Image[] _damlalar = new Image[DamlaSayisi];

        private KralHali _temel = KralHali.Bekliyor;
        private KralHali _hal = KralHali.Bekliyor;
        private KralHali? _siradaki;
        private float _tepkiKalan;
        private float _siradakiSure;
        private float _zaman;
        private float _halZamani;
        private float _kirpmaya = 1.5f;
        private float _kirpma;
        private float _kulaga = 3f;
        private int _dokunma;

        /// <summary>Arada bir kendiliğinden el sallasın mı (ana ekran)?</summary>
        public bool KendiligindenSelam { get; set; }

        private float _selama = 7f;

        /// <summary>Şu an oynanan duruş.</summary>
        public KralHali Hal => _hal;

        /// <summary>Tepki bitince dönülen duruş.</summary>
        public KralHali TemelHal
        {
            get => _temel;
            set
            {
                if (_temel == value)
                {
                    return;
                }

                _temel = value;
                if (_tepkiKalan <= 0f)
                {
                    HaleGec(value);
                }
            }
        }

        /// <summary>
        /// Karakteri alanın içine kurar; kare kalır, alanın altına basar. <paramref name="bust"/>: madalyon gibi dar
        /// çerçevede yalnız başı ve göğsü görünür. Görsel yoksa null döner.
        /// </summary>
        public static KralKarakteri Kur(RectTransform alan, UiTema tema, bool dokunulur = false, bool golge = true, bool bust = false)
        {
            var sprite = tema.Gorsel(UiAnahtarlari.KralParcalar);
            var kayit = Resources.Load<TextAsset>(ParcaKaydi);
            if (sprite == null || kayit == null)
            {
                return null;
            }

            // Ağ her karede değişir: iç tuval, ekranın kalanının her karede yeniden yığınlanmasını önler.
            alan.gameObject.AddComponent<Canvas>();
            if (dokunulur)
            {
                alan.gameObject.AddComponent<GraphicRaycaster>();
            }

            var kral = alan.gameObject.AddComponent<KralKarakteri>();
            if (golge)
            {
                var golgeAlani = UiAraclari.Ac("Golge", alan);
                kral._golge = golgeAlani.gameObject.AddComponent<Image>();
                kral._golge.sprite = SunumDokulari.YumusakNokta;
                kral._golge.color = new Color(0.06f, 0.01f, 0.10f, 0.55f);
                kral._golge.raycastTarget = false;
            }

            var ag = UiAraclari.Ac("Ag", alan);
            kral._ag = ag.gameObject.AddComponent<KralIskeleti>();
            if (!kral._ag.Yukle(sprite.texture, kayit.text))
            {
                Debug.LogWarning("CatRoyal: kral_parcalar.json eksik ya da bozuk; Araclar/GorselUret/kral_parcala.py yeniden üretir.");
            }

            kral._ag.raycastTarget = dokunulur;
            kral._ag.Bust = bust;

            for (int i = 0; i < DamlaSayisi; i++)
            {
                var damla = UiAraclari.Ac("Damla", alan);
                // Konumlar ağın yerel uzayındadır; ağ alanı doldurur ve ortasından ölçülür.
                damla.anchorMin = damla.anchorMax = new Vector2(0.5f, 0.5f);
                kral._damlalar[i] = damla.gameObject.AddComponent<Image>();
                kral._damlalar[i].sprite = SunumDokulari.Damla;
                kral._damlalar[i].raycastTarget = false;
                kral._damlalar[i].enabled = false;
            }

            return kral;
        }

        /// <summary>Zorlanma 0-1: tehlike yaklaştıkça hareketler hızlanır, titreme büyür (kurtarma bölümleri).</summary>
        public float Zorlanma
        {
            get => _ag != null ? _ag.Zorlanma : 0f;
            set
            {
                if (_ag != null)
                {
                    _ag.Zorlanma = Mathf.Clamp01(value);
                }
            }
        }

        /// <summary>Bağlı ya da sıkışmış (0-1): zıplamaları bastırılır (kurtarma bölümleri).</summary>
        public float Bagli
        {
            get => _ag != null ? _ag.Bagli : 0f;
            set
            {
                if (_ag != null)
                {
                    _ag.Bagli = Mathf.Clamp01(value);
                }
            }
        }

        /// <summary>Tedirgin bakışların kaçtığı yön (x sağ, y yukarı, -1..1).</summary>
        public Vector2 TehlikeYonu
        {
            set
            {
                if (_ag != null)
                {
                    _ag.TehlikeYonu = value;
                }
            }
        }

        /// <summary>Bedenin renk çarpanı: üşüyünce mavileşir, ıslanınca koyulaşır.</summary>
        public Color Renk
        {
            get => _ag != null ? _ag.color : Color.white;
            set
            {
                if (_ag != null && _ag.color != value)
                {
                    _ag.color = value;
                }
            }
        }

        /// <summary>Kralın gözünü bir yöne çevirir (x sağ, y yukarı, -1..1).</summary>
        public void Bak(Vector2 yon, float sure)
        {
            if (_ag != null)
            {
                _ag.Bak(yon, sure);
            }
        }

        /// <summary>Kısa bir tepki oynatır; istenirse ardından ikinci bir tepki, sonra temel duruş gelir.</summary>
        public void Tepki(KralHali hal, float sure, KralHali? sonra = null, float sonraSure = 0f)
        {
            _tepkiKalan = Mathf.Max(0.05f, sure);
            _siradaki = sonra;
            _siradakiSure = sonraSure;
            HaleGec(hal);
        }

        /// <summary>Başını iki yana sallar ("olmaz"): duruşu değiştirmez.</summary>
        public void HayirDe()
        {
            if (_ag != null)
            {
                _ag.Hayir = 1f;
            }
        }

        /// <summary>Duruşu ve süren tepkiyi sıfırlar.</summary>
        public void Sifirla(KralHali temel)
        {
            _tepkiKalan = 0f;
            _siradaki = null;
            _temel = temel;
            HaleGec(temel);
        }

        /// <summary>Krala dokunuldu: sırayla sevinç, irkilme, selam.</summary>
        public void OnPointerClick(PointerEventData veri)
        {
            int sira = _dokunma++ % 3;
            switch (sira)
            {
                case 0: Tepki(KralHali.Sevinc, 1.4f); break;
                case 1: Tepki(KralHali.Korku, 0.9f, KralHali.Sevinc, 0.9f); break;
                default: Tepki(KralHali.Selam, 1.8f); break;
            }

            Sesler.Cal(Sesler.Toplama, sira == 1 ? 0.8f : 1.15f, 0.7f);
        }

        private void HaleGec(KralHali hal)
        {
            if (_ag == null)
            {
                return;
            }

            if (_hal != hal)
            {
                _hal = hal;
                _halZamani = 0f;
                _kirpma = 0f;
            }
        }

        private void OnEnable() => _selama = 2.5f;

        private void Update()
        {
            if (_ag == null)
            {
                return;
            }

            float dt = Mathf.Min(UiZaman.Delta, 0.05f);
            _zaman += dt;
            _halZamani += dt;

            if (_tepkiKalan > 0f)
            {
                _tepkiKalan -= dt;
                if (_tepkiKalan <= 0f)
                {
                    if (_siradaki.HasValue)
                    {
                        var sonraki = _siradaki.Value;
                        _siradaki = null;
                        _tepkiKalan = Mathf.Max(0.05f, _siradakiSure);
                        HaleGec(sonraki);
                    }
                    else
                    {
                        HaleGec(_temel);
                    }
                }
            }
            else if (KendiligindenSelam && _hal == KralHali.Bekliyor)
            {
                _selama -= dt;
                if (_selama <= 0f)
                {
                    _selama = Random.Range(6f, 10f);
                    Tepki(KralHali.Selam, 1.9f);
                }
            }

            Kirp(dt);
            _ag.Ilerlet(_hal, _zaman, _halZamani, dt);
            GolgeyiYerlestir();
            DamlalariOynat();
        }

        private void Kirp(float dt)
        {
            if (_kirpma > 0f)
            {
                _kirpma -= dt;
            }
            else if (_ag.GozlerGuluyor)
            {
                // Gülen göz zaten kapalıdır; açılır açılmaz bir daha kapanmasın.
                _kirpmaya = Mathf.Max(_kirpmaya, 1.2f);
            }
            else
            {
                _kirpmaya -= dt;
                if (_kirpmaya <= 0f)
                {
                    // Arada çift kırpma.
                    _kirpmaya = Random.value < 0.25f ? 0.08f : Random.Range(1.8f, 4.2f);
                    _kirpma = KirpmaSuresi;
                }
            }

            // Her karede yazılır: kırpma ortasında hâl değişirse göz yarı kapalı kalmasın.
            _ag.Kirpma = Mathf.Sin(Mathf.Clamp01(_kirpma / KirpmaSuresi) * Mathf.PI);

            _kulaga -= dt;
            if (_kulaga <= 0f)
            {
                _kulaga = Random.Range(2.2f, 5f);
                _ag.KulakOynat(Random.value < 0.5f ? 1f : -1f);
            }
        }

        private void GolgeyiYerlestir()
        {
            if (_golge == null)
            {
                return;
            }

            float boy = _ag.Boy;
            var rt = _golge.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            float yukseklik = Mathf.Clamp01(_ag.Ziplama / 0.14f);
            rt.sizeDelta = new Vector2(boy * 0.60f, boy * 0.12f) * (1f - (0.3f * yukseklik));
            rt.anchoredPosition = new Vector2(0f, boy * 0.03f);
            var renk = _golge.color;
            renk.a = 0.55f * (1f - (0.45f * yukseklik));
            _golge.color = renk;
        }

        /// <summary>Korkuda alından savrulan terler, üzgünde süzülen gözyaşları.</summary>
        private void DamlalariOynat()
        {
            bool korku = _hal == KralHali.Korku || _hal == KralHali.Imdat || _hal == KralHali.Panik
                || _hal == KralHali.Itme || _hal == KralHali.Cirpinma || (_hal == KralHali.Endise && _ag.Zorlanma > 0.25f);
            bool goster = korku || _hal == KralHali.Uzgun;
            float boy = _ag.Boy;
            for (int i = 0; i < DamlaSayisi; i++)
            {
                var damla = _damlalar[i];
                if (damla.enabled != goster)
                {
                    damla.enabled = goster;
                }

                if (!goster)
                {
                    continue;
                }

                float sure = korku ? 0.85f : 2.4f;
                float o = Mathf.Repeat((_halZamani / sure) + (i / (float)DamlaSayisi), 1f);
                var rt = damla.rectTransform;
                float yan = i % 2 == 0 ? 1f : -1f;
                if (korku)
                {
                    float x = yan * ((0.17f * o) + (0.015f * i));
                    float y = (0.17f * o) - (0.32f * o * o);
                    rt.anchoredPosition = _ag.Alin(yan) + (new Vector2(x, y) * boy);
                    rt.localRotation = Quaternion.Euler(0f, 0f, yan * (-55f + (70f * o)));
                }
                else
                {
                    // Gözün altından yanağa süzülür.
                    rt.anchoredPosition = _ag.GozAlti(yan) + (new Vector2(yan * 0.012f * o, -0.13f * o * o) * boy);
                    rt.localRotation = Quaternion.identity;
                }

                rt.sizeDelta = new Vector2(0.036f, 0.052f) * (boy * (korku ? 1.15f : 0.9f));
                float saydam = Mathf.Clamp01(o * 6f) * Mathf.Clamp01((1f - o) * 4f);
                damla.color = new Color(1f, 1f, 1f, saydam * (korku ? 0.95f : 0.85f));
            }
        }
    }
}
