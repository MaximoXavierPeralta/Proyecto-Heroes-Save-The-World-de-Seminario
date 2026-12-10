using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Splash de apertura: al abrir el juego muestra una pantalla negra donde
/// primero aparece lentamente "A game made by:", se desvanece, luego aparece
/// "ElMasiPlay" y vuelve a desvanecerse antes de mostrar el menu principal.
/// </summary>
public class GameIntroSplash : MonoBehaviour
{
    private const float FadeInDuration = 1.6f;
    private const float HoldDuration = 1.8f;
    private const float FadeOutDuration = 1.6f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void PlayOnStartup()
    {
        GameObject root = new GameObject("Game Intro Splash");
        DontDestroyOnLoad(root);
        root.AddComponent<GameIntroSplash>();
    }

    private void Start()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        GameObject background = new GameObject("Black Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(transform, false);
        StretchFull(background.GetComponent<RectTransform>());
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = Color.black;
        backgroundImage.raycastTarget = true;

        // Ambos textos aparecen centrados, pero nunca al mismo tiempo.
        CanvasGroup madeBy = CreateText(
            "A game made by:",
            34f,
            new Color(0.78f, 0.82f, 0.9f, 1f));

        CanvasGroup studio = CreateText(
            "ElMasiPlay",
            64f,
            Color.white);

        StartCoroutine(Run(madeBy, studio));
    }

    private CanvasGroup CreateText(string value, float fontSize, Color color)
    {
        GameObject textObject = new GameObject("Splash Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(transform, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(1100f, 130f);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = GameFontBootstrap.TextMeshProFont;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = color;
        text.raycastTarget = false;
        text.text = value;

        Outline outline = textObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        // Cada texto arranca invisible; se controla su opacidad por separado.
        CanvasGroup group = textObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        return group;
    }

    private IEnumerator Run(CanvasGroup madeBy, CanvasGroup studio)
    {
        yield return FadeTo(madeBy, 1f, FadeInDuration);
        yield return new WaitForSecondsRealtime(HoldDuration);
        yield return FadeTo(madeBy, 0f, FadeOutDuration);

        yield return FadeTo(studio, 1f, FadeInDuration);
        yield return new WaitForSecondsRealtime(HoldDuration);
        yield return FadeTo(studio, 0f, FadeOutDuration);

        // Breve pausa en negro antes de revelar el menu principal.
        yield return new WaitForSecondsRealtime(0.2f);

        Destroy(gameObject);
    }

    private IEnumerator FadeTo(CanvasGroup group, float target, float duration)
    {
        float start = group.alpha;
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(timer / duration));
            yield return null;
        }

        group.alpha = target;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
