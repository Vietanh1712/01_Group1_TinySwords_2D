using UnityEngine;
using UnityEngine.SceneManagement;

// Tu chay khi bam Play, khong can gan vao GameObject nao.
// O cac map co GameManager: het tran thi ghi ket qua roi chuyen thang sang scene GameResult.
public class GameResultHook : MonoBehaviour
{
    public const string ResultScene = "GameResult";

    static GameResultHook instance;
    GameManager current;

    // Dang ky theo doi viec doi scene (chay lai moi lan bam Play).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        GameResultData.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Moi lan doi scene: tao doi tuong song qua cac scene (neu chua co) roi theo doi scene moi.
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance == null)
        {
            var go = new GameObject("GameResultHook");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameResultHook>();
        }
        instance.Watch(scene);
    }

    // Bo map cu, nghe su kien thang/thua cua map moi.
    void Watch(Scene scene)
    {
        Unsubscribe();
        if (scene.name == ResultScene) return;

        current = FindFirstObjectByType<GameManager>();
        if (current == null) return;
        current.OnVictory += HandleEnd;
        current.OnGameOver += HandleEnd;
    }

    // GameManager bao het tran: chup so lieu ngay luc do roi chuyen thang sang GameResult.
    void HandleEnd()
    {
        if (current == null) return;
        var spawner = FindFirstObjectByType<WaveSpawner>();
        int total = spawner != null && spawner.waves != null ? spawner.waves.Length : 0;
        int cleared = current.IsVictory ? total : (spawner != null ? spawner.currentWaveIndex : 0);
        int gold = TowerPlacementManager.Instance != null ? TowerPlacementManager.Instance.playerGold : -1;

        GameResultData.Set(SceneManager.GetActiveScene().name, current.IsVictory, current.currentBaseHealth,
                           current.maxBaseHealth, cleared, total, gold, Time.timeSinceLevelLoad);
        Unsubscribe();

        if (!Application.CanStreamedLevelBeLoaded(ResultScene))
        {
            Debug.LogWarning("Chua co scene '" + ResultScene + "' trong Scene List.");
            return;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(ResultScene);
    }

    // Bo nghe su kien cua GameManager dang theo doi.
    void Unsubscribe()
    {
        if (current != null)
        {
            current.OnVictory -= HandleEnd;
            current.OnGameOver -= HandleEnd;
        }
        current = null;
    }

    // Don dep khi doi tuong bi huy (thoat Play).
    void OnDestroy() => Unsubscribe();
}
