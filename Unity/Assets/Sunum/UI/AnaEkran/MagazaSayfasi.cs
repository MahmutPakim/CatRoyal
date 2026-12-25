using System.Collections.Generic;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Mağaza sekmesi (GDD 9.3.3, 9.1.6): kazanılan parayla can dolumu, başlangıç takviyeleri ve oyun içi araçlar.
    /// Gerçek parayla satış yoktur.
    /// </summary>
    public sealed class MagazaSayfasi : AnaSayfa
    {
        private static readonly TakviyeTuru[] Baslangic = { TakviyeTuru.Cizgi, TakviyeTuru.Bomba, TakviyeTuru.RenkKuresi };
        private static readonly TakviyeTuru[] Araclar = { TakviyeTuru.TekHucre, TakviyeTuru.Satir, TakviyeTuru.Sutun, TakviyeTuru.Karistirma };

        private sealed class UrunKarti
        {
            public TakviyeTuru Tur;
            public RectTransform SimgeAlani;
            public Image Simge;
            public Image Kilit;
            public TMP_Text Adet;
            public Button Dugme;
            public TMP_Text Kapi;
        }

        private readonly List<UrunKarti> _urunler = new List<UrunKarti>();
        private Button _canDugmesi;
        private TMP_Text _canYazisi;
        private RectTransform _canSimgesi;

        protected override void Olustur()
        {
            SayfaBasligi(Metinler.Al("sekme.magaza"));
            var liste = Liste(150f, 6f, out _);
            CanKartiKur(liste);
            AnaParcalar.BolumBasligi(liste, Tema, Metinler.Al("magaza.baslangic"));
            UrunSatiri(liste, Baslangic, 0, 3, 430f, 0);
            AnaParcalar.BolumBasligi(liste, Tema, Metinler.Al("magaza.araclar"));
            UrunSatiri(liste, Araclar, 0, 2, 400f, 3);
            UrunSatiri(liste, Araclar, 2, 2, 400f, 5);
        }

        private void CanKartiKur(RectTransform liste)
        {
            var kart = Kart(AnaParcalar.Satir(liste, "CanKarti", 250f));
            BelirmeEfekti.Ekle(kart, 0.05f, 0.7f);
            _canSimgesi = AnaParcalar.Kutu(kart, "Simge", new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(186f, 186f));
            AnaParcalar.Resim(_canSimgesi, Tema.Gorsel(UiAnahtarlari.SimgeKalp));
            AnaParcalar.Yazi(AnaParcalar.Alan(kart, "Ad", 0.27f, 0.52f, 0.66f, 0.82f), Tema, Metinler.Al("magaza.can"), 48f, Tema.Metin, TextAlignmentOptions.MidlineLeft);
            _canYazisi = AnaParcalar.Yazi(AnaParcalar.Alan(kart, "Durum", 0.27f, 0.22f, 0.66f, 0.50f), Tema, string.Empty, 34f, Tema.SolukMetin, TextAlignmentOptions.MidlineLeft);
            var alan = AnaParcalar.Kutu(kart, "DugmeAlani", new Vector2(1f, 0.5f), new Vector2(-50f, 0f), new Vector2(270f, 124f));
            _canDugmesi = AnaParcalar.Dugme(alan, "CanDoldur", Tema, DugmeTuru.Yesil, Koku.Veri != null ? Koku.CanDolumFiyati.ToString() : string.Empty, 46f, CanDoldur);
            AnaParcalar.DugmeSimgesi(_canDugmesi, Tema, UiAnahtarlari.SimgePara, 66f);
        }

        private void UrunSatiri(RectTransform liste, TakviyeTuru[] turler, int bas, int sayi, float boy, int sira)
        {
            var satir = AnaParcalar.Satir(liste, "Urunler", boy);
            float bosluk = 0.02f, en = (1f - (bosluk * (sayi - 1))) / sayi;
            for (int i = 0; i < sayi; i++)
            {
                float x = i * (en + bosluk);
                var kart = Kart(AnaParcalar.Alan(satir, "Urun_" + turler[bas + i], x, 0f, x + en, 1f));
                BelirmeEfekti.Ekle(kart, 0.1f + (0.05f * (sira + i)), 0.6f);
                _urunler.Add(UrunKur(kart, turler[bas + i]));
            }
        }

        private UrunKarti UrunKur(RectTransform kart, TakviyeTuru tur)
        {
            var orta = new Vector2(0.5f, 0.5f);
            var urun = new UrunKarti { Tur = tur };
            var isik = AnaParcalar.Kutu(kart, "Isik", new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(250f, 250f), orta);
            AnaParcalar.Resim(isik, SunumDokulari.YumusakNokta).color = new Color(0.95f, 0.75f, 1f, 0.35f);
            urun.SimgeAlani = AnaParcalar.Kutu(kart, "Simge", new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(168f, 168f), orta);
            urun.Simge = AnaParcalar.Resim(urun.SimgeAlani, Tema.Gorsel(AnaParcalar.TakviyeSimgesi(tur)));
            urun.Kilit = AnaParcalar.Resim(
                AnaParcalar.Kutu(kart, "Kilit", new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(96f, 96f), orta), Tema.Gorsel(UiAnahtarlari.SimgeKilit));
            var adet = AnaParcalar.Kutu(kart, "AdetHapi", new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(92f, 54f));
            AnaParcalar.Zemin(adet, Tema, UiAnahtarlari.CubukYuva, Tema.Arkaplan);
            urun.Adet = AnaParcalar.Yazi(AnaParcalar.Alan(adet, "Adet", 0.1f, 0.08f, 0.9f, 0.92f), Tema, string.Empty, 34f, Tema.Vurgu);
            AnaParcalar.Yazi(AnaParcalar.Kutu(kart, "Ad", new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(270f, 46f)), Tema, MetinAdlari.Takviye(tur), 38f, Tema.Metin);
            var alan = AnaParcalar.Kutu(kart, "DugmeAlani", new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(232f, 104f));
            int? fiyat = Koku.Oyuncu?.Magaza.Fiyat(tur);
            urun.Dugme = AnaParcalar.Dugme(alan, "Al_" + tur, Tema, DugmeTuru.Yesil, fiyat?.ToString() ?? string.Empty, 44f, () => Al(urun));
            AnaParcalar.DugmeSimgesi(urun.Dugme, Tema, UiAnahtarlari.SimgePara, 60f);
            urun.Kapi = AnaParcalar.Yazi(AnaParcalar.Kutu(kart, "Kapi", new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(260f, 60f)), Tema, string.Empty, 34f, Tema.SolukMetin);
            return urun;
        }

        public override void Yenile()
        {
            if (Oyuncu == null)
            {
                return;
            }

            var simdi = Koku.Simdi;
            var can = Oyuncu.Can;
            bool sinirsiz = can.SinirsizAktif(simdi);
            bool dolu = sinirsiz || !can.SonrakiCanaKalan(simdi).HasValue;
            ArayuzYapisi.Metin(_canYazisi, Metinler.Al(sinirsiz ? "magaza.can_sinirsiz" : dolu ? "magaza.can_dolu" : "magaza.can_doldur"));
            ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(_canDugmesi), Koku.CanDolumFiyati.ToString());
            Boya(_canDugmesi, !dolu, Koku.CanDolumFiyati);
            foreach (var urun in _urunler)
            {
                bool acik = Oyuncu.Kapilar.TakviyeAcik(urun.Tur, Oyuncu.EnYuksekBolum);
                int? fiyat = Oyuncu.Magaza.Fiyat(urun.Tur);
                ArayuzYapisi.Metin(urun.Adet, "x" + Oyuncu.Envanter.Adet(urun.Tur));
                urun.Simge.color = acik ? Color.white : new Color(0.5f, 0.44f, 0.6f);
                urun.Kilit.gameObject.SetActive(!acik);
                urun.Dugme.gameObject.SetActive(acik && fiyat.HasValue);
                ArayuzYapisi.Metin(urun.Kapi, acik ? string.Empty : Metinler.Al("ana.kilit_uzun", KapiBolumu(urun.Tur)));
                if (fiyat.HasValue)
                {
                    ArayuzYapisi.Metin(ArayuzYapisi.DugmeYazisi(urun.Dugme), fiyat.Value.ToString());
                    Boya(urun.Dugme, true, fiyat.Value);
                }
            }
        }

        private void Boya(Button dugme, bool satista, int fiyat) =>
            UiSusu.Boya(dugme, Tema, satista && Oyuncu.Cuzdan.Bakiye >= fiyat ? DugmeTuru.Yesil : DugmeTuru.Gri);

        private int KapiBolumu(TakviyeTuru tur)
        {
            switch (tur)
            {
                case TakviyeTuru.TekHucre: return Oyuncu.Kapilar.AcilisBolumu(MetaParametreAdlari.AcilisTekHucreAraci);
                case TakviyeTuru.Satir: return Oyuncu.Kapilar.AcilisBolumu(MetaParametreAdlari.AcilisSatirAraci);
                case TakviyeTuru.Sutun: return Oyuncu.Kapilar.AcilisBolumu(MetaParametreAdlari.AcilisSutunAraci);
                case TakviyeTuru.Karistirma: return Oyuncu.Kapilar.AcilisBolumu(MetaParametreAdlari.AcilisKaristirmaAraci);
                default: return Oyuncu.Kapilar.AcilisBolumu(MetaParametreAdlari.AcilisBaslangicTakviyeleri);
            }
        }

        private void Al(UrunKarti urun)
        {
            if (Koku.SatinAl(urun.Tur))
            {
                Alindi(urun.SimgeAlani);
            }
            else
            {
                Sesler.Cal(Sesler.Gecersiz);
            }
        }

        private void CanDoldur()
        {
            var simdi = Koku.Simdi;
            if (Oyuncu.Can.SinirsizAktif(simdi) || !Oyuncu.Can.SonrakiCanaKalan(simdi).HasValue)
            {
                Koku.Bildir(Metinler.Al("magaza.can_zaten"));
                return;
            }

            if (Koku.CanlariDoldur())
            {
                Alindi(_canSimgesi);
            }
            else
            {
                Sesler.Cal(Sesler.Gecersiz);
            }
        }

        private void Alindi(RectTransform simge)
        {
            Koku.Kaydet();
            Sesler.Cal(Sesler.Para);
            Arayuz.Ucanlar.Pirilti(simge.position, 190f, Tema.Gorsel(UiAnahtarlari.SimgeYildiz), 14);
            BelirmeEfekti.Ekle(simge, 0f, 1.35f);
            Arayuz.Yenile();
        }
    }
}
