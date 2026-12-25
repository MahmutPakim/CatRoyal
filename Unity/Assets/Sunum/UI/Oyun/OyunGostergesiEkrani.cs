using System.Collections.Generic;
using System.Globalization;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>
    /// Oyun göstergesi (S1-17, S1-18; GDD 7.1, 7.2, 3.7): üst şeritte bölüm numarası, para ve can, çıkış düğmesi,
    /// kalan hamle, hedef simgeleri ve sayaçları, dolum göstergesi; alt şerit araç çubuğudur (S1-19,
    /// <see cref="AracCubugu"/>). Zor bölümde gösterge şeridi, arka plan ve rozet etikete göre değişir (S1-23,
    /// <see cref="ZorlukGorunumu"/>).
    /// Tahta iki şeridin arasına sığar: ekran <see cref="ITahtaCercevesi"/>'ni uygular, denetleyici kamerayı ona göre
    /// ayarlar. Arka planı saydamdır; tahta altta görünür.
    ///
    /// Sayaçlar <see cref="BolumDenetleyici.OlayOynatildi"/>'den güncellenir (<see cref="GostergeDurumu"/>): hamle ve
    /// dolum olay gelince, hedef sayacı öğe simgeye uçup inince (<see cref="UcusHavuzu"/>). Oynatma bitip uçuş
    /// kalmayınca gösterilenler oturumla eşitlenir (güvenlik ağı). Kural içermez; istekleri denetleyiciye iletir.
    /// </summary>
    public sealed class OyunGostergesiEkrani : UiEkrani, ITahtaCercevesi
    {
        /// <summary>Üst gösterge şeridinin yüksekliği, tuval birimi (güvenli alanın üstünden).</summary>
        public const float UstSeritYuksekligi = 420f;

        /// <summary>Alt şeridin (araç çubuğu, S1-19) yüksekliği, tuval birimi (güvenli alanın altından).</summary>
        public const float AltSeritYuksekligi = 220f;

        /// <summary>Oynatma bitip eşitlemenin kendiliğinden yeniden denendiği aralık, saniye.</summary>
        private const float EsitlemeAraligi = 1f;

        private readonly List<HedefSimgesi> _simgeler = new List<HedefSimgesi>();

        private OyunKoku _koku;
        private BolumDenetleyici _denetleyici;
        private UcusHavuzu _ucuslar;

        private TMP_Text _bolumYazisi;
        private TMP_Text _paraYazisi;
        private CanSayaci _can;
        private TMP_Text _hamleYazisi;
        private TMP_Text _dolumYazisi;
        private RectTransform _hedefKutusu;
        private RectTransform _dolumKoku;
        private RectTransform _dolumDolgu;
        private RectTransform _dolumOdulu;
        private float _dolumOrani;
        private float _dolumHedefi;
        private float _dolumVurgusu;
        private float _kureBoyu = 1f;
        private bool _dolumYazildi;
        private Button _cikisDugmesi;
        private Image _serit;
        private RectTransform _rozetKoku;
        private Image _rozetZemini;
        private TMP_Text _rozetYazisi;
        private Color? _kameraAsilRengi;
        private ZorlukCesidi _cesit;
        private GameObject _oyunArkaplani;
        private Image _arkaplanKarartmasi;
        private Color _arkaplanKarartmasiRengi;

        /// <summary>Bu kadar ve daha az hamle kalınca kral korkar, sayaç kızarıp atar.</summary>
        private const int AzHamle = 5;

        private KralKarakteri _kral;
        private RectTransform _kralKutusu;
        private RectTransform _hedefPlaketi;
        private Image _hamleMadalyonu;

        /// <summary>Oyun sürerken gelen duyuru, tahtadaki patlamaları ve kombo yazısını örtmesin diye üst şeridin altında durur.</summary>
        private const float DuyuruYeri = UstSeritYuksekligi + 125f;

        private DuyuruKurdelesi _duyuru;
        private ParcaYagmuru _konfeti;
        private int _gosterilenHamle = -1;
        private float _hamleVurgusu;
        private bool _azHamleDuyuruldu;
        private bool _kazandi;

        private bool _esitlemeGerekli;
        private float _sonEsitleme;
        private bool _oncekiMesgul;
        private int _sonBakiye = int.MinValue;

        /// <summary>Gösterilen sayaçlar.</summary>
        public GostergeDurumu Durum { get; } = new GostergeDurumu();

        /// <summary>Üst gösterge şeridi.</summary>
        public RectTransform UstSerit { get; private set; }

        /// <summary>Araç çubuğunun (S1-19) durduğu alt şerit.</summary>
        public RectTransform AracCubuguAlani { get; private set; }

        /// <summary>Araç çubuğu (S1-19).</summary>
        public AracCubugu AracCubugu { get; private set; }

        /// <summary>Gösterilen zorluk görünümü (S1-23).</summary>
        public ZorlukCesidi Cesit => _cesit;

        /// <summary>Rozetin yazısı; normal bölümde rozet gizlidir.</summary>
        internal string RozetMetni => _rozetYazisi.text;

        internal bool RozetGorunur => _rozetKoku.gameObject.activeSelf;

        internal Color SeritRengi => _serit.color;

        internal Color RozetRengi => _rozetZemini.color;

        /// <summary>Tahtanın arkasındaki renk (kamera arka planı); kamera yoksa şeffaf siyah.</summary>
        internal Color ArkaplanRengi => _denetleyici != null && _denetleyici.Kamera != null ? _denetleyici.Kamera.backgroundColor : default;

        /// <summary>Hedef simgeleri, gösterilen sırayla.</summary>
        public IReadOnlyList<HedefSimgesi> Simgeler => _simgeler;

        /// <summary>Çıkış düğmesi.</summary>
        public Button CikisDugmesi => _cikisDugmesi;

        /// <summary>
        /// Oynatma bitince gösterilenleri oturumla eşitleme (güvenlik ağı) açık mı? Yalnız deneme kapatır: uydurma
        /// olaylarla sınanan sayaç, eşitlemeyle gerçek değere dönmesin diye.
        /// </summary>
        internal bool EsitlemeAcik { get; set; } = true;

        /// <summary>Uçuşlar (deneme erişimi).</summary>
        internal UcusHavuzu Ucuslar => _ucuslar;

        /// <summary>Gösterilen kalan hamle yazısı.</summary>
        internal string HamleMetni => _hamleYazisi.text;

        internal string BolumMetni => _bolumYazisi.text;

        internal string ParaMetni => _paraYazisi.text;

        internal string CanMetni => _can.SayiMetni;

        internal bool DolumGorunur => _dolumKoku.gameObject.activeSelf;

        /// <summary>Türün simgesi; yoksa null.</summary>
        public HedefSimgesi Simge(string tur)
        {
            foreach (var simge in _simgeler)
            {
                if (simge.Tur == tur)
                {
                    return simge;
                }
            }

            return null;
        }

        // ------------------------------------------------------------------ ITahtaCercevesi

        /// <inheritdoc/>
        public float UstSeritPiksel
        {
            get
            {
                var tuval = Yonetici != null ? Yonetici.Tuval : null;
                if (tuval == null)
                {
                    return 0f;
                }

                var y = tuval.Yerlesim;
                return (y.Ekran.y - y.GuvenliPiksel.yMax) + (UstSeritYuksekligi * y.Olcek);
            }
        }

        /// <inheritdoc/>
        public float AltSeritPiksel
        {
            get
            {
                var tuval = Yonetici != null ? Yonetici.Tuval : null;
                if (tuval == null)
                {
                    return 0f;
                }

                var y = tuval.Yerlesim;
                return y.GuvenliPiksel.yMin + (AltSeritYuksekligi * y.Olcek);
            }
        }

        // ------------------------------------------------------------------ Bağlantı

        /// <summary><see cref="OyunArayuzu.Baglan"/> çağırır: koka ve denetleyicinin olay yayınına bağlar.</summary>
        internal void Bagla(OyunKoku koku)
        {
            if (_denetleyici != null)
            {
                _denetleyici.OlayOynatildi -= OlayiIsle;
            }

            _koku = koku;
            _denetleyici = koku.Denetleyici;
            _denetleyici.OlayOynatildi += OlayiIsle;
            if (AracCubugu != null)
            {
                AracCubugu.Bagla(koku);
            }
        }

        private void OnDestroy()
        {
            if (_denetleyici != null)
            {
                _denetleyici.OlayOynatildi -= OlayiIsle;
            }

            _ucuslar?.Temizle();
            if (_oyunArkaplani != null)
            {
                Destroy(_oyunArkaplani);
            }
        }

        // ------------------------------------------------------------------ Yaşam döngüsü

        protected override void Olustur()
        {
            // Prefab iskeletinin arka planı ve yer tutucuları: gösterge saydamdır (tahta altta görünür), içeriği kod kurar.
            var arkaplan = transform.Find("Arkaplan");
            if (arkaplan != null)
            {
                arkaplan.gameObject.SetActive(false);
            }

            for (int i = Icerik.childCount - 1; i >= 0; i--)
            {
                Destroy(Icerik.GetChild(i).gameObject);
            }

            UstSeridiKur();
            AracCubuguAlani = Serit("AracCubuguAlani", ustte: false, AltSeritYuksekligi);
            AracCubugu = AracCubugu.Kur(AracCubuguAlani, Tema);
            if (_koku != null)
            {
                AracCubugu.Bagla(_koku);
            }

            _konfeti = ParcaYagmuru.KonfetiKur(Icerik);
            _duyuru = DuyuruKurdelesi.Kur(Icerik, Tema);
            _ucuslar = new UcusHavuzu(Yonetici.Katman(UiKatmani.Ucan), UcusIndi);
        }

        protected override void Gosterildi()
        {
            Sesler.MuzikCal();
            OyunArkaplaniniKur();
            if (_oyunArkaplani != null)
            {
                _oyunArkaplani.SetActive(true);
            }

            BolumuKur();
        }

        /// <summary>
        /// Tahtanın arkasındaki saray görseli: kameraya bağlı ayrı bir tuval, her şeyin en arkasında çizilir (tahta
        /// ve gösterge üstte kalır). Zor bölümde karartma çeşidin arka plan rengini alır.
        /// </summary>
        private void OyunArkaplaniniKur()
        {
            var kamera = _denetleyici != null ? _denetleyici.Kamera : null;
            if (_oyunArkaplani != null || kamera == null)
            {
                return;
            }

            _oyunArkaplani = UiSusu.KameraArkaPlani(kamera, Tema, 0.55f, out _arkaplanKarartmasi);
            _arkaplanKarartmasiRengi = _arkaplanKarartmasi != null ? _arkaplanKarartmasi.color : default;
        }

        protected override void Gizlendi()
        {
            // Kapanan göstergenin uçuşları sayılmaz; bir sonraki gösterilişte sayaçlar oturumdan kurulur.
            _ucuslar?.Temizle();
            _duyuru?.Gizle();
            _konfeti?.Temizle();
            Durum.UcuslariUnut();
            ArkaplaniGeriVer();
            if (_oyunArkaplani != null)
            {
                _oyunArkaplani.SetActive(false);
            }
        }

        /// <summary>Geri tuşu: oyun sürerken çıkış onayını ister (onay penceresi F-Akış'ındır).</summary>
        public override bool GeriIstendi()
        {
            if (!CikisKullanilabilir)
            {
                return false;
            }

            _denetleyici.CikisIste();
            return true;
        }

        /// <summary>
        /// Göstergeyi oynanan bölüme göre baştan kurar: bölüm numarası, hedef simgeleri, sayaçlar. Bölüm başlarken
        /// <see cref="OyunArayuzu"/> çağırır.
        /// </summary>
        public void BolumuKur()
        {
            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            if (oturum == null || _ucuslar == null)
            {
                return;
            }

            _ucuslar.Temizle();
            var hedefler = new List<KeyValuePair<string, int>>();
            foreach (string tur in oturum.Hedefler.Turler)
            {
                hedefler.Add(new KeyValuePair<string, int>(tur, oturum.Hedefler.Kalan(tur)));
            }

            double kapasite = _koku.Veri.Parametreler.Sayi(ParametreAdlari.DolumKapasitesi);
            _ucuslar.UcusSuresi = (float)_koku.Veri.Parametreler.Sayi(CatRoyal.Sunum.Zamanlama.SunumParametreAdlari.HedefUcusSuresi);
            Durum.Kur(oturum.KalanHamle, oturum.DolumDegeri, kapasite, hedefler);
            _bolumYazisi.text = _denetleyici.Tanim != null ? Metinler.Al("bolum.baslik", _denetleyici.Tanim.Numara) : string.Empty;
            SimgeleriKur();
            ZorluguUygula(_denetleyici.Tanim != null ? _denetleyici.Tanim.Etiket : ZorlukEtiketi.Normal);
            AracCubugu.Yenile();
            _sonBakiye = int.MinValue;
            _esitlemeGerekli = false;
            _kazandi = false;
            _azHamleDuyuruldu = oturum.KalanHamle <= AzHamle;
            _gosterilenHamle = oturum.KalanHamle;
            _hamleVurgusu = 0f;
            _dolumOrani = 0f;
            _dolumHedefi = 0f;
            _dolumVurgusu = 0f;
            _kureBoyu = 1f;
            _dolumYazildi = false;
            _konfeti.Temizle();
            if (_kral != null)
            {
                _kral.Sifirla(KralHali.Bekliyor);
                _kral.Tepki(KralHali.Selam, 2.2f);
            }

            YazilariYenile();
            ParaVeCaniYenile();
            _duyuru.Goster(Metinler.Al("oyun.duyuru_basla"), 0.7f);
        }

        private void Update()
        {
            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            if (oturum == null || _denetleyici.Asama != BolumAsamasi.Oyun)
            {
                return;
            }

            _ucuslar.Ilerlet(Time.deltaTime);
            HamleSayaciniOynat();
            DolumuOynat();

            bool mesgul = _denetleyici.Mesgul;
            if (mesgul != _oncekiMesgul)
            {
                _oncekiMesgul = mesgul;
                _esitlemeGerekli = true;
            }

            if (EsitlemeAcik && !mesgul && Durum.BekleyenUcus == 0
                && (_esitlemeGerekli || Durum.HedeflerYenilenecek || Time.time - _sonEsitleme > EsitlemeAraligi))
            {
                Esitle(oturum);
            }

            if (Durum.Degisti)
            {
                YazilariYenile();
            }

            ParaVeCaniYenile();
            _cikisDugmesi.interactable = CikisKullanilabilir;
        }

        // ------------------------------------------------------------------ Zor bölüm görünümü (S1-23)

        /// <summary>
        /// Etikete göre gösterge şeridini, arka planı ve rozeti ayarlar (<see cref="ZorlukGorunumu"/> tablosu). Bölüm
        /// kurulurken denetleyicideki bölümün etiketiyle çağrılır.
        /// </summary>
        internal void ZorluguUygula(ZorlukEtiketi etiket)
        {
            _cesit = ZorlukGorunumu.Cesit(etiket, Tema);
            _serit.color = _cesit.Serit;
            _rozetKoku.gameObject.SetActive(_cesit.RozetGorunur);
            _rozetZemini.color = _cesit.Rozet;
            _rozetYazisi.text = MetinAdlari.Zorluk(etiket);

            // Rozet yokken bölüm adı can sayacı ile çıkış düğmesinin tam ortasındadır.
            _bolumYazisi.rectTransform.sizeDelta = new Vector2(_cesit.RozetGorunur ? 250f : 486f, _bolumYazisi.rectTransform.sizeDelta.y);

            var kamera = _denetleyici != null ? _denetleyici.Kamera : null;
            if (kamera != null)
            {
                if (!_kameraAsilRengi.HasValue)
                {
                    _kameraAsilRengi = kamera.backgroundColor;
                }

                // Normal bölümde kameranın kendi rengi kalır; zor bölümde tablodaki çeşit.
                kamera.backgroundColor = _cesit.RozetGorunur ? _cesit.Arkaplan : _kameraAsilRengi.Value;
            }

            if (_arkaplanKarartmasi != null)
            {
                var renk = _cesit.RozetGorunur ? _cesit.Arkaplan : _arkaplanKarartmasiRengi;
                renk.a = _arkaplanKarartmasiRengi.a + (_cesit.RozetGorunur ? 0.15f : 0f);
                _arkaplanKarartmasi.color = renk;
            }
        }

        private void ArkaplaniGeriVer()
        {
            var kamera = _denetleyici != null ? _denetleyici.Kamera : null;
            if (kamera != null && _kameraAsilRengi.HasValue)
            {
                kamera.backgroundColor = _kameraAsilRengi.Value;
            }
        }

        private bool CikisKullanilabilir =>
            _denetleyici != null
            && _denetleyici.Oturum != null
            && _denetleyici.Oturum.Durum == BolumDurumu.Oynaniyor
            && !_denetleyici.Mesgul
            && !_denetleyici.CikisOnayiAcik;

        private void Esitle(BolumOturumu oturum)
        {
            _esitlemeGerekli = false;
            _sonEsitleme = Time.time;
            var hedefler = oturum.Hedefler;
            if (Durum.Esitle(oturum.KalanHamle, oturum.DolumDegeri, hedefler.Turler, hedefler.Kalan))
            {
                SimgeleriKur();
            }
        }

        // ------------------------------------------------------------------ Olaylar ve uçuş

        /// <summary>
        /// <see cref="BolumDenetleyici.OlayOynatildi"/> dinleyicisi. Olayın animasyonu başladığı anda geldiği
        /// varsayılır: hamle ve dolum hemen, hedef sayacı uçuş inince değişir.
        /// </summary>
        public void OlayiIsle(Olay olay)
        {
            _esitlemeGerekli = true;
            KralaBildir(olay);
            if (olay is RenkKuresiFirlatildi && _dolumYazisi != null)
            {
                // Küre çubuktan ayrıldı: çubuk hemen boşalır, ucunda yenisi büyür.
                _dolumHedefi = 0f;
                _kureBoyu = 0f;
                _dolumYazisi.text = Metinler.Al("oyun.dolum", 0.0, Durum.DolumKapasitesi);
            }

            var istek = Durum.OlayiIsle(olay);
            if (Durum.Degisti && _hamleYazisi != null)
            {
                // Aynı anda: bir sonraki kareyi beklemeden yazılır.
                YazilariYenile();
            }

            if (!istek.HasValue)
            {
                return;
            }

            var simge = Simge(istek.Value.Tur);
            if (!Acik || simge == null || _ucuslar == null || _denetleyici.Asama != BolumAsamasi.Oyun || !_denetleyici.TahtaAcik)
            {
                // Uçacak yer yok: sayaç hemen iner.
                Durum.UcusIndi(istek.Value);
                return;
            }

            Vector2 kaynak = _denetleyici.EkranKonumu(istek.Value.Kaynak);
            _ucuslar.Baslat(istek.Value, kaynak, simge.SimgeKoku, simge.Sprite, simge.Renk);
        }

        /// <summary>Kralın tahtada olanlara tepkisi ve oyun duyuruları; yalnız görünüm.</summary>
        private void KralaBildir(Olay olay)
        {
            if (olay is KazanmaBasladi && !_kazandi)
            {
                _kazandi = true;
                _duyuru?.Goster(Metinler.Al("oyun.duyuru_kazandin"), 1f, DuyuruYeri);
                _konfeti?.Patlat();
                _kral?.Sifirla(KralHali.Sevinc);
                return;
            }

            if (_kral == null || _kazandi)
            {
                return;
            }

            switch (olay)
            {
                case KombinasyonCalisti _:
                    // Koca patlama: önce irkilir, sonra sevinir.
                    _kral.Tepki(KralHali.Korku, 0.6f, KralHali.Sevinc, 1.5f);
                    break;
                case OzelTasEtkinlesti etkinlesme when etkinlesme.Tas.Tur == TasTuru.Bomba || etkinlesme.Tas.Tur == TasTuru.RenkKuresi:
                    if (_kral.Hal != KralHali.Korku || _kral.TemelHal == KralHali.Korku)
                    {
                        _kral.Tepki(KralHali.Korku, 0.55f, KralHali.Sevinc, 1.1f);
                    }

                    break;
                case OzelTasDogdu _:
                    _kral.Tepki(KralHali.Sevinc, 1.15f);
                    break;
                case RenkKuresiFirlatildi _:
                    _kral.Tepki(KralHali.Sevinc, 1.6f);
                    break;
                case GecersizHamle _:
                case ImkansizHamle _:
                    _kral.HayirDe();
                    break;
                case EkHamleTeklifiAcildi _:
                case BolumKaybedildi _:
                    _kral.Sifirla(KralHali.Uzgun);
                    break;
            }
        }

        /// <summary>Hamle değişince sayaç zıplar; son hamlelerde kırmızı kırmızı atar.</summary>
        private void HamleSayaciniOynat()
        {
            _hamleVurgusu = Mathf.MoveTowards(_hamleVurgusu, 0f, Time.deltaTime / 0.28f);
            float olcek = 1f + (0.32f * Mathf.Sin(_hamleVurgusu * Mathf.PI));
            bool az = !_kazandi && Durum.KalanHamle <= AzHamle;
            if (az)
            {
                float nabiz = 0.5f + (0.5f * Mathf.Sin(Time.time * 7f));
                olcek += 0.08f * nabiz;
                _hamleYazisi.color = Color.Lerp(new Color(1f, 0.42f, 0.36f), new Color(1f, 0.86f, 0.72f), nabiz);
                _hamleMadalyonu.color = Color.Lerp(Color.white, new Color(1f, 0.62f, 0.62f), nabiz);
            }
            else
            {
                _hamleYazisi.color = Color.white;
                _hamleMadalyonu.color = Color.white;
            }

            _hamleYazisi.transform.localScale = new Vector3(olcek, olcek, 1f);
        }

        /// <summary>
        /// Çubuk hedefine akarak dolar, küre her katkıda zıplar ve dolmaya yaklaşınca kıpırdar. Küre fırlayınca
        /// (<see cref="RenkKuresiFirlatildi"/>) çubuk boşalır, yerine yenisi büyür.
        /// </summary>
        private void DolumuOynat()
        {
            if (!_dolumKoku.gameObject.activeSelf)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_dolumOrani != _dolumHedefi || !_dolumYazildi)
            {
                _dolumYazildi = true;
                _dolumOrani = Mathf.MoveTowards(_dolumOrani, _dolumHedefi, dt * (_dolumHedefi > _dolumOrani ? 0.8f : 3f));
                GostergeParcalari.CubukDoldur(_dolumDolgu, _dolumOrani);
            }

            _dolumVurgusu = Mathf.MoveTowards(_dolumVurgusu, 0f, dt / 0.35f);
            _kureBoyu = Mathf.MoveTowards(_kureBoyu, 1f, dt / 0.4f);
            float yakin = Mathf.InverseLerp(0.7f, 1f, _dolumOrani);
            float olcek = 1f + (0.25f * Mathf.Sin(_dolumVurgusu * Mathf.PI)) + (0.06f * yakin * Mathf.Sin(Time.time * 9f));
            olcek *= _kureBoyu * (1f + (0.3f * Mathf.Sin(_kureBoyu * Mathf.PI)));
            _dolumOdulu.localScale = new Vector3(olcek, olcek, 1f);
            _dolumOdulu.localRotation = Quaternion.Euler(0f, 0f, 7f * yakin * Mathf.Sin(Time.time * 13f));
        }

        /// <summary>Fırlatılan küre çubuğun ucundaki küreden kalkar; tahta onun dünya konumunu bilir.</summary>
        private void KureKaynaginiBildir()
        {
            var kamera = _denetleyici != null ? _denetleyici.Kamera : null;
            if (kamera == null || _denetleyici.Gorunum == null)
            {
                return;
            }

            Vector2 ekran = RectTransformUtility.WorldToScreenPoint(null, _dolumOdulu.position);
            _denetleyici.Gorunum.KureKaynagi = kamera.ScreenToWorldPoint(new Vector3(ekran.x, ekran.y, -kamera.transform.position.z));
        }

        private void HamleDegisti()
        {
            int kalan = Durum.KalanHamle;
            if (kalan == _gosterilenHamle)
            {
                return;
            }

            // Oyuncu hamle yaptı: kral tahtaya bakar.
            if (_gosterilenHamle > kalan)
            {
                _kral?.Bak(new Vector2(0.55f, -0.85f), 1.1f);
            }

            _gosterilenHamle = kalan;
            _hamleVurgusu = 1f;
            if (_kazandi)
            {
                return;
            }

            if (_kral != null)
            {
                _kral.TemelHal = kalan <= AzHamle ? KralHali.Korku : KralHali.Bekliyor;
            }

            if (kalan <= AzHamle && kalan > 0 && !_azHamleDuyuruldu)
            {
                _azHamleDuyuruldu = true;
                _duyuru?.Goster(Metinler.Al("oyun.duyuru_son_hamle", kalan), 0.8f, DuyuruYeri);
            }
            else if (kalan > AzHamle)
            {
                // Ek hamle alındı: sonraki azalışta yeniden uyarılır.
                _azHamleDuyuruldu = false;
            }
        }

        private void UcusIndi(UcusIstegi istek)
        {
            Durum.UcusIndi(istek);
            Sesler.Cal(Sesler.Toplama, UnityEngine.Random.Range(0.95f, 1.1f), 0.45f);
            var simge = Simge(istek.Tur);
            if (simge != null)
            {
                simge.Vurgula();
            }

            if (Durum.Degisti)
            {
                YazilariYenile();
            }
        }

        // ------------------------------------------------------------------ Yazılar

        private void YazilariYenile()
        {
            Durum.Degisti = false;
            _hamleYazisi.text = Durum.KalanHamle.ToString(CultureInfo.InvariantCulture);
            HamleDegisti();

            foreach (var simge in _simgeler)
            {
                simge.Yaz(Durum.HedefKalan(simge.Tur), Tema);
            }

            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            bool cokEkran = oturum != null && oturum.EkranSayisi > 1;
            if (cokEkran)
            {
                GostergeParcalari.PlaketBasligi(
                    _hedefPlaketi, Metinler.Al("oyun.hedefler_ekran", oturum.GecerliEkran, oturum.EkranSayisi), 268f);
            }
            else
            {
                GostergeParcalari.PlaketBasligi(_hedefPlaketi, Metinler.Al("bolum.hedefler"));
            }

            bool dolum = oturum != null && oturum.DolumGostergesiAcik;
            _dolumKoku.gameObject.SetActive(dolum);
            if (dolum)
            {
                double kapasite = Durum.DolumKapasitesi > 0 ? Durum.DolumKapasitesi : 1;
                float hedef = Mathf.Clamp01((float)(Durum.Dolum / kapasite));
                if (hedef > _dolumHedefi)
                {
                    _dolumVurgusu = 1f;
                }

                _dolumHedefi = hedef;
                KureKaynaginiBildir();
                // Son puan kapasiteyi aşabilir; küre fırlayana kadar dolu görünür.
                _dolumYazisi.text = Metinler.Al("oyun.dolum", System.Math.Min(Durum.Dolum, kapasite), Durum.DolumKapasitesi);
            }
        }

        /// <summary>Para ve can (GDD 9.1, 9.2): oyuncudan okunur, yalnız değişince yazılır.</summary>
        private void ParaVeCaniYenile()
        {
            var oyuncu = _koku != null ? _koku.Oyuncu : null;
            if (oyuncu == null)
            {
                return;
            }

            int bakiye = oyuncu.Cuzdan.Bakiye;
            if (bakiye != _sonBakiye)
            {
                _sonBakiye = bakiye;
                _paraYazisi.text = Metinler.Al("oyun.para", bakiye);
            }

            _can.Yaz(oyuncu.Can, _koku.Simdi);
        }

        // ------------------------------------------------------------------ Hedef simgeleri

        private void SimgeleriKur()
        {
            foreach (var simge in _simgeler)
            {
                if (simge != null)
                {
                    simge.gameObject.SetActive(false);
                    Destroy(simge.gameObject);
                }
            }

            _simgeler.Clear();

            // Kral hedeflerin solunda durur; dört ve daha çok hedefte yerini onlara bırakır.
            int hedefSayisi = 0;
            foreach (string _ in Durum.Turler)
            {
                hedefSayisi++;
            }

            bool kralVar = _kral != null && hedefSayisi <= 3;
            _kralKutusu.gameObject.SetActive(kralVar);
            float sol = kralVar ? GostergeParcalari.PlaketSolu : 24f;
            _hedefPlaketi.anchoredPosition = new Vector2(sol, _hedefPlaketi.anchoredPosition.y);
            _hedefPlaketi.sizeDelta = new Vector2(GostergeParcalari.PlaketSagi - sol, _hedefPlaketi.sizeDelta.y);
            var bolum = _denetleyici != null ? _denetleyici.Bolum : null;
            int ekran = _denetleyici != null && _denetleyici.Oturum != null ? _denetleyici.Oturum.GecerliEkran : 1;
            foreach (string tur in Durum.Turler)
            {
                var simge = HedefGorseli.Kur(_hedefKutusu, Tema, bolum, ekran, tur);
                simge.Yaz(Durum.HedefKalan(tur), Tema);
                _simgeler.Add(simge);
            }
        }

        // ------------------------------------------------------------------ Yerleşim (tuval birimi, 1080 genişlik)

        private RectTransform Serit(string ad, bool ustte, float yukseklik)
        {
            var serit = UiAraclari.Ac(ad, Icerik);
            float y = ustte ? 1f : 0f;
            serit.anchorMin = new Vector2(0f, y);
            serit.anchorMax = new Vector2(1f, y);
            serit.pivot = new Vector2(0.5f, y);
            serit.sizeDelta = new Vector2(0f, yukseklik);
            serit.anchoredPosition = Vector2.zero;
            return serit;
        }

        private void UstSeridiKur()
        {
            UstSerit = Serit("UstSerit", ustte: true, UstSeritYuksekligi);
            var sutun = GostergeParcalari.UstSerit(UstSerit, Tema, out _serit);
            BilgiSatiriniKur(sutun);
            SayaclariKur(sutun);
            DolumuKur(sutun);
        }

        /// <summary>1. satır: para ve can solda, bölüm adı ortada, zorluk rozeti ve çıkış sağda.</summary>
        private void BilgiSatiriniKur(RectTransform sutun)
        {
            var ust = GostergeParcalari.Kutu(sutun, "BilgiSatiri", 0f, 0f, GostergeParcalari.SutunGenisligi, 110f);

            _paraYazisi = UiSusu.Sayac(GostergeParcalari.Kutu(ust, "Para", 34f, 24f, 196f, 62f), Tema, UiAnahtarlari.SimgePara, Tema.Vurgu);
            _can = CanSayaci.Kur(GostergeParcalari.Kutu(ust, "Can", 262f, 24f, 180f, 62f), Tema);
            _bolumYazisi = GostergeParcalari.SeritBasligi(Tema, GostergeParcalari.Kutu(ust, "Bolum", 452f, 14f, 250f, 82f));

            // Zorluk rozeti (S1-23): normal bölümde gizli.
            _rozetKoku = GostergeParcalari.Kutu(ust, "Rozet", 712f, 30f, 216f, 50f);
            _rozetZemini = _rozetKoku.gameObject.AddComponent<Image>();
            // Rengi zorluk çeşidinden gelir; görsel yalnız biçimi verir.
            Tema.Boya(_rozetZemini, UiAnahtarlari.Rozet, Tema.Panel);
            _rozetZemini.raycastTarget = false;
            _rozetYazisi = GostergeParcalari.Yazi(Tema, "RozetYazisi", UiAraclari.Ac("Yazi", _rozetKoku), Tema.KucukBoyut * 0.82f, Tema.DugmeMetni);
            _rozetYazisi.fontStyle = FontStyles.Bold;
            UiSusu.Kenarla(_rozetYazisi, 0.2f);
            _rozetKoku.gameObject.SetActive(false);

            _cikisDugmesi = UiSusu.YuvarlakDugme(
                GostergeParcalari.Kutu(ust, "CikisAlani", 948f, 8f, 94f, 94f), Tema, UiAnahtarlari.SimgeKapat, "X", CikisaBasildi);
            _cikisDugmesi.name = "Cikis";
            UiSusu.Sonmesin(_cikisDugmesi);
        }

        /// <summary>2. satır: solda kral, ortada hedefler, sağda kalan hamle.</summary>
        private void SayaclariKur(RectTransform sutun)
        {
            _hedefPlaketi = GostergeParcalari.Plaket(sutun, Tema, "HedefPlaketi", Metinler.Al("bolum.hedefler"), out _hedefKutusu);

            // Kalan hamle madalyonu.
            _hamleMadalyonu = GostergeParcalari.Madalyon(sutun, Tema, "HamleMadalyonu", sagda: true);
            GostergeParcalari.MadalyonEtiketi(_hamleMadalyonu, Tema, "HamleEtiketi", Metinler.Al("oyun.hamle_etiketi"));
            _hamleYazisi = GostergeParcalari.MadalyonSayisi(_hamleMadalyonu, Tema, "Hamle");

            // Kral madalyonu: başı ve tacı üstünden taşar, gövdesi çerçevenin içinde kalır.
            const float Boy = GostergeParcalari.MadalyonBoyu;
            _kralKutusu = GostergeParcalari.Madalyon(sutun, Tema, "KralKutusu", sagda: false).rectTransform;
            var pencere = UiAraclari.Ac("Pencere", _kralKutusu);
            // Pencere madalyondan yarım boy yüksek ve geniştir: üst yarıda taç, kulak ve pati çerçeveden taşar.
            pencere.offsetMin = new Vector2(Boy * -0.25f, 0f);
            pencere.offsetMax = new Vector2(Boy * 0.25f, Boy * 0.5f);
            var maske = pencere.gameObject.AddComponent<Image>();
            if (Tema.Boya(maske, UiAnahtarlari.MadalyonMaske, Color.white))
            {
                pencere.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            }
            else
            {
                maske.enabled = false;
                pencere.gameObject.AddComponent<RectMask2D>();
            }

            maske.raycastTarget = false;
            var kralAlani = UiAraclari.Ac("Kral", pencere);
            kralAlani.anchorMin = kralAlani.anchorMax = new Vector2(0.5f, 0f);
            kralAlani.pivot = new Vector2(0.5f, 1f);
            kralAlani.sizeDelta = new Vector2(380f, 380f);
            kralAlani.anchoredPosition = new Vector2(0f, Boy + 30f);
            _kral = KralKarakteri.Kur(kralAlani, Tema, golge: false, bust: true);

            var on = UiAraclari.Ac("OnKenar", _kralKutusu).gameObject.AddComponent<Image>();
            on.enabled = Tema.Boya(on, UiAnahtarlari.MadalyonOn, Color.white);
            on.raycastTarget = false;
        }

        /// <summary>
        /// 3. satır: dolum göstergesi (GDD 3.7; açılış bölümünden sonra görünür), madalyonların arasında. Dolunca
        /// tahtaya fırlatılan renk küresi çubuğun sağ ucunda durur.
        /// </summary>
        private void DolumuKur(RectTransform sutun)
        {
            _dolumKoku = GostergeParcalari.Cubuk(sutun, Tema, "Dolum", 54f, out _dolumDolgu, out _dolumYazisi);
            _dolumOdulu = UiAraclari.Ac("Odul", _dolumKoku);
            _dolumOdulu.anchorMin = _dolumOdulu.anchorMax = new Vector2(1f, 0.5f);
            _dolumOdulu.sizeDelta = new Vector2(92f, 92f);
            _dolumOdulu.anchoredPosition = new Vector2(-24f, 4f);
            UiSusu.Simge(_dolumOdulu, Tema, "ozel/renk_kuresi");
            _dolumKoku.gameObject.SetActive(false);
        }

        private void CikisaBasildi()
        {
            if (CikisKullanilabilir)
            {
                _denetleyici.CikisIste();
            }
        }
    }
}
