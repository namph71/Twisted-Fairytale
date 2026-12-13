using System.Collections.Generic;
using UnityEngine;

public class HitDealer : MonoBehaviour
{
    protected GameObject owner;
    [field: SerializeField] public float damage { get; protected set; }
    [SerializeField] protected LayerMask hitMask;
    public bool RestoresStaminaOnBlock { get; set; }
    private System.Action<PlayerHP> blockCounter;
    private PlayerAttack playerAttack;
    private bool isPlayerAttack;
    private bool isBossAttack;
    private HashSet<BaseEnemy> guardianHits;
    private List<EarthEye> pendingEyeHits;
    private HashSet<IDamageable> alreadyHit = new();
    private readonly HashSet<IDamageable> ignored = new();
    // Bật lại (SetActive true) = một lượt đánh mới: quên ai đã trúng, ai đã né ở lượt trước
    public static event System.Action<IDamageable, float> PlayerHitEnemy;
    protected virtual void OnEnable()
    {
        alreadyHit.Clear();
        ignored.Clear();
    }
    public void Setup(GameObject owner, float damage, LayerMask hitMask)
    {
        blockCounter = null;
        playerAttack = null;
        isPlayerAttack = false;
        isBossAttack = owner != null && (owner.TryGetComponent<BaseBossAbility>(out _) ||
            owner.TryGetComponent<ShadowSwordsman>(out _));
        this.owner = owner; this.damage = damage; this.hitMask = hitMask;
    }

    /// <summary>Đòn có đang gây damage không. DelayedAOEDealer: chỉ sau khi nổ.</summary>
    public virtual bool IsDangerous => true;

    /// <summary>Mục tiêu đã né đòn này (perfect dodge): đòn không trúng nó nữa.</summary>
    public void Ignore(IDamageable target)
    {
        if (target != null) ignored.Add(target);
    }

    public virtual void Init(GameObject owner, float damage, LayerMask hitMask, float lifetime)
    {
        Setup(owner, damage, hitMask);
        if (owner != null && owner.TryGetComponent(out BaseEnemy enemy))
            enemy.TrackAttack(gameObject);
        Destroy(gameObject, lifetime);
    }

    public void InitPlayerAttack(PlayerController player, float rawDamage, float lifetime)
    {
        Init(player.gameObject, rawDamage, player.attackHitMask, lifetime);
        playerAttack = player.Attack;
        isPlayerAttack = true;
        OnPlayerAttackInit();   // cuối InitPlayerAttack
    }

    protected virtual void OnTriggerEnter2D(Collider2D col) => TryHit(col);

    /// <summary>
    /// Kiểm tra layer và không tự đánh mình. Trả về mục tiêu hợp lệ, hoặc null.
    /// Không kiểm tra "đã trúng chưa", để class con (vd: gây damage theo tick) dùng lại.
    /// </summary>
    protected IDamageable GetTarget(Collider2D col)
    {
        if ((hitMask.value & (1 << col.gameObject.layer)) == 0) return null;
        // owner có thể đã bị huỷ (enemy chết trước khi AOE nổ)
        if (owner != null && col.transform.IsChildOf(owner.transform)) return null;

        var target = col.GetComponentInParent<IDamageable>();
        if (target == null || ignored.Contains(target)) return null;

        // Player đang trong i-frame của cú né và đòn này né được: không trúng, kích hoạt perfect dodge
        if (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out PlayerController player) &&
            player.ActiveIFrame != null && player.ActiveIFrame.TryDodge(this)) return null;

        return target;
    }

    /// <summary>
    /// Mỗi mục tiêu chỉ trúng 1 lần trong suốt vòng đời, rồi gây damage.
    /// Class con gọi được (vd: AOE quét vùng lúc nổ). Trả về true nếu trúng.
    /// </summary>
    protected bool TryHit(Collider2D col)
    {
        var target = GetTarget(col);
        if (target == null || !alreadyHit.Add(target)) return false;
        OnHit(target);
        PlayAttackSFX(SoundManager.Instance.Hit_Sound);

        return true;
    }

    protected void PlayAttackSFX(AudioClip clip)
    {
        if (isBossAttack) SoundManager.Instance.PlayBossAbilitySFX(clip);
        else SoundManager.Instance.PlaySFX(clip);
    }
    internal void SetBlockCounter(System.Action<PlayerHP> counter) => blockCounter = counter;

    // Đỡ được khi: đòn có phản đòn khi đỡ (Feather Fang), hoặc đòn KHÔNG nằm ở layer Dodgeable
    // (AOE: chỉ né được, không đỡ được). RestoresStaminaOnBlock (boss orb) KHÔNG làm đòn thành đỡ được,
    // nó chỉ thưởng stamina khi đòn vốn đỡ được bị đỡ trúng
    public virtual bool Blockable => blockCounter != null || gameObject.layer != DodgeableLayer;

    // Tên layer gõ sai / chưa tạo thì NameToLayer trả -1, khi đó MỌI đòn đều thành đỡ được.
    // Báo lỗi đỏ 1 lần để biết ngay thay vì im lặng
    private const string DodgeableLayerName = "Dodgeable";
    private static int dodgeableLayer = int.MinValue;
    private static int DodgeableLayer
    {
        get
        {
            if (dodgeableLayer == int.MinValue)
            {
                dodgeableLayer = LayerMask.NameToLayer(DodgeableLayerName);
                if (dodgeableLayer < 0)
                    Debug.LogError($"[HitDealer] Không có layer tên '{DodgeableLayerName}' (Project Settings > Tags and Layers). " +
                                   "Mọi đòn AOE đang bị coi là đỡ được");
            }
            return dodgeableLayer;
        }
    }

    protected virtual void OnHit(IDamageable target)
    {
        if (isPlayerAttack)
        {
            if (target is EarthEye eye)
            {
                pendingEyeHits ??= new List<EarthEye>();
                pendingEyeHits.Add(eye);
                return;
            }

            if (target is EnemyHP health && health.TryGetComponent(out BaseEnemy boss) &&
                boss.enemyData.UpgradeEarthAttacksBelowHalfHealth)
            {
                guardianHits ??= new HashSet<BaseEnemy>();
                guardianHits.Add(boss);
            }
        }

        ApplyDamage(target);
    }

    private void OnDestroy()
    {
        if (!isPlayerAttack || pendingEyeHits == null || owner == null || !gameObject.scene.isLoaded) return;

        // Chờ hết hitbox để thứ tự callback va chạm không quyết định mắt hay boss bị trừ máu.
        foreach (EarthEye eye in pendingEyeHits)
        {
            if (eye == null || !eye.isActiveAndEnabled || eye.Boss == null ||
                (guardianHits != null && guardianHits.Contains(eye.Boss))) continue;

            ApplyDamage(eye);
        }
    }

    private void ApplyDamage(IDamageable target)
    {
        if (target is PlayerHP) Debug.Log($"[HitDealer] {name} layer={LayerMask.LayerToName(gameObject.layer)} " +
    $"blockable={Blockable} counter={blockCounter != null} orb={RestoresStaminaOnBlock}", this);
        if (playerAttack != null)
        {
            damage = playerAttack.ResolveDamage(damage);
            playerAttack = null;
        }

        if ((RestoresStaminaOnBlock || blockCounter != null) && target is PlayerHP player)
        {
            if (player.ReceiveHit(damage, owner, Blockable, RestoresStaminaOnBlock))
                blockCounter?.Invoke(player);
        }
        else if (isPlayerAttack)
        {
            float dealt = CardEffectManager.ModifyDamage(target, damage);
            target.TakeDamage(dealt, owner, Blockable);
            PlayerHitEnemy?.Invoke(target, dealt);
        }
        else
            target.TakeDamage(damage, owner, Blockable);
    }
    protected virtual void OnPlayerAttackInit() { }
    public void MarkAsPlayerAttack() => isPlayerAttack = true;
    /// <summary>Quên ai đã trúng: lượt đánh mới đánh lại được mục tiêu cũ.</summary>
    public void ClearHits() => alreadyHit.Clear();
}
