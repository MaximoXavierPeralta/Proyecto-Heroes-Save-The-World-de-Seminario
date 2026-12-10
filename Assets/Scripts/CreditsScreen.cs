using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pantalla de creditos reutilizable: fondo negro con el texto desplazandose
/// de abajo hacia arriba. Se abre desde el boton CREDITOS del menu y al
/// derrotar al jefe final del Nivel 3.
/// </summary>
public class CreditsScreen : MonoBehaviour
{
    private const float ReferenceWidth = 1280f;
    private const float ReferenceHeight = 720f;
    private const float ScrollDuration = 30f;
    private const float TextWidth = 920f;
    private const float FontSize = 30f;

    private const string CreditsBody =
        "A GAME MADE BY\n" +
        "ElMasiPlay\n" +
        "\n\n" +
        "RECURSOS GRÁFICOS\n" +
        "\n" +
        "Free 2D Platformer - Skull Garden Tilesets Asset Pack\n" +
        "Created by NovaDevs\n" +
        "https://assetstore.unity.com/packages/2d/environments/free-2d-platformer-skull-garden-tilesets-asset-pack-321830\n" +
        "\n" +
        "Animated Pixel-Art Backgrounds\n" +
        "Created by Feony Labs\n" +
        "https://assetstore.unity.com/packages/2d/environments/animated-pixel-art-backgrounds-free-255208\n" +
        "\n" +
        "https://opengameart.org/content/magical-road-pixel-art-environment\n" +
        "\n" +
        "https://monopixelart.itch.io/forest-monsters-pixel-art\n" +
        "\n" +
        "https://khurdbeen.itch.io/pixel-hud-free\n" +
        "\n" +
        "https://chierit.itch.io/boss-demon-slime\n" +
        "\n" +
        "https://xzany.itch.io/free-knight-2d-pixel-art\n" +
        "\n" +
        "https://xzany.itch.io/kobold-warrior-2d-pixel-art\n" +
        "\n" +
        "https://chierit.itch.io/boss-frost-guardian\n" +
        "\n" +
        "https://dotplays.itch.io/snowcap-run-hd-2d-platformer-winter-tileset\n" +
        "\n" +
        "https://firepious.itch.io/underfire\n" +
        "\n" +
        "https://pixlog.itch.io/magmatic-planet-free-demo\n" +
        "\n\n" +
        "SONIDO Y MÚSICA\n" +
        "\n" +
        "https://freesound.org/people/gristi/sounds/562193/\n" +
        "\n" +
        "https://nid-music.itch.io/city-background-music\n" +
        "\n" +
        "https://fornhimmel.itch.io/epicbossfightmusic\n" +
        "\n" +
        "https://moneywithjjcom.itch.io/free-platformer-sounds\n" +
        "\n\n" +
        "HECHO CON UNITY\n" +
        "\n\n" +
        "GRACIAS POR JUGAR";

    private static CreditsScreen instance;

    private RectTransform canvasRect;
    private RectTransform textRect;
    private TextMeshProUGUI text;
    private bool closing;

    public static CreditsScreen Show(string header = null)
    {
        if (instance != null)
        {
            return null;
        }

        GameObject root = new GameObject("Credits Screen");
        CreditsScreen screen = root.AddComponent<CreditsScreen>();
        instance = screen;
        screen.Build(header);
        return screen;
    }

    private void Build(string header)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        canvasRect = GetComponent<RectTransform>();

        // Fondo negro. Bloquea los clics de lo que quede detras.
        GameObject background = new GameObject("Black Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(transform, false);
        StretchFull(background.GetComponent<RectTransform>());
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = Color.black;
        backgroundImage.raycastTarget = true;

        // Viewport que recorta el texto a la pantalla.
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewport.transform.SetParent(transform, false);
        StretchFull(viewport.GetComponent<RectTransform>());

        GameObject textObject = new GameObject("Credits Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(viewport.transform, false);
        textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(TextWidth, 100f);

        text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = GameFontBootstrap.TextMeshProFont;
        text.fontSize = FontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = string.IsNullOrEmpty(header)
            ? CreditsBody
            : header + "\n\n\n" + CreditsBody;

        // Mientras los creditos esten abiertos, los botones del HUD de
        // combate que queden detras dejan de responder a los clics.
        CombatOverlayButton2D.suspended = true;

        CreateCloseButton();
        StartCoroutine(ScrollRoutine());
    }

    private void CreateCloseButton()
    {
        GameObject buttonObject = new GameObject("Close Button", typeof(RectTransform), typeof(Image));
        buttonObject.transform.SetParent(transform, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0f);
        buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = new Vector2(0f, 36f);
        buttonRect.sizeDelta = new Vector2(280f, 58f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.09f, 0.09f, 0.12f, 1f);

        Outline outline = buttonObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.85f, 0.85f, 0.9f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);
        StretchFull(labelObject.GetComponent<RectTransform>());
        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.font = GameFontBootstrap.TextMeshProFont;
        label.fontSize = 28f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Color.white;
        label.text = "VOLVER";
        label.raycastTarget = false;

        // Se usa el mismo boton del HUD de combate para que funcione sin
        // depender de un EventSystem (las escenas de nivel no lo tienen).
        CombatOverlayButton2D closeButton = buttonObject.AddComponent<CombatOverlayButton2D>();
        closeButton.ignoreSuspension = true;
        closeButton.Initialize(Close, buttonImage);
    }

    private IEnumerator ScrollRoutine()
    {
        // Un fotograma para que la fuente y el texto ya esten medidos.
        yield return null;

        if (text == null || textRect == null || canvasRect == null)
        {
            yield break;
        }

        text.ForceMeshUpdate();
        float textHeight = Mathf.Max(text.preferredHeight, 1f);
        textRect.sizeDelta = new Vector2(TextWidth, textHeight);

        float canvasHeight = canvasRect.rect.height;
        float startY = -(canvasHeight * 0.5f + textHeight * 0.5f);
        float endY = canvasHeight * 0.5f + textHeight * 0.5f;
        textRect.anchoredPosition = new Vector2(0f, startY);

        float elapsed = 0f;
        while (elapsed < ScrollDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / ScrollDuration);
            textRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, endY, progress));
            yield return null;
        }

        textRect.anchoredPosition = new Vector2(0f, endY);
    }

    private void Update()
    {
        if (closing)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    private void Close()
    {
        if (closing)
        {
            return;
        }

        closing = true;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        CombatOverlayButton2D.suspended = false;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
