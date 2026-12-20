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
    /// Komutlar: oyna, dur, bekle &lt;sn&gt;, tikla &lt;ad&gt;, cek &lt;dosya&gt;, listele, cagir &lt;Tip&gt; &lt;Statik metot&gt;.
    /// Oyuna kural eklemez; yalnız Editor'de çalışır.
    /// </summary>
    [InitializeOnLoad]
    internal static class EkranSurucusu
    {
        private const string Sahne = "Assets/Scenes/Oyun.unity";
        private static readonly string Kok = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp"));
        private static readonly string KomutDosyasi = Path.Combine(Kok, "ekran_komut.txt");
        private static readonly string CevapDosyasi = Path.Combine(Kok, "ekran_cevap.txt");
        private static double _sonBakis;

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
            if (EditorApplication.isPlaying && !Application.runInBackground)
            {
                // Editor arka plandayken de oyun döngüsü işlesin (pencereler, sayaçlar).
                Application.runInBackground = true;
            }

            var sira = Sira;
            if (sira.Count == 0 && simdi - _sonBakis > 0.5)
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

            if (sira.Count == 0 || simdi < _bekleBitis || EditorApplication.isCompiling)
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

                case "hamle":
                    {
                        var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CatRoyal.Sunum.BolumDenetleyici")).FirstOrDefault(t => t != null);
                        var nesne = tip != null ? UnityEngine.Object.FindFirstObjectByType(tip) : null;
                        var metot = tip?.GetMethod("GelistiriciHamleOyna", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                        int.TryParse(arg, out int sira);
                        object sonuc = nesne != null && metot != null ? metot.Invoke(nesne, new object[] { sira }) : null;
                        Cevap.AppendLine("hamle " + (sonuc ?? "denetleyici yok"));
                        break;
                    }

                case "test":
                    {
                        var tip = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CatRoyal.Sunum.EditorAraclari.TestKosucu")).FirstOrDefault(t => t != null);
                        tip?.GetMethod("Kostur")?.Invoke(null, new object[] { arg });
                        Cevap.AppendLine(tip != null ? "test basladi " + arg : "test kosucusu yok");
                        break;
                    }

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
                File.WriteAllBytes(yol, doku.EncodeToPNG());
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
