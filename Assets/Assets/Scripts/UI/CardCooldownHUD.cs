using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gắn lên object chứa các ô hồi chiêu (dưới 2 bình máu/stamina, có Horizontal Layout Group).
/// Thẻ có hồi chiêu (Opening Strike) hoặc buff có thời hạn (Mirror Step) được 1 ô. Ô CHỈ HIỆN khi đang đếm giờ.
/// </summary>
public class CardCooldownHUD : MonoBehaviour
{
    [SerializeField] private CardCooldownSlot slotPrefab;

    private readonly List<CardCooldownSlot> slots = new List<CardCooldownSlot>();

    private void Awake() => CardEffectManager.EffectsChanged += Rebuild;
    private void OnDestroy() => CardEffectManager.EffectsChanged -= Rebuild;
    private void Start() => Rebuild(); // manager có thể đã dựng xong trước khi HUD đăng ký

    // Ô bị tắt thì Update của nó không chạy, nên HUD bật/tắt hộ
    private void Update()
    {
        foreach (CardCooldownSlot slot in slots)
        {
            if (slot == null || slot.Effect == null) continue;
            bool cooling = slot.Effect.TimerRemaining > 0f;
            if (slot.gameObject.activeSelf != cooling) slot.gameObject.SetActive(cooling);
        }
    }

    private void Rebuild()
    {
        // Destroy chỉ xoá ở cuối frame: tắt ngay để Layout Group không xếp ô cũ chung với ô mới (bị bung ra)
        foreach (CardCooldownSlot slot in slots)
        {
            if (slot == null) continue;
            slot.gameObject.SetActive(false);
            Destroy(slot.gameObject);
        }
        slots.Clear();
        if (CardEffectManager.Instance == null) return;

        foreach (CardEffect effect in CardEffectManager.Instance.Effects)
        {
            if (effect == null || !effect.ShowsTimer) continue;
            CardCooldownSlot slot = Instantiate(slotPrefab, transform);
            slot.Setup(effect);
            slot.gameObject.SetActive(effect.TimerRemaining > 0f); // vừa sinh ra mà đang sẵn sàng thì ẩn luôn
            slots.Add(slot);
        }
    }
}