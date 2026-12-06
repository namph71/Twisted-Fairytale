using System.Collections;
using UnityEngine;

public class FireHomingProjectile : BaseBossAbility
{
    private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack 1");

    [SerializeField] private HomingProjectile HomingPrefab;
    private bool shotPending;
    private int blockedFireballs;
    private int attackSession;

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
            float cooldown = IsEnraged ? 3f : Cooldown + 2f;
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
                    yield return new WaitForSeconds(Cooldown);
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

        HomingProjectile projectile = Instantiate(HomingPrefab, enemy.transform.position, HomingPrefab.transform.rotation);
        projectile.Init(enemy.gameObject, target.GetComponent<IDamageable>(), UsesGuardianHealthPhases);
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
