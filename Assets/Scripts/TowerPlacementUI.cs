using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TowerPlacementUI : MonoBehaviour
{
    public static TowerPlacementUI Instance { get; private set; }

    [Header("End Game Textures (Auto-assigned or Loaded)")]
    public Texture2D gameOverTexture;
    public Texture2D winTexture;
    public Texture2D playButtonTexture;

    [Header("Medieval Pause Menu Assets (Matches MainMenu UI)")]
    public Sprite panelSprite;
    public Sprite paperSprite;
    public Sprite btnGreenSprite;
    public Sprite btnWoodSprite;
    public Sprite btnRedSprite;
    public Font uiFont;

    private GameObject pauseMenuCanvas;

    private GUIStyle panelStyle;
    private GUIStyle goldBadgeStyle;
    private GUIStyle towerBtnStyle;
    private GUIStyle towerBtnActiveStyle;
    private GUIStyle towerBtnDisabledStyle;
    private GUIStyle cancelBtnStyle;
    private GUIStyle tooltipStyle;
    private GUIStyle dayNightTextStyle;
    private GUIStyle dayNightTimerStyle;
    private GUIStyle endSubtitleStyle;
    private GUIStyle gameOverTitleStyle;
    private GUIStyle gameOverBtnStyle;

    private Texture2D mainBarTex;
    private Texture2D goldBadgeTex;
    private Texture2D dayBadgeTex;
    private Texture2D nightBadgeTex;
    private Texture2D btnNormalTex;
    private Texture2D btnHoverTex;
    private Texture2D btnActiveTex;
    private Texture2D btnDisabledTex;
    private Texture2D btnCancelTex;
    private Texture2D tooltipTex;
    private Texture2D dimBackdropTex;

    private int hoveredTowerIndex = -1;
    private bool isPaused = false;
    public bool IsPaused => isPaused;
    private static readonly float[] speedSteps = { 0.5f, 1f, 1.5f, 2f };
    private int speedStepIndex = 1; // 1.0x default
    private float CurrentGameSpeed => speedSteps[speedStepIndex];
    private static readonly List<Rect> activeUIRects = new List<Rect>();

    private void Awake()
    {
        Instance = this;
        Time.timeScale = CurrentGameSpeed;
        GenerateTextures();
        LoadEndGameTextures();
        LoadMedievalUIAssets();
    }

    private void Start()
    {
        // Only build a runtime fallback Pause Canvas if the scene does not use GameplayHUDCanvas.prefab
        if (GameplayOverlayUI.Instance == null && FindAnyObjectByType<GameplayOverlayUI>() == null)
        {
            BuildPauseMenuUI();
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    public static bool IsMouseOverAnyUI()
    {
        if (Instance != null && Instance.isPaused)
            return true;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return true;

        Vector2 mouseGuiPos = InputHelper.MouseGUIPosition;

        for (int i = 0; i < activeUIRects.Count; i++)
        {
            if (activeUIRects[i].Contains(mouseGuiPos)) return true;
        }
        return false;
    }

    private void LoadMedievalUIAssets()
    {
#if UNITY_EDITOR
        if (panelSprite == null) panelSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Menu/panel.png");
        if (paperSprite == null) paperSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Menu/paper.png");
        if (btnGreenSprite == null) btnGreenSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Menu/btn_green.png");
        if (btnWoodSprite == null) btnWoodSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Menu/btn_wood.png");
        if (btnRedSprite == null) btnRedSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Menu/btn_red.png");
        if (uiFont == null) uiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Menu/VT323.ttf");
#endif
        if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private void BuildPauseMenuUI()
    {
        if (pauseMenuCanvas != null) return;

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem", typeof(EventSystem));
            Type inputModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            esObj.AddComponent(inputModule ?? typeof(StandaloneInputModule));
        }

        Color gold = new Color32(255, 214, 90, 255);
        Color cream = new Color32(250, 240, 214, 255);
        Color darkOutline = new Color(0.12f, 0.07f, 0.04f, 0.95f);

        pauseMenuCanvas = new GameObject("PauseMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = pauseMenuCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = pauseMenuCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // Fullscreen dim backdrop (blocks clicks to the battlefield)
        GameObject backdrop = new GameObject("Backdrop", typeof(Image));
        backdrop.transform.SetParent(pauseMenuCanvas.transform, false);
        Image backdropImg = backdrop.GetComponent<Image>();
        backdropImg.color = new Color(0f, 0f, 0f, 0.72f);
        RectTransform backdropRt = backdropImg.rectTransform;
        backdropRt.anchorMin = Vector2.zero;
        backdropRt.anchorMax = Vector2.one;
        backdropRt.offsetMin = Vector2.zero;
        backdropRt.offsetMax = Vector2.zero;

        // Outer medieval wood panel
        Transform board = CreateSlicedBox(pauseMenuCanvas.transform, "PauseBoard", panelSprite, 0f, 0f, 780f, 700f, new Color32(58, 38, 28, 245));

        // Title: GAME PAUSED
        Text titleTxt = CreateUILabel(board, "GAME PAUSED", 96, gold, 0f, 265f, 700f, 110f);
        Outline titleOutline = titleTxt.gameObject.AddComponent<Outline>();
        titleOutline.effectColor = darkOutline;
        titleOutline.effectDistance = new Vector2(2f, -2f);

        // Inner parchment panel
        Transform paper = CreateSlicedBox(board, "Paper", paperSprite, 0f, -55f, 660f, 455f, new Color32(236, 222, 192, 255));

        // 3 Medieval Pixel Buttons (RESUME / RESTART / MAIN MENU)
        CreatePauseButton(paper, "RESUME", btnGreenSprite, new Color32(72, 148, 68, 255), 0f, 128f, 540f, 106f, cream, darkOutline, () =>
        {
            TogglePause();
        });

        CreatePauseButton(paper, "RESTART", btnWoodSprite, new Color32(150, 106, 66, 255), 0f, 0f, 540f, 106f, cream, darkOutline, () =>
        {
            isPaused = false;
            Time.timeScale = 1f;
            if (pauseMenuCanvas != null) pauseMenuCanvas.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.RestartGame();
        });

        CreatePauseButton(paper, "MAIN MENU", btnRedSprite, new Color32(175, 62, 52, 255), 0f, -128f, 540f, 106f, cream, darkOutline, () =>
        {
            isPaused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        });

        pauseMenuCanvas.SetActive(false);
    }

    private Transform CreateSlicedBox(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, Color fallbackColor)
    {
        GameObject go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.25f;
            img.color = Color.white;
        }
        else
        {
            img.color = fallbackColor;
        }
        RectTransform rt = img.rectTransform;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
        return go.transform;
    }

    private Text CreateUILabel(Transform parent, string content, int fontSize, Color color, float x, float y, float w, float h)
    {
        GameObject go = new GameObject("Text", typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = uiFont;
        t.text = content;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(w, h);
        t.rectTransform.anchoredPosition = new Vector2(x, y);
        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sh.effectDistance = new Vector2(3f, -3f);
        return t;
    }

    private void CreatePauseButton(Transform parent, string label, Sprite sprite, Color fallbackColor,
                                   float x, float y, float w, float h, Color textColor, Color outlineColor, Action onClick)
    {
        Transform box = CreateSlicedBox(parent, "Button " + label, sprite, x, y, w, h, fallbackColor);
        Button btn = box.gameObject.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.92f, 0.92f, 0.92f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(0.92f, 0.92f, 0.92f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        btn.colors = colors;

        Text txt = CreateUILabel(box, label, 58, textColor, 0f, 4f, w, h);
        Outline ol = txt.gameObject.AddComponent<Outline>();
        ol.effectColor = outlineColor;
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        box.gameObject.AddComponent<ButtonHover>();
        btn.onClick.AddListener(() => onClick?.Invoke());
    }

    private void LoadEndGameTextures()
    {
        if (gameOverTexture == null)
            gameOverTexture = LoadTextureFromFile("Assets/Sprites/End Game/GameOver.png");

        if (winTexture == null)
            winTexture = LoadTextureFromFile("Assets/Sprites/End Game/YouWin.png");

        if (playButtonTexture == null)
            playButtonTexture = LoadTextureFromFile("Assets/Sprites/End Game/PlayButton.png");
    }

    private Texture2D LoadTextureFromFile(string relativePath)
    {
        string fullPath = Path.Combine(Application.dataPath, relativePath.Replace("Assets/", ""));
        if (File.Exists(fullPath))
        {
            byte[] fileData = File.ReadAllBytes(fullPath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            if (tex.LoadImage(fileData))
            {
                return tex;
            }
        }
        return null;
    }

    private void GenerateTextures()
    {
        // 1. Sleek Ultra-Compact Top Bar (Sharp Border)
        mainBarTex = CreateSharpBorderTex(64, 64, 
            new Color(0.06f, 0.09f, 0.14f, 0.96f), 
            new Color(0.26f, 0.38f, 0.52f, 1f));

        // 2. Gold Badge
        goldBadgeTex = CreateSharpBorderTex(64, 64, 
            new Color(0.12f, 0.09f, 0.03f, 0.98f), 
            new Color(0.95f, 0.75f, 0.18f, 1f));

        // 3. Tower Buttons Normal
        btnNormalTex = CreateSharpGradientTex(64, 64,
            new Color(0.18f, 0.25f, 0.36f, 0.98f),
            new Color(0.11f, 0.15f, 0.22f, 0.98f),
            new Color(0.40f, 0.52f, 0.70f, 1f));

        // 4. Tower Buttons Hover
        btnHoverTex = CreateSharpGradientTex(64, 64,
            new Color(0.26f, 0.38f, 0.52f, 1f),
            new Color(0.16f, 0.24f, 0.34f, 1f),
            new Color(0.65f, 0.82f, 1f, 1f));

        // 5. Tower Buttons Active (Glowing Emerald)
        btnActiveTex = CreateSharpGradientTex(64, 64,
            new Color(0.18f, 0.72f, 0.35f, 1f),
            new Color(0.10f, 0.46f, 0.20f, 1f),
            new Color(0.60f, 1f, 0.75f, 1f));

        // 6. Tower Buttons Disabled
        btnDisabledTex = CreateSharpGradientTex(64, 64,
            new Color(0.10f, 0.12f, 0.16f, 0.90f),
            new Color(0.06f, 0.08f, 0.10f, 0.90f),
            new Color(0.22f, 0.26f, 0.32f, 0.7f));

        // 7. Cancel Button
        btnCancelTex = CreateSharpGradientTex(64, 64,
            new Color(0.78f, 0.20f, 0.20f, 1f),
            new Color(0.48f, 0.10f, 0.10f, 1f),
            new Color(1f, 0.50f, 0.50f, 1f));

        // 8. Tooltip Panel
        tooltipTex = CreateSharpBorderTex(64, 64,
            new Color(0.05f, 0.07f, 0.10f, 0.96f),
            new Color(0.35f, 0.48f, 0.65f, 0.95f));

        // 9. Day Badge (Warm Amber/Sunlight border)
        dayBadgeTex = CreateSharpBorderTex(64, 64,
            new Color(0.12f, 0.10f, 0.04f, 0.95f),
            new Color(0.95f, 0.75f, 0.20f, 1f));

        // 10. Night Badge (Deep Midnight Blue/Violet border)
        nightBadgeTex = CreateSharpBorderTex(64, 64,
            new Color(0.04f, 0.06f, 0.14f, 0.95f),
            new Color(0.35f, 0.55f, 0.95f, 1f));

        // 11. Fullscreen Dim Backdrop
        dimBackdropTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        dimBackdropTex.SetPixel(0, 0, new Color(0.02f, 0.04f, 0.08f, 0.85f));
        dimBackdropTex.Apply();
    }

    private void OnGUI()
    {
        InitStyles();
        activeUIRects.Clear();

        TowerPlacementManager pm = TowerPlacementManager.Instance;
        GameManager gm = GameManager.Instance;
        if (pm == null) return;

        hoveredTowerIndex = -1;
        Vector2 mousePos = Event.current.mousePosition;

        // 1. TOP-LEFT COMPACT BAR (Only when game is active and not paused)
        if (!isPaused && (gm == null || !gm.IsGameEnded))
        {
            float startX = 12f;
            float startY = 10f;
            float barH = 38f;

            float goldW = 88f;
            float btnW = 108f;
            float btnH = 28f;
            float spacing = 5f;
            int count = pm.availableTowers.Count;
            float speedBtnW = 64f;

            float totalBarW = goldW + count * (btnW + spacing) + speedBtnW + spacing + 14f;
            Rect mainBarRect = new Rect(startX, startY, totalBarW, barH);
            activeUIRects.Add(mainBarRect);

            // Background Bar
            GUI.Box(mainBarRect, "", panelStyle);

            // Gold Badge
            float goldX = startX + 5f;
            float goldY = startY + 5f;
            float badgeH = barH - 10f;
            GUI.Box(new Rect(goldX, goldY, goldW, badgeH), "", new GUIStyle { normal = { background = goldBadgeTex } });
            GUI.Label(new Rect(goldX, goldY + 1, goldW, badgeH), $"🪙 <color=#FFD700><b>{pm.playerGold}</b></color> <color=#FFEE88><b>G</b></color>", goldBadgeStyle);

            // Tower Action Buttons
            float curBtnX = startX + goldW + 9f;
            float curBtnY = startY + (barH - btnH) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                Tower tower = pm.availableTowers[i];
                if (tower == null) continue;

                Rect btnRect = new Rect(curBtnX, curBtnY, btnW, btnH);
                if (btnRect.Contains(mousePos))
                {
                    hoveredTowerIndex = i;
                }

                bool isSelected = pm.SelectedTowerIndex == i;
                bool canAfford = pm.playerGold >= tower.cost;

                GUIStyle curStyle = isSelected ? towerBtnActiveStyle : (canAfford ? towerBtnStyle : towerBtnDisabledStyle);

                string icon = i == 0 ? "🏹" : (i == 1 ? "🧪" : (i == 2 ? "🔥" : "🎯"));
                string shortName = i == 0 ? "Arrow" : (i == 1 ? "Poison" : (i == 2 ? "Fire" : "Sniper"));
                string themeColor = i == 0 ? "#6EB4FF" : (i == 1 ? "#DF70FF" : (i == 2 ? "#FFD040" : "#55FF99"));
                string priceColor = canAfford ? "#FFD700" : "#FF5555";
                string nameColor = isSelected ? "#FFFFFF" : themeColor;

                string btnContent = $"{icon} <color={nameColor}><b>{shortName}</b></color> <color={priceColor}><b>{tower.cost}G</b></color>";

                if (GUI.Button(btnRect, btnContent, curStyle))
                {
                    pm.SelectTower(i);
                }

                curBtnX += btnW + spacing;
            }

            // Game Speed Toggle Button (0.5x / 1x / 1.5x / 2x)
            Rect speedRect = new Rect(curBtnX, curBtnY, speedBtnW, btnH);
            string speedLabel = $"⏩ <b>{CurrentGameSpeed:0.#}x</b>";
            GUIStyle speedStyle = speedStepIndex == 1 ? towerBtnStyle : towerBtnActiveStyle;
            if (GUI.Button(speedRect, speedLabel, speedStyle))
            {
                CycleGameSpeed();
            }
            curBtnX += speedBtnW + spacing;

            // 2. ULTRA-SLIM 1-LINE MICRO TOOLTIP
            int activeInfoIndex = pm.HasSelectedTower ? pm.SelectedTowerIndex : hoveredTowerIndex;
            if (activeInfoIndex >= 0 && activeInfoIndex < pm.availableTowers.Count)
            {
                Tower t = pm.availableTowers[activeInfoIndex];
                if (t != null)
                {
                    float tipW = 320f;
                    float tipH = 22f;
                    float tipY = startY + barH + 3f;
                    Rect tipRect = new Rect(startX, tipY, tipW, tipH);
                    activeUIRects.Add(tipRect);

                    GUI.Box(tipRect, "", new GUIStyle { normal = { background = tooltipTex } });

                    string icon = activeInfoIndex == 0 ? "🏹" : (activeInfoIndex == 1 ? "🧪" : (activeInfoIndex == 2 ? "🔥" : "🎯"));
                    string themeColor = activeInfoIndex == 0 ? "#6EB4FF" : (activeInfoIndex == 1 ? "#DF70FF" : (activeInfoIndex == 2 ? "#FFD040" : "#55FF99"));
                    string tipContent = $"<color={themeColor}><b>{icon} {t.towerName}</b></color>  •  ⚔️ <b>{t.damage}</b>  •  🎯 <b>{t.attackRange:F1}</b>  •  ⚡ <b>{t.fireRate:F1}/s</b>";

                    GUI.Label(new Rect(startX + 8, tipY + 1, tipW - 16, tipH), tipContent, tooltipStyle);
                }
            }
        }

        // 3. END GAME OVERLAY (BIGGER & PERFECTLY CENTERED)
        if (gm != null && gm.IsGameEnded)
        {
            // Fullscreen backdrop
            Rect fullScreenRect = new Rect(0, 0, Screen.width, Screen.height);
            activeUIRects.Add(fullScreenRect);
            GUI.DrawTexture(fullScreenRect, dimBackdropTex);

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;

            if (gm.IsVictory)
            {
                // MASSIVE YOU WIN BANNER
                float winW = 680f;
                float winH = 320f;
                float winX = centerX - winW * 0.5f;
                float winY = centerY - winH * 0.5f - 55f;

                if (winTexture != null)
                {
                    GUI.DrawTexture(new Rect(winX, winY, winW, winH), winTexture, ScaleMode.ScaleToFit);
                }
                else
                {
                    GUI.Label(new Rect(centerX - 250, winY, 500, 80), "🏆 <color=#55FF88><b>YOU WIN!</b></color>", endSubtitleStyle);
                }
            }
            else if (gm.IsGameOver)
            {
                // MASSIVE GAME OVER BANNER
                float goW = 600f;
                float goH = 220f;
                float goX = centerX - goW * 0.5f;
                float goY = centerY - goH * 0.5f - 55f;

                if (gameOverTexture != null)
                {
                    GUI.DrawTexture(new Rect(goX, goY, goW, goH), gameOverTexture, ScaleMode.ScaleToFit);
                }
                else
                {
                    GUI.Label(new Rect(centerX - 250, goY, 500, 80), "💀 <color=#FF4444><b>GAME OVER</b></color>", endSubtitleStyle);
                }
            }

            // END GAME ACTION BUTTONS
            float actionBtnW = 180f;
            float actionBtnH = 46f;
            float actionSpacing = 14f;

            // Restart Button
            Rect restartRect = new Rect(centerX - actionBtnW - actionSpacing * 0.5f, centerY + 80f, actionBtnW, actionBtnH);
            activeUIRects.Add(restartRect);
            if (GUI.Button(restartRect, "🔄  <b>PLAY AGAIN</b>", gameOverBtnStyle))
            {
                gm.RestartGame();
            }

            // Return to Main Menu Button
            Rect menuBtnRect = new Rect(centerX + actionSpacing * 0.5f, centerY + 80f, actionBtnW, actionBtnH);
            activeUIRects.Add(menuBtnRect);
            if (GUI.Button(menuBtnRect, "🏠  <b>MAIN MENU</b>", towerBtnStyle))
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            }
        }

        // 4. Pause Menu is rendered via unified medieval uGUI PauseMenuCanvas (toggled in TogglePause)
    }

    private void Update()
    {
        if (InputHelper.GetEscapeDown())
        {
            TowerPlacementManager pm = TowerPlacementManager.Instance;
            if (pm != null && pm.HasSelectedTower)
            {
                pm.DeselectTower();
            }
            else
            {
                GameManager gm = GameManager.Instance;
                if (gm != null && !gm.IsGameEnded)
                {
                    TogglePause();
                }
            }
        }
    }

    public void TogglePause()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.IsGameEnded) return;

        TowerPlacementManager pm = TowerPlacementManager.Instance;
        if (pm != null && pm.HasSelectedTower) pm.DeselectTower();

        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : CurrentGameSpeed;

        if (GameplayOverlayUI.Instance != null)
        {
            GameplayOverlayUI.Instance.SetPausePanelVisible(isPaused);
        }
        else if (pauseMenuCanvas != null)
        {
            pauseMenuCanvas.SetActive(isPaused);
        }
    }

    public void CycleGameSpeed()
    {
        speedStepIndex = (speedStepIndex + 1) % speedSteps.Length;
        if (!isPaused)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsGameEnded)
            {
                Time.timeScale = CurrentGameSpeed;
            }
        }
    }

    private void InitStyles()
    {
        if (goldBadgeStyle == null)
        {
            goldBadgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            goldBadgeStyle.normal.textColor = Color.white;
        }

        if (panelStyle == null)
        {
            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = mainBarTex;
        }

        if (towerBtnStyle == null)
        {
            towerBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true,
                padding = new RectOffset(2, 2, 0, 0)
            };
            towerBtnStyle.normal.background = btnNormalTex;
            towerBtnStyle.hover.background = btnHoverTex;
            towerBtnStyle.normal.textColor = Color.white;
            towerBtnStyle.hover.textColor = Color.white;
        }

        if (towerBtnActiveStyle == null)
        {
            towerBtnActiveStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true,
                padding = new RectOffset(2, 2, 0, 0)
            };
            towerBtnActiveStyle.normal.background = btnActiveTex;
            towerBtnActiveStyle.hover.background = btnActiveTex;
            towerBtnActiveStyle.normal.textColor = Color.white;
        }

        if (towerBtnDisabledStyle == null)
        {
            towerBtnDisabledStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true,
                padding = new RectOffset(2, 2, 0, 0)
            };
            towerBtnDisabledStyle.normal.background = btnDisabledTex;
            towerBtnDisabledStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f, 0.8f);
        }

        if (cancelBtnStyle == null)
        {
            cancelBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true,
                padding = new RectOffset(1, 1, 0, 0)
            };
            cancelBtnStyle.normal.background = btnCancelTex;
            cancelBtnStyle.normal.textColor = Color.white;
        }

        if (tooltipStyle == null)
        {
            tooltipStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            tooltipStyle.normal.textColor = new Color(0.92f, 0.96f, 1f, 1f);
        }

        if (dayNightTextStyle == null)
        {
            dayNightTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            dayNightTextStyle.normal.textColor = Color.white;
        }

        if (dayNightTimerStyle == null)
        {
            dayNightTimerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                richText = true
            };
            dayNightTimerStyle.normal.textColor = Color.white;
        }

        if (endSubtitleStyle == null)
        {
            endSubtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            endSubtitleStyle.normal.textColor = Color.white;
        }

        if (gameOverTitleStyle == null)
        {
            gameOverTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            gameOverTitleStyle.normal.textColor = new Color(1f, 0.35f, 0.35f, 1f);
        }

        if (gameOverBtnStyle == null)
        {
            gameOverBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            gameOverBtnStyle.normal.background = btnActiveTex;
            gameOverBtnStyle.normal.textColor = Color.white;
        }
    }

    private Texture2D CreateSharpBorderTex(int w, int h, Color fill, Color border)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] cols = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (x == 0 || x == w - 1 || y == 0 || y == h - 1)
                {
                    cols[y * w + x] = border;
                }
                else
                {
                    cols[y * w + x] = fill;
                }
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        return tex;
    }

    private Texture2D CreateSharpGradientTex(int w, int h, Color topFill, Color botFill, Color border)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] cols = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            float t = (float)y / h;
            Color curFill = Color.Lerp(botFill, topFill, t);

            for (int x = 0; x < w; x++)
            {
                if (x == 0 || x == w - 1 || y == 0 || y == h - 1)
                {
                    cols[y * w + x] = border;
                }
                else
                {
                    if (y >= h - 2) curFill = Color.Lerp(curFill, Color.white, 0.3f);
                    cols[y * w + x] = curFill;
                }
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        return tex;
    }
}
