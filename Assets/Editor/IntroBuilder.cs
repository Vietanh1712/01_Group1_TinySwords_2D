using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static MenuUIKit;

// Tao scene Introduction bang code, cung phong cach voi MenuBuilder (khong sua MenuBuilder).
public static class IntroBuilder
{
    const string ScenePath = "Assets/Scenes/Introduction.unity";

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

    // Dung toan bo scene, luu lai va them vao Build Profiles ngay sau MainMenu.
    static void Build()
    {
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

        SaveScene(ScenePath);
        AddToBuildSettings(ScenePath, "MainMenu");
        Debug.Log("Da tao xong scene Introduction.");
    }
}
