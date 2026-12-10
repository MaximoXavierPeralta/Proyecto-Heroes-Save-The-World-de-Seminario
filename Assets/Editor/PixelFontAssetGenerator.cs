using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Genera el asset de fuente TMP (BoldPixels SDF) a partir de la fuente
/// BoldPixels.ttf. Al quedar serializado, su material guarda la referencia al
/// shader de TextMeshPro, que de ese modo siempre termina incluido en el build.
/// </summary>
public static class PixelFontAssetGenerator
{
    private const string SourceFontPath = "Assets/Resources/Fonts/BoldPixels.ttf";
    private const string OutputPath = "Assets/Resources/Fonts/BoldPixels SDF.asset";

    [MenuItem("Tools/Generar fuente pixel BoldPixels SDF")]
    public static void Generate()
    {
        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
        if (sourceFont == null)
        {
            Debug.LogError("[PixelFontAssetGenerator] No se encontró " + SourceFontPath);
            return;
        }

        FontEngine.InitializeFontEngine();

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            32,
            1,
            GlyphRenderMode.RASTER_HINTED,
            1024,
            1024,
            AtlasPopulationMode.Dynamic,
            true);

        if (fontAsset == null)
        {
            Debug.LogError("[PixelFontAssetGenerator] TMP_FontAsset.CreateFontAsset devolvió null.");
            return;
        }

        fontAsset.name = "BoldPixels SDF";
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.isMultiAtlasTexturesEnabled = true;

        Material material = fontAsset.material;
        if (material != null)
        {
            material.name = "BoldPixels SDF Material";
        }

        AssetDatabase.CreateAsset(fontAsset, OutputPath);

        if (material != null)
        {
            AssetDatabase.AddObjectToAsset(material, fontAsset);
        }

        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                Texture2D atlas = fontAsset.atlasTextures[i];
                if (atlas == null)
                {
                    continue;
                }

                atlas.name = "BoldPixels SDF Atlas " + i;
                AssetDatabase.AddObjectToAsset(atlas, fontAsset);
            }
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[PixelFontAssetGenerator] Fuente generada en " + OutputPath);
    }
}
