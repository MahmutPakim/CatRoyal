using System;
using System.Collections;
using System.IO;
using CatRoyal.Sunum.Cati;
using CatRoyal.Sunum.Karakter;
using UnityEditor;
using UnityEngine;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// Kralın bütün hâllerini yan yana, saydam zemine çeker: yeni bir duruş eklenince oyunu o ana getirmeden bakmak
    /// için. Oyun modunda çalışır; kareler <c>Temp/kral/</c> klasörüne yazılır.
    /// </summary>
    public static class KralSergisi
    {
        private const int KareBoyu = 480;
        private const int SutunSayisi = 5;

        private sealed class Calistirici : MonoBehaviour
        {
        }

        /// <summary>Her hâlden art arda altı kare: <c>Temp/kral/kare_0..5.png</c>.</summary>
        public static void Cek()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("KralSergisi oyun modunda çalışır.");
                return;
            }

            new GameObject("KralSergisi").AddComponent<Calistirici>().StartCoroutine(Akis());
        }

        /// <summary>Gösterge simgeleri için iki büyük kral (sakin, korkmuş): <c>Temp/kral/yuz_0..5.png</c>.</summary>
        public static void YuzCek()
        {
            if (Application.isPlaying)
            {
                new GameObject("KralSergisi").AddComponent<Calistirici>()
                    .StartCoroutine(Akis(new[] { KralHali.Bekliyor, KralHali.Korku, KralHali.Endise }, 1200, 3, "yuz_"));
            }
        }

        private static IEnumerator Akis() => Akis((KralHali[])Enum.GetValues(typeof(KralHali)), KareBoyu, SutunSayisi, "kare_");

        private static IEnumerator Akis(KralHali[] haller, int kutuBoyu, int sutun, string onek)
        {
            int satir = Mathf.CeilToInt(haller.Length / (float)sutun);
            int en = sutun * kutuBoyu, boy = satir * kutuBoyu;
            var tema = UiTema.Varsayilan;
            var uzak = new Vector3(5000f, 5000f, 0f);

            var kok = new GameObject("Sergi", typeof(RectTransform), typeof(Canvas));
            var tuval = kok.GetComponent<Canvas>();
            tuval.renderMode = RenderMode.WorldSpace;
            var alan = (RectTransform)kok.transform;
            alan.position = uzak;
            alan.sizeDelta = new Vector2(en, boy);

            var kamera = new GameObject("SergiKamerasi").AddComponent<Camera>();
            kamera.orthographic = true;
            kamera.orthographicSize = boy / 2f;
            kamera.aspect = en / (float)boy;
            kamera.transform.position = uzak + new Vector3(0f, 0f, -100f);
            kamera.farClipPlane = 200f;
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            var hedef = new RenderTexture(en, boy, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            kamera.targetTexture = hedef;
            kamera.enabled = false;

            for (int i = 0; i < haller.Length; i++)
            {
                var kutu = UiAraclari.Ac("Kral" + haller[i], alan);
                kutu.anchorMin = kutu.anchorMax = new Vector2(0f, 1f);
                kutu.pivot = new Vector2(0.5f, 0.5f);
                kutu.sizeDelta = new Vector2(kutuBoyu * 0.8f, kutuBoyu * 0.8f);
                kutu.anchoredPosition = new Vector2(((i % sutun) + 0.5f) * kutuBoyu, -((i / sutun) + 0.5f) * kutuBoyu);
                var kral = KralKarakteri.Kur(kutu, tema, golge: false);
                kral.Zorlanma = 0.6f;
                kral.Sifirla(haller[i]);
            }

            Directory.CreateDirectory("Temp/kral");
            for (int k = 0; k < 6; k++)
            {
                yield return new WaitForSecondsRealtime(k == 0 ? 0.75f : 0.33f);
                yield return new WaitForEndOfFrame();
                kamera.Render();
                RenderTexture.active = hedef;
                var doku = new Texture2D(en, boy, TextureFormat.RGBA32, false);
                doku.ReadPixels(new Rect(0, 0, en, boy), 0, 0);
                doku.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes("Temp/kral/" + onek + k + ".png", doku.EncodeToPNG());
                UnityEngine.Object.Destroy(doku);
            }

            File.WriteAllText("Temp/kral/haller.txt", string.Join("\n", haller));
            UnityEngine.Object.Destroy(kok);
            UnityEngine.Object.Destroy(kamera.gameObject);
            hedef.Release();
            Debug.Log("KralSergisi: 6 kare hazır.");
        }
    }
}
