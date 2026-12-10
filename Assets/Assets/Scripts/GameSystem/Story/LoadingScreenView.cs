using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gắn lên ROOT của prefab Loading Screen (dựng tay trong Editor, để ở Assets/Resources/LoadingScreen.prefab).
/// Chỉ điều khiển: chữ "Loading" với dấu chấm chạy 1-2-3, thanh tiến độ (RectMask2D che phần chưa đầy),
/// và mờ dần rồi tự huỷ khi scene mới đã vào.
/// LoadingScreen.LoadScene / Run tạo prefab này và báo tiến độ qua SetProgress.
/// </summary>
public class LoadingScreenView : MonoBehaviour
{
    [Header("Chữ")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private string baseText = "Loading";
    [Tooltip("Bao lâu thì thêm 1 chấm (giây thật)")]
    [SerializeField] private float dotInterval = 0.35f;
    [SerializeField, Min(1)] private int maxDots = 3;

    [Header("Thanh tiến độ")]
    [Tooltip("Object BarMask có RectMask2D, phủ kín vùng thanh. BarFill là con của nó")]
    [SerializeField] private RectMask2D barMask;
    [Tooltip("Thanh chạy tới tiến độ mới trong bao lâu (cho mượt, không giật cục)")]
    [SerializeField] private float barTweenDuration = 0.25f;

    [Header("Hiện / ẩn")]
    [SerializeField] private CanvasGroup canvasGroup;
    [Tooltip("Hiện ít nhất bao lâu, kể cả khi load rất nhanh, để người chơi kịp thấy")]
    [SerializeField] private float minShowTime = 0.8f;
    [SerializeField] private float fadeOutDuration = 0.3f;
    public TMP_FontAsset Font => label != null ? label.font : null;
    public float MinShowTime => minShowTime;
    public bool BarFull => shownProgress >= 0.999f;

    private float shownProgress;
    private float targetProgress;
    private Tween barTween;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject); // sống qua lúc đổi scene để che chỗ nối
        if (canvasGroup != null) canvasGroup.alpha = 1f;
        SetBar(0f);
        if (label != null) StartCoroutine(AnimateDots());
    }

    private void OnDestroy()
    {
        barTween?.Kill();
        if (canvasGroup != null) canvasGroup.DOKill();
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>Tiến độ 0..1. Chỉ tăng, không lùi.</summary>
    public void SetProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);
        if (progress <= targetProgress) return;
        targetProgress = progress;

        barTween?.Kill();
        barTween = DOTween.To(() => shownProgress, SetBar, targetProgress, barTweenDuration)
            .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
    }

    /// <summary>Gọi ngay trước khi cho scene mới vào: scene vào xong thì mờ dần rồi tự huỷ.</summary>
    public void HideWhenSceneLoaded() => SceneManager.sceneLoaded += OnSceneLoaded;

    /// <summary>Mờ dần rồi tự huỷ (dùng cho chuyển cảnh không đổi scene).</summary>
    public void Hide()
    {
        if (canvasGroup == null) { Destroy(gameObject); return; }
        canvasGroup.blocksRaycasts = false;
        canvasGroup.DOFade(0f, fadeOutDuration).SetUpdate(true).SetLink(gameObject)
            .OnComplete(() => Destroy(gameObject));
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Hide();
    }

    // Phần chưa đầy bị RectMask2D che từ bên phải, nên sprite BarFill không bị bóp méo
    private void SetBar(float progress)
    {
        shownProgress = progress;
        if (barMask == null) return;
        float width = barMask.rectTransform.rect.width;
        barMask.padding = new Vector4(0f, 0f, (1f - progress) * width, 0f);
    }

    // "Loading." -> "Loading.." -> "Loading..." -> "Loading." ...
    // Chấm chưa tới lượt vẫn có nhưng trong suốt, nên chữ không bị xô qua lại khi căn giữa
    private IEnumerator AnimateDots()
    {
        var wait = new WaitForSecondsRealtime(dotInterval);
        int dots = 1;
        while (true)
        {
            label.text = baseText + new string('.', dots) +
                         (dots < maxDots ? "<alpha=#00>" + new string('.', maxDots - dots) : "");
            dots = dots % maxDots + 1;
            yield return wait;
        }
    }
}
