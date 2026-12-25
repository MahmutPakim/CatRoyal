using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>
    /// "Olası hamle kalmadı" (S1-21; GDD 7.5, AK-13): karıştırma da çözmedi, bölüm can düşmeden baştan başlatılır.
    /// Denetleyici bu durumda sonuç aşamasına geçer; pencere sonuç ekranının boş arka planı üstünde açılır ve baştan
    /// başlatmayı sunar. Geri tuşu da baştan başlatır (başka çıkış yoktur).
    /// </summary>
    public sealed class OlasiHamleKalmadiPenceresi : UiPencere
    {
        private OyunKoku _koku;
        private Button _bastan;

        public override bool GeriIleKapanir => false;

        public Button BastanDugmesi => _bastan;

        public void Hazirla(OyunKoku koku) => _koku = koku;

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var panel = ArayuzYapisi.PencerePaneli(Icerik, tema);

            ArayuzYapisi.PencereKrali(panel, tema, KralHali.Korku);
            ArayuzYapisi.PencereBasligi(panel, tema).text = Metinler.Al("sonuc.hamle_yok");
            ArayuzYapisi.Yazi(panel, "Metin", tema, tema.GovdeBoyutu, tema.Metin).text = Metinler.Al("sonuc.bastan_aciklama");

            _bastan = ArayuzYapisi.Dugme(panel, "Bastan", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, BastanBaslat);
            ArayuzYapisi.DugmeYazisi(_bastan).text = Metinler.Al("sonuc.bastan_baslat");
        }

        public override bool GeriIstendi()
        {
            BastanBaslat();
            return true;
        }

        private void BastanBaslat()
        {
            if (_koku != null)
            {
                _koku.Denetleyici.BolumuYinele();
            }
        }
    }
}
