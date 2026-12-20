using System.Text;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.MiniOyun
{
    /// <summary>
    /// Fırlat-birleştir mini oyununun göstergesi (S1-25; GDD 10.8.3–10.8.5): üst şeritte siparişler ve gizli nesne
    /// sayısı, atış sayısı, sıradaki ve sonraki nesne, otomatik atışa kalan süre ve çıkış düğmesi. Oyun bitince
    /// <see cref="MiniOyunSonucPenceresi"/> açılır. Durumu sahneden (<see cref="FirlatBirlestirSahnesi.Oyun"/>) okur;
    /// kural içermez, çıkışı sahneye iletir. Arka planı saydamdır: masa altta görünür.
    /// </summary>
    public sealed class MiniOyunEkrani : UiEkrani
    {
        /// <summary>Üst şeridin yüksekliği, tuval birimi (güvenli alanın üstünden).</summary>
        public const float UstSeritYuksekligi = 330f;

        private FirlatBirlestirSahnesi _sahne;
        private GameObject _arkaplan;
        private TMP_Text _siparisYazisi;
        private TMP_Text _atisYazisi;
        private TMP_Text _otomatikYazisi;
        private Button _cikis;
        private MiniOyunSonucPenceresi _sonucPenceresi;
        private readonly StringBuilder _yazici = new StringBuilder();

        /// <summary>Bağlı masa; yoksa null.</summary>
        public FirlatBirlestirSahnesi Sahne => _sahne;

        public Button CikisDugmesi => _cikis;

        /// <summary>Açık sonuç penceresi; yoksa null.</summary>
        public MiniOyunSonucPenceresi SonucPenceresi => _sonucPenceresi != null && _sonucPenceresi.Acik ? _sonucPenceresi : null;

        internal string SiparisMetni => _siparisYazisi.text;

        internal string AtisMetni => _atisYazisi.text;

        internal bool OtomatikGorunur => _otomatikYazisi.gameObject.activeSelf;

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

        /// <summary>Masaya bağlanır; masa göstergenin şeridini ve dokunma tutmasını buradan okur.</summary>
        internal void Bagla(FirlatBirlestirSahnesi sahne)
        {
            _sahne = sahne;
            _sonucPenceresi = null;
            if (sahne != null)
            {
                sahne.UstSeritPiksel = () => UstSeritPiksel;
                sahne.ArayuzTutuyor = ekran => Yonetici != null && (Yonetici.PencereAcik || Yonetici.IsaretciArayuzUstunde(ekran));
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
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var serit = UiAraclari.Ac("UstSerit", Icerik);
            serit.anchorMin = new Vector2(0f, 1f);
            serit.anchorMax = new Vector2(1f, 1f);
            serit.pivot = new Vector2(0.5f, 1f);
            serit.sizeDelta = new Vector2(0f, UstSeritYuksekligi);
            serit.anchoredPosition = Vector2.zero;

            // Arka plan dokunmaları tutar: şeride dokunmak atış başlatmaz.
            var zemin = serit.gameObject.AddComponent<Image>();
            tema.Boya(zemin, UiAnahtarlari.Panel, tema.Panel);
            zemin.raycastTarget = true;

            int kenar = Mathf.RoundToInt(tema.KenarBoslugu);
            var sutun = ArayuzYapisi.Dikey(serit, "Sutun", tema.Aralik * 0.5f, new RectOffset(kenar, kenar, kenar, kenar), false);
            sutun.anchorMin = Vector2.zero;
            sutun.anchorMax = Vector2.one;
            sutun.offsetMin = Vector2.zero;
            sutun.offsetMax = Vector2.zero;

            var ust = ArayuzYapisi.Yatay(sutun, "BaslikSatiri", tema.Aralik);
            ust.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var baslik = ArayuzYapisi.Yazi(ust, "Baslik", tema, tema.BaslikBoyutu * 0.75f, tema.Metin, true);
            baslik.text = Metinler.Al("minioyun.siparis");
            baslik.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _cikis = ArayuzYapisi.Dugme(ust, "Cik", tema, tema.DugmeYuksekligi * 0.8f, tema.GovdeBoyutu, Cik);
            ArayuzYapisi.DugmeYazisi(_cikis).text = Metinler.Al("minioyun.cik");
            ArayuzYapisi.DugmeRengi(_cikis, tema.Olumsuz);
            var cikisBoyu = _cikis.GetComponent<LayoutElement>() ?? _cikis.gameObject.AddComponent<LayoutElement>();
            cikisBoyu.preferredWidth = 220f;

            _siparisYazisi = ArayuzYapisi.Yazi(sutun, "Siparisler", tema, tema.GovdeBoyutu, tema.Vurgu, true);
            _siparisYazisi.textWrappingMode = TextWrappingModes.Normal;
            _atisYazisi = ArayuzYapisi.Yazi(sutun, "Atis", tema, tema.KucukBoyut, tema.Metin);
            _otomatikYazisi = ArayuzYapisi.Yazi(sutun, "Otomatik", tema, tema.KucukBoyut, tema.SolukMetin);
        }

        protected override void Gosterildi() => Yenile();

        protected override void Gizlendi()
        {
            if (_arkaplan != null)
            {
                _arkaplan.SetActive(false);
            }
        }

        private void OnDestroy()
        {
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

        private void Update() => Yenile();

        private void Yenile()
        {
            var oyun = _sahne != null ? _sahne.Oyun : null;
            if (oyun == null || _siparisYazisi == null)
            {
                return;
            }

            _yazici.Clear();
            foreach (var siparis in oyun.Siparisler)
            {
                if (_yazici.Length > 0) _yazici.Append("    ");
                _yazici.Append(Metinler.Al(siparis.Tamam ? "minioyun.siparis_tamam" : "minioyun.siparis_ogesi",
                    siparis.Seviye, siparis.Uretilen, siparis.Istenen));
            }

            if (oyun.KalanGizli > 0)
            {
                _yazici.Append("    ").Append(Metinler.Al("minioyun.gizli", oyun.KalanGizli));
            }

            Yaz(_siparisYazisi, _yazici.ToString());
            Yaz(_atisYazisi, Metinler.Al("minioyun.atis_satiri", oyun.AtisSayisi, oyun.SiradakiSeviye, oyun.SonrakiSeviye));

            bool suruyor = oyun.Durum == MiniOyunDurumu.Oynaniyor;
            ArayuzYapisi.Goster(_otomatikYazisi, suruyor);
            ArayuzYapisi.Goster(_cikis, suruyor);
            if (suruyor)
            {
                Yaz(_otomatikYazisi, Metinler.Al("minioyun.otomatik", Mathf.CeilToInt((float)oyun.OtomatikAtisaKalan)));
            }
            else if (_sonucPenceresi == null && Yonetici != null)
            {
                // GDD 10.8.5: mini oyunun kendi kazanma/kaybetme penceresi; bir kez açılır.
                var sahne = _sahne;
                _sonucPenceresi = Yonetici.PencereAc<MiniOyunSonucPenceresi>(p => p.Hazirla(sahne));
            }
        }

        private static void Yaz(TMP_Text yazi, string metin)
        {
            if (yazi.text != metin) yazi.text = metin;
        }
    }
}
