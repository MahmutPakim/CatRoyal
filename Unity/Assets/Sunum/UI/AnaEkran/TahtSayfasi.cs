using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.OlayIskeletleri;
using CatRoyal.Cekirdek.Veri;
using CatRoyal.Sunum.Akis;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Icerik;
using CatRoyal.Sunum.Karakter;
using CatRoyal.Sunum.Kurtarma;
using CatRoyal.Sunum.Oyun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.AnaEkran
{
    /// <summary>
    /// Orta sekme: taht odasında yaşayan kral, sıradaki bölümün büyük düğmesi, sarayın ilerlemesi ve iki yanda ödül,
    /// kurtarma ve mini oyun simgeleri. Her simge ilgili sayfaya ya da pencereye götürür.
    /// </summary>
    public sealed class TahtSayfasi : AnaSayfa
    {
        private KralKarakteri _kral;
        private KurtarmaIsareti _kurtarma;
        private KenarSimgesi _gunluk;
        private KenarSimgesi _sezon;
        private KenarSimgesi _haftalik;
        private KenarSimgesi _miniOyun;
        private Button _oyna;
        private RectTransform _zorluk;
        private Image _zorlukZemini;
        private TMP_Text _zorlukYazisi;
        private TMP_Text _odaAdi;
        private RectTransform _odaDolgusu;
        private TMP_Text _odaOrani;
        private SayiRozeti _odaRozeti;

        public override float Karartma => 0f;

        /// <summary>Kazanılan para ve yıldızların uçmaya başladığı yer.</summary>
        public Vector3 KralinYeri => _kral != null ? _kral.transform.position : Kok.position;

        protected override void Olustur()
        {
            var kralAlani = UiAraclari.Ac("Kral", Govde);
            kralAlani.offsetMin = new Vector2(70f, 400f);
            kralAlani.offsetMax = new Vector2(-70f, -40f);
            var sinir = kralAlani.gameObject.AddComponent<KralAlani>();
            sinir.EnCokBoy = 980f;
            sinir.Logo = AnaParcalar.Kutu(Govde, "Logo", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(560f, 300f));
            AnaParcalar.Resim(sinir.Logo, Tema.Gorsel(UiAnahtarlari.Logo));
            _kral = KralKarakteri.Kur(kralAlani, Tema, dokunulur: true);
            if (_kral != null)
            {
                _kral.KendiligindenSelam = true;
            }

            _gunluk = KenarSimgesi.Kur(Govde, Tema, "GunlukSimgesi", UiAnahtarlari.AnaGunluk, true, 24f, 0.10f, GunlukTiklandi);
            _sezon = KenarSimgesi.Kur(Govde, Tema, "SezonSimgesi", UiAnahtarlari.AnaSezon, true, 266f, 0.16f, () => HatTiklandi(true));
            _haftalik = KenarSimgesi.Kur(Govde, Tema, "HaftalikSimgesi", UiAnahtarlari.AnaHaftalik, true, 508f, 0.22f, () => HatTiklandi(false));
            _miniOyun = KenarSimgesi.Kur(
                Govde, Tema, "MiniOyunSimgesi", UiAnahtarlari.SekmeOyunlar, false, 290f, 0.19f, () => Arayuz.SekmeyeGec(AnaSekme.Oyunlar));
            _kurtarma = KurtarmaIsareti.Kur(Govde, Tema, metin => Koku.Bildir(metin));
            var kurtarmaYeri = (RectTransform)_kurtarma.transform;
            kurtarmaYeri.anchorMin = kurtarmaYeri.anchorMax = kurtarmaYeri.pivot = new Vector2(1f, 1f);
            kurtarmaYeri.anchoredPosition = new Vector2(-14f, -24f);

            OdaSeridiKur();
            OynaKur();
        }

        /// <summary>Sarayın ilerlemesi: dokununca saray sekmesi açılır.</summary>
        private void OdaSeridiKur()
        {
            var dis = AnaParcalar.Kutu(Govde, "OdaSeridi", new Vector2(0.5f, 0f), new Vector2(0f, 252f), new Vector2(660f, 124f));
            BelirmeEfekti.Ekle(dis, 0.2f, 0.6f);
            var serit = UiAraclari.Ac("Serit", dis);
            AnaParcalar.Zemin(serit, Tema, UiAnahtarlari.IcKutu, Tema.Panel, dokunmaTutar: true).color = new Color(1f, 1f, 1f, 1f);
            AnaParcalar.Dokunma(serit, () => Arayuz.SekmeyeGec(AnaSekme.Saray));
            var simge = AnaParcalar.Kutu(serit, "Simge", new Vector2(0f, 0.5f), new Vector2(-26f, 6f), new Vector2(148f, 148f));
            AnaParcalar.Resim(simge, Tema.Gorsel(UiAnahtarlari.AnaCekic));
            _odaRozeti = new SayiRozeti(simge, Tema, new Vector2(0.86f, 0.86f), Vector2.zero);
            _odaAdi = AnaParcalar.Yazi(
                AnaParcalar.Alan(serit, "Ad", 0.2f, 0.52f, 0.96f, 0.94f), Tema, string.Empty, 38f, Tema.Metin, TextAlignmentOptions.MidlineLeft);
            var cubuk = AnaParcalar.Alan(serit, "Cubuk", 0.2f, 0.12f, 0.95f, 0.5f);
            GostergeParcalari.CubukKur(cubuk, Tema, 0f, out _odaDolgusu, out _odaOrani);
        }

        private void OynaKur()
        {
            var alan = AnaParcalar.Kutu(Govde, "OynaAlani", new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(660f, 196f));
            BelirmeEfekti.Ekle(alan, 0.25f, 0.5f, 0.02f);
            _oyna = AnaParcalar.Dugme(alan, "OynaDugmesi", Tema, DugmeTuru.Yesil, Metinler.Al("ana.oyna"), Tema.BaslikBoyutu * 1.6f, Arayuz.Gizle);
            ParlamaEfekti.Ekle(_oyna, Tema);
            _zorluk = AnaParcalar.Kutu(alan, "Zorluk", new Vector2(0.5f, 1f), new Vector2(0f, 2f), new Vector2(330f, 60f), new Vector2(0.5f, 0.5f));
            _zorlukZemini = AnaParcalar.Zemin(_zorluk, Tema, UiAnahtarlari.Rozet, Tema.Olumsuz);
            var yazi = UiAraclari.Ac("Yazi", _zorluk);
            yazi.offsetMin = new Vector2(16f, 5f);
            yazi.offsetMax = new Vector2(-16f, -5f);
            _zorlukYazisi = AnaParcalar.Yazi(yazi, Tema, string.Empty, 38f, Color.white);
        }

        public override void Acildi() => _kral?.Tepki(KralHali.Sevinc, 1.1f, KralHali.Selam, 1.8f);

        /// <summary>Kazançla dönüldü: kral sevinir.</summary>
        public void Sevin() => _kral?.Tepki(KralHali.Sevinc, 2.4f);

        public override void Yenile()
        {
            var tanim = Koku.Denetleyici != null ? Koku.Denetleyici.Tanim : null;
            ArayuzYapisi.Metin(
                ArayuzYapisi.DugmeYazisi(_oyna), tanim != null ? Metinler.Al("ana.bolum", tanim.Numara) : Metinler.Al("ana.oyna"));
            ZorlukCiz(tanim);
            _kurtarma.Goster(tanim, Koku.PaketKaynagi);

            var oyuncu = Oyuncu;
            bool simgeler = oyuncu != null && oyuncu.Kapilar.Acik(MetaParametreAdlari.AcilisOlaySimgeleri, oyuncu.EnYuksekBolum);
            ArayuzYapisi.Goster(_gunluk, simgeler);
            ArayuzYapisi.Goster(_sezon, simgeler);
            ArayuzYapisi.Goster(_haftalik, simgeler);
            ArayuzYapisi.Goster(_odaDolgusu.parent.parent.parent, oyuncu != null);
            if (oyuncu == null)
            {
                return;
            }

            var simdi = Koku.Simdi;
            var gunluk = oyuncu.GunlukOdul;
            if (!gunluk.Acik(oyuncu.EnYuksekBolum))
            {
                _gunluk.Kilitli(oyuncu.Kapilar.AcilisBolumu(MetaParametreAdlari.AcilisGunlukOdul));
            }
            else if (gunluk.Alinabilir(simdi, oyuncu.EnYuksekBolum))
            {
                _gunluk.Acik(Metinler.Al("ana.hazir"), 1);
            }
            else
            {
                _gunluk.Acik(AnaParcalar.Sure(gunluk.SifirlamayaKalan(simdi)), 0);
            }

            HatCiz(_sezon, oyuncu.SezonHatti, oyuncu.SezonHattiAcik, MetaParametreAdlari.AcilisSezonHatti);
            HatCiz(_haftalik, oyuncu.HaftalikHat, oyuncu.HaftalikHatAcik, MetaParametreAdlari.AcilisHaftalikHat);
            _miniOyun.Acik(Metinler.Al("ana.mini_oyun"), 0);

            var alan = oyuncu.Alan;
            int insa = OdaSayimi.Insa(alan);
            ArayuzYapisi.Metin(_odaAdi, Metinler.Al("saray.oda"));
            ArayuzYapisi.Metin(_odaOrani, Metinler.Al("hat.oran", insa, alan.Gorevler.Count));
            GostergeParcalari.CubukDoldur(_odaDolgusu, alan.Gorevler.Count > 0 ? (float)insa / alan.Gorevler.Count : 0f);
            _odaRozeti.Yaz(OdaSayimi.Yapilabilir(oyuncu));
        }

        private void HatCiz(KenarSimgesi simge, OdulHatti hat, bool acik, string kapi)
        {
            if (acik)
            {
                simge.Acik(Metinler.Al("hat.oran", hat.Basamak, hat.BasamakSayisi), MetaIcerik.AlinabilirOdulSayisi(hat));
            }
            else
            {
                simge.Kilitli(Oyuncu.Kapilar.AcilisBolumu(kapi));
            }
        }

        private void ZorlukCiz(BolumTanimi tanim)
        {
            string metin = null;
            var tur = DugmeTuru.Yesil;
            var renk = Tema.Olumsuz;
            if (tanim != null && tanim.Kurtarma == KurtarmaBolumuDurumu.KurtarmaBolumu)
            {
                metin = Metinler.Al("ana.kurtar");
                tur = DugmeTuru.Mavi;
                renk = new Color(0.95f, 0.45f, 0.12f);
            }
            else if (tanim != null && tanim.Etiket != ZorlukEtiketi.Normal)
            {
                metin = MetinAdlari.Zorluk(tanim.Etiket);
                tur = tanim.Etiket == ZorlukEtiketi.Zor ? DugmeTuru.Turuncu : DugmeTuru.Kirmizi;
            }

            UiSusu.Boya(_oyna, Tema, tur);
            ArayuzYapisi.Goster(_zorluk, metin != null);
            if (metin != null)
            {
                _zorlukZemini.color = renk;
                ArayuzYapisi.Metin(_zorlukYazisi, metin);
            }
        }

        private void GunlukTiklandi()
        {
            if (Oyuncu.GunlukOdul.Acik(Oyuncu.EnYuksekBolum))
            {
                Arayuz.GunlukOduluAc();
            }
            else
            {
                Arayuz.KilitBildir(MetaParametreAdlari.AcilisGunlukOdul);
            }
        }

        private void HatTiklandi(bool sezon) => Arayuz.OdulleriAc(sezon);

        /// <summary>Kralın alanı uzun ekranda büyümez: ayakları alta basar, üstünde kalan yere logo sığarsa konur.</summary>
        private sealed class KralAlani : MonoBehaviour
        {
            private const float EnAzLogo = 190f;

            public float EnCokBoy;
            public RectTransform Logo;

            private void LateUpdate()
            {
                var rt = (RectTransform)transform;
                float bosluk = ((RectTransform)rt.parent).rect.height - rt.offsetMin.y - EnCokBoy;
                float ust = -Mathf.Max(40f, bosluk);
                float t = Time.unscaledTime;
                ArayuzYapisi.Goster(Logo, bosluk >= EnAzLogo);
                Logo.sizeDelta = new Vector2(Logo.sizeDelta.x, Mathf.Min(300f, bosluk));
                Logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 1.2f);
                Logo.anchoredPosition = new Vector2(0f, -14f + (Mathf.Sin(t * 1.6f) * 6f));
                if (!Mathf.Approximately(rt.offsetMax.y, ust))
                {
                    rt.offsetMax = new Vector2(rt.offsetMax.x, ust);
                }
            }
        }
    }

    /// <summary>Odanın sayıları: yapılan görev, eldeki yıldızla yapılabilecek görev.</summary>
    internal static class OdaSayimi
    {
        public static int Insa(AlanInsasi alan)
        {
            int sayi = 0;
            foreach (var gorev in alan.Gorevler)
            {
                if (alan.InsaEdildi(gorev.Kimlik)) sayi++;
            }

            return sayi;
        }

        /// <summary>Rozet: yapılabilecek görev sayısı; oda bittiyse açılmayı bekleyen sandık 1 sayılır.</summary>
        public static int Yapilabilir(Oyuncu oyuncu)
        {
            if (oyuncu.Alan.Durum == AlanDurumu.SandikHazir)
            {
                return 1;
            }

            int sayi = 0;
            foreach (var gorev in oyuncu.Alan.Gorevler)
            {
                if (oyuncu.Alan.InsaEdilebilir(gorev, oyuncu.Yildiz)) sayi++;
            }

            return sayi;
        }
    }
}
