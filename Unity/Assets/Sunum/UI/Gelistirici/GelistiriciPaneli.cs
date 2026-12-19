using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using TMPro;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Gelistirici
{
    /// <summary>
    /// Geliştirici paneli (S1-24): önceki/sonraki bölüm, kapıları aç, kaydı sil, mini oyunu dene. Oyunun parçası
    /// değildir; açılışı <see cref="GelistiriciArayuzu"/> kapısından geçer (yalnız editör ve geliştirme derlemesi).
    /// Düğmeler <see cref="OyunKoku"/> ve <see cref="BolumDenetleyici"/>'deki geliştirici kısayollarını çağırır.
    /// Bölüm atlayınca panel açık kalır (art arda atlamak için); mini oyun açılırken kapanır.
    /// </summary>
    public sealed class GelistiriciPaneli : UiPencere
    {
        private OyunKoku _koku;
        private TMP_Text _bilgi;

        public override bool DisinaDokununcaKapanir => true;

        public Button OncekiDugmesi { get; private set; }

        public Button SonrakiDugmesi { get; private set; }

        public Button KapilariAcDugmesi { get; private set; }

        public Button KaydiSilDugmesi { get; private set; }

        public Button MiniOyunDugmesi { get; private set; }

        public Button KapatDugmesi { get; private set; }

        /// <summary>Deneme paketini kurar (S1-33): örnek bölümlerden, dosya yazmadan.</summary>
        public Button DenemePaketiDugmesi { get; private set; }

        /// <summary>Deneme paketinin duraklarına gitme düğmeleri: tanıtım, kurtarma, bonus, "yakında".</summary>
        public Button[] DurakDugmeleri { get; private set; }

        private DenemeDuraklari? _duraklar;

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

            ArayuzYapisi.Yazi(panel, "Baslik", tema, tema.BaslikBoyutu, tema.Metin, true).text = Metinler.Al("gelistirici.baslik");
            _bilgi = ArayuzYapisi.Yazi(panel, "Bilgi", tema, tema.KucukBoyut, tema.SolukMetin);

            OncekiDugmesi = Dugme(panel, "Onceki", "gelistirici.onceki_bolum", () => _koku?.Denetleyici.GelistiriciBolumAtla(-1));
            SonrakiDugmesi = Dugme(panel, "Sonraki", "gelistirici.sonraki_bolum", () => _koku?.Denetleyici.GelistiriciBolumAtla(1));
            KapilariAcDugmesi = Dugme(panel, "KapilariAc", "gelistirici.kapilari_ac", () => _koku?.GelistiriciKapilariAc());
            KaydiSilDugmesi = Dugme(panel, "KaydiSil", "gelistirici.kaydi_sil", () => _koku?.GelistiriciKaydiSil());
            MiniOyunDugmesi = Dugme(panel, "MiniOyun", "gelistirici.mini_oyun", MiniOyunuDene);
            DenemePaketiDugmesi = Dugme(panel, "DenemePaketi", "gelistirici.deneme_paketi", DenemePaketiniKur);
            var duraklar = ArayuzYapisi.Yatay(panel, "Duraklar", 8f);
            DurakDugmeleri = new[]
            {
                Dugme(duraklar, "Tanitim", "gelistirici.durak_tanitim", () => DurakaGit(d => d.Tanitim)),
                Dugme(duraklar, "Kurtarma", "gelistirici.durak_kurtarma", () => DurakaGit(d => d.Kurtarma)),
                Dugme(duraklar, "Bonus", "gelistirici.durak_bonus", () => DurakaGit(d => d.Bonus)),
                Dugme(duraklar, "Yakinda", "gelistirici.durak_yakinda", () => DurakaGit(d => d.Yakinda)),
            };
            KapatDugmesi = Dugme(panel, "Kapat", "gelistirici.kapat", () => Kapat("kapat"));
            ArayuzYapisi.DugmeRengi(KapatDugmesi, tema.DugmePasif);
        }

        private Button Dugme(UnityEngine.Transform ebeveyn, string ad, string anahtar, UnityEngine.Events.UnityAction tikla)
        {
            var dugme = ArayuzYapisi.Dugme(ebeveyn, ad, Tema, 96f, Tema.KucukBoyut + 4f, tikla);
            ArayuzYapisi.DugmeYazisi(dugme).text = Metinler.Al(anahtar);
            return dugme;
        }

        protected override void Gosterildi() => Yenile();

        private void Update() => Yenile();

        private void DenemePaketiniKur()
        {
            if (_koku != null)
            {
                _duraklar = DenemePaketi.GelistiriciIcinKur(_koku, DenemeKipi.Tam);
            }
        }

        private void DurakaGit(System.Func<DenemeDuraklari, int> durak)
        {
            if (_koku == null || !_duraklar.HasValue)
            {
                return;
            }

            int numara = durak(_duraklar.Value);
            if (numara > 0)
            {
                DenemePaketi.BolumeGit(_koku, numara);
            }
        }

        private void MiniOyunuDene()
        {
            if (_koku == null)
            {
                return;
            }

            // Mini oyun denetleyiciyi ve arayüzü durdurur: panel önce kapanır.
            var denetleyici = _koku.Denetleyici;
            Kapat("mini_oyun");
            denetleyici.GelistiriciMiniOyunuDene();
        }

        private void Yenile()
        {
            if (_koku == null || _bilgi == null || _koku.Oyuncu == null)
            {
                return;
            }

            if (DurakDugmeleri != null)
            {
                int[] numaralar = _duraklar.HasValue
                    ? new[] { _duraklar.Value.Tanitim, _duraklar.Value.Kurtarma, _duraklar.Value.Bonus, _duraklar.Value.Yakinda }
                    : new int[4];
                for (int i = 0; i < DurakDugmeleri.Length; i++)
                {
                    DurakDugmeleri[i].interactable = numaralar[i] > 0;
                }
            }

            var tanim = _koku.Denetleyici.Tanim;
            string en = Metinler.Al("gelistirici.en_yuksek_bolum", _koku.Oyuncu.EnYuksekBolum);
            ArayuzYapisi.Metin(_bilgi, tanim != null ? en + "\n" + Metinler.Al("bolum.baslik", tanim.Numara) : en);
        }
    }
}
