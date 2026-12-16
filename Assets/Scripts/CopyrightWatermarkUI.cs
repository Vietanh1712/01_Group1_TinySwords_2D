using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum WatermarkCorner
{
    BottomRight,
    BottomLeft,
    TopRight,
    TopLeft
}

/// <summary>
/// Renders a non-intrusive Unity UI Canvas copyright watermark badge
/// in both Edit Mode and Play Mode without blocking gameplay input.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
public class CopyrightWatermarkUI : MonoBehaviour
{
    private const string BadgeName = "CopyrightBadge";
    private const string AccentName = "AccentBar";
    private const string LabelName = "CopyrightLabel";

    [Header("Copyright Content")]
    [SerializeField] private string copyrightText = "Group 1_Level 2_TinySwords_2D";

    [Header("Layout & Position")]
    [SerializeField] private WatermarkCorner corner = WatermarkCorner.BottomRight;
    [SerializeField] private Vector2 margin = new Vector2(18f, 14f);
    [SerializeField, Range(10, 32)] private int fontSize = 16;
    [SerializeField] private FontStyle fontStyle = FontStyle.Bold;
    [SerializeField] private int sortingOrder = 100;

    [Header("Theme Colors")]
    [SerializeField] private Color backgroundColor = new Color(0.07f, 0.09f, 0.14f, 0.80f);
    [SerializeField] private Color borderColor = new Color(0.95f, 0.78f, 0.28f, 0.90f);
    [SerializeField] private Color textColor = new Color(0.98f, 0.95f, 0.86f, 0.96f);

    [Header("Persistence")]
    [SerializeField] private bool persistAcrossScenes = false;

    private Canvas cachedCanvas;
    private CanvasScaler cachedScaler;
    private RectTransform badgeRect;
    private Image badgeBackground;
    private Outline badgeOutline;
    private Image accentImage;
    private Text labelText;

    private void Awake()
    {
        if (Application.isPlaying && persistAcrossScenes)
        {
            DontDestroyOnLoad(gameObject);
        }

        EnsureHierarchy();
        ApplySettings();
    }

    private void OnEnable()
    {
        EnsureHierarchy();
        ApplySettings();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        EditorApplication.delayCall += OnDelayedValidate;
    }

    private void OnDelayedValidate()
    {
        EditorApplication.delayCall -= OnDelayedValidate;
        if (this == null) return;

        EnsureHierarchy();
        ApplySettings();
    }
#endif

    private void EnsureHierarchy()
    {
        cachedCanvas = GetComponent<Canvas>();
        cachedScaler = GetComponent<CanvasScaler>();

        Transform badgeTransform = transform.Find(BadgeName);
        if (badgeTransform == null)
        {
            GameObject badgeObj = new GameObject(
                BadgeName,
                typeof(RectTransform),
                typeof(Image),
                typeof(Outline),
                typeof(Shadow),
                typeof(HorizontalLayoutGroup),
                typeof(ContentSizeFitter));
            badgeObj.transform.SetParent(transform, false);
            badgeTransform = badgeObj.transform;
        }

        badgeRect = badgeTransform as RectTransform;
        badgeBackground = badgeTransform.GetComponent<Image>();
        badgeOutline = badgeTransform.GetComponent<Outline>();

        HorizontalLayoutGroup layout = badgeTransform.GetComponent<HorizontalLayoutGroup>();
        if (layout == null) layout = badgeTransform.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(12, 14, 7, 7);
        layout.spacing = 9f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = badgeTransform.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = badgeTransform.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Shadow badgeShadow = badgeTransform.GetComponent<Shadow>();
        if (badgeShadow != null)
        {
            badgeShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            badgeShadow.effectDistance = new Vector2(2f, -2f);
        }

        Transform accentTransform = badgeTransform.Find(AccentName);
        if (accentTransform == null)
        {
            GameObject accentObj = new GameObject(
                AccentName,
                typeof(RectTransform),
                typeof(Image),
                typeof(LayoutElement));
            accentObj.transform.SetParent(badgeTransform, false);
            accentTransform = accentObj.transform;
        }

        accentImage = accentTransform.GetComponent<Image>();
        LayoutElement accentLayout = accentTransform.GetComponent<LayoutElement>();
        if (accentLayout == null) accentLayout = accentTransform.gameObject.AddComponent<LayoutElement>();
        accentLayout.preferredWidth = 4f;
        accentLayout.preferredHeight = 18f;
        accentLayout.flexibleHeight = 1f;

        Transform labelTransform = badgeTransform.Find(LabelName);
        if (labelTransform == null)
        {
            GameObject labelObj = new GameObject(
                LabelName,
                typeof(RectTransform),
                typeof(Text),
                typeof(Shadow));
            labelObj.transform.SetParent(badgeTransform, false);
            labelTransform = labelObj.transform;
        }

        labelText = labelTransform.GetComponent<Text>();
        Shadow textShadow = labelTransform.GetComponent<Shadow>();
        if (textShadow != null)
        {
            textShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            textShadow.effectDistance = new Vector2(1f, -1f);
        }
    }

    private void ApplySettings()
    {
        if (cachedCanvas != null)
        {
            cachedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            cachedCanvas.sortingOrder = sortingOrder;
            cachedCanvas.pixelPerfect = true;
        }

        if (cachedScaler != null)
        {
            cachedScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cachedScaler.referenceResolution = new Vector2(1920f, 1080f);
            cachedScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cachedScaler.matchWidthOrHeight = 0.5f;
        }

        if (badgeRect != null)
        {
            Vector2 anchor = GetAnchorForCorner(corner);
            badgeRect.anchorMin = anchor;
            badgeRect.anchorMax = anchor;
            badgeRect.pivot = anchor;

            float x = anchor.x > 0.5f ? -margin.x : margin.x;
            float y = anchor.y > 0.5f ? -margin.y : margin.y;
            badgeRect.anchoredPosition = new Vector2(x, y);
        }

        if (badgeBackground != null)
        {
            badgeBackground.color = backgroundColor;
            badgeBackground.raycastTarget = false;
        }

        if (badgeOutline != null)
        {
            badgeOutline.effectColor = new Color(borderColor.r, borderColor.g, borderColor.b, borderColor.a * 0.65f);
            badgeOutline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        if (accentImage != null)
        {
            accentImage.color = borderColor;
            accentImage.raycastTarget = false;
        }

        if (labelText != null)
        {
            if (labelText.font == null)
            {
                labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            labelText.text = copyrightText;
            labelText.fontSize = fontSize;
            labelText.fontStyle = fontStyle;
            labelText.color = textColor;
            labelText.alignment = TextAnchor.MiddleLeft;
            labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            labelText.verticalOverflow = VerticalWrapMode.Overflow;
            labelText.raycastTarget = false;
        }
    }

    private static Vector2 GetAnchorForCorner(WatermarkCorner targetCorner)
    {
        switch (targetCorner)
        {
            case WatermarkCorner.BottomLeft:
                return new Vector2(0f, 0f);
            case WatermarkCorner.TopRight:
                return new Vector2(1f, 1f);
            case WatermarkCorner.TopLeft:
                return new Vector2(0f, 1f);
            case WatermarkCorner.BottomRight:
            default:
                return new Vector2(1f, 0f);
        }
    }

#if UNITY_EDITOR
    [MenuItem("GameObject/UI/Copyright Watermark Canvas", false, 2050)]
    private static void CreateCopyrightCanvasMenuItem(MenuCommand menuCommand)
    {
        GameObject canvasObj = new GameObject("CopyrightCanvas");
        GameObjectUtility.SetParentAndAlign(canvasObj, menuCommand.context as GameObject);
        canvasObj.AddComponent<CopyrightWatermarkUI>();
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Copyright Watermark Canvas");
        Selection.activeObject = canvasObj;
    }
#endif
}
