using UnityEngine;

/// <summary>
/// Object chỉ tồn tại ở một số giai đoạn câu chuyện.
/// Vd: boss cuối và spawner của nó chỉ tick Distorted, nên sau khi hạ boss sẽ không bao giờ hồi sinh.
/// </summary>
public class ActiveInPhase : MonoBehaviour
{
    [SerializeField] private bool distorted = true;
    [SerializeField] private bool trueStory;
    [SerializeField] private bool finished;

    private void Start()
    {
        if (StoryManager.Instance == null) return;
        StoryManager.Instance.PhaseChanged += Apply;
        Apply(StoryManager.Instance.Phase);
    }

    private void OnDestroy()
    {
        if (StoryManager.Instance != null) StoryManager.Instance.PhaseChanged -= Apply;
    }

    private void Apply(StoryPhase phase)
    {
        bool show = phase switch
        {
            StoryPhase.Distorted => distorted,
            StoryPhase.TrueStory => trueStory,
            StoryPhase.Finished => finished,
            _ => true
        };
        gameObject.SetActive(show);
    }
}