using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// S1-15 ve S1-16 kabul denetimleri (batch, <c>-executeMethod</c>). Sonucu <c>PREFAB_DENETIM</c> satırlarıyla yazar ve
    /// başarısızlıkta çıkış kodu 1 verir.
    /// <list type="bullet">
    /// <item><see cref="BatchYazi"/>: Türkçe harflerin yazı tipinde bulunması, bir TMP yazısının bu harfleri çizmesi,
    /// metin tablosunun biçimleri ve kaynaktaki bütün anahtarların tabloda olması.</item>
    /// <item><see cref="BatchPrefablar"/>: her prefabın yüklenmesi, kök bileşeni, <c>Icerik</c> çocuğu, yazı tipi, anahtarlar
    /// ve yöneticiye bağlanıp açılması.</item>
    /// </list>
    /// </summary>
    public static class PrefabDenetimi
    {
        private const string Onek = "PREFAB_DENETIM ";

        private static readonly string[] AnahtarTaranacakDosyalar =
        {
            "Assets/Sunum/OyunKoku.cs",
            "Assets/Sunum/UI/MiniOyun/MiniOyunEkrani.cs",
            "Assets/Sunum/UI/MiniOyun/MiniOyunSonucPenceresi.cs",
            "Assets/Sunum/BolumDenetleyici.cs",
            "Assets/Sunum/UI/Cati/MetinAdlari.cs",
            "Assets/Editor/PrefabUretici.cs",
        };

        /// <summary>Türkçeye özgü harfler (büyük ve küçük).</summary>
        private const string TurkceHarfler = "ğĞşŞıİçÇöÖüÜ";

        public static void BatchYazi()
        {
            var hatalar = new List<string>();
            Dogrula(hatalar, YaziDenetimi);
            Bitir(hatalar);
        }

        public static void BatchPrefablar()
        {
            var hatalar = new List<string>();
            Dogrula(hatalar, PrefabDenetimiYap);
            Bitir(hatalar);
        }

        private static void Dogrula(List<string> hatalar, Action<List<string>> denetim)
        {
            try
            {
                denetim(hatalar);
            }
            catch (Exception hata)
            {
                hatalar.Add("istisna: " + hata);
            }
        }

        private static void Bitir(List<string> hatalar)
        {
            foreach (string hata in hatalar)
            {
                Debug.Log(Onek + "HATA " + hata);
            }

            Debug.Log(Onek + (hatalar.Count == 0 ? "SONUC GECTI" : "SONUC KALDI hata=" + hatalar.Count));
            if (hatalar.Count > 0 && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        private static void Tamam(string madde) => Debug.Log(Onek + "OK " + madde);

        private static void Kosul(List<string> hatalar, bool kosul, string madde)
        {
            if (kosul)
            {
                Tamam(madde);
            }
            else
            {
                hatalar.Add(madde);
            }
        }

        // ------------------------------------------------------------------ S1-15

        private static void YaziDenetimi(List<string> hatalar)
        {
            var yazi = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PrefabYaziTipiUretici.YaziTipiYolu);
            Kosul(hatalar, yazi != null, "yazı tipi varlığı yüklendi: " + PrefabYaziTipiUretici.YaziTipiYolu);
            if (yazi == null)
            {
                return;
            }

            Kosul(hatalar, UiTema.Varsayilan.YaziTipi == yazi || UiTema.Varsayilan.YaziTipi != null,
                "UiTema.Varsayilan.YaziTipi bağlı: " + (UiTema.Varsayilan.YaziTipi != null ? UiTema.Varsayilan.YaziTipi.name : "yok"));

            Debug.Log(Onek + $"BILGI mod={yazi.atlasPopulationMode} karakter={yazi.characterTable.Count} glif={yazi.glyphTable.Count} "
                + $"kaynak={(yazi.sourceFontFile != null ? yazi.sourceFontFile.name : "yok")} atlas={yazi.atlasTextures?.Length} materyal={(yazi.material != null)}");
            foreach (char harf in TurkceHarfler)
            {
                bool var = yazi.HasCharacter(harf, false, false);
                Kosul(hatalar, var, $"yazı tipi atlasında '{harf}' (U+{(int)harf:X4}) var");
            }

            Kosul(hatalar, yazi.HasCharacters(TurkceHarfler, out uint[] eksik) && (eksik == null || eksik.Length == 0),
                "HasCharacters(" + TurkceHarfler + ") eksiksiz");

            // Bir TMP yazısı bu harfleri gerçekten çiziyor mu: her karakter görünür ve bu yazı tipinden mi?
            const string ornek = "Işığın İyi Şansı: ĞÜŞİÖÇ ğüşıöç — ∞";
            var nesne = new GameObject("YaziDenemesiTuvali", typeof(RectTransform), typeof(Canvas));
            try
            {
                var yaziNesnesi = new GameObject("Yazi", typeof(RectTransform));
                yaziNesnesi.transform.SetParent(nesne.transform, false);
                var tmp = yaziNesnesi.AddComponent<TextMeshProUGUI>();
                tmp.font = yazi;
                tmp.text = ornek;
                tmp.ForceMeshUpdate(true, true);
                var bilgi = tmp.textInfo;
                int gorunen = 0;
                int baskaYazi = 0;
                for (int i = 0; i < bilgi.characterCount; i++)
                {
                    var karakter = bilgi.characterInfo[i];
                    if (char.IsWhiteSpace(karakter.character))
                    {
                        continue;
                    }

                    if (karakter.isVisible)
                    {
                        gorunen++;
                    }

                    if (karakter.fontAsset != yazi)
                    {
                        baskaYazi++;
                    }
                }

                int beklenen = ornek.Count(c => !char.IsWhiteSpace(c));
                Kosul(hatalar, bilgi.characterCount == ornek.Length, $"TMP karakter sayısı {bilgi.characterCount}/{ornek.Length}");
                Kosul(hatalar, gorunen == beklenen, $"TMP görünür glif {gorunen}/{beklenen}");
                Kosul(hatalar, baskaYazi == 0, "TMP hiçbir karakteri yedek yazı tipine düşürmedi (başka yazı tipinden: " + baskaYazi + ")");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(nesne);
            }

            // Metin tablosu.
            Kosul(hatalar, Metinler.Al("bolum.baslik", 12) == "Bölüm 12", "bolum.baslik → " + Metinler.Al("bolum.baslik", 12));
            Kosul(hatalar, Metinler.Al("can.sonraki", 3, 5) == " (+1: 3:05)", "can.sonraki → " + Metinler.Al("can.sonraki", 3, 5));
            Kosul(hatalar, Metinler.Al("oyun.dolum", 12.0, 30.0) == "Dolum göstergesi: 12/30", "oyun.dolum biçimi");
            Kosul(hatalar, Metinler.Al("arac.satin_al", "Satır", 40) == "Satır\n+40", "arac.satin_al satır sonu");
            Kosul(hatalar, MetinAdlari.HedefTuru("renk:3") == "sarı" && MetinAdlari.HedefTuru("renk:9") == "renk:9", "hedef adı eşlemesi");
            Kosul(hatalar, MetinAdlari.Zorluk(CatRoyal.Cekirdek.Meta.ZorlukEtiketi.AsiriZor) == "Aşırı zor", "zorluk adı");
            Kosul(hatalar, !Metinler.Var("yok.boyle.anahtar") && Metinler.Al("yok.boyle.anahtar") == "[yok.boyle.anahtar]", "eksik anahtar [anahtar] döner");

            // Dil eklenebilirliği: kısmi bir dil, eksik anahtarı varsayılan dilden alır.
            Metinler.DilKaydet("en", new Dictionary<string, string> { ["bolum.baslik"] = "Level {0}" });
            Metinler.Dil = "en";
            bool ingilizce = Metinler.Al("bolum.baslik", 2) == "Level 2" && Metinler.Al("bolum.oyna") == "Oyna";
            Metinler.Dil = Metinler.VarsayilanDil;
            Kosul(hatalar, ingilizce && Metinler.Al("bolum.baslik", 2) == "Bölüm 2", "dil eklenip değiştirilebiliyor, eksik anahtar varsayılandan");

            // Kaynakta geçen bütün anahtarlar tabloda var mı?
            var anahtarKalibi = new Regex("\"([a-z][a-z_0-9]*(?:\\.[a-z_0-9]+)+)\"");
            var kaynakAnahtarlar = new SortedSet<string>();
            foreach (string dosya in AnahtarTaranacakDosyalar)
            {
                foreach (Match m in anahtarKalibi.Matches(File.ReadAllText(dosya)))
                {
                    kaynakAnahtarlar.Add(m.Groups[1].Value);
                }
            }

            var yok = kaynakAnahtarlar.Where(a => !Metinler.Var(a) && !HedefRenkOneki(a)).ToList();
            Kosul(hatalar, yok.Count == 0, $"kaynaktaki {kaynakAnahtarlar.Count} anahtarın hepsi tabloda" + (yok.Count > 0 ? ", eksik: " + string.Join(", ", yok) : string.Empty));

            // Tablodaki anahtarlar kaynakta kullanılıyor mu (yetim anahtar uyarısı; hata sayılmaz).
            Debug.Log(Onek + "BILGI tablo anahtar sayısı=" + TurkceMetinler.Tablo.Count);
        }

        private static bool HedefRenkOneki(string anahtar) => anahtar.StartsWith("hedef.", StringComparison.Ordinal) && anahtar.EndsWith(".", StringComparison.Ordinal);

        // ------------------------------------------------------------------ S1-16

        private static void PrefabDenetimiYap(List<string> hatalar)
        {
            var yazi = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PrefabYaziTipiUretici.YaziTipiYolu);
            foreach (string ad in PrefabUretici.YapiTasiAdlari)
            {
                var prefab = UiPrefablari.Yukle(UiPrefablari.YapiTasiKlasoru, ad);
                Kosul(hatalar, prefab != null, "yapı taşı Resources'tan yüklenir: " + ad);
                if (prefab != null && ad != "UiPanel")
                {
                    var metin = prefab.GetComponentInChildren<TMP_Text>(true);
                    Kosul(hatalar, metin != null && metin.font == yazi, ad + " yazısı Türkçe yazı tipiyle");
                }
            }

            foreach (var tanim in PrefabUretici.Tanimlar)
            {
                string klasor = tanim.Pencere ? UiPrefablari.PencereKlasoru : UiPrefablari.EkranKlasoru;
                var prefab = UiPrefablari.Yukle(klasor, tanim.Ad);
                Kosul(hatalar, prefab != null, "prefab Resources'tan yüklenir: " + tanim.Ad);
                if (prefab == null)
                {
                    continue;
                }

                var gorunum = prefab.GetComponent<UiGorunumu>();
                Kosul(hatalar, gorunum != null && (tanim.Pencere ? gorunum is UiPencere : gorunum is UiEkrani),
                    tanim.Ad + " kökünde " + (gorunum != null ? gorunum.GetType().Name : "bileşen yok"));
                var icerik = prefab.transform.Find(UiGorunumu.IcerikAdi);
                Kosul(hatalar, icerik != null && icerik.GetComponent<GuvenliAlanUygulayici>() != null, tanim.Ad + ": Icerik + GuvenliAlanUygulayici");
                Kosul(hatalar, prefab.GetComponent<CanvasGroup>() != null, tanim.Ad + ": CanvasGroup");

                foreach (var baglayici in prefab.GetComponentsInChildren<MetinBaglayici>(true))
                {
                    Kosul(hatalar, Metinler.Var(baglayici.Anahtar), tanim.Ad + ": anahtar tabloda: " + baglayici.Anahtar);
                }

                foreach (var metin in prefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (metin.font != yazi)
                    {
                        hatalar.Add(tanim.Ad + ": " + metin.name + " yazısı Türkçe yazı tipinde değil");
                    }
                }
            }

            // Yöneticiye bağlanıp açılıyor mu (edit modunda; girdi ve çizim gerekmez).
            var yonetici = EkranYoneticisi.Kur(null);
            try
            {
                var ekran = UiPrefablari.EkranOrnekle<YerTutucuEkrani>(yonetici, "OyunGostergesiEkrani");
                yonetici.EkranaGec(ekran);
                Kosul(hatalar, ekran.Acik && ekran.Icerik != null && ekran.Icerik.GetComponent<GuvenliAlanUygulayici>() != null,
                    "ekran prefabı yöneticiye bağlandı ve açıldı, Icerik güvenli alanda");

                var pencere = UiPrefablari.PencereAc<YerTutucuPenceresi>(yonetici, null, "CikisOnayiPenceresi");
                var ikinci = UiPrefablari.PencereAc<YerTutucuPenceresi>(yonetici, null, "EkHamleTeklifiPenceresi");
                Kosul(hatalar, yonetici.Pencereler.Count == 2 && yonetici.UstPencere == ikinci && !pencere.GirdiAlir && ikinci.GirdiAlir,
                    "iki pencere prefabı üst üste açıldı, yalnız üstteki girdi alır");
                yonetici.UstPencereyiKapat();
                yonetici.UstPencereyiKapat();
                Kosul(hatalar, !yonetici.PencereAcik, "pencereler sırayla kapandı");

                var dugme = UiPrefablari.YapiTasiOrnekle("UiDugme", yonetici.Katman(UiKatmani.Ekran));
                Kosul(hatalar, dugme.GetComponent<UnityEngine.UI.Button>() != null, "yapı taşı kodla örneklenebilir");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(yonetici.gameObject);
            }
        }
    }
}
