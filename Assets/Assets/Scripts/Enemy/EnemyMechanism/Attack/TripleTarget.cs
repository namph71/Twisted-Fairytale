using System.Collections;
using UnityEngine;

/// <summary>
/// tạo 3 delayed aoe dưới chân người chơi mỗi 1s
/// </summary>
public class TripleTarget : BaseBossAbility
{
    private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack 2");
    private const int ExtraExplosionCount = 5;
    private const float ExtraExplosionRadius = 8f;

    [SerializeField] private float TargetInterval = 1f;
    private Animator animator;
    private bool releaseReady;

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponent<Animator>();
    }

    public override IEnumerator PerformAbility()
    {
        float lastCast = float.NegativeInfinity;
        while (true)
        {
            float cooldown = IsEnraged ? 5f : Cooldown + 2f;
            if (CanUse && enemy.TargetPlayer != null &&
                (!UsesGuardianHealthPhases || Time.time >= lastCast + cooldown))
            {
                float castStarted = Time.time;
                if (animator != null && animator.isActiveAndEnabled && animator.HasState(0, AttackState))
                {
                    if (!enemy.TryPlayAttackAnimation(animator, AttackState, MinAttackAnimationInterval))
                    {
                        yield return null;
                        continue;
                    }

                    releaseReady = false;
                    yield return null;
                    while (!releaseReady && animator != null && animator.isActiveAndEnabled &&
                           animator.GetCurrentAnimatorStateInfo(0).fullPathHash == AttackState)
                        yield return null;
                    if (!releaseReady) continue;
                }

                lastCast = castStarted;
                yield return SpawnTargets(IsEnraged);
                if (!UsesGuardianHealthPhases)
                    yield return new WaitForSeconds(Cooldown);
            }
            yield return null;
        }
    }

    // Invoked by Attack 2 at its fully extended pose.
    public void ReleaseTripleTarget() => releaseReady = isActiveAndEnabled;

    private IEnumerator SpawnTargets(bool extraExplosions)
    {
        for (int i = 0; i < 3; i++)
        {
            var target = enemy.TargetPlayer;
            if (target != null && !target.IsDead && !enemy.IsDead)
            {
                SpawnExplosion(target.AttackHitboxCenter);
                if (extraExplosions)
                {
                    extraExplosions = false;
                    float startAngle = Random.Range(0f, 360f);
                    for (int j = 0; j < ExtraExplosionCount; j++)
                    {
                        float angle = (startAngle + j * (360f / ExtraExplosionCount) + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                        float radius = Random.Range(5f, ExtraExplosionRadius);
                        Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                        SpawnExplosion(target.Rb.position + offset);
                    }
                }
            }
            yield return new WaitForSeconds(TargetInterval);
        }
    }

    private void SpawnExplosion(Vector2 position)
    {
        HitDealer attack = Instantiate(Prefab, position, Prefab.transform.rotation);
        attack.RestoresStaminaOnBlock = UsesGuardianHealthPhases;
        attack.Init(enemy.gameObject, Prefab.damage, enemy.attackHitMask, 1f);
    }
}
