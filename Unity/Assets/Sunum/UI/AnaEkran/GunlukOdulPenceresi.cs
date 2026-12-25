using System;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Günlük ödül penceresi (GDD 9.5): haftanın yedi günü, alınmışlar işaretli, bugünkü parlak. "Topla" ödülü verir ve
    /// ödül penceresini açtırır; bugünkü alındıysa sonraki ödüle kalan süre yazar.
    /// </summary>
    public sealed class GunlukOdulPenceresi : UiPencere
    {
        private const int GunSayisi = 7;

        private OyunKoku _koku;
        private Action<OdulPaketi> _verildi;
        private TMP_Text _dugmeYazisi;
        private Button _dugme;
        private bool _alinabilir;

        public override bool DisinaDokununcaKapanir => true;

        internal void Hazirla(OyunKoku koku, Action<OdulPaketi> verildi)
        {
            _koku = koku;
            _verildi = verildi;
        }

        /// <summary>İçerik oyuncunun durumuna bağlıdır; <see cref="Hazirla"/>'dan sonra, gösterilince kurulur.</summary>
        protected override void Gosterildi()
        {
            var tema = Tema;
            ArayuzYapisi.IcerigiTemizle(Icerik);
            var orta = new Vector2(0.5f, 0.5f);
            var panel = AnaParcalar.Kutu(Icerik, "Panel", orta, Vector2.zero, new Vector2(980f, 1070f));
            AnaParcalar.Zemin(panel, tema, UiAnahtarlari.Panel, tema.Panel, dokunmaTutar: true);
            PencereParcalari.Baslik(panel, tema, Metinler.Al("gunluk.baslik"));
            PencereParcalari.KapatDugmesi(panel, tema, () => Kapat("kapat"));

            var aciklama = AnaParcalar.Kutu(panel, "Aciklama", new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(840f, 52f));
            AnaParcalar.Yazi(aciklama, tema, Metinler.Al("gunluk.aciklama"), tema.KucukBoyut * 1.05f, tema.Metin);

            var simdi = _koku.Simdi;
            var gunluk = _koku.Oyuncu.GunlukOdul;
            _alinabilir = gunluk.Alinabilir(simdi, _koku.Oyuncu.EnYuksekBolum);
            var (set, alinan) = gunluk.Hafta(simdi);
            const float En = 202f, BoyKart = 300f, Aralik = 16f;
            for (int gun = 0; gun < GunSayisi; gun++)
            {
                bool son = gun == GunSayisi - 1;
                int satir = gun / 4, sutun = gun % 4;
                float en = son ? (En * 2f) + Aralik : En;
                var kart = AnaParcalar.Kutu(
                    panel, "Gun" + (gun + 1), new Vector2(0.5f, 1f),
                    new Vector2((-((En * 4f) + (Aralik * 3f)) * 0.5f) + (sutun * (En + Aralik)) + (en * 0.5f), -190f - (satir * (BoyKart + Aralik))),
                    new Vector2(en, BoyKart));
                GunKur(kart, tema, gun, set, alinan, en);
            }

            var alt = AnaParcalar.Kutu(panel, "Alt", new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(600f, 160f));
            _dugme = AnaParcalar.Dugme(alt, "GunlukTopla", tema, _alinabilir ? DugmeTuru.Yesil : DugmeTuru.Gri, string.Empty, tema.BaslikBoyutu, Topla);
            _dugmeYazisi = ArayuzYapisi.DugmeYazisi(_dugme);
            if (_alinabilir)
            {
                ParlamaEfekti.Ekle(_dugme, tema);
                BelirmeEfekti.Ekle(alt, 0.35f, 0.5f, 0.02f);
            }

            Guncelle();
        }

        private void GunKur(RectTransform kart, UiTema tema, int gun, int set, int alinan, float en)
        {
            bool alindi = gun < alinan;
            bool bugun = _alinabilir && gun == alinan;
            BelirmeEfekti.Ekle(kart, 0.05f + (gun * 0.04f), 0.5f, bugun ? 0.018f : 0f);
            if (bugun)
            {
                var isik = AnaParcalar.Kutu(kart, "Isik", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(en * 1.9f, en * 1.9f));
                AnaParcalar.Resim(isik, SunumDokulari.YumusakNokta).color = new Color(1f, 0.85f, 0.35f, 0.75f);
            }

            var govde = UiAraclari.Ac("Govde", kart);
            AnaParcalar.Zemin(govde, tema, bugun ? UiAnahtarlari.Plaket : UiAnahtarlari.IcKutu, AnaParcalar.IcRenk);
            AnaParcalar.Yazi(AnaParcalar.Alan(kart, "Ad", 0.08f, 0.82f, 0.92f, 0.97f), tema,
                Metinler.Al(bugun ? "gunluk.bugun" : "gunluk.gun", gun + 1), 38f, tema.Metin);
            var icerik = AnaParcalar.Kutu(kart, "Icerik", new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(en, 200f), new Vector2(0.5f, 0.5f));
            var odul = MetaIcerik.GunlukOdul(set, gun);
            int sayi = Mathf.Max(1, OdulGorseli.Kalemler(odul).Count);
            OdulGorseli.Diz(icerik, tema, odul, Mathf.Min(150f, (en - 24f) / (sayi * 1.12f)));
            if (alindi)
            {
                var ortu = UiAraclari.Ac("Alindi", kart);
                AnaParcalar.Zemin(ortu, tema, UiAnahtarlari.IcKutu, AnaParcalar.IcRenk);
                AnaParcalar.Resim(AnaParcalar.Kutu(ortu, "Onay", new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(130f, 130f), new Vector2(0.5f, 0.5f)),
                    tema.Gorsel(UiAnahtarlari.SimgeOnay));
            }
        }

        private void Update() => Guncelle();

        private void Guncelle()
        {
            ArayuzYapisi.Metin(_dugmeYazisi, _alinabilir
                ? Metinler.Al("odul.topla")
                : Metinler.Al("gunluk.yarin", AnaParcalar.Sure(_koku.Oyuncu.GunlukOdul.SifirlamayaKalan(_koku.Simdi))));
        }

        private void Topla()
        {
            var odul = _alinabilir ? MetaIcerik.GunlukOduluAl(_koku.Oyuncu, _koku.Simdi) : null;
            _alinabilir = false;
            Kapat("topla");
            if (odul != null)
            {
                _koku.Kaydet();
                _verildi(odul);
            }
        }
    }
}
