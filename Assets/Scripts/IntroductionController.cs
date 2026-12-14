using UnityEngine;
using UnityEngine.UI;

// Man Introduction: gioi thieu game theo tung trang (Truoc / Tiep / Bo qua).
public class IntroductionController : MonoBehaviour
{
    const string MenuScene = "MainMenu";
    const string PlayScene = "LevelSelect";
    const float MusicVolume = 0.4f;
    const float ClickVolume = 0.8f;

    [Header("Noi dung tung trang (sua truc tiep o Inspector)")]
    [SerializeField] string[] titles =
    {
        "CÂU CHUYỆN",
        "NHIỆM VỤ",
        "SẴN SÀNG CHIẾN ĐẤU"
    };

    [SerializeField, TextArea(5, 12)] string[] bodies =
    {
        "Vương quốc Tiny Swords đang yên bình thì đạo quân Orc\n" +
        "từ phương xa kéo đến, đốt phá làng mạc.\n\n" +
        "Bạn là vị chỉ huy cuối cùng, được giao trọng trách\n" +
        "bảo vệ Lâu Đài Xanh - hy vọng cuối cùng của vương quốc.",

        "• Nhà chính có 15 HP, mỗi con quái lọt vào sẽ trừ máu.\n" +
        "• Chặn đủ 5 đợt quái (wave) để giành chiến thắng.\n" +
        "• Wave 5 có Đại Tướng Orc: nếu Boss vào được nhà chính\n" +
        "  là THUA NGAY LẬP TỨC!\n" +
        "• Ban đêm tầm nhìn giảm, quái chạy nhanh hơn 30%.",

        "• Tháp Tên (50G): bắn nhanh, diệt quái cơ động\n" +
        "• Tháp Độc (75G): làm chậm quái 45%\n" +
        "• Tháp Lửa (100G): thiêu đốt, rút máu liên tục\n" +
        "• Tháp Sniper (300G): chuyên diệt quái trâu và Boss\n\n" +
        "Chuột trái: chọn và xây tháp  •  Chuột phải: hủy  •  ESC: tạm dừng"
    };

    [Header("UI (IntroBuilder tu gan)")]
    public Text titleText;
    public Text bodyText;
    public Text pageText;
    public Text nextLabel;
    public GameObject backButton;
    public MenuSceneLoader loader;

    int currentPage;
    AudioSource sfxSource;
    AudioClip click;

    // Bat nhac nen menu va hien trang dau tien.
    void Start()
    {
        Time.timeScale = 1f;
        SetupAudio();
        ShowPage(0);
    }

    // ESC: quay ve MainMenu.
    void Update()
    {
        if (InputHelper.GetEscapeDown()) Load(MenuScene);
    }

    // Nut TIEP: sang trang sau, o trang cuoi thi vao chon map.
    public void Next()
    {
        PlayClick();
        if (currentPage < titles.Length - 1) ShowPage(currentPage + 1);
        else Load(PlayScene);
    }

    // Nut TRUOC: lui ve trang truoc.
    public void Back()
    {
        PlayClick();
        if (currentPage > 0) ShowPage(currentPage - 1);
    }

    // Nut BO QUA: vao thang man chon map.
    public void Skip()
    {
        PlayClick();
        Load(PlayScene);
    }

    // Cap nhat tieu de, noi dung, so trang va trang thai cac nut.
    void ShowPage(int index)
    {
        currentPage = Mathf.Clamp(index, 0, titles.Length - 1);
        bool isLast = currentPage == titles.Length - 1;

        titleText.text = titles[currentPage];
        bodyText.text = currentPage < bodies.Length ? bodies[currentPage] : "";
        pageText.text = (currentPage + 1) + " / " + titles.Length;
        nextLabel.text = isLast ? "VÀO TRẬN" : "TIẾP";
        backButton.SetActive(currentPage > 0);
    }

    // Chuyen scene qua MenuSceneLoader co san cua nhom.
    void Load(string scene)
    {
        loader.LoadScene(scene);
    }

    // MenuAudio chi phat nhac o scene menu cu, nen man nay tu phat nhac va tieng click.
    // Nguon nhac (loop) va click tach rieng de SettingsApplier nhan dung theo nhac nen / hieu ung.
    void SetupAudio()
    {
        sfxSource = gameObject.AddComponent<AudioSource>();
        click = Resources.Load<AudioClip>("MenuAudio/click");
        var bgm = Resources.Load<AudioClip>("MenuAudio/bgm");
        if (bgm == null) return;
        var musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = bgm;
        musicSource.loop = true;
        musicSource.volume = MusicVolume;
        musicSource.Play();
    }

    // Phat tieng click khi bam nut.
    void PlayClick()
    {
        if (click != null) sfxSource.PlayOneShot(click, ClickVolume);
    }
}
