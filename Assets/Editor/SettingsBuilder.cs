using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static MenuUIKit;

// Tao scene Settings bang code, cung phong cach voi menu (khong sua MenuBuilder).
public static class SettingsBuilder
{
    const string ScenePath = "Assets/Scenes/Settings.unity";

    // Menu Tools: hoi truoc khi ghi de scene da co.
    [MenuItem("Tools/Tao Scene Settings")]
    static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Ghi de?",
                "Scene Settings da co. Ghi de?", "Ghi de", "Huy"))
            return;
        Build();
        EditorSceneManager.OpenScene(ScenePath);
    }

    // Goi tu dong lenh (batchmode): Unity -executeMethod SettingsBuilder.BuildFromCommandLine
    public static void BuildFromCommandLine() => Build();

    // Dung toan bo scene, luu lai va them vao Build Profiles ngay sau Introduction.
    static void Build()
    {
        Transform root = NewScene();
        var controller = new GameObject("SettingsController").AddComponent<SettingsController>();
        controller.loader = controller.gameObject.AddComponent<MenuSceneLoader>();

        Transform board = Box(root, "Board", "panel", 0, 0, 1300, 900);
        Label(board, "CÀI ĐẶT", 90, Gold, 0, 360, 1200, 110);

        Transform paper = Box(board, "Paper", "paper", 0, 20, 1160, 520);
        controller.bgmSlider = VolumeRow(paper, "NHẠC NỀN", 150, out controller.bgmValueText);
        controller.sfxSlider = VolumeRow(paper, "HIỆU ỨNG", 20, out controller.sfxValueText);
        Button fullscreen = MakeButton(paper, "TOÀN MÀN HÌNH", "btn_wood", 0, -150, 640, 100,
                                       out controller.fullscreenLabel, 48);

        Button reset = MakeButton(board, "MẶC ĐỊNH", "btn_wood", -230, -360, 380, 100, out _);
        Button back = MakeButton(board, "QUAY LẠI", "btn_green", 230, -360, 380, 100, out _);

        UnityEventTools.AddPersistentListener(controller.bgmSlider.onValueChanged, controller.OnBgmChanged);
        UnityEventTools.AddPersistentListener(controller.sfxSlider.onValueChanged, controller.OnSfxChanged);
        UnityEventTools.AddPersistentListener(fullscreen.onClick, controller.ToggleFullscreen);
        UnityEventTools.AddPersistentListener(reset.onClick, controller.ResetDefaults);
        UnityEventTools.AddPersistentListener(back.onClick, controller.Back);

        SaveScene(ScenePath);
        AddToBuildSettings(ScenePath, "Introduction");
        Debug.Log("Da tao xong scene Settings.");
    }

    // Mot hang am luong: nhan ben trai, thanh truot o giua, % ben phai.
    static Slider VolumeRow(Transform paper, string label, float y, out Text valueText)
    {
        Text name = Label(paper, label, 48, Ink, -390, y, 320, 70, false);
        name.alignment = TextAnchor.MiddleLeft;
        Slider slider = MakeSlider(paper, "Slider " + label, 60, y, 520, 60);
        valueText = Label(paper, "100%", 48, Ink, 440, y, 160, 70, false);
        return slider;
    }
}
