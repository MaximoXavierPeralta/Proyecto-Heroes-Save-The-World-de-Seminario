using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class GameFontBootstrap
{
    private static Font legacyFont;
    private static TMP_FontAsset textMeshProFont;

    public static Font LegacyFont { get { return legacyFont; } }
    public static TMP_FontAsset TextMeshProFont { get { return textMeshProFont; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        SceneManager.sceneLoaded -= ApplyFontsToScene;
        legacyFont = null;
        textMeshProFont = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        legacyFont = Resources.Load<Font>("Fonts/BoldPixels");
        if (legacyFont == null)
        {
            Debug.LogError("No se pudo cargar Assets/Resources/Fonts/BoldPixels.ttf.");
            return;
        }

        FontEngineError fontEngineError = FontEngine.InitializeFontEngine();
        if (fontEngineError != FontEngineError.Success)
        {
            Debug.LogError("No se pudo inicializar el motor de fuentes: " + fontEngineError + ".");
            return;
        }

        textMeshProFont = TMP_FontAsset.CreateFontAsset(
            legacyFont,
            32,
            1,
            GlyphRenderMode.RASTER_HINTED,
            1024,
            1024,
            AtlasPopulationMode.Dynamic,
            true);
        if (textMeshProFont == null)
        {
            Debug.LogError("No se pudo crear la fuente TMP de BoldPixels.");
            return;
        }

        textMeshProFont.name = "BoldPixels Runtime Bitmap";
        foreach (Texture2D atlas in textMeshProFont.atlasTextures)
        {
            if (atlas != null)
            {
                atlas.filterMode = FilterMode.Point;
                atlas.wrapMode = TextureWrapMode.Clamp;
            }
        }

        TMP_Settings.defaultFontAsset = textMeshProFont;
        SceneManager.sceneLoaded += ApplyFontsToScene;
    }

    private static void ApplyFontsToScene(Scene scene, LoadSceneMode mode)
    {
        if (textMeshProFont == null || legacyFont == null || !scene.IsValid())
        {
            return;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
            foreach (Canvas canvas in canvases)
            {
                canvas.pixelPerfect = true;
            }

            TMP_Text[] textMeshProTexts = root.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text text in textMeshProTexts)
            {
                text.font = textMeshProFont;
            }

            Text[] legacyTexts = root.GetComponentsInChildren<Text>(true);
            foreach (Text text in legacyTexts)
            {
                text.font = legacyFont;
            }
        }

        Material legacyMaterial = legacyFont.material;
        if (legacyMaterial != null && legacyMaterial.mainTexture != null)
        {
            legacyMaterial.mainTexture.filterMode = FilterMode.Point;
        }
    }
}
