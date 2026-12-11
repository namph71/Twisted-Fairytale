using System.Collections.Generic;
using UnityEngine;

// Tự chọn mục tiêu (soft lock), logic như bản gốc:
//   Mỗi frame tìm con sẽ bị đánh (preview) -> chỉ quái thường có outline.
//   Lúc ra đòn chọn lại; đã khoá thì giữ qua các nhát combo trong lockMemory giây,
//   trừ khi nó chết hoặc ra xa hơn lockRange × keepRangeMultiplier.
[RequireComponent(typeof(PlayerController))]
public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private bool autoTarget = true;
    [SerializeField] private LayerMask targetMask;
    [SerializeField] private float lockRange = 3f;
    [SerializeField] private float keepRangeMultiplier = 1.3f;
    [SerializeField] private float lockMemory = 1.5f;
    [SerializeField] private float lungeStopDistance = 0.6f;
    [SerializeField, Min(0f)] private float earthEyePriorityRange = 3f;

    [Header("Highlight")]
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material outlineMaterial;

    public Transform CurrentTarget { get; private set; }

    private readonly List<Collider2D> hits = new();
    private ContactFilter2D filter;
    private float lastAimTime = float.NegativeInfinity;
    private Transform highlighted;  // con đang có outline
    private decimal fractionalDamage;

    private void Awake() => filter = new ContactFilter2D { useTriggers = true };

    private void Update()
    {
        Transform target = autoTarget && !PlayerController.Instance.IsDead ? PickTarget() : null;
        bool showOutline = target != null && target.TryGetComponent(out BaseEnemy enemy) &&
            !enemy.TryGetComponent<BaseBossAbility>(out _);
        SetHighlight(showOutline ? target : null);
    }

    private void OnDisable() => SetHighlight(null);

    // Gọi lúc bắt đầu mỗi nhát đánh
    public void AimForAttack()
    {
        CurrentTarget = autoTarget ? PickTarget() : null;
        lastAimTime = Time.time;

        if (CurrentTarget != null)
            PlayerController.Instance.SetFacing(IsoDirection.FromVector(ScreenDelta(CurrentTarget.position)));
        else
            PlayerController.Instance.UpdateFacingFromInput();
    }

    public bool ShouldLunge()
        => CurrentTarget == null || ScreenDelta(CurrentTarget.position).magnitude > lungeStopDistance;

    private Transform PickTarget()
    {
        Vector2 origin = PlayerController.Instance.Rb.position;
        filter.SetLayerMask(targetMask);
        hits.Clear();
        Physics2D.OverlapCircle(origin, lockRange, filter, hits);

        EarthEye nearbyEye = null;
        BaseEnemy nearbyHind = null;
        float eyeDistance = Mathf.Infinity;
        float hindDistance = Mathf.Infinity;
        float priorityRangeSquared = earthEyePriorityRange * earthEyePriorityRange;
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (Collider2D col in hits)
        {
            if (col.TryGetComponent(out EarthEye eye) && eye.CurrentHealth > 0f &&
                eye.Boss != null && !eye.Boss.IsDead)
            {
                float distance = ScreenDelta(col.ClosestPoint(origin)).sqrMagnitude;
                if (distance <= priorityRangeSquared && distance < eyeDistance)
                {
                    nearbyEye = eye;
                    eyeDistance = distance;
                }
                continue;
            }

            BaseEnemy enemy = col.GetComponentInParent<BaseEnemy>();
            if (enemy == null || enemy.IsDead) continue;
            if (enemy.enemyData.UpgradeEarthAttacksBelowHalfHealth)
            {
                float distance = ScreenDelta(col.ClosestPoint(origin)).sqrMagnitude;
                if (distance <= priorityRangeSquared && distance < hindDistance)
                {
                    nearbyHind = enemy;
                    hindDistance = distance;
                }
            }

            float d = ScreenDelta(enemy.transform.position).sqrMagnitude;
            if (d <= lockRange * lockRange && d < bestDist) { bestDist = d; best = enemy.transform; }
        }

        if (nearbyEye != null)
            return nearbyHind != null ? nearbyHind.transform : nearbyEye.transform;

        // Giữ combo khi không có mắt ở gần cần đổi mục tiêu.
        if (CurrentTarget != null && CurrentTarget.TryGetComponent<BaseEnemy>(out _) &&
            Time.time - lastAimTime <= lockMemory && IsValid(CurrentTarget, lockRange * keepRangeMultiplier))
            return CurrentTarget;

        return best;
    }

    private bool IsValid(Transform t, float range)
    {
        if (t == null || !t.gameObject.activeInHierarchy) return false;
        if (t.TryGetComponent(out BaseEnemy enemy) && enemy.IsDead) return false;
        return ScreenDelta(t.position).magnitude <= range;
    }

    private void SetHighlight(Transform t)
    {
        if (t == highlighted) return;
        SetMaterial(highlighted, defaultMaterial);
        highlighted = t;
        SetMaterial(highlighted, outlineMaterial);
    }

    private void SetMaterial(Transform t, Material m)
    {
        if (t == null) return;
        SpriteRenderer sr = t.GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.sharedMaterial = m;
    }

    private Vector2 ScreenDelta(Vector2 worldPos)
    {
        Vector2 d = worldPos - PlayerController.Instance.Rb.position;
        return new Vector2(d.x, d.y / PlayerController.Instance.IsoYScale);
    }

    internal float ResolveDamage(float rawDamage)
    {
        decimal exact = (decimal)rawDamage;
        decimal baseDamage = decimal.Floor(exact);
        decimal bonus = decimal.Floor(fractionalDamage);
        fractionalDamage = fractionalDamage - bonus + (exact - baseDamage);
        return (float)(baseDamage + bonus);
    }
}
