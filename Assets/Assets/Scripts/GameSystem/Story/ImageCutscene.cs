using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class ImageCutscene
{
    internal static IEnumerator Play(Transform owner, Texture2D[] frames, float duration,
        float initialBlackDuration = 0f, bool keepLastFrameUntilSceneExit = false,
        int[] automaticFrameIndices = null)
    {
        if (frames == null || frames.Length == 0) yield break;
        GameObject overlay = CreateOverlay(owner, "Image Cutscene", out RawImage image, out AspectRatioFitter fitter);
        image.enabled = false;
        if (initialBlackDuration > 0f)
            yield return new WaitForSecondsRealtime(initialBlackDuration);
        image.enabled = true;

        for (int i = 0; i < frames.Length; i++)
        {
            Texture2D frame = frames[i];
            if (frame == null) continue;
            image.texture = frame;
            fitter.aspectRatio = (float)frame.width / frame.height;
            bool advancesAutomatically = automaticFrameIndices != null &&
                System.Array.IndexOf(automaticFrameIndices, i) >= 0;
            yield return new WaitForSecondsRealtime(advancesAutomatically ? 1f : duration);

            if (keepLastFrameUntilSceneExit && i == frames.Length - 1) yield break;
            if (advancesAutomatically) continue;

            // Require a new press once this image has had its full display time.
            do { yield return null; }
            while (Keyboard.current?.anyKey.wasPressedThisFrame != true &&
                   Mouse.current?.leftButton.wasPressedThisFrame != true &&
                   Touchscreen.current?.primaryTouch.press.wasPressedThisFrame != true);
        }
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
}
