using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Editor utility to rebuild or refresh Level 1 (Map 1 - Green Valley) in one click.
/// </summary>
public static class Map1Builder
{
    private const string ScenePath = "Assets/Scenes/Map 1.unity";

    [MenuItem("Tools/Rebuild Map 1 (Green Valley)")]
    public static void BuildMap1()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog(
                "Rebuild Map 1?",
                "Scene 'Map 1.unity' already exists. Rebuild it from scratch?",
                "Rebuild", "Cancel"))
        {
            return;
        }

        EnsureBridgeTagExists();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Main Camera (URP 2D, 16:9 viewport covering 19x11 grid)
        var camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(-7.5f, 6.7f, -10f);
        var cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.2f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.35f, 0.56f, 0.25f, 1f);
        camObj.AddComponent<AudioListener>();
        camObj.AddComponent<UniversalAdditionalCameraData>();

        // 2. Global Light 2D
        var lightObj = new GameObject("Global Light 2D");
        var light2D = lightObj.AddComponent<Light2D>();
        light2D.lightType = Light2D.LightType.Global;
        light2D.intensity = 1f;
        light2D.color = Color.white;

        // 3. Green Valley Grass Background
        var litMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        var bgObj = new GameObject("Background");
        bgObj.transform.position = new Vector3(-7.5f, 6.7f, 0f);
        bgObj.transform.localScale = new Vector3(16f, 16f, 1f);
        var bgSr = bgObj.AddComponent<SpriteRenderer>();
        bgSr.sprite = LoadSubSprite("Assets/Sprites/Terrain/Tileset/Tilemap_color1.png", "Tilemap_color1_0");
        bgSr.sortingOrder = -5;
        if (litMat != null) bgSr.sharedMaterial = litMat;

        // 4. Bridges (Smooth Winding Valley S-Curve)
        var bridgesRoot = new GameObject("Bridges").transform;
        var bridgeH = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bridge_H.prefab");
        var bridgeV = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bridge_V.prefab");

        var hCoords = new[]
        {
            new Vector2(-15.5f, 7.5f), new Vector2(-14.5f, 7.5f), new Vector2(-13.5f, 7.5f), new Vector2(-12.5f, 7.5f), new Vector2(-11.5f, 7.5f),
            new Vector2(-11.5f, 3.5f), new Vector2(-10.5f, 3.5f), new Vector2(-9.5f, 3.5f),  new Vector2(-8.5f, 3.5f),  new Vector2(-7.5f, 3.5f), new Vector2(-6.5f, 3.5f),
            new Vector2(-6.5f, 8.5f),  new Vector2(-5.5f, 8.5f),  new Vector2(-4.5f, 8.5f),  new Vector2(-3.5f, 8.5f),  new Vector2(-2.5f, 8.5f),
            new Vector2(-2.5f, 5.5f),  new Vector2(-1.5f, 5.5f),  new Vector2(-0.5f, 5.5f)
        };
        var vCoords = new[]
        {
            new Vector2(-11.5f, 7.0f), new Vector2(-11.5f, 6.0f), new Vector2(-11.5f, 5.0f), new Vector2(-11.5f, 4.0f),
            new Vector2(-6.5f, 4.0f),  new Vector2(-6.5f, 5.0f),  new Vector2(-6.5f, 6.0f),  new Vector2(-6.5f, 7.0f),  new Vector2(-6.5f, 8.0f),
            new Vector2(-2.5f, 8.0f),  new Vector2(-2.5f, 7.0f),  new Vector2(-2.5f, 6.0f)
        };

        for (int i = 0; i < hCoords.Length; i++)
        {
            if (bridgeH == null) break;
            var b = (GameObject)PrefabUtility.InstantiatePrefab(bridgeH, bridgesRoot);
            b.name = $"Bridge_H ({i + 1})";
            b.transform.position = hCoords[i];
        }
        for (int i = 0; i < vCoords.Length; i++)
        {
            if (bridgeV == null) break;
            var b = (GameObject)PrefabUtility.InstantiatePrefab(bridgeV, bridgesRoot);
            b.name = $"Bridge_V ({i + 1})";
            b.transform.position = vCoords[i];
        }

        // 5. Waypoints
        var wpRoot = new GameObject("Waypoints").transform;
        var wpPositions = new[]
        {
            new Vector3(-15.5f, 7.8f, 0f),
            new Vector3(-11.5f, 7.8f, 0f),
            new Vector3(-11.5f, 3.8f, 0f),
            new Vector3(-6.5f,  3.8f, 0f),
            new Vector3(-6.5f,  8.8f, 0f),
            new Vector3(-2.5f,  8.8f, 0f),
            new Vector3(-2.5f,  5.8f, 0f),
            new Vector3(-0.3f,  5.8f, 0f)
        };
        var wpTransforms = new Transform[wpPositions.Length];
        for (int i = 0; i < wpPositions.Length; i++)
        {
            var wp = new GameObject($"Waypoint ({i})");
            wp.transform.SetParent(wpRoot);
            wp.transform.position = wpPositions[i];
            wpTransforms[i] = wp.transform;
        }

        // 6. WaveSpawner (Map 1: 10 enemies/wave for Waves 1-4 + Boss Orc Wave 5)
        var spawnerObj = new GameObject("WaveSpawner");
        spawnerObj.AddComponent<EnemyObjectPool>();
        var ws = spawnerObj.AddComponent<WaveSpawner>();
        ws.waypoints = wpTransforms;
        ws.timeBetweenWaves = 8f;
        ws.waves = new[]
        {
            new WaveSpawner.WaveConfig { waveName = "Wave 1 - Đội Tiên Phong (Warriors)", enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy1.prefab"), enemyCount = 10, spawnInterval = 2.0f },
            new WaveSpawner.WaveConfig { waveName = "Wave 2 - Cung Thủ Tập Kích (Archers)", enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy2.prefab"), enemyCount = 10, spawnInterval = 1.6f },
            new WaveSpawner.WaveConfig { waveName = "Wave 3 - Kỵ Sĩ Thiết Giáp (Lancers)", enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy3.prefab"), enemyCount = 10, spawnInterval = 1.6f },
            new WaveSpawner.WaveConfig { waveName = "Wave 4 - Đội Thầy Tu Phòng Thủ (Monks)", enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy4.prefab"), enemyCount = 10, spawnInterval = 1.8f },
            new WaveSpawner.WaveConfig { waveName = "Wave 5 - TRÙM CUỐI (ĐẠI TƯỚNG ORC)", enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Boss_Orc.prefab"), enemyCount = 1, spawnInterval = 1.0f }
        };

        // 7. MainCastle (Blue Castle)
        var castleObj = new GameObject("MainCastle");
        castleObj.transform.position = new Vector3(0.4f, 6.2f, 0f);
        castleObj.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
        var castleSr = castleObj.AddComponent<SpriteRenderer>();
        castleSr.sprite = LoadSubSprite("Assets/Sprites/Buildings/Blue Buildings/Castle.png", "Castle_0");
        castleSr.sortingOrder = 2;
        if (litMat != null) castleSr.sharedMaterial = litMat;
        castleObj.AddComponent<CastleHealthBar>();

        // 8. Enemy Spawn Fortress (Red Monastery)
        var enemyBaseObj = new GameObject("Enemy tower");
        enemyBaseObj.tag = "Bridge";
        enemyBaseObj.transform.position = new Vector3(-15.5f, 8.85f, 0f);
        enemyBaseObj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
        var enemyBaseSr = enemyBaseObj.AddComponent<SpriteRenderer>();
        enemyBaseSr.sprite = LoadSubSprite("Assets/Sprites/Buildings/Red Buildings/Monastery.png", "Monastery_0");
        enemyBaseSr.sortingOrder = 2;
        if (litMat != null) enemyBaseSr.sharedMaterial = litMat;

        // 9. GameManager, DayNightCycle, TowerPlacementManager + UI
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
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(tp);
            if (go != null && go.TryGetComponent<Tower>(out var t)) tpm.availableTowers.Add(t);
        }
        var ui = tpmObj.AddComponent<TowerPlacementUI>();
        ui.gameOverTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/End Game/GameOver.png");
        ui.winTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/End Game/YouWin.png");
        ui.playButtonTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/End Game/PlayButton.png");

        // 10. AudioManager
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

        // 11. Green Valley Scenery
        var envRoot = new GameObject("Environment").transform;
        PlaceProp(envRoot, "Obstacle_Tree_NW1", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree1.png", "Tree1_0", new Vector2(-16.4f, 10.5f), 0.75f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_NW2", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree2.png", "Tree2_0", new Vector2(-13.5f, 10.6f), 0.75f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_N1",  "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree1.png", "Tree1_0", new Vector2(-9.5f, 10.7f), 0.72f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_NE1", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree2.png", "Tree2_0", new Vector2(-3.5f, 10.6f), 0.75f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_NE2", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree1.png", "Tree1_0", new Vector2(-0.8f, 10.5f), 0.75f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_BlueHouse","Assets/Sprites/Buildings/Blue Buildings/House1.png",    "House1_0", new Vector2(0.55f, 9.15f), 0.82f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_SW1", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree2.png", "Tree2_0", new Vector2(-16.2f, 2.6f), 0.78f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_SW2", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree1.png", "Tree1_0", new Vector2(-15.3f, 3.6f), 0.72f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_SW3", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree1.png", "Tree1_0", new Vector2(-14.4f, 2.3f), 0.75f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Rock_SW",  "Assets/Sprites/Terrain/Decorations/Rocks/Rock1.png",    "Rock1_0", new Vector2(-13.5f, 2.4f), 0.95f, 1, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_SE1", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree2.png", "Tree2_0", new Vector2(0.6f, 2.6f),   0.78f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_SE2", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree1.png", "Tree1_0", new Vector2(-0.5f, 2.4f),  0.72f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Tree_SE3", "Assets/Sprites/Terrain/Resources/Wood/Trees/Tree2.png", "Tree2_0", new Vector2(-1.5f, 2.3f),  0.70f, 2, litMat);
        PlaceProp(envRoot, "Obstacle_Rock_N",   "Assets/Sprites/Terrain/Decorations/Rocks/Rock2.png",    "Rock2_0", new Vector2(-8.5f, 9.6f),  0.95f, 1, litMat);
        PlaceProp(envRoot, "Deco_SkullSign",    "Assets/Sprites/Tiny Swords (Update 010)/Deco/16.png",   "16_0",    new Vector2(-14.3f, 8.55f),0.85f, 2, litMat);
        PlaceProp(envRoot, "Deco_RoadSign",     "Assets/Sprites/Tiny Swords (Update 010)/Deco/17.png",   "17_0",    new Vector2(-1.45f, 4.45f),0.85f, 2, litMat);
        PlaceProp(envRoot, "Deco_Bush_01",      "Assets/Sprites/Tiny Swords (Update 010)/Deco/08.png",   "08_0",    new Vector2(-14.2f, 5.5f), 0.85f, 0, litMat);
        PlaceProp(envRoot, "Deco_Bush_02",      "Assets/Sprites/Tiny Swords (Update 010)/Deco/07.png",   "07_0",    new Vector2(-12.6f, 9.4f), 0.85f, 0, litMat);
        PlaceProp(envRoot, "Deco_Bush_03",      "Assets/Sprites/Tiny Swords (Update 010)/Deco/09.png",   "09_0",    new Vector2(-9.4f, 2.2f),  0.85f, 0, litMat);
        PlaceProp(envRoot, "Deco_Bush_04",      "Assets/Sprites/Tiny Swords (Update 010)/Deco/07.png",   "07_0",    new Vector2(-4.4f, 2.4f),  0.85f, 0, litMat);
        PlaceProp(envRoot, "Deco_Bush_05",      "Assets/Sprites/Tiny Swords (Update 010)/Deco/08.png",   "08_0",    new Vector2(-1.2f, 8.2f),  0.80f, 0, litMat);
        PlaceProp(envRoot, "Deco_Stump_01",     "Assets/Sprites/Terrain/Resources/Wood/Trees/Stump 1.png","Stump 1_0", new Vector2(-15.4f, 5.1f), 0.85f, 0, litMat);
        PlaceProp(envRoot, "Deco_Mushroom_01",  "Assets/Sprites/Tiny Swords (Update 010)/Deco/01.png",   "01_0",    new Vector2(-13.8f, 4.2f), 0.85f, 0, litMat);
        PlaceProp(envRoot, "Deco_Mushroom_02",  "Assets/Sprites/Tiny Swords (Update 010)/Deco/01.png",   "01_0",    new Vector2(-8.4f, 6.5f),  0.80f, 0, litMat);
        PlaceProp(envRoot, "Deco_Mushroom_03",  "Assets/Sprites/Tiny Swords (Update 010)/Deco/01.png",   "01_0",    new Vector2(-4.2f, 6.4f),  0.80f, 0, litMat);
        PlaceProp(envRoot, "Deco_Pebble_01",    "Assets/Sprites/Tiny Swords (Update 010)/Deco/05.png",   "05_0",    new Vector2(-10.2f, 8.6f), 0.85f, 0, litMat);
        PlaceProp(envRoot, "Deco_Pebble_02",    "Assets/Sprites/Tiny Swords (Update 010)/Deco/06.png",   "06_0",    new Vector2(-5.2f, 4.4f),  0.85f, 0, litMat);

        // 12. GridManager (instantiated after obstacles so GenerateGrid detects all obstacles)
        var gridPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GridManager.prefab");
        if (gridPrefab != null)
        {
            var gridObj = (GameObject)PrefabUtility.InstantiatePrefab(gridPrefab);
            gridObj.name = "GridManager";
            var gmComp = gridObj.GetComponent<GridManager>();
            if (gmComp != null)
            {
                gmComp.bridgesParent = bridgesRoot;
                gmComp.castleTransform = castleObj.transform;
                gmComp.UpdateTileBuildableStates();
            }
        }

        // 13. Mandatory Canvas Scene Identifier Overlay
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
        badgeRt.sizeDelta = new Vector2(410f, 62f);

        var labelObj = new GameObject("SceneIdLabel", typeof(Text), typeof(Shadow), typeof(Outline));
        labelObj.transform.SetParent(badgeObj.transform, false);
        var txt = labelObj.GetComponent<Text>();
        txt.text = "Group01_Map1_Project";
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

        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureSceneInBuildSettings(ScenePath);
        Debug.Log("[Map1Builder] Rebuilt 'Assets/Scenes/Map 1.unity' (Green Valley) successfully!");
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
