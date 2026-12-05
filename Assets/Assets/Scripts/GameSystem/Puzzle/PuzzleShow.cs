using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Vùng puzzle: player bước vào thì hiện nhiệm vụ và cho map góc nhìn thật hiện đè lên map hiện tại
/// trong vài giây như một gợi ý. Hoàn thành puzzle thì gỡ vật cản.
/// </summary>
public class PuzzleShow : MonoBehaviour
{
    [Header("UI nhiệm vụ")]
    [SerializeField] private GameObject PuzzleMissionUI;
    [SerializeField] private TextMeshProUGUI PuzzleText;
    [Tooltip("Dùng {collected} và {amount}, vd: Cut down the cursed trees ({collected}/{amount})")]
    [SerializeField] private string Description;

    [Header("Puzzle")]
    [SerializeField] private PuzzleObserver Observer;
    [Tooltip("Vật cản được gỡ khi hoàn thành")]
    [SerializeField] private GameObject Blockers;
    [SerializeField] private bool DoHideObjects;

    [Header("Hé lộ góc nhìn thật")]
    [Tooltip("Map góc nhìn thật, đặt đè lên map hiện tại (để tắt sẵn cũng được)")]
    [SerializeField] private GameObject TrueMap;
    [SerializeField] private GameObject FalseMap;
    [Tooltip("Thời gian giữ map thật trước khi mờ đi")]
    [SerializeField] private float RevealDuration = 3f;
    [SerializeField] private float FadeDuration = 0.6f;
    [Tooltip("Sau khi hé lộ xong phải chờ bao lâu mới hé lộ lại được")]
    [SerializeField] private float RevealCooldown = 5f;

    private bool playerInside;
    private Coroutine revealRoutine;
    private float nextRevealTime;

    private void Start()
    {
        if (PuzzleMissionUI != null) PuzzleMissionUI.SetActive(false);
        if (TrueMap != null) TrueMap.SetActive(false);
        if (FalseMap != null) FalseMap.SetActive(true);
    }

    private void OnEnable()
    {
        if (Observer != null) Observer.OnCompleted += OnPuzzleCompleted;
    }

    private void OnDisable()
    {
        if (Observer != null) Observer.OnCompleted -= OnPuzzleCompleted;
    }

    // Đang đứng trong vùng: cập nhật tiến độ liên tục
    private void Update()
    {
        if (playerInside) RefreshText();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.GetComponentInParent<PlayerController>() == null) return;

        playerInside = true;
        if (PuzzleMissionUI != null) PuzzleMissionUI.SetActive(true);
        RefreshText();

        if (TrueMap != null && revealRoutine == null && Time.time >= nextRevealTime)
            revealRoutine = StartCoroutine(Reveal());
        // 
        if (DoHideObjects)
        {
            foreach (Collider2D col in Observer.GetComponentsInChildren<Collider2D>(true))
            {
                col.gameObject.SetActive(true);  // bật object
                col.enabled = true;              // bật collider
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.GetComponentInParent<PlayerController>() == null) return;

        playerInside = false;
        if (PuzzleMissionUI != null) PuzzleMissionUI.SetActive(false);
    }

    private void RefreshText()
    {
        if (PuzzleText == null || Observer == null) return;
        PuzzleText.text = Description
            .Replace("{collected}", Observer.CurrentAmount.ToString())
            .Replace("{amount}", Observer.puzzle.CollectingAmount.ToString());
    }

    // ===== Hé lộ map thật =====

    private IEnumerator Reveal()
    {
        // Hiện: FalseMap vẫn đặc ở dưới, TrueMap mờ dần phủ lên
        TrueMap.SetActive(true);
        Fade(0f, 1f);
        SoundManager.Instance.PlaySFX(SoundManager.Instance.MapReveal_Sound);
        yield return new WaitForSeconds(FadeDuration);
        FalseMap.SetActive(false);              // TrueMap đã đặc hẳn mới tắt map dưới

        yield return new WaitForSeconds(RevealDuration);

        // Ẩn: bật FalseMap lại phía dưới trước, rồi TrueMap mới mờ đi
        FalseMap.SetActive(true);
        Fade(1f, 0f);
        yield return new WaitForSeconds(FadeDuration);
        TrueMap.SetActive(false);

        nextRevealTime = Time.time + RevealCooldown;
        revealRoutine = null;
    }

    // Làm mờ/hiện mọi SpriteRenderer và Tilemap bên trong map thật
    private void Fade(float from, float to)
    {
        foreach (SpriteRenderer sr in TrueMap.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.DOKill();
            sr.color = WithAlpha(sr.color, from);
            sr.DOFade(to, FadeDuration).SetLink(sr.gameObject);
        }

        foreach (Tilemap tm in TrueMap.GetComponentsInChildren<Tilemap>())
        {
            DOTween.Kill(tm);
            tm.color = WithAlpha(tm.color, from);
            DOTween.To(() => tm.color.a, a => tm.color = WithAlpha(tm.color, a), to, FadeDuration)
                .SetTarget(tm).SetLink(tm.gameObject);
        }
    }

    private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    // ===== Hoàn thành =====

    private void OnPuzzleCompleted(string PuzzleName)
    {
        // Dọn trước khi tắt object, không thì coroutine dừng giữa chừng để lại map thật lửng lơ
        if (revealRoutine != null) StopCoroutine(revealRoutine);
        revealRoutine = null;
        if (TrueMap != null)
        {
            Fade(1f, 1f);           // trả alpha về đầy cho lần dùng sau
            TrueMap.SetActive(false);
        }

        if (PuzzleMissionUI != null) PuzzleMissionUI.SetActive(false);
        if (Blockers != null) Blockers.SetActive(false);
        
        // Ghi thong tin len userdata
        if (SaveManager.Instance.Data != null)
        {
            SaveManager.Instance.Data.CompletedPuzzles.Add(PuzzleName);
            SaveManager.Instance.Save();
        }
        gameObject.SetActive(false);
    }
}