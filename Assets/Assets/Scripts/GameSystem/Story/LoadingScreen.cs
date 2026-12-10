using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class LoadingScreen
{
    [Serializable]
    internal sealed class Artwork
    {
        public Texture2D Background;
        public Texture2D[] ProgressImages;
    }

    private const float StageDuration = 0.22f;
    private static GameObject overlay;
    internal static bool IsVisible => overlay != null;

    internal static IEnumerator LoadScene(Transform owner, Artwork artwork, string sceneName)
    {
        GameObject screen = Show(owner, artwork, out RawImage progressImage);
        if (screen == null)
        {
            yield return SceneManager.LoadSceneAsync(sceneName);
            yield break;
        }

        SetStage(progressImage, artwork, 0);
        float stageReadyAt = Time.realtimeSinceStartup + StageDuration;
        yield return null;

        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
        if (load == null)
        {
            UnityEngine.Object.Destroy(screen);
            yield break;
        }

        load.allowSceneActivation = false;
        // Unity reserves the last tenth of AsyncOperation progress for scene activation.
        while (load.progress < 0.9f * 0.5f || Time.realtimeSinceStartup < stageReadyAt)
            yield return null;

        SetStage(progressImage, artwork, 1);
        stageReadyAt = Time.realtimeSinceStartup + StageDuration;
        while (load.progress < 0.9f * 0.9f || Time.realtimeSinceStartup < stageReadyAt)
            yield return null;

        SetStage(progressImage, artwork, 2);
        stageReadyAt = Time.realtimeSinceStartup + StageDuration;
        while (load.progress < 0.9f || Time.realtimeSinceStartup < stageReadyAt)
            yield return null;

        load.allowSceneActivation = true;
        yield return load;
    }

    internal static IEnumerator Run(Transform owner, Artwork artwork, Action transition)
    {
        GameObject screen = Show(owner, artwork, out RawImage progressImage);
        if (screen == null)
        {
            transition();
            yield break;
        }

        SetStage(progressImage, artwork, 0);
        yield return new WaitForSecondsRealtime(StageDuration);
        SetStage(progressImage, artwork, 1);
        yield return null;
        transition();
        yield return new WaitForSecondsRealtime(StageDuration);
        SetStage(progressImage, artwork, 2);
        yield return new WaitForSecondsRealtime(StageDuration);
        UnityEngine.Object.Destroy(screen);
    }

    private static void SetStage(RawImage image, Artwork artwork, int stage)
    {
        if (artwork.ProgressImages == null || stage >= artwork.ProgressImages.Length) return;
        Texture2D frame = artwork.ProgressImages[stage];
        if (frame == null) return;

        image.texture = frame;
        image.GetComponent<AspectRatioFitter>().aspectRatio = (float)frame.width / frame.height;
        image.enabled = true;
    }

    private static GameObject Show(Transform owner, Artwork artwork, out RawImage progressImage)
    {
        progressImage = null;
        if (artwork?.Background == null) return null;

        overlay = ImageCutscene.CreateOverlay(owner, "Loading Screen", out RawImage image, out AspectRatioFitter fitter);
        overlay.GetComponent<Canvas>().sortingOrder = short.MaxValue;
        image.texture = artwork.Background;
        fitter.aspectRatio = (float)artwork.Background.width / artwork.Background.height;

        var iconArea = new GameObject("Progress Area", typeof(RectTransform)).GetComponent<RectTransform>();
        iconArea.SetParent(image.transform, false);
        iconArea.anchorMin = new Vector2(0.35f, 0.25f);
        iconArea.anchorMax = new Vector2(0.65f, 0.75f);
        iconArea.offsetMin = Vector2.zero;
        iconArea.offsetMax = Vector2.zero;

        var icon = new GameObject("Progress Image", typeof(RawImage), typeof(AspectRatioFitter));
        icon.transform.SetParent(iconArea, false);
        icon.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        progressImage = icon.GetComponent<RawImage>();
        progressImage.raycastTarget = false;
        progressImage.enabled = false;

        var label = new GameObject("Loading Label", typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(image.transform, false);
        label.rectTransform.anchorMin = new Vector2(0.25f, 0.16f);
        label.rectTransform.anchorMax = new Vector2(0.75f, 0.25f);
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = "Loading…";
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1f, 0.83f, 0.44f);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = 42;
        label.raycastTarget = false;
        return overlay;
    }
}
