using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Builds Level 4 / Scene 9 — Map 4 "Mê Cung Rắn".
/// Snake path, 15 choke-point tower slots, 5 waves (25 enemies on waves 1–4, 3 Boss Orcs on wave 5).
/// Does not modify shared gameplay scripts or other members' scenes.
/// </summary>

public static class Map4Builder
{
    private const string ScenePath = "Assets/Scenes/Map 4.unity";
    private static string ReportPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "map4-validation.txt");
    private const string SmokeFlag = "Map4.Smoke";
    private const string SmokeStart = "Map4.SmokeStart";

    // Same camera and grid as Map 1 so the HUD, tile size, and 16:9 frame stay consistent.
    private static readonly Vector3 CameraPosition = new Vector3(-7.5f, 6.7f, -10f);
    private const float CameraSize = 5.2f;

    private static readonly Vector2 CastlePosition = new Vector2(0.15f, 4.55f);
    private static readonly Vector2 EnemyBasePosition = new Vector2(-15.5f, 10.65f);

    [MenuItem("Tools/Rebuild Map 4 (Snake Maze)")]
    public static void BuildMap4()
    {
        SessionState.EraseBool(SmokeFlag);

        if (!Application.isBatchMode)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog(
                    "Rebuild Map 4?",
                    "Scene 'Map 4.unity' already exists. Rebuild the Snake Maze from scratch?",
                    "Rebuild", "Cancel"))
            {
                return;
            }
        }

        EnsureBridgeTagExists();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var litMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");

        var cam = CreateCamera();
        var light2D = CreateGlobalLight();
        CreateBackground(litMat);

        var pathCells = BuildSnakePath();
        var towerSlots = BuildTowerSlots();
        var bridgesRoot = CreateBridges(pathCells);
        var waypoints = CreateWaypoints();

        CreateWaveSpawner(waypoints);
        var castle = CreateCastle(litMat);
        CreateEnemyBase(litMat);
        CreateGameplaySystems(light2D);
        CreateEnvironment(pathCells, towerSlots, litMat);
        CreateGrid(bridgesRoot, castle.transform);
        CreateSceneBadge();
        CreatePauseHud();

        cam.aspect = 16f / 9f;
        string report = ValidateLayout(cam, pathCells, towerSlots, waypoints);
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, report);
        Debug.Log(report);

        if (report.Contains("VALIDATION FAILED"))
        {
            Debug.LogError("[Map4Builder] Layout validation failed. Scene was not saved.");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureSceneInBuildSettings(ScenePath);
        Debug.Log("[Map4Builder] Saved 'Assets/Scenes/Map 4.unity' (Mê Cung Rắn).");

        if (!Application.isBatchMode) return;

        SessionState.SetBool(SmokeFlag, true);
        SessionState.SetString(SmokeStart, EditorApplication.timeSinceStartup.ToString(CultureInfo.InvariantCulture));
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void ResumeSmokeTest()
    {
        if (!SessionState.GetBool(SmokeFlag, false)) return;
        EditorApplication.update += PollSmokeTest;
    }

    private static double playEnteredAt = -1;

    private static void PollSmokeTest()
    {
        if (!SessionState.GetBool(SmokeFlag, false))
        {
            EditorApplication.update -= PollSmokeTest;
            return;
        }

        double start = 0;
        double.TryParse(SessionState.GetString(SmokeStart, "0"), NumberStyles.Float, CultureInfo.InvariantCulture, out start);
        double sinceLaunch = EditorApplication.timeSinceStartup - start;

        if (!EditorApplication.isPlaying)
        {
            playEnteredAt = -1;
            if (sinceLaunch > 90)
                FinishSmoke(false, "Play mode did not start within 90 seconds.");
            return;
        }

        if (playEnteredAt < 0)
            playEnteredAt = EditorApplication.timeSinceStartup;
        double elapsed = EditorApplication.timeSinceStartup - playEnteredAt;
        if (elapsed < 3.5) return;

        var notes = new StringBuilder();
        bool ok = true;

        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        if (spawner == null || spawner.waves == null || spawner.waves.Length != 5)
        {
            ok = false;
            notes.AppendLine("WaveSpawner missing or does not have 5 waves.");
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                if (spawner.waves[i].enemyCount != 25)
                {
                    ok = false;
                    notes.AppendLine($"Wave {i + 1} count is {spawner.waves[i].enemyCount}, expected 25.");
                }
            }
            if (spawner.waves[4].enemyCount != 3)
            {
                ok = false;
                notes.AppendLine("Wave 5 should spawn 3 Boss Orcs.");
            }
            notes.AppendLine($"Wave index {spawner.currentWaveIndex}, in progress {spawner.isWaveInProgress}.");
        }

        int alive = 0;
        var enemies = Object.FindObjectsByType<Enemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var enemy in enemies)
        {
            if (enemy != null && enemy.gameObject.activeInHierarchy) alive++;
        }
        notes.AppendLine($"Active enemies after {elapsed:0.0}s: {alive}.");
        if (alive < 1)
        {
            ok = false;
            notes.AppendLine("No enemy spawned.");
        }

        int buildable = 0;
        int illegal = 0;
        var tiles = Object.FindObjectsByType<GridTile>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var tile in tiles)
        {
            if (tile == null || !tile.isBuildable) continue;
            buildable++;
            if (!IsSlot(tile.transform.position.x, tile.transform.position.y)) illegal++;
        }
        notes.AppendLine($"Buildable tiles: {buildable}, outside designed slots: {illegal}.");
        if (buildable < 8 || illegal > 0)
        {
            ok = false;
            notes.AppendLine("Tower slots do not match the snake-maze choke points.");
        }

        var gm = GameManager.Instance;
        if (gm == null || gm.currentBaseHealth != 15)
        {
            ok = false;
            notes.AppendLine("Castle HP is not the shared 15 HP starting value.");
        }
        else
        {
            notes.AppendLine("Castle HP 15/15 — early leaks have not reached the gate.");
        }

        FinishSmoke(ok, notes.ToString());
    }

    private static void FinishSmoke(bool ok, string notes)
    {
        EditorApplication.update -= PollSmokeTest;
        SessionState.EraseBool(SmokeFlag);
        string report = (ok ? "SMOKE PASSED" : "SMOKE FAILED") + "\n" + notes;
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.AppendAllText(ReportPath, "\n" + report);
        if (ok) Debug.Log("[Map4Builder] " + report);
        else Debug.LogError("[Map4Builder] " + report);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    private static Camera CreateCamera()
    {
        var camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = CameraPosition;
        var cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = CameraSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.20f, 0.38f, 0.16f, 1f);
        cam.aspect = 16f / 9f;
        camObj.AddComponent<AudioListener>();
        camObj.AddComponent<UniversalAdditionalCameraData>();
        return cam;
    }

    private static Light2D CreateGlobalLight()
    {
        var lightObj = new GameObject("Global Light 2D");
        var light2D = lightObj.AddComponent<Light2D>();
        light2D.lightType = Light2D.LightType.Global;
        light2D.intensity = 1f;
        light2D.color = Color.white;
        return light2D;
    }

    private static void CreateBackground(Material litMat)
    {
        var bgObj = new GameObject("Background");
        bgObj.transform.position = new Vector3(CameraPosition.x, CameraPosition.y, 0f);
        bgObj.transform.localScale = new Vector3(16f, 16f, 1f);
        var bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = LoadSubSprite("Assets/Sprites/Terrain/Tileset/Tilemap_color3.png", "Tilemap_color3_0");
        bgSr.sortingOrder = -5;
        if (litMat != null) bgSr.sharedMaterial = litMat;
    }

    /// <summary>
    /// Four east-west lanes joined at alternating ends, then a short exit into the castle.
    /// </summary>
    private static List<Vector2> BuildSnakePath()
    {
        var path = new List<Vector2>();
        AddHorizontal(path, -15.5f, -2.5f, 9.5f);
        path.Add(new Vector2(-2.5f, 8.5f));
        AddHorizontal(path, -15.5f, -2.5f, 7.5f);
        path.Add(new Vector2(-15.5f, 6.5f));
        AddHorizontal(path, -15.5f, -2.5f, 5.5f);
        path.Add(new Vector2(-2.5f, 4.5f));
        AddHorizontal(path, -2.5f, 0.5f, 3.5f);
        return path;
    }

    private static void AddHorizontal(List<Vector2> path, float fromX, float toX, float y)
    {
        float step = Mathf.Sign(toX - fromX);
        for (float x = fromX; step > 0 ? x <= toX + 0.01f : x >= toX - 0.01f; x += step)
        {
            path.Add(new Vector2(x, y));
        }
    }

    /// <summary>
    /// Open grass pockets between the lanes. Hairpins get a 2-tile battery; the straights get single slots.
    /// </summary>
    private static List<Vector2> BuildTowerSlots()
    {
        return new List<Vector2>
        {
            new Vector2(-12.5f, 8.5f), new Vector2(-9.5f, 8.5f), new Vector2(-7.5f, 8.5f),
            new Vector2(-4.5f, 8.5f), new Vector2(-3.5f, 8.5f),
            new Vector2(-14.5f, 6.5f), new Vector2(-13.5f, 6.5f),
            new Vector2(-10.5f, 6.5f), new Vector2(-7.5f, 6.5f), new Vector2(-4.5f, 6.5f),
            new Vector2(-13.5f, 4.5f), new Vector2(-10.5f, 4.5f), new Vector2(-7.5f, 4.5f),
            new Vector2(-4.5f, 4.5f), new Vector2(-3.5f, 4.5f)
        };
    }

    private static Transform CreateBridges(List<Vector2> pathCells)
    {
        var bridgesRoot = new GameObject("Bridges").transform;
        var bridgeH = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bridge_H.prefab");
        var bridgeV = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bridge_V.prefab");
        int h = 0;
        int v = 0;
        for (int i = 0; i < pathCells.Count; i++)
        {
            bool vertical = IsVerticalConnector(pathCells[i]);
            var prefab = vertical ? bridgeV : bridgeH;
            if (prefab == null) continue;
            var bridge = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bridgesRoot);
            bridge.name = vertical ? $"Bridge_V ({++v})" : $"Bridge_H ({++h})";
            bridge.transform.position = pathCells[i];
        }
        return bridgesRoot;
    }

    private static bool IsVerticalConnector(Vector2 cell)
    {
        return (Mathf.Abs(cell.x - (-2.5f)) < 0.01f && (Mathf.Abs(cell.y - 8.5f) < 0.01f || Mathf.Abs(cell.y - 4.5f) < 0.01f))
            || (Mathf.Abs(cell.x - (-15.5f)) < 0.01f && Mathf.Abs(cell.y - 6.5f) < 0.01f);
    }

    private static Transform[] CreateWaypoints()
    {
        var wpRoot = new GameObject("Waypoints").transform;
        var wpPositions = new[]
        {
            new Vector3(-15.5f, 9.8f, 0f),
            new Vector3(-2.5f, 9.8f, 0f),
            new Vector3(-2.5f, 7.8f, 0f),
            new Vector3(-15.5f, 7.8f, 0f),
            new Vector3(-15.5f, 5.8f, 0f),
            new Vector3(-2.5f, 5.8f, 0f),
            new Vector3(-2.5f, 3.8f, 0f),
            new Vector3(0.5f, 3.8f, 0f)
        };
        var wpTransforms = new Transform[wpPositions.Length];
        for (int i = 0; i < wpPositions.Length; i++)
        {
            var wp = new GameObject($"Waypoint ({i})");
            wp.transform.SetParent(wpRoot);
            wp.transform.position = wpPositions[i];
            wpTransforms[i] = wp.transform;
        }
        return wpTransforms;
    }

    private static void CreateWaveSpawner(Transform[] waypoints)
    {
        var spawnerObj = new GameObject("WaveSpawner");
        spawnerObj.AddComponent<EnemyObjectPool>();
        var ws = spawnerObj.AddComponent<WaveSpawner>();
        ws.waypoints = waypoints;
        ws.timeBetweenWaves = 7f;
        ws.waves = new[]
        {
            new WaveSpawner.WaveConfig { waveName = "Wave 1 - Đội Tiên Phong Rắn (Warriors)", enemyPrefab = LoadPrefab("Assets/Prefabs/Enemy1.prefab"), enemyCount = 25, spawnInterval = 1.15f },
            new WaveSpawner.WaveConfig { waveName = "Wave 2 - Cung Thủ Xuyên Mê Cung (Archers)", enemyPrefab = LoadPrefab("Assets/Prefabs/Enemy2.prefab"), enemyCount = 25, spawnInterval = 0.85f },
            new WaveSpawner.WaveConfig { waveName = "Wave 3 - Kỵ Sĩ Thiết Giáp (Lancers)", enemyPrefab = LoadPrefab("Assets/Prefabs/Enemy3.prefab"), enemyCount = 25, spawnInterval = 0.90f },
            new WaveSpawner.WaveConfig { waveName = "Wave 4 - Thầy Tu Hộ Vệ (Monks)", enemyPrefab = LoadPrefab("Assets/Prefabs/Enemy4.prefab"), enemyCount = 25, spawnInterval = 1.10f },
            new WaveSpawner.WaveConfig { waveName = "Wave 5 - TRÙM CUỐI (ĐẠI TƯỚNG ORC)", enemyPrefab = LoadPrefab("Assets/Prefabs/Boss_Orc_Map4.prefab"), enemyCount = 3, spawnInterval = 1.0f }
        };
    }

    private static GameObject CreateCastle(Material litMat)
    {
        var castleObj = new GameObject("MainCastle");
        castleObj.transform.position = CastlePosition;
        castleObj.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
        var castleSr = castleObj.AddComponent<SpriteRenderer>();
        castleSr.sprite = LoadSubSprite("Assets/Sprites/Buildings/Blue Buildings/Castle.png", "Castle_0");
        castleSr.sortingOrder = 4;
        if (litMat != null) castleSr.sharedMaterial = litMat;
        castleObj.AddComponent<CastleHealthBar>();
        return castleObj;
    }

    private static void CreateEnemyBase(Material litMat)
    {
        var enemyBaseObj = new GameObject("Enemy tower");
        enemyBaseObj.tag = "Bridge";
        enemyBaseObj.transform.position = EnemyBasePosition;
        enemyBaseObj.transform.localScale = new Vector3(0.50f, 0.50f, 1f);
        var enemyBaseSr = enemyBaseObj.AddComponent<SpriteRenderer>();
        enemyBaseSr.sprite = LoadSubSprite("Assets/Sprites/Buildings/Red Buildings/Monastery.png", "Monastery_0");
        enemyBaseSr.sortingOrder = 4;
        if (litMat != null) enemyBaseSr.sharedMaterial = litMat;
    }

    private static void CreateGameplaySystems(Light2D light2D)
    {
        var gmObj = new GameObject("GameManager");
        var gm = gmObj.AddComponent<GameManager>();
        gm.maxBaseHealth = 15;
        gm.currentBaseHealth = 15;

        var dncObj = new GameObject("DayNightCycle");
        var dnc = dncObj.AddComponent<DayNightCycle>();
        dnc.cycleDuration = 30f;
        dnc.dayRatio = 0.5f;
        dnc.maxLightIntensity = 1f;
        dnc.minLightIntensity = 0.2f;
        dnc.nightSpeedMultiplier = 1.3f;
        dnc.nightCastleDamage = 1;
        dnc.globalLight2D = light2D;

        var tpmObj = new GameObject("TowerPlacementManager");
        var tpm = tpmObj.AddComponent<TowerPlacementManager>();
        tpm.playerGold = 250;
        tpm.availableTowers = new List<Tower>();
        foreach (var tp in new[]
        {
            "Assets/Prefabs/Towers/Tower_Arrow.prefab",
            "Assets/Prefabs/Towers/Tower_Poison.prefab",
            "Assets/Prefabs/Towers/Tower_Fire.prefab",
            "Assets/Prefabs/Towers/Tower_Sniper.prefab"
        })
        {
            var go = LoadPrefab(tp);
            if (go != null && go.TryGetComponent<Tower>(out var tower)) tpm.availableTowers.Add(tower);
        }
        var ui = tpmObj.AddComponent<TowerPlacementUI>();
        ui.gameOverTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/End Game/GameOver.png");
        ui.winTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/End Game/YouWin.png");
        ui.playButtonTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/End Game/PlayButton.png");

        var audioObj = new GameObject("AudioManager");
        var am = audioObj.AddComponent<AudioManager>();
        var musicChild = new GameObject("Music source");
        musicChild.transform.SetParent(audioObj.transform);
        var musicSrc = musicChild.AddComponent<AudioSource>();
        musicSrc.loop = true;
        var sfxChild = new GameObject("SFX source");
        sfxChild.transform.SetParent(audioObj.transform);
        var sfxSrc = sfxChild.AddComponent<AudioSource>();
        am.AudioSource = musicSrc;
        am.sfxSource = sfxSrc;
        am.musicSounds = new[]
        {
            new Sound { name = "Theme", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/'Omega' by @ScottBuckley    Epic Progressive Music (No Copyright).mp3") }
        };
        am.sfxSounds = new[]
        {
            new Sound { name = "Die", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Die.wav") },
            new Sound { name = "Arrow", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/ARROW SOUND EFFECT - FREE22.wav") },
            new Sound { name = "Fire", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/FIREBALL_SOUND.wav") },
            new Sound { name = "Poision", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Poision.wav") },
            new Sound { name = "PlaceTower", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Placetower.wav") },
            new Sound { name = "GameOver", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Game Over sound effect.mp3") },
            new Sound { name = "SniperTower", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/ARROW SOUND EFFECT - FREE22.wav") },
            new Sound { name = "Win", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/WIN sound effect no copyright.mp3") },
            new Sound { name = "TowerDamage", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Placetower.wav") },
            new Sound { name = "Warning", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Alarm Sound Effect.mp3") }
        };
    }

    private static void CreateEnvironment(List<Vector2> pathCells, List<Vector2> towerSlots, Material litMat)
    {
        var envRoot = new GameObject("Environment").transform;
        var pathKeys = ToKeySet(pathCells);
        var slotKeys = ToKeySet(towerSlots);

        for (int xk = -33; xk <= 3; xk += 2)
        {
            for (int yk = 3; yk <= 23; yk += 2)
            {
                var key = new Vector2Int(xk, yk);
                if (pathKeys.Contains(key) || slotKeys.Contains(key)) continue;

                var pos = new Vector2(xk / 2f, yk / 2f);
                if (Vector2.Distance(pos, CastlePosition) < 0.7f) continue;
                if (Vector2.Distance(pos, EnemyBasePosition) < 0.55f) continue;

                bool linesTheRoad = IsFourAdjacent(pathKeys, key) || IsFourAdjacent(slotKeys, key);
                int variant = Mathf.Abs(xk * 13 + yk * 7);
                if (linesTheRoad)
                {
                    if ((variant & 1) == 0)
                        PlaceProp(envRoot, $"Obstacle_Rock_{xk}_{yk}", "Assets/Sprites/Terrain/Decorations/Rocks/Rock1.png", "Rock1_0", pos, 1.9f, 0, litMat);
                    else
                        PlaceProp(envRoot, $"Obstacle_Rock_{xk}_{yk}", "Assets/Sprites/Terrain/Decorations/Rocks/Rock2.png", "Rock2_0", pos, 1.2f, 0, litMat);
                }
                else if ((variant % 3) == 0)
                {
                    PlaceProp(envRoot, $"Obstacle_Tree_{xk}_{yk}", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree2.png", "Tree2_0", pos, 0.38f, 0, litMat);
                }
                else
                {
                    PlaceProp(envRoot, $"Obstacle_Tree_{xk}_{yk}", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree1.png", "Tree1_0", pos, 0.50f, 0, litMat);
                }
            }
        }

        PlaceProp(envRoot, "Deco_SkullSign", "Assets/Sprites/Tiny Swords (Update 010)/Deco/16.png", "16_0", new Vector2(-14.5f, 10.55f), 0.75f, 3, litMat);
        PlaceProp(envRoot, "Deco_RoadSign", "Assets/Sprites/Tiny Swords (Update 010)/Deco/17.png", "17_0", new Vector2(-1.5f, 2.55f), 0.75f, 3, litMat);
        PlaceProp(envRoot, "Deco_Mushroom_01", "Assets/Sprites/Tiny Swords (Update 010)/Deco/01.png", "01_0", new Vector2(-12.5f, 2.55f), 0.8f, 3, litMat);
        PlaceProp(envRoot, "Deco_Mushroom_02", "Assets/Sprites/Tiny Swords (Update 010)/Deco/01.png", "01_0", new Vector2(-6.5f, 10.5f), 0.75f, 3, litMat);
        PlaceProp(envRoot, "Deco_Bush_01", "Assets/Sprites/Tiny Swords (Update 010)/Deco/08.png", "08_0", new Vector2(-8.5f, 2.5f), 0.8f, 3, litMat);
        PlaceProp(envRoot, "Deco_Bush_02", "Assets/Sprites/Tiny Swords (Update 010)/Deco/07.png", "07_0", new Vector2(-4.5f, 10.5f), 0.8f, 3, litMat);
        PlaceProp(envRoot, "Deco_Pebble_01", "Assets/Sprites/Tiny Swords (Update 010)/Deco/05.png", "05_0", new Vector2(-9.5f, 2.5f), 0.8f, 3, litMat);
        PlaceProp(envRoot, "Deco_Stump_01", "Assets/Sprites/Terrain/Resources/Wood/Trees/Stump 1.png", "Stump 1_0", new Vector2(-11.5f, 10.5f), 0.8f, 3, litMat);
        PlaceProp(envRoot, "Deco_BlueHouse", "Assets/Sprites/Buildings/Blue Buildings/House1.png", "House1_0", new Vector2(0.95f, 5.55f), 0.42f, 3, litMat);
    }

    private static void CreateGrid(Transform bridgesRoot, Transform castle)
    {
        var gridPrefab = LoadPrefab("Assets/Prefabs/GridManager.prefab");
        if (gridPrefab == null) return;
        var gridObj = (GameObject)PrefabUtility.InstantiatePrefab(gridPrefab);
        gridObj.name = "GridManager";
        var grid = gridObj.GetComponent<GridManager>();
        if (grid == null) return;
        grid.bridgesParent = bridgesRoot;
        grid.castleTransform = castle;
        grid.UpdateTileBuildableStates();
    }

    private static void CreateSceneBadge()
    {
        var canvasObj = new GameObject("Canvas_SceneIdentifier", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var badgeObj = new GameObject("SceneIdBadge", typeof(Image));
        badgeObj.transform.SetParent(canvasObj.transform, false);
        var badgeImg = badgeObj.GetComponent<Image>();
        badgeImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Menu/panel.png");
        badgeImg.type = Image.Type.Sliced;
        badgeImg.pixelsPerUnitMultiplier = 0.35f;
        badgeImg.color = new Color(1f, 1f, 1f, 0.92f);
        badgeImg.raycastTarget = false;
        var badgeRt = badgeImg.rectTransform;
        badgeRt.anchorMin = Vector2.zero;
        badgeRt.anchorMax = Vector2.zero;
        badgeRt.pivot = Vector2.zero;
        badgeRt.anchoredPosition = new Vector2(18f, 16f);
        badgeRt.sizeDelta = new Vector2(460f, 62f);

        var labelObj = new GameObject("SceneIdLabel", typeof(Text), typeof(Shadow), typeof(Outline));
        labelObj.transform.SetParent(badgeObj.transform, false);
        var txt = labelObj.GetComponent<Text>();
        txt.text = "Group01_Map4_Project";
        txt.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Menu/VT323.ttf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 40;
        txt.color = new Color(1f, 0.84f, 0.35f, 1f);
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;
        var rt = txt.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 2f);
        rt.sizeDelta = new Vector2(-24f, -8f);
        var shadow = labelObj.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(2f, -2f);
        var outline = labelObj.GetComponent<Outline>();
        outline.effectColor = new Color(0.12f, 0.07f, 0.04f, 0.95f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static void CreatePauseHud()
    {
        var hudPrefab = LoadPrefab("Assets/Prefabs/UI/GameplayHUDCanvas.prefab");
        if (hudPrefab == null) return;

        var hudObj = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
        hudObj.name = "GameplayHUDCanvas";

        // Map 4 already has Canvas_SceneIdentifier. Drop the prefab badge so only Pause / Back / pause panel are added.
        var badge = hudObj.transform.Find("SceneIdBadge");
        if (badge != null)
            Object.DestroyImmediate(badge.gameObject);

        var overlay = hudObj.GetComponent<GameplayOverlayUI>();
        if (overlay != null)
            overlay.sceneIdLabel = null;
    }

    private static string ValidateLayout(Camera cam, List<Vector2> pathCells, List<Vector2> towerSlots, Transform[] waypoints)
    {
        var report = new StringBuilder();
        var failures = new List<string>();
        report.AppendLine("MAP 4 — MÊ CUNG RẮN VALIDATION");

        cam.aspect = 16f / 9f;
        var grid = Object.FindFirstObjectByType<GridManager>();
        if (grid == null)
        {
            failures.Add("GridManager missing.");
        }

        Physics2D.SyncTransforms();
        var bounds = grid != null ? grid.GetDynamicObstacleBounds() : new List<Bounds>();
        report.AppendLine($"Obstacle bounds: {bounds.Count}");
        report.AppendLine($"Path tiles: {pathCells.Count}");
        report.AppendLine($"Designed tower slots: {towerSlots.Count}");

        if (grid != null)
        {
            var tiles = grid.GetComponentsInChildren<GridTile>(true);
            int buildable = 0;
            foreach (var tile in tiles)
            {
                Vector3 pos = tile.transform.position;
                bool blocked = grid.IsPositionOverlappingObstacles(pos, bounds);
                bool inside = grid.IsTileFullyInsideCamera(pos);
                bool canBuild = !blocked && inside;
                bool slot = IsSlot(pos.x, pos.y);
                bool path = IsPath(pathCells, pos.x, pos.y);
                if (canBuild) buildable++;
                if (slot && !canBuild)
                    failures.Add($"Tower slot ({pos.x:0.0},{pos.y:0.0}) is blocked or off-camera.");
                if (canBuild && !slot)
                    failures.Add($"Unexpected buildable tile ({pos.x:0.0},{pos.y:0.0}).");
                if (path && canBuild)
                    failures.Add($"Path tile ({pos.x:0.0},{pos.y:0.0}) is buildable.");
            }
            report.AppendLine($"Buildable tiles inside 16:9: {buildable} (expected {towerSlots.Count}).");
            if (buildable != towerSlots.Count)
                failures.Add($"Buildable count {buildable} != {towerSlots.Count}.");
        }

        float length = 0f;
        float maxGap = 0f;
        Vector2 worst = Vector2.zero;
        int samples = 0;
        int inArrow = 0, inPoison = 0, inFire = 0;
        for (int i = 1; i < waypoints.Length; i++)
        {
            Vector2 a = waypoints[i - 1].position;
            Vector2 b = waypoints[i].position;
            float seg = Vector2.Distance(a, b);
            length += seg;
            int steps = Mathf.Max(1, Mathf.CeilToInt(seg / 0.25f));
            for (int s = 0; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
                float nearest = float.MaxValue;
                foreach (var slot in towerSlots)
                {
                    float d = Vector2.Distance(p, slot);
                    if (d < nearest) nearest = d;
                }
                samples++;
                if (nearest <= 4.5f) inArrow++;
                if (nearest <= 3.8f) inPoison++;
                if (nearest <= 3.2f) inFire++;
                if (nearest > maxGap)
                {
                    maxGap = nearest;
                    worst = p;
                }
            }
        }
        report.AppendLine($"Path length: {length:0.0} units.");
        report.AppendLine($"Farthest path point from a tower slot: {maxGap:0.00} at ({worst.x:0.0},{worst.y:0.0}).");
        report.AppendLine($"Coverage — Arrow 4.5: {Pct(inArrow, samples)}%, Poison 3.8: {Pct(inPoison, samples)}%, Fire 3.2: {Pct(inFire, samples)}%.");
        report.AppendLine($"Travel time — Warrior {length / 2.2f:0.0}s, Archer {length / 2.8f:0.0}s, Lancer {length / 2.3f:0.0}s, Monk {length / 1.4f:0.0}s, Boss {length / 0.85f:0.0}s.");
        if (maxGap > 4.5f)
            failures.Add($"A stretch of the snake is outside Arrow range ({maxGap:0.00} > 4.5).");
        if (waypoints.Length < 2)
            failures.Add("Waypoints are missing.");

        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        if (spawner == null || spawner.waves == null || spawner.waves.Length != 5)
        {
            failures.Add("WaveSpawner is not configured with 5 waves.");
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                report.AppendLine($"{spawner.waves[i].waveName}: x{spawner.waves[i].enemyCount} every {spawner.waves[i].spawnInterval:0.00}s.");
                if (spawner.waves[i].enemyCount != 25 || spawner.waves[i].enemyPrefab == null)
                    failures.Add($"Wave {i + 1} is not 25 valid enemies.");
            }
            report.AppendLine($"{spawner.waves[4].waveName}: x{spawner.waves[4].enemyCount}.");
            if (spawner.waves[4].enemyCount != 3 || spawner.waves[4].enemyPrefab == null)
                failures.Add("Wave 5 is not 3 Boss Orcs.");
            report.AppendLine($"Time between waves: {spawner.timeBetweenWaves:0.0}s. Starting gold 250, castle HP 15.");
        }

        if (failures.Count == 0)
        {
            report.AppendLine("VALIDATION PASSED");
        }
        else
        {
            report.AppendLine("VALIDATION FAILED");
            foreach (var failure in failures) report.AppendLine("- " + failure);
        }
        return report.ToString();
    }

    private static int Pct(int part, int whole)
    {
        if (whole <= 0) return 0;
        return Mathf.RoundToInt(part * 100f / whole);
    }

    private static bool IsPath(List<Vector2> path, float x, float y)
    {
        foreach (var cell in path)
        {
            if (Mathf.Abs(cell.x - x) < 0.2f && Mathf.Abs(cell.y - y) < 0.2f) return true;
        }
        return false;
    }

    private static bool IsSlot(float x, float y)
    {
        foreach (var slot in BuildTowerSlots())
        {
            if (Mathf.Abs(slot.x - x) < 0.2f && Mathf.Abs(slot.y - y) < 0.2f) return true;
        }
        return false;
    }

    private static HashSet<Vector2Int> ToKeySet(List<Vector2> cells)
    {
        var set = new HashSet<Vector2Int>();
        foreach (var cell in cells)
            set.Add(new Vector2Int(Mathf.RoundToInt(cell.x * 2f), Mathf.RoundToInt(cell.y * 2f)));
        return set;
    }

    private static bool IsFourAdjacent(HashSet<Vector2Int> set, Vector2Int key)
    {
        return set.Contains(key + new Vector2Int(2, 0))
            || set.Contains(key + new Vector2Int(-2, 0))
            || set.Contains(key + new Vector2Int(0, 2))
            || set.Contains(key + new Vector2Int(0, -2));
    }

    private static void PlaceProp(Transform parent, string name, string assetPath, string subSprite, Vector2 pos, float scale, int sortingOrder, Material litMat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSubSprite(assetPath, subSprite);
        sr.sortingOrder = sortingOrder;
        if (litMat != null) sr.sharedMaterial = litMat;
    }

    private static GameObject LoadPrefab(string path)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static Sprite LoadSubSprite(string path, string spriteName)
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (obj is Sprite s && s.name == spriteName) return s;
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void EnsureBridgeTagExists()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == "Bridge") return;
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = "Bridge";
        tagManager.ApplyModifiedProperties();
    }

    private static void EnsureSceneInBuildSettings(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == path))
        {
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
