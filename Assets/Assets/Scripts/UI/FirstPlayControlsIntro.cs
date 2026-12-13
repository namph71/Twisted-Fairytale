using System;
using System.Collections;
using TMPro;
using UnityEngine;

public sealed class FirstPlayControlsIntro : MonoBehaviour
{
    [Serializable]
    private struct Step
    {
        public RectTransform Target;
        public string Title;
        [TextArea] public string Description;
    }

    [SerializeField] private Step[] steps;

    [Header("UI dựng sẵn trong Canvas")]
    [SerializeField] private RectTransform overlay;
    [SerializeField] private RectTransform dimTop;
    [SerializeField] private RectTransform dimBottom;
    [SerializeField] private RectTransform dimLeft;
    [SerializeField] private RectTransform dimRight;
    [SerializeField] private RectTransform frame;
    [SerializeField] private RectTransform controlTag;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text description;

    private const float Margin = 12f;
    private const float FramePadding = 5f;
    // Chạm quá sớm (vd chạm 2 lần liền) không bị tính, tránh lướt qua bước mới
    private const float MinStepTime = 0.3f;
    private readonly Vector3[] corners = new Vector3[4];
    private Coroutine running;
    private bool tapped;
    private bool paused;
    private static bool CanShow => !LoadingScreen.IsVisible && Time.timeScale > 0f &&
        StoryManager.Instance?.BlocksPlayerInput != true;

#if UNITY_EDITOR
    private const string ReplayRequestedKey = "TwistedFairytale.ReplayControlsIntro";
    private const string ReplayRequestPath = "Library/TwistedFairytale.ReplayControlsIntro";

    [UnityEditor.MenuItem("Twisted Fairytale/Replay Controls Intro on Next Entry")]
    private static void ResetIntroForTesting()
    {
        UnityEditor.SessionState.SetBool(ReplayRequestedKey, true);
        ResetSeenFlag();
        Debug.Log("[Controls Intro] Hướng dẫn sẽ hiện khi vào GameScene lần tới.");
    }

    private static void ResetSeenFlag()
    {
        PlayerPrefs.SetInt(SaveKeys.ControlsIntroSeen, 0);
        PlayerPrefs.Save();
    }
#endif

    private static bool AlreadySeen => PlayerPrefs.GetInt(SaveKeys.ControlsIntroSeen) != 0;

    private void Awake() => overlay.gameObject.SetActive(false);

    private void Start()
    {
#if UNITY_EDITOR
        if (Map2BossTest.IsRunning) return;
        bool replayRequested = UnityEditor.SessionState.GetBool(ReplayRequestedKey, false) ||
            System.IO.File.Exists(ReplayRequestPath);
        if (replayRequested) ResetSeenFlag();
        else if (AlreadySeen) return;
#else
        if (AlreadySeen) return;
#endif
        running = StartCoroutine(Play());
    }

    // Nút "?" gọi hàm này (OnClick trong Inspector)
    public void Replay()
    {
        if (running != null) StopCoroutine(running);
        Resume();
        running = StartCoroutine(Play());
    }

    // TapCatcher gọi hàm này (OnClick trong Inspector)
    public void Next() => tapped = true;

    private IEnumerator Play()
    {
        while (!CanShow) yield return null;
        yield return null;

        // Dừng game trong lúc hướng dẫn để người chơi không bị đánh khi đang đọc
        Time.timeScale = 0f;
        paused = true;
        overlay.gameObject.SetActive(true);

        bool shown = false;
        foreach (Step step in steps)
        {
            if (step.Target == null || !step.Target.gameObject.activeInHierarchy) continue;
            shown = true;
            title.text = step.Title;
            description.text = step.Description;
            tapped = false;
            float shownFor = 0f;

            while (step.Target != null && step.Target.gameObject.activeInHierarchy)
            {
                PlaceTag(step.Target);
                shownFor += Time.unscaledDeltaTime;
                if (tapped)
                {
                    if (shownFor >= MinStepTime) break;
                    tapped = false;
                }
                yield return null;
            }
        }

        overlay.gameObject.SetActive(false);
        Resume();
        running = null;
        if (!shown) yield break;

        PlayerPrefs.SetInt(SaveKeys.ControlsIntroSeen, 1);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.SessionState.EraseBool(ReplayRequestedKey);
        if (System.IO.File.Exists(ReplayRequestPath)) System.IO.File.Delete(ReplayRequestPath);
#endif
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        running = null;
        Resume();
        if (overlay != null) overlay.gameObject.SetActive(false);
    }

    private void Resume()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = 1f;
    }
    private void PlaceTag(RectTransform target)
    {
        target.GetWorldCorners(corners);
        Vector2 min = overlay.InverseTransformPoint(corners[0]);
        Vector2 max = min;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 point = overlay.InverseTransformPoint(corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        min -= Vector2.one * FramePadding;
        max += Vector2.one * FramePadding;

        Rect bounds = overlay.rect;
        SetRect(frame, min.x, min.y, max.x, max.y);

        // 4 mảng tối bao quanh lỗ: trên, dưới, trái, phải
        SetRect(dimTop, bounds.xMin, max.y, bounds.xMax, bounds.yMax);
        SetRect(dimBottom, bounds.xMin, bounds.yMin, bounds.xMax, min.y);
        SetRect(dimLeft, bounds.xMin, min.y, min.x, max.y);
        SetRect(dimRight, max.x, min.y, bounds.xMax, max.y);

        Vector2 half = controlTag.rect.size * 0.5f;
        Vector2 center = (min + max) * 0.5f;
        // Nút ở nửa dưới thì ô chữ nằm trên, nút ở nửa trên thì ô chữ nằm dưới
        float y = center.y < bounds.center.y ? max.y + Margin + half.y : min.y - Margin - half.y;
        controlTag.anchoredPosition = new Vector2(
            Mathf.Clamp(center.x, bounds.xMin + half.x + Margin, bounds.xMax - half.x - Margin),
            Mathf.Clamp(y, bounds.yMin + half.y + Margin, bounds.yMax - half.y - Margin));
    }

    private static void SetRect(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
        rect.sizeDelta = new Vector2(Mathf.Max(0f, xMax - xMin), Mathf.Max(0f, yMax - yMin));
    }
}