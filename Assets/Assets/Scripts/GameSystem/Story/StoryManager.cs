using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum StoryPhase { Distorted = 0, TrueStory = 1, Finished = 2 }

[Serializable]
public class Puzzle
{
    [Tooltip("Asset PuzzleData của puzzle này. Save đối chiếu qua tên asset nên không lo gõ sai chuỗi")]
    public PuzzleData Data;
    [Tooltip("Object chứa toàn bộ puzzle: vùng PuzzleShow, vật thể cần nhặt/chặt, Blockers")]
    public GameObject PuzzleGroup;
    public string Id => Data != null ? Data.name : "";
}

/// <summary>
/// Điều phối câu chuyện: giai đoạn hiện tại, đổi map, cutscene khi hạ boss, puzzle đã hoàn thành,
/// Guardian đã giải thoát. Đọc từ save lúc vào game để dựng lại đúng thế giới.
/// </summary>
// Sau SaveManager (-150), trước PlayerController (-75): thế giới phải dựng xong trước khi player được đặt vào
[DefaultExecutionOrder(-120)]
public class StoryManager : MonoBehaviour
{
    [Serializable]
    private class BossImages
    {
        public BaseEnemy Boss;
        public Texture2D Enter;
        public Texture2D Defeated;
        [NonSerialized] public bool EnterShown;
        [NonSerialized] public bool DefeatedShown;
    }

    internal const string FinalArenaScene = "Map 3";
    public static StoryManager Instance { get; private set; }

    [Header("Map")]
    [SerializeField] private GameObject FalseMap;
    [SerializeField] private GameObject TrueMap;
    [Tooltip("Điểm hồi sinh ở cuối map, dùng từ khi bước vào góc nhìn thật")]
    [SerializeField] private Transform TrueStorySpawnPoint;
    [SerializeField] private Transform FinalArenaEntrance;
    [SerializeField, Min(0.1f)] private float FinalArenaEntranceRadius = 4f;
    [Tooltip("Chờ bao lâu sau khi hạ boss mới bắt đầu cutscene")]
    [SerializeField] private float DelayBeforeCutscene = 3f;

    [Header("Puzzle (đăng ký toàn bộ puzzle trong scene)")]
    [SerializeField] private List<Puzzle> Puzzles = new List<Puzzle>();

    [Header("Cutscene khi hạ boss (art sẽ thay giao diện sau)")]
    [Tooltip("CanvasGroup của 1 Image đen phủ kín màn hình, alpha ban đầu = 0")]
    [SerializeField] private CanvasGroup BlackScreen;
    [SerializeField] private TextMeshProUGUI DialogueText;
    [TextArea][SerializeField] private string[] DialogueLines;
    [SerializeField] private float FadeDuration = 1f;
    [SerializeField] private float LineDuration = 2.5f;
    [SerializeField] private BossImages[] bossImages;
    [SerializeField] private Texture2D[] finalBossEntranceImages;
    [SerializeField] private Texture2D[] finalBossDefeatedImages;
    [SerializeField] private Texture2D finalArenaEntranceImage;
    [SerializeField] private LoadingScreen.Artwork loadingArtwork;
    [SerializeField, Min(0f)] private float bossImageDuration = 3f;

    // Zero-based positions of images 12–15 and 19–21 in the Boss 1 sequence.
    private static readonly int[] FinalBossAutomaticFrames = { 0, 1, 2, 3, 7, 8, 9 };
    private readonly Queue<IEnumerator> pendingBossImages = new();
    private int bossesFinishingAttacks;
    private bool finalBossEntranceShown;
    private bool leftFinalArenaEntrance;
    private float timeScaleBeforeBossImages;
    private bool IsPlayingBossImages { get; set; }
    internal bool BlocksPlayerInput => IsPlayingBossImages || FinalArena.IsPlayingEnding ||
        (IsPlayingCutscene && Time.timeScale == 0f);

    [Header("Enemy ở góc nhìn thật (không hồi sinh, phải giải thoát hết)")]
    [SerializeField] private BaseEnemy[] Map1Guardians;
    [Tooltip("Guardian Map 2 được tính vào tiến độ giải thoát. Mỗi Guardian cần một ID lưu riêng.")]
    [SerializeField] private BaseEnemy[] Guardians;
    [Tooltip("Quái thường: cũng phải giải thoát nhưng tính ngầm, không hiện banner mỗi con")]
    [SerializeField] private BaseEnemy[] OtherEnemies;
    [Tooltip("Quái nhỏ CHỈ có ở giai đoạn 1 (Distorted). Sang góc nhìn thật thì tắt hẳn, không tính vào tiến độ")]
    [SerializeField] private BaseEnemy[] Map1OtherEnemies;
    [Tooltip("Quái nhỏ CHỈ có ở giai đoạn 2 (góc nhìn thật). Giai đoạn 1 thì tắt hẳn")]
    [SerializeField] private BaseEnemy[] Map2OtherEnemies;
    [Tooltip("{freed} và {total}: số Guardian đã giải thoát / tổng")]
    [SerializeField] private string FreeProgressMessage = "Free the Guardians ({freed}/{total})";
    [Tooltip("Hiện khi đã xong hết Guardian mà vẫn còn quái thường. {left}: số quái còn lại")]
    [SerializeField] private string RemainingMessage = "The corruption lingers... ({left} creatures remain)";
    [SerializeField] private string GoToArenaMessage = "The darkness awaits where your journey began.";


    // ===== Dựng thế giới theo giai đoạn =====

    [Header("Boss cuối")]
    [Tooltip("Boss cuối của Map 1, chỉ xuất hiện ở Distorted.")]
    [SerializeField] private BaseEnemy FinalBoss;

    [Header("Kết thúc (giải thoát hết quái)")]
    [Tooltip("Chờ bao lâu sau khi hạ con cuối mới phủ màn đen")]
    [SerializeField] private float DelayBeforeEnding = 3f;
    [Tooltip("Lời thoại hiện trên màn đen trước khi tải lại game (để trống nếu chưa có)")]
    [TextArea][SerializeField] private string[] EndingLines;

    public StoryPhase Phase { get; private set; }
    public bool IsPlayingCutscene { get; private set; }
    public event Action<StoryPhase> PhaseChanged;
    /// <summary>Guardian cuối cùng vừa được giải thoát (dùng cho hội thoại ending ở bước sau).</summary>
    public event Action AllGuardiansFreed;

    public int GuardianCount => Guardians != null ? Guardians.Length : 0;
    public int FreedGuardianCount => CountFreed(Guardians);
    public int TotalEnemyCount => GuardianCount + (OtherEnemies != null ? OtherEnemies.Length : 0);
    public int FreedEnemyCount => FreedGuardianCount + CountFreed(OtherEnemies);

    private static UserData Data => SaveManager.Instance != null ? SaveManager.Instance.Data : null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // Đã sang Map 3 mà chưa hạ boss cuối: vào game là đưa thẳng tới Map 3, không phải giải cứu lại
        if (ShouldGoToFinalArena())
        {
            IsPlayingCutscene = true;
            StartCoroutine(LoadingScreen.LoadScene(transform, loadingArtwork, FinalArenaScene));
            return;
        }
        Phase = Data != null ? (StoryPhase)Data.StoryPhase : StoryPhase.Distorted;
        WarnDuplicateNames();
        ApplyWorld();
        ApplyPuzzles();

        if (BlackScreen != null) { BlackScreen.alpha = 0f; BlackScreen.blocksRaycasts = false; }
        if (DialogueText != null) DialogueText.text = "";
    }
    // Save ghi đã vào Map 3 (ReachedFinalArena) và chưa xong game (vẫn TrueStory), mà đang ở scene khác Map 3
    private static bool ShouldGoToFinalArena() =>
        Data != null && Data.ReachedFinalArena &&
        Data.StoryPhase == (int)StoryPhase.TrueStory &&
        SceneManager.GetActiveScene().name != FinalArenaScene;
    private void Start()
    {
        RangeDetection.PlayerDetected += OnBossDetected;

        // Góc nhìn thật: dựng lại các enemy chưa được giải thoát
        if (Phase == StoryPhase.TrueStory)
        {
            SpawnGuardians();
            AnnounceProgress();
        }
        // Đã xong game: mọi enemy trong danh sách đều có mặt và hồi sinh bình thường
        else if (Phase == StoryPhase.Finished)
        {
            SpawnAllEnemies();
        }
    }

    private void OnDestroy()
    {
        RangeDetection.PlayerDetected -= OnBossDetected;
        if (IsPlayingBossImages) Time.timeScale = timeScaleBeforeBossImages;
        if (Instance == this) Instance = null;
    }

    private void OnBossDetected(BaseEnemy boss, string displayName)
    {
        if (boss == FinalBoss && Phase == StoryPhase.Distorted &&
            !finalBossEntranceShown && finalBossEntranceImages?.Length > 0)
        {
            finalBossEntranceShown = true;
            QueueBossImages(ImageCutscene.Play(transform, finalBossEntranceImages, bossImageDuration,
                automaticFrameIndices: FinalBossAutomaticFrames));
            return;
        }

        ShowBossImage(boss, defeated: false);
    }

    internal void OnBossDeathFinished(BaseEnemy boss) => ShowBossImage(boss, defeated: true);

    private void ShowBossImage(BaseEnemy boss, bool defeated)
    {
        if (bossImages == null || !gameObject.scene.isLoaded) return;
        if (Phase != StoryPhase.Distorted &&
            (Phase != StoryPhase.TrueStory || !defeated || !Contains(Guardians, boss))) return;

        foreach (BossImages entry in bossImages)
        {
            if (entry.Boss != boss) continue;
            Texture2D image = defeated ? entry.Defeated : entry.Enter;
            if (image == null || (defeated ? entry.DefeatedShown : entry.EnterShown)) return;

            if (defeated) entry.DefeatedShown = true;
            else entry.EnterShown = true;

            if (defeated) StartCoroutine(PlayDefeatImageAfterAttacks(boss, image));
            else QueueBossImages(ImageCutscene.Play(transform, new[] { image }, bossImageDuration));
            return;
        }
    }

    private IEnumerator PlayDefeatImageAfterAttacks(BaseEnemy boss, Texture2D image)
    {
        bossesFinishingAttacks++;
        yield return boss.WaitForAttacksToFinish();
        if (boss != null && boss.TryGetComponent(out GuardianVoice voice))
        {
            while (voice != null && Time.unscaledTime < voice.DeathVoiceEndsAt) yield return null;
        }
        bossesFinishingAttacks--;
        QueueBossImages(ImageCutscene.Play(transform, new[] { image }, bossImageDuration));
    }

    private void QueueBossImages(IEnumerator sequence)
    {
        pendingBossImages.Enqueue(sequence);
        if (!IsPlayingBossImages) StartCoroutine(PlayBossImages());
    }

    private IEnumerator PlayBossImages()
    {
        IsPlayingBossImages = true;
        PlayerController.Instance?.EndPerfectDodgeSlowMotion();
        timeScaleBeforeBossImages = Time.timeScale;
        Time.timeScale = 0f;

        while (pendingBossImages.Count > 0)
            yield return pendingBossImages.Dequeue();

        Time.timeScale = timeScaleBeforeBossImages;
        IsPlayingBossImages = false;
    }

    private void Update()
    {
        bool isReturningThroughMap2 = Phase == StoryPhase.TrueStory || Phase == StoryPhase.Finished;
        if (!isReturningThroughMap2 || IsPlayingCutscene || IsPlayingBossImages || bossesFinishingAttacks > 0 ||
            LoadingScreen.IsVisible || FinalArenaEntrance == null) return;

        var player = PlayerController.Instance;
        if (player == null) return;
        if (player.IsDead)
        {
            leftFinalArenaEntrance = false; // hồi sinh có thể ngay trong vùng cổng: phải đi ra rồi vào lại
            return;
        }
        Vector2 offset = player.Rb.position - (Vector2)FinalArenaEntrance.position;
        bool outsideEntrance = offset.sqrMagnitude > FinalArenaEntranceRadius * FinalArenaEntranceRadius;
        if (outsideEntrance)
        {
            leftFinalArenaEntrance = true;
            return;
        }

        // Continue places the player at this checkpoint. Let them walk away before re-entering.
        if (Phase != StoryPhase.Finished || leftFinalArenaEntrance)
            StartCoroutine(EnterFinalArena());
    }

    private IEnumerator EnterFinalArena()
    {
        IsPlayingCutscene = true;
        StarAnnouncement.Instance?.ClearPinned(); // bước vào cổng: tắt dòng nhắc
        if (Data != null)
        {
            Data.ReachedFinalArena = true;
            if (Data.HasStarDrop)
                StarManager.Instance.PickUpStars(Data.DroppedStars, Data.DroppedHalfStarsLeft);
            SaveManager.Instance.Save();
        }

        Time.timeScale = 0f;
        if (BlackScreen != null)
        {
            BlackScreen.transform.SetAsLastSibling();
            BlackScreen.gameObject.SetActive(true);
            BlackScreen.blocksRaycasts = true;
            yield return BlackScreen.DOFade(1f, FadeDuration).SetUpdate(true).WaitForCompletion();
        }

        if (Phase == StoryPhase.TrueStory && finalArenaEntranceImage != null)
            yield return ImageCutscene.Play(transform, new[] { finalArenaEntranceImage }, bossImageDuration);

        Time.timeScale = 1f;
        yield return LoadingScreen.LoadScene(transform, loadingArtwork, FinalArenaScene);
    }
    private void ApplyWorld()
    {
        bool truth = Phase >= StoryPhase.TrueStory;
        if (FalseMap != null) FalseMap.SetActive(!truth);
        if (TrueMap != null) TrueMap.SetActive(truth);

        // Giai đoạn 1: Guardian map 1 + boss cuối. Giai đoạn 2: tắt hết
        if (Map1Guardians != null)
            foreach (BaseEnemy g in Map1Guardians)
            {
                if (truth) HideEnemy(g);
                else if (g != null) g.gameObject.SetActive(true);
            }
        if (FinalBoss != null)
        {
            if (truth) HideEnemy(FinalBoss);
            else FinalBoss.gameObject.SetActive(true);
        }
        // Quái nhỏ theo giai đoạn
        SetPhaseGroup(Map1OtherEnemies, !truth);
        SetPhaseGroup(Map2OtherEnemies, truth);
        // Giai đoạn 1: tắt Guardian map 2. Giai đoạn 2: SpawnGuardians bật những con chưa giải thoát
        if (!truth && Map1Guardians != null && Map1Guardians.Length > 0 && Guardians != null)
            foreach (BaseEnemy g in Guardians) HideEnemy(g);
    }
    // Bật / tắt cả nhóm quái theo giai đoạn.
    // Góc nhìn thật: con nào đã được giải thoát (nằm trong OtherEnemies và có trong save) thì giữ tắt
    private void SetPhaseGroup(BaseEnemy[] list, bool active)
    {
        if (list == null) return;
        bool hideFreed = Phase == StoryPhase.TrueStory;
        foreach (BaseEnemy e in list)
        {
            if (e == null) continue;
            if (!active || (hideFreed && IsFreed(e))) HideEnemy(e);
            else
            {
                ActivateParents(e.transform); // nhóm cha đang tắt thì bật lên, không thì con không hiện
                e.gameObject.SetActive(true);
            }
        }
    }
    private static void HideEnemy(BaseEnemy enemy)
    {
        if (enemy == null) return;
        if (enemy.TryGetComponent(out EnemyCorpse corpse)) corpse.Hide();
        enemy.gameObject.SetActive(false);
    }
    public bool AllowSpawn(BaseEnemy enemy)
    {
        // Chỉ có ở giai đoạn 1
        if (enemy == FinalBoss || Contains(Map1Guardians, enemy) || Contains(Map1OtherEnemies, enemy))
            return Phase == StoryPhase.Distorted;
        // Chỉ có ở giai đoạn 2
        if (Contains(Map2OtherEnemies, enemy) && Phase == StoryPhase.Distorted) return false;
        if (Contains(Guardians, enemy) && Map1Guardians != null && Map1Guardians.Length > 0 &&
            Phase == StoryPhase.Distorted) return false;
        if (Phase != StoryPhase.TrueStory) return true;
        return !IsFreed(enemy);
    }

    /// <summary>
    /// PlayerController.GetRespawnPosition hỏi hàm này trước.
    /// Góc nhìn thật và đấu trường cuối dùng điểm hồi sinh riêng.
    /// </summary>
    public bool TryGetSpawnOverride(out Vector2 position)
    {
        bool usesStorySpawn = Phase == StoryPhase.TrueStory ||
            (Phase == StoryPhase.Finished && gameObject.scene.name == FinalArenaScene);
        if (usesStorySpawn && TrueStorySpawnPoint != null)
        {
            position = TrueStorySpawnPoint.position;
            return true;
        }
        position = default;
        return false;
    }

    // ===== Puzzle =====

    public bool IsPuzzleCompleted(PuzzleData puzzle) =>
        puzzle != null && Data != null && Data.CompletedPuzzles.Contains(puzzle.name);

    /// <summary>PuzzleObserver gọi khi hoàn thành: ghi vào save ngay.</summary>
    public void CompletePuzzle(PuzzleData puzzle)
    {
        if (puzzle == null || Data == null || Data.CompletedPuzzles.Contains(puzzle.name)) return;
        Data.CompletedPuzzles.Add(puzzle.name);
        SaveManager.Instance.WriteToPrefs();
    }

    // Puzzle đã xong: tắt cả nhóm. Góc nhìn thật: không còn puzzle nào
    private void ApplyPuzzles()
    {
        bool truth = Phase >= StoryPhase.TrueStory;
        foreach (Puzzle p in Puzzles)
        {
            if (p.PuzzleGroup == null) continue;
            if (truth || IsPuzzleCompleted(p.Data)) p.PuzzleGroup.SetActive(false);
        }
    }

    // ===== Enemy ở góc nhìn thật =====

    public bool IsFreed(BaseEnemy enemy)
    {
        if (enemy == null || Data == null) return false;
        if (Data.FreedGuardians.Contains(EnemyId(enemy))) return true;
        if (enemy.LegacyStorySaveIds == null) return false;
        foreach (string legacyId in enemy.LegacyStorySaveIds)
            if (Data.FreedGuardians.Contains(legacyId)) return true;
        return false;
    }

    /// <summary>
    /// Guardian dùng ID cố định; enemy chưa có ID riêng dùng đường dẫn đầy đủ trong Hierarchy.
    /// </summary>
    public static string EnemyId(BaseEnemy enemy)
    {
        if (!string.IsNullOrEmpty(enemy.StorySaveId)) return enemy.StorySaveId;
        Transform t = enemy.transform;
        string path = t.name;
        for (t = t.parent; t != null; t = t.parent) path = t.name + "/" + path;
        return path;
    }

    private static bool Contains(BaseEnemy[] list, BaseEnemy enemy) => list != null && Array.IndexOf(list, enemy) >= 0;

    private int CountFreed(BaseEnemy[] list)
    {
        if (list == null) return 0;
        int n = 0;
        foreach (BaseEnemy e in list) if (IsFreed(e)) n++;
        return n;
    }

    // Duyệt cả Guardian lẫn quái thường
    private IEnumerable<BaseEnemy> AllStoryEnemies()
    {
        if (Guardians != null) foreach (BaseEnemy e in Guardians) if (e != null) yield return e;
        if (OtherEnemies != null) foreach (BaseEnemy e in OtherEnemies) if (e != null) yield return e;
    }

    // Chưa giải thoát: đưa vào trận với máu thức tỉnh. Đã giải thoát: giữ tắt
    private void SpawnGuardians()
    {
        foreach (BaseEnemy enemy in AllStoryEnemies())
        {
            if (IsFreed(enemy))
            {
                enemy.gameObject.SetActive(false);
                continue;
            }

            SpawnEnemy(enemy);
        }
    }

    // Finished: không quan tâm đã giải thoát hay chưa, đưa tất cả vào trận
    private void SpawnAllEnemies()
    {
        foreach (BaseEnemy enemy in AllStoryEnemies()) SpawnEnemy(enemy);
    }

    private static void SpawnEnemy(BaseEnemy enemy)
    {
        // Con chỉ hiện khi mọi object cha đều bật: nhóm quái (SmallEnemies...) đang tắt thì bật lên trước
        ActivateParents(enemy.transform);

        // Enemy tắt sẵn từ đầu chưa chạy Awake nên InitialPosition còn (0,0): dùng vị trí đặt trong scene
        Vector2 pos = enemy.HomeSpawner != null && SpawnerManager.Instance != null
            ? SpawnerManager.Instance.GetSpawnPosition(enemy)
            : (Vector2)enemy.transform.position;
        enemy.ForceSpawn(pos);
    }

    private static void ActivateParents(Transform t)
    {
        for (Transform p = t.parent; p != null; p = p.parent)
            if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
    }

    /// <summary>
    /// BaseEnemy.Die gọi. Trả về true nếu đây là enemy của góc nhìn thật vừa được giải thoát:
    /// đã ghi vào save, enemy KHÔNG được hẹn hồi sinh.
    /// </summary>
    public bool TryFreeEnemy(BaseEnemy enemy)
    {
        if (Phase != StoryPhase.TrueStory || Data == null) return false;
        bool isGuardian = Contains(Guardians, enemy);
        if (!isGuardian && !Contains(OtherEnemies, enemy)) return false;
        string id = EnemyId(enemy);
        if (IsFreed(enemy)) return true;

        Data.FreedGuardians.Add(id);
        SoundManager.Instance.PlayUI(SoundManager.Instance.ObjectiveUpdate_Sound);
        SaveManager.Instance.WriteToPrefs();

        // Guardian: luôn báo tiến độ. Quái thường: chỉ báo khi đã xong hết Guardian (nhắc còn bao nhiêu)
        if (isGuardian || FreedGuardianCount >= GuardianCount) AnnounceProgress();

        if (FreedEnemyCount >= TotalEnemyCount)
        {
            AllGuardiansFreed?.Invoke();
            if (FinalArenaEntrance == null) StartCoroutine(EndingSequence());
        }
        return true;
    }

    // [SỬA] Tiến độ hiện trên dòng ghim cố định ở ô đầu của StarAnnouncement thay vì banner tự biến mất
    private void AnnounceProgress()
    {
        string msg;
        int left = TotalEnemyCount - FreedEnemyCount;

        if (FreedGuardianCount < GuardianCount)
            msg = FreeProgressMessage;
        else if (left > 0)
            msg = RemainingMessage;
        else
        {
            // Xong hết: chỉ đường về cổng sang Map 3. Scene không có cổng (Map 3) thì bỏ ghim
            if (FinalArenaEntrance != null && !string.IsNullOrEmpty(GoToArenaMessage))
                StarAnnouncement.Instance?.SetPinned(GoToArenaMessage);
            else
                StarAnnouncement.Instance?.ClearPinned();
            return;
        }

        if (string.IsNullOrEmpty(msg)) return;
        StarAnnouncement.Instance?.SetPinned(msg
            .Replace("{freed}", FreedGuardianCount.ToString())
            .Replace("{total}", GuardianCount.ToString())
            .Replace("{left}", left.ToString()));
    }

    // Phát hiện hai enemy dùng chung ID lưu.
    private void WarnDuplicateNames()
    {
        var seen = new HashSet<string>();
        foreach (BaseEnemy e in AllStoryEnemies())
        {
            string id = EnemyId(e);
            if (!seen.Add(id))
                Debug.LogWarning($"[StoryManager] Trùng ID lưu của enemy '{id}'.", e);
        }
    }

    // ===== Hạ boss: chuyển sang góc nhìn thật =====

    /// <summary>Gọi khi boss cuối chết. Gọi nhiều lần cũng chỉ chạy 1 lần.</summary>
    public void EnterTrueStory()
    {
        if (Phase >= StoryPhase.TrueStory || IsPlayingCutscene) return;
        StartCoroutine(TrueStoryCutscene());
    }

    private IEnumerator TrueStoryCutscene()
    {
        IsPlayingCutscene = true;
        while (IsPlayingBossImages) yield return null;

        // Lưu ngay từ đầu: lỡ người chơi tắt game giữa chừng thì lần sau vẫn ở góc nhìn thật
        SetPhase(StoryPhase.TrueStory);
        // Cho người chơi nhìn boss gục ngã vài giây trước khi màn đen phủ xuống
        yield return new WaitForSeconds(DelayBeforeCutscene);
        if (FinalBoss != null) yield return FinalBoss.WaitForAttacksToFinish();

        PlayerController.Instance?.EndPerfectDodgeSlowMotion();
        float oldTimeScale = Time.timeScale;
        Time.timeScale = 0f; // dừng mọi thứ trong lúc cutscene, tween và chờ đều chạy theo giờ thật

        // Object UI có thể đang tắt sẵn trong scene: bật lên cho cutscene
        if (BlackScreen != null) { BlackScreen.alpha = 0f; BlackScreen.gameObject.SetActive(true); }

        // 1. Màn đen phủ xuống
        if (BlackScreen != null)
        {
            BlackScreen.blocksRaycasts = true;
            yield return BlackScreen.DOFade(1f, FadeDuration).SetUpdate(true).WaitForCompletion();
        }

        // Hiện ảnh trước khi đổi sang bản đồ thật.
        if (finalBossDefeatedImages?.Length > 0)
        {
            yield return ImageCutscene.Play(transform, finalBossDefeatedImages, bossImageDuration);
        }
        else if (DialogueText != null && DialogueLines?.Length > 0)
        {
            DialogueText.gameObject.SetActive(true);
            foreach (string line in DialogueLines)
            {
                DialogueText.text = line;
                DialogueText.alpha = 0f;
                yield return DialogueText.DOFade(1f, 0.4f).SetUpdate(true).WaitForCompletion();
                yield return new WaitForSecondsRealtime(LineDuration);
                yield return DialogueText.DOFade(0f, 0.4f).SetUpdate(true).WaitForCompletion();
            }
            DialogueText.text = "";
        }

        yield return LoadingScreen.Run(transform, loadingArtwork, () =>
        {
            ApplyWorld();
            ApplyPuzzles();
            SpawnGuardians();
        });

        // Màn đen tan ra, map thật hiện lên
        if (BlackScreen != null)
        {
            yield return BlackScreen.DOFade(0f, FadeDuration).SetUpdate(true).WaitForCompletion();
            BlackScreen.blocksRaycasts = false;
        }

        // Trả UI về trạng thái tắt như ban đầu
        if (DialogueText != null) DialogueText.gameObject.SetActive(false);
        if (BlackScreen != null) BlackScreen.gameObject.SetActive(false);

        Time.timeScale = oldTimeScale > 0f ? oldTimeScale : 1f;
        IsPlayingCutscene = false;

        AnnounceProgress();
    }

    // ===== Giải thoát hết: kết thúc =====

    private IEnumerator EndingSequence()
    {
        if (IsPlayingCutscene) yield break;
        IsPlayingCutscene = true;

        // Lưu ngay: lỡ tắt game giữa chừng thì lần sau vào vẫn ở Finished
        SetPhase(StoryPhase.Finished);
        yield return new WaitForSeconds(DelayBeforeEnding);

        Time.timeScale = 0f;
        if (BlackScreen != null) { BlackScreen.alpha = 0f; BlackScreen.gameObject.SetActive(true); BlackScreen.blocksRaycasts = true; }
        if (DialogueText != null) { DialogueText.text = ""; DialogueText.gameObject.SetActive(true); }

        // Màn đen phủ xuống và GIỮ NGUYÊN (sau này sẽ chuyển sang menu)
        if (BlackScreen != null)
            yield return BlackScreen.DOFade(1f, FadeDuration).SetUpdate(true).WaitForCompletion();

        if (DialogueText != null && EndingLines != null)
        {
            foreach (string line in EndingLines)
            {
                DialogueText.text = line;
                DialogueText.alpha = 0f;
                yield return DialogueText.DOFade(1f, 0.4f).SetUpdate(true).WaitForCompletion();
                yield return new WaitForSecondsRealtime(LineDuration);
                yield return DialogueText.DOFade(0f, 0.4f).SetUpdate(true).WaitForCompletion();
            }
        }

        // Lưu trạng thái player rồi tải lại menu
        SaveManager.Instance?.Save();
        DOTween.KillAll();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
    private void SetPhase(StoryPhase phase)
    {
        Phase = phase;
        if (Data != null)
        {
            Data.StoryPhase = (int)phase;
            SaveManager.Instance.WriteToPrefs();
        }
        PhaseChanged?.Invoke(phase);
    }
}
