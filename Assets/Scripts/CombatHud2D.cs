using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class CombatHud2D : MonoBehaviour
{
    private RectTransform playerPanel;
    private RectTransform bossPanel;
    private Image playerFill;
    private Image bossFill;
    private TextMeshProUGUI playerValue;
    private TextMeshProUGUI bossValue;
    private TextMeshProUGUI bossTitleText;
    private CombatHealth2D playerHealthSource;
    private CombatHealth2D bossHealthSource;
    private CombatHealth2D[] phaseOneHealthSources = new CombatHealth2D[0];
    private bool inPhaseOne;
    private bool resultShown;
    private bool pauseMenuOpen;
    private bool modalBuilding;
    private GameObject activeModalOverlay;
    private Texture2D blurredResultTexture;
    private Sprite blurredResultSprite;

    public void Initialize(
        CombatHealth2D playerHealth,
        CombatHealth2D bossHealth,
        CombatHealth2D[] phaseOneEnemies = null)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        Sprite under = CombatAssetLoader.LoadSprite("CombatAssets/HUD/bar_plain_under");
        Sprite over = CombatAssetLoader.LoadSprite("CombatAssets/HUD/bar_plain_over");
        Sprite fill = CombatAssetLoader.LoadSprite("CombatAssets/HUD/fill_plain_health");
        PlayerController2D playerController = playerHealth.GetComponent<PlayerController2D>();
        string playerTitle = playerController != null
            ? playerController.CharacterDisplayName
            : "HEROE";

        if (under == null || over == null || fill == null)
        {
            Debug.LogError("No se pudo construir el HUD de combate: faltan sprites de las barras de vida.", this);
            return;
        }

        string sceneNameHud = SceneManager.GetActiveScene().name;
        string bossTitle = sceneNameHud == "Nivel3"
            ? "REY DEMONIO: CTHULHU"
            : sceneNameHud == "Nivel2"
                ? "JEFE: GUARDIÁN DE ESCARCHA"
                : "JEFE: SLIME DEMONIACO";

        TextMeshProUGUI unusedTitle;
        BuildBar(
            "Player Health HUD",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-32f, -24f),
            320f,
            86f,
            playerTitle,
            under,
            fill,
            over,
            out playerFill,
            out playerValue,
            out playerPanel,
            out unusedTitle);

        BuildBar(
            "Boss Health HUD",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -24f),
            500f,
            86f,
            bossTitle,
            under,
            fill,
            over,
            out bossFill,
            out bossValue,
            out bossPanel,
            out bossTitleText);

        playerHealthSource = playerHealth;
        bossHealthSource = bossHealth;
        playerHealth.HealthChanged += UpdatePlayerHealth;
        playerHealth.Died += OnPlayerDied;
        bossHealth.HealthChanged += OnFinalBossHealthChanged;
        bossHealth.Died += OnBossDied;

        UpdatePlayerHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);

        if (phaseOneEnemies != null && phaseOneEnemies.Length > 0)
        {
            inPhaseOne = true;
            phaseOneHealthSources = phaseOneEnemies;
            for (int i = 0; i < phaseOneHealthSources.Length; i++)
            {
                if (phaseOneHealthSources[i] != null)
                {
                    phaseOneHealthSources[i].HealthChanged += OnPhaseOneHealthChanged;
                    phaseOneHealthSources[i].Died += OnPhaseOneEnemyDied;
                }
            }
            UpdatePhaseOneBar();
        }
        else
        {
            inPhaseOne = false;
            UpdateBossHealth(bossHealth.CurrentHealth, bossHealth.MaxHealth);
            ShowBossIntro(BossIntroName(sceneNameHud), BossIntroEpithet(sceneNameHud));
        }
    }

    public void EnterPhaseTwo(string phaseTwoTitle, CombatHealth2D finalBossHealth)
    {
        inPhaseOne = false;
        UnsubscribePhaseOne();

        if (bossTitleText != null && !string.IsNullOrEmpty(phaseTwoTitle))
        {
            bossTitleText.text = phaseTwoTitle;
        }

        if (finalBossHealth != null)
        {
            UpdateBossHealth(finalBossHealth.CurrentHealth, finalBossHealth.MaxHealth);
        }

        string phaseTwoScene = SceneManager.GetActiveScene().name;
        ShowBossIntro(BossIntroName(phaseTwoScene), BossIntroEpithet(phaseTwoScene));
    }

    private static string BossIntroName(string sceneName)
    {
        if (sceneName == "Nivel3")
        {
            return "CTHULHU, REY DEMONIO";
        }

        if (sceneName == "Nivel2")
        {
            return "GUARDIÁN DE ESCARCHA";
        }

        return "SLIME DEMONÍACO";
    }

    private static string BossIntroEpithet(string sceneName)
    {
        if (sceneName == "Nivel3")
        {
            return "El Jefe de las Penumbras Infernales";
        }

        if (sceneName == "Nivel2")
        {
            return "El Titán de la Montaña Helada";
        }

        return "El Guardián Corrompido del Bosque";
    }

    private void ShowBossIntro(string bossName, string bossEpithet)
    {
        if (string.IsNullOrEmpty(bossName))
        {
            return;
        }

        StartCoroutine(BossIntroRoutine(bossName, bossEpithet));
    }

    private IEnumerator BossIntroRoutine(string bossName, string bossEpithet)
    {
        GameObject banner = new GameObject("Boss Intro Banner", typeof(RectTransform), typeof(CanvasGroup));
        banner.transform.SetParent(transform, false);
        RectTransform bannerRect = banner.GetComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0.5f, 0.5f);
        bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRect.pivot = new Vector2(0.5f, 0.5f);
        bannerRect.anchoredPosition = new Vector2(0f, 110f);
        bannerRect.sizeDelta = new Vector2(1200f, 236f);

        CanvasGroup group = banner.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        CreateOverlayImage(
            "Boss Intro Band",
            bannerRect,
            null,
            new Color(0.02f, 0.02f, 0.03f, 0.72f));

        TextMeshProUGUI nameText = CreateText(
            "Boss Intro Name",
            bannerRect,
            bossName,
            66,
            TextAlignmentOptions.Center,
            new Vector2(0f, 42f),
            new Vector2(1160f, 92f));
        nameText.color = new Color(1f, 0.42f, 0.34f, 1f);

        TextMeshProUGUI epithetText = CreateText(
            "Boss Intro Epithet",
            bannerRect,
            bossEpithet,
            30,
            TextAlignmentOptions.Center,
            new Vector2(0f, -42f),
            new Vector2(1160f, 56f));
        epithetText.color = new Color(0.96f, 0.91f, 0.84f, 1f);

        const float fadeInDuration = 0.35f;
        const float holdDuration = 2.6f;
        const float fadeOutDuration = 0.6f;

        float timer = 0f;
        while (timer < fadeInDuration)
        {
            timer += Time.deltaTime;
            group.alpha = Mathf.Clamp01(timer / fadeInDuration);
            yield return null;
        }
        group.alpha = 1f;

        yield return new WaitForSeconds(holdDuration);

        timer = 0f;
        while (timer < fadeOutDuration)
        {
            timer += Time.deltaTime;
            group.alpha = 1f - Mathf.Clamp01(timer / fadeOutDuration);
            yield return null;
        }

        Destroy(banner);
    }

    private void BuildBar(
        string objectName,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 anchoredPosition,
        float width,
        float height,
        string title,
        Sprite underSprite,
        Sprite fillSprite,
        Sprite overSprite,
        out Image fillImage,
        out TextMeshProUGUI valueText,
        out RectTransform barPanel,
        out TextMeshProUGUI titleText)
    {
        GameObject root = new GameObject(objectName, typeof(RectTransform));
        root.transform.SetParent(transform, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        barPanel = rootRect;
        rootRect.anchorMin = anchor;
        rootRect.anchorMax = anchor;
        rootRect.pivot = pivot;
        rootRect.anchoredPosition = anchoredPosition;
        rootRect.sizeDelta = new Vector2(width, height);

        titleText = CreateText(
            "Title",
            rootRect,
            title,
            22,
            TextAlignmentOptions.Center,
            new Vector2(0f, 12f),
            new Vector2(width, 26f));

        Vector2 barSize = new Vector2(width - 16f, 48f);
        Vector2 barPosition = new Vector2(0f, -34f);
        CreateImage("Bar Under", rootRect, underSprite, barPosition, barSize);

        fillImage = CreateImage(
            "Bar Fill",
            rootRect,
            fillSprite,
            barPosition,
            new Vector2(barSize.x * 0.9375f, barSize.y * 0.6f));
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;

        CreateImage("Bar Over", rootRect, overSprite, barPosition, barSize);
        valueText = CreateText(
            "Health Value",
            rootRect,
            string.Empty,
            24,
            TextAlignmentOptions.Center,
            barPosition,
            barSize);
    }

    private Image CreateImage(
        string objectName,
        RectTransform parent,
        Sprite sprite,
        Vector2 position,
        Vector2 size)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = false;
        return image;
    }

    private TextMeshProUGUI CreateText(
        string objectName,
        RectTransform parent,
        string value,
        int fontSize,
        TextAlignmentOptions alignment,
        Vector2 position,
        Vector2 size)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = GameFontBootstrap.TextMeshProFont;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = Color.white;
        text.text = value;

        Outline outline = textObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
        return text;
    }

    private void UpdatePlayerHealth(int current, int maximum)
    {
        if (playerFill == null || playerValue == null)
        {
            return;
        }

        playerFill.fillAmount = maximum > 0 ? (float)current / maximum : 0f;
        playerValue.text = current + " / " + maximum;
    }

    private void OnFinalBossHealthChanged(int current, int maximum)
    {
        if (inPhaseOne)
        {
            return;
        }

        UpdateBossHealth(current, maximum);
    }

    private void OnPhaseOneHealthChanged(int current, int maximum)
    {
        if (inPhaseOne)
        {
            UpdatePhaseOneBar();
        }
    }

    private void OnPhaseOneEnemyDied()
    {
        if (inPhaseOne)
        {
            UpdatePhaseOneBar();
        }
    }

    private void UpdatePhaseOneBar()
    {
        int totalCurrent = 0;
        int totalMax = 0;
        int aliveCount = 0;
        int totalCount = phaseOneHealthSources.Length;

        for (int i = 0; i < phaseOneHealthSources.Length; i++)
        {
            CombatHealth2D h = phaseOneHealthSources[i];
            if (h == null)
            {
                continue;
            }

            totalCurrent += Mathf.Max(0, h.CurrentHealth);
            totalMax += Mathf.Max(1, h.MaxHealth);
            if (!h.IsDead)
            {
                aliveCount++;
            }
        }

        if (bossTitleText != null)
        {
            bossTitleText.text = "FASE 1: DEMONIOS ALADOS (" + aliveCount + "/" + totalCount + ")";
        }

        UpdateBossHealth(totalCurrent, Mathf.Max(1, totalMax));
    }

    private void UpdateBossHealth(int current, int maximum)
    {
        if (bossFill == null || bossValue == null)
        {
            return;
        }

        bossFill.fillAmount = maximum > 0 ? (float)current / maximum : 0f;
        bossValue.text = current + " / " + maximum;
    }

    private void OnPlayerDied()
    {
        StartCoroutine(ShowDefeatAfterDeath());
    }

    private IEnumerator ShowDefeatAfterDeath()
    {
        PlayerController2D player = playerHealthSource != null
            ? playerHealthSource.GetComponent<PlayerController2D>()
            : null;
        if (player != null && player.DeathAnimationDuration > 0f)
        {
            yield return new WaitForSeconds(player.DeathAnimationDuration);
        }

        ShowResultOverlay(false);
    }

    private void OnBossDied()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        int levelNumber = sceneName == "Nivel3" ? 3 : sceneName == "Nivel2" ? 2 : 1;
        GameProgression.CompleteLevel(levelNumber);
        StartCoroutine(ShowVictoryAfterBossDeath());
    }

    private IEnumerator ShowVictoryAfterBossDeath()
    {
        float deathDuration = 0f;
        if (bossHealthSource != null)
        {
            DemonSlimeBoss2D demonBoss = bossHealthSource.GetComponent<DemonSlimeBoss2D>();
            FrostGuardianBoss2D frostBoss = bossHealthSource.GetComponent<FrostGuardianBoss2D>();
            CthulhuBoss2D cthulhuBoss = bossHealthSource.GetComponent<CthulhuBoss2D>();
            if (demonBoss != null)
            {
                deathDuration = demonBoss.DeathAnimationDuration;
            }
            else if (frostBoss != null)
            {
                deathDuration = frostBoss.DeathAnimationDuration;
            }
            else if (cthulhuBoss != null)
            {
                deathDuration = cthulhuBoss.DeathAnimationDuration;
            }
        }

        if (deathDuration > 0f)
        {
            yield return new WaitForSeconds(deathDuration);
        }

        ShowResultOverlay(true);
    }

    private void ShowResultOverlay(bool victory)
    {
        if (resultShown)
        {
            return;
        }

        resultShown = true;
        modalBuilding = true;
        SetHealthBarsActive(false);
        StartCoroutine(CreateModalOverlay(
            parent => CreateResultPanel(victory, parent),
            false));
    }

    private void Update()
    {
        if (resultShown || modalBuilding)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        if (pauseMenuOpen)
        {
            ResumeGame();
        }
        else
        {
            ShowPauseMenu();
        }
    }

    private void ShowPauseMenu()
    {
        if (resultShown || pauseMenuOpen || modalBuilding)
        {
            return;
        }

        modalBuilding = true;
        SetHealthBarsActive(false);
        StartCoroutine(CreateModalOverlay(CreatePausePanel, true));
    }

    private IEnumerator CreateModalOverlay(Action<RectTransform> buildPanel, bool isPauseOverlay)
    {
        yield return new WaitForEndOfFrame();

        Texture2D screenshot = ScreenCapture.CaptureScreenshotAsTexture();
        if (screenshot == null)
        {
            Debug.LogError("No se pudo capturar la pantalla para el fondo del resultado.");
        }
        else
        {
            blurredResultTexture = CreateBlurredTexture(screenshot);
            Destroy(screenshot);
        }

        GameObject overlayObject = new GameObject(
            isPauseOverlay ? "Combat Pause Overlay" : "Combat Result Overlay",
            typeof(RectTransform));
        activeModalOverlay = overlayObject;
        overlayObject.transform.SetParent(transform, false);
        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        if (blurredResultTexture != null)
        {
            blurredResultSprite = Sprite.Create(
                blurredResultTexture,
                new Rect(0, 0, blurredResultTexture.width, blurredResultTexture.height),
                new Vector2(0.5f, 0.5f),
                1f);
            CreateOverlayImage(
                "Blurred Background",
                overlayRect,
                blurredResultSprite,
                Color.white);
        }

        CreateOverlayImage(
            "Dark Transparent Veil",
            overlayRect,
            null,
            new Color(0.015f, 0.035f, 0.025f, 0.58f));

        buildPanel(overlayRect);
        modalBuilding = false;
        pauseMenuOpen = isPauseOverlay;
        Time.timeScale = 0f;

        // Cualquier menú modal (pausa, derrota o victoria) corta la música del
        // jefe y los sonidos del nivel: solo deben sonar durante la pelea.
        GameAudio.PauseAll();
    }

    private void CreatePausePanel(RectTransform parent)
    {
        RectTransform panelRect = CreateStyledPanel(
            parent,
            "PAUSA",
            "El combate está en pausa");

        CreateResultButton(
            "Continuar",
            panelRect,
            new Vector2(0f, 18f),
            ResumeGame);
        CreateResultButton(
            "Volver al menú",
            panelRect,
            new Vector2(0f, -56f),
            ReturnToMenu);
    }

    private Texture2D CreateBlurredTexture(Texture2D source)
    {
        int width = Mathf.Max(1, source.width / 8);
        int height = Mathf.Max(1, source.height / 8);
        RenderTexture target = RenderTexture.GetTemporary(
            width,
            height,
            0,
            RenderTextureFormat.ARGB32);
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(source, target);
        RenderTexture.active = target;

        Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
        result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        result.Apply();
        result.filterMode = FilterMode.Bilinear;
        result.wrapMode = TextureWrapMode.Clamp;

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);
        return result;
    }

    private void CreateResultPanel(bool victory, RectTransform parent)
    {
        string sceneName = SceneManager.GetActiveScene().name;
        string victoryMessage = sceneName == "Nivel3"
            ? "¡Felicidades! Has salvado al mundo"
            : sceneName == "Nivel2"
                ? "La montaña nevada está a salvo"
                : "El bosque está a salvo";
        RectTransform panelRect = CreateStyledPanel(
            parent,
            victory ? "¡VICTORIA!" : "DERROTA",
            victory ? victoryMessage : "El héroe cayó en combate");

        if (victory)
        {
            if (sceneName == "Nivel3")
            {
                CreateResultButton(
                    "Jugar de nuevo",
                    panelRect,
                    new Vector2(0f, 18f),
                    RetryLevel);

                // Al salvar el mundo se muestran los creditos.
                CreditsScreen.Show("¡FELICIDADES! HAS SALVADO AL MUNDO");
            }
            else
            {
                CreateResultButton(
                    "Siguiente nivel",
                    panelRect,
                    new Vector2(0f, 18f),
                    LoadNextLevel);
            }
        }
        else
        {
            CreateResultButton(
                "Reintentar",
                panelRect,
                new Vector2(0f, 18f),
                RetryLevel);
        }

        CreateResultButton(
            "Volver al menú",
            panelRect,
            new Vector2(0f, -56f),
            ReturnToMenu);
    }

    private RectTransform CreateStyledPanel(RectTransform parent, string title, string message)
    {
        GameObject panelObject = new GameObject("Combat Modal Panel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(parent, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(520f, 350f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.015f, 0.025f, 0.02f, 0.96f);
        Outline panelOutline = panelObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.12f, 0.92f, 0.34f, 1f);
        panelOutline.effectDistance = new Vector2(4f, -4f);

        CreateText(
            "Modal Title",
            panelRect,
            title,
            40,
            TextAlignmentOptions.Center,
            new Vector2(0f, 128f),
            new Vector2(480f, 56f));
        CreateText(
            "Modal Message",
            panelRect,
            message,
            24,
            TextAlignmentOptions.Center,
            new Vector2(0f, 80f),
            new Vector2(480f, 40f));
        return panelRect;
    }

    private void CreateResultButton(
        string label,
        RectTransform parent,
        Vector2 position,
        System.Action action)
    {
        GameObject buttonObject = new GameObject("Button " + label, typeof(RectTransform), typeof(Image));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = new Vector2(310f, 56f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.025f, 0.12f, 0.055f, 1f);
        Outline buttonOutline = buttonObject.AddComponent<Outline>();
        buttonOutline.effectColor = new Color(0.18f, 0.95f, 0.4f, 1f);
        buttonOutline.effectDistance = new Vector2(2f, -2f);

        CreateText(
            "Label",
            buttonRect,
            label,
            28,
            TextAlignmentOptions.Center,
            Vector2.zero,
            buttonRect.sizeDelta);

        buttonObject.AddComponent<CombatOverlayButton2D>().Initialize(action, buttonImage);
    }

    private Image CreateOverlayImage(
        string objectName,
        RectTransform parent,
        Sprite sprite,
        Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void RetryLevel()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    private void LoadNextLevel()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        LoadScene(sceneName == "SampleScene" ? "Nivel2" : "Nivel3");
    }

    private void ReturnToMenu()
    {
        LoadScene("Menu");
    }

    private void ResumeGame()
    {
        if (!pauseMenuOpen)
        {
            return;
        }

        pauseMenuOpen = false;
        Time.timeScale = 1f;
        GameAudio.ResumeAll();
        if (activeModalOverlay != null)
        {
            Destroy(activeModalOverlay);
            activeModalOverlay = null;
        }

        ReleaseBlurredBackground();
        SetHealthBarsActive(true);
    }

    private void SetHealthBarsActive(bool active)
    {
        if (playerPanel != null)
        {
            playerPanel.gameObject.SetActive(active);
        }

        if (bossPanel != null)
        {
            bossPanel.gameObject.SetActive(active);
        }
    }

    private void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        GameAudio.ResumeAll();
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Time.timeScale = 0f;
            Debug.LogError("No se puede cargar la escena '" + sceneName + "': no está incluida en Build Settings.");
            return;
        }

        if (sceneName == "SampleScene" || sceneName == "Nivel2" || sceneName == "Nivel3")
        {
            GameProgression.RequestLevelEntry(sceneName);
        }

        LoadingScreen.Show();
        SceneManager.LoadScene(sceneName);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        GameAudio.ResumeAll();
        if (playerHealthSource != null)
        {
            playerHealthSource.HealthChanged -= UpdatePlayerHealth;
            playerHealthSource.Died -= OnPlayerDied;
        }

        if (bossHealthSource != null)
        {
            bossHealthSource.HealthChanged -= OnFinalBossHealthChanged;
            bossHealthSource.Died -= OnBossDied;
        }

        UnsubscribePhaseOne();

        ReleaseBlurredBackground();
    }

    private void UnsubscribePhaseOne()
    {
        if (phaseOneHealthSources == null)
        {
            return;
        }

        for (int i = 0; i < phaseOneHealthSources.Length; i++)
        {
            if (phaseOneHealthSources[i] != null)
            {
                phaseOneHealthSources[i].HealthChanged -= OnPhaseOneHealthChanged;
                phaseOneHealthSources[i].Died -= OnPhaseOneEnemyDied;
            }
        }
    }

    private void ReleaseBlurredBackground()
    {
        if (blurredResultSprite != null)
        {
            Destroy(blurredResultSprite);
            blurredResultSprite = null;
        }

        if (blurredResultTexture != null)
        {
            Destroy(blurredResultTexture);
            blurredResultTexture = null;
        }
    }
}
