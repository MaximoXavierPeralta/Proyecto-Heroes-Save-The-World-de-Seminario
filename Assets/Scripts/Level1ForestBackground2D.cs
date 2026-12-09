using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public class Level1ForestBackground2D : MonoBehaviour
{
    private const string GeneratedRootName = "Generated Forest Layers";
    private const string ResourcesBasePath = "Backgrounds/Level1/Layers/";
    private const float PixelsPerUnit = 72f;
    private const float SkyAndForestY = 0.25f;
    private const float SkyAndForestScale = 3f;
    private const float GroundY = -3.05f;
    private const float GroundScale = 2.2f;
    private const float TreeBaseY = -2.62f;

    private static readonly float[] TreePositionsX =
    {
        -42f, -36.5f, -31f, -25.5f, -20f, -15f, -10.5f, -7.2f,
        5.8f, 9.5f, 14f, 19.5f, 25f, 30.5f, 36f, 41.5f
    };

    private static readonly float[] TreeScales =
    {
        1.75f, 1.55f, 1.85f, 1.65f, 1.9f, 1.6f, 1.8f, 1.55f,
        1.65f, 1.85f, 1.6f, 1.9f, 1.7f, 1.8f, 1.55f, 1.75f
    };

    private readonly List<Sprite> runtimeSprites = new List<Sprite>();
    private Sprite skySprite;
    private Sprite forestSprite;
    private Sprite groundSprite;
    private Sprite treeSprite;

    private void OnEnable()
    {
        RebuildLayers();
    }

    private void LateUpdate()
    {
        if (skySprite == null || forestSprite == null || groundSprite == null || treeSprite == null ||
            transform.Find(GeneratedRootName) == null)
        {
            RebuildLayers();
        }
    }

    private void OnDisable()
    {
        CleanupGenerated();
    }

    public void RebuildLayers()
    {
        CleanupGenerated();

        Texture2D backTex = LoadLayerTexture("back");
        Texture2D middleTex = LoadLayerTexture("middle");
        Texture2D tilesetTex = LoadLayerTexture("tileset");
        Texture2D treeTex = LoadLayerTexture("tree");

        if (backTex == null || middleTex == null || tilesetTex == null || treeTex == null)
        {
            return;
        }

        skySprite = CreateLayerSprite(
            backTex,
            new Rect(0f, 0f, backTex.width, backTex.height),
            new Vector2(0.5f, 0.5f));
        forestSprite = CreateLayerSprite(
            middleTex,
            new Rect(0f, 0f, middleTex.width, middleTex.height),
            new Vector2(0.5f, 0.5f));

        float groundX = tilesetTex.width >= 96 ? 32f : 0f;
        float groundW = tilesetTex.width >= 96 ? 64f : tilesetTex.width;
        groundSprite = CreateLayerSprite(
            tilesetTex,
            new Rect(groundX, 0f, groundW, tilesetTex.height),
            new Vector2(0.5f, 0.5f));
        treeSprite = CreateLayerSprite(
            treeTex,
            new Rect(0f, 0f, treeTex.width, treeTex.height),
            new Vector2(0.5f, 0f));

        GameObject root = new GameObject(GeneratedRootName);
        root.transform.SetParent(transform, false);
        ApplyEditorFlags(root);

        float skyTileWidth = (backTex.width / PixelsPerUnit) * SkyAndForestScale;
        BuildTiledLayer(
            root.transform,
            "Magical Road - Sky",
            skySprite,
            SkyAndForestY,
            SkyAndForestScale,
            skyTileWidth,
            56f,
            -30,
            true,
            0.05f);

        float forestTileWidth = (middleTex.width / PixelsPerUnit) * SkyAndForestScale;
        BuildTiledLayer(
            root.transform,
            "Magical Road - Forest Path",
            forestSprite,
            SkyAndForestY,
            SkyAndForestScale,
            forestTileWidth,
            56f,
            -20,
            true,
            0.25f);

        BuildTreesLayer(root.transform, treeSprite);

        float groundTileWidth = (groundW / PixelsPerUnit) * GroundScale;
        BuildTiledLayer(
            root.transform,
            "Magical Road - Ground",
            groundSprite,
            GroundY,
            GroundScale,
            groundTileWidth,
            50f,
            -10,
            false,
            0f);
    }

    private void BuildTiledLayer(
        Transform parent,
        string layerName,
        Sprite sprite,
        float posY,
        float scale,
        float tileWidth,
        float halfSpan,
        int sortingOrder,
        bool addParallax,
        float parallaxFactor)
    {
        GameObject layerObj = new GameObject(layerName);
        layerObj.transform.SetParent(parent, false);
        ApplyEditorFlags(layerObj);

        if (addParallax && Application.isPlaying)
        {
            ParallaxLayer2D parallax = layerObj.AddComponent<ParallaxLayer2D>();
            parallax.Configure(parallaxFactor, 0f, tileWidth);
        }

        int halfCount = Mathf.CeilToInt(halfSpan / tileWidth);
        for (int i = -halfCount; i <= halfCount; i++)
        {
            GameObject tile = new GameObject(layerName + " " + (i + halfCount).ToString("00"));
            tile.transform.SetParent(layerObj.transform, false);
            tile.transform.localPosition = new Vector3(i * tileWidth, posY, 0f);
            tile.transform.localScale = new Vector3(scale, scale, 1f);
            ApplyEditorFlags(tile);

            SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
        }
    }

    private void BuildTreesLayer(Transform parent, Sprite sprite)
    {
        GameObject treesObj = new GameObject("Magical Road - Foreground Trees");
        treesObj.transform.SetParent(parent, false);
        ApplyEditorFlags(treesObj);

        for (int i = 0; i < TreePositionsX.Length; i++)
        {
            float scale = TreeScales[i % TreeScales.Length];
            GameObject tree = new GameObject("Forest Tree " + (i + 1).ToString("00"));
            tree.transform.SetParent(treesObj.transform, false);
            tree.transform.localPosition = new Vector3(TreePositionsX[i], TreeBaseY, 0f);
            tree.transform.localScale = new Vector3(scale, scale, 1f);
            ApplyEditorFlags(tree);

            SpriteRenderer sr = tree.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -12;
            sr.flipX = (i % 2) == 1;
        }
    }

    private static Texture2D LoadLayerTexture(string fileName)
    {
        Texture2D tex = Resources.Load<Texture2D>(ResourcesBasePath + fileName);
        if (tex == null)
        {
            Debug.LogError("No se pudo cargar la textura del fondo del Nivel 1: " + ResourcesBasePath + fileName);
            return null;
        }

        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private Sprite CreateLayerSprite(Texture2D texture, Rect rect, Vector2 pivot)
    {
        Sprite sprite = Sprite.Create(texture, rect, pivot, PixelsPerUnit);
        if (!Application.isPlaying)
        {
            sprite.hideFlags = HideFlags.DontSave;
        }
        runtimeSprites.Add(sprite);
        return sprite;
    }

    private static void ApplyEditorFlags(GameObject target)
    {
        if (!Application.isPlaying)
        {
            target.hideFlags = HideFlags.DontSave;
        }
    }

    private void CleanupGenerated()
    {
        Transform existing = transform.Find(GeneratedRootName);
        if (existing != null)
        {
            if (Application.isPlaying)
            {
                Destroy(existing.gameObject);
            }
            else
            {
                DestroyImmediate(existing.gameObject);
            }
        }

        for (int i = 0; i < runtimeSprites.Count; i++)
        {
            if (runtimeSprites[i] == null)
            {
                continue;
            }

            if (Application.isPlaying)
            {
                Destroy(runtimeSprites[i]);
            }
            else
            {
                DestroyImmediate(runtimeSprites[i]);
            }
        }
        runtimeSprites.Clear();
        skySprite = null;
        forestSprite = null;
        groundSprite = null;
        treeSprite = null;
    }
}
