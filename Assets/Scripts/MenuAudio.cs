using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tu chay khi bam Play, khong can gan vao GameObject nao.
public class MenuAudio : MonoBehaviour
{
    const float MusicScale = 0.5f;

    static MenuAudio instance;
    AudioSource music, sfx;
    AudioClip click;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance == null)
        {
            var go = new GameObject("MenuAudio");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MenuAudio>();
            instance.Setup();
        }

        bool isMenu = scene.name == "MainMenu" || scene.name == "LevelSelect" || scene.name == "AboutUs"
            || scene.name == "Introduction" || scene.name == "Settings";
        if (!isMenu)
        {
            instance.music.Stop();
            return;
        }
        if (!instance.music.isPlaying) instance.music.Play();

        foreach (var root in scene.GetRootGameObjects())
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(instance.PlayClick);
    }

    public static void RefreshVolume()
    {
        if (instance != null) instance.music.volume = MenuSettings.Music * MusicScale;
    }

    void Setup()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("MenuAudio/bgm");
        music.loop = true;
        music.volume = MenuSettings.Music * MusicScale;
        sfx = gameObject.AddComponent<AudioSource>();
        click = Resources.Load<AudioClip>("MenuAudio/click");
    }

    void PlayClick()
    {
        if (click != null) sfx.PlayOneShot(click, MenuSettings.Sfx);
    }
}
