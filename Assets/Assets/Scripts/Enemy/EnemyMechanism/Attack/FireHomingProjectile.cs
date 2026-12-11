using System.Collections;
using UnityEngine;

public class FireHomingProjectile : BaseBossAbility
{
    private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack 1");

    [SerializeField] private HomingProjectile HomingPrefab;
    private bool shotPending;
    private int blockedFireballs;
    private int attackSession;
    private Orb orb;

    protected override void Awake()
    {
        base.Awake();
        orb = GetComponent<Orb>();
    }

    private void OnDisable()
    {
        shotPending = false;
        blockedFireballs = 0;
        attackSession++;
    }

    public override IEnumerator PerformAbility()
    {
        float lastCast = float.NegativeInfinity;
        while (true)
        {
            float cooldown = (IsEnraged ? 3f : Cooldown + 2f) * AttackCadenceMultiplier;
            if (CanUse && enemy.TargetPlayer != null &&
                (!UsesGuardianHealthPhases || Time.time >= lastCast + cooldown))
            {
                if (animator != null && animator.isActiveAndEnabled && animator.HasState(0, AttackState))
                {
                    if (!enemy.TryPlayAttackAnimation(animator, AttackState, MinAttackAnimationInterval))
                    {
                        yield return null;
                        continue;
                    }
                    shotPending = true;
                }
                else
                {
                    if (!TryStartStandardAttackAnimation())
                    {
                        yield return null;
                        continue;
                    }
                    FireAtCurrentTarget();
                }

                lastCast = Time.time;
                if (!UsesGuardianHealthPhases)
                    yield return new WaitForSeconds(Cooldown * AttackCadenceMultiplier *
                        (orb != null && orb.IsUpgraded ? 0.5f : 1f));
            }
            yield return null;
        }
    }

    // Invoked by the Attack 1 animation when its third sprite appears.
    public void ReleaseHomingProjectile()
    {
        if (!isActiveAndEnabled || !shotPending) return;
        shotPending = false;
        FireAtCurrentTarget();
    }

    private void FireAtCurrentTarget()
    {
        var target = enemy.TargetPlayer;
        if (!CanUse || target == null || target.IsDead || enemy.IsDead) return;

        guardianVoice?.PlayAttack1();
        FireAtTarget(target, 0f);
    }

    internal bool TryFireOrbFollowUp(PlayerController target, float staminaSurcharge)
    {
        if (!isActiveAndEnabled || enemy.IsDead || orb == null || !orb.IsUpgraded ||
            HomingPrefab == null || target == null || target.IsDead) return false;

        FireAtTarget(target, staminaSurcharge);
        return true;
    }

    private void FireAtTarget(PlayerController target, float staminaSurcharge)
    {
        HomingProjectile projectile = Instantiate(HomingPrefab, enemy.transform.position, HomingPrefab.transform.rotation);
        projectile.Init(enemy.gameObject, target.GetComponent<IDamageable>(), UsesGuardianHealthPhases);
        if (orb != null && orb.IsUpgraded)
            projectile.SetReflectionFollowUp(staminaSurcharge,
                () => orb.UpgradedOwner.FireReflectionFollowUp(orb, target, staminaSurcharge));
        if (IsEnraged) projectile.LaunchSmallVolley(target.Rb.position);
        if (!UsesGuardianHealthPhases) return;

        if (blockedFireballs >= 2)
        {
            blockedFireballs = 0;
            projectile.MakeUnblockable();
            return;
        }

        int session = attackSession;
        projectile.BlockResolved += blocked =>
        {
            if (session == attackSession && blockedFireballs < 2)
                blockedFireballs = blocked ? blockedFireballs + 1 : 0;
        };
    }
}
