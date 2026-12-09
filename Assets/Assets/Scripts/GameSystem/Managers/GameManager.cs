using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu mở đầu: New Game xoá save cũ và chơi lại từ đầu, Play Again vào tiếp với save hiện có.
/// Scene menu phải có SaveManager (nó tự sống sang scene game).
/// </summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private Button PlayAgainButton;
    [SerializeField] private GameObject WarningButton;
    [Tooltip("Tên scene chơi, phải khớp chính xác và có trong Build Settings")]
    [SerializeField] private string GameSceneName = "GameScene";

    public static GameManager Instance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Application.targetFrameRate = 60;
        Time.timeScale = 1f; // lỡ từ game quay về menu lúc đang dừng thời gian (cutscene, pause)
        CheckLockPlayAgainButton();
    }

    // Chưa có save: khoá Play Again, chỉ cho New Game
    private void CheckLockPlayAgainButton()
    {
        bool hasSave = SaveManager.Instance != null && SaveManager.Instance.HasSave();
        PlayAgainButton.interactable = hasSave;
    }

    // Xoá đè save cũ (chỉ 1 save duy nhất), tạo dữ liệu mới rồi vào game
    public void EnterNewGame()
    {
        // Nếu không có data, lập tức vào game mới
        if (SaveManager.Instance != null && !SaveManager.Instance.HasSave())
        {
            NewGame();
        }
        else // Nếu đã có data, hiện cảnh báo
        {
            WarningButton.SetActive(true);
            SoundManager.Instance.PlaySFX(SoundManager.Instance.PanelOpen_Sound);
        }
    }
    public void NewGame()
    {
        SaveManager.Instance?.ResetData();
        SoundManager.Instance.PlaySFX(SoundManager.Instance.StartNewGame);
        SceneManager.LoadScene(GameSceneName);
    }
    // Vào game với dữ liệu đang có
    public void PlayAgain()
    {
        var data = SaveManager.Instance?.Data;
        bool resumeFinalArena = data != null && data.ReachedFinalArena && data.StoryPhase == (int)StoryPhase.TrueStory;
        SceneManager.LoadScene(resumeFinalArena ? StoryManager.FinalArenaScene : GameSceneName);
    }
    public void QuitGame()
    {
        Application.Quit();
    }
}
