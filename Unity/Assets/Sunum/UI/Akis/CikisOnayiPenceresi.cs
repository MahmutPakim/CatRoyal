using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>
    /// Çıkış onayı (S1-21; GDD 9.1.3): başlamış bir bölümden çıkmak kayıp sayılır. Pencereyi denetleyicinin
    /// <see cref="BolumDenetleyici.CikisOnayiAcik"/> durumu açar ve kapatır (<see cref="AkisArayuzu"/>); düğmeler
    /// yalnız denetleyiciye istek iletir. Geri tuşu "devam et"tir.
    /// </summary>
    public sealed class CikisOnayiPenceresi : UiPencere
    {
        private OyunKoku _koku;
        private Button _devam;
        private Button _cik;
        private RectTransform _canKaybi;
        private TMP_Text _metin;
        private KralKarakteri _kral;

        public override bool GeriIleKapanir => false;

        public Button DevamDugmesi => _devam;

        public Button CikDugmesi => _cik;

        public void Hazirla(OyunKoku koku)
        {
            _koku = koku;

            // Kurtarma bölümünden çıkmak can götürmez (GDD 10.2.8); kral zaten arkadaki sahnededir.
            bool kurtarma = koku.Denetleyici?.Oturum?.Tehlike != null;
            ArayuzYapisi.Goster(_canKaybi, !kurtarma);
            if (_kral != null)
            {
                ArayuzYapisi.Goster(_kral, !kurtarma);
            }

            ArayuzYapisi.Metin(_metin, Metinler.Al(kurtarma ? "kurtarma.cikis" : "pencere.cikis.metin"));
        }

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var panel = ArayuzYapisi.PencerePaneli(Icerik, tema);

            _kral = ArayuzYapisi.PencereKrali(panel, tema, KralHali.Uzgun);
            ArayuzYapisi.PencereBasligi(panel, tema).text = Metinler.Al("pencere.cikis.baslik");
            _canKaybi = ArayuzYapisi.CanKaybi(panel, tema);
            _metin = ArayuzYapisi.Yazi(panel, "Metin", tema, tema.GovdeBoyutu, tema.Metin);
            _metin.text = Metinler.Al("pencere.cikis.metin");

            _devam = ArayuzYapisi.Dugme(panel, "Devam", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, Devam);
            ArayuzYapisi.DugmeYazisi(_devam).text = Metinler.Al("pencere.cikis.devam");
            _cik = ArayuzYapisi.Dugme(panel, "Cik", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, Cik);
            ArayuzYapisi.DugmeYazisi(_cik).text = Metinler.Al("pencere.cikis.cik");
            ArayuzYapisi.DugmeRengi(_cik, tema.Olumsuz);
        }

        public override bool GeriIstendi()
        {
            Devam();
            return true;
        }

        private void Devam()
        {
            if (_koku != null)
            {
                _koku.Denetleyici.CikistanVazgec();
            }
        }

        private void Cik()
        {
            if (_koku != null)
            {
                _koku.Denetleyici.CikisiOnayla();
            }
        }
    }
}
