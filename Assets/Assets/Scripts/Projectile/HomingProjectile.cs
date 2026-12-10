using System;
using UnityEngine;

public class HomingProjectile : MonoBehaviour
{
    private const int FragmentCount = 5;
    private const float FragmentScale = 0.45f;
    private const float FragmentDamageMultiplier = 0.3f;

    private GameObject Source;
    private IDamageable Target;
    [SerializeField] private float Damage;
    [SerializeField] private GameObject ExplodeEffect;
    [SerializeField, Min(0f)] private float reflectedDamageOverride;
    [SerializeField] private bool restoreStaminaOnFragmentBlock;
    [SerializeField, Min(0f)] private float eyeExplosionDamage;
    [SerializeField, Min(0f)] private float eyeExplosionRadius = 3f;
    [SerializeField, Min(0f)] private float chargedEyeWindup;

    [Header("Bay")]
    [SerializeField] private float Speed = 5f;
    [Tooltip("Tốc độ bẻ hướng (độ/giây). Lớn: bám sát khó né. Nhỏ: bay vòng cung, lách người là né được")]
    [SerializeField] private float TurnSpeed = 180f;
    [Tooltip("Phải khớp isoYScale của PlayerMovement để tốc độ trên màn hình giống nhau")]
    [SerializeField] private float isoYScale = 0.5f;
    [Tooltip("Bay quá lâu không trúng thì tự huỷ")]
    [SerializeField] private float MaxLifetime = 5f;
    [Tooltip("Layer trúng được: thân player và khiên (Player, Shield). KHÔNG tick layer hitbox đòn đánh")]
    [SerializeField] private LayerMask HitMask;
    private bool hasHit;
    private bool knockbackOnHit;
    private bool unblockable;
    public event Action<bool> BlockResolved;
    private float extraBlockStaminaCost;
    private Action onReflected;
    private bool isFragment;
    private float fragmentArmedAt;
    private bool reflected;
    private BaseEnemy attackBoss;
    private float expiresAt;
    private Collider2D returnCollider;
    [Header("Xoay sprite theo hướng bay")]
    [SerializeField] private bool RotateToVelocity = true;
    [Tooltip("Sprite vẽ chĩa lên (trục Y) thì -90, chĩa sang phải (trục X) thì 0")]
    [SerializeField] private float SpriteAngleOffset = -90f;

    private Transform targetTransform;
    private Vector2 dir = Vector2.up; // hướng bay trên màn hình (trước khi ép iso), độ dài 1

    void Start()
    {
        // Target được gán ngay sau Instantiate, nên tới Start đã có
        Component c = Target as Component;
        if (c != null) targetTransform = c.transform;

        // Ban đầu chĩa thẳng về phía mục tiêu
        if (!isFragment && targetTransform != null) dir = ToScreenDir(targetTransform.position - transform.position, dir);
        expiresAt = Time.time + MaxLifetime;
    }

    void Update()
    {
        if (Time.time >= expiresAt)
        {
            hasHit = true;
            ResolveBlock(false);
            Destroy(gameObject);
            return;
        }

        // Mục tiêu còn sống: bẻ dần hướng bay về phía nó, tối đa TurnSpeed độ mỗi giây.
        // Mục tiêu biến mất (chết, bị tắt): bay thẳng tiếp theo hướng cuối cùng
        if (targetTransform != null && targetTransform.gameObject.activeInHierarchy)
        {
            Vector3 aimPoint = returnCollider != null ? returnCollider.bounds.center : targetTransform.position;
            Vector2 want = ToScreenDir(aimPoint - transform.position, dir);
            dir = Vector3.RotateTowards(dir, want, TurnSpeed * Mathf.Deg2Rad * Time.deltaTime, 0f);
        }

        Vector2 velocity = IsoDirection.ToIso(dir, isoYScale) * Speed;
        transform.position += (Vector3)(velocity * Time.deltaTime);

        if (RotateToVelocity && velocity.sqrMagnitude > 0.000001f)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg + SpriteAngleOffset);
    }
    public void Init(GameObject source, IDamageable target, bool knockbackOnHit = false)
    {
        Source = source;
        Target = target;
        this.knockbackOnHit = knockbackOnHit;
        attackBoss = source != null ? source.GetComponent<BaseEnemy>() : null;
        attackBoss?.TrackAttack(gameObject);
    }

    public void MakeUnblockable()
    {
        unblockable = true;
        Damage *= 2f;
        var red = new Color(1f, 0.08f, 0.08f);
        foreach (var trail in GetComponentsInChildren<TrailRenderer>())
        {
            trail.startColor = red;
            trail.endColor = new Color(0.65f, 0.02f, 0.02f);
        }
        foreach (var particles in GetComponentsInChildren<ParticleSystem>())
        {
            var main = particles.main;
            main.startColor = red;
            particles.Clear(false);
        }
        if (TryGetComponent(out BossAttackTint tint))
            tint.Apply(new Color(0.40f, 0.01f, 0.02f), red);
    }

    internal void SetReflectionFollowUp(float staminaSurcharge, Action onSuccessfulReflection)
    {
        extraBlockStaminaCost = staminaSurcharge;
        onReflected = onSuccessfulReflection;
    }

    private void ResolveBlock(bool blocked)
    {
        var resolved = BlockResolved;
        BlockResolved = null;
        resolved?.Invoke(blocked);
    }
    // Đổi khoảng cách world sang hướng màn hình (bỏ phần ép dọc của iso), để bẻ hướng đều mọi phía
    private Vector2 ToScreenDir(Vector3 worldDelta, Vector2 fallback)
    {
        Vector2 d = new Vector2(worldDelta.x, worldDelta.y / isoYScale);
        return d.sqrMagnitude > 0.000001f ? d.normalized : fallback;
    }

    private void OnTriggerEnter2D(Collider2D collision) => TryHit(collision);

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (isFragment || reflected) TryHit(collision);
    }

    private void TryHit(Collider2D collision)
    {
        if (hasHit || targetTransform == null || (isFragment && Time.time < fragmentArmedAt)) return;
        if (reflected)
        {
            bool validCollider = returnCollider != null
                ? collision == returnCollider
                : collision.gameObject.layer == LayerMask.NameToLayer("Enemy");
            if (validCollider && collision.GetComponentInParent<IDamageable>() == Target)
            {
                hasHit = true;
                Target.TakeDamage(Damage, Source);
                FinishImpact();
            }
            return;
        }

        if (TryExplodeOnEye(collision)) return;

        // Hitbox nhát chém cũng là con của player nhưng nằm layer khác: bỏ qua, không tính là trúng người
        if ((HitMask.value & (1 << collision.gameObject.layer)) == 0) return;
        if (unblockable && collision.gameObject.layer == LayerMask.NameToLayer("Shield")) return;
        // InParent để khiên (con của Player) tìm được PlayerHP ở object cha
        if (collision.GetComponentInParent<IDamageable>() == Target)
        {
            hasHit = true; // Destroy chờ tới cuối frame: chặn lần chạm thứ 2 (khiên + thân cùng lúc)
            var playerHealth = Target as PlayerHP;
            float previousHealth = playerHealth != null ? playerHealth.CurrentHealth : 0f;
            if (playerHealth != null)
            {
                bool canCounter = playerHealth.ReceiveHit(Damage, Source, blockable: !unblockable,
                    restoreStaminaOnBlock: isFragment && restoreStaminaOnFragmentBlock,
                    extraBlockStaminaCost: extraBlockStaminaCost);
                ResolveBlock(canCounter);
                if (canCounter && ReflectToShooter(playerHealth.gameObject))
                {
                    var followUp = onReflected;
                    onReflected = null;
                    followUp?.Invoke();
                    return;
                }
            }
            else
            {
                ResolveBlock(false);
                Target.TakeDamage(Damage, Source);
            }
            if (knockbackOnHit && playerHealth != null && playerHealth.CurrentHealth < previousHealth &&
                playerHealth.TryGetComponent(out PlayerController player) && !player.IsDead)
            {
                player.Movement.KnockBack(IsoDirection.ToIso(dir, isoYScale),
                    isFragment ? 6f : 9f, isFragment ? 0.12f : 0.18f);
            }
            FinishImpact();
        }
    }

    private bool TryExplodeOnEye(Collider2D collision)
    {
        if (eyeExplosionDamage <= 0f || Source == null) return false;
        var eye = collision.GetComponentInParent<EarthEye>();
        if (eye == null || eye.Boss == null || eye.Boss.gameObject != Source) return false;

        hasHit = true;
        ResolveBlock(false);
        Vector3 center = collision.bounds.center;
        if (chargedEyeWindup > 0f && eye.TryChargeImpact(center, chargedEyeWindup,
            eyeExplosionDamage, ExplodeEffect, transform.localScale))
        {
            Destroy(gameObject);
            return true;
        }
        if (Target is PlayerHP player &&
            ((Vector2)(targetTransform.position - center)).sqrMagnitude <= eyeExplosionRadius * eyeExplosionRadius)
            player.ReceiveHit(eyeExplosionDamage, Source, blockable: false);
        FinishImpact(center);
        return true;
    }

    private bool ReflectToShooter(GameObject blocker)
    {
        if (Source == null || !Source.activeInHierarchy ||
            !(Source.GetComponentInParent<IDamageable>() is Component shooter)) return false;

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        foreach (Collider2D collider in shooter.GetComponentsInChildren<Collider2D>())
        {
            if (!collider.enabled || collider.gameObject.layer != enemyLayer) continue;
            returnCollider = collider;
            break;
        }
        if (returnCollider == null) return false;

        Source = blocker;
        Target = (IDamageable)shooter;
        targetTransform = shooter.transform;
        Damage = reflectedDamageOverride > 0f ? reflectedDamageOverride : isFragment ? 5f : 10f;
        reflected = true;
        hasHit = false;
        expiresAt = Time.time + 5f;
        dir = ToScreenDir(returnCollider.bounds.center - transform.position, -dir);
        return true;
    }

    private void FinishImpact(Vector3? position = null)
    {
        if (!isFragment && ExplodeEffect != null)
        {
            GameObject explode = Instantiate(ExplodeEffect, position ?? transform.position, Quaternion.identity);
            explode.transform.localScale = transform.localScale;
            attackBoss?.TrackAttack(explode);
            Destroy(explode, 1f);
        }
        Destroy(gameObject);
    }

    public void LaunchSmallVolley(Vector2 targetPosition)
    {
        if (isFragment) return;
        Vector2 aim = ToScreenDir(targetPosition - (Vector2)transform.position, dir);
        float centerAngle = Mathf.Atan2(aim.y, aim.x);
        for (int i = 0; i < FragmentCount; i++)
        {
            float angle = centerAngle + (i - (FragmentCount - 1) * 0.5f) * 20f * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector3 offset = IsoDirection.ToIso(direction, isoYScale) * 0.6f;
            HomingProjectile fragment = Instantiate(this, transform.position + offset, transform.rotation);
            fragment.Init(Source, Target, knockbackOnHit);
            fragment.attackBoss = attackBoss;
            attackBoss?.TrackAttack(fragment.gameObject);
            fragment.isFragment = true;
            fragment.dir = direction;
            fragment.fragmentArmedAt = Time.time + 0.12f;
            fragment.Damage *= FragmentDamageMultiplier;
            fragment.Speed *= 0.65f;
            fragment.MaxLifetime = 2.5f;
            fragment.transform.localScale = transform.localScale * FragmentScale;
        }
    }
}
