using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Đòn trúng đầu tiên (khi hết hồi chiêu): đòn đánh giữ nguyên sát thương,
/// rồi gây THÊM 1 lần sát thương riêng = Damage (hiện số riêng), sau đó hồi chiêu.
/// Dùng: damage = 100, damagePerMastery = 5, cooldown = 20.
/// </summary>
public class OpeningStrike : CardEffect
{
    [SerializeField] private GameObject StrikeVFX;
    public override void OnHitEnemy(IDamageable target, float dealt)
    {
        if (target == null || !IsReady) return;
        StartCooldown();

        float dmg = Damage;
        target.TakeDamage(dmg, Player.gameObject);
        CardEffectManager.NotifyHitEnemy(target, dmg); // Vampire hồi theo cú này

        if (StrikeVFX != null)
            Destroy(Instantiate(StrikeVFX, ((Component)target).transform), 1f);
    }
}