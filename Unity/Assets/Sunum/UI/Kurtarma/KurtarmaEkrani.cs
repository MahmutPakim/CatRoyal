using System.Collections.Generic;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Etkiler;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Olaylar;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Kurtarma bölümünün oyun ekranı (GDD 10.2): üstte kralın sıkıştığı canlı sahne, sınırda hedef ve tehlike
    /// göstergesi, altta tahta. Hamle sayacı, araç çubuğu ve para yoktur. Sahnenin iki ölçüsünü besler: tehlike
    /// oturumdan (oynatma sürerken olaylardan), kurtuluş payı ise yerine inen hedef öğelerinden gelir. Kural içermez.
    /// </summary>
    public sealed class KurtarmaEkrani : UiEkrani, ITahtaCercevesi, ITehlikeSahnesi
    {
        /// <summary>Sahnenin en az ve en çok yüksekliği, tuval birimi.</summary>
        private const float EnAzSahne = 740f;
        private const float EnCokSahne = 1180f;

        /// <summary>Uzun ekranda sahneye düşen en az pay.</summary>
        private const float SahnePayi = 0.41f;

        /// <summary>Göstergenin boyu ve sınırın altında kalan kısmı.</summary>
        private const float GostergeBoyu = 176f;
        private const float GostergeAlti = 100f;
        private const float AltBosluk = 26f;

        /// <summary>Bu yakınlıktan sonra ekran kenarı kızarır, kalp sesi duyulur.</summary>
        private const float AlarmEsigi = 0.68f;

        /// <summary>Son gösterisi bu süreden önce dokunarak geçilmez (son hamlenin dokunuşu sayılmasın).</summary>
        private const float AtlamaBeklemesi = 0.7f;

        private OyunKoku _koku;
        private BolumDenetleyici _denetleyici;
        private UcusHavuzu _ucuslar;
        private RectTransform _sahneAlani;
        private RectTransform _cerceve;
        private RectTransform _gosterge;
        private RectTransform _hedefKutusu;
        private TehlikeSeridi _serit;
        private KurtarmaSahnesi _sahne;
        private Image _alarm;
        private Button _cikis;
        private TMP_Text _bolumYazisi;
        private DuyuruKurdelesi _duyuru;
        private ParcaYagmuru _konfeti;
        private HedefSimgesi _simge;
        private GameObject _arkaplan;
        private Image _karartma;
        private int _hedefToplami;
        private float _tehlike;
        private float _kalp;
        private string _girisYazisi;
        private bool _sonBasladi;
        private bool _kazandi;
        private bool _kutlandi;
        private bool _oncekiMesgul;
        private float _alarmGucu, _alarmFazi;
        private float _seslenmeyeKalan;

        /// <summary>Gösterilen hedef sayacı.</summary>
        public GostergeDurumu Durum { get; } = new GostergeDurumu();

        /// <summary>Oynayan sahne; bölüm yokken null.</summary>
        public KurtarmaSahnesi Sahne => _sahne;

        public Button CikisDugmesi => _cikis;

        internal HedefSimgesi Simge => _simge;

        internal UcusHavuzu Ucuslar => _ucuslar;

        /// <summary>Gösterilen tehlike hedefi (olay oynarken olaydan, dururken oturumdan).</summary>
        internal float GosterilenTehlike => _tehlike;

        // ------------------------------------------------------------------ ITahtaCercevesi

        /// <summary>Sahnenin yüksekliği: tahta eni dolduracak boyu alır, kalan yer sahnenindir.</summary>
        internal float SahneYuksekligi
        {
            get
            {
                var tuval = Yonetici != null ? Yonetici.Tuval : null;
                if (tuval == null)
                {
                    return EnAzSahne;
                }

                var y = tuval.Yerlesim;
                float ekran = y.TuvalBoyutu.y;
                float alt = y.GuvenliPiksel.yMin / y.Olcek;
                float tahta = 1105f;
                var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
                if (oturum != null)
                {
                    var t = oturum.Baglam.Tahta;
                    tahta = Mathf.Min(y.TuvalBoyutu.x, 1080f) * (t.SatirSayisi + 0.8f) / (t.SutunSayisi + 0.6f);
                }

                float enAz = Mathf.Max(EnAzSahne, ekran * SahnePayi);
                return Mathf.Clamp(ekran - alt - AltBosluk - GostergeAlti - tahta, enAz, Mathf.Max(enAz, EnCokSahne));
            }
        }

        /// <inheritdoc/>
        public float UstSeritPiksel => Yonetici != null && Yonetici.Tuval != null
            ? (SahneYuksekligi + GostergeAlti) * Yonetici.Tuval.Yerlesim.Olcek
            : 0f;

        /// <inheritdoc/>
        public float AltSeritPiksel
        {
            get
            {
                var tuval = Yonetici != null ? Yonetici.Tuval : null;
                return tuval == null ? 0f : tuval.Yerlesim.GuvenliPiksel.yMin + (AltBosluk * tuval.Yerlesim.Olcek);
            }
        }

        // ------------------------------------------------------------------ ITehlikeSahnesi

        /// <summary>Giriş oynarken ve hedef öğeleri uçarken tehlike bekler.</summary>
        public bool ZamanDursun => _sahne != null && (_sahne.Evre != SahneEvresi.Oyun || Durum.BekleyenUcus > 0);

        /// <inheritdoc/>
        public bool SonuOynat(BolumDurumu durum)
        {
            if (_sahne == null || (durum != BolumDurumu.Kazanildi && durum != BolumDurumu.Kaybedildi))
            {
                return true;
            }

            if (!_sonBasladi)
            {
                if (Durum.BekleyenUcus > 0)
                {
                    // Son anahtar kilidine girmeden kapı açılmaz.
                    return false;
                }

                SonuBaslat(durum == BolumDurumu.Kazanildi);
                return false;
            }

            return _sahne.SonBitti;
        }

        // ------------------------------------------------------------------ Bağlantı ve kurulum

        internal void Bagla(OyunKoku koku)
        {
            if (_denetleyici != null)
            {
                _denetleyici.OlayOynatildi -= OlayiIsle;
            }

            _koku = koku;
            _denetleyici = koku.Denetleyici;
            _denetleyici.OlayOynatildi += OlayiIsle;
        }

        private void OnDestroy()
        {
            if (_denetleyici != null)
            {
                _denetleyici.OlayOynatildi -= OlayiIsle;
            }

            _ucuslar?.Temizle();
            if (_arkaplan != null)
            {
                Destroy(_arkaplan);
            }
        }

        protected override void Olustur()
        {
            // Sahne çentiğin altına da uzanır: güvenli alanın değil, ekranın tepesine yapışır.
            _sahneAlani = UiAraclari.Ac("SahneAlani", transform);
            _sahneAlani.SetAsFirstSibling();
            _sahneAlani.anchorMin = new Vector2(0f, 1f);
            _sahneAlani.anchorMax = Vector2.one;
            _sahneAlani.pivot = new Vector2(0.5f, 1f);
            _sahneAlani.gameObject.AddComponent<Canvas>();
            _sahneAlani.gameObject.AddComponent<RectMask2D>();

            var alarm = UiAraclari.Ac("Alarm", transform);
            alarm.SetSiblingIndex(1);
            alarm.anchorMin = new Vector2(0f, 1f);
            alarm.anchorMax = Vector2.one;
            alarm.pivot = new Vector2(0.5f, 1f);
            _alarm = alarm.gameObject.AddComponent<Image>();
            _alarm.sprite = SunumDokulari.KenarIsigi;
            _alarm.color = Color.clear;
            _alarm.raycastTarget = false;

            _cerceve = UiAraclari.Ac("Cerceve", transform);
            _cerceve.SetSiblingIndex(2);
            _cerceve.anchorMin = new Vector2(0f, 1f);
            _cerceve.anchorMax = Vector2.one;
            _cerceve.pivot = new Vector2(0.5f, 1f);
            GostergeParcalari.SeritParcasi(_cerceve, Tema, "Kenar", UiAnahtarlari.GostergeKenar, 100f, ustte: true).rectTransform.name = "Kenar";

            _konfeti = ParcaYagmuru.KonfetiKur(Icerik);
            GostergeyiKur();

            var cikisAlani = UiAraclari.Ac("CikisAlani", Icerik);
            cikisAlani.anchorMin = cikisAlani.anchorMax = cikisAlani.pivot = Vector2.one;
            cikisAlani.sizeDelta = new Vector2(94f, 94f);
            cikisAlani.anchoredPosition = new Vector2(-28f, -14f);
            _cikis = UiSusu.YuvarlakDugme(cikisAlani, Tema, UiAnahtarlari.SimgeKapat, "X", CikisaBasildi);
            _cikis.name = "Cikis";
            UiSusu.Sonmesin(_cikis);

            var bolumAlani = UiAraclari.Ac("BolumAlani", Icerik);
            bolumAlani.anchorMin = bolumAlani.anchorMax = bolumAlani.pivot = new Vector2(0f, 1f);
            bolumAlani.sizeDelta = new Vector2(250f, 74f);
            bolumAlani.anchoredPosition = new Vector2(26f, -22f);
            var hap = bolumAlani.gameObject.AddComponent<Image>();
            Tema.Boya(hap, UiAnahtarlari.CubukYuva, Tema.Panel);
            hap.raycastTarget = false;
            _bolumYazisi = GostergeParcalari.Yazi(Tema, "Bolum", UiAraclari.Ac("Bolum", bolumAlani), Tema.GovdeBoyutu, Tema.Metin);
            UiSusu.Kenarla(_bolumYazisi, 0.22f);

            _duyuru = DuyuruKurdelesi.Kur(Icerik, Tema, 0.86f);
            _ucuslar = new UcusHavuzu(Yonetici.Katman(UiKatmani.Ucan), UcusIndi) { Buyutme = 1.35f };
        }

        /// <summary>Sınıra oturan plaket: solda hedef ve kalan adedi, sağda tehlikenin krala uzaklığı.</summary>
        private void GostergeyiKur()
        {
            _gosterge = UiAraclari.Ac("Gosterge", transform);
            _gosterge.SetSiblingIndex(3);
            _gosterge.anchorMin = _gosterge.anchorMax = new Vector2(0.5f, 1f);
            _gosterge.sizeDelta = new Vector2(1048f, GostergeBoyu);
            var zemin = _gosterge.gameObject.AddComponent<Image>();
            Tema.Boya(zemin, UiAnahtarlari.Plaket, Tema.Panel);
            zemin.raycastTarget = false;

            _hedefKutusu = UiAraclari.Ac("Hedef", _gosterge);
            _hedefKutusu.anchorMin = new Vector2(0f, 0f);
            _hedefKutusu.anchorMax = new Vector2(0f, 1f);
            _hedefKutusu.pivot = new Vector2(0f, 0.5f);
            _hedefKutusu.sizeDelta = new Vector2(HedefSimgesi.Genislik, 0f);
            _hedefKutusu.anchoredPosition = new Vector2(52f, 0f);

            var ayrac = UiAraclari.Ac("Ayrac", _gosterge);
            ayrac.anchorMin = new Vector2(0f, 0.2f);
            ayrac.anchorMax = new Vector2(0f, 0.8f);
            ayrac.sizeDelta = new Vector2(4f, 0f);
            ayrac.anchoredPosition = new Vector2(228f, 0f);
            var cizgi = ayrac.gameObject.AddComponent<Image>();
            cizgi.color = new Color(1f, 0.85f, 0.45f, 0.35f);
            cizgi.raycastTarget = false;

            var serit = UiAraclari.Ac("TehlikeSeridi", _gosterge);
            serit.offsetMin = new Vector2(264f, 0f);
            serit.offsetMax = new Vector2(-40f, 0f);
            _serit = TehlikeSeridi.Kur(serit, Tema);
        }

        protected override void Gosterildi()
        {
            Sesler.MuzikCal();
            var kamera = _denetleyici != null ? _denetleyici.Kamera : null;
            if (_arkaplan == null && kamera != null)
            {
                _arkaplan = UiSusu.KameraArkaPlani(kamera, Tema, 0.6f, out _karartma);
            }

            if (_arkaplan != null)
            {
                _arkaplan.SetActive(true);
            }

            BolumuKur();
        }

        protected override void Gizlendi()
        {
            _ucuslar?.Temizle();
            _duyuru?.Gizle();
            _konfeti?.Temizle();
            Durum.UcuslariUnut();
            Sesler.DonguDur();
            SahneyiKaldir();
            if (_arkaplan != null)
            {
                _arkaplan.SetActive(false);
            }
        }

        private void SahneyiKaldir()
        {
            if (_sahne != null)
            {
                _sahne.KralSeslendi -= KralSeslendi;
                Destroy(_sahne.gameObject);
                _sahne = null;
            }
        }

        // ------------------------------------------------------------------ Bölüm

        /// <summary>Ekranı oynanan bölüme göre baştan kurar; önceki denemeden hiçbir şey kalmaz.</summary>
        public void BolumuKur()
        {
            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            if (oturum?.Tehlike == null || _ucuslar == null)
            {
                return;
            }

            _ucuslar.Temizle();
            _ucuslar.UcusSuresi = (float)_koku.Veri.Parametreler.Sayi(Zamanlama.SunumParametreAdlari.HedefUcusSuresi);
            var hedefler = new List<KeyValuePair<string, int>>();
            _hedefToplami = 0;
            foreach (string tur in oturum.Hedefler.Turler)
            {
                int kalan = oturum.Hedefler.Kalan(tur);
                hedefler.Add(new KeyValuePair<string, int>(tur, kalan));
                _hedefToplami += kalan;
            }

            Durum.Kur(0, 0, 0, hedefler);
            _tehlike = (float)oturum.Tehlike.Deger;
            _sonBasladi = false;
            _kazandi = false;
            _kutlandi = false;
            _alarmGucu = _alarmFazi = 0f;
            _kalp = 0f;
            _seslenmeyeKalan = 0f;
            _konfeti.Temizle();
            _duyuru.Gizle();
            _bolumYazisi.text = _denetleyici.Tanim != null ? Metinler.Al("bolum.baslik", _denetleyici.Tanim.Numara) : string.Empty;

            SahneyiKaldir();
            _sahne = KurtarmaSahnesi.Kur(_sahneAlani, Tema, oturum.Tehlike.Tanim.Sahne);
            _sahne.KralSeslendi += KralSeslendi;
            if (_karartma != null)
            {
                _karartma.color = _sahne.ZeminRengi;
            }

            HedefSimgesiniKur();
            _serit.SimgeyiAyarla(_sahne.TehlikeSimgesi);
            YazilariYenile();
            Yerlestir();

            bool tekrar = _koku.Oyuncu.Zorluk.DenemeSayaci(_denetleyici.Tanim.Numara) > 0;
            _sahne.GirisiBaslat(tekrar);
            _girisYazisi = tekrar ? "kurtarma.tekrar" : "kurtarma.basla";
            _serit.Ciz(_sahne.D, 0f);
        }

        private float DuyuruYeri => Mathf.Max((SahneYuksekligi * 0.165f) - UstBosluk, 120f); // Kurdele çentiğin altında kalmaz.

        /// <summary>Güvenli alanın ekranın tepesinden uzaklığı, tuval birimi.</summary>
        private float UstBosluk
        {
            get
            {
                var y = Yonetici.Tuval.Yerlesim;
                return (y.Ekran.y - y.GuvenliPiksel.yMax) / y.Olcek;
            }
        }

        private void HedefSimgesiniKur()
        {
            for (int i = _hedefKutusu.childCount - 1; i >= 0; i--)
            {
                Destroy(_hedefKutusu.GetChild(i).gameObject);
            }

            _simge = null;
            foreach (string tur in Durum.Turler)
            {
                _simge = HedefGorseli.Kur(_hedefKutusu, Tema, _denetleyici.Bolum, _denetleyici.Oturum.GecerliEkran, tur);
                _simge.Yaz(Durum.HedefKalan(tur), Tema);
                _sahne.HedefiGoster(_simge.Sprite, _simge.Renk);
                break;
            }
        }

        private void Yerlestir()
        {
            float boy = SahneYuksekligi;
            float en = Kok.rect.width;
            var alan = new Vector2(0f, boy);
            if (_sahneAlani.sizeDelta != alan)
            {
                _sahneAlani.sizeDelta = alan;
                _alarm.rectTransform.sizeDelta = alan;
                _cerceve.sizeDelta = new Vector2(0f, boy);
                var kenar = (RectTransform)_cerceve.Find("Kenar");
                kenar.anchorMin = new Vector2(0f, 0f);
                kenar.anchorMax = new Vector2(1f, 0f);
                kenar.pivot = new Vector2(0.5f, 0f);
                kenar.sizeDelta = new Vector2(16f, 360f);
                kenar.anchoredPosition = new Vector2(0f, -8f);
                _gosterge.anchoredPosition = new Vector2(0f, -boy - GostergeAlti + (GostergeBoyu * 0.5f));
            }

            if (_sahne != null)
            {
                // Kısa ekranda sahne biraz uzaktan görünür: yukarıdan gelen tehlike kadraja sığar.
                float yakin = Mathf.Clamp(boy / 860f, 0.84f, 1f);
                float olcek = Mathf.Max(yakin, Mathf.Max((en + 30f) / KurtarmaSahnesi.En, (boy + 14f) / KurtarmaSahnesi.Boy));
                _sahne.transform.localScale = new Vector3(olcek, olcek, 1f);
                _sahne.GorunenBoy = boy / olcek;
            }
        }

        private void Update()
        {
            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            if (oturum?.Tehlike == null || _denetleyici.Asama != BolumAsamasi.Oyun || _sahne == null)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            Yerlestir();
            _ucuslar.Ilerlet(dt);
            bool mesgul = _denetleyici.Mesgul;
            if (!mesgul && Durum.BekleyenUcus == 0 && !_sonBasladi)
            {
                // Oynatma durdu: gösterilen değerler oturumla eşitlenir.
                _tehlike = (float)oturum.Tehlike.Deger;
                if (_oncekiMesgul || Durum.HedeflerYenilenecek)
                {
                    Durum.Esitle(0, 0, oturum.Hedefler.Turler, oturum.Hedefler.Kalan);
                }
            }

            _oncekiMesgul = mesgul || Durum.BekleyenUcus > 0;
            if (Durum.Degisti)
            {
                YazilariYenile();
            }

            if (_girisYazisi != null && _sahne.EvreZamani >= 0f)
            {
                _duyuru.Goster(Metinler.Al(_girisYazisi), _sahne.GirisSuresi * 0.45f, DuyuruYeri);
                _girisYazisi = null;
                Sesler.Cal("kurtarma_basla", 1f, 0.8f);
            }

            if (!_sonBasladi && oturum.Durum == BolumDurumu.Kazanildi && Durum.BekleyenUcus == 0 && KalanHedef == 0)
            {
                // Son öğe de indi: kral hemen kurtulur, zincirleme patlamaların durulmasını beklemez.
                SonuBaslat(true);
            }

            DokunmayiIsle();
            _sahne.TehlikeyiAyarla(_tehlike);
            _sahne.Guncelle(dt);
            Kutla();
            var ortam = _sahne.OrtamSesi;
            if (ortam.ad != null)
            {
                Sesler.DonguCal(ortam.ad, ortam.hacim, ortam.perde);
            }

            _serit.Ciz(_kazandi ? Mathf.Lerp(_sahne.D, 0f, Mathf.Clamp01(_sahne.EvreZamani)) : _sahne.D, dt);
            AlarmiOynat(dt);
            _cikis.interactable = CikisKullanilabilir;
        }

        /// <summary>Dokunma girişi kısaltır (hamle yine yapılır); sonda gösteriyi atlar.</summary>
        private void DokunmayiIsle()
        {
            var isaretci = Pointer.current;
            if (isaretci == null || !isaretci.press.wasPressedThisFrame || (Yonetici != null && Yonetici.PencereAcik))
            {
                return;
            }

            if (_sahne.Evre == SahneEvresi.Giris && _sahne.EvreZamani > 0.25f)
            {
                GirisiBitir();
            }
            else if (_sonBasladi && !_denetleyici.Mesgul && _sahne.EvreZamani > AtlamaBeklemesi)
            {
                _sahne.SonuAtla();
            }
        }

        private void GirisiBitir()
        {
            _sahne.GirisiBitir();
            _duyuru.Gizle();
        }

        private void AlarmiOynat(float dt)
        {
            bool alarm = _sahne.Evre == SahneEvresi.Oyun && _sahne.D > AlarmEsigi;
            float hedef = alarm ? Mathf.InverseLerp(AlarmEsigi, 1f, _sahne.D) : 0f;
            _alarmGucu = Mathf.MoveTowards(_alarmGucu, hedef, dt * 1.6f);

            // Hız değişirken evre biriktirilir; saatle çarpılsaydı ışık titreşirdi.
            _alarmFazi += dt * Mathf.Lerp(6f, 11f, _alarmGucu);
            float atis = 0.5f + (0.5f * Mathf.Sin(_alarmFazi));
            _alarm.color = new Color(1f, 0.10f, 0.12f, _alarmGucu * (0.22f + (0.34f * atis)));

            if (alarm)
            {
                _kalp -= dt;
                if (_kalp <= 0f)
                {
                    _kalp = Mathf.Lerp(0.95f, 0.48f, hedef);
                    Sesler.Cal("kalp", 1f, 0.55f + (0.4f * hedef));
                }
            }
            else
            {
                _kalp = 0f;
            }

            _seslenmeyeKalan -= dt;
        }

        // ------------------------------------------------------------------ Olaylar

        /// <summary>Tahtada oynatılan olay: geri itme, hedef uçuşu ve kralın tepkisi olayın kendi anında başlar.</summary>
        public void OlayiIsle(Olay olay)
        {
            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            if (_sahne == null || oturum?.Tehlike == null || !Acik || _sonBasladi)
            {
                return;
            }

            var tanim = oturum.Tehlike.Tanim;
            switch (olay)
            {
                case GrupPatladi _:
                    GirisiBitir();
                    GeriIt(tanim.GeriEslesme, 0.5f);
                    break;
                case KombinasyonCalisti _:
                    GirisiBitir();
                    GeriIt(1 - ((1 - tanim.GeriOzel) * (1 - tanim.GeriOzel)), 1f);
                    _sahne.Kral?.Tepki(KralHali.Korku, 0.5f, KralHali.Sevinc, 1.2f);
                    break;
                case OzelTasEtkinlesti e when e.Tetik != Tetik.Kombinasyon:
                    GirisiBitir();
                    GeriIt(tanim.GeriOzel, 1f);
                    break;
                case RenkKuresiTetiklendi _:
                    GirisiBitir();
                    GeriIt(tanim.GeriOzel, 1f);
                    break;
                case OzelTasDogdu _:
                    _sahne.Kral?.Tepki(KralHali.Sevinc, 0.9f);
                    break;
                case TehlikeGeriledi g:
                    _tehlike = (float)g.Deger;
                    break;
                case GecersizHamle _:
                case ImkansizHamle _:
                    _sahne.Kral?.HayirDe();
                    break;
            }

            var istek = Durum.OlayiIsle(olay);
            if (istek.HasValue)
            {
                HedefiUcur(istek.Value);
            }
        }

        /// <summary>Çekirdekteki pay kuralının (GDD 10.2.11) resmi: her patlama kendi anında geri iter.</summary>
        private void GeriIt(double pay, float guc)
        {
            _tehlike *= (float)(1 - pay);
            _sahne.Itil(guc);
            _serit.Itildi(guc);
        }

        private void HedefiUcur(UcusIstegi istek)
        {
            var hedef = _sahne.UcusHedefi;
            if (hedef == null || _denetleyici.Asama != BolumAsamasi.Oyun || !_denetleyici.TahtaAcik)
            {
                Durum.UcusIndi(istek);
                return;
            }

            var gorsel = _sahne.UcanGorsel;
            _ucuslar.Baslat(
                istek, _denetleyici.EkranKonumu(istek.Kaynak), hedef,
                gorsel != null ? gorsel : _simge != null ? _simge.Sprite : null,
                gorsel != null || _simge == null ? Color.white : _simge.Renk);
        }

        private void UcusIndi(UcusIstegi istek)
        {
            Durum.UcusIndi(istek);
            if (_sahne != null)
            {
                _sahne.HedefIndi();
            }

            if (_simge != null)
            {
                _simge.Vurgula();
            }

            if (Durum.Degisti)
            {
                YazilariYenile();
            }
        }

        /// <summary>Göstergede daha yerine inmemiş hedef sayısı.</summary>
        private int KalanHedef
        {
            get
            {
                int kalan = 0;
                foreach (string tur in Durum.Turler)
                {
                    kalan += Durum.HedefKalan(tur);
                }

                return kalan;
            }
        }

        private void YazilariYenile()
        {
            Durum.Degisti = false;
            int kalan = KalanHedef;
            if (_simge != null)
            {
                _simge.Yaz(kalan, Tema);
            }

            if (_sahne != null && _hedefToplami > 0)
            {
                _sahne.KurtulusuAyarla(1f - ((float)kalan / _hedefToplami));
            }
        }

        private void SonuBaslat(bool kazandi)
        {
            _sonBasladi = true;
            _kazandi = kazandi;
            _duyuru.Gizle();
            if (kazandi)
            {
                // Bütün öğeler indi; gösterge sıfırı gösterir.
                var oturum = _denetleyici.Oturum;
                Durum.Esitle(0, 0, oturum.Hedefler.Turler, oturum.Hedefler.Kalan);
                YazilariYenile();
            }

            _kutlandi = !kazandi;
            _sahne.SonuBaslat(kazandi);
        }

        /// <summary>Kral gerçekten kurtulduğu an: kurdele, konfeti ve kutlama sesi.</summary>
        private void Kutla()
        {
            if (_kutlandi || !_sonBasladi || _sahne.EvreZamani < _sahne.KurtulmaAni)
            {
                return;
            }

            _kutlandi = true;
            if (_sahne.SonBitti)
            {
                return; // Oyuncu gösteriyi atladı; sonuç ekranı kendi kutlamasını yapar.
            }

            _duyuru.Goster(Metinler.Al("kurtarma.kurtuldu"), 1.6f, DuyuruYeri);
            _konfeti.Patlat();
            Sesler.Cal(Sesler.Kazanma, 1f, 0.8f);
        }

        // ------------------------------------------------------------------ Kralın sesi

        private void KralSeslendi(KralHali hal)
        {
            string ses;
            switch (hal)
            {
                case KralHali.Imdat: ses = "kral_imdat"; break;
                case KralHali.Korku:
                case KralHali.Panik: ses = "kral_korku"; break;
                case KralHali.Sevinc:
                case KralHali.Tesekkur: ses = "kral_mutlu"; break;
                case KralHali.Uzgun: ses = "kral_uzgun"; break;
                default: return;
            }

            bool son = _sonBasladi;
            if (!son && _seslenmeyeKalan > 0f)
            {
                return;
            }

            _seslenmeyeKalan = 3.2f;
            Sesler.Cal(ses, Random.Range(0.96f, 1.05f), son ? 0.8f : 0.55f);
        }

        // ------------------------------------------------------------------ Çıkış

        private bool CikisKullanilabilir =>
            _denetleyici != null
            && _denetleyici.Oturum != null
            && _denetleyici.Oturum.Durum == BolumDurumu.Oynaniyor
            && !_denetleyici.Mesgul
            && !_denetleyici.CikisOnayiAcik;

        private void CikisaBasildi()
        {
            if (CikisKullanilabilir)
            {
                _denetleyici.CikisIste();
            }
        }

        public override bool GeriIstendi()
        {
            if (!CikisKullanilabilir)
            {
                return false;
            }

            _denetleyici.CikisIste();
            return true;
        }
    }
}
