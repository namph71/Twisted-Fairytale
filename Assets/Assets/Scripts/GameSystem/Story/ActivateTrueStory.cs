using System.Collections;
using UnityEngine;

/// <summary>
/// Gắn lên boss cuối.
/// - Distorted: boss chết (bị tắt) thì báo StoryManager chuyển sang góc nhìn thật.
/// - TrueStory: boss đã thành companion, tự tắt mỗi khi bị bật lên.
/// - Finished: boss xuất hiện và hồi sinh bình thường như mọi enemy khác.
/// </summary>
public class ActivateTrueStory : MonoBehaviour
{
    private static bool isQuitting;

    private void Awake()
    {
        Application.quitting += () => isQuitting = true;
    }

    private void OnDisable()
    {
        // Thoát game, đổi scene: bỏ qua. Chỉ ở Distorted thì boss chết mới mở góc nhìn thật
        if (isQuitting || !gameObject.scene.isLoaded) return;
        if (StoryManager.Instance == null || StoryManager.Instance.Phase != StoryPhase.Distorted) return;
        StoryManager.Instance.EnterTrueStory();
    }

    private static bool IsTrueStory =>
        StoryManager.Instance != null && StoryManager.Instance.Phase == StoryPhase.TrueStory;
}