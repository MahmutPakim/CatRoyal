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

        /// <summary>
        /// Kurtarma sahnelerinin katmanları (<c>Araclar/SahneUret</c> üretir): boyları ve yerleri kendi
        /// <c>yerlesim.json</c> dosyalarındadır, anahtar şemasına girmezler.
        /// </summary>
        private static bool SahneKatmaniMi(string anahtar) =>
            anahtar.StartsWith(Kurtarma.KurtarmaKatmanlari.Klasor, System.StringComparison.Ordinal)
            || anahtar.StartsWith(AnaEkran.SarayOdasi.Klasor, System.StringComparison.Ordinal);

        // Kurallar değişirse görseller yeniden içe aktarılır.
        public override uint GetVersion() => 7;

        /// <summary>
        /// Dosyanın şartname ölçüsünün kaç katı olduğu. İki kat kesilen tahta görseli dünyada aynı boyda durur, yalnız
        /// keskinleşir: PPU ve dilim kenarlığı aynı katla çarpılır. Tam kat değilse 1 döner ve ölçü uyarısı verilir.
        /// </summary>
        private static int Kat(GorselTanimi tanim, int en, int boy)
        {
            int kat = tanim != null ? en / tanim.Genislik : 1;
            return kat > 1 && en == tanim.Genislik * kat && boy == tanim.Yukseklik * kat ? kat : 1;
        }

        private void OnPreprocessTexture()
        {
            if (!GorselKlasorundeMi(assetPath))
            {
                return;
            }

            var ice = (TextureImporter)assetImporter;
            string anahtar = AnahtarOlustur(assetPath);
            bool sahne = SahneKatmaniMi(anahtar);
            var tanim = GorselKatalogu.TanimBul(anahtar);
            float ppu = tanim != null ? tanim.Ppu : sahne ? 100f : GorselKatalogu.HucrePikseli;

            ice.textureType = TextureImporterType.Sprite;
            ice.spriteImportMode = SpriteImportMode.Single;
            ice.GetSourceTextureWidthAndHeight(out int en, out int boy);
            int kat = Kat(tanim, en, boy);
            ice.spritePixelsPerUnit = ppu * kat;

            // Kral, iki kat kesilen taşlar ve mini oyunun nesneleri göstergede ve pencerede asıllarından çok küçük de
            // çizilir; küçülünce kenarları tırtıklanmasın diye mip zinciri ister.
            bool kuculur = kat > 1
                || (sahne && Mathf.Max(en, boy) <= 1024)
                || assetPath.EndsWith("/kral_parcalar.png", System.StringComparison.Ordinal)
                || (tanim != null && tanim.Grup == "minioyun" && !tanim.DokuzDilim);
            ice.mipmapEnabled = kuculur;
            ice.mipMapBias = kuculur ? -0.6f : 0f;
            ice.filterMode = kuculur ? FilterMode.Trilinear : FilterMode.Bilinear;
            ice.wrapMode = TextureWrapMode.Clamp;
            ice.alphaIsTransparency = true;
            ice.sRGBTexture = true;
            ice.isReadable = false;
            ice.npotScale = TextureImporterNPOTScale.None;
            ice.maxTextureSize = 4096;
            ice.textureCompression = TextureImporterCompression.CompressedHQ;
            ice.crunchedCompression = false;

            var ayar = new TextureImporterSettings();
            ice.ReadTextureSettings(ayar);
            ayar.spriteAlignment = (int)SpriteAlignment.Custom;
            ayar.spritePivot = tanim != null ? tanim.Pivot : new Vector2(0.5f, 0.5f);
            ayar.spriteMeshType = sahne || (tanim != null && tanim.DokuzDilim) ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ice.SetTextureSettings(ayar);
            ice.spriteBorder = tanim != null ? tanim.Cerceve * kat
                : anahtar.StartsWith(Kurtarma.KurtarmaKatmanlari.Klasor + "ortak/pencere", System.StringComparison.Ordinal) ? new Vector4(120f, 120f, 120f, 120f)
                : Vector4.zero;
        }

        private void OnPostprocessTexture(Texture2D doku)
        {
            if (!GorselKlasorundeMi(assetPath))
            {
                return;
            }

            string anahtar = AnahtarOlustur(assetPath);
            if (SahneKatmaniMi(anahtar))
            {
                return;
            }

            var tanim = GorselKatalogu.TanimBul(anahtar);
            if (tanim == null)
            {
                Debug.LogWarning("CatRoyal: '" + anahtar + "' anahtar şemasında yok; varsayılan ayarla alındı (docs/gorsel_sartnamesi.md): " + assetPath);
                return;
            }

            int kat = Kat(tanim, doku.width, doku.height);
            if (doku.width != tanim.Genislik * kat || doku.height != tanim.Yukseklik * kat)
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
