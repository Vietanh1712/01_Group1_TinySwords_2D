using UnityEngine;
using UnityEngine.UI;

public class MenuSettings : MonoBehaviour
{
    public Slider musicSlider, sfxSlider, brightnessSlider;
    public Toggle fullscreenToggle;

    public static float Music => PlayerPrefs.GetFloat("music", 0.8f);
    public static float Sfx => PlayerPrefs.GetFloat("sfx", 0.8f);
    public static float Brightness => Mathf.Clamp(PlayerPrefs.GetFloat("brightness", 1f), 0.4f, 1f);
    public static bool Fullscreen => PlayerPrefs.GetInt("fullscreen", Screen.fullScreen ? 1 : 0) == 1;

    static Image shade; // lop phu toi man hinh, ton tai qua moi scene

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Apply()
    {
        EnsureShadeExists();
        UpdateShade();

        if (PlayerPrefs.HasKey("fullscreen")) Screen.fullScreen = PlayerPrefs.GetInt("fullscreen") == 1;
    }

    static void EnsureShadeExists()
    {
        if (shade != null) return;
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
    }

    static void UpdateShade()
    {
        EnsureShadeExists();
        if (shade != null) shade.color = new Color(0, 0, 0, 1f - Brightness);
    }

    public static void SetMusicValue(float v)
    {
        v = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat("music", v);
        MenuAudio.RefreshVolume();
        GameSettings.BgmVolume = v;
    }

    public static void SetSfxValue(float v)
    {
        v = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat("sfx", v);
        GameSettings.SfxVolume = v;
    }

    public static void SetBrightnessValue(float v)
    {
        v = Mathf.Clamp(v, 0.4f, 1f);
        PlayerPrefs.SetFloat("brightness", v);
        UpdateShade();
    }

    public static void SetFullscreenValue(bool on)
    {
        PlayerPrefs.SetInt("fullscreen", on ? 1 : 0);
        Screen.fullScreen = on;
        GameSettings.Fullscreen = on;
    }

    public static void ResetToDefault()
    {
        SetMusicValue(0.8f);
        SetSfxValue(0.8f);
        SetBrightnessValue(1f);
        SetFullscreenValue(true);
    }

    public static void Save() => PlayerPrefs.Save();

    void Start()
    {
        musicSlider.SetValueWithoutNotify(Music);
        sfxSlider.SetValueWithoutNotify(Sfx);
        brightnessSlider.SetValueWithoutNotify(Brightness);
        fullscreenToggle.SetIsOnWithoutNotify(Fullscreen);
    }

    public void SetMusic(float v) => SetMusicValue(v);
    public void SetSfx(float v) => SetSfxValue(v);
    public void SetBrightness(float v) => SetBrightnessValue(v);
    public void SetFullscreen(bool on) => SetFullscreenValue(on);

    void OnDisable() => Save();
}
