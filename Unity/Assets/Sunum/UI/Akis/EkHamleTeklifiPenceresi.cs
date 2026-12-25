using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>
    /// Hamle bitti ve ek hamle teklifi (S1-21; GDD 7.4, 9.12) ile ikinci uyarı (9.12.5): tek pencere iki kipte
    /// görünür. Kipi denetleyicinin <see cref="BolumDenetleyici.IkinciUyariAcik"/> durumu belirler; pencereyi açıp
    /// kapatan <see cref="AkisArayuzu"/>'dır. Fiyat, hamle ve paket çekirdekten okunur. Geri tuşu "vazgeç" ya da (ikinci
    /// uyarıdaysa) "geri dön"dür.
    /// </summary>
    public sealed class EkHamleTeklifiPenceresi : UiPencere
    {
        /// <summary>Paketin en çok taşı (parametre: ek_hamle_paket_icerikleri, kademe başına 0-3).</summary>
        private const int AzamiPaketTasi = 3;

        private readonly Image[] _paketTaslari = new Image[AzamiPaketTasi];

        private OyunKoku _koku;
        private TMP_Text _baslik;
        private RectTransform _odul;
        private TMP_Text _hamle;
        private RectTransform _cuzdan;
        private TMP_Text _bakiye;
        private RectTransform _canKaybi;
        private TMP_Text _metin;
        private FiyatEtiketi _fiyat;
        private Button _ilk;
        private Button _ikinci;
        private KralKarakteri _kral;

        public override bool GeriIleKapanir => false;

        /// <summary>İkinci uyarı kipinde mi?</summary>
        public bool IkinciUyariKipinde => _koku != null && _koku.Denetleyici.IkinciUyariAcik;

        /// <summary>Teklifte "satın al", uyarıda "geri dön".</summary>
        public Button IlkDugme => _ilk;

        /// <summary>Teklifte "vazgeç", uyarıda "vazgeç" (teklifi reddeder).</summary>
        public Button IkinciDugme => _ikinci;

        public string BaslikMetni => _baslik.text;

        public void Hazirla(OyunKoku koku)
        {
            _koku = koku;
            Yenile();
        }

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var panel = ArayuzYapisi.PencerePaneli(Icerik, tema);

            // Hamle bitince korkar, vazgeçilirken üzülür.
            _kral = ArayuzYapisi.PencereKrali(panel, tema, KralHali.Korku);
            _baslik = ArayuzYapisi.PencereBasligi(panel, tema);
            OdulKur(panel, tema);
            _canKaybi = ArayuzYapisi.CanKaybi(panel, tema);
            _metin = ArayuzYapisi.Yazi(panel, "Metin", tema, tema.GovdeBoyutu, tema.Metin);
            _metin.text = Metinler.Al("pencere.emin.metin");
            _ilk = ArayuzYapisi.Dugme(panel, "Ilk", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, IlkTiklandi);
            _fiyat = new FiyatEtiketi(_ilk, tema);
            _ikinci = ArayuzYapisi.Dugme(panel, "Ikinci", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, IkinciTiklandi);
            ArayuzYapisi.DugmeRengi(_ikinci, tema.Olumsuz);
        }

        /// <summary>Teklifin verdikleri: göstergedekiyle aynı hamle madalyonu, yanında paketin özel taşları; altında cüzdan.</summary>
        private void OdulKur(RectTransform panel, UiTema tema)
        {
            _odul = ArayuzYapisi.SimgeSatiri(panel, "Odul", 214f);
            _hamle = ArayuzYapisi.HamleMadalyonu(_odul, tema, 214f);
            // "+12" gibi iki haneli sayı da halkanın içinde kalır.
            _hamle.enableAutoSizing = true;
            _hamle.fontSizeMax = _hamle.fontSize * 0.86f;
            _hamle.fontSizeMin = 30f;
            _hamle.margin = new Vector4(38f, 0f, 38f, 0f);

            for (int i = 0; i < AzamiPaketTasi; i++)
            {
                var kutu = ArayuzYapisi.SimgeKutusu(_odul, "Tas_" + i, 146f, 146f);
                var zemin = kutu.gameObject.AddComponent<Image>();
                tema.Boya(zemin, UiAnahtarlari.IcKutu, tema.Arkaplan);
                zemin.raycastTarget = false;
                var simge = UiAraclari.Ac("Simge", kutu);
                simge.offsetMin = new Vector2(16f, 16f);
                simge.offsetMax = new Vector2(-16f, -16f);
                _paketTaslari[i] = simge.gameObject.AddComponent<Image>();
                _paketTaslari[i].preserveAspect = true;
                _paketTaslari[i].raycastTarget = false;
            }

            _cuzdan = ArayuzYapisi.SimgeSatiri(panel, "Cuzdan", 66f);
            _bakiye = UiSusu.Sayac(ArayuzYapisi.SimgeKutusu(_cuzdan, "Bakiye", 250f, 66f), tema, UiAnahtarlari.SimgePara, tema.Vurgu);
        }

        protected override void Gosterildi() => Yenile();

        private void Update() => Yenile();

        public override bool GeriIstendi()
        {
            if (_koku != null)
            {
                if (_koku.Denetleyici.IkinciUyariAcik)
                {
                    _koku.Denetleyici.IkinciUyaridanDon();
                }
                else
                {
                    _koku.Denetleyici.TekliftenVazgec();
                }
            }

            return true;
        }

        private void Yenile()
        {
            if (_koku == null || _baslik == null)
            {
                return;
            }

            var denetleyici = _koku.Denetleyici;
            if (_kral != null)
            {
                _kral.TemelHal = denetleyici.IkinciUyariAcik ? KralHali.Uzgun : KralHali.Korku;
            }

            bool uyari = denetleyici.IkinciUyariAcik;
            ArayuzYapisi.Goster(_odul, !uyari);
            ArayuzYapisi.Goster(_cuzdan, !uyari);
            ArayuzYapisi.Goster(_canKaybi, uyari);
            ArayuzYapisi.Goster(_metin, uyari);
            if (uyari)
            {
                // GDD 9.12.5: belirli bir bölüme kadar, teklif reddedilince kaybetmeden önce ikinci bir uyarı gösterilir.
                ArayuzYapisi.Metin(_baslik, Metinler.Al("pencere.emin.baslik"));
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ilk), Metinler.Al("pencere.emin.geri"));
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ikinci), Metinler.Al("pencere.emin.vazgec"));
                ArayuzYapisi.DugmeRengi(_ilk, Tema.Dugme);
                _fiyat.Yaz(null, true);
                return;
            }

            var akis = denetleyici.Akis;
            if (akis == null)
            {
                return;
            }

            // GDD 7.4.2, 9.12: ek hamle teklifi; fiyat art arda alımlarda basamaklanır.
            int fiyat = akis.TeklifFiyati;
            int bakiye = _koku.Oyuncu.Cuzdan.Bakiye;
            bool yetiyor = bakiye >= fiyat;
            ArayuzYapisi.Metin(_baslik, Metinler.Al("pencere.ek_hamle.baslik"));
            ArayuzYapisi.Metin(_hamle, Metinler.Al("pencere.ek_hamle.hamle", akis.TeklifHamlesi));
            var taslar = akis.Teklif.PaketTaslari();
            for (int i = 0; i < AzamiPaketTasi; i++)
            {
                bool dolu = i < taslar.Count;
                ArayuzYapisi.Goster(_paketTaslari[i].transform.parent, dolu);
                if (dolu)
                {
                    _paketTaslari[i].sprite = GorselKatalogu.Ozel(taslar[i])?.Sprite;
                }
            }

            ArayuzYapisi.Metin(_bakiye, bakiye.ToString());
            ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ilk), Metinler.Al("pencere.ek_hamle.satin_al"));
            ArayuzYapisi.DugmeRengi(_ilk, yetiyor ? Tema.Dugme : Tema.DugmePasif);
            _fiyat.Yaz(fiyat, yetiyor);
            ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ikinci), Metinler.Al("pencere.ek_hamle.vazgec"));
        }

        private void IlkTiklandi()
        {
            var denetleyici = _koku?.Denetleyici;
            if (denetleyici == null)
            {
                return;
            }

            if (denetleyici.IkinciUyariAcik)
            {
                denetleyici.IkinciUyaridanDon();
            }
            else
            {
                denetleyici.EkHamleSatinAl();
            }
        }

        private void IkinciTiklandi()
        {
            var denetleyici = _koku?.Denetleyici;
            if (denetleyici == null)
            {
                return;
            }

            if (denetleyici.IkinciUyariAcik)
            {
                denetleyici.TeklifiReddet();
            }
            else
            {
                denetleyici.TekliftenVazgec();
            }
        }
    }
}
