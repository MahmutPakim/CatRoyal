using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.Akis
{
    /// <summary>Sonuç ekranının üç görünümü (S1-22).</summary>
    public enum SonucGorunumu
    {
        /// <summary>Henüz sonuç yok.</summary>
        Yok,

        /// <summary>Bölüm kazanıldı: ödül satırları ve artan hamle gösterisi.</summary>
        Kazanildi,

        /// <summary>Bölüm kaybedildi ya da çıkıldı: can düştü mü, yeniden dene.</summary>
        Kaybedildi,

        /// <summary>Olası hamle kalmadı: bölüm can düşmeden baştan başlatılır (AK-13 A).</summary>
        BastanBaslatilacak,
    }

    /// <summary>
    /// Sonuç ekranı (S1-22; GDD 7.6.2, 9.12): kazanma, kayıp ve baştan başlatma ayrı başlık, renk ve düğmelerle
    /// görünür. Kazanınca kalan hamleler sayılarak ödüle dönüşür (artan hamle gösterisi): hamle sayacı sıfıra
    /// iner, para ödülü sonuçtaki değere çıkar. Ekrana dokununca ya da geri tuşuyla gösteri atlanır. Tahtadaki taşların
    /// patlama gösterisini denetleyici oynatır (oyun aşamasında); bu ekran onun ardından gelir. Sonuç
    /// <see cref="BolumDenetleyici.Sonuc"/>'tan okunur; kural içermez.
    /// </summary>
    public sealed class SonucEkrani : UiEkrani
    {
        /// <summary>Gösterinin hamle başına süresi; parametre tablosunda bu ad varsa oradan okunur.</summary>
        public const string AdimSuresiParametresi = "sunum_artan_hamle_adim_suresi";

        private const float VarsayilanAdimSuresi = 0.12f;

        private OyunKoku _koku;
        private Button _dokunma;
        private TMP_Text _baslik;
        private TMP_Text _kalanHamle;
        private TMP_Text _para;
        private TMP_Text _yildiz;
        private TMP_Text _sezon;
        private TMP_Text _haftalik;
        private TMP_Text _seri;
        private TMP_Text _aciklama;
        private TMP_Text _paraCan;
        private TMP_Text _ipucu;
        private Button _birinci;
        private Button _ikinci;

        private int _toplamHamle;
        private float _gecen;
        private float _adimSuresi = VarsayilanAdimSuresi;
        private bool _gosteriSuruyor;

        /// <summary>Hangi görünümde (kazanma, kayıp, baştan başlatma).</summary>
        public SonucGorunumu Gorunum { get; private set; }

        /// <summary>Artan hamle gösterisi sürüyor mu?</summary>
        public bool GosteriSuruyor => _gosteriSuruyor;

        /// <summary>Gösterinin şu an gösterdiği kalan hamle.</summary>
        public int GosterilenKalanHamle => Gorunum == SonucGorunumu.Kazanildi ? Mathf.Max(0, _toplamHamle - GecenAdim()) : 0;

        public string BaslikMetni => _baslik.text;

        public string ParaMetni => _para.gameObject.activeSelf ? _para.text : null;

        /// <summary>Ekranın tamamını kaplayan dokunma yüzeyi (gösteriyi atlar).</summary>
        public Button DokunmaYuzeyi => _dokunma;

        /// <summary>Kazanınca "sonraki bölüm"; kayıpta "yeniden dene"; baştan başlatmada "baştan başlat".</summary>
        public Button BirinciDugme => _birinci;

        /// <summary>Yalnız kazanınca: "yeniden oyna".</summary>
        public Button IkinciDugme => _ikinci;

        public void Hazirla(OyunKoku koku) => _koku = koku;

        protected override void Olustur()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);

            // Dokunma yüzeyi en arkada: düğmeler üstte durur, boşluğa dokunmak gösteriyi atlar.
            var yuzey = UiAraclari.Ac("Dokunma", Icerik);
            var resim = yuzey.gameObject.AddComponent<Image>();
            resim.color = Color.clear;
            resim.raycastTarget = true;
            _dokunma = yuzey.gameObject.AddComponent<Button>();
            _dokunma.transition = Selectable.Transition.None;
            _dokunma.onClick.AddListener(Atla);

            int kenar = Mathf.RoundToInt(tema.KenarBoslugu);
            var sutun = ArayuzYapisi.Dikey(Icerik, "Sutun", tema.Aralik, new RectOffset(kenar, kenar, kenar * 3, kenar), false);
            UiAraclari.Doldur(sutun);
            sutun.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            _baslik = ArayuzYapisi.Yazi(sutun, "Baslik", tema, tema.BaslikBoyutu + 8f, tema.Metin, true);
            _kalanHamle = ArayuzYapisi.Yazi(sutun, "KalanHamle", tema, tema.GovdeBoyutu, tema.Metin);
            _para = ArayuzYapisi.Yazi(sutun, "Para", tema, tema.GovdeBoyutu, tema.Vurgu, true);
            _yildiz = ArayuzYapisi.Yazi(sutun, "Yildiz", tema, tema.GovdeBoyutu, tema.Vurgu);
            _sezon = ArayuzYapisi.Yazi(sutun, "SezonPuani", tema, tema.KucukBoyut, tema.SolukMetin);
            _haftalik = ArayuzYapisi.Yazi(sutun, "HaftalikPuani", tema, tema.KucukBoyut, tema.SolukMetin);
            _seri = ArayuzYapisi.Yazi(sutun, "Seri", tema, tema.KucukBoyut, tema.Olumlu);
            _aciklama = ArayuzYapisi.Yazi(sutun, "Aciklama", tema, tema.GovdeBoyutu, tema.Metin);
            _paraCan = ArayuzYapisi.Yazi(sutun, "ParaCan", tema, tema.KucukBoyut, tema.SolukMetin);
            _ipucu = ArayuzYapisi.Yazi(sutun, "Ipucu", tema, tema.KucukBoyut, tema.SolukMetin);

            // Düğmeler altta, üst sütundan ayrı.
            var alt = ArayuzYapisi.Dikey(Icerik, "Alt", tema.Aralik * 0.5f, new RectOffset(kenar, kenar, 0, kenar), true);
            ArayuzYapisi.AltaYapistir(alt);
            _birinci = ArayuzYapisi.Dugme(alt, "Birinci", tema, tema.DugmeYuksekligi, tema.GovdeBoyutu, BirinciTiklandi);
            _ikinci = ArayuzYapisi.Dugme(alt, "Ikinci", tema, 100f, tema.KucukBoyut + 4f, IkinciTiklandi);
            ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_ikinci), Metinler.Al("sonuc.yeniden_oyna"));
        }

        protected override void Gosterildi()
        {
            _gecen = 0f;
            _adimSuresi = VarsayilanAdimSuresi;
            var d = _koku != null ? _koku.Denetleyici : null;
            if (_koku != null && _koku.Veri != null && _koku.Veri.Parametreler.Var(AdimSuresiParametresi))
            {
                _adimSuresi = Mathf.Max(0.01f, (float)_koku.Veri.Parametreler.Sayi(AdimSuresiParametresi));
            }

            var sonuc = d?.Sonuc;
            var oturum = d?.Oturum;
            if (sonuc == null || oturum == null)
            {
                Gorunum = SonucGorunumu.Yok;
            }
            else if (sonuc.Kazanildi)
            {
                Gorunum = SonucGorunumu.Kazanildi;
            }
            else
            {
                Gorunum = oturum.Durum == BolumDurumu.BastanBaslatilmali ? SonucGorunumu.BastanBaslatilacak : SonucGorunumu.Kaybedildi;
            }

            _toplamHamle = Gorunum == SonucGorunumu.Kazanildi ? Mathf.Max(0, sonuc.KalanHamle) : 0;
            _gosteriSuruyor = _toplamHamle > 0;
            Yenile();
        }

        private void Update()
        {
            if (_gosteriSuruyor)
            {
                _gecen += Time.unscaledDeltaTime;
                if (GecenAdim() >= _toplamHamle)
                {
                    _gosteriSuruyor = false;
                }
            }

            Yenile();
        }

        public override bool GeriIstendi()
        {
            if (_gosteriSuruyor)
            {
                Atla();
                return true;
            }

            return false;
        }

        /// <summary>Gösteriyi atlar: sayaçlar hemen son değerine gelir (GDD 7.6.2).</summary>
        public void Atla()
        {
            if (_gosteriSuruyor)
            {
                _gosteriSuruyor = false;
                _gecen = _toplamHamle * _adimSuresi;
                Yenile();
            }
        }

        private int GecenAdim() => Mathf.Min(_toplamHamle, Mathf.FloorToInt(_gecen / _adimSuresi));

        private void Yenile()
        {
            if (_koku == null || _baslik == null)
            {
                return;
            }

            var tema = Tema;
            var sonuc = _koku.Denetleyici?.Sonuc;
            var oyuncu = _koku.Oyuncu;
            bool dolu = Gorunum != SonucGorunumu.Yok && sonuc != null && oyuncu != null;
            foreach (var yazi in new[] { _baslik, _kalanHamle, _para, _yildiz, _sezon, _haftalik, _seri, _aciklama, _paraCan, _ipucu })
            {
                ArayuzYapisi.Goster(yazi, dolu);
            }

            ArayuzYapisi.Goster(_birinci, dolu);
            ArayuzYapisi.Goster(_ikinci, dolu && Gorunum == SonucGorunumu.Kazanildi);
            if (!dolu)
            {
                return;
            }

            bool kazanildi = Gorunum == SonucGorunumu.Kazanildi;
            bool bitti = !_gosteriSuruyor;

            // Başlık ve renk: üç görünüm ilk bakışta ayrılır.
            switch (Gorunum)
            {
                case SonucGorunumu.Kazanildi:
                    ArayuzYapisi.Metin(_baslik, Metinler.Al("sonuc.kazanildi"));
                    _baslik.color = tema.Olumlu;
                    break;
                case SonucGorunumu.BastanBaslatilacak:
                    ArayuzYapisi.Metin(_baslik, Metinler.Al("sonuc.hamle_yok"));
                    _baslik.color = tema.Vurgu;
                    break;
                default:
                    ArayuzYapisi.Metin(_baslik, Metinler.Al("sonuc.kaybedildi"));
                    _baslik.color = tema.Olumsuz;
                    break;
            }

            ArayuzYapisi.Goster(_kalanHamle, kazanildi);
            ArayuzYapisi.Goster(_para, kazanildi);
            ArayuzYapisi.Goster(_yildiz, kazanildi && bitti);
            ArayuzYapisi.Goster(_sezon, kazanildi && bitti && sonuc.SezonHatPuani > 0);
            ArayuzYapisi.Goster(_haftalik, kazanildi && bitti && sonuc.HaftalikHatPuani > 0);
            ArayuzYapisi.Goster(_seri, kazanildi && bitti);
            ArayuzYapisi.Goster(_aciklama, !kazanildi);
            ArayuzYapisi.Goster(_ipucu, _gosteriSuruyor);
            ArayuzYapisi.Goster(_birinci, bitti);
            ArayuzYapisi.Goster(_ikinci, kazanildi && bitti);

            if (kazanildi)
            {
                // Artan hamle gösterisi: kalan hamle sıfıra iner, para ödülü sonuçtaki değere çıkar.
                float oran = _toplamHamle > 0 ? 1f - ((float)GosterilenKalanHamle / _toplamHamle) : 1f;
                ArayuzYapisi.Metin(_kalanHamle, Metinler.Al("sonuc.kalan_hamle", GosterilenKalanHamle));
                ArayuzYapisi.Metin(_para, Metinler.Al("sonuc.para", Mathf.RoundToInt(sonuc.Para * oran)));
                ArayuzYapisi.Metin(_yildiz, Metinler.Al("sonuc.yildiz", sonuc.Yildiz));
                ArayuzYapisi.Metin(_sezon, Metinler.Al("sonuc.sezon_puani", sonuc.SezonHatPuani));
                ArayuzYapisi.Metin(_haftalik, Metinler.Al("sonuc.haftalik_puani", sonuc.HaftalikHatPuani));
                ArayuzYapisi.Metin(_seri, Metinler.Al("sonuc.seri", oyuncu.KazanmaSerisi));
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_birinci), Metinler.Al("sonuc.sonraki"));
            }
            else if (Gorunum == SonucGorunumu.BastanBaslatilacak)
            {
                ArayuzYapisi.Metin(_aciklama, Metinler.Al("sonuc.bastan_aciklama"));
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_birinci), Metinler.Al("sonuc.bastan_baslat"));
            }
            else
            {
                ArayuzYapisi.Metin(_aciklama, Metinler.Al(sonuc.CanDustu ? "sonuc.can_gitti" : "sonuc.can_gitmedi"));
                ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_birinci), Metinler.Al("sonuc.yeniden_dene"));
            }

            ArayuzYapisi.Metin(_paraCan, ArayuzYapisi.ParaVeCan(oyuncu, _koku.Simdi));
            ArayuzYapisi.Metin(_ipucu, Metinler.Al("sonuc.dokun_atla"));
        }

        private void BirinciTiklandi()
        {
            var d = _koku?.Denetleyici;
            if (d == null)
            {
                return;
            }

            if (Gorunum == SonucGorunumu.Kazanildi)
            {
                d.SonrakiBolumeGec();
            }
            else
            {
                d.BolumuYinele();
            }
        }

        private void IkinciTiklandi()
        {
            if (Gorunum == SonucGorunumu.Kazanildi)
            {
                _koku?.Denetleyici?.BolumuYinele();
            }
        }
    }
}
