using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tu chay khi bat game: ap cai dat am luong / toan man hinh cho moi scene
// ma khong can sua MenuAudio, AudioManager hay prefab cua ai.
// Nguon co loop (nhac nen) nhan theo BgmVolume, con lai nhan theo SfxVolume.
public class SettingsApplier : MonoBehaviour
{
    const float ScanInterval = 0.5f;

    static SettingsApplier instance;

    // Am luong goc cua tung AudioSource (do script cua nhom dat), de nhan voi % nguoi choi chon.
    readonly Dictionary<AudioSource, float> baseVolumes = new Dictionary<AudioSource, float>();
    float nextScanTime;

    // Tao mot object an, song qua moi scene.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (instance != null) return;
        var go = new GameObject("SettingsApplier");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SettingsApplier>();
    }

    // Dang ky su kien va ap che do man hinh da luu.
    void OnEnable()
    {
        GameSettings.Changed += ApplyAll;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyFullscreen();
    }

    // Huy dang ky su kien.
    void OnDisable()
    {
        GameSettings.Changed -= ApplyAll;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Vao scene moi: bo nguon cu da bi huy, doi cac script khac chay Start xong roi moi ap.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        var dead = new List<AudioSource>();
        foreach (var source in baseVolumes.Keys)
            if (source == null) dead.Add(source);
        foreach (var source in dead) baseVolumes.Remove(source);

        StartCoroutine(ApplyNextFrame());
    }

    // Doi 1 frame de Start cua MenuAudio / AudioManager dat am luong goc truoc.
    IEnumerator ApplyNextFrame()
    {
        yield return null;
        ApplyAll();
    }

    // Quet dinh ky cac nguon moi sinh ra trong luc choi (quai, thap, dan...).
    void Update()
    {
        if (Time.unscaledTime < nextScanTime) return;
        nextScanTime = Time.unscaledTime + ScanInterval;
        ApplyAudio(onlyNew: true);
    }

    // Ap lai toan bo cai dat (goi khi doi cai dat hoac vao scene moi).
    void ApplyAll()
    {
        ApplyAudio(onlyNew: false);
        ApplyFullscreen();
    }

    // Dat volume = am luong goc * % nguoi choi chon.
    void ApplyAudio(bool onlyNew)
    {
        float bgm = GameSettings.BgmVolume;
        float sfx = GameSettings.SfxVolume;
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            bool known = baseVolumes.TryGetValue(source, out float baseVolume);
            if (known && onlyNew) continue;
            if (!known)
            {
                baseVolume = source.volume;
                baseVolumes[source] = baseVolume;
            }
            source.volume = baseVolume * (source.loop ? bgm : sfx);
        }
    }

    // Bat / tat toan man hinh (chi co tac dung o ban build, khong co tac dung trong Editor).
    static void ApplyFullscreen()
    {
        bool fullscreen = GameSettings.Fullscreen;
        if (Screen.fullScreen != fullscreen) Screen.fullScreen = fullscreen;
    }
}
