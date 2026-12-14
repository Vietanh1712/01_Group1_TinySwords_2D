using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tao scene Introduction bang code, cung phong cach voi MenuBuilder (khong sua MenuBuilder).
public static class IntroBuilder
{
    const string ScenePath = "Assets/Scenes/Introduction.unity";
    const string Art = "Assets/Art/Menu/";
    static readonly Color Gold = new Color32(255, 214, 90, 255);
    static readonly Color Cream = new Color32(250, 240, 214, 255);
    static readonly Color Ink = new Color32(62, 40, 28, 255);

    static Font font;

    // Menu Tools: hoi truoc khi ghi de scene da co.
    [MenuItem("Tools/Tao Scene Introduction")]
    static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Ghi de?",
                "Scene Introduction da co. Ghi de?", "Ghi de", "Huy"))
            return;
        Build();
        EditorSceneManager.OpenScene(ScenePath);
    }

    // Goi tu dong lenh (batchmode): Unity -executeMethod IntroBuilder.BuildFromCommandLine
    public static void BuildFromCommandLine() => Build();

    // Dung toan bo scene, luu lai va them vao Build Profiles.
    static void Build()
    {
        font = AssetDatabase.LoadAssetAtPath<Font>(Art + "VT323.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Transform root = NewScene();
        var controller = new GameObject("IntroductionController").AddComponent<IntroductionController>();
        controller.loader = controller.gameObject.AddComponent<MenuSceneLoader>();

        Transform board = Box(root, "Board", "panel", 0, 0, 1500, 940);
        controller.titleText = Label(board, "TIÊU ĐỀ", 84, Gold, 0, 385, 1400, 110);

        Transform paper = Box(board, "Paper", "paper", 0, 25, 1380, 560);
        controller.bodyText = Label(paper, "Nội dung", 40, Ink, 0, 0, 1280, 520, false);
        controller.bodyText.alignment = TextAnchor.MiddleLeft;

        controller.pageText = Label(board, "1 / 3", 40, Cream, 0, -290, 300, 50);

        Button back = MakeButton(board, "TRƯỚC", "btn_wood", -470, -385, 360, 100, out _);
        Button skip = MakeButton(board, "BỎ QUA", "btn_red", 0, -385, 360, 100, out _);
        Button next = MakeButton(board, "TIẾP", "btn_green", 470, -385, 360, 100, out Text nextLabel);
        controller.backButton = back.gameObject;
        controller.nextLabel = nextLabel;

        UnityEventTools.AddPersistentListener(back.onClick, controller.Back);
        UnityEventTools.AddPersistentListener(skip.onClick, controller.Skip);
        UnityEventTools.AddPersistentListener(next.onClick, controller.Next);

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AddToBuildSettings();
        Debug.Log("Da tao xong scene Introduction.");
    }

    // Them Introduction ngay sau MainMenu trong Build Profiles (giu nguyen cac scene khac).
    static void AddToBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (list.Exists(s => s.path == ScenePath)) return;
        int menuIndex = list.FindIndex(s => s.path.EndsWith("/MainMenu.unity"));
        list.Insert(menuIndex + 1, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // Tao scene moi gom Camera, Canvas 1920x1080, hinh nen va EventSystem.
    static Transform NewScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Transform bg = Box(go.transform, "Background", "bg", 0, 0, 1920, 1080);
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;

        var es = new GameObject("EventSystem", typeof(EventSystem));
        var module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        es.AddComponent(module ?? typeof(StandaloneInputModule));
        return go.transform;
    }

    // Tao Image voi sprite trong Art/Menu (sprite != bg thi dung kieu Sliced).
    static Transform Box(Transform parent, string name, string sprite, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + sprite + ".png");
        if (sprite != "bg")
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.25f;
        }
        img.rectTransform.sizeDelta = new Vector2(w, h);
        img.rectTransform.anchoredPosition = new Vector2(x, y);
        return go.transform;
    }

    // Tao Text can giua, co the them bong do.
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

    // Tao nut co hinh va chu, tra ve Text de controller doi chu (TIEP / VAO TRAN).
    static Button MakeButton(Transform parent, string label, string sprite, float x, float y,
                             float w, float h, out Text text)
    {
        Transform box = Box(parent, "Button " + label, sprite, x, y, w, h);
        var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = new Color(0.92f, 0.92f, 0.92f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(0.92f, 0.92f, 0.92f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        button.colors = colors;
        text = Label(box, label, 56, Cream, 0, 4, w, h);
        return button;
    }
}
