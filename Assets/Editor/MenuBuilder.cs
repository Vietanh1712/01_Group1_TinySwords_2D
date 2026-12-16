using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class MenuBuilder
{
    const string Scenes = "Assets/Scenes";
    const string Art = "Assets/Art/Menu/";
    static readonly string[] Names = { "MainMenu", "LevelSelect", "Introduction", "Settings", "AboutUs" };
    static readonly Color Gold = new Color32(255, 214, 90, 255);
    static readonly Color Cream = new Color32(250, 240, 214, 255);
    static readonly Color Ink = new Color32(62, 40, 28, 255);

    static Font font;

    [MenuItem("Tools/Tao Menu UI V7")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (Array.Exists(Names, n => File.Exists(PathOf(n))) && !EditorUtility.DisplayDialog("Overwrite?",
                "Some menu scenes already exist. Overwrite all 5 scenes?", "Overwrite", "Cancel"))
            return;

        AssetDatabase.Refresh();
        foreach (var n in new[] { "bg", "btn_green", "btn_wood", "btn_red", "panel", "paper",
                "ui_title", "ui_btn_blue", "ui_btn_intro", "ui_btn_settings", "ui_btn_about", "ui_btn_red" }) ImportSprite(n);
        font = AssetDatabase.LoadAssetAtPath<Font>(Art + "VT323.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Directory.CreateDirectory(Scenes);

        BuildMainMenu();
        BuildLevelSelect();
        BuildIntroduction();
        BuildSettings();
        BuildAboutUs();

        var list = new List<EditorBuildSettingsScene>();
        foreach (var n in Names) list.Add(new EditorBuildSettingsScene(PathOf(n), true));
        foreach (var s in EditorBuildSettings.scenes)
            if (!list.Exists(x => x.path == s.path)) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();

        EditorSceneManager.OpenScene(PathOf("MainMenu"));
        Debug.Log("Da tao xong 3 scene menu.");
    }

    static void BuildMainMenu()
    {
        var loader = NewScene(out var root);
        var title = Box(root, "Title", "ui_title", 0, 352, 880, 336);
        var t = Label(title, "TINY SWORDS", 124, Gold, 0, 28, 760, 130);
        t.gameObject.AddComponent<Outline>().effectColor = new Color32(40, 22, 20, 255);
        Label(title, "TOWER DEFENSE", 46, Ink, 0, -76, 360, 60, false);

        IconButton(root, loader, "START GAME", "ui_btn_blue", "LevelSelect", 0, 95, 588, 109);
        IconButton(root, loader, "INTRODUCTION", "ui_btn_intro", "Introduction", 0, -15, 560, 104);
        IconButton(root, loader, "SETTINGS", "ui_btn_settings", "Settings", 0, -122, 560, 104);
        IconButton(root, loader, "ABOUT US", "ui_btn_about", "AboutUs", 0, -229, 560, 104);
        var quit = IconButton(root, loader, "QUIT GAME", "ui_btn_red", null, 0, -336, 560, 104);
        UnityEventTools.AddPersistentListener(quit.onClick, loader.QuitGame);
        Watermark(root, "MainMenu");
        Save("MainMenu");
    }

    // Nut co icon ve san trong hinh: chu dich sang phai de tranh icon
    static Button IconButton(Transform parent, MenuSceneLoader loader, string label, string sprite,
                             string scene, float x, float y, float w, float h)
    {
        var box = Box(parent, "Button " + label, sprite, x, y, w, h);
        var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.92f, 0.75f);
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        button.colors = colors;
        var text = Label(box, label, 58, Cream, 38, 4, w - 140, h);
        text.gameObject.AddComponent<Outline>().effectColor = new Color32(30, 18, 20, 255);
        if (scene != null) UnityEventTools.AddStringPersistentListener(button.onClick, loader.LoadScene, scene);
        return button;
    }

    static void BuildLevelSelect()
    {
        var loader = NewScene(out var root);
        var board = Box(root, "Board", "panel", 0, 0, 1840, 980);
        Label(board, "SELECT YOUR BATTLEFIELD", 84, Gold, 0, 400, 1700, 110);
        // Ten, dia hinh, do kho (1-5). Map 4 va Map 5: sua lai cho khop voi map that cua nhom.
        string[,] maps =
        {
            { "Green Valley", "Winding valley" },
            { "Zigzag Path", "Twisting maze" },
            { "Fortress Siege", "Perimeter road" },
            { "Dark Forest", "Dense woodland" },
            { "Final Stronghold", "Fortified citadel" },
        };
        for (int i = 0; i < 5; i++)
            Card(board, loader, -700 + i * 350, "MAP " + (i + 1), maps[i, 0], maps[i, 1], i + 1, "Map " + (i + 1));
        LoadButton(board, loader, "BACK", "btn_wood", "MainMenu", 0, -400, 380, 100);
        Watermark(root, "LevelSelect");
        Save("LevelSelect");
    }

    static void Card(Transform parent, MenuSceneLoader loader, float x, string map, string title,
                     string terrain, int difficulty, string scene)
    {
        var card = Box(parent, map, "paper", x, 0, 330, 660);
        Label(card, map, 72, Ink, 0, 250, 300, 80, false);
        Label(card, title, 42, new Color32(150, 60, 40, 255), 0, 170, 310, 60, false);
        Label(card, "Terrain:\n" + terrain + "\n\nDifficulty: " + difficulty + "/5\n\nWaves: 5\nBoss: Orc Warlord",
              36, Ink, 0, -35, 300, 320, false);
        LoadButton(card, loader, "BATTLE", "btn_green", scene, 0, -250, 280, 100);
    }

    static void BuildIntroduction()
    {
        var loader = NewScene(out var root);
        var board = Box(root, "Board", "panel", 0, 0, 1780, 980);
        Label(board, "INTRODUCTION", 84, Gold, 0, 410, 1600, 100);

        Section(board, -430, 180, "STORY",
            "The Blue Kingdom is the last stronghold against\n" +
            "the Red Legion and the Orc Warlord. As Royal\n" +
            "Commander, build towers, manage your gold and\n" +
            "survive 5 waves to protect the Castle.");
        Section(board, 430, 180, "HOW TO PLAY",
            "Start with 250 gold. The Castle has 15 HP.\n" +
            "Pick a tower on the HUD, then left-click a green\n" +
            "tile to build. Right-click: cancel. ESC: pause.\n" +
            "At night, enemies move 30% faster.");
        Section(board, -430, -160, "TOWERS AND ENEMIES",
            "Arrow 50G | Poison 75G, slows 45%\n" +
            "Fire 100G, burns | Sniper 300G, boss killer\n" +
            "Enemies: Warrior, Archer, Lancer, Monk\n" +
            "Wave 5: Boss Orc. If it reaches you, you lose!");
        Section(board, 430, -160, "SCORING",
            "Defeated enemies give gold and score (Boss 500G).\n" +
            "Final score counts: enemies defeated, boss bonus,\n" +
            "remaining Castle HP and leftover gold.\n" +
            "Clear all 5 waves to win.");

        LoadButton(board, loader, "BACK", "btn_wood", "MainMenu", 0, -405, 380, 100);
        Watermark(root, "Introduction");
        Save("Introduction");
    }

    static void Section(Transform parent, float x, float y, string title, string body)
    {
        var paper = Box(parent, title, "paper", x, y, 840, 320);
        Label(paper, title, 52, new Color32(150, 60, 40, 255), 0, 105, 780, 60, false);
        Label(paper, body, 38, Ink, 0, -35, 800, 210, false);
    }

    static void BuildSettings()
    {
        var loader = NewScene(out var root);
        var board = Box(root, "Board", "panel", 0, 0, 1300, 940);
        Label(board, "SETTINGS", 90, Gold, 0, 375, 1200, 110);
        var paper = Box(board, "Paper", "paper", 0, 5, 1160, 600);

        var settings = new GameObject("Settings").AddComponent<MenuSettings>();
        settings.musicSlider = MakeSlider(paper, "Music", 200, 0f);
        settings.sfxSlider = MakeSlider(paper, "Sound effects", 70, 0f);
        settings.brightnessSlider = MakeSlider(paper, "Brightness", -60, 0.4f);
        settings.fullscreenToggle = MakeToggle(paper, "Fullscreen", -190);
        UnityEventTools.AddPersistentListener(settings.musicSlider.onValueChanged, settings.SetMusic);
        UnityEventTools.AddPersistentListener(settings.sfxSlider.onValueChanged, settings.SetSfx);
        UnityEventTools.AddPersistentListener(settings.brightnessSlider.onValueChanged, settings.SetBrightness);
        UnityEventTools.AddPersistentListener(settings.fullscreenToggle.onValueChanged, settings.SetFullscreen);

        LoadButton(board, loader, "BACK", "btn_wood", "MainMenu", 0, -385, 380, 100);
        Watermark(root, "Settings");
        Save("Settings");
    }

    static Slider MakeSlider(Transform parent, string label, float y, float min)
    {
        Label(parent, label, 56, Ink, -330, y, 380, 70, false);
        var bar = Box(parent, "Slider " + label, "panel", 190, y, 600, 48);
        var slider = bar.gameObject.AddComponent<Slider>();

        var fillArea = Area(bar, "Fill Area", 12);
        var fill = Box(fillArea, "Fill", null, 0, 0, 0, 0).GetComponent<Image>();
        fill.color = new Color32(90, 180, 90, 255);
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

        var handleArea = Area(bar, "Handle Area", 20);
        var handle = Box(handleArea, "Handle", "btn_wood", 0, 0, 44, 0).GetComponent<Image>();
        handle.rectTransform.sizeDelta = new Vector2(44, 30);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = min;
        slider.maxValue = 1f;
        slider.value = 1f;
        return slider;
    }

    static Transform Area(Transform parent, string name, float padding)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(padding, 10);
        r.offsetMax = new Vector2(-padding, -10);
        return r;
    }

    static Toggle MakeToggle(Transform parent, string label, float y)
    {
        Label(parent, label, 56, Ink, -260, y, 520, 70, false);
        var box = Box(parent, "Toggle " + label, "panel", -70 + 140, y, 80, 80);
        var toggle = box.gameObject.AddComponent<Toggle>();
        var check = Box(box, "Check", "btn_green", 0, 0, 48, 48).GetComponent<Image>();
        toggle.targetGraphic = box.GetComponent<Image>();
        toggle.graphic = check;
        toggle.isOn = true;
        return toggle;
    }

    static void BuildAboutUs()
    {
        var loader = NewScene(out var root);
        var board = Box(root, "Board", "panel", 0, 0, 1720, 960);
        Label(board, "ABOUT US - GROUP 01", 84, Gold, 0, 385, 1600, 110);
        var paper = Box(board, "Paper", "paper", 0, 5, 1600, 620);

        string[][] rows =
        {
            new[] { "No.", "Student ID", "Full name", "Role in game" },
            new[] { "1", "HE180927", "Trịnh Việt Anh", "Leader - Map 1" },
            new[] { "2", "HE194698", "Đặng Thanh Phong", "Map 2" },
            new[] { "3", "HE176117", "Đàm Tuấn Anh", "Map 3" },
            new[] { "4", "HE160189", "Đỗ Xuân Trường Đức", "Intro, Settings, Result" },
            new[] { "5", "HE160302", "Phạm Văn Cầu", "Map 4" },
            new[] { "6", "HE161180", "Phạm Việt Hưng", "Map 5" },
            new[] { "7", "HE194966", "Lương Thiên Ngân", "Menu, Level Select, About Us" },
        };
        float[] x = { -710, -545, -205, 385 };
        float[] w = { 110, 220, 460, 700 };
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < 4; c++)
                Label(paper, rows[r][c], r == 0 ? 50 : 46,
                      r == 0 ? (Color)new Color32(150, 60, 40, 255) : Ink,
                      x[c], 252 - r * 72, w[c], 70, false);

        LoadButton(board, loader, "BACK", "btn_wood", "MainMenu", 0, -390, 380, 100);
        Watermark(root, "AboutUs");
        Save("AboutUs");
    }

    // Nhan bat buoc o goc trai duoi co khung go dong bo voi GameplayHUDCanvas: Group01_[SceneName]_Project
    static void Watermark(Transform root, string scene)
    {
        string content = "Group01_" + scene + "_Project";
        float width = Mathf.Max(410f, content.Length * 18.5f + 40f);
        var badge = Box(root, "SceneIdBadge", "panel", 0, 0, width, 62);
        var badgeImg = badge.GetComponent<Image>();
        badgeImg.pixelsPerUnitMultiplier = 0.35f;
        badgeImg.color = new Color(1f, 1f, 1f, 0.92f);
        badgeImg.raycastTarget = false;
        var br = badgeImg.rectTransform;
        br.anchorMin = br.anchorMax = br.pivot = Vector2.zero;
        br.anchoredPosition = new Vector2(18, 16);

        var text = Label(badge, content, 40, Gold, 0, 2, 0, 0, true);
        text.name = "SceneIdLabel";
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        var r = text.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0, 2);
        r.sizeDelta = new Vector2(-24, -8);
        var ol = text.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.12f, 0.07f, 0.04f, 0.95f);
        ol.effectDistance = new Vector2(1.5f, -1.5f);
    }

    static string PathOf(string name) => Scenes + "/" + name + ".unity";

    static void Save(string name) =>
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), PathOf(name));

    static void ImportSprite(string name)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
        if (imp == null) throw new FileNotFoundException("Thieu hinh: " + Art + name + ".png");
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.spritePixelsPerUnit = 100;
        imp.spriteBorder = (name == "bg" || name.StartsWith("ui_")) ? Vector4.zero : new Vector4(6, 6, 6, 6);
        imp.SaveAndReimport();
    }

    static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

    static MenuSceneLoader NewScene(out Transform root)
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root = go.transform;

        var bg = Box(root, "Background", "bg", 0, 0, 1920, 1080);
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;

        var es = new GameObject("EventSystem", typeof(EventSystem));
        var module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        es.AddComponent(module ?? typeof(StandaloneInputModule));
        return new GameObject("SceneLoader").AddComponent<MenuSceneLoader>();
    }

    static Transform Box(Transform parent, string name, string sprite, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        if (sprite != null)
        {
            img.sprite = Load(sprite);
            if (sprite != "bg" && !sprite.StartsWith("ui_"))
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.25f; // phong to vien pixel 4 lan
            }
        }
        var r = img.rectTransform;
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
        return go.transform;
    }

    static Text Label(Transform parent, string content, int size, Color color, float x, float y,
                      float w, float h, bool shadow = true)
    {
        var go = new GameObject("Text", typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(w, h);
        t.rectTransform.anchoredPosition = new Vector2(x, y);
        if (shadow) go.AddComponent<Shadow>().effectDistance = new Vector2(4, -4);
        return t;
    }

    static Button MakeButton(Transform parent, string label, string sprite, float x, float y, float w, float h)
    {
        var box = Box(parent, "Button " + label, sprite, x, y, w, h);
        var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = new Color(0.92f, 0.92f, 0.92f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(0.92f, 0.92f, 0.92f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        button.colors = colors;
        Label(box, label, 60, Cream, 0, 4, w, h);
        return button;
    }

    static void LoadButton(Transform parent, MenuSceneLoader loader, string label, string sprite, string scene,
                           float x, float y, float w, float h)
    {
        var b = MakeButton(parent, label, sprite, x, y, w, h);
        UnityEventTools.AddStringPersistentListener(b.onClick, loader.LoadScene, scene);
    }
}
