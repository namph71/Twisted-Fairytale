using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class FeatherFall : BaseBossAbility
{
    private static readonly float[] ExtraDropChances = { 1f, 0.8f, 0.6f };
    private const int UpgradedMaxDrops = 10;
    [SerializeField, Min(0f)] private float damageMultiplier = 1f;
    [SerializeField, Min(0f)] private float dropInterval = 0.45f;
    [SerializeField, Min(1f)] private float scalePerDrop = 1.2f;
    [SerializeField, Min(0f)] private float blockKnockbackSpeed = 14f;
    [SerializeField, Min(0f)] private float blockKnockbackDuration = 0.24f;
    private readonly List<HitDealer> activeDrops = new();
    private bool volleyInterrupted;

    public override IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && enemy.TargetPlayer != null &&
                (sideSwitch != null ? TryBeginPositionedAttack() : TryStartStandardAttackAnimation()))
            {
                activeDrops.Clear();
                volleyInterrupted = false;
                if (sideSwitch != null) yield return sideSwitch.PrepareAttack();
                if (sideSwitch != null && enemy.TargetPlayer != null) yield return sideSwitch.PlayAttack();

                float scale = 1f;
                bool upgraded = sideSwitch != null && IsAtOrBelowHalfHealth;
                int maxDrops = upgraded ? UpgradedMaxDrops : ExtraDropChances.Length + 1;
                if (DropAtTarget(scale))
                {
                    if (sideSwitch != null) guardianVoice?.PlayAttack2();
                    else guardianVoice?.PlayAttack1();
                    for (int dropIndex = 1; dropIndex < maxDrops; dropIndex++)
                    {
                        float chance = upgraded ? (UpgradedMaxDrops - dropIndex) / (float)UpgradedMaxDrops
                            : ExtraDropChances[dropIndex - 1];
                        if (chance < 1f && Random.value >= chance) break;

                        yield return new WaitForSeconds(dropInterval);
                        if (upgraded && !IsAtOrBelowHalfHealth) break;
                        scale *= scalePerDrop;
                        if (!DropAtTarget(scale)) break;
                    }
                }

                if (sideSwitch != null) yield return sideSwitch.FinishAttack(this);
                yield return new WaitForSeconds(Cooldown);
            }
            yield return null;
        }
    }

    private bool DropAtTarget(float scale)
    {
        var target = enemy.TargetPlayer;
        if (volleyInterrupted || (sideSwitch != null && sideSwitch.IsFeigningDeath) || target == null || target.IsDead)
            return false;

        HitDealer feather = Instantiate(Prefab, target.AttackHitboxCenter, Prefab.transform.rotation);
        feather.transform.localScale *= scale;
        feather.Init(enemy.gameObject, Prefab.damage * damageMultiplier, enemy.attackHitMask, 1f);
        feather.SetBlockCounter(InterruptVolley);
        activeDrops.Add(feather);
        return true;
    }

    private void InterruptVolley(PlayerHP blocker)
    {
        if (volleyInterrupted) return;
        CancelVolley();

        if (blocker.TryGetComponent(out PlayerController player))
        {
            Vector2 away = player.Rb.position - (Vector2)enemy.transform.position;
            player.Movement.KnockBack(away, blockKnockbackSpeed, blockKnockbackDuration);
        }
    }

    internal void CancelVolley()
    {
        volleyInterrupted = true;
        foreach (HitDealer feather in activeDrops)
        {
            if (feather == null) continue;
            feather.gameObject.SetActive(false);
            Destroy(feather.gameObject);
        }
        activeDrops.Clear();
    }
}
