using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tu them nut "GIOI THIEU" vao goc tren phai MainMenu luc chay game,
// khong can sua MainMenu.unity hay MenuBuilder.cs.
public static class IntroMenuButton
{
    const string MenuScene = "MainMenu";
    const string IntroScene = "Introduction";
    const string ButtonName = "Button GIOI THIEU";
    const string Label = "GIỚI THIỆU";

    // Dang ky lang nghe su kien load scene ngay khi game khoi dong.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Khi vao MainMenu: nhan ban mot nut go co san, doi chu va doi dich sang Introduction.
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != MenuScene) return;

        Button template = FindTemplate(scene);
        if (template == null)
        {
            Debug.LogWarning("[IntroMenuButton] Khong tim thay nut mau trong MainMenu.");
            return;
        }

        Canvas canvas = template.GetComponentInParent<Canvas>().rootCanvas;
        if (canvas.transform.Find(ButtonName) != null) return;

        Button button = Object.Instantiate(template, canvas.transform, false);
        button.name = ButtonName;
        button.onClick = new Button.ButtonClickedEvent(); // bo su kien cu cua nut mau
        button.onClick.AddListener(OpenIntroduction);

        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(400, 100);
        rect.anchoredPosition = new Vector2(-40, -40);

        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.text = Label;
            text.fontSize = 48;
            text.rectTransform.sizeDelta = rect.sizeDelta;
        }
    }

    // Lay nut co hinh go (btn_wood) lam mau de giu dung phong cach menu.
    static Button FindTemplate(Scene scene)
    {
        Button fallback = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                if (!b.gameObject.activeInHierarchy) continue;
                if (fallback == null) fallback = b;
                Image img = b.GetComponent<Image>();
                if (img != null && img.sprite != null && img.sprite.name == "btn_wood") return b;
            }
        }
        return fallback;
    }

    // Chuyen sang man Introduction (kiem tra scene da co trong Build Profiles).
    static void OpenIntroduction()
    {
        if (!Application.CanStreamedLevelBeLoaded(IntroScene))
        {
            Debug.LogWarning("Chua co scene '" + IntroScene + "' trong Scene List.");
            return;
        }
        SceneManager.LoadScene(IntroScene);
    }
}
