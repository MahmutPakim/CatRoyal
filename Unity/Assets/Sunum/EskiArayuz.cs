using System;
using System.Collections.Generic;
using System.Linq;
using CatRoyal.Cekirdek.Bolum;
using CatRoyal.Cekirdek.Meta;
using CatRoyal.Cekirdek.Veri;
using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Geçici arayüz (S1-12): eski <c>OyunSahnesi</c>'nin IMGUI çizimi, olduğu gibi. Üç ekranı vardır: bölüm öncesi
    /// (can, para, takviye seçimi), oyun (gösterge, araçlar, ek hamle teklifi) ve sonuç (ödüller). Durumu
    /// <see cref="OyunKoku"/> ve <see cref="BolumDenetleyici"/>'den okur, oyuncunun isteklerini onlara iletir; kural
    /// içermez. Yeni ekranlar geldiğinde bu sınıf kalkar.
    /// </summary>
    public sealed class EskiArayuz : MonoBehaviour, ITahtaCercevesi
    {
        private static readonly TakviyeTuru[] BaslangicTakviyeleri =
        {
            TakviyeTuru.Cizgi, TakviyeTuru.Bomba, TakviyeTuru.RenkKuresi, TakviyeTuru.Gudumlu,
        };

        private static readonly TakviyeTuru[] Araclar =
        {
            TakviyeTuru.TekHucre, TakviyeTuru.Satir, TakviyeTuru.Sutun, TakviyeTuru.Karistirma,
        };

        private const float UstSerit = 108f;
        private const float AltSerit = 56f;

        private OyunKoku _koku;
        private BolumDenetleyici _denetleyici;

        private GUIStyle _baslik;
        private GUIStyle _metin;
        private GUIStyle _sagMetin;

        private Oyuncu Oyuncu => _koku.Oyuncu;
        private DateTime Simdi => _koku.Simdi;

        /// <summary>Gösterge ölçeği: dikey ekranda genişliğe, yatay ekranda yüksekliğe göre.</summary>
        private static float Olcek => Mathf.Max(1f, Mathf.Min(Screen.width / 420f, Screen.height / 720f));

        public float UstSeritPiksel => UstSerit * Olcek;

        public float AltSeritPiksel => AltSerit * Olcek;

        /// <summary>Kök, bileşeni ekleyince çağırır.</summary>
        internal void Bagla(OyunKoku koku, BolumDenetleyici denetleyici)
        {
            _koku = koku;
            _denetleyici = denetleyici;
            denetleyici.Cerceve = this;
        }

        private void OnGUI()
        {
            if (_koku == null || _denetleyici.MiniOyunAcik)
            {
                return;
            }

            float olcek = Olcek;
            GUI.matrix = Matrix4x4.Scale(new Vector3(olcek, olcek, 1f));
            float genislik = Screen.width / olcek;
            float yukseklik = Screen.height / olcek;

            _baslik = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            _metin = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            _sagMetin = new GUIStyle(_metin) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };

            string hata = _koku.Hata ?? _denetleyici.Hata;
            if (hata != null)
            {
                GUI.Label(new Rect(12, 12, genislik - 24, 200), "Hata: " + hata, _metin);
                return;
            }

            if (Oyuncu == null || _denetleyici.Tanim == null)
            {
                return;
            }

            switch (_denetleyici.Asama)
            {
                case BolumAsamasi.BolumOncesi:
                    BolumOncesiEkrani(genislik, yukseklik);
                    break;
                case BolumAsamasi.Oyun:
                    OyunGostergesi(genislik, yukseklik);
                    break;
                default:
                    SonucEkrani(genislik, yukseklik);
                    break;
            }

            string bildirim = _koku.GecerliBildirim;
            if (bildirim != null)
            {
                GUI.Box(new Rect(12, yukseklik - 108, genislik - 24, 34), bildirim);
            }
        }

        private string ParaVeCan()
        {
            var can = Oyuncu.Can;
            string canMetni = can.SinirsizAktif(Simdi)
                ? "sınırsız"
                : $"{can.Mevcut(Simdi)}/{can.Azami}";
            var kalan = can.SonrakiCanaKalan(Simdi);
            if (kalan.HasValue && !can.SinirsizAktif(Simdi))
            {
                canMetni += $" (+1: {(int)kalan.Value.TotalMinutes}:{kalan.Value.Seconds:00})";
            }

            return $"Para: {Oyuncu.Cuzdan.Bakiye}    Can: {canMetni}    Yıldız: {Oyuncu.Yildiz}";
        }

        // ------------------------------------------------------------------ Bölüm öncesi ekranı (GDD 9.3.2)

        private void BolumOncesiEkrani(float genislik, float yukseklik)
        {
            var tanim = _denetleyici.Tanim;
            var bolum = tanim.Veri;
            float x = 16f;
            float w = genislik - 32f;
            float y = 16f;

            GUI.Label(new Rect(x, y, w, 30), $"Bölüm {tanim.Numara}", _baslik);
            GUI.Label(new Rect(x, y, w, 30), EtiketAdi(tanim.Etiket), _sagMetin);
            y += 34f;
            GUI.Label(new Rect(x, y, w, 24), ParaVeCan(), _metin);
            y += 28f;
            GUI.Label(new Rect(x, y, w, 24), $"Hamle: {bolum.Hamle}    Hedef: {string.Join(", ", bolum.Hedefler.Select(HedefMetni))}", _metin);
            y += 34f;

            GUI.Label(new Rect(x, y, w, 24), "Başlangıç takviyeleri", _baslik);
            y += 30f;
            foreach (var tur in BaslangicTakviyeleri)
            {
                TakviyeSatiri(tur, x, y, w);
                y += 38f;
            }

            if (Oyuncu.CiftRenkTakviyesiHazir)
            {
                GUI.Label(new Rect(x, y, w, 40), "Çift renk takviyesi hazır: bölüm çift renk modunda başlar.", _metin);
                y += 40f;
            }

            if (Oyuncu.SeriTakviyesiKademesi > 0)
            {
                GUI.Label(new Rect(x, y, w, 24), $"Seri takviyesi: {Oyuncu.SeriTakviyesiKademesi}. kademe", _metin);
                y += 26f;
            }

            if (Oyuncu.SezonHattiAcik)
            {
                var hat = Oyuncu.SezonHatti;
                GUI.Label(new Rect(x, y, w, 24), $"Sezon hattı: basamak {hat.Basamak}/{hat.BasamakSayisi} ({hat.BasamakPuani}/{hat.SiradakiHedef?.ToString() ?? "hazne"})", _metin);
                y += 26f;
            }

            if (Oyuncu.HaftalikHatAcik)
            {
                var hat = Oyuncu.HaftalikHat;
                GUI.Label(new Rect(x, y, w, 24), $"Haftalık hat: basamak {hat.Basamak}/{hat.BasamakSayisi} ({hat.BasamakPuani}/{hat.SiradakiHedef?.ToString() ?? "hazne"})", _metin);
                y += 26f;
            }

            y += 8f;
            bool canVar = Oyuncu.Can.BolumeGirebilir(Simdi);
            GUI.enabled = canVar;
            if (GUI.Button(new Rect(x, y, w, 46), canVar ? "Oyna" : "Can yok"))
            {
                _denetleyici.BolumuBaslat();
            }

            GUI.enabled = true;
            y += 54f;

            if (!canVar)
            {
                // GDD 9.1.6: can bitince can dolum teklifi alınabilir.
                int fiyat = _koku.CanDolumFiyati;
                if (GUI.Button(new Rect(x, y, w, 36), $"Canları doldur ({fiyat} para)"))
                {
                    _koku.CanlariDoldur();
                }

                y += 44f;
            }

            // Geliştirici kısayolları: bölüm seçimi ve kapıları açma. Oyunun parçası değildir.
            float alt = yukseklik - 84f;
            GUI.Label(new Rect(x, alt, w, 22), $"Geliştirici — ulaşılan en yüksek bölüm: {Oyuncu.EnYuksekBolum}", _metin);
            float dugme = (w - 24f) / 4f;
            if (GUI.Button(new Rect(x + w - 130f, alt - 4f, 130f, 26f), "Mini oyunu dene")) _denetleyici.GelistiriciMiniOyunuDene();
            if (GUI.Button(new Rect(x, alt + 26, dugme, 30), "Önceki bölüm")) _denetleyici.GelistiriciBolumAtla(-1);
            if (GUI.Button(new Rect(x + dugme + 8, alt + 26, dugme, 30), "Sonraki bölüm")) _denetleyici.GelistiriciBolumAtla(1);
            if (GUI.Button(new Rect(x + ((dugme + 8) * 2), alt + 26, dugme, 30), "Kapıları aç")) _koku.GelistiriciKapilariAc();
            if (GUI.Button(new Rect(x + ((dugme + 8) * 3), alt + 26, dugme, 30), "Kaydı sil")) _koku.GelistiriciKaydiSil();
        }

        /// <summary>
        /// Her başlangıç takviyesi ayrı ayrı seçilir (GDD 9.3.2). Envanterde yoksa satın alma sunulur (9.3.3);
        /// açılış bölümünden önce yuva kilitli görünür (9.3.5). Güdümlü taş satılmaz (9.3.1).
        /// </summary>
        private void TakviyeSatiri(TakviyeTuru tur, float x, float y, float w)
        {
            bool acik = Oyuncu.Kapilar.TakviyeAcik(tur, Oyuncu.EnYuksekBolum);
            int adet = Oyuncu.Envanter.Adet(tur);
            bool sinirsiz = Oyuncu.Envanter.SinirsizAktif(tur, Simdi);
            int? fiyat = Oyuncu.Magaza.Fiyat(tur);
            var alan = new Rect(x, y, w, 32);

            if (!acik)
            {
                GUI.enabled = false;
                GUI.Button(alan, $"{TakviyeAdi(tur)} — kilitli");
                GUI.enabled = true;
                return;
            }

            if (adet > 0 || sinirsiz)
            {
                bool secili = _denetleyici.TakviyeSecili(tur);
                string ad = $"{TakviyeAdi(tur)} ({(sinirsiz ? "sınırsız" : adet.ToString())}){(secili ? " — seçili" : string.Empty)}";
                if (GUI.Toggle(alan, secili, ad, GUI.skin.button) != secili)
                {
                    _denetleyici.TakviyeSeciminiDegistir(tur);
                }

                return;
            }

            if (!fiyat.HasValue)
            {
                GUI.enabled = false;
                GUI.Button(alan, $"{TakviyeAdi(tur)} — yok (yalnızca ödül olarak gelir)");
                GUI.enabled = true;
                return;
            }

            if (GUI.Button(alan, $"{TakviyeAdi(tur)} — satın al ({fiyat.Value} para)"))
            {
                _koku.SatinAl(tur);
            }
        }

        // ------------------------------------------------------------------ Oyun göstergesi

        private void OyunGostergesi(float genislik, float yukseklik)
        {
            var oturum = _denetleyici.Oturum;
            GUI.Label(new Rect(12, 6, 220, 28), $"Bölüm {_denetleyici.Tanim.Numara}", _baslik);
            GUI.Label(new Rect(genislik - 212, 10, 200, 24), $"Kalan hamle: {oturum.KalanHamle}", _sagMetin);

            string hedefler = string.Join("   ", oturum.Hedefler.Turler.Select(tur => $"{HedefAdi(tur)}: {oturum.Hedefler.Kalan(tur)}"));
            if (oturum.EkranSayisi > 1)
            {
                hedefler = $"Ekran {oturum.GecerliEkran}/{oturum.EkranSayisi}   " + hedefler;
            }
            GUI.Label(new Rect(12, 36, genislik - 24, 24), "Hedef — " + hedefler, _metin);

            GUI.Label(new Rect(12, 66, genislik - 110, 24), ParaVeCan(), _metin);
            if (oturum.Durum == BolumDurumu.Oynaniyor && !_denetleyici.Mesgul && GUI.Button(new Rect(genislik - 92, 64, 80, 28), "Çık"))
            {
                _denetleyici.CikisIste();
            }

            if (oturum.DolumGostergesiAcik)
            {
                double kapasite = _koku.Veri.Parametreler.Sayi("dolum_kapasitesi");
                GUI.Label(new Rect(12, 88, genislik - 24, 20), $"Dolum göstergesi: {oturum.DolumDegeri:0}/{kapasite:0}", _metin);
            }

            AracCubugu(genislik, yukseklik);
            OyunPencereleri(genislik, yukseklik);
        }

        /// <summary>Oyun içi araçlar (GDD 3.9.4, 9.3.4, 9.3.5): adet, kilit ve satın alma.</summary>
        private void AracCubugu(float genislik, float yukseklik)
        {
            if (_denetleyici.Oturum.Durum != BolumDurumu.Oynaniyor || _denetleyici.CikisOnayiAcik)
            {
                return;
            }

            float dugme = (genislik - 24f - 24f) / 4f;
            float x = 12f;
            float y = yukseklik - 44f;
            foreach (var tur in Araclar)
            {
                var alan = new Rect(x, y, dugme, 32);
                x += dugme + 8f;

                if (!Oyuncu.Kapilar.TakviyeAcik(tur, Oyuncu.EnYuksekBolum))
                {
                    GUI.enabled = false;
                    GUI.Button(alan, "kilitli");
                    GUI.enabled = true;
                    continue;
                }

                int adet = Oyuncu.Envanter.Adet(tur);
                bool sinirsiz = Oyuncu.Envanter.SinirsizAktif(tur, Simdi);
                if (adet == 0 && !sinirsiz)
                {
                    if (GUI.Button(alan, $"{TakviyeAdi(tur)}\n+{Oyuncu.Magaza.Fiyat(tur)}"))
                    {
                        _denetleyici.AracSatinAl(tur);
                    }

                    continue;
                }

                string ad = $"{TakviyeAdi(tur)} ({(sinirsiz ? "∞" : adet.ToString())})";
                if (tur == TakviyeTuru.Karistirma)
                {
                    if (GUI.Button(alan, ad))
                    {
                        _denetleyici.AraciHemenKullan(tur);
                    }

                    continue;
                }

                bool secili = _denetleyici.SeciliArac == tur;
                if (GUI.Toggle(alan, secili, ad, GUI.skin.button) != secili)
                {
                    _denetleyici.AracSec(secili ? (TakviyeTuru?)null : tur);
                }
            }

            if (_denetleyici.SeciliArac.HasValue)
            {
                GUI.Label(new Rect(12, y - 26, genislik - 24, 24), "Aracı uygulamak için bir hücreye dokun.", _metin);
            }
        }

        private void OyunPencereleri(float genislik, float yukseklik)
        {
            if (_denetleyici.Mesgul)
            {
                return;
            }

            float kutuGenisligi = Mathf.Min(360f, genislik - 24f);
            var kutu = new Rect((genislik - kutuGenisligi) * 0.5f, (yukseklik - 190) * 0.5f, kutuGenisligi, 190);
            var baslikAlani = new Rect(kutu.x + 16, kutu.y + 14, kutu.width - 32, 30);
            var metinAlani = new Rect(kutu.x + 16, kutu.y + 48, kutu.width - 32, 70);
            float dugmeGenisligi = (kutu.width - 44f) * 0.5f;
            var ilkDugme = new Rect(kutu.x + 16, kutu.y + 132, dugmeGenisligi, 40);
            var ikinciDugme = new Rect(kutu.x + 28 + dugmeGenisligi, kutu.y + 132, dugmeGenisligi, 40);

            if (_denetleyici.CikisOnayiAcik)
            {
                // GDD 9.1.3: başlamış bir bölümden çıkmak da kayıp sayılır.
                GUI.Box(kutu, GUIContent.none);
                GUI.Label(baslikAlani, "Bölümden çık?", _baslik);
                GUI.Label(metinAlani, "Çıkarsan bölüm kaybedilmiş sayılır ve bir can gider.", _metin);
                if (GUI.Button(ilkDugme, "Devam et")) _denetleyici.CikistanVazgec();
                if (GUI.Button(ikinciDugme, "Çık")) _denetleyici.CikisiOnayla();
                return;
            }

            if (_denetleyici.Oturum.Durum != BolumDurumu.EkHamleTeklifi)
            {
                return;
            }

            GUI.Box(kutu, GUIContent.none);
            if (_denetleyici.IkinciUyariAcik)
            {
                // GDD 9.12.5: belirli bir bölüme kadar, teklif reddedilince kaybetmeden önce ikinci bir uyarı gösterilir.
                GUI.Label(baslikAlani, "Emin misin?", _baslik);
                GUI.Label(metinAlani, "Vazgeçersen bölüm kaybedilir ve bir can gider.", _metin);
                if (GUI.Button(ilkDugme, "Geri dön")) _denetleyici.IkinciUyaridanDon();
                if (GUI.Button(ikinciDugme, "Vazgeç")) _denetleyici.TeklifiReddet();
                return;
            }

            // GDD 7.4.2, 9.12: ek hamle teklifi; fiyat art arda alımlarda basamaklanır.
            var akis = _denetleyici.Akis;
            int hamle = akis.TeklifHamlesi;
            int fiyat = akis.TeklifFiyati;
            int tasSayisi = akis.Teklif.PaketTaslari().Count;
            GUI.Label(baslikAlani, "Hamlen bitti", _baslik);
            GUI.Label(
                metinAlani,
                $"{hamle} ek hamle{(tasSayisi > 0 ? $" ve {tasSayisi} özel taş" : string.Empty)}: {fiyat} para.\nParan: {Oyuncu.Cuzdan.Bakiye}",
                _metin);

            if (GUI.Button(ilkDugme, $"Satın al ({fiyat})"))
            {
                _denetleyici.EkHamleSatinAl();
            }

            if (GUI.Button(ikinciDugme, "Vazgeç"))
            {
                _denetleyici.TekliftenVazgec();
            }
        }

        // ------------------------------------------------------------------ Sonuç ekranı

        private void SonucEkrani(float genislik, float yukseklik)
        {
            var sonuc = _denetleyici.Sonuc;
            var oturum = _denetleyici.Oturum;
            float x = 16f;
            float w = genislik - 32f;
            float y = Mathf.Max(16f, (yukseklik * 0.5f) - 170f);
            bool bastan = oturum.Durum == BolumDurumu.BastanBaslatilmali;

            string baslik = sonuc.Kazanildi ? "Bölüm tamamlandı!"
                : bastan ? "Olası hamle kalmadı"
                : "Bölüm kaybedildi";
            GUI.Label(new Rect(x, y, w, 30), baslik, _baslik);
            y += 38f;

            var satirlar = new List<string>();
            if (sonuc.Kazanildi)
            {
                satirlar.Add($"Kalan hamle: {oturum.KalanHamle}");
                satirlar.Add($"Para: +{sonuc.Para}");
                satirlar.Add($"Yıldız: +{sonuc.Yildiz}");
                if (sonuc.SezonHatPuani > 0) satirlar.Add($"Sezon hattı: +{sonuc.SezonHatPuani} puan");
                if (sonuc.HaftalikHatPuani > 0) satirlar.Add($"Haftalık hat: +{sonuc.HaftalikHatPuani} puan");
                satirlar.Add($"Kazanma serisi: {Oyuncu.KazanmaSerisi}");
            }
            else if (bastan)
            {
                satirlar.Add("Bölüm, can düşürülmeden baştan başlatılır.");
            }
            else
            {
                satirlar.Add(sonuc.CanDustu ? "Bir can gitti." : "Can düşmedi.");
            }

            satirlar.Add(ParaVeCan());
            foreach (string satir in satirlar)
            {
                GUI.Label(new Rect(x, y, w, 24), satir, _metin);
                y += 26f;
            }

            y += 12f;
            if (sonuc.Kazanildi)
            {
                if (GUI.Button(new Rect(x, y, w, 44), "Sonraki bölüm")) _denetleyici.SonrakiBolumeGec();
                y += 52f;
                if (GUI.Button(new Rect(x, y, w, 36), "Yeniden oyna")) _denetleyici.BolumuYinele();
            }
            else if (GUI.Button(new Rect(x, y, w, 44), bastan ? "Baştan başlat" : "Yeniden dene"))
            {
                _denetleyici.BolumuYinele();
            }
        }

        // ------------------------------------------------------------------ Adlar

        private static string HedefMetni(Hedef hedef) =>
            hedef.Adet > 0 ? $"{hedef.Adet} {HedefAdi(hedef.Tur)}" : $"bütün {HedefAdi(hedef.Tur)}";

        private static string HedefAdi(string tur)
        {
            if (tur.StartsWith("renk:", StringComparison.Ordinal))
            {
                string[] adlar = { "kırmızı", "mavi", "yeşil", "sarı", "mor", "turuncu" };
                return int.TryParse(tur.Substring(5), out int renk) && renk < adlar.Length ? adlar[renk] : tur;
            }

            switch (tur)
            {
                case "katmanli_blok": return "blok";
                case "zemin": return "zemin";
                case "para_tasi": return "para taşı";
                case "toplanabilir": return "toplanabilir";
                default: return tur;
            }
        }

        private static string TakviyeAdi(TakviyeTuru tur)
        {
            switch (tur)
            {
                case TakviyeTuru.Cizgi: return "Çizgi taşı";
                case TakviyeTuru.Bomba: return "Bomba taşı";
                case TakviyeTuru.RenkKuresi: return "Renk küresi";
                case TakviyeTuru.Gudumlu: return "Güdümlü taş";
                case TakviyeTuru.TekHucre: return "Tek hücre";
                case TakviyeTuru.Satir: return "Satır";
                case TakviyeTuru.Sutun: return "Sütun";
                default: return "Karıştır";
            }
        }

        private static string EtiketAdi(ZorlukEtiketi etiket)
        {
            switch (etiket)
            {
                case ZorlukEtiketi.Zor: return "Zor";
                case ZorlukEtiketi.CokZor: return "Çok zor";
                case ZorlukEtiketi.AsiriZor: return "Aşırı zor";
                default: return "Normal";
            }
        }
    }
}
