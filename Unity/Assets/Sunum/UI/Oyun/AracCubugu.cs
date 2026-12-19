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
        private const float DugmeYuksekligi = 128f;
        private const float AltBosluk = 16f;

        private sealed class Dugme
        {
            public TakviyeTuru Tur;
            public Button Button;
            public Image Zemin;
            public TMP_Text Yazi;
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

            var yazi = UiAraclari.Ac("Yazi", kok);
            yazi.offsetMin = new Vector2(8f, 6f);
            yazi.offsetMax = new Vector2(-8f, -6f);
            dugme.Yazi = yazi.gameObject.AddComponent<TextMeshProUGUI>();
            _tema.Yazdir(dugme.Yazi, _tema.KucukBoyut * 0.8f, _tema.DugmeMetni);
            dugme.Yazi.alignment = TextAlignmentOptions.Center;
            dugme.Yazi.enableAutoSizing = true;
            dugme.Yazi.fontSizeMin = 16f;
            dugme.Yazi.fontSizeMax = _tema.KucukBoyut * 0.8f;
            dugme.Yazi.raycastTarget = false;

            dugme.Button.onClick.AddListener(() => Basildi(dugme));
            return dugme;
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
            Color renk;
            Color metin = _tema.DugmeMetni;
            switch (durum.Gorunum)
            {
                case AracGorunumu.Kilitli:
                    dugme.Yazi.text = ad + "\n" + Metinler.Al("arac.kilitli");
                    renk = _tema.DugmePasif;
                    break;
                case AracGorunumu.SatinAl:
                    dugme.Yazi.text = Metinler.Al("arac.satin_al", ad, durum.Fiyat.Value);
                    renk = durum.FiyatYetmiyor ? _tema.DugmePasif : _tema.PanelKenari;
                    break;
                case AracGorunumu.Secili:
                    dugme.Yazi.text = Metinler.Al("takviye.adetli_secili", ad, adet);
                    renk = _tema.Vurgu;
                    metin = _tema.Arkaplan;
                    break;
                default:
                    dugme.Yazi.text = Metinler.Al("arac.adetli", ad, adet);
                    renk = _tema.Dugme;
                    break;
            }

            _tema.Boya(dugme.Zemin, UiAnahtarlari.Dugme, renk);
            if (dugme.Zemin.sprite != null)
            {
                // Görsel kendi rengini taşır: normal düğme boyanmaz, durum renkleri yarı yarıya karışır.
                dugme.Zemin.color = renk == _tema.Dugme ? Color.white : Color.Lerp(Color.white, renk, 0.6f);
            }

            dugme.Yazi.color = metin;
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
