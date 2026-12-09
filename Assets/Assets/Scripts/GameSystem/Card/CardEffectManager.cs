using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gắn lên Player. Đọc UserData.OwnedCards, sinh prefab hiệu ứng của từng thẻ làm con của object này.
/// Code combat chỉ cần gọi các hàm static bên dưới, không cần biết có những hiệu ứng nào.
/// </summary>
public class CardEffectManager : MonoBehaviour
{
    public static CardEffectManager Instance { get; private set; }

    [Tooltip("Kéo TẤT CẢ asset CardData vào đây (giống MarginaliaPanel)")]
    [SerializeField] private List<CardData> allCards = new List<CardData>();
    private readonly List<CardEffect> effects = new List<CardEffect>();
    public IReadOnlyList<CardEffect> Effects => effects;
    /// <summary>Danh sách hiệu ứng vừa đổi (load save, mua thẻ). UI hồi chiêu nghe để dựng lại.</summary>
    public static event Action EffectsChanged;
    private void Awake()
    {
        Instance = this;
        if (SaveManager.Instance != null) SaveManager.Instance.OnDataLoaded += HandleDataLoaded;
        HitDealer.PlayerHitEnemy += NotifyHitEnemy; // đòn của player trúng quái -> báo cho mọi thẻ
    }

    private void Start()
    {
        Rebuild();
        // Perfect dodge của player -> báo cho mọi thẻ (MirrorStep...)
        if (PlayerController.Instance != null) PlayerController.Instance.PerfectDodged += NotifyPerfectDodge;
    }

    private void OnDestroy()
    {
        if (PlayerController.Instance != null) PlayerController.Instance.PerfectDodged -= NotifyPerfectDodge;
        if (SaveManager.Instance != null) SaveManager.Instance.OnDataLoaded -= HandleDataLoaded;
        HitDealer.PlayerHitEnemy -= NotifyHitEnemy;
        if (Instance == this) Instance = null;
    }

    private void HandleDataLoaded(UserData _) => Rebuild();

    private void Rebuild()
    {
        foreach (CardEffect e in effects) if (e != null) Destroy(e.gameObject);
        effects.Clear();

        if (SaveManager.Instance?.Data?.OwnedCards == null) return;
        foreach (string id in SaveManager.Instance.Data.OwnedCards)
            Add(allCards.Find(c => c != null && c.Id == id));
        EffectsChanged?.Invoke(); // có cả trường hợp xoá hết (New Game)
    }

    /// <summary>Sinh hiệu ứng của thẻ. MarginaliaPanel gọi ngay khi mua.</summary>
    public void Add(CardData card)
    {
        if (card == null || card.EffectPrefab == null) return;
        if (effects.Exists(e => e.Card == card)) return; // không sinh trùng

        CardEffect effect = Instantiate(card.EffectPrefab, transform);
        effect.Init(card);
        effects.Add(effect);
        EffectsChanged?.Invoke();
    }

    // ===== Hook: gọi từ code combat. Không có manager (scene test) thì trả nguyên giá trị =====

    public static float ModifyDamage(IDamageable target, float damage)
    {
        if (Instance == null) return damage;
        foreach (CardEffect e in Instance.effects) damage = e.ModifyDamage(target, damage);
        return damage;
    }

    public static void NotifyHitEnemy(IDamageable target, float dealt)
    {
        if (Instance == null) return;
        foreach (CardEffect e in Instance.effects) e.OnHitEnemy(target, dealt);
    }

    public static float ModifyUltimateCooldown(float cooldown)
    {
        if (Instance == null) return cooldown;
        foreach (CardEffect e in Instance.effects) cooldown = e.ModifyUltimateCooldown(cooldown);
        return cooldown;
    }

    public static void NotifyPerfectDodge()
    {
        if (Instance == null) return;
        foreach (CardEffect e in Instance.effects) e.OnPerfectDodge();
    }
}