using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tu them cac nut phu (GIOI THIEU, CAI DAT) vao goc tren phai MainMenu luc chay game,
// khong can sua MainMenu.unity hay MenuBuilder.cs.
public static class MenuExtraButtons
{
    const string MenuScene = "MainMenu";
    const float Width = 400f;
    const float Height = 100f;
    const float Margin = 40f;
    const float Spacing = 20f;

    // Danh sach nut phu, ve tu tren xuong.
    static readonly (string label, string scene)[] Buttons =
    {
        ("GIỚI THIỆU", "Introduction"),
        ("CÀI ĐẶT", "Settings"),
    };

    // Dang ky lang nghe su kien load scene ngay khi game khoi dong.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Khi vao MainMenu: nhan ban mot nut go co san cho tung nut phu.
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != MenuScene) return;

        Button template = FindTemplate(scene);
        if (template == null)
        {
            Debug.LogWarning("[MenuExtraButtons] Khong tim thay nut mau trong MainMenu.");
            return;
        }

        Transform canvas = template.GetComponentInParent<Canvas>().rootCanvas.transform;
        for (int i = 0; i < Buttons.Length; i++)
            CreateButton(template, canvas, Buttons[i].label, Buttons[i].scene, i);
    }

    // Tao mot nut o goc tren phai, hang thu index; bam vao thi mo scene tuong ung.
    static void CreateButton(Button template, Transform canvas, string label, string scene, int index)
    {
        string name = "Button " + scene;
        for (int i = 0; i < canvas.childCount; i++)
            if (string.Equals(canvas.GetChild(i).name, name, System.StringComparison.OrdinalIgnoreCase))
                return;

        Button button = Object.Instantiate(template, canvas, false);
        button.name = name;
        button.onClick = new Button.ButtonClickedEvent(); // bo su kien cu cua nut mau
        button.onClick.AddListener(() => Open(scene));

        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(Width, Height);
        rect.anchoredPosition = new Vector2(-Margin, -Margin - index * (Height + Spacing));

        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.text = label;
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

    // Chuyen scene (kiem tra scene da co trong Build Profiles).
    static void Open(string scene)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogWarning("Chua co scene '" + scene + "' trong Scene List.");
            return;
        }
        SceneManager.LoadScene(scene);
    }
}
