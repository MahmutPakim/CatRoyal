using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// Depo kökündeki tek kaynak dosyalarını (docs/parametreler.csv, veri/) StreamingAssets altına kopyalar.
    /// Parametreler ve bölümler koda ya da Unity varlıklarına gömülmez; oyun bu kopyaları çalışma anında okur.
    /// Editör açıldığında, Play'e basılmadan önce ve derlemeden önce kendiliğinden çalışır. Sonunda veri klasörünün
    /// dosya listesini (<see cref="VeriHazirlayici.DizinDosyasi"/>) yazar: Android'de veri ondan çıkarılır (S1-34).
    /// </summary>
    [InitializeOnLoad]
    public static class VeriEsitleyici
    {
        private const string HedefKlasor = "Assets/StreamingAssets/CatRoyal";

        static VeriEsitleyici()
        {
            Esitle();
            EditorApplication.playModeStateChanged += durum =>
            {
                if (durum == PlayModeStateChange.ExitingEditMode)
                {
                    Esitle();
                }
            };
        }

        [MenuItem("CatRoyal/Veriyi Eşitle")]
        public static void Esitle()
        {
            string depoKoku = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            bool degisti = false;

            degisti |= Kopyala(
                Path.Combine(depoKoku, "docs", "parametreler.csv"),
                Path.Combine(HedefKlasor, "parametreler.csv"));

            string veriKoku = Path.Combine(depoKoku, "veri");
            if (Directory.Exists(veriKoku))
            {
                foreach (string dosya in Directory.GetFiles(veriKoku, "*.json", SearchOption.AllDirectories))
                {
                    string goreli = dosya.Substring(veriKoku.Length + 1);
                    degisti |= Kopyala(dosya, Path.Combine(HedefKlasor, "veri", goreli));
                }
            }

            degisti |= DiziniYaz();

            if (degisti)
            {
                AssetDatabase.Refresh();
            }
        }

        /// <summary>Dizin dosyasını içerikten yeniden üretir; değiştiyse yazar.</summary>
        private static bool DiziniYaz()
        {
            if (!Directory.Exists(HedefKlasor))
            {
                return false;
            }

            string dizin = VeriHazirlayici.DizinUret(HedefKlasor);
            string yol = Path.Combine(HedefKlasor, VeriHazirlayici.DizinDosyasi);
            if (File.Exists(yol) && File.ReadAllText(yol) == dizin)
            {
                return false;
            }

            File.WriteAllText(yol, dizin);
            return true;
        }

        private static bool Kopyala(string kaynak, string hedef)
        {
            if (!File.Exists(kaynak))
            {
                Debug.LogWarning("CatRoyal: kaynak dosya bulunamadı: " + kaynak);
                return false;
            }

            string icerik = File.ReadAllText(kaynak);
            if (File.Exists(hedef) && File.ReadAllText(hedef) == icerik)
            {
                return false;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(hedef));
            File.WriteAllText(hedef, icerik);
            return true;
        }
    }

    /// <summary>Derlemeden önce veriyi ve dizinini eşitler: derlenen oyun güncel listeyi taşır.</summary>
    internal sealed class VeriDerlemeOncesi : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => VeriEsitleyici.Esitle();
    }
}
