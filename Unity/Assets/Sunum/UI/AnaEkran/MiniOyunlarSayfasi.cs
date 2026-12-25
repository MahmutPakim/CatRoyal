using System.Collections.Generic;
using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Mini oyunlar sekmesi: fırlat-birleştir masası (GDD 10.8) ve kralın kurtarma maceraları (GDD 10.2). Kazanılmış
    /// bir macera buradan ödülsüz olarak yeniden oynanır; ötekiler geleceği bölümü gösterir.
    /// </summary>
    public sealed class MiniOyunlarSayfasi : AnaSayfa
    {
        private const string EnIyiAnahtari = "minioyun.en_iyi_atis";

        private sealed class MaceraKarti
        {
            public KurtarmaEslemesi Esleme;
            public Image Resim;
            public Image Kilit;
            public TMP_Text Durum;
            public Button Dugme;
        }

        private readonly List<MaceraKarti> _maceralar = new List<MaceraKarti>();
        private RectTransform _liste;
        private TMP_Text _enIyi;
        private bool _maceralarKuruldu;

        protected override void Olustur()
        {
            SayfaBasligi(Metinler.Al("sekme.oyunlar"));
            _liste = Liste(150f, 6f, out _);
            FirlatKartiKur();
        }

        private void FirlatKartiKur()
        {
            var kart = Kart(AnaParcalar.Satir(_liste, "FirlatKarti", 640f));
            BelirmeEfekti.Ekle(kart, 0.05f, 0.75f);
            KapakKur(kart, UiAnahtarlari.KartFirlat, 28f, 400f);
            AnaParcalar.Yazi(AnaParcalar.Kutu(kart, "Ad", new Vector2(0f, 0f), new Vector2(52f, 120f), new Vector2(520f, 68f)), Tema,
                Metinler.Al("minioyun.baslik"), 56f, Tema.Vurgu, TextAlignmentOptions.MidlineLeft);
            _enIyi = AnaParcalar.Yazi(AnaParcalar.Kutu(kart, "EnIyi", new Vector2(0f, 0f), new Vector2(52f, 62f), new Vector2(520f, 50f)), Tema,
                string.Empty, 36f, Tema.Metin, TextAlignmentOptions.MidlineLeft);
            var alan = AnaParcalar.Kutu(kart, "OynaAlani", new Vector2(1f, 0f), new Vector2(-48f, 50f), new Vector2(330f, 142f));
            var dugme = AnaParcalar.Dugme(alan, "MiniOyunOyna", Tema, DugmeTuru.Yesil, Metinler.Al("ana.oyna"), 62f, Oyna);
            ParlamaEfekti.Ekle(dugme, Tema);
        }

        /// <summary>Kartın üst kısmındaki resim, köşeleri kartın içine oturur.</summary>
        private Image KapakKur(RectTransform kart, string anahtar, float pay, float boy)
        {
            var cerceve = UiAraclari.Ac("Kapak", kart);
            cerceve.anchorMin = new Vector2(0f, 1f);
            cerceve.pivot = new Vector2(0.5f, 1f);
            cerceve.offsetMin = new Vector2(pay, -pay - boy);
            cerceve.offsetMax = new Vector2(-pay, -pay);
            var maske = AnaParcalar.Zemin(cerceve, Tema, UiAnahtarlari.IcKutu, Tema.Arkaplan);
            maske.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var alan = UiAraclari.Ac("Resim", cerceve);
            var resim = AnaParcalar.Resim(alan, Tema.Gorsel(anahtar));
            resim.preserveAspect = false;
            var oran = alan.gameObject.AddComponent<AspectRatioFitter>();
            oran.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            oran.aspectRatio = 16f / 9f;
            return resim;
        }

        private void MaceralariKur()
        {
            _maceralarKuruldu = true;
            var kurtarmalar = Koku.PaketKaynagi.Kurtarmalar();
            if (kurtarmalar.Count == 0)
            {
                return;
            }

            AnaParcalar.BolumBasligi(_liste, Tema, Metinler.Al("oyunlar.kurtarma"));
            RectTransform satir = null;
            for (int i = 0; i < kurtarmalar.Count; i++)
            {
                bool genis = i == kurtarmalar.Count - 1 && i % 2 == 0;
                if (i % 2 == 0)
                {
                    satir = AnaParcalar.Satir(_liste, "Maceralar", 460f);
                }

                float x0 = i % 2 == 0 ? 0f : 0.51f, x1 = genis ? 1f : x0 + 0.49f;
                var kart = Kart(AnaParcalar.Alan(satir, "Macera" + kurtarmalar[i].Esleme.Tema, x0, 0f, x1, 1f));
                BelirmeEfekti.Ekle(kart, 0.1f + (0.05f * i), 0.7f);
                _maceralar.Add(MaceraKur(kart, kurtarmalar[i].Esleme, kurtarmalar[i].Bolum));
            }
        }

        private MaceraKarti MaceraKur(RectTransform kart, KurtarmaEslemesi esleme, BolumVerisi bolum)
        {
            string sahne = bolum.Tehlike != null ? bolum.Tehlike.Sahne : string.Empty;
            var macera = new MaceraKarti { Esleme = esleme };
            string kapak = UiAnahtarlari.KurtarmaKapagi + sahne;
            macera.Resim = KapakKur(kart, Tema.Gorsel(kapak) != null ? kapak : UiAnahtarlari.KartKurtarma, 24f, 250f);
            macera.Kilit = AnaParcalar.Resim(
                AnaParcalar.Kutu(kart, "Kilit", new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(120f, 120f), new Vector2(0.5f, 0.5f)),
                Tema.Gorsel(UiAnahtarlari.SimgeKilit));
            AnaParcalar.Yazi(AnaParcalar.Kutu(kart, "Ad", new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(420f, 52f)), Tema,
                Metinler.Al("kurtarma.ad." + sahne), 40f, Tema.Metin);
            macera.Durum = AnaParcalar.Yazi(AnaParcalar.Kutu(kart, "Durum", new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(400f, 56f)), Tema,
                string.Empty, 36f, Tema.SolukMetin);
            var alan = AnaParcalar.Kutu(kart, "DugmeAlani", new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(330f, 98f));
            macera.Dugme = AnaParcalar.Dugme(alan, "Tekrar" + esleme.Tema, Tema, DugmeTuru.Mavi, Metinler.Al("oyunlar.tekrar"), 42f, () =>
            {
                Koku.Denetleyici.KurtarmayiTekrarla(esleme.IlerlemeBolumu);
                Arayuz.Gizle();
            });
            return macera;
        }

        public override void Yenile()
        {
            int enIyi = PlayerPrefs.GetInt(EnIyiAnahtari, 0);
            ArayuzYapisi.Metin(_enIyi, enIyi > 0 ? Metinler.Al("oyunlar.en_iyi", enIyi) : Metinler.Al("oyunlar.ilk_kez"));
            if (Koku.PaketKaynagi == null)
            {
                return;
            }

            if (!_maceralarKuruldu)
            {
                MaceralariKur();
            }

            int siradaki = Koku.PaketKaynagi.SiradakiNumara;
            foreach (var macera in _maceralar)
            {
                bool kazanildi = macera.Esleme.IlerlemeBolumu < siradaki;
                macera.Resim.color = kazanildi ? Color.white : new Color(0.62f, 0.56f, 0.74f);
                macera.Kilit.gameObject.SetActive(!kazanildi);
                macera.Dugme.gameObject.SetActive(kazanildi);
                ArayuzYapisi.Metin(macera.Durum, kazanildi ? string.Empty : Metinler.Al("ana.bolum", macera.Esleme.IlerlemeBolumu));
            }
        }

        private void Oyna()
        {
            bool acildi = Koku.Denetleyici.MiniOyunuOyna((durum, atis) =>
            {
                int enIyi = PlayerPrefs.GetInt(EnIyiAnahtari, 0);
                if (durum == MiniOyunDurumu.Kazanildi && (enIyi == 0 || atis < enIyi))
                {
                    PlayerPrefs.SetInt(EnIyiAnahtari, atis);
                    PlayerPrefs.Save();
                    Koku.Bildir(Metinler.Al("oyunlar.yeni_rekor", atis));
                }

                Arayuz.SekmeyiGoster(AnaSekme.Oyunlar);
            });
            if (acildi)
            {
                Arayuz.Gizle();
            }
        }
    }
}
