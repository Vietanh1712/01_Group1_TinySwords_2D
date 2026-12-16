using System;
using UnityEngine;

// Luu va doc cai dat nguoi choi (am luong, toan man hinh) bang PlayerPrefs.
public static class GameSettings
{
    const string KeyBgm = "settings.bgmVolume";
    const string KeySfx = "settings.sfxVolume";
    const string KeyFullscreen = "settings.fullscreen";

    public const float DefaultBgm = 1f;
    public const float DefaultSfx = 1f;
    public const bool DefaultFullscreen = true;

    // Bao cho SettingsApplier ap lai ngay khi nguoi choi doi cai dat.
    public static event Action Changed;

    // Am luong nhac nen (0..1).
    public static float BgmVolume
    {
        get => PlayerPrefs.GetFloat(KeyBgm, DefaultBgm);
        set { PlayerPrefs.SetFloat(KeyBgm, Mathf.Clamp01(value)); Changed?.Invoke(); }
    }

    // Am luong hieu ung: tieng click, ban, quai... (0..1).
    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(KeySfx, DefaultSfx);
        set { PlayerPrefs.SetFloat(KeySfx, Mathf.Clamp01(value)); Changed?.Invoke(); }
    }

    // Che do toan man hinh.
    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(KeyFullscreen, DefaultFullscreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0); Changed?.Invoke(); }
    }

    // Dua tat ca ve mac dinh.
    public static void ResetToDefault()
    {
        PlayerPrefs.SetFloat(KeyBgm, DefaultBgm);
        PlayerPrefs.SetFloat(KeySfx, DefaultSfx);
        PlayerPrefs.SetInt(KeyFullscreen, DefaultFullscreen ? 1 : 0);
        Changed?.Invoke();
    }

    // Ghi xuong o dia (goi khi roi man Settings).
    public static void Save() => PlayerPrefs.Save();
}
