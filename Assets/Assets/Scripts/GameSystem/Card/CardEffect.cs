using UnityEngine;

/// <summary>
/// Gốc của mọi hiệu ứng Marginalia, giống BaseBossAbility.
/// Mỗi hiệu ứng = 1 prefab có 1 component con của class này. CardEffectManager sinh prefab khi người chơi có thẻ.
/// Hiệu ứng chỉ override hook nó cần, hook còn lại mặc định không làm gì.
/// </summary>
public abstract class CardEffect : MonoBehaviour
{
    [Header("Chỉ số chung (hiệu ứng nào không dùng thì để 0)")]
    [SerializeField] protected float damage;
    [Tooltip("Cộng thêm cho mỗi Mastery (tổng số cấp vũ khí đã lên)")]
    [SerializeField] protected float damagePerMastery;
    [Tooltip("Giây. 0 = không có hồi chiêu")]
    [SerializeField] protected float cooldown;

    public CardData Card { get; private set; }
    protected PlayerController Player => PlayerController.Instance;

    private float readyTime;

    public void Init(CardData card)
    {
        Card = card;
        OnInit();
    }

    protected virtual void OnInit() { }

    // ===== Tiện ích =====

    /// <summary>damage + damagePerMastery × Mastery, tính lại mỗi lần gọi nên lên cấp là tăng ngay.</summary>
    protected float Damage => damage + damagePerMastery * Mastery;

    protected bool IsReady => Time.time >= readyTime;
    protected void StartCooldown() => readyTime = Time.time + cooldown;

    // Cho UI hồi chiêu đọc
    // Mặc định = hồi chiêu; thẻ buff (MirrorStep) override thành thời gian buff
    public virtual bool ShowsTimer => cooldown > 0f;
    public virtual float TimerTotal => cooldown;
    public virtual float TimerRemaining => Mathf.Max(0f, readyTime - Time.time);

    /// <summary>Giống dòng Mastery trên bảng Stats: tổng (cấp - 1) của mọi vũ khí.</summary>
    public static int Mastery
    {
        get
        {
            if (SaveManager.Instance == null || SaveManager.Instance.Data?.WeaponLevels == null) return 0;
            int total = 0;
            foreach (WeaponLevel w in SaveManager.Instance.Data.WeaponLevels) total += Mathf.Max(0, w.Level - 1);
            return total;
        }
    }

    // ===== Hook (CardEffectManager gọi) =====

    /// <summary>Trước khi đòn của player trúng quái: trả về sát thương mới.</summary>
    public virtual float ModifyDamage(IDamageable target, float dmg) => dmg;

    /// <summary>Sau khi đòn của player đã gây sát thương lên quái.</summary>
    public virtual void OnHitEnemy(IDamageable target, float dealt) { }

    /// <summary>Khi tính hồi chiêu ultimate: trả về hồi chiêu mới.</summary>
    public virtual float ModifyUltimateCooldown(float cd) => cd;

    /// <summary>Khi player perfect dodge.</summary>
    public virtual void OnPerfectDodge() { }
}