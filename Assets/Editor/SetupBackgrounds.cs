using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class SetupBackgrounds
{
    [MenuItem("Herramientas/Configurar Backgrounds")]
    public static void Configure()
    {
        ConfigureTextures();
        CreateBackgroundInActiveScene();
        Debug.Log("¡Backgrounds configurados!");
    }

    private static void ConfigureTextures()
    {
        string[] paths = {
            "Assets/Resources/Backgrounds/Shift_the_lighting.png",
            "Assets/Resources/Backgrounds/Nivel2_SnowMountain.png",
            "Assets/Backgrounds/Shift_the_lighting.png",
            "Assets/Backgrounds/Nivel2_SnowMountain.png"
        };

        foreach (string path in paths)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 64f;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
                Debug.Log("Configurado: " + path);
            }
        }
    }

    private static void CreateBackgroundInActiveScene()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        string sceneName = scene.name;

        string bgName = sceneName == "Nivel2" ? "Nivel2_SnowMountain" : "Shift_the_lighting";
        Sprite bgSprite = Resources.Load<Sprite>("Backgrounds/" + bgName);

        if (bgSprite == null)
        {
            Debug.LogError("No se pudo cargar el sprite: Backgrounds/" + bgName);
            return;
        }

        // Buscar si ya existe un fondo
        GameObject existingBg = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer sr in renderers)
            {
                if (sr.gameObject.name.Contains("Fondo", System.StringComparison.OrdinalIgnoreCase) ||
                    sr.gameObject.name.Contains("Background", System.StringComparison.OrdinalIgnoreCase))
                {
                    existingBg = sr.gameObject;
                    break;
                }
            }
            if (existingBg != null) break;
        }

        GameObject bgObject;
        if (existingBg != null)
        {
            bgObject = existingBg;
            Debug.Log("Usando fondo existente: " + existingBg.name);
        }
        else
        {
            bgObject = new GameObject("Fondo " + bgName);
            SceneManager.MoveGameObjectToScene(bgObject, scene);
        }

        SpriteRenderer renderer = bgObject.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = bgObject.AddComponent<SpriteRenderer>();
        }

        renderer.sprite = bgSprite;
        renderer.sortingOrder = -30;
        bgObject.transform.position = Vector3.zero;

        // Escalar para cubrir la cámara
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float camHeight = cam.orthographicSize * 2f;
            float camWidth = camHeight * cam.aspect;
            float spriteWidth = bgSprite.bounds.size.x;
            float spriteHeight = bgSprite.bounds.size.y;
            float scaleX = camWidth / spriteWidth * 1.1f;
            float scaleY = camHeight / spriteHeight * 1.1f;
            float scale = Mathf.Max(scaleX, scaleY);
            bgObject.transform.localScale = new Vector3(scale, scale, 1f);
        }

        Debug.Log("Fondo creado en escena: " + sceneName + " -> " + bgName);
    }
}