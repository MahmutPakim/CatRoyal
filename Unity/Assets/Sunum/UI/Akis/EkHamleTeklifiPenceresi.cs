using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Sunum.Cati;
using TMPro;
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
        private OyunKoku _koku;
        private TMP_Text _baslik;
        private TMP_Text _metin;
        private Button _ilk;
        private Button _ikinci;

        public override bool GeriIleKapanir => false;

        /// <summary>İkinci uyarı kipinde mi?</summary>
        public bool IkinciUyariKipinde => _koku != null && _koku.Denetleyici.IkinciUyariAcik;

        /// <summary>Teklifte "satın al", uyarıda "geri dön".</summary>
        public Button IlkDugme => _ilk;

        /// <summary>Teklifte "vazgeç", uyarıda "vazgeç" (teklifi reddeder).</summary>
        public Button IkinciDugme => _ikinci;

        public string BaslikMetni => _baslik.text;

        public string GovdeMetni => _metin.text;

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

            _baslik = ArayuzYapisi.Yazi(panel, "Baslik", tema, tema.BaslikBoyutu, tema.Metin, true);
            _metin = ArayuzYapisi.Yazi(panel, "Metin", tema, tema.GovdeBoyutu, tema.Metin);
            _ilk = ArayuzYapisi.Dugme(panel, "Ilk", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, IlkTiklandi);
            _ikinci = ArayuzYapisi.Dugme(panel, "Ikinci", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, IkinciTiklandi);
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
            if (denetleyici.IkinciUyariAcik)
            {
                // GDD 9.12.5: belirli bir bölüme kadar, teklif reddedilince kaybetmeden önce ikinci bir uyarı gösterilir.
                ArayuzYapisi.Metin(_baslik, Metinler.Al("pencere.emin.baslik"));
                ArayuzYapisi.Metin(_metin, Metinler.Al("pencere.emin.metin"));
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ilk), Metinler.Al("pencere.emin.geri"));
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ikinci), Metinler.Al("pencere.emin.vazgec"));
                ArayuzYapisi.DugmeRengi(_ikinci, Tema.Olumsuz);
                return;
            }

            var akis = denetleyici.Akis;
            if (akis == null)
            {
                return;
            }

            // GDD 7.4.2, 9.12: ek hamle teklifi; fiyat art arda alımlarda basamaklanır.
            int hamle = akis.TeklifHamlesi;
            int fiyat = akis.TeklifFiyati;
            int tasSayisi = akis.Teklif.PaketTaslari().Count;
            int bakiye = _koku.Oyuncu.Cuzdan.Bakiye;
            ArayuzYapisi.Metin(_baslik, Metinler.Al("pencere.ek_hamle.baslik"));
            ArayuzYapisi.Metin(
                _metin,
                tasSayisi > 0
                    ? Metinler.Al("pencere.ek_hamle.metin_tasli", hamle, tasSayisi, fiyat, bakiye)
                    : Metinler.Al("pencere.ek_hamle.metin", hamle, fiyat, bakiye));
            ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ilk), Metinler.Al("pencere.ek_hamle.satin_al", fiyat));
            ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ikinci), Metinler.Al("pencere.ek_hamle.vazgec"));
            ArayuzYapisi.DugmeRengi(_ikinci, Tema.Dugme);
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
