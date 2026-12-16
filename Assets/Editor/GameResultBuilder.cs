using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static MenuUIKit;

// Dung scene GameResult (Scene 11) cung phong cach menu va them vao Scene List.
public static class GameResultBuilder
{
    const string ScenePath = "Assets/Scenes/GameResult.unity";
    const string StarPath = "Assets/Art/Result/star.png";

    // Menu Tools: hoi truoc khi ghi de scene cu.
    [MenuItem("Tools/Tao Scene GameResult")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Ghi de?",
                "Scene GameResult da co. Tao lai?", "Tao lai", "Huy"))
            return;
        CreateScene();
    }

    // Goi tu dong lenh (Unity -batchmode -executeMethod GameResultBuilder.BuildFromCommandLine).
    public static void BuildFromCommandLine() => CreateScene();

    // Dung toan bo giao dien, noi tham chieu va su kien nut, luu scene.
    static void CreateScene()
    {
        Sprite star = CreateStarSprite();
        Transform root = NewScene();
        var controller = new GameObject("GameResult").AddComponent<GameResultController>();

        Transform board = Box(root, "Board", "panel", 0, 0, 1300, 940);
        controller.titleText = Label(board, "VICTORY", 116, Gold, 0, 370, 1200, 130);
        controller.mapText = Label(board, "MAP 1", 52, Cream, 0, 278, 900, 60);

        controller.stars = new Image[3];
        for (int i = 0; i < 3; i++)
            controller.stars[i] = StarImage(board, star, (i - 1) * 170, i == 1 ? 172 : 156, i == 1 ? 150 : 124);
        controller.messageText = Label(board, "The Castle stands strong!", 44, Cream, 0, 72, 1000, 56);

        Transform paper = Box(board, "Paper", "paper", 0, -120, 960, 300);
        controller.wavesText = StatRow(paper, "Waves cleared", 96);
        controller.healthText = StatRow(paper, "Castle HP", 32);
        controller.goldText = StatRow(paper, "Gold left", -32);
        controller.timeText = StatRow(paper, "Time", -96);

        controller.retryButton = MakeButton(board, "RETRY", "btn_wood", -400, -368, 360, 100, out _, 52);
        controller.nextButton = MakeButton(board, "NEXT MAP", "btn_green", 0, -368, 360, 100, out _, 52);
        controller.menuButton = MakeButton(board, "MAIN MENU", "btn_red", 400, -368, 360, 100, out _, 52);
        UnityEventTools.AddPersistentListener(controller.retryButton.onClick, controller.Retry);
        UnityEventTools.AddPersistentListener(controller.nextButton.onClick, controller.NextMap);
        UnityEventTools.AddPersistentListener(controller.menuButton.onClick, controller.MainMenu);

        Watermark(root);
        SaveScene(ScenePath);
        AddToBuildSettings(ScenePath, null);
        Debug.Log("Da tao xong scene GameResult.");
    }

    // Mot dong so lieu tren to giay: ten ben trai, gia tri ben phai; tra ve Text gia tri.
    static Text StatRow(Transform paper, string name, float y)
    {
        Text label = Label(paper, name, 46, Ink, -170, y, 500, 60, false);
        label.alignment = TextAnchor.MiddleLeft;
        Text value = Label(paper, "-", 46, Ink, 260, y, 300, 60, false);
        value.alignment = TextAnchor.MiddleRight;
        return value;
    }

    // Hinh ngoi sao vuong canh size, mau do controller to khi hien.
    static Image StarImage(Transform parent, Sprite sprite, float x, float y, float size)
    {
        var go = new GameObject("Star", typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = new Vector2(size, size);
        img.rectTransform.anchoredPosition = new Vector2(x, y);
        return img;
    }

    // Nhan bat buoc o goc trai duoi co khung go dong bo voi cac man level: Group01_GameResult_Project
    static void Watermark(Transform root)
    {
        Transform badge = Box(root, "SceneIdBadge", "panel", 0, 0, 485, 62);
        var badgeImg = badge.GetComponent<Image>();
        badgeImg.pixelsPerUnitMultiplier = 0.35f;
        badgeImg.color = new Color(1f, 1f, 1f, 0.92f);
        badgeImg.raycastTarget = false;
        RectTransform br = badgeImg.rectTransform;
        br.anchorMin = br.anchorMax = br.pivot = Vector2.zero;
        br.anchoredPosition = new Vector2(18, 16);

        Text text = Label(badge, "Group01_GameResult_Project", 40, Gold, 0, 2, 0, 0, true);
        text.name = "SceneIdLabel";
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform r = text.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0, 2);
        r.sizeDelta = new Vector2(-24, -8);
        var ol = text.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.12f, 0.07f, 0.04f, 0.95f);
        ol.effectDistance = new Vector2(1.5f, -1.5f);
    }

    // Ve ngoi sao pixel 32x32 (ruot trang, vien toi) thanh file PNG roi import thanh Sprite.
    static Sprite CreateStarSprite()
    {
        const int size = 32;
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.PI / 2 + i * Mathf.PI / 5;
            float radius = i % 2 == 0 ? 15f : 6.5f;
            points[i] = new Vector2(15.5f + Mathf.Cos(angle) * radius, 15.5f + Mathf.Sin(angle) * radius);
        }

        var inside = new bool[size, size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                inside[x, y] = InPolygon(points, new Vector2(x + 0.5f, y + 0.5f));

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var outline = new Color32(40, 25, 20, 255);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color32 c = new Color32(0, 0, 0, 0);
                if (inside[x, y]) c = new Color32(255, 255, 255, 255);
                else if (Near(inside, x, y, size)) c = outline;
                tex.SetPixel(x, y, c);
            }

        Directory.CreateDirectory(Path.GetDirectoryName(StarPath));
        File.WriteAllBytes(StarPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(StarPath, ImportAssetOptions.ForceUpdate);

        var imp = (TextureImporter)AssetImporter.GetAtPath(StarPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(StarPath);
    }

    // Diem p co nam trong da giac khong (dem so lan cat canh).
    static bool InPolygon(Vector2[] poly, Vector2 p)
    {
        bool result = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                result = !result;
        return result;
    }

    // O (x, y) nam ngoai ngoi sao nhung sat canh o ben trong (de ve vien).
    static bool Near(bool[,] inside, int x, int y, int size)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < size && ny < size && inside[nx, ny]) return true;
            }
        return false;
    }
}
