using System;
using System.Collections;
using UnityEngine;

public class EnemyHP : MonoBehaviour, IDamageable, IHealth
{
    private const float EnrageHealthFraction = 0.5f;
    private const float HurtFlashDuration = 0.15f;
    private static readonly WaitForSeconds HurtWait = new(HurtFlashDuration);
    private float HP;
    internal bool IsAtOrBelowHalfHealth => HP > 0f && HP <= MaxHealth * EnrageHealthFraction;
    public bool IsEnraged => enemy.enemyData.UseGuardianHealthPhases && IsAtOrBelowHalfHealth;
    [SerializeField] private Color HurtColor;
    [SerializeField] private GameObject HitEffect;
    private BaseEnemy enemy;
    private GuardianSideSwitch sideSwitch;
    private DamagingTileAttack earthAttack;
    private SpriteRenderer enemySprite; // chỉ sprite của chính enemy, không đụng thanh máu / sprite con
    private Color originalColor;
    private Coroutine hurtRoutine;
    private Collider2D hitEffectArea;
    public event Action<float, float, bool> HealthChanged;
    // DamagePopupManager nghe sự kiện này 1 lần cho mọi enemy
    public static event Action<float, Vector3> AnyDamaged;
    private void Awake()
    {
        enemy = GetComponent<BaseEnemy>();
        TryGetComponent(out sideSwitch);
        TryGetComponent(out earthAttack);
        enemySprite = GetComponent<SpriteRenderer>();
        if (enemySprite != null) originalColor = enemySprite.color;
        HP = MaxHealth;
        hitEffectArea = GetComponent<Collider2D>();
    }
    public float CurrentHealth => HP;
    // Góc nhìn thật: máu tối đa là AwakenMaxHP, còn lại là MaxHP
    public float MaxHealth =>
        StoryManager.Instance != null && StoryManager.Instance.Phase != StoryPhase.Distorted
            ? enemy.enemyData.AwakenMaxHP
            : enemy.enemyData.MaxHP;
    public float AwakenMaxHealth => enemy.enemyData.AwakenMaxHP;
    public bool IsPlayer => false;
    public void TakeDamage(float amount, GameObject source, bool Blockable)
    {
        if (source == this.gameObject || enemy.IsDead) return;
        if (sideSwitch != null && sideSwitch.IsFeigningDeath) return;
        float previousHealth = HP;
        bool wasEnraged = IsEnraged;
        HP -= amount;
        if (sideSwitch != null)
        {
            HP = sideSwitch.LimitHealthAtFeignedDeath(previousHealth, HP, MaxHealth);
            amount = previousHealth - HP;
        }
        AnyDamaged?.Invoke(amount, RandomPointInArea());
        ImpactFeedback.OnEnemyHit(source, HP <= 0);
        if (HP <= 0)
        {
            HP = 0;
            enemy.Die();
            if (TryGetComponent(out Orb orb)) orb.NotifyDefeated(source);
            return;
        }
        if (!wasEnraged && IsEnraged)
        {
            if (source != null && source.GetComponentInParent<PlayerController>() is PlayerController attacker && !attacker.IsDead)
                attacker.Movement.KnockBack(attacker.Rb.position - (Vector2)transform.position, 68f, 0.825f,
                    carryMomentum: true);
        }
        if (enemy.enemyData.UpgradeEarthAttacksBelowHalfHealth && earthAttack != null)
            earthAttack.OnBossDamaged(previousHealth, HP, MaxHealth);
        if (sideSwitch != null) sideSwitch.CheckFeignedDeath(HP, MaxHealth);
        HealthChanged?.Invoke(HP, MaxHealth, false);
        if (hurtRoutine != null) StopCoroutine(hurtRoutine);
        hurtRoutine = StartCoroutine(HurtEffect());
    }

    public void RegainHP(float amount)
    {
        bool wasBelowHalf = IsAtOrBelowHalfHealth;
        HP = Mathf.Min(HP + amount, MaxHealth);
        if (wasBelowHalf && !IsAtOrBelowHalfHealth) ResetLowHealthAbilities();
        HealthChanged?.Invoke(HP, MaxHealth, false);
    }

    /// <summary>Đầy máu theo giai đoạn hiện tại (hồi sinh, bước vào góc nhìn thật).</summary>
    public void ResetHealth()
    {
        HP = MaxHealth;
        ResetLowHealthAbilities();
        HealthChanged?.Invoke(HP, MaxHealth, false);
    }

    private void ResetLowHealthAbilities()
    {
        if (sideSwitch != null) sideSwitch.ResetLowHealthPhase();
        if (earthAttack != null) earthAttack.ResetLowHealthPhase();
    }
    private IEnumerator HurtEffect()
    {
        if (enemySprite != null)
            enemySprite.color = new Color(HurtColor.r, HurtColor.g, HurtColor.b, enemySprite.color.a);
        if (HitEffect != null)
        {
            GameObject effect = Instantiate(HitEffect, RandomPointInArea(), Quaternion.identity);
            Destroy(effect, HurtFlashDuration);
        }
        yield return HurtWait;
        if (enemySprite != null)
            enemySprite.color = new Color(originalColor.r, originalColor.g, originalColor.b, enemySprite.color.a);
        hurtRoutine = null;
    }
    // Điểm ngẫu nhiên trong hình của hitEffectArea. Tính từ thông số collider nên chạy được cả khi collider bị tắt
    private Vector3 RandomPointInArea()
    {
        if (hitEffectArea == null) return transform.position;
        Transform t = hitEffectArea.transform;

        switch (hitEffectArea)
        {
            case BoxCollider2D box:
                return t.TransformPoint(box.offset + new Vector2(
                    UnityEngine.Random.Range(-0.5f, 0.5f) * box.size.x,
                    UnityEngine.Random.Range(-0.5f, 0.5f) * box.size.y));

            case CircleCollider2D circle:
                return t.TransformPoint(circle.offset + UnityEngine.Random.insideUnitCircle * circle.radius);

            case PolygonCollider2D poly:
                Vector2[] pts = poly.points;
                Vector2 min = pts[0], max = pts[0];
                foreach (Vector2 p in pts) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                for (int i = 0; i < 30; i++) // thử ngẫu nhiên trong khung bao, lấy điểm rơi vào trong đa giác
                {
                    Vector2 p = new(UnityEngine.Random.Range(min.x, max.x), UnityEngine.Random.Range(min.y, max.y));
                    if (InsidePolygon(p, pts)) return t.TransformPoint(poly.offset + p);
                }
                return t.TransformPoint(poly.offset + (min + max) * 0.5f);
            case CapsuleCollider2D capsule:
                {
                    bool vertical = capsule.direction == CapsuleDirection2D.Vertical;
                    float r = (vertical ? capsule.size.x : capsule.size.y) * 0.5f;                       // bán kính đầu tròn
                    float half = Mathf.Max(0f, (vertical ? capsule.size.y : capsule.size.x) * 0.5f - r); // nửa đoạn thẳng giữa

                    for (int i = 0; i < 30; i++) // thử ngẫu nhiên trong khung bao, lấy điểm rơi vào trong viên thuốc
                    {
                        Vector2 p = new(UnityEngine.Random.Range(-0.5f, 0.5f) * capsule.size.x, UnityEngine.Random.Range(-0.5f, 0.5f) * capsule.size.y);
                        Vector2 nearest = vertical ? new Vector2(0f, Mathf.Clamp(p.y, -half, half))
                                                   : new Vector2(Mathf.Clamp(p.x, -half, half), 0f);
                        if ((p - nearest).sqrMagnitude <= r * r) return t.TransformPoint(capsule.offset + p);
                    }
                    return t.TransformPoint(capsule.offset);
                }
        }
        return t.position;
    }

    private static bool InsidePolygon(Vector2 p, Vector2[] pts)
    {
        bool inside = false;
        for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
        {
            if ((pts[i].y > p.y) != (pts[j].y > p.y) &&
                p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                inside = !inside;
        }
        return inside;
    }
}
