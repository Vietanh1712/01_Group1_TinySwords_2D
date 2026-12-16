using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Reusable controller for the shared GameplayHUDCanvas prefab (Scene ID badge,
/// PAUSE button, BACK button, and unified medieval Pause Menu panel).
/// Drop GameplayHUDCanvas.prefab into any gameplay scene and it works automatically.
/// </summary>
[ExecuteAlways]
public class GameplayOverlayUI : MonoBehaviour
{
    public static GameplayOverlayUI Instance { get; private set; }

    [Header("Scene Identifier Badge")]
    public string groupName = "Group01";
    [Tooltip("Leave empty to automatically use the active scene name (spaces removed).")]
    public string customSceneName = "";
    public string projectSuffix = "Project";
    public Text sceneIdLabel;

    [Header("Navigation")]
    public string backSceneName = "LevelSelect";
    public string mainMenuSceneName = "MainMenu";

    [Header("Pause Menu & Buttons")]
    public GameObject pauseMenuPanel;
    public Button pauseButton;
    public Button backButton;
    public Button resumeButton;
    public Button settingsButton;
    public Button restartButton;
    public Button mainMenuButton;

    public bool IsPaused => pauseMenuPanel != null && pauseMenuPanel.activeSelf;
    public bool IsSettingsOpen => settingsBoard != null && settingsBoard.activeSelf;

    // Runtime in-pause medieval Settings sub-panel (synced with Settings scene / MenuSettings & GameSettings)
    private GameObject pauseBoard;
    private GameObject settingsBoard;
    private Slider bgmSlider;
    private Slider sfxSlider;
    private Slider brightnessSlider;
    private Text bgmValueText;
    private Text sfxValueText;
    private Text brightnessValueText;
    private Text fullscreenLabel;
    private AudioSource previewSfxSource;
    private AudioClip clickClip;
    private float nextPreviewTime;

    private static readonly Color GoldColor = new Color32(255, 214, 90, 255);
    private static readonly Color CreamColor = new Color32(250, 240, 214, 255);
    private static readonly Color InkColor = new Color32(62, 40, 28, 255);

    private void Awake()
    {
        if (Application.isPlaying)
        {
            Instance = this;
            EnsureEventSystemExists();
            WireButtons();
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        }

        RefreshSceneIdLabel();
    }

    private void OnEnable()
    {
        RefreshSceneIdLabel();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        RefreshSceneIdLabel();
    }
#endif

    public void RefreshSceneIdLabel()
    {
        if (sceneIdLabel == null) return;

        string scenePart = !string.IsNullOrWhiteSpace(customSceneName)
            ? customSceneName.Trim()
            : SceneManager.GetActiveScene().name.Replace(" ", "");

        if (string.IsNullOrEmpty(scenePart)) scenePart = "Level";

        sceneIdLabel.text = $"{groupName}_{scenePart}_{projectSuffix}";
    }

    private void WireButtons()
    {
        // Only wire buttons that do not already use UIActionButton (avoids double-firing)
        if (pauseButton != null && pauseButton.GetComponent<UIActionButton>() == null)
        {
            pauseButton.onClick.RemoveListener(OnPauseClicked);
            pauseButton.onClick.AddListener(OnPauseClicked);
        }
        if (backButton != null && backButton.GetComponent<UIActionButton>() == null)
        {
            backButton.onClick.RemoveListener(GoBack);
            backButton.onClick.AddListener(GoBack);
        }
        if (resumeButton != null && resumeButton.GetComponent<UIActionButton>() == null)
        {
            resumeButton.onClick.RemoveListener(OnResumeClicked);
            resumeButton.onClick.AddListener(OnResumeClicked);
        }
        if (settingsButton != null && settingsButton.GetComponent<UIActionButton>() == null)
        {
            settingsButton.onClick.RemoveListener(OnSettingsClicked);
            settingsButton.onClick.AddListener(OnSettingsClicked);
        }
        if (restartButton != null && restartButton.GetComponent<UIActionButton>() == null)
        {
            restartButton.onClick.RemoveListener(OnRestartClicked);
            restartButton.onClick.AddListener(OnRestartClicked);
        }
        if (mainMenuButton != null && mainMenuButton.GetComponent<UIActionButton>() == null)
        {
            mainMenuButton.onClick.RemoveListener(GoToMainMenu);
            mainMenuButton.onClick.AddListener(GoToMainMenu);
        }
    }

    public void SetPausePanelVisible(bool visible)
    {
        if (pauseMenuPanel != null)
        {
            if (!visible && IsSettingsOpen)
            {
                MenuSettings.Save();
            }

            if (settingsBoard != null) settingsBoard.SetActive(false);
            if (pauseBoard != null) pauseBoard.SetActive(true);
            else if (pauseMenuPanel.transform.Find("PauseBoard") is Transform pb) pb.gameObject.SetActive(true);

            pauseMenuPanel.SetActive(visible);
        }
    }

    public void OnSettingsClicked()
    {
        if (pauseMenuPanel == null) return;
        EnsureSettingsBoardBuilt();

        if (pauseBoard != null) pauseBoard.SetActive(false);
        if (settingsBoard != null) settingsBoard.SetActive(true);
        RefreshSettingsUI();
    }

    public void CloseSettingsPanel()
    {
        MenuSettings.Save();
        if (settingsBoard != null) settingsBoard.SetActive(false);
        if (pauseBoard != null) pauseBoard.SetActive(true);
    }

    private void EnsureSettingsBoardBuilt()
    {
        if (settingsBoard != null || pauseMenuPanel == null) return;

        Transform pbTrans = pauseMenuPanel.transform.Find("PauseBoard");
        if (pbTrans != null) pauseBoard = pbTrans.gameObject;

        // Reuse the exact medieval sprites & VT323 font already bound on PauseBoard
        Sprite panelSprite = pbTrans != null ? pbTrans.GetComponent<Image>()?.sprite : null;
        Transform paperTrans = pbTrans != null ? pbTrans.Find("Paper") : null;
        Sprite paperSprite = paperTrans != null ? paperTrans.GetComponent<Image>()?.sprite : null;
        Sprite greenSprite = resumeButton != null ? resumeButton.GetComponent<Image>()?.sprite : null;
        Sprite woodSprite = settingsButton != null ? settingsButton.GetComponent<Image>()?.sprite
                          : (restartButton != null ? restartButton.GetComponent<Image>()?.sprite : null);
        Font font = pbTrans != null ? pbTrans.GetComponentInChildren<Text>(true)?.font : null;
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Board frame
        settingsBoard = CreateBox(pauseMenuPanel.transform, "SettingsBoard", panelSprite, 0, 0, 980, 820);
        CreateLabel(settingsBoard.transform, "SETTINGS", font, 86, GoldColor, 0, 330, 820, 100, true);

        // Parchment inner paper (Music, SFX, Brightness, Fullscreen — matching Scene Settings)
        GameObject paper = CreateBox(settingsBoard.transform, "Paper", paperSprite, 0, 12, 860, 495);
        bgmSlider = CreateVolumeRow(paper.transform, "MUSIC", font, panelSprite, greenSprite, woodSprite, 175, 0f, 1f, out bgmValueText);
        sfxSlider = CreateVolumeRow(paper.transform, "SFX", font, panelSprite, greenSprite, woodSprite, 80, 0f, 1f, out sfxValueText);
        brightnessSlider = CreateVolumeRow(paper.transform, "BRIGHTNESS", font, panelSprite, greenSprite, woodSprite, -15, 0.4f, 1f, out brightnessValueText);

        Button fsBtn = CreateButton(paper.transform, "FULLSCREEN: ON", woodSprite, font, 0, -145, 560, 86, 46, out fullscreenLabel);
        fsBtn.onClick.AddListener(OnToggleFullscreenClicked);

        // Bottom action buttons: RESET & BACK
        Button resetBtn = CreateButton(settingsBoard.transform, "RESET", woodSprite, font, -185, -320, 310, 86, 50, out _);
        Button backBtn = CreateButton(settingsBoard.transform, "BACK", greenSprite, font, 185, -320, 310, 86, 50, out _);
        resetBtn.onClick.AddListener(OnResetSettingsClicked);
        backBtn.onClick.AddListener(CloseSettingsPanel);

        bgmSlider.onValueChanged.AddListener(OnBgmSliderChanged);
        sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
        brightnessSlider.onValueChanged.AddListener(OnBrightnessSliderChanged);

        // Optional preview click sound (uses Resources/MenuAudio/click if available)
        clickClip = Resources.Load<AudioClip>("MenuAudio/click");
        if (clickClip != null && previewSfxSource == null)
        {
            previewSfxSource = gameObject.AddComponent<AudioSource>();
            previewSfxSource.playOnAwake = false;
            previewSfxSource.loop = false;
        }

        settingsBoard.SetActive(false);
    }

    private void RefreshSettingsUI()
    {
        float music = MenuSettings.Music;
        float sfx = MenuSettings.Sfx;
        float brightness = MenuSettings.Brightness;
        bool fullscreen = MenuSettings.Fullscreen;

        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(music);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
        if (brightnessSlider != null) brightnessSlider.SetValueWithoutNotify(brightness);
        if (bgmValueText != null) bgmValueText.text = Mathf.RoundToInt(music * 100f) + "%";
        if (sfxValueText != null) sfxValueText.text = Mathf.RoundToInt(sfx * 100f) + "%";
        if (brightnessValueText != null) brightnessValueText.text = Mathf.RoundToInt(brightness * 100f) + "%";
        if (fullscreenLabel != null) fullscreenLabel.text = fullscreen ? "FULLSCREEN: ON" : "FULLSCREEN: OFF";
    }

    private void OnBgmSliderChanged(float value)
    {
        MenuSettings.SetMusicValue(value);
        if (bgmValueText != null) bgmValueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void OnSfxSliderChanged(float value)
    {
        MenuSettings.SetSfxValue(value);
        if (sfxValueText != null) sfxValueText.text = Mathf.RoundToInt(value * 100f) + "%";
        if (Time.unscaledTime >= nextPreviewTime)
        {
            nextPreviewTime = Time.unscaledTime + 0.15f;
            PlayPreviewClick();
        }
    }

    private void OnBrightnessSliderChanged(float value)
    {
        MenuSettings.SetBrightnessValue(value);
        if (brightnessValueText != null) brightnessValueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void OnToggleFullscreenClicked()
    {
        PlayPreviewClick();
        MenuSettings.SetFullscreenValue(!MenuSettings.Fullscreen);
        RefreshSettingsUI();
    }

    private void OnResetSettingsClicked()
    {
        PlayPreviewClick();
        MenuSettings.ResetToDefault();
        RefreshSettingsUI();
    }

    private void PlayPreviewClick()
    {
        if (previewSfxSource != null && clickClip != null)
        {
            previewSfxSource.PlayOneShot(clickClip, 0.8f * MenuSettings.Sfx);
        }
    }

    private static GameObject CreateBox(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        if (sprite != null)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.25f;
        }
        else
        {
            img.color = new Color(0.18f, 0.14f, 0.10f, 0.96f);
        }
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        return go;
    }

    private static Text CreateLabel(Transform parent, string content, Font font, int size, Color color,
                                    float x, float y, float w, float h, bool shadow)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        if (shadow)
        {
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.85f);
            sh.effectDistance = new Vector2(3, -3);
            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0.12f, 0.07f, 0.04f, 0.95f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);
        }
        return t;
    }

    private static Button CreateButton(Transform parent, string label, Sprite sprite, Font font,
                                       float x, float y, float w, float h, int fontSize, out Text text)
    {
        GameObject box = CreateBox(parent, "Button " + label, sprite, x, y, w, h);
        var btn = box.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = new Color(0.92f, 0.92f, 0.92f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(0.92f, 0.92f, 0.92f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        btn.colors = colors;
        box.AddComponent<ButtonHover>();
        text = CreateLabel(box.transform, label, font, fontSize, CreamColor, 0, 2, w, h, true);
        return btn;
    }

    private static Slider CreateVolumeRow(Transform parent, string label, Font font,
                                          Sprite trackSprite, Sprite fillSprite, Sprite handleSprite,
                                          float y, float minVal, float maxVal, out Text valueText)
    {
        Text nameTxt = CreateLabel(parent, label, font, 44, InkColor, -275, y, 240, 64, false);
        nameTxt.alignment = TextAnchor.MiddleLeft;

        var root = new GameObject("Slider " + label, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        var rootRt = (RectTransform)root.transform;
        rootRt.anchorMin = rootRt.anchorMax = rootRt.pivot = new Vector2(0.5f, 0.5f);
        rootRt.anchoredPosition = new Vector2(50, y);
        rootRt.sizeDelta = new Vector2(380, 52);

        GameObject track = CreateBox(root.transform, "Track", trackSprite, 0, 0, 380, 26);
        StretchRect((RectTransform)track.transform, 0, 0.25f, 1, 0.75f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        StretchRect((RectTransform)fillArea.transform, 0, 0.25f, 1, 0.75f);
        GameObject fill = CreateBox(fillArea.transform, "Fill", fillSprite, 0, 0, 0, 0);
        StretchRect((RectTransform)fill.transform, 0, 0, 1, 1);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        var handleAreaRt = (RectTransform)handleArea.transform;
        StretchRect(handleAreaRt, 0, 0, 1, 1);
        handleAreaRt.offsetMin = new Vector2(20, 0);
        handleAreaRt.offsetMax = new Vector2(-20, 0);

        GameObject handle = CreateBox(handleArea.transform, "Handle", handleSprite, 0, 0, 42, 0);
        var handleRt = (RectTransform)handle.transform;
        handleRt.anchorMin = new Vector2(0, 0);
        handleRt.anchorMax = new Vector2(0, 1);
        handleRt.sizeDelta = new Vector2(42, 0);

        var slider = root.AddComponent<Slider>();
        slider.fillRect = (RectTransform)fill.transform;
        slider.handleRect = handleRt;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = minVal;
        slider.maxValue = maxVal;
        slider.value = maxVal;

        valueText = CreateLabel(parent, "100%", font, 44, InkColor, 330, y, 130, 64, false);
        return slider;
    }

    private static void StretchRect(RectTransform rt, float minX, float minY, float maxX, float maxY)
    {
        rt.anchorMin = new Vector2(minX, minY);
        rt.anchorMax = new Vector2(maxX, maxY);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public void OnPauseClicked()
    {
        if (TowerPlacementUI.Instance != null)
        {
            TowerPlacementUI.Instance.TogglePause();
            return;
        }

        // Fallback if a scene has no TowerPlacementUI
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.IsGameEnded) return;
        bool next = !IsPaused;
        SetPausePanelVisible(next);
        Time.timeScale = next ? 0f : 1f;
    }

    public void OnResumeClicked()
    {
        if (TowerPlacementUI.Instance != null)
        {
            if (TowerPlacementUI.Instance.IsPaused)
                TowerPlacementUI.Instance.TogglePause();
            return;
        }

        SetPausePanelVisible(false);
        Time.timeScale = 1f;
    }

    public void OnRestartClicked()
    {
        SetPausePanelVisible(false);
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void GoBack()
    {
        LoadSceneSafe(backSceneName);
    }

    public void GoToMainMenu()
    {
        LoadSceneSafe(mainMenuSceneName);
    }

    public void LoadSceneSafe(string targetScene)
    {
        SetPausePanelVisible(false);
        Time.timeScale = 1f;

        if (string.IsNullOrEmpty(targetScene)) return;
        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogWarning($"[GameplayOverlayUI] Scene '{targetScene}' is not in Build Settings.");
            return;
        }
        SceneManager.LoadScene(targetScene);
    }

    private static void EnsureEventSystemExists()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject esObj = new GameObject("EventSystem", typeof(EventSystem));
        Type inputModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        esObj.AddComponent(inputModule ?? typeof(StandaloneInputModule));
    }
}
