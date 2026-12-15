using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Bo ham dung UI chung cho IntroBuilder / SettingsBuilder, cung phong cach voi MenuBuilder
// (hinh trong Assets/Art/Menu, font VT323, Canvas 1920x1080).
public static class MenuUIKit
{
    public const string Art = "Assets/Art/Menu/";
    public static readonly Color Gold = new Color32(255, 214, 90, 255);
    public static readonly Color Cream = new Color32(250, 240, 214, 255);
    public static readonly Color Ink = new Color32(62, 40, 28, 255);

    static Font font;

    // Font VT323 cua menu (khong co thi dung font mac dinh).
    static Font Font
    {
        get
        {
            if (font == null) font = AssetDatabase.LoadAssetAtPath<Font>(Art + "VT323.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // Tao scene moi gom Camera, Canvas 1920x1080, hinh nen va EventSystem; tra ve Canvas.
    public static Transform NewScene()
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
    public static Transform Box(Transform parent, string name, string sprite, float x, float y, float w, float h)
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
    public static Text Label(Transform parent, string content, int size, Color color, float x, float y,
                             float w, float h, bool shadow = true)
    {
        var go = new GameObject("Text", typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = Font;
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

    // Tao nut co hinh va chu; tra ve Text de controller doi chu khi can.
    public static Button MakeButton(Transform parent, string label, string sprite, float x, float y,
                                    float w, float h, out Text text, int fontSize = 56)
    {
        Transform box = Box(parent, "Button " + label, sprite, x, y, w, h);
        var button = box.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = new Color(0.92f, 0.92f, 0.92f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(0.92f, 0.92f, 0.92f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        button.colors = colors;
        text = Label(box, label, fontSize, Cream, 0, 4, w, h);
        return button;
    }

    // Tao thanh truot 0..1: ranh toi (panel), phan da chon xanh (btn_green), num keo go (btn_wood).
    public static Slider MakeSlider(Transform parent, string name, float x, float y, float w, float h)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        var rootRect = (RectTransform)root.transform;
        rootRect.sizeDelta = new Vector2(w, h);
        rootRect.anchoredPosition = new Vector2(x, y);

        Transform track = Box(root.transform, "Track", "panel", 0, 0, w, h * 0.5f);
        Stretch(track, 0, 0.25f, 1, 0.75f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform)).transform;
        fillArea.SetParent(root.transform, false);
        Stretch(fillArea, 0, 0.25f, 1, 0.75f);
        Transform fill = Box(fillArea, "Fill", "btn_green", 0, 0, 0, 0);
        Stretch(fill, 0, 0, 1, 1);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).transform;
        handleArea.SetParent(root.transform, false);
        Stretch(handleArea, 0, 0, 1, 1);
        ((RectTransform)handleArea).offsetMin = new Vector2(h * 0.4f, 0);
        ((RectTransform)handleArea).offsetMax = new Vector2(-h * 0.4f, 0);
        Transform handle = Box(handleArea, "Handle", "btn_wood", 0, 0, h * 0.8f, 0);
        var handleRect = (RectTransform)handle;
        handleRect.anchorMin = new Vector2(0, 0);
        handleRect.anchorMax = new Vector2(0, 1);
        handleRect.sizeDelta = new Vector2(h * 0.8f, 0);

        var slider = root.AddComponent<Slider>();
        slider.fillRect = (RectTransform)fill;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.value = 1;
        return slider;
    }

    // Cang RectTransform theo anchor (ti le 0..1), khong le.
    static void Stretch(Transform t, float minX, float minY, float maxX, float maxY)
    {
        var r = (RectTransform)t;
        r.anchorMin = new Vector2(minX, minY);
        r.anchorMax = new Vector2(maxX, maxY);
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    // Luu scene dang mo vao duong dan.
    public static void SaveScene(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
    }

    // Them scene vao Build Profiles ngay sau scene afterName (khong co thi them cuoi), giu nguyen cac scene khac.
    public static void AddToBuildSettings(string path, string afterName)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (list.Exists(s => s.path == path)) return;
        int index = list.FindIndex(s => s.path.EndsWith("/" + afterName + ".unity"));
        list.Insert(index < 0 ? list.Count : index + 1, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
