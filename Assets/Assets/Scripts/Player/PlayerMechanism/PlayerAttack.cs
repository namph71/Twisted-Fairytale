using System.Collections.Generic;
using UnityEngine;

// Tự chọn mục tiêu (soft lock), logic như bản gốc:
//   Mỗi frame tìm con sẽ bị đánh (preview) -> con đó có outline.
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

    [Header("Highlight")]
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material outlineMaterial;

    public Transform CurrentTarget { get; private set; }

    private readonly List<Collider2D> hits = new();
    private ContactFilter2D filter;
    private float lastAimTime = float.NegativeInfinity;
    private Transform preview;      // con đang được nhắm, cập nhật mỗi frame
    private Transform highlighted;  // con đang có outline
    private decimal fractionalDamage;

    private void Awake() => filter = new ContactFilter2D { useTriggers = true };

    private void Update()
    {
        preview = autoTarget && !PlayerController.Instance.IsDead ? PickTarget() : null;
        SetHighlight(preview);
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
        // 1. Giữ mục tiêu đang khoá (combo không bị nhảy mục tiêu)
        if (CurrentTarget != null && Time.time - lastAimTime <= lockMemory &&
            IsValid(CurrentTarget, lockRange * keepRangeMultiplier))
            return CurrentTarget;

        // 2. Chọn mới: gần nhất trong tầm
        filter.SetLayerMask(targetMask);
        hits.Clear();
        Physics2D.OverlapCircle(PlayerController.Instance.Rb.position, lockRange, filter, hits);

        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (Collider2D col in hits)
        {
            BaseEnemy enemy = col.GetComponentInParent<BaseEnemy>();
            if (enemy == null || !IsValid(enemy.transform, lockRange)) continue;

            float d = ScreenDelta(enemy.transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = enemy.transform; }
        }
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