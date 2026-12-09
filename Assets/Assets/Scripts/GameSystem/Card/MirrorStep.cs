using UnityEngine;

/// <summary>
/// Perfect dodge xong: mọi đòn trúng trong duration giây gây thêm bonus% sát thương.
/// Không dùng damage / damagePerMastery / cooldown. Ô dưới 2 bình hiện trong lúc buff.
/// </summary>
public class MirrorStep : CardEffect
{
    [SerializeField, Range(0f, 2f)] private float bonus = 0.3f;
    [Tooltip("Buff kéo dài bao nhiêu giây sau perfect dodge")]
    [SerializeField] private float duration = 1f;

    private float buffUntil = -1f;

    // Perfect dodge lần nữa khi đang buff: làm mới lại đủ duration
    public override void OnPerfectDodge() => buffUntil = Time.time + duration;

    public override float ModifyDamage(IDamageable target, float dmg) =>
        Time.time < buffUntil ? dmg * (1f + bonus) : dmg;

    // Ô hiện thời gian buff còn lại
    public override bool ShowsTimer => true;
    public override float TimerTotal => duration;
    public override float TimerRemaining => Mathf.Max(0f, buffUntil - Time.time);
}