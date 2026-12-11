using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class ImageCutscene
{
    private const float FadeDuration = 0.6f;      // màn đen phủ vào / tranh hiện dần / mờ dần bao lâu
    private const float HintFadeDuration = 0.35f;
    private const float VoiceVolumeScale = 1.3f;
    private const string HintText = "Tap to continue";

    /// <summary>
    /// Chiếu lần lượt các bức tranh. Từ lúc gọi tới lúc xong đều mượt:
    /// cả lớp phủ hiện dần (game tối dần) -> từng tranh hiện dần / mờ dần -> lớp phủ tan dần (game hiện lại).
    /// </summary>
    /// <param name="hintFont">Font dòng "Tap to continue". Trống = lấy font của chữ Loading trong prefab LoadingScreen</param>
    internal static IEnumerator Play(Transform owner, Texture2D[] frames, float duration,
        float initialBlackDuration = 0f, bool keepLastFrameUntilSceneExit = false,
        int[] automaticFrameIndices = null, TMP_FontAsset hintFont = null)
    {
        if (frames == null || frames.Length == 0) yield break;
        GameObject overlay = CreateOverlay(owner, "Image Cutscene", out RawImage image, out AspectRatioFitter fitter);
        overlay.AddComponent<CutsceneAudio>().Begin(SoundManager.Instance);
        TextMeshProUGUI hint = CreateHint(image.transform.parent, hintFont != null ? hintFont : SharedFont());
        var voices = Resources.Load<CutsceneVoice>("CutsceneVoice");
        var voiceSource = overlay.AddComponent<AudioSource>();
        voiceSource.playOnAwake = false;

        // 1. Lớp phủ (màn đen) hiện dần thay vì bật phụt lên giữa lúc đang chơi
        var group = overlay.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        SetAlpha(image, 0f);
        yield return group.DOFade(1f, FadeDuration).SetUpdate(true).SetLink(overlay).WaitForCompletion();

        if (initialBlackDuration > 0f)
            yield return new WaitForSecondsRealtime(initialBlackDuration);

        int last = LastIndex(frames);
        for (int i = 0; i <= last; i++)
        {
            Texture2D frame = frames[i];
            if (frame == null) continue;
            image.texture = frame;
            fitter.aspectRatio = (float)frame.width / frame.height;
            AudioClip voice = voices?.FindClip(frame);
            if (voice != null)
                voiceSource.PlayOneShot(voice, VoiceVolumeScale);

            // 2. Tranh hiện dần trên nền đen
            yield return image.DOFade(1f, FadeDuration).SetUpdate(true).SetLink(overlay).WaitForCompletion();

            bool advancesAutomatically = voice == null && automaticFrameIndices != null &&
                System.Array.IndexOf(automaticFrameIndices, i) >= 0;
            if (voice != null)
            {
                while (voiceSource.isPlaying) yield return null;
            }
            else
            {
                yield return new WaitForSecondsRealtime(advancesAutomatically ? 1f : duration);
            }

            bool keepFrame = keepLastFrameUntilSceneExit && i == last;
            if (!advancesAutomatically && (!keepFrame || voice != null))
            {
                // Đã xem đủ lâu: hiện "Tap to continue" ở góc trên phải, đợi người chơi bấm
                ShowHint(hint, overlay);
                do { yield return null; }
                while (Keyboard.current?.anyKey.wasPressedThisFrame != true &&
                       Mouse.current?.leftButton.wasPressedThisFrame != true &&
                       Touchscreen.current?.primaryTouch.press.wasPressedThisFrame != true);
                HideHint(hint, overlay);
            }

            // Bức cuối giữ nguyên cho tới khi đổi scene (màn loading sẽ che lên)
            if (keepFrame) yield break;

            // 3. Bức giữa: mờ về đen rồi sang bức kế. Bức cuối: tan cả lớp phủ, game hiện lại luôn
            if (i < last)
                yield return image.DOFade(0f, FadeDuration).SetUpdate(true).SetLink(overlay).WaitForCompletion();
        }

        yield return group.DOFade(0f, FadeDuration).SetUpdate(true).SetLink(overlay).WaitForCompletion();
        Object.Destroy(overlay);
    }

    internal static GameObject CreateOverlay(Transform owner, string name, out RawImage image,
        out AspectRatioFitter fitter)
    {
        EventSystem.current?.SetSelectedGameObject(null);
        var overlay = new GameObject(name, typeof(Canvas), typeof(GraphicRaycaster));
        // A root canvas keeps the overlay above both world and menu canvases.
        if (overlay.scene != owner.gameObject.scene)
            SceneManager.MoveGameObjectToScene(overlay, owner.gameObject.scene);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue - 1;

        var backdrop = new GameObject("Backdrop", typeof(Image)).GetComponent<Image>();
        backdrop.transform.SetParent(overlay.transform, false);
        backdrop.color = Color.black;
        backdrop.rectTransform.anchorMin = Vector2.zero;
        backdrop.rectTransform.anchorMax = Vector2.one;
        backdrop.rectTransform.offsetMin = Vector2.zero;
        backdrop.rectTransform.offsetMax = Vector2.zero;

        var picture = new GameObject("Picture", typeof(RawImage), typeof(AspectRatioFitter));
        picture.transform.SetParent(backdrop.transform, false);
        image = picture.GetComponent<RawImage>();
        image.raycastTarget = false;
        fitter = picture.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        return overlay;
    }

    // Một nguồn font duy nhất cho mọi nơi gọi cutscene (Menu, StoryManager, FinalArena...):
    // chữ Loading trong prefab Resources/LoadingScreen. Đổi font ở prefab là đổi cả dòng "Tap to continue"
    private static TMP_FontAsset sharedFont;
    private static TMP_FontAsset SharedFont()
    {
        if (sharedFont == null)
        {
            var prefab = Resources.Load<LoadingScreenView>("LoadingScreen");
            if (prefab != null) sharedFont = prefab.Font;
        }
        return sharedFont;
    }

    private static int LastIndex(Texture2D[] frames)
    {
        for (int i = frames.Length - 1; i >= 0; i--)
            if (frames[i] != null) return i;
        return -1;
    }

    // Dòng chữ nhỏ ở góc trên phải (câu thoại in sẵn ở dưới tranh), ban đầu ẩn
    private static TextMeshProUGUI CreateHint(Transform parent, TMP_FontAsset font)
    {
        var go = new GameObject("Continue Hint", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.SetAsLastSibling(); // vẽ trên bức tranh
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-48f, -36f);
        rect.sizeDelta = new Vector2(520f, 70f);

        var text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = HintText;
        text.fontSize = 36f;
        text.alignment = TextAlignmentOptions.TopRight;
        text.color = new Color(1f, 0.9f, 0.7f, 0f);
        text.raycastTarget = false;
        return text;
    }

    // Hiện dần rồi nhấp nháy nhẹ để người chơi để ý
    private static void ShowHint(TextMeshProUGUI hint, GameObject link)
    {
        hint.DOKill();
        hint.DOFade(1f, HintFadeDuration).SetUpdate(true).SetLink(link)
            .OnComplete(() => hint.DOFade(0.45f, 0.9f).SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine).SetUpdate(true).SetLink(link));
    }

    private static void HideHint(TextMeshProUGUI hint, GameObject link)
    {
        hint.DOKill();
        hint.DOFade(0f, HintFadeDuration * 0.5f).SetUpdate(true).SetLink(link);
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }
}
