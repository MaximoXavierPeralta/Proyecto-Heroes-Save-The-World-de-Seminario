using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Aplica la imagen del juego (Assets/BuildIcon/GameIcon.png) como icono del
/// ejecutable para la plataforma Standalone. Se ejecuta automaticamente antes
/// de cada build, incluido el build en batchmode, asi el .exe y la ventana del
/// juego siempre salen con el icono correcto.
/// </summary>
public class BuildIconSetup : IPreprocessBuildWithReport
{
    private const string IconAssetPath = "Assets/BuildIcon/GameIcon.png";

    public int callbackOrder { get { return 0; } }

    public void OnPreprocessBuild(BuildReport report)
    {
        ApplyIcon();
    }

    [MenuItem("Tools/Aplicar icono del juego")]
    public static void ApplyIcon()
    {
        TextureImporter importer = AssetImporter.GetAtPath(IconAssetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[BuildIconSetup] No se encontro el icono en " + IconAssetPath);
            return;
        }

        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAssetPath);
        if (icon == null)
        {
            Debug.LogError("[BuildIconSetup] No se pudo cargar " + IconAssetPath);
            return;
        }

        NamedBuildTarget target = NamedBuildTarget.Standalone;

        Texture2D[] existing = PlayerSettings.GetIcons(target, IconKind.Application);
        int slots = (existing != null && existing.Length > 0) ? existing.Length : 8;

        Texture2D[] icons = new Texture2D[slots];
        for (int i = 0; i < slots; i++)
        {
            icons[i] = icon;
        }

        PlayerSettings.SetIcons(target, icons, IconKind.Application);

        AssetDatabase.SaveAssets();
        Debug.Log("[BuildIconSetup] Icono del juego aplicado (Standalone, " + slots + " tamanos).");
    }
}
