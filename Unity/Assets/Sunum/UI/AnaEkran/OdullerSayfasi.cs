using System;
using System.Collections.Generic;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Ödüller sekmesi: günlük ödül kartı (GDD 9.5) ve sezon / haftalık ödül hatları (GDD 9.8, 9.9). Geçilen
    /// basamağın ödülü "Al" ile toplanır. Hat henüz açılmadıysa ödülleri görünür, açılacağı bölüm yazar.
    /// </summary>
    public sealed class OdullerSayfasi : AnaSayfa
    {
        private const float BasamakBoyu = 176f;
        private const float BasamakAraligi = 16f;

        private sealed class BasamakSatiri
        {
            public Image Zemin;
            public Image Madalyon;
            public Image Kilit;
            public Image Onay;
            public Button Al;
            public CanvasGroup Oduller;
        }

        private readonly List<BasamakSatiri> _satirlar = new List<BasamakSatiri>();
        private TMP_Text _gunlukDurumu;
        private Button _gunlukDugmesi;
        private Button _sezonSekmesi;
        private Button _haftalikSekmesi;
        private SayiRozeti _sezonRozeti;
        private SayiRozeti _haftalikRozeti;
        private TMP_Text _kalan;
        private TMP_Text _puan;
        private RectTransform _dolgu;
        private TMP_Text _oran;
        private RectTransform _liste;
        private ScrollRect _kaydirma;
        private OdulHatti _cizilen;
        private bool _sezon = true;
        private bool _basaGit;

        protected override void Olustur()
        {
            SayfaBasligi(Metinler.Al("sekme.oduller"));
            GunlukKartiKur();
            HatPaneliKur();
            var zemin = UiAraclari.Ac("BasamakZemini", Govde);
            zemin.offsetMin = new Vector2(44f, 22f);
            zemin.offsetMax = new Vector2(-44f, -616f);
            Kart(zemin);
            var alan = UiAraclari.Ac("Basamaklar", zemin);
            alan.offsetMin = new Vector2(30f, 24f);
            alan.offsetMax = new Vector2(-30f, -24f);
            _liste = AnaParcalar.Kaydirma(alan, false, BasamakAraligi, new RectOffset(0, 0, 14, 40), out _kaydirma);
        }

        private void GunlukKartiKur()
        {
            var kart = Ust("GunlukKarti", 150f, 180f);
            BelirmeEfekti.Ekle(kart, 0.05f, 0.7f);
            AnaParcalar.Resim(AnaParcalar.Kutu(kart, "Simge", new Vector2(0f, 0.5f), new Vector2(40f, 2f), new Vector2(150f, 150f)), Tema.Gorsel(UiAnahtarlari.AnaGunluk));
            AnaParcalar.Yazi(AnaParcalar.Alan(kart, "Ad", 0.22f, 0.50f, 0.66f, 0.82f), Tema, Metinler.Al("gunluk.baslik"), 46f, Tema.Metin, TextAlignmentOptions.MidlineLeft);
            _gunlukDurumu = AnaParcalar.Yazi(AnaParcalar.Alan(kart, "Durum", 0.22f, 0.20f, 0.66f, 0.48f), Tema, string.Empty, 34f, Tema.SolukMetin, TextAlignmentOptions.MidlineLeft);
            var alan = AnaParcalar.Kutu(kart, "DugmeAlani", new Vector2(1f, 0.5f), new Vector2(-44f, 0f), new Vector2(250f, 112f));
            _gunlukDugmesi = AnaParcalar.Dugme(alan, "GunlukAc", Tema, DugmeTuru.Yesil, Metinler.Al("odul.ac"), 46f, () =>
            {
                if (Oyuncu.GunlukOdul.Acik(Oyuncu.EnYuksekBolum))
                {
                    Arayuz.GunlukOduluAc();
                }
                else
                {
                    Arayuz.KilitBildir(MetaParametreAdlari.AcilisGunlukOdul);
                }
            });
        }

        private RectTransform Ust(string ad, float ust, float boy)
        {
            var kart = UiAraclari.Ac(ad, Govde);
            kart.anchorMin = new Vector2(0f, 1f);
            kart.offsetMin = new Vector2(44f, -ust - boy);
            kart.offsetMax = new Vector2(-44f, -ust);
            return Kart(kart);
        }

        private void HatPaneliKur()
        {
            _sezonSekmesi = HatSekmesi("SezonSekmesi", "hat.sezon", 0.04f, 0.495f, true, out _sezonRozeti);
            _haftalikSekmesi = HatSekmesi("HaftalikSekmesi", "hat.haftalik", 0.505f, 0.96f, false, out _haftalikRozeti);
            var panel = Ust("HatPaneli", 464f, 142f);
            _puan = AnaParcalar.Yazi(AnaParcalar.Alan(panel, "Basamak", 0.05f, 0.52f, 0.50f, 0.86f), Tema, string.Empty, 38f, Tema.Vurgu, TextAlignmentOptions.MidlineLeft);
            _kalan = AnaParcalar.Yazi(AnaParcalar.Alan(panel, "Kalan", 0.50f, 0.52f, 0.95f, 0.86f), Tema, string.Empty, 34f, Tema.Metin, TextAlignmentOptions.MidlineRight);
            GostergeParcalari.CubukKur(AnaParcalar.Alan(panel, "Cubuk", 0.05f, 0.14f, 0.95f, 0.50f), Tema, 0f, out _dolgu, out _oran);
        }

        private Button HatSekmesi(string ad, string metin, float x0, float x1, bool sezon, out SayiRozeti rozet)
        {
            var alan = UiAraclari.Ac(ad + "Alani", Govde);
            alan.anchorMin = new Vector2(x0, 1f);
            alan.anchorMax = new Vector2(x1, 1f);
            alan.offsetMin = new Vector2(0f, -454f);
            alan.offsetMax = new Vector2(0f, -346f);
            var dugme = AnaParcalar.Dugme(alan, ad, Tema, DugmeTuru.Gri, Metinler.Al(metin), 42f, () => HatSec(sezon));
            rozet = new SayiRozeti(alan, Tema, new Vector2(0.97f, 0.92f), Vector2.zero, 56f);
            return dugme;
        }

        /// <summary>Gösterilen hattı seçer: sezon ya da haftalık.</summary>
        public void HatSec(bool sezon)
        {
            _sezon = sezon;
            _cizilen = null;
            Yenile();
        }

        public override void Acildi() => _basaGit = true;

        public override void Yenile()
        {
            if (Oyuncu == null)
            {
                return;
            }

            var simdi = Koku.Simdi;
            var gunluk = Oyuncu.GunlukOdul;
            bool gunlukAcik = gunluk.Acik(Oyuncu.EnYuksekBolum);
            bool alinabilir = gunluk.Alinabilir(simdi, Oyuncu.EnYuksekBolum);
            ArayuzYapisi.Metin(_gunlukDurumu, !gunlukAcik
                ? Metinler.Al("ana.kilit_uzun", Oyuncu.Kapilar.AcilisBolumu(MetaParametreAdlari.AcilisGunlukOdul))
                : alinabilir ? Metinler.Al("gunluk.hazir") : Metinler.Al("gunluk.yarin", AnaParcalar.Sure(gunluk.SifirlamayaKalan(simdi))));
            UiSusu.Boya(_gunlukDugmesi, Tema, alinabilir ? DugmeTuru.Yesil : gunlukAcik ? DugmeTuru.Mavi : DugmeTuru.Gri);

            UiSusu.Boya(_sezonSekmesi, Tema, _sezon ? DugmeTuru.Turuncu : DugmeTuru.Mavi);
            UiSusu.Boya(_haftalikSekmesi, Tema, _sezon ? DugmeTuru.Mavi : DugmeTuru.Turuncu);
            _sezonRozeti.Yaz(Oyuncu.SezonHattiAcik ? MetaIcerik.AlinabilirOdulSayisi(Oyuncu.SezonHatti) : 0);
            _haftalikRozeti.Yaz(Oyuncu.HaftalikHatAcik ? MetaIcerik.AlinabilirOdulSayisi(Oyuncu.HaftalikHat) : 0);

            var hat = _sezon ? Oyuncu.SezonHatti : Oyuncu.HaftalikHat;
            bool acik = _sezon ? Oyuncu.SezonHattiAcik : Oyuncu.HaftalikHatAcik;
            if (hat != _cizilen)
            {
                BasamaklariKur(hat);
            }

            int kapi = Oyuncu.Kapilar.AcilisBolumu(_sezon ? MetaParametreAdlari.AcilisSezonHatti : MetaParametreAdlari.AcilisHaftalikHat);
            var bitis = _sezon ? MetaIcerik.Sezon(simdi).Bitis : MetaIcerik.Hafta(simdi).Bitis;
            ArayuzYapisi.Metin(_kalan, acik ? Metinler.Al("hat.kalan", AnaParcalar.Sure(bitis - simdi)) : Metinler.Al("ana.kilit_uzun", kapi));
            ArayuzYapisi.Metin(_puan, Metinler.Al("hat.basamak", hat.Basamak, hat.BasamakSayisi));
            int? hedef = hat.SiradakiHedef;
            ArayuzYapisi.Metin(_oran, hedef.HasValue ? Metinler.Al("hat.oran", hat.BasamakPuani, hedef.Value) : Metinler.Al("hat.tamam"));
            GostergeParcalari.CubukDoldur(_dolgu, hedef.HasValue ? (float)hat.BasamakPuani / hedef.Value : 1f);

            for (int i = 0; i < _satirlar.Count; i++)
            {
                var satir = _satirlar[i];
                bool gecildi = acik && i < hat.Basamak;
                bool al = acik && hat.UcretsizOdulAlinabilir(i);
                bool alindi = gecildi && !al;
                bool siradaki = acik && i == hat.Basamak;
                satir.Al.gameObject.SetActive(al);
                satir.Onay.gameObject.SetActive(alindi);
                satir.Kilit.gameObject.SetActive(!gecildi);
                satir.Oduller.alpha = alindi ? 0.5f : 1f;
                satir.Madalyon.color = gecildi ? new Color(0.36f, 0.78f, 0.32f) : siradaki ? new Color(0.98f, 0.62f, 0.14f) : new Color(0.42f, 0.33f, 0.55f);
                satir.Zemin.color = al ? new Color(1f, 0.93f, 0.62f) : Color.white;
            }
        }

        private void BasamaklariKur(OdulHatti hat)
        {
            _cizilen = hat;
            _basaGit = true;
            _satirlar.Clear();
            ArayuzYapisi.IcerigiTemizle(_liste);
            for (int i = 0; i < hat.BasamakSayisi; i++)
            {
                _satirlar.Add(SatirKur(hat, i));
            }
        }

        private BasamakSatiri SatirKur(OdulHatti hat, int basamak)
        {
            var kok = AnaParcalar.Satir(_liste, "Basamak" + (basamak + 1), BasamakBoyu);
            var orta = new Vector2(0.5f, 0.5f);
            var satir = new BasamakSatiri { Zemin = AnaParcalar.Zemin(kok, Tema, UiAnahtarlari.IcKutu, Tema.Panel) };
            var madalyon = AnaParcalar.Kutu(kok, "Madalyon", new Vector2(0f, 0.5f), new Vector2(86f, 0f), new Vector2(108f, 108f), orta);
            AnaParcalar.Resim(madalyon, SunumDokulari.Daire).color = new Color(0.98f, 0.80f, 0.36f);
            var ic = AnaParcalar.Kutu(madalyon, "Ic", orta, Vector2.zero, new Vector2(92f, 92f));
            satir.Madalyon = AnaParcalar.Resim(ic, SunumDokulari.Daire);
            var sayi = UiAraclari.Ac("Sayi", ic);
            sayi.offsetMin = new Vector2(12f, 12f);
            sayi.offsetMax = new Vector2(-12f, -10f);
            AnaParcalar.Yazi(sayi, Tema, (basamak + 1).ToString(), 48f, Color.white);

            var oduller = AnaParcalar.Kutu(kok, "Oduller", new Vector2(0.43f, 0.5f), Vector2.zero, new Vector2(460f, 160f), orta);
            satir.Oduller = oduller.gameObject.AddComponent<CanvasGroup>();
            var odul = hat.UcretsizOdul(basamak);
            if (odul != null)
            {
                OdulGorseli.Diz(oduller, Tema, odul, hat.KilometreTasi(basamak) ? 136f : 124f);
            }

            var sag = new Vector2(1f, 0.5f);
            var alan = AnaParcalar.Kutu(kok, "AlAlani", sag, new Vector2(-26f, 0f), new Vector2(216f, 108f));
            satir.Al = AnaParcalar.Dugme(alan, "BasamakAl" + (basamak + 1), Tema, DugmeTuru.Yesil, Metinler.Al("odul.al"), 46f, () => Al(hat, basamak));
            satir.Onay = AnaParcalar.Resim(AnaParcalar.Kutu(kok, "Onay", sag, new Vector2(-134f, 0f), new Vector2(96f, 96f), orta), Tema.Gorsel(UiAnahtarlari.SimgeOnay));
            satir.Kilit = AnaParcalar.Resim(AnaParcalar.Kutu(kok, "Kilit", sag, new Vector2(-134f, 0f), new Vector2(80f, 80f), orta), Tema.Gorsel(UiAnahtarlari.SimgeKilit));
            return satir;
        }

        private void Al(OdulHatti hat, int basamak)
        {
            var odul = hat.UcretsizOdul(basamak);
            if (!hat.UcretsizOduluAl(basamak) || odul == null)
            {
                return;
            }

            Oyuncu.OdulVer(odul, Koku.Simdi);
            Koku.Kaydet();
            Arayuz.OdulGoster(odul, Metinler.Al("hat.basamak_odulu", basamak + 1), UiAnahtarlari.AnaSandikAcik);
        }

        /// <summary>Açılışta liste, alınacak ilk ödüle (yoksa sıradaki basamağa) kayar.</summary>
        private void LateUpdate()
        {
            if (!_basaGit || _cizilen == null || _kaydirma.viewport.rect.height <= 0f)
            {
                return;
            }

            _basaGit = false;
            Canvas.ForceUpdateCanvases();
            int hedef = 0;
            while (hedef < _cizilen.Basamak && !_cizilen.UcretsizOdulAlinabilir(hedef))
            {
                hedef++;
            }

            float bosluk = Mathf.Max(0f, _liste.rect.height - _kaydirma.viewport.rect.height);
            float yer = Mathf.Clamp((hedef - 0.5f) * (BasamakBoyu + BasamakAraligi), 0f, bosluk);
            _liste.anchoredPosition = new Vector2(_liste.anchoredPosition.x, yer);
        }
    }
}
