using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Đòn đánh đốt quái: Damage mỗi giây trong burnDuration giây. Quái đang cháy thì không bị đốt chồng.
/// Dùng: damage = 3, damagePerMastery = 0.5, cooldown = 0.
/// </summary>
public class BurningCore : CardEffect
{
    [Header("Đốt")]
    [SerializeField] private float burnDuration = 5f;
    [Tooltip("Bao lâu trừ máu 1 lần. Mỗi lần trừ Damage × tickInterval")]
    [SerializeField] private float tickInterval = 1f;
    [Tooltip("Lửa bám trên quái khi đang cháy (tuỳ chọn)")]
    [SerializeField] private GameObject burnVfx;

    // Quái đang cháy -> vfx của nó
    private readonly Dictionary<IDamageable, GameObject> burning = new Dictionary<IDamageable, GameObject>();

    public override void OnHitEnemy(IDamageable target, float dealt)
    {
        if (!(target is Component c) || c == null || burning.ContainsKey(target)) return; // đang cháy thì không đốt chồng
        StartCoroutine(Burn(target));
    }

    private IEnumerator Burn(IDamageable target)
    {
        Component c = (Component)target; // IDamageable không có transform, lấy qua component
        burning[target] = burnVfx != null ? Instantiate(burnVfx, c.transform) : null;

        for (float t = 0f; t < burnDuration; t += tickInterval)
        {
            yield return new WaitForSeconds(tickInterval);
            if (c == null || !c.gameObject.activeInHierarchy) break; // quái chết / bị tắt
            // Gọi thẳng vào máu, không qua hook: lửa không kích hoạt Opening Strike, Vampire...
            target.TakeDamage(Damage * tickInterval, Player.gameObject);
            CardEffectManager.NotifyHitEnemy(target, Damage * tickInterval); // Vampire hồi theo cú này
        }

        StopBurn(target);
    }

    private void StopBurn(IDamageable target)
    {
        if (burning.TryGetValue(target, out GameObject vfx) && vfx != null) Destroy(vfx);
        burning.Remove(target);
    }

    private void OnDisable()
    {
        foreach (GameObject vfx in burning.Values) if (vfx != null) Destroy(vfx);
        burning.Clear();
    }
}