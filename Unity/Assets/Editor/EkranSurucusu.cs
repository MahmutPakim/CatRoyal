using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// Geliştirici aracı: Editor açıkken arayüzü dışarıdan sürer. <c>Temp/ekran_komut.txt</c> dosyasına satır satır
    /// komut yazılır; sonuç <c>Temp/ekran_cevap.txt</c> dosyasına, görüntüler <c>Temp/ekranlar/</c> klasörüne düşer.
    /// Başlıca komutlar: oyna, dur, yenile, derle, test, bekle &lt;sn&gt;, tikla &lt;ad&gt;, cek &lt;dosya&gt;, kayit, kral, listele,
    /// cagir &lt;Tip&gt; &lt;Statik metot&gt;; tam liste <see cref="Calistir"/> içindedir.
    /// Oyuna kural eklemez; yalnız Editor'de çalışır.
    /// </summary>
    [InitializeOnLoad]
    internal static class EkranSurucusu
    {
        private const string Sahne = "Assets/Scenes/Oyun.unity";
        private static readonly string Kok = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp"));
        private static readonly string KomutDosyasi = Path.Combine(Kok, "ekran_komut.txt");
        private static readonly string CevapDosyasi = Path.Combine(Kok, "ekran_cevap.txt");
        private const double BostaBakisAraligi = 0.5;
        private const double ArkaPlanPayi = 30.0;
        private const double TestArkaPlanPayi = 600.0;
        private static double _sonBakis;
        private static bool _bosta;

        // Play'e geçerken alan yeniden yüklenir: sıra, cevap ve bekleme SessionState'te durur.
        private static List<string> Sira
        {
            get => SessionState.GetString("ekran.sira", string.Empty).Split('\n').Where(x => x.Length > 0).ToList();
            set => SessionState.SetString("ekran.sira", string.Join("\n", value));
        }

        private static double _bekleBitis
        {
            get => double.Parse(SessionState.GetString("ekran.bekle", "0"), System.Globalization.CultureInfo.InvariantCulture);
            set => SessionState.SetString("ekran.bekle", value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        }

        // Oyunun arka planda işleyeceği son an; Play'e geçişte alan yeniden yüklendiği için SessionState'te durur.
        private static double _arkaPlanBitis
        {
            get => double.Parse(SessionState.GetString("ekran.arkaplan", "0"), System.Globalization.CultureInfo.InvariantCulture);
            set => SessionState.SetString("ekran.arkaplan", value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Karelerin profil sayaçları; editörün kendi yükü de içindedir, ekranları birbiriyle karşılaştırmak içindir.</summary>
        private static class Olcum
        {
            private const int AzamiKare = 600;
            private static readonly List<(string Ad, double Bolen, string Birim, Unity.Profiling.ProfilerRecorder Kayit)> Sayaclar =
                new List<(string, double, string, Unity.Profiling.ProfilerRecorder)>();

            public static void Basla()
            {
                Birak();
                Ekle(Unity.Profiling.ProfilerCategory.Internal, "Main Thread", 1e6, "ms");
                Ekle(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1024, "KB");
                Ekle(Unity.Profiling.ProfilerCategory.Render, "Batches Count", 1, string.Empty);
                Ekle(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count", 1, string.Empty);
                Ekle(Unity.Profiling.ProfilerCategory.Render, "Vertices Count", 1, string.Empty);
            }

            public static string Bitir()
            {
                var satirlar = Sayaclar.Select(s =>
                {
                    var ornekler = s.Kayit.ToArray().Select(o => o.Value / s.Bolen).OrderBy(d => d).ToList();
                    return ornekler.Count == 0
                        ? s.Ad + ": yok"
                        : $"{s.Ad}: ortanca {ornekler[ornekler.Count / 2]:F1} en cok {ornekler[ornekler.Count - 1]:F1} {s.Birim} ({ornekler.Count} kare)";
                }).ToList();
                Birak();
                return string.Join("; ", satirlar);
            }

            private static void Ekle(Unity.Profiling.ProfilerCategory tur, string ad, double bolen, string birim) =>
                Sayaclar.Add((ad, bolen, birim, Unity.Profiling.ProfilerRecorder.StartNew(tur, ad, AzamiKare)));

            private static void Birak()
            {
                Sayaclar.ForEach(s => s.Kayit.Dispose());
                Sayaclar.Clear();
            }
        }

        private static class Cevap
        {
            public static void AppendLine(string satir) => SessionState.SetString("ekran.cevap", SessionState.GetString("ekran.cevap", string.Empty) + satir + "\n");

            public static void Clear() => SessionState.SetString("ekran.cevap", string.Empty);

            public static string Metin => SessionState.GetString("ekran.cevap", string.Empty);
        }

        static EkranSurucusu()
        {
            EditorApplication.update += Guncelle;
        }

        private static void Guncelle()
        {
            double simdi = EditorApplication.timeSinceStartup;
            if (_kayitKalan > 0)
            {
                ArkaPlaniUzat(simdi + ArkaPlanPayi);
                ArkaPlaniAyarla(simdi);
                KayitAdimi();
                return;
            }

            // Boştayken her editör turunda değil, yarım saniyede bir bakılır.
            if (_bosta && simdi - _sonBakis <= BostaBakisAraligi)
            {
                return;
            }

            var sira = Sira;
            if (sira.Count == 0)
            {
                _sonBakis = simdi;
                if (File.Exists(KomutDosyasi))
                {
                    var satirlar = File.ReadAllLines(KomutDosyasi);
                    File.Delete(KomutDosyasi);
                    Cevap.Clear();
                    sira = satirlar.Select(x => x.Trim()).Where(x => x.Length > 0 && !x.StartsWith("#")).ToList();
                    Sira = sira;
                    _bekleBitis = 0;
                }
            }

            _bosta = sira.Count == 0;
            if (!_bosta)
            {
                ArkaPlaniUzat(simdi + ArkaPlanPayi);
            }

            ArkaPlaniAyarla(simdi);
            if (_bosta || simdi < _bekleBitis || EditorApplication.isCompiling)
            {
                return;
            }

            // Play'e geçiş sürerken bekle.
            if (EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying)
            {
                return;
            }

            var komut = sira[0];
            sira.RemoveAt(0);
            Sira = sira;
            try
            {
                Calistir(komut);
            }
            catch (Exception e)
            {
                Cevap.AppendLine("HATA " + komut + ": " + e.Message);
            }

            if (Sira.Count == 0)
            {
                Cevap.AppendLine("BITTI");
                Directory.CreateDirectory(Kok);
                File.WriteAllText(CevapDosyasi, Cevap.Metin);
            }
        }

        private static string KayittaTikla(string ad)
        {
            Calistir("tikla " + ad);
            return ad;
        }

        private static void ArkaPlaniUzat(double bitis)
        {
            if (bitis > _arkaPlanBitis)
            {
                _arkaPlanBitis = bitis;
            }
        }

        /// <summary>
        /// Komut sürerken (ve kısa bir pay boyunca) Editor arka plandayken de oyun döngüsü işler; sonra kapanır ki
        /// kullanıcı başka uygulamadayken oyun boşuna çizilmesin. Yalnız bu aracın açtığı ayar geri alınır.
        /// </summary>
        private static void ArkaPlaniAyarla(double simdi)
        {
            const string Anahtar = "ekran.arkaplan.acildi";
            if (EditorApplication.isPlaying && simdi < _arkaPlanBitis)
            {
                if (!Application.runInBackground)
                {
                    Application.runInBackground = true;
                    SessionState.SetBool(Anahtar, true);
                }
            }
            else if (SessionState.GetBool(Anahtar, false))
            {
                Application.runInBackground = false;
                SessionState.SetBool(Anahtar, false);
            }
        }

        private static object OzelDene(string tur)
        {
            var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CatRoyal.Sunum.BolumDenetleyici")).FirstOrDefault(t => t != null);
            var nesne = tip != null ? UnityEngine.Object.FindFirstObjectByType(tip) : null;
            var metot = tip?.GetMethod("GelistiriciOzelDene", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            return nesne != null && metot != null ? metot.Invoke(nesne, new object[] { tur }) : "denetleyici yok";
        }

        private static object HamleOyna(int sira)
        {
            var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CatRoyal.Sunum.BolumDenetleyici")).FirstOrDefault(t => t != null);
            var nesne = tip != null ? UnityEngine.Object.FindFirstObjectByType(tip) : null;
            var metot = tip?.GetMethod("GelistiriciHamleOyna", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            return nesne != null && metot != null ? metot.Invoke(nesne, new object[] { sira }) : "denetleyici yok";
        }

        private static string _kayitAd;
        private static int _kayitKalan;
        private static int _kayitNo;
        private static bool _kayitAdimBekliyor;
        private static float _fizikAdimi = 0.02f;

        private static readonly Dictionary<string, float> SonSesler = new Dictionary<string, float>();

        /// <summary>
        /// Karede başlayan sesleri kaydın <c>sesler.txt</c> dosyasına yazar (kare, ad, perde, hacim): kare kare çekimde
        /// ses kaydedilemez, video sonradan bu listeden seslendirilir.
        /// </summary>
        private static void SesleriYaz()
        {
            const System.Reflection.BindingFlags Gizli = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            var calinma = (Dictionary<string, float>)typeof(Sesler).GetField("SonCalinma", Gizli).GetValue(null);
            var kanallar = (AudioSource[])typeof(Sesler).GetField("_kanallar", Gizli).GetValue(null);
            if (_kayitNo == 0)
            {
                SonSesler.Clear();
                foreach (var ses in calinma) SonSesler[ses.Key] = ses.Value;
                return;
            }

            foreach (var ses in calinma)
            {
                if (SonSesler.TryGetValue(ses.Key, out float son) && son == ses.Value)
                {
                    continue;
                }

                SonSesler[ses.Key] = ses.Value;
                var kanal = kanallar?.LastOrDefault(k => k.clip != null && k.clip.name == ses.Key);
                File.AppendAllText(
                    Path.Combine(Kok, "kayit", _kayitAd, "sesler.txt"),
                    FormattableString.Invariant($"{_kayitNo} {ses.Key} {(kanal != null ? kanal.pitch : 1f):0.###} {(kanal != null ? kanal.volume : 1f):0.###}\n"));
            }
        }

        /// <summary>Kaydın belirli karelerinde çalıştırılacak komutlar.</summary>
        private static readonly List<(int Kare, string Komut)> KayitIsleri = new List<(int, string)>();

        /// <summary>Bir editör turunda kareyi ilerletir, sonraki turda çeker; kayıt bitince oyunu sürdürür.</summary>
        private static void KayitAdimi()
        {
            if (!EditorApplication.isPlaying)
            {
                _kayitKalan = 0;
                Time.captureFramerate = 0;
                Time.fixedDeltaTime = _fizikAdimi;
                return;
            }

            if (!_kayitAdimBekliyor)
            {
                foreach (var isi in KayitIsleri.Where(x => x.Kare == _kayitNo).ToList())
                {
                    Calistir(isi.Komut);
                }

                EditorApplication.isPaused = true;
                EditorApplication.Step();
                _kayitAdimBekliyor = true;
                return;
            }

            _kayitAdimBekliyor = false;
            SesleriYaz();
            Cek(Path.Combine(Kok, "kayit", _kayitAd, $"{_kayitNo++:D4}.jpg"));
            if (--_kayitKalan == 0)
            {
                Time.captureFramerate = 0;
                Time.fixedDeltaTime = _fizikAdimi;
                EditorApplication.isPaused = false;
                Cevap.AppendLine("kayit bitti " + _kayitNo + " kare");
            }
        }

        private static void Calistir(string komut)
        {
            var parca = komut.Split(new[] { ' ' }, 2);
            string ad = parca[0];
            string arg = parca.Length > 1 ? parca[1].Trim() : string.Empty;
            double simdi = EditorApplication.timeSinceStartup;
            switch (ad)
            {
                case "oyna":
                    if (!EditorApplication.isPlaying)
                    {
                        if (EditorSceneManager.GetActiveScene().path != Sahne)
                        {
                            EditorSceneManager.OpenScene(Sahne);
                        }

                        EditorApplication.EnterPlaymode();
                        _bekleBitis = simdi + 2.0;
                    }

                    Cevap.AppendLine("oyna tamam");
                    break;
                case "dur":
                    if (EditorApplication.isPlaying)
                    {
                        EditorApplication.ExitPlaymode();
                        _bekleBitis = simdi + 1.0;
                    }

                    Cevap.AppendLine("dur tamam");
                    break;
                case "yenile":
                    AssetDatabase.Refresh();
                    Cevap.AppendLine("yenile tamam");
                    _bekleBitis = simdi + 3.0;
                    break;
                case "zaman":
                    {
                        float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float olcek);
                        Time.timeScale = Mathf.Clamp(olcek, 0f, 10f);
                        Cevap.AppendLine("zaman " + Time.timeScale);
                        break;
                    }

                case "say":
                    {
                        // Adı verilen etkin nesneleri sayar; ilk birkaçının konum, ölçek ve rengini yazar.
                        int adet = 0;
                        foreach (var r in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                        {
                            if (r.gameObject.name != arg || !r.gameObject.activeInHierarchy) continue;
                            if (adet++ < 4) Cevap.AppendLine($"  {r.transform.position} olcek {r.transform.lossyScale.x:F2} renk {r.color} sira {r.sortingOrder} sprite {(r.sprite ? r.sprite.name : "yok")} malzeme {(r.sharedMaterial ? r.sharedMaterial.shader.name : "yok")}");
                        }

                        Cevap.AppendLine("say " + arg + " " + adet + " timeScale " + Time.timeScale + " frame " + Time.frameCount);
                        break;
                    }

                case "kombo":
                    {
                        // Kombo yazısını tahtanın ortasında dener: "kombo <seviye>".
                        var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CatRoyal.Sunum.TahtaEfektleri")).FirstOrDefault(t => t != null);
                        var nesne = tip != null ? UnityEngine.Object.FindFirstObjectByType(tip) as Component : null;
                        int.TryParse(arg, out int seviye);
                        string metin = seviye >= 6 ? "İnanılmaz!" : "Harika!";
                        tip?.GetMethod("KomboGoster")?.Invoke(nesne, new object[] { metin, seviye, nesne != null ? nesne.transform.position + (Vector3.up * 1f) : Vector3.zero, 6.4f });
                        Cevap.AppendLine("kombo " + (nesne != null));
                        break;
                    }

                case "can":
                    {
                        var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CatRoyal.Sunum.OyunKoku")).FirstOrDefault(t => t != null);
                        var nesne = tip != null ? UnityEngine.Object.FindFirstObjectByType(tip) : null;
                        tip?.GetMethod("GelistiriciCanDoldur")?.Invoke(nesne, null);
                        Cevap.AppendLine("can " + (nesne != null ? "dolduruldu" : "koku yok"));
                        break;
                    }

                case "bolum":
                    {
                        // "bolum <n>": sıradaki bölümü seçer (geliştirici seçimi); kart ve Oyna onu açar.
                        var koku = UnityEngine.Object.FindFirstObjectByType<CatRoyal.Sunum.OyunKoku>();
                        koku.Denetleyici.GelistiriciBolumAtla(int.Parse(arg) - koku.PaketKaynagi.SiradakiNumara);
                        Cevap.AppendLine("bolum " + koku.PaketKaynagi.SiradakiNumara);
                        break;
                    }

                case "tehlike":
                    {
                        // "tehlike <0-1>": kurtarma bölümünde tehlikeyi o değere getirir.
                        var oturum = UnityEngine.Object.FindFirstObjectByType<CatRoyal.Sunum.OyunKoku>().Denetleyici.Oturum;
                        var tur = oturum.Tehlike.GetType();
                        const System.Reflection.BindingFlags Hepsi = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                        tur.GetProperty("Deger", Hepsi).SetValue(oturum.Tehlike, double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture));
                        Cevap.AppendLine("tehlike " + oturum.Tehlike.Deger);
                        break;
                    }

                case "kral":
                    {
                        // "kral <Hal> [oyun]": görünen kralı o hâle sokar; oyun boştayken yapılan küçük hareketin sırasıdır.
                        var c = arg.Split(' ');
                        var hal = (CatRoyal.Sunum.Karakter.KralHali)Enum.Parse(typeof(CatRoyal.Sunum.Karakter.KralHali), c[0]);
                        foreach (var kral in UnityEngine.Object.FindObjectsByType<CatRoyal.Sunum.Karakter.KralKarakteri>(FindObjectsSortMode.None))
                        {
                            kral.KendiligindenSelam = false;
                            kral.Sifirla(hal);
                            if (c.Length > 1)
                            {
                                var iskelet = kral.GetComponentInChildren<CatRoyal.Sunum.Karakter.KralIskeleti>();
                                var tur = iskelet.GetType();
                                const System.Reflection.BindingFlags Ozel = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                                tur.GetField("_oyun", Ozel).SetValue(iskelet, int.Parse(c[1]));
                                tur.GetField("_oyunZamani", Ozel).SetValue(iskelet, 0f);
                            }
                        }

                        Cevap.AppendLine("kral " + arg);
                        break;
                    }

                case "gosterge":
                    {
                        // "gosterge <etiket 0-3> <hedef sayısı> [dolum]": göstergeyi o zorlukta ve o kadar renk hedefiyle gösterir (yalnız görünüm).
                        var c = arg.Split(' ').Select(int.Parse).ToArray();
                        const System.Reflection.BindingFlags Hepsi = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                        var ekran = UnityEngine.Object.FindFirstObjectByType<CatRoyal.Sunum.Oyun.OyunGostergesiEkrani>();
                        var tur = ekran.GetType();
                        var durum = (CatRoyal.Sunum.Oyun.GostergeDurumu)tur.GetProperty("Durum", Hepsi).GetValue(ekran);
                        durum.Kur(durum.KalanHamle, c.Length > 2 ? c[2] : 0, 100, Enumerable.Range(1, c[1]).Select(i => new KeyValuePair<string, int>("renk:" + i, i * 7)));
                        tur.GetMethod("SimgeleriKur", Hepsi).Invoke(ekran, null);
                        tur.GetMethod("YazilariYenile", Hepsi).Invoke(ekran, null);
                        tur.GetMethod("ZorluguUygula", Hepsi).Invoke(ekran, new object[] { (CatRoyal.Cekirdek.Meta.ZorlukEtiketi)c[0] });
                        Cevap.AppendLine("gosterge " + arg);
                        break;
                    }

                case "hamle":
                    {
                        int.TryParse(arg, out int sira);
                        Cevap.AppendLine("hamle " + HamleOyna(sira));
                        break;
                    }

                case "ozel":
                    Cevap.AppendLine("ozel " + OzelDene(arg));
                    break;

                case "test":
                    {
                        // Test, komut kuyruğu boşaldıktan sonra da sürer.
                        ArkaPlaniUzat(simdi + TestArkaPlanPayi);
                        var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CatRoyal.Sunum.EditorAraclari.TestKosucu")).FirstOrDefault(t => t != null);
                        tip?.GetMethod("Kostur")?.Invoke(null, new object[] { arg });
                        Cevap.AppendLine(tip != null ? "test basladi " + arg : "test kosucusu yok");
                        break;
                    }

                case "derle":
                    OyuncuDerlemesi();
                    break;
                case "bekle":
                    _bekleBitis = simdi + double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "tikla":
                    Tikla(arg);
                    _bekleBitis = simdi + 0.6;
                    break;
                case "cek":
                    {
                        var klasor = Path.Combine(Kok, "ekranlar");
                        Directory.CreateDirectory(klasor);
                        var yol = Path.Combine(klasor, arg + ".png");
                        Cevap.AppendLine("cek " + yol + " " + Cek(yol));
                        _bekleBitis = simdi + 0.3;
                        break;
                    }

                case "oturum":
                    OturumAlani(arg);
                    _bekleBitis = simdi + 0.6;
                    break;
                case "listele":
                    Listele();
                    break;
                case "cagir":
                    Cagir(arg);
                    _bekleBitis = simdi + 0.6;
                    break;
                case "minioyun":
                    MiniOyunKomutu(arg);
                    _bekleBitis = simdi + 0.1;
                    break;
                case "hedef":
                    {
                        // "hedef <n>": kalan bütün hedefleri n'e indirir (kazanma anını görmek için).
                        var hedefler = UnityEngine.Object.FindFirstObjectByType<OyunKoku>()?.Denetleyici?.Oturum?.Hedefler;
                        var sayaclar = (System.Collections.IEnumerable)hedefler.GetType().GetField("_sayaclar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(hedefler);
                        foreach (object sayac in sayaclar)
                        {
                            sayac.GetType().GetProperty("Kalan").SetValue(sayac, int.Parse(arg));
                        }

                        Cevap.AppendLine("hedef " + arg);
                        break;
                    }

                case "cozunurluk":
                    {
                        // "cozunurluk <en> <boy>": oyun görünümünün boyutu (penceresiz editörde kayıt için).
                        var c = arg.Split(' ');
                        PlayModeWindow.SetCustomRenderingResolution(uint.Parse(c[0]), uint.Parse(c[1]), "Kayit");
                        Cevap.AppendLine("cozunurluk " + arg);
                        _bekleBitis = simdi + 0.5;
                        break;
                    }

                case "guvenli":
                    {
                        // "guvenli <üst> <alt>": çentikli telefon gibi, ekranın üstünden ve altından piksel ayırır.
                        var g = arg.Split(' ');
                        float ust = float.Parse(g[0]), alt = float.Parse(g[1]);
                        var ekran = Vector2.zero;
                        foreach (var tuval in UnityEngine.Object.FindObjectsByType<CatRoyal.Sunum.Cati.UiTuvali>(FindObjectsSortMode.None))
                        {
                            // Komut oyun döngüsünün dışında çalışır: Screen.width burada editör penceresini verir.
                            ekran = tuval.GetComponentInChildren<Canvas>().renderingDisplaySize;
                            tuval.ElleAyarla(ekran, new Rect(0f, alt, ekran.x, ekran.y - ust - alt));
                        }

                        Cevap.AppendLine("guvenli " + arg + " " + ekran);
                        _bekleBitis = simdi + 0.5;
                        break;
                    }

                case "olc":
                    // "olc basla", "bekle <sn>", "olc bitir": aradaki karelerin süresi, bellek ayırması ve çizim sayısı.
                    if (arg == "basla")
                    {
                        Olcum.Basla();
                    }
                    else
                    {
                        Cevap.AppendLine("olc " + Olcum.Bitir());
                    }

                    break;

                case "gizle":
                    {
                        // "gizle <ad>": o addaki nesneleri kapatır (tanıtım çekiminde geliştirici düğmesi görünmesin).
                        int sayi = 0;
                        foreach (var t in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Where(t => t.name == arg))
                        {
                            t.gameObject.SetActive(false);
                            sayi++;
                        }

                        Cevap.AppendLine("gizle " + arg + " " + sayi);
                        break;
                    }

                case "paket":
                    // Packages/manifest.json değiştikten sonra paketleri indirip çözer.
                    UnityEditor.PackageManager.Client.Resolve();
                    Cevap.AppendLine("paket cozumu basladi");
                    _bekleBitis = simdi + 5.0;
                    break;
                case "kayit":
                    {
                        // "kayit <ad> <kare> [fps] [hamle] [N=komut:arg ...]": hamle verilirse kayıt onu oynayarak başlar; N=... verilen
                        // karede o komutu çalıştırır. Oyunu duraklatır, her adımda tam bir kare ilerletip çeker.
                        // Time.captureFramerate sayesinde her kare gerçek süreden bağımsız olarak 1/fps saniye ilerler.
                        var p = arg.Split(' ');
                        _kayitAd = p[0];
                        _kayitKalan = p.Length > 1 ? int.Parse(p[1]) : 60;
                        _kayitNo = 0;
                        int fps = p.Length > 2 ? int.Parse(p[2]) : 60;
                        Time.captureFramerate = fps;
                        _fizikAdimi = Time.fixedDeltaTime;
                        if (fps >= 50)
                        {
                            // Adım adım ilerletirken her karede tek fizik adımı atılır; mini oyun gerçek hızında kaydedilsin.
                            Time.fixedDeltaTime = 1f / fps;
                        }

                        var klasor = Path.Combine(Kok, "kayit", _kayitAd);
                        if (Directory.Exists(klasor)) Directory.Delete(klasor, true);
                        Directory.CreateDirectory(klasor);
                        EditorApplication.isPaused = true;
                        KayitIsleri.Clear();
                        foreach (var isi in p.Skip(3).Where(x => x.Contains("=")))
                        {
                            KayitIsleri.Add((int.Parse(isi.Substring(0, isi.IndexOf('='))), isi.Substring(isi.IndexOf('=') + 1).Replace(':', ' ')));
                        }

                        if (p.Length > 3 && !p[3].Contains("="))
                        {
                            Cevap.AppendLine(p[3].StartsWith("tikla:") ? "tikla " + KayittaTikla(p[3].Substring(6)) : p[3].StartsWith("ozel:") ? "ozel " + OzelDene(p[3].Substring(5)) : "hamle " + HamleOyna(int.Parse(p[3])));
                        }

                        Cevap.AppendLine("kayit " + klasor + " " + _kayitKalan + " kare @" + fps);
                        break;
                    }

                default:
                    Cevap.AppendLine("bilinmeyen komut: " + komut);
                    break;
            }
        }

        /// <summary>
        /// Oyun penceresinden bağımsız görüntü: ekran boyunda bir dokuya kamera çizilir; örten tuvaller bu süre için
        /// kamera tuvaline çevrilip en öne alınır, sonra eski hâline döner.
        /// </summary>
        private static string Cek(string yol)
        {
            var kamera = Camera.main != null ? Camera.main : UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (kamera == null)
            {
                return "kamera yok";
            }

            PlayModeWindow.GetRenderingResolution(out uint gw, out uint gh);
            int w = (int)gw, h = (int)gh;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var tuvaller = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            var eski = tuvaller.Select(c => (c.renderMode, c.worldCamera, c.planeDistance, c.sortingOrder)).ToList();
            var eskiHedef = kamera.targetTexture;
            try
            {
                kamera.targetTexture = rt;
                foreach (var c in tuvaller)
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = kamera;
                    c.planeDistance = kamera.nearClipPlane + 0.5f;
                    c.sortingOrder = c.sortingOrder + 30000;
                }

                Canvas.ForceUpdateCanvases();
                kamera.Render();
                var onceki = RenderTexture.active;
                RenderTexture.active = rt;
                var doku = new Texture2D(w, h, TextureFormat.RGB24, false);
                doku.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                doku.Apply();
                RenderTexture.active = onceki;
                // Kayıt kareleri JPG yazılır: yüzlerce karede PNG sıkıştırması çekimin en uzun işidir.
                File.WriteAllBytes(yol, yol.EndsWith(".jpg") ? doku.EncodeToJPG(95) : doku.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(doku);
                return w + "x" + h;
            }
            finally
            {
                kamera.targetTexture = eskiHedef;
                for (int i = 0; i < tuvaller.Count; i++)
                {
                    tuvaller[i].renderMode = eski[i].renderMode;
                    tuvaller[i].worldCamera = eski[i].worldCamera;
                    tuvaller[i].planeDistance = eski[i].planeDistance;
                    tuvaller[i].sortingOrder = eski[i].sortingOrder;
                }

                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        private static void Tikla(string ad)
        {
            var dugmeler = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Where(b => b.isActiveAndEnabled && b.interactable)
                .ToList();
            var hedef = dugmeler.FirstOrDefault(b => b.name == ad)
                ?? dugmeler.FirstOrDefault(b => Yazisi(b).IndexOf(ad, StringComparison.OrdinalIgnoreCase) >= 0);
            if (hedef == null)
            {
                Cevap.AppendLine("tikla bulunamadi: " + ad);
                return;
            }

            hedef.onClick.Invoke();
            Cevap.AppendLine("tikla " + Yol(hedef.transform));
        }

        private static void Cagir(string arg)
        {
            var p = arg.Split(' ');
            var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(p[0])).FirstOrDefault(t => t != null);
            var yontem = tip?.GetMethod(p[1], System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (yontem == null)
            {
                Cevap.AppendLine("cagir bulunamadi: " + arg);
                return;
            }

            var sonuc = yontem.Invoke(null, null);
            Cevap.AppendLine("cagir " + arg + " -> " + sonuc);
        }

        /// <summary>
        /// "minioyun koy SEVIYE X": masaya o seviyede bir nesne bırakır. "minioyun bitir Kazanildi|Kaybedildi": oyunu
        /// verilen durumla bitirir. "minioyun hazirla": otomatik atış beklemesini sıfırlar.
        /// </summary>
        private static void MiniOyunKomutu(string arg)
        {
            const System.Reflection.BindingFlags Gizli = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            var masa = UnityEngine.Object.FindAnyObjectByType<FirlatBirlestirSahnesi>();
            var oyun = masa != null ? masa.Oyun : null;
            var p = arg.Split(' ');
            if (oyun == null)
            {
                Cevap.AppendLine("masa yok");
                return;
            }

            switch (p[0])
            {
                case "koy":
                    var nesne = oyun.GetType().GetMethod("Ekle", Gizli).Invoke(oyun, new object[]
                    {
                        int.Parse(p[1]), false, double.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), null,
                    });
                    masa.GetType().GetMethod("Birak", Gizli).Invoke(masa, new[] { nesne });
                    break;
                case "bitir":
                    var durum = oyun.GetType().GetProperty("Durum");
                    durum.GetSetMethod(true).Invoke(oyun, new[] { Enum.Parse(durum.PropertyType, p[1]) });
                    break;
                case "hazirla":
                    oyun.GetType().GetProperty("BeklemeSuresi").GetSetMethod(true).Invoke(oyun, new object[] { 0.0 });
                    break;
            }

            Cevap.AppendLine("minioyun " + arg);
        }

        private static void OturumAlani(string arg)
        {
            var p = arg.Split(' ');
            var koku = UnityEngine.Object.FindFirstObjectByType<OyunKoku>();
            var oturum = koku?.Denetleyici?.Oturum;
            if (oturum == null)
            {
                Cevap.AppendLine("oturum yok");
                return;
            }

            var alan = oturum.GetType().GetField("<" + p[0] + ">k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            object deger = alan.FieldType.IsEnum ? Enum.Parse(alan.FieldType, p[1]) : Convert.ChangeType(p[1], alan.FieldType, System.Globalization.CultureInfo.InvariantCulture);
            alan.SetValue(oturum, deger);
            Cevap.AppendLine("oturum " + p[0] + "=" + deger);
        }

        /// <summary>Oyun kodunu Editor tanımları olmadan derler: yalnız Editor'de çalışan bir çağrı sızmışsa burada düşer.</summary>
        private static void OyuncuDerlemesi()
        {
            string klasor = Path.Combine(Kok, "oyuncu_derlemesi");
            var ayar = new UnityEditor.Build.Player.ScriptCompilationSettings
            {
                target = BuildTarget.StandaloneOSX,
                group = BuildTargetGroup.Standalone,
            };
            var sonuc = UnityEditor.Build.Player.PlayerBuildInterface.CompilePlayerScripts(ayar, klasor);
            int bizim = sonuc.assemblies?.Count(a => a.StartsWith("CatRoyal", StringComparison.Ordinal)) ?? 0;
            Cevap.AppendLine("derle " + (bizim > 0 ? "tamam, CatRoyal derlemesi: " + bizim : "KALDI (konsola bak)"));
        }

        private static void Listele()
        {
            Cevap.AppendLine("ekran " + Screen.width + "x" + Screen.height);
            foreach (var b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.isActiveAndEnabled))
            {
                Cevap.AppendLine("  dugme " + Yol(b.transform) + " [" + Yazisi(b) + "]" + (b.interactable ? string.Empty : " (kapali)"));
            }

            foreach (var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t => t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.text)))
            {
                Cevap.AppendLine("  yazi " + Yol(t.transform) + " \"" + t.text.Replace("\n", "\\n") + "\"");
            }
        }

        private static string Yazisi(Button b)
        {
            var t = b.GetComponentInChildren<TMP_Text>(false);
            return t != null ? t.text : string.Empty;
        }

        private static string Yol(Transform t)
        {
            var parcalar = new List<string>();
            for (int i = 0; t != null && i < 5; i++, t = t.parent)
            {
                parcalar.Insert(0, t.name);
            }

            return string.Join("/", parcalar);
        }
    }
}
