using CatRoyal.Cekirdek.MiniOyun;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using TMPro;
using UnityEngine.UI;

namespace CatRoyal.Sunum.MiniOyun
{
    /// <summary>
    /// Mini oyunun kazanma/kaybetme penceresi (S1-25; GDD 10.8.5): kral, başlık, atış sayısı ve "Devam". Devam masayı
    /// kapatır; sonucu çekirdek işler (kurtarma bölümünde sonuç ekranı gelir). Geri tuşu da devam eder.
    /// </summary>
    public sealed class MiniOyunSonucPenceresi : UiPencere
    {
        private FirlatBirlestirSahnesi _sahne;
        private KralKarakteri _kral;
        private TMP_Text _baslik;
        private TMP_Text _atis;
        private Button _devam;

        public override bool GeriIleKapanir => false;

        public Button DevamDugmesi => _devam;

        internal string BaslikMetni => _baslik.text;

        internal void Hazirla(FirlatBirlestirSahnesi sahne) => _sahne = sahne;

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var panel = ArayuzYapisi.PencerePaneli(Icerik, tema);
            _kral = ArayuzYapisi.PencereKrali(panel, tema, KralHali.Bekliyor);
            _baslik = ArayuzYapisi.PencereBasligi(panel, tema);
            _atis = ArayuzYapisi.Yazi(panel, "Atis", tema, tema.GovdeBoyutu, tema.Metin);
            _devam = ArayuzYapisi.Dugme(panel, "Devam", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, Devam);
            ArayuzYapisi.DugmeYazisi(_devam).text = Metinler.Al("minioyun.devam");
        }

        protected override void Gosterildi()
        {
            var oyun = _sahne != null ? _sahne.Oyun : null;
            if (oyun == null)
            {
                return;
            }

            bool kazanildi = oyun.Durum == MiniOyunDurumu.Kazanildi;
            Sesler.Cal(kazanildi ? Sesler.Kazanma : Sesler.Kaybetme);
            _kral?.Sifirla(kazanildi ? KralHali.Sevinc : KralHali.Uzgun);
            _baslik.text = Metinler.Al(kazanildi ? "minioyun.kazanildi" : "minioyun.kaybedildi");
            _atis.text = Metinler.Al("minioyun.atis_sayisi", oyun.AtisSayisi);
        }

        public override bool GeriIstendi()
        {
            Devam();
            return true;
        }

        private void Devam()
        {
            var sahne = _sahne;
            _sahne = null;
            Kapat("devam");
            if (sahne != null)
            {
                sahne.Kapat();
            }
        }
    }
}
