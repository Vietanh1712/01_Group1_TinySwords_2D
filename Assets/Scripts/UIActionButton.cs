using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum UIButtonAction
{
    TogglePause,
    GoBack,
    ResumeGame,
    RestartLevel,
    LoadScene,
    OpenSettings
}

/// <summary>
/// Self-contained button action for reusable UI prefabs (Button_Pause, Button_Back, PauseMenuPanel).
/// Works standalone on any Canvas or inside GameplayHUDCanvas without manual OnClick wiring.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIActionButton : MonoBehaviour
{
    public UIButtonAction action = UIButtonAction.GoBack;
    public string targetSceneName = "LevelSelect";

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(Execute);
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(Execute);
        }
    }

    public void Execute()
    {
        switch (action)
        {
            case UIButtonAction.TogglePause:
                if (GameplayOverlayUI.Instance != null)
                    GameplayOverlayUI.Instance.OnPauseClicked();
                else if (TowerPlacementUI.Instance != null)
                    TowerPlacementUI.Instance.TogglePause();
                break;

            case UIButtonAction.ResumeGame:
                if (GameplayOverlayUI.Instance != null)
                    GameplayOverlayUI.Instance.OnResumeClicked();
                else if (TowerPlacementUI.Instance != null && TowerPlacementUI.Instance.IsPaused)
                    TowerPlacementUI.Instance.TogglePause();
                break;

            case UIButtonAction.RestartLevel:
                if (GameplayOverlayUI.Instance != null)
                {
                    GameplayOverlayUI.Instance.OnRestartClicked();
                }
                else
                {
                    Time.timeScale = 1f;
                    if (GameManager.Instance != null)
                        GameManager.Instance.RestartGame();
                    else
                        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                break;

            case UIButtonAction.GoBack:
                string backScene = GameplayOverlayUI.Instance != null && !string.IsNullOrEmpty(GameplayOverlayUI.Instance.backSceneName)
                    ? GameplayOverlayUI.Instance.backSceneName
                    : targetSceneName;
                LoadSceneSafe(backScene);
                break;

            case UIButtonAction.LoadScene:
                LoadSceneSafe(targetSceneName);
                break;

            case UIButtonAction.OpenSettings:
                if (GameplayOverlayUI.Instance != null)
                    GameplayOverlayUI.Instance.OnSettingsClicked();
                break;
        }
    }

    private static void LoadSceneSafe(string sceneName)
    {
        if (GameplayOverlayUI.Instance != null)
            GameplayOverlayUI.Instance.SetPausePanelVisible(false);

        Time.timeScale = 1f;

        if (string.IsNullOrEmpty(sceneName)) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[UIActionButton] Scene '{sceneName}' is not in Build Settings.");
            return;
        }
        SceneManager.LoadScene(sceneName);
    }
}
