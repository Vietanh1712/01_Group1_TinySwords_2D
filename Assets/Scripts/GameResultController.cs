using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Man ket qua (Scene 11): thang/thua, sao, so lieu tran va cac nut Retry / Next map / Main menu.
public class GameResultController : MonoBehaviour
{
    public Text titleText;
    public Text mapText;
    public Text messageText;
    public Image[] stars;
    public Text wavesText;
    public Text healthText;
    public Text goldText;
    public Text timeText;
    public Button retryButton;
    public Button nextButton;
    public Button menuButton;

    static readonly Color WinColor = new Color32(255, 214, 90, 255);
    static readonly Color LoseColor = new Color32(235, 85, 60, 255);
    static readonly Color StarOn = new Color32(255, 214, 90, 255);
    static readonly Color StarOff = new Color32(70, 55, 50, 255);

    string nextScene;

    // Mo man: chay lai thoi gian, lay ket qua (mo thang scene trong Editor thi dung so lieu mau) va hien len.
    void Start()
    {
        Time.timeScale = 1f;
        if (!GameResultData.HasResult)
            GameResultData.Set("Map 1", true, 12, 15, 5, 5, 340, 245f);
        Show();
    }

    // ESC: ve menu chinh.
    void Update()
    {
        if (InputHelper.GetEscapeDown()) MainMenu();
    }

    // Do ket qua vao giao dien va sap xep cac nut dang hien.
    void Show()
    {
        bool win = GameResultData.Victory;
        titleText.text = win ? "VICTORY" : "DEFEAT";
        titleText.color = win ? WinColor : LoseColor;
        mapText.text = GameResultData.MapScene.ToUpper();
        messageText.text = win ? "The Castle stands strong!" : "The Castle has fallen...";

        int starCount = GameResultData.Stars;
        for (int i = 0; i < stars.Length; i++)
            stars[i].color = i < starCount ? StarOn : StarOff;

        wavesText.text = GameResultData.TotalWaves > 0
            ? GameResultData.WavesCleared + " / " + GameResultData.TotalWaves : "-";
        healthText.text = GameResultData.BaseHealth + " / " + GameResultData.MaxBaseHealth;
        goldText.text = GameResultData.Gold >= 0 ? GameResultData.Gold.ToString() : "-";
        timeText.text = FormatTime(GameResultData.PlayTime);

        nextScene = win ? GameResultData.NextMapScene() : null;
        retryButton.gameObject.SetActive(Application.CanStreamedLevelBeLoaded(GameResultData.MapScene));
        nextButton.gameObject.SetActive(nextScene != null);
        LayoutButtons();
    }

    // Chia deu cac nut dang hien tren mot hang ngang.
    void LayoutButtons()
    {
        var shown = new System.Collections.Generic.List<RectTransform>();
        foreach (var b in new[] { retryButton, nextButton, menuButton })
            if (b.gameObject.activeSelf) shown.Add((RectTransform)b.transform);

        const float gap = 400f;
        float left = -gap * (shown.Count - 1) / 2f;
        for (int i = 0; i < shown.Count; i++)
            shown[i].anchoredPosition = new Vector2(left + gap * i, shown[i].anchoredPosition.y);
    }

    // Doi giay thanh dang mm:ss.
    static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    // Nut Retry: choi lai map vua roi.
    public void Retry() => Go(GameResultData.MapScene);

    // Nut Next map: sang map tiep theo (chi hien khi thang va co map tiep).
    public void NextMap() => Go(nextScene);

    // Nut Main menu.
    public void MainMenu() => Go("MainMenu");

    // Chuyen scene neu scene co trong Scene List.
    static void Go(string scene)
    {
        if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogWarning("Chua co scene '" + scene + "' trong Scene List.");
            return;
        }
        SceneManager.LoadScene(scene);
    }
}
