using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public class Level3ChamberBackground2D : MonoBehaviour
{
    private const string GeneratedRootName = "Generated Chamber Layers";
    private const string ChamberTexturePath = "Backgrounds/Level3/Chamber/4x/02_the_chamber";
    private const string MagmaticBasePath = "Backgrounds/Level3/Magmatic/";
    private const float ChamberPixelsPerUnit = 64f;
    private const float ChamberY = 0.25f;
    private const float ChamberScale = 1.12f;
    private const float TilePixelsPerUnit = 32f;
    private const float TileScale = 1.45f;
    private const float FloorSurfaceY = -2.438889f;
    private const float ArenaHalfSpan = 48f;

    private static readonly string[] TopGroundTextures =
    {
        "terrain/rock-bank/tile_00",
        "terrain/rock-bank/tile_01",
        "terrain/rock-bank/tile_03",
        "terrain/rock-bank/tile_00",
        "terrain/lava-path/tile_00",
        "terrain/rock-bank/tile_02",
        "terrain/rock-bank/tile_01"
    };

    private static readonly string[] LowerGroundTextures =
    {
        "terrain/rock-bank/tile_01",
        "terrain/rock-bank/tile_03",
        "terrain/lava-path/tile_06",
        "terrain/rock-bank/tile_00",
        "terrain/rock-bank/tile_02"
    };

    private readonly List<Sprite> runtimeSprites = new List<Sprite>();
    private readonly Dictionary<string, Sprite> tileSpriteCache = new Dictionary<string, Sprite>();
    private Sprite chamberSprite;

    private void OnEnable()
    {
        RebuildLayers();
    }

    private void LateUpdate()
    {
        if (chamberSprite == null || transform.Find(GeneratedRootName) == null)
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

        Texture2D chamberTex = LoadTexture(ChamberTexturePath);
        if (chamberTex == null)
        {
            return;
        }

        chamberSprite = CreateManagedSprite(
            chamberTex,
            new Rect(0f, 0f, chamberTex.width, chamberTex.height),
            new Vector2(0.5f, 0.5f),
            ChamberPixelsPerUnit);

        GameObject root = new GameObject(GeneratedRootName);
        root.transform.SetParent(transform, false);
        ApplyEditorFlags(root);

        BuildChamberBackdrop(root.transform, chamberTex);
        BuildGroundStructure(root.transform);
    }

    private void BuildChamberBackdrop(Transform parent, Texture2D chamberTex)
    {
        GameObject backdropObj = new GameObject("The Chamber - Backdrop");
        backdropObj.transform.SetParent(parent, false);
        ApplyEditorFlags(backdropObj);

        float tileWidth = (chamberTex.width / ChamberPixelsPerUnit) * ChamberScale;
        if (Application.isPlaying)
        {
            ParallaxLayer2D parallax = backdropObj.AddComponent<ParallaxLayer2D>();
            parallax.Configure(0.25f, 0f, tileWidth);
        }

        int halfCount = Mathf.CeilToInt(54f / tileWidth);
        for (int i = -halfCount; i <= halfCount; i++)
        {
            GameObject panel = new GameObject("Chamber Panel " + (i + halfCount).ToString("00"));
            panel.transform.SetParent(backdropObj.transform, false);
            panel.transform.localPosition = new Vector3(i * tileWidth, ChamberY, 0f);
            panel.transform.localScale = new Vector3(ChamberScale, ChamberScale, 1f);
            ApplyEditorFlags(panel);

            SpriteRenderer sr = panel.AddComponent<SpriteRenderer>();
            sr.sprite = chamberSprite;
            sr.sortingOrder = -30;
        }
    }

    private void BuildGroundStructure(Transform parent)
    {
        Sprite[] topSprites = LoadSpriteList(TopGroundTextures, new Vector2(0.5f, 0.5f));
        Sprite[] lowerSprites = LoadSpriteList(LowerGroundTextures, new Vector2(0.5f, 0.5f));
        if (topSprites.Length == 0 || lowerSprites.Length == 0)
        {
            return;
        }

        GameObject floorObj = new GameObject("Magmatic - Arena Floor");
        floorObj.transform.SetParent(parent, false);
        ApplyEditorFlags(floorObj);

        float tileSize = (32f / TilePixelsPerUnit) * TileScale;
        float topRowY = FloorSurfaceY - tileSize * 0.5f;
        float lowerRowY = topRowY - tileSize;
        int halfCount = Mathf.CeilToInt(ArenaHalfSpan / tileSize);

        for (int i = -halfCount; i <= halfCount; i++)
        {
            int index = i + halfCount;
            float x = i * tileSize;

            CreateTileObject(
                floorObj.transform,
                "Magma Top Tile " + index.ToString("00"),
                topSprites[Mathf.Abs(i * 3 + 1) % topSprites.Length],
                new Vector3(x, topRowY, 0f),
                TileScale,
                -10);

            CreateTileObject(
                floorObj.transform,
                "Magma Base Tile " + index.ToString("00"),
                lowerSprites[Mathf.Abs(i * 2 + 1) % lowerSprites.Length],
                new Vector3(x, lowerRowY, 0f),
                TileScale,
                -11);
        }
    }

    private void CreateTileObject(
        Transform parent,
        string name,
        Sprite sprite,
        Vector3 position,
        float scale,
        int sortingOrder)
    {
        GameObject tile = new GameObject(name);
        tile.transform.SetParent(parent, false);
        tile.transform.localPosition = position;
        tile.transform.localScale = new Vector3(scale, scale, 1f);
        ApplyEditorFlags(tile);

        SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
    }

    private Sprite[] LoadSpriteList(string[] relativePaths, Vector2 pivot)
    {
        List<Sprite> sprites = new List<Sprite>(relativePaths.Length);
        for (int i = 0; i < relativePaths.Length; i++)
        {
            Sprite s = GetOrLoadTileSprite(relativePaths[i], pivot);
            if (s != null)
            {
                sprites.Add(s);
            }
        }

        return sprites.ToArray();
    }

    private Sprite GetOrLoadTileSprite(string relativePath, Vector2 pivot)
    {
        string key = relativePath + "|" + pivot.x + "|" + pivot.y;
        Sprite cached;
        if (tileSpriteCache.TryGetValue(key, out cached) && cached != null)
        {
            return cached;
        }

        Texture2D tex = LoadTexture(MagmaticBasePath + relativePath);
        if (tex == null)
        {
            return null;
        }

        Sprite sprite = CreateManagedSprite(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            pivot,
            TilePixelsPerUnit);
        tileSpriteCache[key] = sprite;
        return sprite;
    }

    private static Texture2D LoadTexture(string resourcePath)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null)
        {
            Debug.LogError("No se pudo cargar textura del Nivel 3: " + resourcePath);
            return null;
        }

        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private Sprite CreateManagedSprite(Texture2D texture, Rect rect, Vector2 pivot, float ppu)
    {
        Sprite sprite = Sprite.Create(texture, rect, pivot, ppu);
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
        tileSpriteCache.Clear();
        chamberSprite = null;
    }
}
