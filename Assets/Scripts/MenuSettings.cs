using UnityEngine;
using UnityEngine.UI;

public class MenuSettings : MonoBehaviour
{
    public Slider musicSlider, sfxSlider, brightnessSlider;
    public Toggle fullscreenToggle;

    public static float Music => PlayerPrefs.GetFloat("music", 0.8f);
    public static float Sfx => PlayerPrefs.GetFloat("sfx", 0.8f);
    static float Brightness => PlayerPrefs.GetFloat("brightness", 1f);

    static Image shade; // lop phu toi man hinh, ton tai qua moi scene

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Apply()
    {
        var go = new GameObject("Brightness", typeof(Canvas));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var image = new GameObject("Shade", typeof(Image));
        image.transform.SetParent(go.transform, false);
        shade = image.GetComponent<Image>();
        shade.raycastTarget = false;
        var r = shade.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        UpdateShade();

        if (PlayerPrefs.HasKey("fullscreen")) Screen.fullScreen = PlayerPrefs.GetInt("fullscreen") == 1;
    }

    static void UpdateShade()
    {
        if (shade != null) shade.color = new Color(0, 0, 0, 1f - Brightness);
    }

    void Start()
    {
        musicSlider.SetValueWithoutNotify(Music);
        sfxSlider.SetValueWithoutNotify(Sfx);
        brightnessSlider.SetValueWithoutNotify(Brightness);
        fullscreenToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("fullscreen", Screen.fullScreen ? 1 : 0) == 1);
    }

    public void SetMusic(float v) { PlayerPrefs.SetFloat("music", v); MenuAudio.RefreshVolume(); }
    public void SetSfx(float v) { PlayerPrefs.SetFloat("sfx", v); }
    public void SetBrightness(float v) { PlayerPrefs.SetFloat("brightness", v); UpdateShade(); }

    public void SetFullscreen(bool on)
    {
        PlayerPrefs.SetInt("fullscreen", on ? 1 : 0);
        Screen.fullScreen = on;
    }

    void OnDisable() => PlayerPrefs.Save();
}
