using UnityEditor;
using UnityEngine;

namespace CatRoyal.Sunum.EditorAraclari
{
    /// <summary>
    /// İçe aktarma kuralları (S1-10): <c>Assets/Resources/Gorseller</c> altına giren her görsele piksel/birim, süzme,
    /// sıkıştırma, pivot ve dokuz dilim ayarı anahtara göre kendiliğinden uygulanır; elle ayar gerekmez. Ölçüler
    /// <see cref="GorselKatalogu"/> kayıtlarından gelir (docs/gorsel_sartnamesi.md ile aynı kaynak).
    /// </summary>
    public sealed class GorselIceAktarici : AssetPostprocessor
    {
        private const string Klasor = GorselKatalogu.VarlikKlasoru + "/";

        /// <summary>Yolu klasörden bağımsızlaştırır: "Assets/Resources/Gorseller/tas/renk_0.png" → "tas/renk_0".</summary>
        public static string AnahtarOlustur(string varlikYolu)
        {
            string goreli = varlikYolu.Substring(Klasor.Length);
            int nokta = goreli.LastIndexOf('.');
            return nokta >= 0 ? goreli.Substring(0, nokta) : goreli;
        }

        public static bool GorselKlasorundeMi(string varlikYolu) =>
            varlikYolu != null && varlikYolu.StartsWith(Klasor, System.StringComparison.Ordinal);

        // Kurallar değişirse görseller yeniden içe aktarılır.
        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (!GorselKlasorundeMi(assetPath))
            {
                return;
            }

            var ice = (TextureImporter)assetImporter;
            var tanim = GorselKatalogu.TanimBul(AnahtarOlustur(assetPath));
            float ppu = tanim != null ? tanim.Ppu : GorselKatalogu.HucrePikseli;

            ice.textureType = TextureImporterType.Sprite;
            ice.spriteImportMode = SpriteImportMode.Single;
            ice.spritePixelsPerUnit = ppu;
            ice.mipmapEnabled = false;
            ice.filterMode = FilterMode.Bilinear;
            ice.wrapMode = TextureWrapMode.Clamp;
            ice.alphaIsTransparency = true;
            ice.sRGBTexture = true;
            ice.isReadable = false;
            ice.npotScale = TextureImporterNPOTScale.None;
            ice.maxTextureSize = 2048;
            ice.textureCompression = TextureImporterCompression.CompressedHQ;
            ice.crunchedCompression = false;

            var ayar = new TextureImporterSettings();
            ice.ReadTextureSettings(ayar);
            ayar.spriteAlignment = (int)SpriteAlignment.Custom;
            ayar.spritePivot = tanim != null ? tanim.Pivot : new Vector2(0.5f, 0.5f);
            ayar.spriteMeshType = tanim != null && tanim.DokuzDilim ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ice.SetTextureSettings(ayar);
            ice.spriteBorder = tanim != null ? tanim.Cerceve : Vector4.zero;
        }

        private void OnPostprocessTexture(Texture2D doku)
        {
            if (!GorselKlasorundeMi(assetPath))
            {
                return;
            }

            string anahtar = AnahtarOlustur(assetPath);
            var tanim = GorselKatalogu.TanimBul(anahtar);
            if (tanim == null)
            {
                Debug.LogWarning("CatRoyal: '" + anahtar + "' anahtar şemasında yok; varsayılan ayarla alındı (docs/gorsel_sartnamesi.md): " + assetPath);
                return;
            }

            if (doku.width != tanim.Genislik || doku.height != tanim.Yukseklik)
            {
                Debug.LogWarning(
                    "CatRoyal: " + assetPath + " şartnameye uymuyor: " + doku.width + "x" + doku.height +
                    " piksel; beklenen " + tanim.Genislik + "x" + tanim.Yukseklik + ".");
            }
        }

        // Klasöre dosya eklenince, silinince ya da değişince katalog önbelleği boşalır; yer tutucu yerine dosya görünür.
        private static void OnPostprocessAllAssets(string[] ice, string[] silinen, string[] tasinan, string[] tasinanEski)
        {
            foreach (var kume in new[] { ice, silinen, tasinan, tasinanEski })
            {
                foreach (string yol in kume)
                {
                    if (GorselKlasorundeMi(yol))
                    {
                        GorselKatalogu.OnbellegiSifirla();
                        return;
                    }
                }
            }
        }
    }
}
