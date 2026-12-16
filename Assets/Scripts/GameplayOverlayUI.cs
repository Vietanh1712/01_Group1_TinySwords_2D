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
    public Button restartButton;
    public Button mainMenuButton;

    public bool IsPaused => pauseMenuPanel != null && pauseMenuPanel.activeSelf;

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
            pauseMenuPanel.SetActive(visible);
        }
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
