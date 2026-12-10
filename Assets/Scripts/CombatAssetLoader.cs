using System.Collections.Generic;
using UnityEngine;

public static class CombatAssetLoader
{
    private static readonly Dictionary<string, Sprite[]> horizontalStripCache =
        new Dictionary<string, Sprite[]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        horizontalStripCache.Clear();
    }

    private static bool AreCachedSpritesValid(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] == null || frames[i].texture == null)
            {
                return false;
            }
        }

        return true;
    }

    public static Sprite[] LoadHorizontalStrip(string resourcePath, int frameWidth, int frameHeight, float pixelsPerUnit)
    {
        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            Debug.LogError("No se pudo cargar la textura de combate: " + resourcePath);
            return new Sprite[0];
        }

        if (texture.height != frameHeight || texture.width % frameWidth != 0)
        {
            Debug.LogError("La hoja de sprites tiene dimensiones inesperadas: " + resourcePath, texture);
            return new Sprite[0];
        }

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        int frameCount = texture.width / frameWidth;
        Sprite[] frames = new Sprite[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            Rect frameRect = new Rect(i * frameWidth, 0, frameWidth, frameHeight);
            frames[i] = Sprite.Create(
                texture,
                frameRect,
                new Vector2(0.5f, 0f),
                pixelsPerUnit);
        }

        return frames;
    }

    public static Sprite[] LoadTrimmedHorizontalStrip(
        string resourcePath,
        int frameWidth,
        int frameHeight,
        float pixelsPerUnit)
    {
        string cacheKey = resourcePath + "|" + frameWidth + "|" + frameHeight + "|" + pixelsPerUnit;
        Sprite[] cachedFrames;
        if (horizontalStripCache.TryGetValue(cacheKey, out cachedFrames))
        {
            if (AreCachedSpritesValid(cachedFrames))
            {
                return cachedFrames;
            }

            horizontalStripCache.Remove(cacheKey);
        }

        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            Debug.LogError("No se pudo cargar la textura de combate: " + resourcePath);
            return new Sprite[0];
        }

        if (texture.width % frameWidth != 0 || texture.height != frameHeight)
        {
            Debug.LogError("La hoja de sprites tiene dimensiones inesperadas: " + resourcePath, texture);
            return new Sprite[0];
        }

        if (!texture.isReadable)
        {
            Debug.LogError("Activa Read/Write en la textura de combate: " + resourcePath, texture);
            return new Sprite[0];
        }

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = texture.GetPixels32();
        int frameCount = texture.width / frameWidth;
        List<Sprite> frames = new List<Sprite>(frameCount);
        for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
        {
            int frameX = frameIndex * frameWidth;
            int minX = frameWidth;
            int minY = frameHeight;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < frameHeight; y++)
            {
                int row = y * texture.width + frameX;
                for (int x = 0; x < frameWidth; x++)
                {
                    if (pixels[row + x].a <= 8)
                    {
                        continue;
                    }

                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            if (maxX < minX || maxY < minY)
            {
                // Un fotograma totalmente transparente es valido en hojas recortadas:
                // se omite sin ruido en consola.
                continue;
            }

            Rect frameRect = new Rect(
                frameX + minX,
                minY,
                maxX - minX + 1,
                maxY - minY + 1);
            float croppedWidth = maxX - minX + 1;
            float horizontalPivot = Mathf.Clamp01((frameWidth * 0.5f - minX) / croppedWidth);
            frames.Add(Sprite.Create(
                texture,
                frameRect,
                new Vector2(horizontalPivot, 0f),
                pixelsPerUnit));
        }

        if (frames.Count == 0)
        {
            Debug.LogError("La hoja de sprites no tiene ningun fotograma visible: " + resourcePath, texture);
            return new Sprite[0];
        }

        cachedFrames = frames.ToArray();
        horizontalStripCache.Add(cacheKey, cachedFrames);
        return cachedFrames;
    }

    public static Sprite LoadSprite(string resourcePath)
    {
        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            Debug.LogError("No se pudo cargar el recurso de HUD: " + resourcePath);
            return null;
        }

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            1f);
    }
}
