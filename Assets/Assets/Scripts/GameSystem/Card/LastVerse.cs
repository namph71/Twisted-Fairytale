using UnityEngine;

/// <summary>Giảm hồi chiêu ultimate. Không dùng damage / damagePerMastery / cooldown.</summary>
public class LastVerse : CardEffect
{
    [SerializeField, Range(0f, 1f)] private float reduction = 0.2f;

    public override float ModifyUltimateCooldown(float cd) => cd * (1f - reduction);
}
