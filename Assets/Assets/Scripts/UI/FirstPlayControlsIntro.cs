using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public sealed class FirstPlayControlsIntro : MonoBehaviour
{
    [Serializable]
    private struct Step
    {
        public RectTransform Target;
        public string Title;
        public string Description;
    }

    [SerializeField] private Font font;
    [SerializeField] private Step[] steps;

    private const float StepDuration = 2f;
    private const float Margin = 12f;
    private static readonly Color Gold = new Color32(244, 202, 118, 255);
    private readonly Vector3[] corners = new Vector3[4];

    private RectTransform overlay;
    private RectTransform frame;
    private RectTransform controlTag;
    private Text title;
    private Text description;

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

    private IEnumerator Start()
    {
#if UNITY_EDITOR
        if (Map2BossTest.IsRunning) yield break;
        bool replayRequested = UnityEditor.SessionState.GetBool(ReplayRequestedKey, false) ||
            System.IO.File.Exists(ReplayRequestPath);
        if (replayRequested)
        {
            ResetSeenFlag();
            Debug.Log("[Controls Intro] Đã đặt cờ về 0 trong Unity trước khi hiển thị.", this);
        }
        else if (AlreadySeen)
        {
            Debug.Log("[Controls Intro] Bỏ qua vì cờ đã xem đang bằng 1.", this);
            yield break;
        }
#else
        if (AlreadySeen) yield break;
#endif

        // Let the gameplay canvas lay out after the transition before positioning the first tag.
        while (!CanShow) yield return null;
        yield return null;
        foreach (Step step in steps)
        {
            if (step.Target == null || !step.Target.gameObject.activeInHierarchy) continue;
            if (overlay == null)
            {
                CreateOverlay();
                Canvas.ForceUpdateCanvases();
#if UNITY_EDITOR
                Debug.Log("[Controls Intro] Bắt đầu hiển thị hướng dẫn trong GameScene.", this);
#endif
            }

            title.text = step.Title;
            description.text = step.Description;
            float elapsed = 0f;
            while (step.Target != null && step.Target.gameObject.activeInHierarchy && elapsed < StepDuration)
            {
                bool visible = CanShow;
                overlay.gameObject.SetActive(visible);
                if (visible)
                {
                    PlaceTag(step.Target);
                    elapsed += Time.unscaledDeltaTime;
                }

                yield return null;
            }
        }

        if (overlay != null)
        {
            PlayerPrefs.SetInt(SaveKeys.ControlsIntroSeen, 1);
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseBool(ReplayRequestedKey);
            if (System.IO.File.Exists(ReplayRequestPath)) System.IO.File.Delete(ReplayRequestPath);
            Debug.Log("[Controls Intro] Đã hoàn tất hướng dẫn và lưu cờ bằng 1.", this);
#endif
            RemoveOverlay();
        }
    }

    private static bool AlreadySeen => PlayerPrefs.GetInt(SaveKeys.ControlsIntroSeen) != 0;

    private void OnDisable()
    {
        StopAllCoroutines();
        RemoveOverlay();
    }

    private void RemoveOverlay()
    {
        if (overlay == null) return;
        Destroy(overlay.gameObject);
        overlay = null;
    }

    private void CreateOverlay()
    {
        overlay = new GameObject("First Play Controls", typeof(RectTransform))
            .GetComponent<RectTransform>();
        overlay.SetParent(transform, false);
        overlay.SetAsLastSibling();
        overlay.pivot = new Vector2(0.5f, 0.5f);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;

        frame = new GameObject("Control Highlight", typeof(RectTransform)).GetComponent<RectTransform>();
        frame.SetParent(overlay, false);
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
        for (int side = 0; side < 2; side++)
        {
            RectTransform horizontal = AddImage(frame, "Horizontal Edge", Gold);
            horizontal.anchorMin = new Vector2(0f, side);
            horizontal.anchorMax = new Vector2(1f, side);
            horizontal.pivot = new Vector2(0.5f, side);
            horizontal.sizeDelta = new Vector2(0f, 3f);

            RectTransform vertical = AddImage(frame, "Vertical Edge", Gold);
            vertical.anchorMin = new Vector2(side, 0f);
            vertical.anchorMax = new Vector2(side, 1f);
            vertical.pivot = new Vector2(side, 0.5f);
            vertical.sizeDelta = new Vector2(3f, 0f);
        }

        controlTag = AddImage(overlay, "Control Tag", new Color32(22, 19, 31, 249));
        controlTag.anchorMin = controlTag.anchorMax = new Vector2(0.5f, 0.5f);
        title = AddText("Title", 27, Gold, FontStyle.Bold, new Vector2(12f, -7f), new Vector2(-12f, -42f));
        description = AddText("Description", 23, Color.white, FontStyle.Normal,
            new Vector2(12f, -42f), new Vector2(-12f, -106f));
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

        frame.anchoredPosition = (min + max) * 0.5f;
        frame.sizeDelta = max - min + Vector2.one * 10f;

        Rect bounds = overlay.rect;
        controlTag.sizeDelta = new Vector2(Mathf.Min(435f, bounds.width - 2f * Margin), 112f);
        Vector2 half = controlTag.sizeDelta * 0.5f;
        // Bottom controls get a tag above them, and top controls get one below.
        float y = frame.anchoredPosition.y < bounds.center.y
            ? max.y + Margin + half.y
            : min.y - Margin - half.y;
        controlTag.anchoredPosition = new Vector2(
            Mathf.Clamp(frame.anchoredPosition.x, bounds.xMin + half.x + Margin, bounds.xMax - half.x - Margin),
            Mathf.Clamp(y, bounds.yMin + half.y + Margin, bounds.yMax - half.y - Margin));
    }

    private static RectTransform AddImage(Transform parent, string objectName, Color color)
    {
        Image image = new GameObject(objectName, typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image.rectTransform;
    }

    private Text AddText(string objectName, int size, Color color, FontStyle style, Vector2 start, Vector2 end)
    {
        Text label = new GameObject(objectName, typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(controlTag, false);
        label.rectTransform.anchorMin = new Vector2(0f, 1f);
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(start.x, end.y);
        label.rectTransform.offsetMax = new Vector2(end.x, start.y);
        label.font = font;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 16;
        label.resizeTextMaxSize = size;
        label.raycastTarget = false;
        return label;
    }
}
