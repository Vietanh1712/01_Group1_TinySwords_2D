using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tu gan vao moi nut o cac man menu khi bam Play.
public class ButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    const float HoverScale = 0.92f;                               // cang nho thi thu cang nhieu
    static readonly Color HoverTint = new Color(1f, 0.8f, 0.4f);  // mau phu len nut
    static readonly Color HoverText = new Color(1f, 0.95f, 0.3f); // mau chu
    const float Speed = 12f;

    Text label;
    Color normalText;
    float target = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "MainMenu" && scene.name != "LevelSelect" && scene.name != "AboutUs"
            && scene.name != "Introduction" && scene.name != "Settings") return;

        foreach (var root in scene.GetRootGameObjects())
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                if (button.GetComponent<ButtonHover>() == null)
                    button.gameObject.AddComponent<ButtonHover>();
    }

    void Awake()
    {
        var button = GetComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = HoverTint;
        button.colors = colors;

        label = GetComponentInChildren<Text>();
        if (label != null) normalText = label.color;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        target = HoverScale;
        if (label != null) label.color = HoverText;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        target = 1f;
        if (label != null) label.color = normalText;
    }

    void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target,
                                            Time.unscaledDeltaTime * Speed);
    }

    void OnDisable()
    {
        target = 1f;
        transform.localScale = Vector3.one;
        if (label != null) label.color = normalText;
    }
}