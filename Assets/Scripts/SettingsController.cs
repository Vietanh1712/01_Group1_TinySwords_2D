using UnityEngine;
using UnityEngine.UI;

// Man Settings: chinh nhac nen, hieu ung, toan man hinh; luu bang GameSettings.
public class SettingsController : MonoBehaviour
{
    const string MenuScene = "MainMenu";
    const float MusicVolume = 0.4f;
    const float ClickVolume = 0.8f;
    const float PreviewInterval = 0.15f;

    [Header("UI (SettingsBuilder tu gan)")]
    public Slider bgmSlider;
    public Slider sfxSlider;
    public Text bgmValueText;
    public Text sfxValueText;
    public Text fullscreenLabel;
    public MenuSceneLoader loader;

    AudioSource musicSource;
    AudioSource sfxSource;
    AudioClip click;
    float nextPreviewTime;

    // Bat nhac nen menu va dua gia tri da luu len thanh truot.
    void Start()
    {
        Time.timeScale = 1f;
        SetupAudio();
        RefreshUI();
    }

    // ESC: luu va quay ve MainMenu.
    void Update()
    {
        if (InputHelper.GetEscapeDown()) Back();
    }

    // Keo thanh NHAC NEN: doi am luong ngay (SettingsApplier ap vao nhac dang phat).
    public void OnBgmChanged(float value)
    {
        GameSettings.BgmVolume = value;
        bgmValueText.text = ToPercent(value);
    }

    // Keo thanh HIEU UNG: doi am luong va phat tieng click de nghe thu.
    public void OnSfxChanged(float value)
    {
        GameSettings.SfxVolume = value;
        sfxValueText.text = ToPercent(value);
        if (Time.unscaledTime >= nextPreviewTime)
        {
            nextPreviewTime = Time.unscaledTime + PreviewInterval;
            PlayClick();
        }
    }

    // Nut TOAN MAN HINH: dao Bat / Tat.
    public void ToggleFullscreen()
    {
        PlayClick();
        GameSettings.Fullscreen = !GameSettings.Fullscreen;
        RefreshUI();
    }

    // Nut MAC DINH: dua ve 100% / 100% / Bat.
    public void ResetDefaults()
    {
        PlayClick();
        GameSettings.ResetToDefault();
        RefreshUI();
    }

    // Nut QUAY LAI: luu xuong o dia roi ve MainMenu.
    public void Back()
    {
        GameSettings.Save();
        loader.LoadScene(MenuScene);
    }

    // Hien gia tri hien tai len thanh truot va nhan (khong goi lai su kien).
    void RefreshUI()
    {
        bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        bgmValueText.text = ToPercent(GameSettings.BgmVolume);
        sfxValueText.text = ToPercent(GameSettings.SfxVolume);
        fullscreenLabel.text = GameSettings.Fullscreen ? "TOÀN MÀN HÌNH: BẬT" : "TOÀN MÀN HÌNH: TẮT";
    }

    // 0.75 -> "75%".
    static string ToPercent(float value) => Mathf.RoundToInt(value * 100f) + "%";

    // MenuAudio khong phat nhac o man nay nen tu phat; nguon nhac (loop) va click tach rieng
    // de SettingsApplier nhan dung theo nhac nen / hieu ung.
    void SetupAudio()
    {
        sfxSource = gameObject.AddComponent<AudioSource>();
        click = Resources.Load<AudioClip>("MenuAudio/click");

        var bgm = Resources.Load<AudioClip>("MenuAudio/bgm");
        if (bgm == null) return;
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = bgm;
        musicSource.loop = true;
        musicSource.volume = MusicVolume;
        musicSource.Play();
    }

    // Phat tieng click.
    void PlayClick()
    {
        if (click != null) sfxSource.PlayOneShot(click, ClickVolume);
    }
}
