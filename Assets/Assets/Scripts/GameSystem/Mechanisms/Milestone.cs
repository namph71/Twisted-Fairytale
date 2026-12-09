using UnityEngine;

public class Milestone : MonoBehaviour
{
    public string id;
    public string displayName;
    public bool unlockedByDefault;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite distortedSprite;
    [SerializeField] private Sprite trueSprite;

    private void Start()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        ApplySprite(CurrentPhase());
        if (StoryManager.Instance != null) StoryManager.Instance.PhaseChanged += ApplySprite;

        if (unlockedByDefault) MilestoneManager.Instance.Unlock(this);
    }

    private void OnDestroy()
    {
        if (StoryManager.Instance != null) StoryManager.Instance.PhaseChanged -= ApplySprite;
    }

    // Ưu tiên StoryManager, scene không có thì đọc thẳng từ save
    private static StoryPhase CurrentPhase()
    {
        if (StoryManager.Instance != null) return StoryManager.Instance.Phase;
        if (SaveManager.Instance != null && SaveManager.Instance.Data != null)
            return (StoryPhase)SaveManager.Instance.Data.StoryPhase;
        return StoryPhase.Distorted;
    }

    private void ApplySprite(StoryPhase phase)
    {
        if (spriteRenderer == null) return;
        Sprite sprite = phase == StoryPhase.Distorted ? distortedSprite : trueSprite;
        if (sprite != null) spriteRenderer.sprite = sprite; // ô nào để trống thì giữ sprite đang có
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (!MilestoneManager.Instance.IsUnlocked(this)) return;
        if (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out PlayerController _))
            TeleportPanel.Instance.Open(this);
    }

    private void OnTriggerExit2D(Collider2D col)
    {
        if (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out PlayerController _))
            TeleportPanel.Instance.Close();
    }
}