using System.Collections;
using UnityEngine;

/// <summary>
/// Đòn nhiều pha. Mỗi Phase là object con có Collider2D (Is Trigger), Rigidbody2D (Kinematic, Never Sleep) và HitDealer.
/// Gốc chỉ điều phối: tắt hết collider lúc sinh ra, Init truyền owner/damage/hitMask xuống,
/// rồi bật từng collider đúng khoảng [Start, End] giây tính từ lúc sinh ra.
/// </summary>
public class PhasedHitDealer : HitDealer
{
    [SerializeField] private Phase[] phases;

    // Awake chạy ngay trong Instantiate: tắt collider các pha trước khi vật lý kịp xử lý va chạm nào
    private void Awake()
    {
        foreach (Phase p in phases)
            if (p != null && p.TryGetComponent(out Collider2D col)) col.enabled = false;
    }

    public override void Init(GameObject owner, float damage, LayerMask hitMask, float lifetime)
    {
        // Sống ít nhất tới hết pha cuối, dù lifetime truyền vào ngắn hơn
        float lastEnd = 0f;
        foreach (Phase p in phases) if (p != null) lastEnd = Mathf.Max(lastEnd, p.End);
        base.Init(owner, damage, hitMask, Mathf.Max(lifetime, lastEnd + 0.1f));

        foreach (Phase p in phases)
        {
            if (p == null) continue;
            // Damage riêng trên Inspector của pha nếu khác 0, không thì lấy damage của cả đòn
            if (p.TryGetComponent(out HitDealer hit))
                hit.Setup(owner, hit.damage > 0f ? hit.damage : damage, hitMask);
            else
                Debug.LogWarning($"[PhasedHitDealer] Pha '{p.name}' thiếu HitDealer, sẽ không gây damage", p);
        }
        StartCoroutine(RunPhases());
    }

    // Gốc không tự gây damage, tránh trúng 2 lần
    protected override void OnTriggerEnter2D(Collider2D col) { }
    protected override void OnPlayerAttackInit()
    {
        foreach (Phase p in phases)
            if (p != null && p.TryGetComponent(out HitDealer hit)) hit.MarkAsPlayerAttack();
    }
    // Thời gian theo Time.timeScale: perfect dodge làm chậm cả các pha
    private IEnumerator RunPhases()
    {
        float t = 0f;
        foreach (Phase p in phases)
        {
            if (p == null) continue;
            p.TryGetComponent(out Collider2D col);

            if (p.Start > t) { yield return new WaitForSeconds(p.Start - t); t = p.Start; }

            // Lượt đánh mới của pha này: quên ai đã trúng, KHÔNG tắt bật object để khỏi khởi động lại particle
            if (p.TryGetComponent(out HitDealer hit)) hit.ClearHits();
            if (col != null) col.enabled = true;
            if (p.TryGetComponent(out Rigidbody2D rb)) rb.WakeUp(); // đứng yên chờ tới lượt sẽ ngủ

            float end = Mathf.Max(p.End, p.Start);
            yield return new WaitForSeconds(end - t);
            t = end;

            if (col != null) col.enabled = false;
        }
    }
}