using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class DamagingTileAttack : BaseBossAbility
{
    private const float BonusEyeDamageStep = 30f;
    private const float NearEyeRadius = 5f;
    private const float NearEyeDamage = 5f;
    private const int ArenaEdgeSamples = 16;

    [SerializeField, Min(0f)] private float damagePerSecond = 1f;
    [SerializeField, Min(0.1f)] private float radius = 12f;
    [SerializeField, Range(0.1f, 1f)] private float isometricYScale = 0.5f;
    [SerializeField, FormerlySerializedAs("earthStartSprite")] private Sprite earthSprite;
    [SerializeField] private Color earthColor = Color.white;
    [SerializeField] private AudioClip earthImpactSound;
    [SerializeField, Min(0f)] private float landingDelay = 0.9f;
    [SerializeField] private EarthEye eyePrefab;
    [SerializeField, Min(0f)] private float explosionDamage = 20f;
    [SerializeField, Min(0.1f), FormerlySerializedAs("explosionWarningDuration")] private float slamDuration = 0.75f;
    [SerializeField, Min(0.1f)] private float slamRadius = 5f;

    private readonly List<EarthEye> zones = new();
    private Transform zoneRoot;
    private double nextDamageAt = double.PositiveInfinity;
    private bool isSlamming;
    private PlayerMovement slowedMovement;
    private Collider2D arena;
    private float damageSinceBonusEye;
    private int pendingBonusEyes;
    internal BaseEnemy OwningBoss => enemy;
    internal bool CanChargeEyes => HasEarthUpgrade && !isSlamming && !enemy.IsDead;
    internal float ZoneYScale => isometricYScale;

    private bool CanCreateZone => earthSprite != null && eyePrefab != null && !isSlamming &&
        zones.Count < 3 && !enemy.IsDead;

    protected override void Awake()
    {
        base.Awake();
        var detection = GetComponentInChildren<RangeDetection>(true);
        if (detection != null) arena = detection.GetComponent<Collider2D>();
    }

    internal void OnBossDamaged(float previousHealth, float currentHealth, float maxHealth)
    {
        if (!isActiveAndEnabled) return;

        float phaseThreshold = maxHealth * 0.5f;
        damageSinceBonusEye += Mathf.Max(0f, Mathf.Min(previousHealth, phaseThreshold) - currentHealth);
        int earnedEyes = Mathf.FloorToInt(damageSinceBonusEye / BonusEyeDamageStep);
        damageSinceBonusEye -= earnedEyes * BonusEyeDamageStep;
        pendingBonusEyes += earnedEyes;
        TrySummonBonusEyes();
    }

    public override IEnumerator PerformAbility()
    {
        float lastCastEndedAt = float.NegativeInfinity;
        while (true)
        {
            var target = enemy.TargetPlayer;
            float cooldown = HasEarthUpgrade ? Mathf.Max(0f, Cooldown - 1f) : Cooldown;
            if (CanCreateZone && CanUse && IsTargetInArena(target) &&
                Time.time - lastCastEndedAt >= cooldown &&
                TryGetLandingPosition(target.Rb.position, out Vector2 landingPosition) &&
                TryStartStandardAttackAnimation())
            {
                float landAt = Time.time + landingDelay;
                while (Time.time < landAt && IsTargetInArena(target)) yield return null;
                if (Time.time >= landAt && IsTargetInArena(target) && CanCreateZone && CanPlaceZone(landingPosition))
                {
                    guardianVoice?.PlayAttack1();
                    ShowZone(landingPosition);
                    while (isSlamming) yield return null;
                    lastCastEndedAt = Time.time;
                }
            }
            yield return null;
        }
    }

    private IEnumerator SlamEyes()
    {
        isSlamming = true;
        nextDamageAt = double.PositiveInfinity;
        foreach (EarthEye eye in zones)
            eye.transform.parent.Find("Earth").gameObject.SetActive(false);

        float elapsed = 0f;
        while (elapsed < slamDuration && zones.Count > 0)
        {
            SetEyeSlamHeight(SlamHeight(elapsed / slamDuration));
            yield return null;
            elapsed += Time.deltaTime;
        }

        if (zones.Count > 0)
        {
            SetEyeSlamHeight(SlamHeight(1f));
            var player = PlayerController.Instance;
            SoundManager.Instance?.PlayBossAbilitySFX(eyePrefab.ZoneExplosionSound);
            if (player != null && !player.IsDead && IsInArena(player.Rb.position) &&
                IsInsideAnyZone(player.Rb.position, slamRadius))
            {
                player.PlayerHP.TakeGroundDamage(explosionDamage, enemy.gameObject);
            }
            yield return null;
        }
        ClearZones();
    }

    private static float SlamHeight(float progress)
    {
        const float peak = 4f;
        if (progress <= 0.5f)
        {
            float remaining = 1f - progress * 2f;
            return peak * (1f - remaining * remaining);
        }

        float fall = (progress - 0.5f) * 2f;
        return Mathf.Lerp(peak, -0.5f, fall * fall);
    }

    private void SetEyeSlamHeight(float height)
    {
        foreach (EarthEye eye in zones)
            eye.transform.position = eye.transform.parent.position + Vector3.up * height;
    }

    private void Update()
    {
        if (pendingBonusEyes > 0) TrySummonBonusEyes();

        var player = PlayerController.Instance;
        bool inZone = !isSlamming && zones.Count > 0 && player != null && !player.IsDead &&
            IsInArena(player.Rb.position) && IsInsideAnyZone(player.Rb.position, radius);
        SetSlowedPlayer(inZone && HasEarthUpgrade ? player.Movement : null);
        if (!inZone)
        {
            nextDamageAt = double.PositiveInfinity;
            return;
        }

        double now = Time.timeAsDouble;
        float damage = HasEarthUpgrade && IsInsideAnyZone(player.Rb.position, NearEyeRadius)
            ? NearEyeDamage : damagePerSecond;
        while (!player.IsDead && TakeDamageTick(now))
            player.PlayerHP.TakeGroundDamage(damage, enemy.gameObject);
    }

    private void SetSlowedPlayer(PlayerMovement movement)
    {
        if (slowedMovement == movement) return;
        if (slowedMovement != null) slowedMovement.SetGroundSlow(this, false);
        slowedMovement = movement;
        if (slowedMovement != null) slowedMovement.SetGroundSlow(this, true);
    }

    private bool TakeDamageTick(double now)
    {
        if (double.IsPositiveInfinity(nextDamageAt)) nextDamageAt = now + 1d;
        if (now < nextDamageAt) return false;
        nextDamageAt += 1d;
        return true;
    }

    private bool IsInsideAnyZone(Vector2 position, float affectedRadius)
    {
        foreach (EarthEye eye in zones)
        {
            Vector2 offset = position - (Vector2)eye.transform.parent.position;
            offset.y /= isometricYScale;
            if (offset.sqrMagnitude <= affectedRadius * affectedRadius) return true;
        }
        return false;
    }

    private bool TryGetLandingPosition(Vector2 position, out Vector2 landingPosition)
    {
        landingPosition = position;
        if (CanPlaceZone(position)) return true;

        float heading = zones.Count * 2.4f;
        for (float distance = 2.5f; distance <= Mathf.Max(4.5f, radius + 2.5f); distance += 2f)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = heading + i * Mathf.PI * 0.25f;
                Vector2 candidate = position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * isometricYScale) * distance;
                if (!CanPlaceZone(candidate)) continue;

                landingPosition = candidate;
                return true;
            }
        }

        return false;
    }

    internal bool IsInArena(Vector2 position) =>
        arena != null && arena.isActiveAndEnabled && arena.OverlapPoint(position);

    private bool IsTargetInArena(PlayerController target) =>
        target != null && target == enemy.TargetPlayer && !target.IsDead && IsInArena(target.Rb.position);

    private bool CanPlaceZone(Vector2 position)
    {
        if (!IsInArena(position) || IsInsideAnyZone(position, radius * 2f)) return false;

        // Lấy mẫu ngoài mép hình elip để các vùng sát biên vẫn nằm trong đấu trường.
        float sampleRadius = radius / Mathf.Cos(Mathf.PI / ArenaEdgeSamples);
        for (int i = 0; i < ArenaEdgeSamples; i++)
        {
            float angle = i * Mathf.PI * 2f / ArenaEdgeSamples;
            Vector2 edge = position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * isometricYScale) * sampleRadius;
            if (!IsInArena(edge)) return false;
        }
        return true;
    }

    private void TrySummonBonusEyes()
    {
        while (pendingBonusEyes > 0 && CanCreateZone && TryFindBonusPosition(out Vector2 position))
        {
            pendingBonusEyes--;
            ShowZone(position);
        }
    }

    private bool TryFindBonusPosition(out Vector2 position)
    {
        position = default;
        if (arena == null || !arena.isActiveAndEnabled) return false;

        var player = PlayerController.Instance;
        if (player != null && !player.IsDead && IsInArena(player.Rb.position) &&
            TryGetLandingPosition(player.Rb.position, out position)) return true;

        Bounds bounds = arena.bounds;
        for (int i = 0; i < 48; i++)
        {
            position = new Vector2(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y));
            if (CanPlaceZone(position)) return true;
        }
        return false;
    }

    private void ShowZone(Vector2 position)
    {
        if (zoneRoot == null)
        {
            zoneRoot = new GameObject("Guardian3 Earth Zones").transform;
            zoneRoot.SetParent(transform.parent, false);
        }

        var zone = new GameObject("Earth Damage Zone");
        zone.transform.SetParent(zoneRoot, false);
        zone.transform.position = new Vector3(position.x, position.y, transform.position.z);

        var visual = new GameObject("Earth");
        visual.transform.SetParent(zone.transform, false);
        float diameter = radius * 2f;
        Vector3 spriteSize = earthSprite.bounds.size;
        visual.transform.localScale = new Vector3(diameter / spriteSize.x,
            diameter * isometricYScale / spriteSize.y, 1f);

        var renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = 1;
        renderer.sprite = earthSprite;
        renderer.color = earthColor;
        EarthEye eye = Instantiate(eyePrefab, zone.transform, false);
        eye.Init(this, HasEarthUpgrade ? 30f : 20f);
        zones.Add(eye);
        SoundManager.Instance?.PlayBossAbilitySFX(earthImpactSound);

        var player = PlayerController.Instance;
        if (player != null && !player.IsDead && IsInArena(player.Rb.position) &&
            (player.Rb.position - position).sqrMagnitude <= 25f)
            player.PlayerHP.TakeGroundDamage(10f, enemy.gameObject);
        if (zones.Count >= 3) StartCoroutine(SlamEyes());
    }

    internal void BreakZone(EarthEye eye, GameObject source)
    {
        if (!zones.Remove(eye)) return;
        if (zones.Count == 0) nextDamageAt = double.PositiveInfinity;

        var zone = eye.transform.parent.gameObject;
        zone.SetActive(false);
        Destroy(zone);
        if (!enemy.IsDead && enemy.TryGetComponent(out EnemyHP health))
            health.TakeDamage(40f, source, false);
    }

    private void OnDisable()
    {
        ClearZones();
        ResetLowHealthPhase();
    }

    internal void ResetLowHealthPhase()
    {
        damageSinceBonusEye = 0f;
        pendingBonusEyes = 0;
        SetSlowedPlayer(null);
    }

    private void ClearZones()
    {
        if (zoneRoot != null)
        {
            zoneRoot.gameObject.SetActive(false);
            Destroy(zoneRoot.gameObject);
            zoneRoot = null;
        }
        zones.Clear();
        SetSlowedPlayer(null);
        nextDamageAt = double.PositiveInfinity;
        isSlamming = false;
    }
}
