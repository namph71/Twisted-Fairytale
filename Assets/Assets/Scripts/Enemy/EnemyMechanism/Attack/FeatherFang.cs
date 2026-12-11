using System.Collections;
using UnityEngine;

public class FeatherFang : BaseBossAbility
{
    [SerializeField, Min(1f)] private float widenedFanScale = 1.35f;
    [SerializeField, Min(0f)] private float damageMultiplier = 1f;
    [SerializeField] private GameObject counterLightning;
    private HitDealer normalFan;

    public override IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && enemy.TargetPlayer != null && TryBeginPositionedAttack())
            {
                if (sideSwitch != null) yield return sideSwitch.PrepareAttack();
                if (sideSwitch != null && enemy.TargetPlayer != null) yield return sideSwitch.PlayAttack();
                var target = enemy.TargetPlayer;
                if (target != null && !target.IsDead && (sideSwitch == null || !sideSwitch.IsFeigningDeath))
                {
                    guardianVoice?.PlayAttack1();
                    if (sideSwitch != null)
                        normalFan = SpawnCenteredFan(target, enemy.transform.position,
                            blocker => StartCoroutine(ReflectFan(blocker, Prefab.damage)));
                    else
                    {
                        Vector2 d = target.Rb.position - (Vector2)enemy.transform.position;
                        float angle = Mathf.Atan2(d.y / target.IsoYScale, d.x) * Mathf.Rad2Deg + 90f;
                        HitDealer attackSpawned = Instantiate(Prefab, enemy.transform.position, Quaternion.Euler(60f, 0f, angle));
                        attackSpawned.Init(enemy.gameObject, Prefab.damage, enemy.attackHitMask, 1f);
                    }
                }
                if (sideSwitch != null) yield return sideSwitch.FinishAttack(this);
                yield return new WaitForSeconds(Cooldown);
            }
            yield return null;
        }
    }

    internal void CancelNormalFan()
    {
        if (normalFan == null) return;
        normalFan.gameObject.SetActive(false);
        Destroy(normalFan.gameObject);
        normalFan = null;
    }

    internal HitDealer SpawnCenteredFan(PlayerController target, Vector3 origin, System.Action<PlayerHP> onBlock)
    {
        if (enemy.TryGetComponent(out CapsuleCollider2D hurtbox))
        {
            Bounds bounds = hurtbox.bounds;
            origin.x += bounds.center.x - enemy.transform.position.x;
            origin.y += bounds.min.y - enemy.transform.position.y;
        }

        Quaternion baseRotation = Prefab.transform.rotation;
        Quaternion aim = AimCenterLine(baseRotation, target.Rb.position - (Vector2)origin);
        HitDealer attack = Instantiate(Prefab, origin, aim);
        attack.transform.localScale *= widenedFanScale;
        var beams = attack.GetComponentInChildren<BeamArmGroup>();
        if (beams != null) beams.ConfigureCenteredFan(30.01f, widenedFanScale, 1.3f);
        // Phát sát thương cùng lúc BeamArm kết thúc cảnh báo và bật hitbox.
        if (attack is DelayedAOEDealer delayed) delayed.SetTiming(1f, 1f);
        attack.Init(enemy.gameObject, Prefab.damage * damageMultiplier, enemy.attackHitMask, 1f);
        attack.SetBlockCounter(onBlock);
        return attack;
    }

    private IEnumerator ReflectFan(PlayerHP blocker, float reflectedDamage)
    {
        if (enemy.IsDead || !enemy.TryGetComponent(out EnemyHP health)) yield break;

        Vector3 position = blocker.TryGetComponent(out PlayerController player)
            ? (Vector3)player.AttackHitboxCenter : blocker.transform.position;
        enemy.TryGetComponent(out CapsuleCollider2D hurtbox);
        GameObject bolt = counterLightning != null
            ? Instantiate(counterLightning, position, Quaternion.identity) : null;
        if (bolt != null)
        {
            enemy.TrackAttack(bolt);
            Destroy(bolt, 2f);
        }

        const float speed = 60f;
        while (enemy != null && !enemy.IsDead)
        {
            Vector3 destination = hurtbox != null && hurtbox.enabled ? hurtbox.bounds.center : enemy.transform.position;
            destination.z = position.z;
            Vector3 direction = destination - position;
            position = Vector3.MoveTowards(position, destination, speed * Time.deltaTime);
            if (bolt != null && direction.sqrMagnitude > 0f)
                bolt.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.forward, direction));

            if (position == destination)
            {
                health.TakeDamage(reflectedDamage, blocker.gameObject, false);
                break;
            }
            yield return null;
        }

        if (bolt != null)
        {
            foreach (ParticleSystem particles in bolt.GetComponentsInChildren<ParticleSystem>())
                particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Destroy(bolt, 0.35f);
        }
    }

    private static Quaternion AimCenterLine(Quaternion baseRotation, Vector2 towardPlayer)
    {
        Vector2 forward = baseRotation * Vector3.down;
        float turn = Vector2.SignedAngle(forward, towardPlayer);
        return Quaternion.AngleAxis(turn, Vector3.forward) * baseRotation;
    }
}
