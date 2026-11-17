using CatRoyal.Sunum.Cati;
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

        public override bool GeriIleKapanir => false;

        public Button DevamDugmesi => _devam;

        public Button CikDugmesi => _cik;

        public void Hazirla(OyunKoku koku) => _koku = koku;

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var panel = ArayuzYapisi.PencerePaneli(Icerik, tema);

            ArayuzYapisi.Yazi(panel, "Baslik", tema, tema.BaslikBoyutu, tema.Metin, true).text = Metinler.Al("pencere.cikis.baslik");
            ArayuzYapisi.Yazi(panel, "Metin", tema, tema.GovdeBoyutu, tema.Metin).text = Metinler.Al("pencere.cikis.metin");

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
