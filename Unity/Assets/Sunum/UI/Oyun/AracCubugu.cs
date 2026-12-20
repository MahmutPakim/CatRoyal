using System.Collections.Generic;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Oyun
{
    /// <summary>
    /// Oyun içi araç çubuğu (S1-19, GDD 3.9.4, 9.3.4, 9.3.5): dört araç için adet, kilit, fiyat ve seçili durum;
    /// araç seçiliyken "bir hücreye dokun" yönlendirmesi. Kural içermez: durumu oyuncudan ve denetleyiciden okur
    /// (<see cref="AracDurumu"/>), isteklerini denetleyiciye iletir (<see cref="BolumDenetleyici.AracSec"/>,
    /// <see cref="BolumDenetleyici.AraciHemenKullan"/>, <see cref="BolumDenetleyici.AracSatinAl"/>). Seçilemeyen hücrede
    /// aracın harcanmaması çekirdektedir; seçim o durumda kalır.
    /// </summary>
    public sealed class AracCubugu : MonoBehaviour
    {
        /// <summary>Çubuktaki araçlar, soldan sağa.</summary>
        public static readonly TakviyeTuru[] Araclar =
        {
            TakviyeTuru.TekHucre, TakviyeTuru.Satir, TakviyeTuru.Sutun, TakviyeTuru.Karistirma,
        };

        private const float YonlendirmeYuksekligi = 56f;
        private const float DugmeYuksekligi = 142f;
        private const float AltBosluk = 14f;

        private sealed class Dugme
        {
            public TakviyeTuru Tur;
            public Button Button;
            public Image Zemin;
            public TMP_Text Yazi;
            public GameObject ParaSimgesi;
            public Image Simge;
            public AracDurumu Durum;
            public bool Gosterildi;
        }

        private readonly List<Dugme> _dugmeler = new List<Dugme>();

        private OyunKoku _koku;
        private BolumDenetleyici _denetleyici;
        private UiTema _tema;
        private TMP_Text _yonlendirme;
        private bool _etkin = true;

        /// <summary>Yönlendirme yazısı ("bir hücreye dokun") şu an görünüyor mu?</summary>
        public bool YonlendirmeGorunur => _yonlendirme != null && _yonlendirme.gameObject.activeSelf;

        /// <summary>Çubuk şu an dokunma alıyor mu (oyun sürüyor, oynatma bitmiş, çıkış onayı kapalı)?</summary>
        public bool Etkin => _etkin;

        /// <summary>Aracın düğmesinin durumu.</summary>
        public AracDurumu Durum(TakviyeTuru tur) => Bul(tur).Durum;

        /// <summary>Aracın düğmesi.</summary>
        public Button DugmeOlarak(TakviyeTuru tur) => Bul(tur).Button;

        /// <summary>Aracın düğmesinde yazan metin.</summary>
        public string Metin(TakviyeTuru tur) => Bul(tur).Yazi.text;

        /// <summary>Aracın düğmesinin zemin rengi.</summary>
        public Color Renk(TakviyeTuru tur) => Bul(tur).Zemin.color;

        /// <summary>Çubuğu <paramref name="alan"/> içine kurar (alt şerit).</summary>
        internal static AracCubugu Kur(RectTransform alan, UiTema tema)
        {
            // Zemin: dokunmaları tutar (tahtaya geçmesin diye).
            var zemin = alan.gameObject.AddComponent<Image>();
            tema.Boya(zemin, UiAnahtarlari.Panel, tema.Panel);
            zemin.raycastTarget = true;

            var cubuk = alan.gameObject.AddComponent<AracCubugu>();
            cubuk._tema = tema;
            cubuk.Olustur(alan);
            return cubuk;
        }

        /// <summary>Oyun köküne bağlar (ekran kurulduktan sonra); bağlanana dek çubuk bir şey okumaz.</summary>
        internal void Bagla(OyunKoku koku)
        {
            _koku = koku;
            _denetleyici = koku.Denetleyici;
        }

        private void Olustur(RectTransform alan)
        {
            var sutun = UiAraclari.Ac("Sutun", alan);
            sutun.anchorMin = new Vector2(0.5f, 0f);
            sutun.anchorMax = new Vector2(0.5f, 1f);
            sutun.sizeDelta = new Vector2(1080f - (2f * _tema.KenarBoslugu), 0f);

            var yonlendirme = UiAraclari.Ac("Yonlendirme", sutun);
            yonlendirme.anchorMin = new Vector2(0f, 1f);
            yonlendirme.anchorMax = new Vector2(1f, 1f);
            yonlendirme.pivot = new Vector2(0.5f, 1f);
            yonlendirme.sizeDelta = new Vector2(0f, YonlendirmeYuksekligi);
            yonlendirme.anchoredPosition = Vector2.zero;
            _yonlendirme = yonlendirme.gameObject.AddComponent<TextMeshProUGUI>();
            _tema.Yazdir(_yonlendirme, _tema.KucukBoyut, _tema.Vurgu);
            _yonlendirme.alignment = TextAlignmentOptions.Center;
            _yonlendirme.textWrappingMode = TextWrappingModes.NoWrap;
            _yonlendirme.overflowMode = TextOverflowModes.Ellipsis;
            _yonlendirme.raycastTarget = false;
            _yonlendirme.text = Metinler.Al("arac.hucreye_dokun");
            _yonlendirme.gameObject.SetActive(false);

            var satir = UiAraclari.Ac("Dugmeler", sutun);
            satir.anchorMin = new Vector2(0f, 0f);
            satir.anchorMax = new Vector2(1f, 0f);
            satir.pivot = new Vector2(0.5f, 0f);
            satir.sizeDelta = new Vector2(0f, DugmeYuksekligi);
            satir.anchoredPosition = new Vector2(0f, AltBosluk);
            var dizilim = satir.gameObject.AddComponent<HorizontalLayoutGroup>();
            dizilim.spacing = _tema.Aralik * 0.5f;
            dizilim.childControlWidth = true;
            dizilim.childControlHeight = true;
            dizilim.childForceExpandWidth = true;
            dizilim.childForceExpandHeight = true;

            foreach (var tur in Araclar)
            {
                _dugmeler.Add(DugmeKur(satir, tur));
            }
        }

        private Dugme DugmeKur(RectTransform ebeveyn, TakviyeTuru tur)
        {
            var kok = UiAraclari.Ac("Arac_" + tur, ebeveyn);
            var dugme = new Dugme { Tur = tur };
            dugme.Zemin = kok.gameObject.AddComponent<Image>();
            _tema.Boya(dugme.Zemin, UiAnahtarlari.Dugme, _tema.Dugme);
            dugme.Button = kok.gameObject.AddComponent<Button>();
            dugme.Button.targetGraphic = dugme.Zemin;
            BasmaEfekti.Ekle(dugme.Button);

            // Üstte aracın simgesi, altta durum yazısı (adet, fiyat, kilit).
            var simge = UiAraclari.Ac("Simge", kok);
            simge.anchorMin = new Vector2(0.18f, 0.36f);
            simge.anchorMax = new Vector2(0.82f, 0.95f);
            dugme.Simge = UiSusu.Simge(simge, _tema, SimgeAnahtari(tur));
            if (dugme.Simge == null && (tur == TakviyeTuru.Satir || tur == TakviyeTuru.Sutun))
            {
                dugme.Simge = UiSusu.Simge(simge, _tema, "ozel/cizgi");
                if (tur == TakviyeTuru.Sutun)
                {
                    simge.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }

            var yazi = UiAraclari.Ac("Yazi", kok);
            yazi.anchorMin = new Vector2(0f, 0f);
            yazi.anchorMax = new Vector2(1f, 0.38f);
            yazi.offsetMin = new Vector2(8f, 6f);
            yazi.offsetMax = new Vector2(-8f, 0f);
            dugme.Yazi = yazi.gameObject.AddComponent<TextMeshProUGUI>();
            _tema.Yazdir(dugme.Yazi, _tema.KucukBoyut, _tema.DugmeMetni);
            dugme.Yazi.alignment = TextAlignmentOptions.Center;
            dugme.Yazi.enableAutoSizing = true;
            dugme.Yazi.fontSizeMin = 16f;
            dugme.Yazi.fontSizeMax = _tema.KucukBoyut;
            dugme.Yazi.textWrappingMode = TextWrappingModes.NoWrap;
            dugme.Yazi.raycastTarget = false;
            UiSusu.Kenarla(dugme.Yazi, 0.2f);

            var para = UiAraclari.Ac("ParaSimgesi", kok);
            para.anchorMin = new Vector2(0.08f, 0.04f);
            para.anchorMax = new Vector2(0.08f, 0.34f);
            para.pivot = new Vector2(0f, 0.5f);
            para.sizeDelta = new Vector2(40f, 0f);
            UiSusu.Simge(para, _tema, UiAnahtarlari.SimgePara);
            dugme.ParaSimgesi = para.gameObject;
            para.gameObject.SetActive(false);

            dugme.Button.onClick.AddListener(() => Basildi(dugme));
            return dugme;
        }

        private static string SimgeAnahtari(TakviyeTuru tur)
        {
            switch (tur)
            {
                case TakviyeTuru.TekHucre: return UiAnahtarlari.AracTekHucre;
                case TakviyeTuru.Satir: return UiAnahtarlari.AracSatir;
                case TakviyeTuru.Sutun: return UiAnahtarlari.AracSutun;
                default: return UiAnahtarlari.AracKaristir;
            }
        }

        private Dugme Bul(TakviyeTuru tur)
        {
            foreach (var dugme in _dugmeler)
            {
                if (dugme.Tur == tur)
                {
                    return dugme;
                }
            }

            throw new KeyNotFoundException("Çubukta olmayan araç: " + tur);
        }

        // ------------------------------------------------------------------ Durum

        private void Update() => Yenile();

        /// <summary>Düğmeleri ve yönlendirmeyi oyuncudan ve denetleyiciden okur; yalnız değişen düğme yeniden yazılır.</summary>
        internal void Yenile()
        {
            var oyuncu = _koku != null ? _koku.Oyuncu : null;
            var oturum = _denetleyici != null ? _denetleyici.Oturum : null;
            if (oyuncu == null || oturum == null)
            {
                return;
            }

            var simdi = _koku.Simdi;
            var secili = _denetleyici.SeciliArac;
            _etkin = oturum.Durum == BolumDurumu.Oynaniyor && !_denetleyici.Mesgul && !_denetleyici.CikisOnayiAcik;

            foreach (var dugme in _dugmeler)
            {
                var tur = dugme.Tur;
                var durum = AracDurumu.Hesapla(
                    tur,
                    oyuncu.Kapilar.TakviyeAcik(tur, oyuncu.EnYuksekBolum),
                    oyuncu.Envanter.Adet(tur),
                    oyuncu.Envanter.SinirsizAktif(tur, simdi),
                    oyuncu.Magaza.Fiyat(tur),
                    oyuncu.Cuzdan.Bakiye,
                    secili.HasValue && secili.Value == tur);

                if (!dugme.Gosterildi || !durum.Equals(dugme.Durum))
                {
                    dugme.Durum = durum;
                    dugme.Gosterildi = true;
                    Yaz(dugme);
                }

                dugme.Button.interactable = _etkin && durum.Gorunum != AracGorunumu.Kilitli;
            }

            bool yonlendir = secili.HasValue;
            if (_yonlendirme.gameObject.activeSelf != yonlendir)
            {
                _yonlendirme.gameObject.SetActive(yonlendir);
            }
        }

        private void Yaz(Dugme dugme)
        {
            var durum = dugme.Durum;
            string ad = MetinAdlari.Takviye(dugme.Tur);
            string adet = durum.Sinirsiz ? Metinler.Al("arac.sinirsiz") : durum.Adet.ToString();
            DugmeTuru zemin;
            switch (durum.Gorunum)
            {
                case AracGorunumu.Kilitli:
                    dugme.Yazi.text = Metinler.Al("arac.kilitli");
                    zemin = DugmeTuru.Gri;
                    break;
                case AracGorunumu.SatinAl:
                    dugme.Yazi.text = Metinler.Al("arac.satin_al", ad, durum.Fiyat.Value);
                    zemin = durum.FiyatYetmiyor ? DugmeTuru.Gri : DugmeTuru.Mavi;
                    break;
                case AracGorunumu.Secili:
                    dugme.Yazi.text = Metinler.Al("takviye.adetli_secili", ad, adet);
                    zemin = DugmeTuru.Turuncu;
                    break;
                default:
                    dugme.Yazi.text = Metinler.Al("arac.adetli", ad, adet);
                    zemin = DugmeTuru.Yesil;
                    break;
            }

            UiSusu.Boya(dugme.Button, _tema, zemin);
            if (dugme.Zemin.sprite != null && durum.Gorunum == AracGorunumu.Secili)
            {
                // Seçili araç görselle birlikte hafif sıcak bir tonla da ayrılır.
                dugme.Zemin.color = new Color(1f, 0.96f, 0.82f, 1f);
            }

            bool para = durum.Gorunum == AracGorunumu.SatinAl;
            if (dugme.ParaSimgesi.activeSelf != para)
            {
                dugme.ParaSimgesi.SetActive(para);
            }

            if (dugme.Simge != null)
            {
                dugme.Simge.color = durum.Gorunum == AracGorunumu.Kilitli ? new Color(0.35f, 0.35f, 0.4f, 0.7f) : Color.white;
            }

            dugme.Yazi.color = _tema.DugmeMetni;
        }

        // ------------------------------------------------------------------ İstekler

        private void Basildi(Dugme dugme)
        {
            if (!_etkin)
            {
                return;
            }

            switch (dugme.Durum.Gorunum)
            {
                case AracGorunumu.Kilitli:
                    return;
                case AracGorunumu.SatinAl:
                    _denetleyici.AracSatinAl(dugme.Tur);
                    break;
                default:
                    if (dugme.Durum.HemenKullanilir)
                    {
                        _denetleyici.AraciHemenKullan(dugme.Tur);
                    }
                    else
                    {
                        // Seçili araca yeniden basmak seçimi kaldırır.
                        _denetleyici.AracSec(dugme.Durum.Gorunum == AracGorunumu.Secili ? (TakviyeTuru?)null : dugme.Tur);
                    }

                    break;
            }

            Yenile();
        }
    }
}
