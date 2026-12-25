using System.Collections;
using System.IO;
using CatRoyal.Cekirdek.Tasarim;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Kurtarma;
using UnityEngine;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// Kurtarma sahnelerinin kapak resimlerini (ana ekrandaki macera kartları) sahnelerin kendisinden çeker. Sahne
    /// değişince oyun modunda yeniden çalıştırılır; <c>Resources/Gorseller/ui/kapak_*.png</c> dosyalarını yazar.
    /// </summary>
    public static class KapakCekici
    {
        private const int En = 768;
        private const int Boy = 432;

        private sealed class Calistirici : MonoBehaviour
        {
        }

        public static void Cek()
        {
            if (Application.isPlaying)
            {
                var nesne = new GameObject("KapakCekici");
                nesne.AddComponent<Calistirici>().StartCoroutine(Akis(nesne));
            }
        }

        private static IEnumerator Akis(GameObject calistirici)
        {
            var sahneler = new[]
            {
                KurtarmaSahneleri.Zindan, KurtarmaSahneleri.Yumak, KurtarmaSahneleri.Darphane, KurtarmaSahneleri.Bal, KurtarmaSahneleri.Pelikan,
            };
            float gorunen = KurtarmaSahnesi.En * Boy / En;
            foreach (string ad in sahneler)
            {
                var uzak = new Vector3(5000f, 5000f, 0f);
                var kok = new GameObject("Kapak", typeof(RectTransform), typeof(Canvas));
                kok.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var alan = (RectTransform)kok.transform;
                alan.position = uzak;
                alan.sizeDelta = new Vector2(KurtarmaSahnesi.En, gorunen);
                var sahne = KurtarmaSahnesi.Kur(alan, UiTema.Varsayilan, ad);
                sahne.GorunenBoy = gorunen;
                sahne.OnizlemeyeGec();

                var kamera = new GameObject("KapakKamerasi").AddComponent<Camera>();
                kamera.orthographic = true;
                kamera.orthographicSize = gorunen / 2f;
                kamera.aspect = En / (float)Boy;
                kamera.transform.position = uzak + new Vector3(0f, 0f, -100f);
                kamera.farClipPlane = 200f;
                kamera.clearFlags = CameraClearFlags.SolidColor;
                kamera.backgroundColor = Color.black;
                var hedef = new RenderTexture(En, Boy, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                kamera.targetTexture = hedef;
                kamera.enabled = false;
                for (float t = 0f; t < 1.2f; t += 0.05f)
                {
                    sahne.Guncelle(0.05f);
                    yield return null;
                }

                foreach (var balon in kok.GetComponentsInChildren<KonusmaBalonu>())
                {
                    balon.gameObject.SetActive(false);
                }

                yield return new WaitForEndOfFrame();
                kamera.Render();
                RenderTexture.active = hedef;
                var doku = new Texture2D(En, Boy, TextureFormat.RGB24, false);
                doku.ReadPixels(new Rect(0, 0, En, Boy), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes("Assets/Resources/Gorseller/ui/kapak_" + ad + ".png", doku.EncodeToPNG());
                Object.Destroy(doku);
                Object.Destroy(kok);
                Object.Destroy(kamera.gameObject);
                hedef.Release();
            }

            Object.Destroy(calistirici);
            Debug.Log("KapakCekici: kapaklar hazır.");
        }
    }
}
