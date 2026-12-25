using System.IO;
using CatRoyal.Sunum.Cati;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// Arayüzün Türkçe karakterli TextMesh Pro yazı tipini üretir (S1-15). TMP Essentials içe aktarılmamışsa önce onu
    /// içe aktarır (paketin kendi <c>TMP Essential Resources</c> dosyası; internetten bir şey inmez). Yazı tipi
    /// projedeki Roboto Black'ten (Apache 2.0; ğ, ş, ı, İ, ç, ö, ü harflerini içerir) üretilen bir SDF
    /// varlığıdır: statik atlaslı; Türkçe harfler, ASCII ve yaygın noktalama atlasa önceden eklenir (listede olmayan nadir harf TMP'nin varsayılan yazı tipine düşer). Var olan varlığa
    /// dokunulmaz. Varlık <c>Resources</c> altındadır, bu yüzden <see cref="UiTema.YaziTipi"/> onu kendiliğinden bulur.
    /// </summary>
    public static class PrefabYaziTipiUretici
    {
        internal const string EssentialsPaketi = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        internal const string EssentialsAyari = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        internal const string KaynakYaziTipi = "Assets/Sunum/UI/Cati/YaziTipi/Roboto-Black.ttf";
        internal const string YaziTipiKlasoru = "Assets/Sunum/UI/Cati/Resources/CatRoyal";
        internal const string YaziTipiYolu = YaziTipiKlasoru + "/UiYazisi SDF.asset";

        /// <summary>Atlasa önceden eklenen karakterler: ASCII, Türkçe harfler, yaygın noktalama ve simgeler.</summary>
        internal const string OnYuklenenKarakterler =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~"
            + "çÇğĞıİöÖşŞüÜâÂîÎûÛêÊôÔ"
            + "—–‘’“”…•·×°€∞→←";

        /// <summary>Yazı tipini üretmeye yeten her şeyi hazırlar (Essentials + yazı tipi). Menü ve batch girişi.</summary>
        [MenuItem("CatRoyal/Arayüz/Yazı Tipini Üret")]
        public static void YaziTipiniUret()
        {
            EssentialsiIceAktar();
            YaziTipiVarlginiUret();
        }

        /// <summary>Var olan yazı tipini kaynak dosyadan yeniden üretir; kimliği (GUID) korunur, prefabların malzemesi yenilenir.</summary>
        [MenuItem("CatRoyal/Arayüz/Yazı Tipini Yenile")]
        public static string YaziTipiniYenile()
        {
            string meta = File.Exists(YaziTipiYolu + ".meta") ? File.ReadAllText(YaziTipiYolu + ".meta") : null;
            File.Delete(YaziTipiYolu);
            File.Delete(YaziTipiYolu + ".meta");
            AssetDatabase.Refresh();
            YaziTipiVarlginiUret();
            if (meta != null)
            {
                File.WriteAllText(YaziTipiYolu + ".meta", meta);
                AssetDatabase.Refresh();
                AssetDatabase.ImportAsset(YaziTipiYolu, ImportAssetOptions.ForceUpdate);
            }

            var yazi = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(YaziTipiYolu);
            int sayi = 0;
            foreach (string kimlik in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Sunum" }))
            {
                string yol = AssetDatabase.GUIDToAssetPath(kimlik);
                var kok = PrefabUtility.LoadPrefabContents(yol);
                bool degisti = false;
                foreach (var metin in kok.GetComponentsInChildren<TMP_Text>(true))
                {
                    metin.font = yazi;
                    metin.fontSharedMaterial = yazi.material;
                    degisti = true;
                }

                if (degisti)
                {
                    PrefabUtility.SaveAsPrefabAsset(kok, yol);
                    sayi++;
                }

                PrefabUtility.UnloadPrefabContents(kok);
            }

            return "yazi=" + (yazi != null ? yazi.faceInfo.familyName : "yok") + " prefab=" + sayi;
        }

        /// <summary>Batch giriş: Essentials'ı içe aktarır ve çıkar (varlıklar bir sonraki içe aktarmada hazır olur).</summary>
        public static void BatchEssentials()
        {
            bool yeni = EssentialsiIceAktar();
            Debug.Log("PREFAB_YAZI essentials_ice_aktarildi=" + yeni);
        }

        /// <summary>Batch giriş: yazı tipi varlığını üretir.</summary>
        public static void BatchYaziTipi()
        {
            bool yeni = YaziTipiVarlginiUret();
            Debug.Log("PREFAB_YAZI yazi_tipi_uretildi=" + yeni + " yol=" + YaziTipiYolu);
        }

        /// <summary>TMP Essentials içe aktarılmamışsa içe aktarır. Yeni aktardıysa true.</summary>
        internal static bool EssentialsiIceAktar()
        {
            if (File.Exists(EssentialsAyari) || AssetDatabase.LoadAssetAtPath<Object>(EssentialsAyari) != null)
            {
                return false;
            }

            AssetDatabase.ImportPackage(EssentialsPaketi, false);
            AssetDatabase.Refresh();
            return true;
        }

        /// <summary>Yazı tipi varlığı yoksa üretir ve kaydeder. Üretildiyse true.</summary>
        internal static bool YaziTipiVarlginiUret()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(YaziTipiYolu) != null)
            {
                return false;
            }

            var kaynak = AssetDatabase.LoadAssetAtPath<Font>(KaynakYaziTipi);
            if (kaynak == null)
            {
                Debug.LogError("CatRoyal: kaynak yazı tipi yok: " + KaynakYaziTipi);
                return false;
            }

            Directory.CreateDirectory(YaziTipiKlasoru);
            const string ad = "UiYazisi SDF";
            var yazi = TMP_FontAsset.CreateFontAsset(
                kaynak, 64, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            yazi.name = ad;

            // Yazı zaten en kalın kesim: "kalın" biçimi yalnız hafifçe şişirir (köşeler yuvarlanır), harf arasını açmaz.
            yazi.boldStyle = 0.35f;
            yazi.boldSpacing = 1f;

            AssetDatabase.CreateAsset(yazi, YaziTipiYolu);
            yazi.atlasTextures[0].name = ad + " Atlas";
            AssetDatabase.AddObjectToAsset(yazi.atlasTextures[0], yazi);
            yazi.material.name = ad + " Material";
            AssetDatabase.AddObjectToAsset(yazi.material, yazi);

            if (!yazi.TryAddCharacters(OnYuklenenKarakterler, out string eksik))
            {
                Debug.LogWarning("CatRoyal: yazı tipinde bulunmayan karakterler: " + eksik);
            }

            // Statik atlas: eklenen karakterler varlıkta kalır (TMP, dinamik varlıkların verisini editör kapanırken siler),
            // çalışma anında glif üretilmez, derlemeye kaynak yazı tipi dosyası girmez. Listede olmayan nadir harf TMP'nin
            // varsayılan yazı tipine düşer.
            yazi.atlasPopulationMode = AtlasPopulationMode.Static;

            EditorUtility.SetDirty(yazi);
            EditorUtility.SetDirty(yazi.material);
            foreach (var doku in yazi.atlasTextures)
            {
                EditorUtility.SetDirty(doku);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return true;
        }
    }
}
