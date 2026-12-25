using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// Geliştirici aracı: Editor açıkken testleri koşturur ve özeti <c>Temp/test_sonucu.txt</c>'ye yazar. Ekran
    /// sürücüsünün "test EditMode|PlayMode [ad deseni]" komutu çağırır (adıyla, yansımayla). Desen test adına uygulanan
    /// düzenli ifadedir; verilmezse kipin bütün testleri koşar.
    /// </summary>
    [InitializeOnLoad]
    public static class TestKosucu
    {
        // Play Mode testlerinde alan yeniden yüklenir: geri çağrı her yüklemede yeniden kaydedilir.
        static TestKosucu()
        {
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new Geri());
        }

        private static readonly string Dosya = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "test_sonucu.txt"));

        public static void Kostur(string kip)
        {
            if (File.Exists(Dosya))
            {
                File.Delete(Dosya);
            }

            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            var parcalar = kip.Split(new[] { ' ' }, 2);
            var suzgec = new Filter { testMode = parcalar[0] == "PlayMode" ? TestMode.PlayMode : TestMode.EditMode };
            if (parcalar.Length > 1)
            {
                suzgec.groupNames = new[] { parcalar[1] };
            }

            api.Execute(new ExecutionSettings(suzgec));
        }

        private sealed class Geri : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                var yazi = new StringBuilder();
                yazi.AppendLine("gecen " + result.PassCount + " kalan " + result.FailCount + " atlanan " + result.SkipCount + " sonuc " + result.TestStatus);
                Yaz(result, yazi);
                File.WriteAllText(Dosya, yazi.ToString());
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }

            private static void Yaz(ITestResultAdaptor sonuc, StringBuilder yazi)
            {
                if (!sonuc.HasChildren && sonuc.TestStatus == TestStatus.Failed)
                {
                    yazi.AppendLine("KALDI " + sonuc.FullName + ": " + sonuc.Message);
                }

                if (sonuc.HasChildren)
                {
                    foreach (var cocuk in sonuc.Children)
                    {
                        Yaz(cocuk, yazi);
                    }
                }
            }
        }
    }
}
