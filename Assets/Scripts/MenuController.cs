using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    [SerializeField] private string[] levelScenes = { "SampleScene", "Nivel2", "Nivel3" };

    private enum SelectionSource
    {
        GameOptions,
        Settings,
        LevelSelect
    }

    private Button playButton;
    private Button exitButton;
    private Button levelsButton;
    private Button settingsButton;
    private TMP_Text templateText;
    private GameObject activePanel;
    private Transform activePanelContent;
    private Sprite[] knightPortraitFrames;
    private Sprite[] wizardPortraitFrames;
    private RectTransform gameTitleRect;
    private int levelAfterSelection;
    private SelectionSource selectionSource;

    private void Start()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        playButton = FindButton(buttons, "JUGAR");
        exitButton = FindButton(buttons, "SALIR");
        levelsButton = FindButton(buttons, "NIVELES");
        settingsButton = FindButton(buttons, "CONFIGURACIÓN");

        if (playButton == null || exitButton == null || levelsButton == null || settingsButton == null)
        {
            Debug.LogError("MenuController necesita los botones JUGAR, NIVELES, CONFIGURACIÓN y SALIR en el Canvas.");
            enabled = false;
            return;
        }

        templateText = playButton.GetComponentInChildren<TMP_Text>(true);
        if (templateText == null)
        {
            Debug.LogError("El botón JUGAR necesita un texto TextMeshPro para usarlo como plantilla.");
            enabled = false;
            return;
        }

        TMP_Text settingsText = settingsButton.GetComponentInChildren<TMP_Text>(true);
        if (settingsText != null)
        {
            settingsText.fontSize = templateText.fontSize - 4f;
            settingsText.alignment = TextAlignmentOptions.Center;
            settingsText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        playButton.onClick.RemoveAllListeners();
        playButton.onClick.AddListener(PlayCurrentLevel);
        levelsButton.onClick.RemoveAllListeners();
        levelsButton.onClick.AddListener(ShowLevels);
        settingsButton.onClick.RemoveAllListeners();
        settingsButton.onClick.AddListener(ShowSettings);
        exitButton.onClick.RemoveAllListeners();
        exitButton.onClick.AddListener(Application.Quit);
        EnsureButtonSound(playButton);
        EnsureButtonSound(levelsButton);
        EnsureButtonSound(settingsButton);
        EnsureButtonSound(exitButton);
        CreateAnimatedGameTitle();
    }

    private static Button FindButton(Button[] buttons, string objectName)
    {
        foreach (Button button in buttons)
        {
            if (button.gameObject.name == objectName)
            {
                return button;
            }
        }

        return null;
    }

    private static void EnsureButtonSound(Button button)
    {
        if (button != null && button.GetComponent<UiButtonSound2D>() == null)
        {
            button.gameObject.AddComponent<UiButtonSound2D>();
        }
    }

    private void PositionButton(Button button, Vector2 position, Vector2 size)
    {
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private Button CreateButton(string label, Vector2 position, Vector2 size, Action onClick)
    {
        Button button = Instantiate(playButton, playButton.transform.parent);
        button.gameObject.name = label;
        button.gameObject.SetActive(true);
        PositionButton(button, position, size);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(delegate { onClick(); });

        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        text.text = label;
        text.fontSize = templateText.fontSize;
        text.color = templateText.color;
        EnsureButtonSound(button);
        return button;
    }

    private void PlayCurrentLevel()
    {
        ShowGameOptions();
    }

    private void CreateAnimatedGameTitle()
    {
        if (GameFontBootstrap.TextMeshProFont == null)
        {
            Debug.LogError("No se pudo mostrar el título: falta la fuente TMP BoldPixels.");
            return;
        }

        GameObject titleObject = new GameObject(
            "Game Title",
            typeof(RectTransform),
            typeof(TextMeshProUGUI));
        titleObject.transform.SetParent(transform, false);
        titleObject.transform.SetAsLastSibling();

        gameTitleRect = titleObject.GetComponent<RectTransform>();
        gameTitleRect.anchorMin = new Vector2(1f, 1f);
        gameTitleRect.anchorMax = new Vector2(1f, 1f);
        gameTitleRect.pivot = new Vector2(1f, 1f);
        gameTitleRect.anchoredPosition = new Vector2(-28f, -16f);
        gameTitleRect.sizeDelta = new Vector2(1150f, 132f);

        TextMeshProUGUI title = titleObject.GetComponent<TextMeshProUGUI>();
        title.font = GameFontBootstrap.TextMeshProFont;
        title.fontSize = 48f;
        title.color = Color.white;
        title.enableVertexGradient = true;
        title.colorGradient = new VertexGradient(
            new Color(0.62f, 0.9f, 1f),
            new Color(0.26f, 0.63f, 1f),
            new Color(0.08f, 0.29f, 0.78f),
            new Color(0.16f, 0.48f, 0.96f));
        title.alignment = TextAlignmentOptions.Center;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.raycastTarget = false;
        title.text = "Heroes: Save The World";

        Vector2 titleSize = title.GetPreferredValues(title.text);
        titleSize.x = Mathf.Ceil(titleSize.x);
        titleSize.y = Mathf.Ceil(titleSize.y);
        gameTitleRect.pivot = new Vector2(0.5f, 0.5f);
        gameTitleRect.sizeDelta = titleSize;
        gameTitleRect.anchoredPosition = new Vector2(
            -28f - titleSize.x * 0.5f,
            -82f);

        Outline outline = titleObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.015f, 0.08f, 0.32f, 1f);
        outline.effectDistance = new Vector2(2.4f, -2.4f);
        Shadow blueShadow = titleObject.AddComponent<Shadow>();
        blueShadow.effectColor = new Color(0.08f, 0.46f, 1f, 0.9f);
        blueShadow.effectDistance = new Vector2(4f, -4f);

        StartCoroutine(PulseGameTitle(gameTitleRect));
    }

    private IEnumerator PulseGameTitle(RectTransform titleRect)
    {
        while (titleRect != null)
        {
            float scale = 1f + Mathf.Sin(Time.unscaledTime * 2.4f) * 0.08f;
            titleRect.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
    }

    private void ShowGameOptions()
    {
        ShowPanel("PARTIDA");
        CreatePanelButton(
            "NUEVA PARTIDA",
            new Vector2(0, 70),
            new Vector2(280, 60),
            StartNewGame);

        Button continueButton = CreatePanelButton(
            "CONTINUAR",
            new Vector2(0, 0),
            new Vector2(280, 60),
            ContinueGame);
        continueButton.interactable = GameProgression.HasSavedGame;

        CreatePanelButton("VOLVER", new Vector2(0, -80), new Vector2(190, 55), ClosePanel);
    }

    private void StartNewGame()
    {
        GameProgression.StartNewGame();
        ShowCharacterSelection(1, SelectionSource.GameOptions);
    }

    private void ContinueGame()
    {
        if (!GameProgression.HasSavedGame)
        {
            return;
        }

        OpenLevel(GameProgression.CurrentLevel, SelectionSource.GameOptions);
    }

    private void ShowLevels()
    {
        ShowPanel("NIVELES");

        for (int level = 1; level <= GameProgression.LevelCount; level++)
        {
            int selectedLevel = level;
            bool unlocked = GameProgression.IsLevelUnlocked(level);
            string status = level <= GameProgression.CompletedLevels
                ? "COMPLETADO"
                : unlocked ? "DISPONIBLE" : "BLOQUEADO";
            string label = "NIVEL " + level + "\n" + status;
            Button button = CreatePanelButton(label, new Vector2((level - 2) * 220, 10), new Vector2(200, 90),
                delegate { OpenLevel(selectedLevel, SelectionSource.LevelSelect); });
            button.interactable = unlocked;
        }

        CreatePanelButton("VOLVER", new Vector2(0, -140), new Vector2(190, 55), ClosePanel);
    }

    private void ShowSettings()
    {
        ShowPanel("CONFIGURACIÓN");
        bool allUnlocked = GameProgression.HighestUnlockedLevel == GameProgression.LevelCount;
        string selectedCharacterName = GameProgression.IsWizardSelected ? "Mago" : "Caballero";
        CreatePanelLabel(
            GameProgression.HasSelectedCharacter
                ? "Personaje seleccionado: " + selectedCharacterName
                : "Todavía no elegiste un personaje.",
            new Vector2(0, 125),
            new Vector2(600, 55),
            22);

        CreatePanelLabel(
            allUnlocked ? "Los 3 niveles están habilitados." : "Habilita todos los niveles para seleccionarlos libremente.",
            new Vector2(0, 82),
            new Vector2(600, 45),
            18);

        CreatePanelButton(
            "SELECCIÓN DE PERSONAJE",
            new Vector2(0, 20),
            new Vector2(280, 55),
            delegate { ShowCharacterSelection(0, SelectionSource.Settings); });

        CreatePanelButton(
            "CRÉDITOS",
            new Vector2(0, -46),
            new Vector2(280, 55),
            delegate { CreditsScreen.Show(); });

        Button unlockButton = CreatePanelButton(
            allUnlocked ? "NIVELES DESBLOQUEADOS" : "DESBLOQUEAR LOS 3 NIVELES",
            new Vector2(0, -112),
            new Vector2(290, 60),
            UnlockAllLevels);
        unlockButton.interactable = !allUnlocked;
        CreatePanelButton("VOLVER", new Vector2(0, -178), new Vector2(190, 55), ClosePanel);
    }

    private void ShowCharacterSelection(int levelToLoad, SelectionSource source)
    {
        levelAfterSelection = levelToLoad;
        selectionSource = source;
        ShowPanel("SELECCIÓN DE PERSONAJE", true);
        CreatePanelLabel("CABALLERO", new Vector2(-140, 145), new Vector2(250, 42), 25);
        CreatePanelLabel("MAGO", new Vector2(140, 145), new Vector2(250, 42), 25);

        if (knightPortraitFrames == null)
        {
            knightPortraitFrames = CombatAssetLoader.LoadTrimmedHorizontalStrip(
                "CombatAssets/Knight/Idle",
                112,
                96,
                100f);
        }

        if (wizardPortraitFrames == null)
        {
            wizardPortraitFrames = CombatAssetLoader.LoadTrimmedHorizontalStrip(
                "CombatAssets/Wizard/Idle",
                231,
                190,
                100f);
        }

        if (knightPortraitFrames.Length == 0)
        {
            Debug.LogError("No se pudo cargar el retrato del Caballero desde CombatAssets/Knight/Idle.");
        }
        else
        {
            CreatePanelImage("Retrato del Caballero", knightPortraitFrames[0], new Vector2(-140, 70), new Vector2(112, 112));
        }

        if (wizardPortraitFrames.Length == 0)
        {
            Debug.LogError("No se pudo cargar el retrato del Mago desde CombatAssets/Wizard/Idle.");
        }
        else
        {
            CreatePanelImage("Retrato del Mago", wizardPortraitFrames[0], new Vector2(140, 70), new Vector2(112, 112));
        }

        CreatePanelLabel("200 HP - ESPADA - SALTO", new Vector2(-140, -22), new Vector2(250, 34), 14);
        CreatePanelLabel("150 HP - MAGIA A DISTANCIA", new Vector2(140, -22), new Vector2(250, 34), 14);

        Button knightButton = CreatePanelButton(
            GameProgression.IsKnightSelected ? "ACTUAL" : "ELEGIR",
            new Vector2(-140, -91),
            new Vector2(220, 48),
            SelectKnight);
        knightButton.interactable = !GameProgression.IsKnightSelected;
        SetCharacterButtonText(knightButton);

        Button wizardButton = CreatePanelButton(
            GameProgression.IsWizardSelected ? "ACTUAL" : "ELEGIR",
            new Vector2(140, -91),
            new Vector2(220, 48),
            SelectWizard);
        wizardButton.interactable = !GameProgression.IsWizardSelected;
        SetCharacterButtonText(wizardButton);

        CreatePanelButton("VOLVER", new Vector2(0, -166), new Vector2(220, 52), CancelCharacterSelection);
    }

    private void CreatePanelImage(string objectName, Sprite sprite, Vector2 position, Vector2 size)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(activePanelContent, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private void SelectKnight()
    {
        GameProgression.SelectKnight();
        ContinueAfterCharacterSelection();
    }

    private void SelectWizard()
    {
        GameProgression.SelectWizard();
        ContinueAfterCharacterSelection();
    }

    private void ContinueAfterCharacterSelection()
    {
        if (levelAfterSelection > 0)
        {
            int level = levelAfterSelection;
            levelAfterSelection = 0;
            LoadLevel(level);
            return;
        }

        if (selectionSource == SelectionSource.Settings)
        {
            ShowSettings();
        }
        else if (selectionSource == SelectionSource.LevelSelect)
        {
            ShowLevels();
        }
        else if (selectionSource == SelectionSource.GameOptions)
        {
            ShowGameOptions();
        }
        else
        {
            ClosePanel();
        }
    }

    private static void SetCharacterButtonText(Button button)
    {
        TMP_Text buttonText = button.GetComponentInChildren<TMP_Text>(true);
        if (buttonText != null)
        {
            buttonText.fontSize = 18f;
            buttonText.alignment = TextAlignmentOptions.Center;
            buttonText.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    private void CancelCharacterSelection()
    {
        levelAfterSelection = 0;

        if (selectionSource == SelectionSource.Settings)
        {
            ShowSettings();
        }
        else if (selectionSource == SelectionSource.LevelSelect)
        {
            ShowLevels();
        }
        else if (selectionSource == SelectionSource.GameOptions)
        {
            ShowGameOptions();
        }
        else
        {
            ClosePanel();
        }
    }

    private void OpenLevel(int level, SelectionSource source)
    {
        if (!GameProgression.IsLevelUnlocked(level))
        {
            return;
        }

        if (!GameProgression.HasSelectedCharacter)
        {
            ShowCharacterSelection(level, source);
            return;
        }

        LoadLevel(level);
    }

    private void UnlockAllLevels()
    {
        GameProgression.UnlockAllLevels();
        ShowSettings();
    }

    private void ShowPanel(string title, bool compact = false)
    {
        ClosePanel();
        SetMainButtonsVisible(false);

        activePanel = new GameObject(title + " Panel", typeof(RectTransform), typeof(Image));
        activePanel.transform.SetParent(transform, false);
        activePanel.transform.SetAsLastSibling();

        RectTransform panelRect = activePanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image background = activePanel.GetComponent<Image>();
        background.color = new Color(0.06f, 0.07f, 0.1f, compact ? 0.62f : 0.94f);

        activePanelContent = activePanel.transform;
        if (compact)
        {
            GameObject card = new GameObject(
                "Character Selection Card",
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline));
            card.transform.SetParent(activePanel.transform, false);

            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(560f, 500f);

            Image cardImage = card.GetComponent<Image>();
            cardImage.color = new Color(0.025f, 0.04f, 0.07f, 0.96f);
            card.GetComponent<Outline>().effectColor = new Color(0.2f, 0.82f, 0.42f, 0.9f);
            card.GetComponent<Outline>().effectDistance = new Vector2(3f, -3f);
            activePanelContent = card.transform;
        }

        CreatePanelLabel(
            title,
            new Vector2(0, compact ? 204 : 190),
            new Vector2(compact ? 520 : 600, compact ? 50 : 60),
            compact ? 29 : 36);
    }

    private void CreatePanelLabel(string value, Vector2 position, Vector2 size, float fontSize)
    {
        GameObject labelObject = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(activePanelContent, false);

        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = labelObject.GetComponent<TextMeshProUGUI>();
        text.font = templateText.font;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.text = value;
        text.raycastTarget = false;
    }

    private Button CreatePanelButton(string label, Vector2 position, Vector2 size, Action onClick)
    {
        Button button = CreateButton(label, position, size, onClick);
        button.transform.SetParent(activePanelContent, false);
        button.GetComponent<RectTransform>().anchoredPosition = position;
        button.GetComponent<RectTransform>().sizeDelta = size;
        return button;
    }

    private void ClosePanel()
    {
        if (activePanel != null)
        {
            Destroy(activePanel);
            activePanel = null;
        }
        activePanelContent = null;

        if (playButton != null)
        {
            SetMainButtonsVisible(true);
        }
    }

    private void SetMainButtonsVisible(bool visible)
    {
        playButton.gameObject.SetActive(visible);
        exitButton.gameObject.SetActive(visible);
        levelsButton.gameObject.SetActive(visible);
        settingsButton.gameObject.SetActive(visible);
        if (gameTitleRect != null)
        {
            gameTitleRect.gameObject.SetActive(visible);
        }
    }

    private void LoadLevel(int level)
    {
        if (!GameProgression.IsLevelUnlocked(level))
        {
            return;
        }

        if (levelScenes == null || levelScenes.Length != GameProgression.LevelCount ||
            string.IsNullOrWhiteSpace(levelScenes[level - 1]))
        {
            Debug.LogError("Configura las tres escenas de nivel en MenuController.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(levelScenes[level - 1]))
        {
            Debug.LogError("La escena '" + levelScenes[level - 1] + "' no está incluida en Build Settings.");
            return;
        }

        GameProgression.SaveCurrentLevel(level);
        GameProgression.RequestLevelEntry(levelScenes[level - 1]);
        LoadingScreen.Show();
        SceneManager.LoadScene(levelScenes[level - 1]);
    }
}
