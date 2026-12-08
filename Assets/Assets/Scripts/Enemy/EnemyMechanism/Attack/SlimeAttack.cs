using System.Collections;
using UnityEngine;

/// <summary>
/// Gắn lên BiteRange của BigSlime (THAY cho Bite, không gắn lên chính con slime).
/// Mỗi lượt tấn công tung xúc xắc:
///   PushChance (mặc định 10%) -> đẩy lùi player ra xa (animation Attack2)
///   còn lại (90%)            -> cắn như slime thường   (animation Attack1)
/// Cách vào lượt giống Bite: player bước vào / đứng trong tầm, hết cooldown thì báo trước rồi ra đòn.
/// </summary>
public class SlimeAttack : MonoBehaviour
{
    [Header("Bite (Attack 1)")]
    [SerializeField] private float BiteDamage;
    [Tooltip("Báo trước bao lâu rồi mới cắn, để player kịp giữ F")]
    [SerializeField] private float BiteWindup = 0.4f;
    [Tooltip("Cắn xong chờ bao lâu mới ra đòn tiếp nếu player vẫn đứng trong tầm")]
    [SerializeField] private float BiteCooldown = 1f;

    [Header("Push (Attack 2)")]
    [Tooltip("Xác suất mỗi lượt là đẩy lùi thay vì cắn")]
    [SerializeField, Range(0f, 1f)] private float PushChance = 0.1f;
    [Tooltip("Sát thương kèm theo cú đẩy. 0 = chỉ đẩy, không mất máu")]
    [SerializeField] private float PushDamage = 0f;
    [Tooltip("Báo trước bao lâu rồi mới đẩy")]
    [SerializeField] private float PushWindup = 0.5f;
    [Tooltip("Đẩy xong chờ bao lâu mới ra đòn tiếp")]
    [SerializeField] private float PushCooldown = 1.5f;
    [Tooltip("Tốc độ văng ra")]
    [SerializeField] private float PushSpeed = 12f;
    [Tooltip("Văng trong bao lâu")]
    [SerializeField] private float PushDuration = 0.3f;
    [Tooltip("Bật: văng có quán tính, chậm dần, chạm tường thì trượt dọc. Tắt: văng thẳng đều")]
    [SerializeField] private bool PushCarryMomentum = true;

    /// <summary>Bắt đầu báo trước 1 đòn. bool = true nếu là đẩy lùi (Attack2), false nếu là cắn (Attack1).</summary>
    public event System.Action<PlayerController, bool> OnAttackStart;

    private BaseEnemy enemy;
    private float nextAttackTime;
    private float lastInRangeTime = -1f;
    private Coroutine attackRoutine;

    private void Awake()
    {
        enemy = GetComponentInParent<BaseEnemy>();
    }

    private void OnDisable()
    {
        // Enemy chết / bị tắt giữa lúc báo trước: huỷ lượt đánh
        attackRoutine = null;
    }

    // Enter: player vừa bước vào tầm thì bắt đầu báo trước
    private void OnTriggerEnter2D(Collider2D collision) => TryAttack(collision);

    // Stay: player đứng yên trong tầm thì cứ hết cooldown là bắt đầu lượt kế
    private void OnTriggerStay2D(Collider2D collision) => TryAttack(collision);

    private void TryAttack(Collider2D collision)
    {
        // Collider chạm vào có thể là con của Player (hitbox, body...): lấy Player qua Rigidbody2D
        if (collision.attachedRigidbody == null ||
            !collision.attachedRigidbody.TryGetComponent(out PlayerController player)) return;
        if (player != enemy.TargetPlayer || player.IsDead) return;

        lastInRangeTime = Time.time; // để lúc ra đòn biết player còn trong tầm không

        if (attackRoutine != null || Time.time < nextAttackTime || enemy.IsDead) return;
        attackRoutine = StartCoroutine(AttackRoutine(player));
    }

    private IEnumerator AttackRoutine(PlayerController player)
    {
        bool push = Random.value < PushChance;

        enemy.StopToAttack();
        OnAttackStart?.Invoke(player, push);
        yield return new WaitForSeconds(push ? PushWindup : BiteWindup);

        nextAttackTime = Time.time + (push ? PushCooldown : BiteCooldown); // chặn ra đòn nhiều lần trong 1 lượt
        attackRoutine = null;

        // Player đã chạy ra khỏi tầm trong lúc báo trước thì trượt
        bool stillInRange = Time.time - lastInRangeTime <= 0.1f;
        if (!stillInRange || enemy.IsDead || player == null || player.IsDead) yield break;

        float damage = push ? PushDamage : BiteDamage;
        if (damage > 0f && player.TryGetComponent(out IDamageable target))
            target.TakeDamage(damage, enemy.gameObject);

        if (push && !player.IsDead) Push(player);
    }

    // Văng player theo hướng từ slime ra player, tính theo tỉ lệ isometric để nhìn trên màn hình đúng hướng
    private void Push(PlayerController player)
    {
        if (!player.TryGetComponent(out PlayerMovement movement))
        {
            Debug.LogWarning("[SlimeAttack] Không tìm thấy PlayerMovement trên Player, không đẩy được", this);
            return;
        }

        Vector2 worldDir = player.Rb.position - (Vector2)enemy.transform.position;
        float iso = movement.IsoYScale;
        Vector2 screenDir = new Vector2(worldDir.x, worldDir.y / iso);
        if (screenDir.sqrMagnitude < 0.000001f) screenDir = Vector2.down; // đứng trùng chỗ: văng xuống dưới

        Vector2 pushDir = IsoDirection.ToIso(screenDir.normalized, iso);
        movement.KnockBack(pushDir, PushSpeed, PushDuration, PushCarryMomentum);
    }
}