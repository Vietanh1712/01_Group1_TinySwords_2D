using UnityEngine;

// Ket qua tran vua choi. La static nen van con khi doi sang scene GameResult.
public static class GameResultData
{
    public static bool HasResult { get; private set; }
    public static string MapScene { get; private set; }
    public static bool Victory { get; private set; }
    public static int BaseHealth { get; private set; }
    public static int MaxBaseHealth { get; private set; }
    public static int WavesCleared { get; private set; }
    public static int TotalWaves { get; private set; }
    public static int Gold { get; private set; }        // -1 = khong lay duoc
    public static float PlayTime { get; private set; }  // giay, theo thoi gian trong game

    // Ghi ket qua mot tran.
    public static void Set(string mapScene, bool victory, int baseHealth, int maxBaseHealth,
                           int wavesCleared, int totalWaves, int gold, float playTime)
    {
        HasResult = true;
        MapScene = mapScene;
        Victory = victory;
        BaseHealth = baseHealth;
        MaxBaseHealth = maxBaseHealth;
        WavesCleared = wavesCleared;
        TotalWaves = totalWaves;
        Gold = gold;
        PlayTime = playTime;
    }

    // Xoa ket qua cu (goi moi lan bam Play).
    public static void Clear()
    {
        HasResult = false;
        MapScene = null;
    }

    // So sao: thua = 0; thang = 3 khi con nguyen mau, 2 khi con >= 50%, con lai 1.
    public static int Stars
    {
        get
        {
            if (!Victory) return 0;
            if (MaxBaseHealth <= 0 || BaseHealth >= MaxBaseHealth) return 3;
            return BaseHealth * 2 >= MaxBaseHealth ? 2 : 1;
        }
    }

    // Scene "Map N" tiep theo co trong Scene List (bo qua map chua lam), khong co thi null.
    public static string NextMapScene()
    {
        if (MapScene == null || !MapScene.StartsWith("Map ")) return null;
        if (!int.TryParse(MapScene.Substring(4), out int number)) return null;
        for (int next = number + 1; next <= number + 9; next++)
        {
            string scene = "Map " + next;
            if (Application.CanStreamedLevelBeLoaded(scene)) return scene;
        }
        return null;
    }
}
