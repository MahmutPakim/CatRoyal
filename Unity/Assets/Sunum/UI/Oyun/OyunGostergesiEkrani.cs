using System.Collections.Generic;
using System.Globalization;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Model;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Cekirdek.Yapilandirma;
using CatRoyal.Sunum.Cati;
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

        /// <summary>Gösterge sütununun en geniş hâli, tuval birimi (geniş ekranda ortalanır).</summary>
        private const float SutunGenisligi = 1080f;

        /// <summary>Oynatma bitip eşitlemenin kendiliğinden yeniden denendiği aralık, saniye.</summary>
        private const float EsitlemeAraligi = 1f;

        private readonly List<HedefSimgesi> _simgeler = new List<HedefSimgesi>();

        private OyunKoku _koku;
        private BolumDenetleyici _denetleyici;
        private UcusHavuzu _ucuslar;

        private TMP_Text _bolumYazisi;
        private TMP_Text _paraYazisi;
        private TMP_Text _canYazisi;
        private TMP_Text _hamleYazisi;
        private TMP_Text _ekranYazisi;
        private TMP_Text _dolumYazisi;
        private RectTransform _hedefKutusu;
        private RectTransform _dolumKoku;
        private RectTransform _dolumDolgu;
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

        private bool _esitlemeGerekli;
        private float _sonEsitleme;
        private bool _oncekiMesgul;
        private int _sonBakiye = int.MinValue;
        private long _sonCanAnahtari = long.MinValue;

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

        internal string CanMetni => _canYazisi.text;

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
            _sonCanAnahtari = long.MinValue;
            _esitlemeGerekli = false;
            YazilariYenile();
            ParaVeCaniYenile();
        }

        private void Update()
        {
            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            if (oturum == null || _denetleyici.Asama != BolumAsamasi.Oyun)
            {
                return;
            }

            _ucuslar.Ilerlet(Time.deltaTime);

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
            if (!Acik || simge == null || _ucuslar == null || _denetleyici.Asama != BolumAsamasi.Oyun)
            {
                // Uçacak yer yok: sayaç hemen iner.
                Durum.UcusIndi(istek.Value);
                return;
            }

            Vector2 kaynak = _denetleyici.EkranKonumu(istek.Value.Kaynak);
            _ucuslar.Baslat(istek.Value, kaynak, simge.SimgeKoku, simge.Sprite, simge.Renk);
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

            foreach (var simge in _simgeler)
            {
                simge.Yaz(Durum.HedefKalan(simge.Tur), Tema);
            }

            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            bool cokEkran = oturum != null && oturum.EkranSayisi > 1;
            _ekranYazisi.gameObject.SetActive(cokEkran);
            if (cokEkran)
            {
                _ekranYazisi.text = Metinler.Al("oyun.ekran_sayaci", oturum.GecerliEkran, oturum.EkranSayisi);
            }

            bool dolum = oturum != null && oturum.DolumGostergesiAcik;
            _dolumKoku.gameObject.SetActive(dolum);
            if (dolum)
            {
                double kapasite = Durum.DolumKapasitesi > 0 ? Durum.DolumKapasitesi : 1;
                float oran = Mathf.Clamp01((float)(Durum.Dolum / kapasite));
                _dolumDolgu.anchorMax = new Vector2(oran, 1f);
                _dolumYazisi.text = Metinler.Al("oyun.dolum", Durum.Dolum, Durum.DolumKapasitesi);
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

            var simdi = _koku.Simdi;
            var can = oyuncu.Can;
            bool sinirsiz = can.SinirsizAktif(simdi);
            int mevcut = can.Mevcut(simdi);
            var kalan = sinirsiz ? null : can.SonrakiCanaKalan(simdi);
            long anahtar = sinirsiz ? -1L : (mevcut * 1_000_000L) + (kalan.HasValue ? (long)kalan.Value.TotalSeconds : 999_999L);
            if (anahtar == _sonCanAnahtari)
            {
                return;
            }

            _sonCanAnahtari = anahtar;
            string metin = sinirsiz ? Metinler.Al("can.sinirsiz") : Metinler.Al("can.oran", mevcut, can.Azami);
            if (kalan.HasValue)
            {
                metin += Metinler.Al("can.sonraki", (int)kalan.Value.TotalMinutes, kalan.Value.Seconds);
            }

            _canYazisi.text = Metinler.Al("oyun.can", metin);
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
            var tahta = _denetleyici != null && _denetleyici.Oturum != null ? _denetleyici.Oturum.Baglam.Tahta : null;
            foreach (string tur in Durum.Turler)
            {
                SimgeGorseli(tur, tahta, out var sprite, out var renk);
                var simge = HedefSimgesi.Kur(_hedefKutusu, Tema, tur, sprite, renk, MetinAdlari.HedefTuru(tur));
                simge.Yaz(Durum.HedefKalan(tur), Tema);
                _simgeler.Add(simge);
            }
        }

        /// <summary>
        /// Hedefin simgesi (yalnız görsel arama): renk hedefinde taşın görseli; engel ya da katman hedefinde tahtada
        /// o türü taşıyan ilk öğenin görseli. Bulunamazsa sprite'sız düz kare.
        /// </summary>
        private void SimgeGorseli(string tur, Tahta tahta, out Sprite sprite, out Color renk)
        {
            GorselKarsiligi karsilik = null;
            const string renkOneki = "renk:";
            if (tur.StartsWith(renkOneki, System.StringComparison.Ordinal)
                && int.TryParse(tur.Substring(renkOneki.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int renkNo))
            {
                karsilik = GorselKatalogu.Tas(renkNo);
            }
            else if (tahta != null)
            {
                foreach (var konum in tahta.TumKonumlar())
                {
                    var hucre = tahta[konum];
                    if (!hucre.Oynanabilir)
                    {
                        continue;
                    }

                    if (hucre.UstKatman != null && hucre.UstKatman.Tanim.HedefTuru == tur)
                    {
                        karsilik = GorselKatalogu.Katman(hucre.UstKatman.Tanim, hucre.UstKatman.Katman);
                    }
                    else if (hucre.Tas != null && hucre.Tas.Tur == TasTuru.Engel && hucre.Tas.Engel != null && hucre.Tas.Engel.HedefTuru == tur)
                    {
                        karsilik = GorselKatalogu.Engel(hucre.Tas.Engel, Mathf.Max(1, hucre.Tas.Katman));
                    }
                    else if (hucre.AltKatman != null && hucre.AltKatman.Tanim.HedefTuru == tur)
                    {
                        karsilik = GorselKatalogu.Katman(hucre.AltKatman.Tanim, hucre.AltKatman.Katman);
                    }

                    if (karsilik != null)
                    {
                        break;
                    }
                }
            }

            if (karsilik != null && karsilik.Sprite != null)
            {
                sprite = karsilik.Sprite;
                renk = karsilik.Renk;
            }
            else
            {
                sprite = null;
                renk = Tema.PanelKenari;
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

            // Arka plan: dokunmaları tutar (tahtaya geçmesin diye), üstünde tahta görünmez.
            var zemin = UstSerit.gameObject.AddComponent<Image>();
            Tema.Boya(zemin, UiAnahtarlari.Panel, Tema.Panel);
            zemin.raycastTarget = true;
            _serit = zemin;

            var sutun = UiAraclari.Ac("Sutun", UstSerit);
            sutun.anchorMin = new Vector2(0.5f, 0f);
            sutun.anchorMax = new Vector2(0.5f, 1f);
            sutun.sizeDelta = new Vector2(SutunGenisligi - (2f * Tema.KenarBoslugu), 0f);

            float bosluk = Tema.Aralik;

            // 1. satır: bölüm numarası | para | can | çıkış
            const float satir1 = 100f;
            var ust = Satir("BilgiSatiri", sutun, bosluk, satir1);
            var bolumAlani = Alan(ust, 0f, 0.36f);
            bolumAlani.anchorMin = new Vector2(0f, 0.36f);
            _bolumYazisi = Yazi("Bolum", bolumAlani, Tema.BaslikBoyutu * 0.8f, Tema.Metin, TextAlignmentOptions.Left);
            _bolumYazisi.fontStyle = FontStyles.Bold;
            UiSusu.Kenarla(_bolumYazisi, 0.22f);

            // Zorluk rozeti (S1-23): bölüm numarasının altında; normal bölümde gizli.
            var rozet = Alan(ust, 0f, 0.26f);
            rozet.name = "Rozet";
            rozet.anchorMax = new Vector2(0.26f, 0.34f);
            _rozetKoku = rozet;
            _rozetZemini = rozet.gameObject.AddComponent<Image>();
            _rozetZemini.raycastTarget = false;
            _rozetYazisi = Yazi("RozetYazisi", UiAraclari.Ac("Yazi", rozet), Tema.KucukBoyut * 0.7f, Tema.DugmeMetni, TextAlignmentOptions.Center);
            _rozetYazisi.fontStyle = FontStyles.Bold;
            rozet.gameObject.SetActive(false);
            // Para simgesi (ui/simge_para): dosya varsa yazının solunda durur, yoksa yazı alanın tamamını kullanır.
            var paraSimgesi = Tema.Gorsel(UiAnahtarlari.SimgePara);
            float paraSol = 0.36f;
            if (paraSimgesi != null)
            {
                var simge = Alan(ust, 0.36f, 0.41f);
                simge.name = "ParaSimgesi";
                var simgeResmi = simge.gameObject.AddComponent<Image>();
                simgeResmi.sprite = paraSimgesi;
                simgeResmi.preserveAspect = true;
                simgeResmi.raycastTarget = false;
                paraSol = 0.41f;
            }

            _paraYazisi = Yazi("Para", Alan(ust, paraSol, 0.56f), Tema.KucukBoyut, Tema.Vurgu, TextAlignmentOptions.Center);
            UiSusu.Kenarla(_paraYazisi, 0.2f);
            float canSol = 0.57f;
            var kalpSimgesi = Tema.Gorsel(UiAnahtarlari.SimgeKalp);
            if (kalpSimgesi != null)
            {
                var kalp = Alan(ust, 0.57f, 0.62f);
                kalp.name = "CanSimgesi";
                var kalpResmi = kalp.gameObject.AddComponent<Image>();
                kalpResmi.sprite = kalpSimgesi;
                kalpResmi.preserveAspect = true;
                kalpResmi.raycastTarget = false;
                canSol = 0.62f;
            }

            _canYazisi = Yazi("Can", Alan(ust, canSol, 0.80f), Tema.KucukBoyut, Tema.Metin, TextAlignmentOptions.Center);
            _canYazisi.enableAutoSizing = true;
            _canYazisi.fontSizeMin = 18f;
            _canYazisi.fontSizeMax = Tema.KucukBoyut;
            UiSusu.Kenarla(_canYazisi, 0.2f);

            var cikis = UiPrefablari.YapiTasiOrnekle("UiDugme", Alan(ust, 0.82f, 1f));
            cikis.name = "Cikis";
            UiAraclari.Doldur((RectTransform)cikis.transform);
            var cikisYazisi = cikis.GetComponentInChildren<MetinBaglayici>();
            if (cikisYazisi != null)
            {
                cikisYazisi.Anahtar = "oyun.cik";
            }

            _cikisDugmesi = cikis.GetComponent<Button>();
            UiSusu.Boya(_cikisDugmesi, Tema, DugmeTuru.Kirmizi);
            _cikisDugmesi.onClick.AddListener(CikisaBasildi);

            // 2. satır: kalan hamle | hedefler
            const float satir2 = 210f;
            var orta = Satir("SayacSatiri", sutun, bosluk + satir1 + bosluk, satir2);
            var hamleKutusu = Alan(orta, 0f, 0.26f);
            var hamleZemini = hamleKutusu.gameObject.AddComponent<Image>();
            Tema.Boya(hamleZemini, UiAnahtarlari.Panel, Tema.Arkaplan);
            hamleZemini.raycastTarget = false;

            var etiket = Yazi("HamleEtiketi", ParcaAl(hamleKutusu, 0.74f, 1f), Tema.KucukBoyut, Tema.SolukMetin, TextAlignmentOptions.Center);
            etiket.text = Metinler.Al("oyun.hamle_etiketi");
            _hamleYazisi = Yazi("Hamle", ParcaAl(hamleKutusu, 0.2f, 0.78f), Tema.BaslikBoyutu * 1.5f, Tema.Vurgu, TextAlignmentOptions.Center);
            _hamleYazisi.fontStyle = FontStyles.Bold;
            UiSusu.Kenarla(_hamleYazisi, 0.28f);
            UiSusu.Kenarla(etiket, 0.2f);
            _ekranYazisi = Yazi("Ekran", ParcaAl(hamleKutusu, 0f, 0.22f), Tema.KucukBoyut * 0.75f, Tema.SolukMetin, TextAlignmentOptions.Center);

            _hedefKutusu = Alan(orta, 0.29f, 1f);
            var dizilim = _hedefKutusu.gameObject.AddComponent<HorizontalLayoutGroup>();
            dizilim.childAlignment = TextAnchor.MiddleCenter;
            dizilim.spacing = bosluk;
            dizilim.childControlWidth = false;
            dizilim.childControlHeight = false;
            dizilim.childForceExpandWidth = false;
            dizilim.childForceExpandHeight = false;

            // 3. satır: dolum göstergesi (GDD 3.7; açılış bölümünden sonra görünür)
            const float satir3 = 36f;
            _dolumKoku = Satir("Dolum", sutun, bosluk + satir1 + bosluk + satir2 + bosluk, satir3);
            var dolumZemini = _dolumKoku.gameObject.AddComponent<Image>();
            dolumZemini.color = Tema.Arkaplan;
            dolumZemini.raycastTarget = false;
            _dolumDolgu = UiAraclari.Ac("Dolgu", _dolumKoku);
            _dolumDolgu.anchorMax = new Vector2(0f, 1f);
            var dolgu = _dolumDolgu.gameObject.AddComponent<Image>();
            dolgu.color = Tema.Dugme;
            dolgu.raycastTarget = false;
            var dolumYazisi = UiAraclari.Ac("Yazi", _dolumKoku);
            _dolumYazisi = Yazi("Deger", dolumYazisi, Tema.KucukBoyut * 0.7f, Tema.Metin, TextAlignmentOptions.Center);
            UiSusu.Kenarla(_dolumYazisi, 0.2f);
            _dolumKoku.gameObject.SetActive(false);
        }

        private void CikisaBasildi()
        {
            if (CikisKullanilabilir)
            {
                _denetleyici.CikisIste();
            }
        }

        /// <summary>Sütunun üstünden <paramref name="ustten"/> aşağıda, tam genişlikte bir satır.</summary>
        private static RectTransform Satir(string ad, RectTransform sutun, float ustten, float yukseklik)
        {
            var satir = UiAraclari.Ac(ad, sutun);
            satir.anchorMin = new Vector2(0f, 1f);
            satir.anchorMax = new Vector2(1f, 1f);
            satir.pivot = new Vector2(0.5f, 1f);
            satir.sizeDelta = new Vector2(0f, yukseklik);
            satir.anchoredPosition = new Vector2(0f, -ustten);
            return satir;
        }

        /// <summary>Satırın yatayda [sol, sag] oranındaki parçası, satır yüksekliğinde.</summary>
        private static RectTransform Alan(RectTransform satir, float sol, float sag)
        {
            var alan = UiAraclari.Ac("Alan", satir);
            alan.anchorMin = new Vector2(sol, 0f);
            alan.anchorMax = new Vector2(sag, 1f);
            return alan;
        }

        /// <summary>Kutunun dikeyde [alt, ust] oranındaki parçası, tam genişlikte.</summary>
        private static RectTransform ParcaAl(RectTransform kutu, float alt, float ust)
        {
            var parca = UiAraclari.Ac("Parca", kutu);
            parca.anchorMin = new Vector2(0f, alt);
            parca.anchorMax = new Vector2(1f, ust);
            return parca;
        }

        private TMP_Text Yazi(string ad, RectTransform alan, float boyut, Color renk, TextAlignmentOptions hiza)
        {
            alan.name = ad;
            var yazi = alan.gameObject.AddComponent<TextMeshProUGUI>();
            Tema.Yazdir(yazi, boyut, renk);
            yazi.alignment = hiza;
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.overflowMode = TextOverflowModes.Ellipsis;
            yazi.raycastTarget = false;
            return yazi;
        }
    }
}
