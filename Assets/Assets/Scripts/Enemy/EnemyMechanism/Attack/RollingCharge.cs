using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(BossAttackAnimator))]
public sealed class RollingCharge : BaseBossAbility
{
    private const float WallPadding = 0.05f;
    private const float CounterDamage = 50f;
    private const float EnragedCooldownMultiplier = 0.5f;
    [SerializeField, Min(0f)] private float windup = 0.25f;
    [SerializeField, Min(0.1f)] private float speed = 24f;
    [SerializeField, Min(1f)] private float maxDistance = 24f;
    [SerializeField, Min(0f)] private float damage = 18f;
    [SerializeField, Min(0f)] private float knockbackSpeed = 21f;
    [SerializeField, Min(0f)] private float knockbackDuration = 0.28f;
    [SerializeField, Min(0f)] private float nearPlayerDistance = 5f;

    private readonly List<RaycastHit2D> hits = new();
    private Rigidbody2D body;
    private CapsuleCollider2D hurtbox;
    private Collider2D arena;
    private SpriteRenderer bossSprite;
    private float normalOpacity;
    private BossAttackAnimator attackAnimator;
    private EnemyHP bossHealth;
    private ContactFilter2D walls;
    private ContactFilter2D players;
    private bool rolling;
    private bool hitPlayer;
    private bool hasFinishedRoll;
    private bool IsRollingEnraged => bossHealth != null && bossHealth.CurrentHealth <= bossHealth.MaxHealth * 0.5f;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody2D>();
        hurtbox = GetComponent<CapsuleCollider2D>();
        attackAnimator = GetComponent<BossAttackAnimator>();
        bossHealth = GetComponent<EnemyHP>();
        bossSprite = GetComponent<SpriteRenderer>();
        if (bossSprite != null) normalOpacity = bossSprite.color.a;
        var detection = GetComponentInChildren<RangeDetection>(true);
        if (detection != null) arena = detection.GetComponent<Collider2D>();
        walls.SetLayerMask(LayerMask.GetMask("Obstacle", "GuardianBody"));
        walls.useTriggers = true;
        players.SetLayerMask(enemy.attackHitMask);
        players.useTriggers = true;
    }

    public override IEnumerator PerformAbility()
    {
        float lastRollEnded = float.NegativeInfinity;
        while (true)
        {
            var target = enemy.TargetPlayer;
            float cooldown = IsRollingEnraged ? Cooldown * EnragedCooldownMultiplier : Cooldown;
            if (Time.time - lastRollEnded >= cooldown && CanUse && target != null && !target.IsDead &&
                arena != null && attackAnimator.TryPlay(back: true, hold: true))
            {
                rolling = true;
                hitPlayer = false;
                Vector2 start = body.position;
                yield return new WaitForSeconds(windup);
                if (target == enemy.TargetPlayer && !target.IsDead) yield return Roll(target);
                if ((body.position - start).sqrMagnitude > 0.001f) hasFinishedRoll = true;
                EndRoll();
                lastRollEnded = Time.time;
            }
            yield return null;
        }
    }

    private IEnumerator Roll(PlayerController target)
    {
        Vector2 toward = target.Rb.position - body.position;
        var quadrant = new Vector2(toward.x < 0f ? -1f : 1f, toward.y > 0f ? 1f : -1f);
        Vector2 direction = IsoDirection.ToIso(quadrant, target.IsoYScale).normalized;
        float remaining = Mathf.Clamp(Vector2.Dot(toward, direction) + 6f, Mathf.Min(8f, maxDistance), maxDistance);
        Vector3 arenaPosition = arena.transform.position;
        var step = new WaitForFixedUpdate();

        while (remaining > 0.001f && !enemy.IsDead)
        {
            yield return step;
            if (enemy.IsDead) yield break;
            float travel = Mathf.Min(speed * Time.fixedDeltaTime, remaining);
            float unobstructed = UnobstructedDistance(direction, travel);
            if (unobstructed <= 0f || !arena.OverlapPoint(body.position + direction * unobstructed)) yield break;

            if (WasRollCountered(direction, unobstructed)) yield break;
            Vector2 next = body.position + direction * unobstructed;
            var position = new Vector3(next.x, next.y, transform.position.z);
            body.position = next;
            transform.position = position;
            arena.transform.position = arenaPosition;
            Physics2D.SyncTransforms();
            remaining -= unobstructed;
            if (unobstructed < travel) yield break;
        }
    }

    private float UnobstructedDistance(Vector2 direction, float travel)
    {
        int count = hurtbox.Cast(direction, walls, hits, travel + WallPadding);
        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = hits[i];
            if (hit.distance > 0f && Vector2.Dot(direction, hit.normal) < 0f)
                travel = Mathf.Min(travel, Mathf.Max(0f, hit.distance - WallPadding));
        }
        return travel;
    }

    private bool WasRollCountered(Vector2 direction, float travel)
    {
        if (hitPlayer) return false;
        int count = hurtbox.Cast(direction, players, hits, travel);
        for (int i = 0; i < count; i++)
        {
            var player = hits[i].collider.GetComponentInParent<PlayerController>();
            if (player == null || player.IsDead) continue;

            hitPlayer = true;
            float before = player.PlayerHP.CurrentHealth;
            bool blocked = player.PlayerHP.ReceiveHit(damage, enemy.gameObject);
            if (blocked)
            {
                if (bossHealth != null) bossHealth.TakeDamage(CounterDamage, player.gameObject, false);
                return true;
            }
            if (!player.IsDead && player.PlayerHP.CurrentHealth < before)
                player.Movement.KnockBack(direction, knockbackSpeed, knockbackDuration);
            return false;
        }
        return false;
    }

    private void EndRoll()
    {
        if (!rolling) return;
        rolling = false;
        body.linearVelocity = Vector2.zero;
        attackAnimator.RestoreIdle();
    }

    private void LateUpdate()
    {
        if (bossSprite == null) return;

        var player = PlayerController.Instance;
        bool playerIsNear = hasFinishedRoll && !rolling && !enemy.IsDead && player != null && !player.IsDead &&
            (hurtbox.ClosestPoint(player.Rb.position) - player.Rb.position).sqrMagnitude <=
            nearPlayerDistance * nearPlayerDistance;
        float targetOpacity = playerIsNear ? normalOpacity * 0.5f : normalOpacity;
        SetOpacity(Mathf.MoveTowards(bossSprite.color.a, targetOpacity, 5f * Time.deltaTime));
    }

    private void SetOpacity(float opacity)
    {
        if (bossSprite == null) return;
        Color color = bossSprite.color;
        if (color.a == opacity) return;
        color.a = opacity;
        bossSprite.color = color;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        EndRoll();
        hasFinishedRoll = false;
        SetOpacity(normalOpacity);
    }
}
