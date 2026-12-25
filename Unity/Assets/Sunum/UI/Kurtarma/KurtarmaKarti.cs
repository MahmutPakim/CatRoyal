using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Kurtarma
{
    /// <summary>
    /// Bölüm öncesi kartında kurtarma bölümünün tanıtımı: çerçeveli pencerede kralın sıkıştığı sahne canlı oynar,
    /// altında görevin tek cümlesi ve "can harcanmaz" rozeti durur.
    /// </summary>
    public sealed class KurtarmaKarti : MonoBehaviour
    {
        private const float EnAzPencere = 420f;
        private const float EnCokPencere = 740f;

        /// <summary>Pencerede sahnenin ölçeği: kral ve tehlike birlikte görünür.</summary>
        private const float SahneOlcegi = 0.80f;

        private UiTema _tema;
        private RectTransform _pencere;
        private LayoutElement _pencereYeri;
        private RectTransform _hedefYeri;
        private TMP_Text _gorev;
        private KurtarmaSahnesi _sahne;
        private BolumVerisi _bolum;

        public static KurtarmaKarti Kur(Transform ebeveyn, UiTema tema)
        {
            var kok = UiAraclari.Ac("Kurtarma", ebeveyn);
            var duzen = kok.gameObject.AddComponent<VerticalLayoutGroup>();
            duzen.spacing = 16f;
            duzen.childAlignment = TextAnchor.UpperCenter;
            duzen.childControlWidth = duzen.childControlHeight = duzen.childForceExpandWidth = true;
            duzen.childForceExpandHeight = false;
            var kart = kok.gameObject.AddComponent<KurtarmaKarti>();
            kart._tema = tema;

            var cagri = Satir(kok, "Cagri", 74f);
            var yazi = GostergeParcalari.Yazi(tema, "Cagri", cagri, tema.BaslikBoyutu, tema.Vurgu);
            yazi.fontStyle = FontStyles.Bold;
            yazi.text = Metinler.Al("kurtarma.basla");
            UiSusu.Kenarla(yazi, 0.25f);

            var cerceve = Satir(kok, "Pencere", EnAzPencere);
            kart._pencereYeri = cerceve.GetComponent<LayoutElement>();
            var maske = UiAraclari.Ac("Maske", cerceve);
            var maskeResmi = maske.gameObject.AddComponent<Image>();
            maskeResmi.sprite = tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/pencere_maske");
            Dilimle(maskeResmi);
            maskeResmi.raycastTarget = false;
            maske.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            kart._pencere = maske;
            var kenar = UiAraclari.Ac("Kenar", cerceve).gameObject.AddComponent<Image>();
            kenar.sprite = tema.Gorsel(KurtarmaKatmanlari.Klasor + "ortak/pencere");
            Dilimle(kenar);
            kenar.enabled = kenar.sprite != null;
            kenar.raycastTarget = false;

            var gorev = Satir(kok, "Gorev", HedefSimgesi.Yukseklik);
            var kutu = gorev.gameObject.AddComponent<Image>();
            tema.Boya(kutu, UiAnahtarlari.IcKutu, new Color(0.05f, 0.02f, 0.10f, 0.45f));
            kutu.raycastTarget = false;
            kart._hedefYeri = UiAraclari.Ac("Hedef", gorev);
            kart._hedefYeri.anchorMax = new Vector2(0f, 1f);
            kart._hedefYeri.pivot = new Vector2(0f, 0.5f);
            kart._hedefYeri.sizeDelta = new Vector2(HedefSimgesi.Genislik, 0f);
            kart._hedefYeri.anchoredPosition = new Vector2(26f, 0f);
            var gorevAlani = UiAraclari.Ac("Metin", gorev);
            gorevAlani.offsetMin = new Vector2(190f, 10f);
            gorevAlani.offsetMax = new Vector2(-26f, -10f);
            kart._gorev = GostergeParcalari.Yazi(tema, "Metin", gorevAlani, tema.GovdeBoyutu, tema.Metin);
            kart._gorev.textWrappingMode = TextWrappingModes.Normal;
            UiSusu.Kenarla(kart._gorev, 0.2f);

            var rozet = Satir(kok, "CanHarcanmaz", 66f);
            var hap = UiAraclari.Ac("Hap", rozet);
            hap.anchorMin = new Vector2(0.24f, 0f);
            hap.anchorMax = new Vector2(0.76f, 1f);
            var canYazisi = UiSusu.Sayac(hap, tema, UiAnahtarlari.SimgeKalp, tema.Olumlu);
            canYazisi.fontSizeMax = tema.KucukBoyut;
            canYazisi.text = Metinler.Al("kurtarma.can_harcanmaz");
            ((RectTransform)canYazisi.transform).anchorMin = new Vector2(0.17f, 0.08f);
            return kart;
        }

        /// <summary>Çerçeve iki kat çizilmiştir: 120 piksellik kenarı tuvalde 60 birim kaplar.</summary>
        private static void Dilimle(Image resim)
        {
            resim.type = Image.Type.Sliced;
            if (resim.sprite != null)
            {
                resim.pixelsPerUnitMultiplier = 2f * resim.canvas.referencePixelsPerUnit / resim.sprite.pixelsPerUnit;
            }
        }

        /// <summary>Kart ekranda <paramref name="bosluk"/> birim daha büyüyebilirse (eksi: küçülmeliyse) pencere ona uyar.</summary>
        public void PencereyiUydur(float bosluk)
        {
            float boy = Mathf.Round(Mathf.Clamp(_pencereYeri.preferredHeight + bosluk, EnAzPencere, EnCokPencere));
            if (!Mathf.Approximately(boy, _pencereYeri.preferredHeight))
            {
                _pencereYeri.minHeight = _pencereYeri.preferredHeight = boy;
            }
        }

        private static RectTransform Satir(RectTransform kok, string ad, float boy)
        {
            var satir = UiAraclari.Ac(ad, kok);
            var yer = satir.gameObject.AddComponent<LayoutElement>();
            yer.minHeight = yer.preferredHeight = boy;
            return satir;
        }

        /// <summary>Kartın gösterdiği bölüm; null sahneyi kaldırır.</summary>
        public void Goster(BolumVerisi bolum)
        {
            if (ReferenceEquals(bolum, _bolum))
            {
                return;
            }

            _bolum = bolum;
            if (_sahne != null)
            {
                Destroy(_sahne.gameObject);
                _sahne = null;
            }

            ArayuzYapisi.IcerigiTemizle(_hedefYeri);

            if (bolum?.Tehlike == null)
            {
                return;
            }

            _sahne = KurtarmaSahnesi.Kur(_pencere, _tema, bolum.Tehlike.Sahne);
            _sahne.transform.localScale = new Vector3(SahneOlcegi, SahneOlcegi, 1f);
            ((RectTransform)_sahne.transform).anchoredPosition = new Vector2(0f, -34f);
            _sahne.OnizlemeyeGec();
            _gorev.text = KurtarmaBilgisi.Gorev(bolum.Tehlike.Sahne);
            HedefGorseli.SimgeleriKur(_hedefYeri, _tema, bolum, ozet => ozet.Adet);
            var simge = _hedefYeri.GetComponentInChildren<HedefSimgesi>();
            if (simge != null)
            {
                _sahne.HedefiGoster(simge.Sprite, simge.Renk);
            }
        }

        private void Update()
        {
            if (_sahne != null)
            {
                _sahne.GorunenBoy = (_pencere.rect.height + 34f) / SahneOlcegi;
                _sahne.Guncelle(Mathf.Min(Time.deltaTime, 0.1f));
            }
        }
    }
}
