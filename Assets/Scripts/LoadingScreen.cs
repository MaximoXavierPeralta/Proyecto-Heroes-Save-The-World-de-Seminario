using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pantalla de carga reutilizable: fondo oscuro con el texto "Cargando" y tres
/// puntos que dan saltitos. Dura 5 segundos, sobrevive al cambio de escena y
/// congela el juego mientras se muestra para que el jugador no sea atacado
/// mientras no ve la acción. Se cierra sola al terminar.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    private const float Duration = 5f;
    private const float FadeOutDuration = 0.5f;
    private const float DotBaseY = -18f;
    private const float DotHop = 22f;
    private const float DotSpacing = 40f;
    private const float DotDiameter = 22f;
    private const float DotGap = 18f;

    private static LoadingScreen instance;
    private static Sprite dotSprite;

    private CanvasGroup group;
    private RectTransform[] dots;
    private float[] dotBaseX;
    private float elapsed;

    public static void Show()
    {
        if (instance != null)
        {
            return;
        }

        GameObject root = new GameObject("Loading Screen");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<LoadingScreen>();
        instance.Build();
    }

    private void Build()
    {
        // El juego queda en pausa durante la carga; solo la pantalla avanza.
        Time.timeScale = 0f;
        CombatOverlayButton2D.suspended = true;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.interactable = false;
        group.blocksRaycasts = true;

        GameObject background = new GameObject("Loading Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(transform, false);
        StretchFull(background.GetComponent<RectTransform>());
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = new Color(0.015f, 0.025f, 0.02f, 1f);
        backgroundImage.raycastTarget = true;

        BuildLabelAndDots();
    }

    private void BuildLabelAndDots()
    {
        GameObject labelObject = new GameObject("Loading Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.pivot = new Vector2(0.5f, 0.5f);

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.font = GameFontBootstrap.TextMeshProFont;
        label.fontSize = 56f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = "Cargando";
        label.ForceMeshUpdate();

        Outline outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        float wordWidth = label.GetPreferredValues("Cargando").x;
        if (wordWidth <= 1f)
        {
            wordWidth = 320f;
        }

        // Se centra el conjunto "Cargando" + "..." en la pantalla.
        float dotsWidth = DotSpacing * 2f + DotDiameter;
        float totalWidth = wordWidth + DotGap + dotsWidth;
        float wordCenterX = -totalWidth * 0.5f + wordWidth * 0.5f;

        labelRect.sizeDelta = new Vector2(wordWidth + 12f, 96f);
        labelRect.anchoredPosition = new Vector2(wordCenterX, 6f);

        Sprite sprite = GetDotSprite();
        dots = new RectTransform[3];
        dotBaseX = new float[3];
        float firstDotX = wordCenterX + wordWidth * 0.5f + DotGap + DotDiameter * 0.5f;
        for (int i = 0; i < dots.Length; i++)
        {
            dotBaseX[i] = firstDotX + i * DotSpacing;

            GameObject dotObject = new GameObject("Loading Dot " + (i + 1), typeof(RectTransform), typeof(Image));
            dotObject.transform.SetParent(transform, false);
            RectTransform dotRect = dotObject.GetComponent<RectTransform>();
            dotRect.anchorMin = new Vector2(0.5f, 0.5f);
            dotRect.anchorMax = new Vector2(0.5f, 0.5f);
            dotRect.pivot = new Vector2(0.5f, 0.5f);
            dotRect.sizeDelta = new Vector2(DotDiameter, DotDiameter);
            dotRect.anchoredPosition = new Vector2(dotBaseX[i], DotBaseY);

            Image dotImage = dotObject.GetComponent<Image>();
            dotImage.sprite = sprite;
            dotImage.color = new Color(0.16f, 0.92f, 0.4f, 1f);
            dotImage.raycastTarget = false;

            dots[i] = dotRect;
        }
    }

    private void Update()
    {
        // Se refuerza cada fotograma por si otra escena lo reinicia al descargarse.
        Time.timeScale = 0f;

        float time = Time.unscaledTime;
        for (int i = 0; i < dots.Length; i++)
        {
            float hop = Mathf.Max(0f, Mathf.Sin((time - i * 0.16f) * 3.4f));
            dots[i].anchoredPosition = new Vector2(dotBaseX[i], DotBaseY + hop * DotHop);
        }

        elapsed += Time.unscaledDeltaTime;
        if (elapsed < Duration - FadeOutDuration)
        {
            group.alpha = 1f;
        }
        else
        {
            group.alpha = Mathf.Clamp01((Duration - elapsed) / FadeOutDuration);
        }

        if (elapsed >= Duration)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        Time.timeScale = 1f;
        CombatOverlayButton2D.suspended = false;
    }

    private static Sprite GetDotSprite()
    {
        if (dotSprite != null)
        {
            return dotSprite;
        }

        const int size = 48;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        dotSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return dotSprite;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
