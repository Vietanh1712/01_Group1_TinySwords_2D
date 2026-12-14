using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tu chay khi bam Play, khong can gan vao GameObject nao.
public class MenuAudio : MonoBehaviour
{
    const float MusicVolume = 0.4f;
    const float ClickVolume = 0.8f;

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

        bool isMenu = scene.name == "MainMenu" || scene.name == "LevelSelect" || scene.name == "AboutUs";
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

    void Setup()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("MenuAudio/bgm");
        music.loop = true;
        music.volume = MusicVolume;
        sfx = gameObject.AddComponent<AudioSource>();
        click = Resources.Load<AudioClip>("MenuAudio/click");
    }

    void PlayClick()
    {
        if (click != null) sfx.PlayOneShot(click, ClickVolume);
    }
}
