using UnityEngine;

/// <summary>Hồi máu bằng healPercent sát thương gây ra. Không dùng damage / cooldown.</summary>
public class Vampire : CardEffect
{
    [SerializeField, Range(0f, 1f)] private float healPercent = 0.02f;

    public override void OnHitEnemy(IDamageable target, float dealt)
    {
        if (Player == null || Player.IsDead) return;
        Player.PlayerHP.RegainHP(dealt * healPercent);
    }
}