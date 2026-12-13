using System.Collections;
using UnityEngine;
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
    [SerializeField] private Texture2D[] openingImages;
    [SerializeField, Min(0f)] private float openingImageDuration = 3f;
    [SerializeField] private LoadingScreen.Artwork loadingArtwork;
    [Tooltip("Font dòng \"Tap to continue\" trong cảnh mở đầu")]
    [SerializeField] private TMPro.TMP_FontAsset cutsceneFont;
    private bool startingNewGame;

#if UNITY_EDITOR
    private static bool loadingNewGame;

    internal static bool ConsumeNewGameStart()
    {
        bool isNewGame = loadingNewGame;
        loadingNewGame = false;
        return isNewGame;
    }
#endif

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
        if (startingNewGame) return;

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
        if (startingNewGame) return;
        startingNewGame = true;

        SoundManager.Instance.PlaySFX(SoundManager.Instance.StartNewGame);
        StartCoroutine(PlayOpening());
    }

    private IEnumerator PlayOpening()
    {
        yield return ImageCutscene.Play(transform, openingImages, openingImageDuration,
            initialBlackDuration: 2f, keepLastFrameUntilSceneExit: true, hintFont: cutsceneFont);

        SaveManager.Instance?.ResetData();
#if UNITY_EDITOR
        loadingNewGame = true;
        Debug.Log($"[Controls Intro] Menu → New Game, cờ trước khi tải scene: {PlayerPrefs.GetInt(SaveKeys.ControlsIntroSeen)}.", this);
#endif
        yield return LoadingScreen.LoadScene(transform, loadingArtwork, GameSceneName);
    }
    // Vào game với dữ liệu đang có
    public void PlayAgain()
    {
        if (startingNewGame) return;
        startingNewGame = true;

        var data = SaveManager.Instance?.Data;
        bool resumeFinalArena = data != null && data.ReachedFinalArena && data.StoryPhase == (int)StoryPhase.TrueStory;
#if UNITY_EDITOR
        Debug.Log($"[Controls Intro] Menu → Continue, cờ trước khi tải scene: {PlayerPrefs.GetInt(SaveKeys.ControlsIntroSeen)}.", this);
#endif
        StartCoroutine(LoadingScreen.LoadScene(transform, loadingArtwork,
            resumeFinalArena ? StoryManager.FinalArenaScene : GameSceneName));
    }
    public void QuitGame()
    {
        if (startingNewGame) return;
        Application.Quit();
    }
}
