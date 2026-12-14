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
    static readonly string[] Names = { "MainMenu", "LevelSelect", "AboutUs" };
    static readonly Color Gold = new Color32(255, 214, 90, 255);
    static readonly Color Cream = new Color32(250, 240, 214, 255);
    static readonly Color Ink = new Color32(62, 40, 28, 255);

    static Font font;

    [MenuItem("Tools/Tao Menu UI MOI")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (Array.Exists(Names, n => File.Exists(PathOf(n))) && !EditorUtility.DisplayDialog("Ghi de?",
                "Scene MainMenu / LevelSelect / AboutUs da co. Ghi de ca 3 scene?", "Ghi de", "Huy"))
            return;

        AssetDatabase.Refresh();
        foreach (var n in new[] { "bg", "btn_green", "btn_wood", "btn_red", "panel", "paper" }) ImportSprite(n);
        font = AssetDatabase.LoadAssetAtPath<Font>(Art + "VT323.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Directory.CreateDirectory(Scenes);

        BuildMainMenu();
        BuildLevelSelect();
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
        var banner = Box(root, "Banner", "panel", 0, 300, 900, 240);
        Label(banner, "TINY SWORDS", 140, Gold, 0, 25, 860, 150);
        Label(banner, "TOWER DEFENSE", 44, Cream, 0, -68, 860, 60);

        LoadButton(root, loader, "BẮT ĐẦU CHƠI", "btn_green", "LevelSelect", 0, 70, 560, 120);
        var guideButton = MakeButton(root, "HƯỚNG DẪN", "btn_wood", 0, -70, 560, 110);
        LoadButton(root, loader, "VỀ CHÚNG TÔI", "btn_wood", "AboutUs", 0, -200, 560, 110);
        var quit = MakeButton(root, "THOÁT GAME", "btn_red", 0, -330, 560, 110);
        UnityEventTools.AddPersistentListener(quit.onClick, loader.QuitGame);

        // Bang huong dan, mac dinh an
        var guide = Box(root, "GuidePanel", null, 0, 0, 4000, 3000);
        guide.GetComponent<Image>().color = new Color(0, 0, 0, 0.7f);
        var panel = Box(guide, "Panel", "panel", 0, 0, 1500, 940);
        Label(panel, "CẨM NANG CHIẾN THUẬT", 76, Gold, 0, 390, 1400, 100);
        var paper = Box(panel, "Paper", "paper", 0, 15, 1380, 610);
        var text = Label(paper,
            "1. BẢO VỆ NHÀ CHÍNH\n" +
            "Chặn quái tiếp cận Lâu Đài Xanh. Máu khởi đầu: 15 HP.\n\n" +
            "2. BỐN LOẠI THÁP\n" +
            "• Tháp Tên (50G): bắn nhanh, diệt quái cơ động\n" +
            "• Tháp Độc (75G): làm chậm 45%\n" +
            "• Tháp Lửa (100G): thiêu đốt, rút máu\n" +
            "• Tháp Sniper (300G): chuyên diệt quái trâu và Boss\n\n" +
            "3. NGÀY / ĐÊM VÀ BOSS\n" +
            "Ban đêm tầm nhìn giảm, quái nhanh hơn 30%.\n" +
            "Boss ở Wave 5 vào được nhà chính là thua ngay!\n\n" +
            "4. ĐIỀU KHIỂN\n" +
            "Chuột trái: chọn và xây tháp. Chuột phải: hủy. ESC: tạm dừng.",
            38, Ink, 0, 0, 1300, 580, false);
        text.alignment = TextAnchor.MiddleLeft;
        var close = MakeButton(panel, "ĐÃ HIỂU", "btn_green", 0, -385, 420, 100);
        UnityEventTools.AddBoolPersistentListener(guideButton.onClick, guide.gameObject.SetActive, true);
        UnityEventTools.AddBoolPersistentListener(close.onClick, guide.gameObject.SetActive, false);
        guide.gameObject.SetActive(false);
        Save("MainMenu");
    }

    static void BuildLevelSelect()
    {
        var loader = NewScene(out var root);
        var board = Box(root, "Board", "panel", 0, 0, 1720, 980);
        Label(board, "CHỌN BẢN ĐỒ CHIẾN TRƯỜNG", 84, Gold, 0, 400, 1600, 110);
        Card(board, loader, -540, "MAP 1", "Thung Lũng Xanh", "Thung lũng uốn lượn", 10, "Map 1");
        Card(board, loader, 0, "MAP 2", "Đường Ziczac", "Mê cung quanh co", 15, "Map 2");
        Card(board, loader, 540, "MAP 3", "Vòng Vây Pháo Đài", "Đường bao pháo đài", 20, "Map 3");
        LoadButton(board, loader, "QUAY LẠI", "btn_wood", "MainMenu", 0, -400, 380, 100);
        Save("LevelSelect");
    }

    static void Card(Transform parent, MenuSceneLoader loader, float x, string map, string title,
                     string terrain, int enemies, string scene)
    {
        var card = Box(parent, map, "paper", x, 0, 500, 660);
        Label(card, map, 80, Ink, 0, 250, 460, 90, false);
        Label(card, title, 48, new Color32(150, 60, 40, 255), 0, 165, 470, 60, false);
        Label(card, "Địa hình:\n" + terrain + "\n\nSố đợt: 5 (" + enemies + " quái/đợt)\n\nTrùm cuối:\nĐại Tướng Orc",
              38, Ink, 0, -35, 440, 320, false);
        LoadButton(card, loader, "VÀO TRẬN", "btn_green", scene, 0, -250, 420, 100);
    }

    static void BuildAboutUs()
    {
        var loader = NewScene(out var root);
        var board = Box(root, "Board", "panel", 0, 0, 1300, 940);
        Label(board, "VỀ CHÚNG TÔI", 90, Gold, 0, 375, 1200, 110);
        var paper = Box(board, "Paper", "paper", 0, 10, 1160, 580);
        Label(paper, "PRU213 - GROUP 1\n\nThành viên 1 - Vai trò\nThành viên 2 - Vai trò\n" +
                     "Thành viên 3 - Vai trò\nThành viên 4 - Vai trò", 52, Ink, 0, 0, 1080, 520, false);
        LoadButton(board, loader, "QUAY LẠI", "btn_wood", "MainMenu", 0, -375, 380, 100);
        Save("AboutUs");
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
        imp.spriteBorder = name == "bg" ? Vector4.zero : new Vector4(6, 6, 6, 6);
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
            if (sprite != "bg")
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