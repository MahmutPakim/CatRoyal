using System.Collections.Generic;
using System.Globalization;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.MiniOyun
{
    /// <summary>
    /// Fırlat-birleştir mini oyununun göstergesi (S1-25; GDD 10.8.3–10.8.5). Oyun göstergesiyle aynı parçalardan kurulur
    /// (<see cref="GostergeParcalari"/>): solda sonraki nesne, ortada siparişler ve gizli nesneler, sağda atış sayısı,
    /// altta otomatik atışa kalan süre. Üretilen nesne masadan siparişine uçar; sayaç uçuş inince düşer. Oyun bitince
    /// <see cref="MiniOyunSonucPenceresi"/> açılır. Durumu sahneden (<see cref="FirlatBirlestirSahnesi.Oyun"/>) okur;
    /// kural içermez, çıkışı sahneye iletir. Arka planı saydamdır: masa altta görünür.
    /// </summary>
    public sealed class MiniOyunEkrani : UiEkrani
    {
        /// <summary>Üst şeridin yüksekliği, tuval birimi (güvenli alanın üstünden).</summary>
        public const float UstSeritYuksekligi = OyunGostergesiEkrani.UstSeritYuksekligi;

        /// <summary>Gizli nesneler plakette bu türle durur.</summary>
        internal const string GizliTuru = "gizli";

        private const float VurguSuresi = 0.28f;

        private readonly List<HedefSimgesi> _simgeler = new List<HedefSimgesi>();

        private FirlatBirlestirSahnesi _sahne;
        private GameObject _arkaplan;
        private RectTransform _siparisKutusu;
        private Image _sonrakiResmi;
        private int _gosterilenSonraki;
        private float _sonrakiVurgusu;
        private TMP_Text _atisYazisi;
        private int _gosterilenAtis = -1;
        private float _atisVurgusu;
        private RectTransform _otomatikKoku;
        private RectTransform _otomatikDolgu;
        private TMP_Text _otomatikYazisi;
        private Button _cikis;
        private UcusHavuzu _ucuslar;
        private DuyuruKurdelesi _duyuru;
        private ParcaYagmuru _konfeti;
        private bool _kutlandi;
        private MiniOyunSonucPenceresi _sonucPenceresi;

        /// <summary>Bağlı masa; yoksa null.</summary>
        public FirlatBirlestirSahnesi Sahne => _sahne;

        public Button CikisDugmesi => _cikis;

        /// <summary>Açık sonuç penceresi; yoksa null.</summary>
        public MiniOyunSonucPenceresi SonucPenceresi => _sonucPenceresi != null && _sonucPenceresi.Acik ? _sonucPenceresi : null;

        /// <summary>Plaketteki simgeler: siparişler, varsa en sonda gizli nesneler.</summary>
        internal IReadOnlyList<HedefSimgesi> Simgeler => _simgeler;

        internal string AtisMetni => _atisYazisi.text;

        /// <summary>Soldaki madalyonda gösterilen nesnenin seviyesi.</summary>
        internal int GosterilenSonraki => _gosterilenSonraki;

        internal bool OtomatikGorunur => _otomatikKoku.gameObject.activeSelf;

        internal UcusHavuzu Ucuslar => _ucuslar;

        /// <summary>Üst şeridin ekrandaki yüksekliği (piksel, çentik dahil); masa bunun altına sığar.</summary>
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

        internal static string SiparisTuru(int seviye) => "siparis:" + seviye.ToString(CultureInfo.InvariantCulture);

        /// <summary>Masaya bağlanır; masa göstergenin şeridini ve dokunma tutmasını buradan okur.</summary>
        internal void Bagla(FirlatBirlestirSahnesi sahne)
        {
            if (_sahne != null)
            {
                _sahne.Birlesti -= NesneBirlesti;
                _sahne.GizliAcildi -= GizliAcildi;
            }

            _sahne = sahne;
            _sonucPenceresi = null;
            _kutlandi = false;
            _ucuslar?.Temizle();
            if (sahne != null)
            {
                sahne.UstSeritPiksel = () => UstSeritPiksel;
                sahne.ArayuzTutuyor = ekran => Yonetici != null && (Yonetici.PencereAcik || Yonetici.IsaretciArayuzUstunde(ekran));
                sahne.Birlesti += NesneBirlesti;
                sahne.GizliAcildi += GizliAcildi;
                SimgeleriKur(sahne.Oyun);
                _gosterilenSonraki = 0;
                _gosterilenAtis = -1;
                _konfeti?.Temizle();
                _duyuru?.Goster(Metinler.Al("minioyun.duyuru"), 1.1f);
            }

            // Masanın arkasında saray: kameranın en arkasına çizilen ayrı tuval.
            if (sahne != null && _arkaplan == null && Camera.main != null)
            {
                _arkaplan = UiSusu.KameraArkaPlani(Camera.main, Tema, 0.5f, out _);
            }

            if (_arkaplan != null)
            {
                _arkaplan.SetActive(sahne != null);
            }

            Yenile();
        }

        protected override void Olustur()
        {
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var serit = UiAraclari.Ac("UstSerit", Icerik);
            serit.anchorMin = new Vector2(0f, 1f);
            serit.anchorMax = new Vector2(1f, 1f);
            serit.pivot = new Vector2(0.5f, 1f);
            serit.sizeDelta = new Vector2(0f, UstSeritYuksekligi);
            serit.anchoredPosition = Vector2.zero;
            var sutun = GostergeParcalari.UstSerit(serit, Tema, out _);

            GostergeParcalari.SeritBasligi(Tema, GostergeParcalari.Kutu(sutun, "Baslik", 200f, 14f, 680f, 82f)).text = Metinler.Al("minioyun.baslik");
            _cikis = UiSusu.YuvarlakDugme(
                GostergeParcalari.Kutu(sutun, "CikisAlani", 948f, 8f, 94f, 94f), Tema, UiAnahtarlari.SimgeKapat, "X", Cik);
            _cikis.name = "Cik";

            GostergeParcalari.Plaket(sutun, Tema, "SiparisPlaketi", Metinler.Al("minioyun.siparis"), out _siparisKutusu);

            // Solda sonraki nesne: şimdiki, masanın üstünde nişanla birlikte durur.
            var sonraki = GostergeParcalari.Madalyon(sutun, Tema, "SonrakiMadalyonu", sagda: false);
            GostergeParcalari.MadalyonEtiketi(sonraki, Tema, "SonrakiEtiketi", Metinler.Al("minioyun.sonraki"));
            var sonrakiAlani = UiAraclari.Ac("Sonraki", sonraki.transform);
            sonrakiAlani.anchorMin = sonrakiAlani.anchorMax = new Vector2(0.5f, 0.41f);
            sonrakiAlani.sizeDelta = new Vector2(134f, 134f);
            _sonrakiResmi = sonrakiAlani.gameObject.AddComponent<Image>();
            _sonrakiResmi.preserveAspect = true;
            _sonrakiResmi.raycastTarget = false;

            var atis = GostergeParcalari.Madalyon(sutun, Tema, "AtisMadalyonu", sagda: true);
            GostergeParcalari.MadalyonEtiketi(atis, Tema, "AtisEtiketi", Metinler.Al("minioyun.atis_etiketi"));
            _atisYazisi = GostergeParcalari.MadalyonSayisi(atis, Tema, "Atis");
            _atisYazisi.color = Color.white;

            _otomatikKoku = GostergeParcalari.Cubuk(sutun, Tema, "Otomatik", 0f, out _otomatikDolgu, out _otomatikYazisi);

            _konfeti = ParcaYagmuru.KonfetiKur(Icerik);
            _duyuru = DuyuruKurdelesi.Kur(Icerik, Tema);
            _ucuslar = new UcusHavuzu(Yonetici.Katman(UiKatmani.Ucan), UcusIndi, 4);
        }

        protected override void Gosterildi() => Yenile();

        protected override void Gizlendi()
        {
            _ucuslar?.Temizle();
            _duyuru?.Gizle();
            _konfeti?.Temizle();
            if (_arkaplan != null)
            {
                _arkaplan.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_sahne != null)
            {
                _sahne.Birlesti -= NesneBirlesti;
                _sahne.GizliAcildi -= GizliAcildi;
            }

            _ucuslar?.Temizle();
            if (_arkaplan != null)
            {
                Destroy(_arkaplan);
            }
        }

        public override bool GeriIstendi()
        {
            // Geri tuşu çıkış düğmesiyle aynıdır (sonuç penceresi açıksa o işler).
            Cik();
            return true;
        }

        private void Cik()
        {
            if (_sahne != null)
            {
                _sahne.Kapat();
            }
        }

        // ------------------------------------------------------------------ Siparişler

        private void SimgeleriKur(FirlatBirlestirOyunu oyun)
        {
            foreach (var simge in _simgeler)
            {
                simge.gameObject.SetActive(false);
                Destroy(simge.gameObject);
            }

            _simgeler.Clear();
            if (oyun == null || _siparisKutusu == null)
            {
                return;
            }

            foreach (var siparis in oyun.Siparisler)
            {
                SimgeEkle(SiparisTuru(siparis.Seviye), GorselKatalogu.MiniOyunNesnesi(siparis.Seviye));
            }

            if (oyun.KalanGizli > 0)
            {
                SimgeEkle(GizliTuru, GorselKatalogu.MiniOyunGizli());
            }

            // Çok sipariş plaketten taşmasın: hepsi birlikte küçülür.
            const float Yer = GostergeParcalari.PlaketSagi - GostergeParcalari.PlaketSolu - 56f;
            float olcek = Mathf.Min(1f, Yer / Mathf.Max(1f, _simgeler.Count * (HedefSimgesi.Genislik + 6f)));
            _siparisKutusu.localScale = new Vector3(olcek, olcek, 1f);
        }

        private void SimgeEkle(string tur, GorselKarsiligi gorsel)
        {
            var simge = HedefSimgesi.Kur(_siparisKutusu, Tema, tur, gorsel.Sprite, gorsel.Renk, null, rakamli: true);
            simge.Yaz(Kalan(tur), Tema);
            _simgeler.Add(simge);
        }

        /// <summary>Türün çekirdekteki kalan adedi.</summary>
        private int Kalan(string tur)
        {
            var oyun = _sahne != null ? _sahne.Oyun : null;
            if (oyun == null)
            {
                return 0;
            }

            if (tur == GizliTuru)
            {
                return oyun.KalanGizli;
            }

            foreach (var siparis in oyun.Siparisler)
            {
                if (SiparisTuru(siparis.Seviye) == tur)
                {
                    return Mathf.Max(0, siparis.Istenen - siparis.Uretilen);
                }
            }

            return 0;
        }

        private HedefSimgesi Simge(string tur)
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

        private void NesneBirlesti(int seviye, Vector3 konum) => Ucur(SiparisTuru(seviye), konum);

        private void GizliAcildi(Vector3 konum) => Ucur(GizliTuru, konum);

        /// <summary>Kazanılan öğeyi masadaki yerinden simgesine uçurur; tamamlanmış siparişe uçuş olmaz.</summary>
        private void Ucur(string tur, Vector3 konum)
        {
            var simge = Simge(tur);
            var kamera = Camera.main;
            if (simge == null || simge.GosterilenSayi == 0 || !Acik || kamera == null)
            {
                return;
            }

            var istek = new UcusIstegi(tur, Kalan(tur), default);
            _ucuslar.Baslat(istek, kamera.WorldToScreenPoint(konum), simge.SimgeKoku, simge.Sprite, simge.Renk);
        }

        private void UcusIndi(UcusIstegi istek)
        {
            var simge = Simge(istek.Tur);
            if (simge == null)
            {
                return;
            }

            simge.Yaz(Mathf.Min(istek.Kalan, simge.GosterilenSayi), Tema);
            simge.Vurgula();
            Sesler.Cal(Sesler.Toplama, istek.Kalan == 0 ? 1.25f : 1f, 0.7f);
        }

        // ------------------------------------------------------------------ Yenileme

        private void Update()
        {
            _ucuslar?.Ilerlet(Time.deltaTime);
            Yenile();
        }

        private void Yenile()
        {
            var oyun = _sahne != null ? _sahne.Oyun : null;
            if (oyun == null || _atisYazisi == null)
            {
                return;
            }

            if (_ucuslar.UcanSayisi == 0)
            {
                foreach (var simge in _simgeler)
                {
                    simge.Yaz(Kalan(simge.Tur), Tema);
                }
            }

            AtisiYenile(oyun.AtisSayisi);
            SonrakiniYenile(oyun.SonrakiSeviye);

            bool suruyor = oyun.Durum == MiniOyunDurumu.Oynaniyor;
            ArayuzYapisi.Goster(_otomatikKoku, suruyor);
            ArayuzYapisi.Goster(_cikis, suruyor);
            if (suruyor)
            {
                float kalan = (float)oyun.OtomatikAtisaKalan;
                GostergeParcalari.CubukDoldur(_otomatikDolgu, kalan / Mathf.Max(0.01f, _sahne.OtomatikAtisSuresi));
                ArayuzYapisi.Metin(_otomatikYazisi, Metinler.Al("minioyun.otomatik", Mathf.CeilToInt(kalan)));
                return;
            }

            if (oyun.Durum == MiniOyunDurumu.Kazanildi && !_kutlandi)
            {
                _kutlandi = true;
                _konfeti.Patlat();
            }

            // GDD 10.8.5: mini oyunun kendi kazanma/kaybetme penceresi; son sipariş yerine inince bir kez açılır.
            if (_sonucPenceresi == null && Yonetici != null && _ucuslar.UcanSayisi == 0)
            {
                var sahne = _sahne;
                _sonucPenceresi = Yonetici.PencereAc<MiniOyunSonucPenceresi>(p => p.Hazirla(sahne));
            }
        }

        private void AtisiYenile(int atis)
        {
            if (atis != _gosterilenAtis)
            {
                _atisVurgusu = _gosterilenAtis >= 0 ? 1f : 0f;
                _gosterilenAtis = atis;
                _atisYazisi.text = atis.ToString(CultureInfo.InvariantCulture);
            }

            _atisVurgusu = Mathf.MoveTowards(_atisVurgusu, 0f, Time.deltaTime / VurguSuresi);
            float olcek = 1f + (0.3f * Mathf.Sin(_atisVurgusu * Mathf.PI));
            _atisYazisi.transform.localScale = new Vector3(olcek, olcek, 1f);
        }

        /// <summary>Sonraki nesne değişince madalyonda küçükten büyüyerek belirir.</summary>
        private void SonrakiniYenile(int seviye)
        {
            if (seviye != _gosterilenSonraki)
            {
                _sonrakiVurgusu = _gosterilenSonraki > 0 ? 1f : 0f;
                _gosterilenSonraki = seviye;
                var gorsel = GorselKatalogu.MiniOyunNesnesi(seviye);
                _sonrakiResmi.sprite = gorsel.Sprite;
                _sonrakiResmi.color = gorsel.Renk;
            }

            _sonrakiVurgusu = Mathf.MoveTowards(_sonrakiVurgusu, 0f, Time.deltaTime / VurguSuresi);
            float t = 1f - _sonrakiVurgusu;
            float olcek = Mathf.Lerp(0.4f, 1f, t) + (0.18f * Mathf.Sin(t * Mathf.PI));
            _sonrakiResmi.transform.localScale = new Vector3(olcek, olcek, 1f);
        }
    }
}
