using System.Collections;
using UnityEngine;

public class ActivateOrbs : BaseBossAbility
{
    [SerializeField] private Orb[] OrbPositions;
    [SerializeField] private PlayerWeaponData shadowSword;
    [SerializeField] private Material shadowEffectMaterial;
    private const float DamagePerDefeatedOrb = 50f;
    private const float OrbSquareInterval = 5f;
    private const float OrbSquareDamage = 8f;
    private const float ReflectionStaminaStep = 10f;
    private EnemyHP bossHealth;
    private ShadowSwordsman shadow;
    private float nextOrbSquareTime;
    private bool upgradeActive;
    internal bool IsUpgraded => upgradeActive && IsAtOrBelowHalfHealth;

    protected override void Awake()
    {
        base.Awake();
        bossHealth = GetComponent<EnemyHP>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        foreach (Orb orb in OrbPositions)
            if (orb != null) orb.Defeated += OnOrbDefeated;
    }
    private void OnDisable()
    {
        foreach (Orb orb in OrbPositions)
            if (orb != null) orb.Defeated -= OnOrbDefeated;
        if (shadow != null) shadow.gameObject.SetActive(false);
    }
    public override IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && enemy.TargetPlayer != null && !IsUpgraded)
            {
                Orb orb = FindRandomInactiveOrb();
                if (orb != null)
                {
                    if (!TryStartStandardAttackAnimation())
                    {
                        yield return null;
                        continue;
                    }
                    Activate(orb);
                }
                yield return new WaitForSeconds(Cooldown);
            }
            yield return null;
        }
    }
    // Chọn ngẫu nhiên 1 orb đang tắt. Trả về null nếu tất cả đã bật.
    private Orb FindRandomInactiveOrb()
    {
        int count = 0;
        foreach (Orb orb in OrbPositions)
            if (CanActivate(orb)) count++;
        if (count == 0) return null;
        int pick = Random.Range(0, count); // chọn thứ tự trong số orb đang tắt
        foreach (Orb orb in OrbPositions)
        {
            if (!CanActivate(orb)) continue;
            if (pick-- == 0) return orb;
        }
        return null;
    }
    private static bool CanActivate(Orb orb) =>
        orb != null && !orb.gameObject.activeSelf &&
        orb.TryGetComponent(out BaseEnemy orbEnemy) && !orbEnemy.IsDead;

    private void Activate(Orb orb)
    {
        orb.GetComponent<BaseEnemy>().TargetPlayer = enemy.TargetPlayer;
        orb.gameObject.SetActive(true);
        argusVoice?.OnOrbActivated();
    }

    private void OnOrbDefeated(GameObject source)
    {
        if (enemy.IsDead || bossHealth == null) return;
        bossHealth.TakeDamage(DamagePerDefeatedOrb, source, false);
    }

    private void EnterLowHealthPhase(PlayerController target)
    {
        upgradeActive = true;
        argusVoice?.OnOrbPhaseUpgraded();
        if (shadowSword != null)
        {
            foreach (Orb orb in OrbPositions)
                if (orb != null) orb.gameObject.SetActive(false);
            shadow = ShadowSwordsman.Spawn(enemy, target, OrbPositions[0].transform.position, shadowSword,
                shadowEffectMaterial);
            return;
        }

        nextOrbSquareTime = Time.time + OrbSquareInterval;
        foreach (Orb orb in OrbPositions)
        {
            if (orb == null || !orb.TryGetComponent(out BaseEnemy orbEnemy)) continue;
            orb.UpgradedOwner = this;
            orbEnemy.TargetPlayer = target;
            if (orbEnemy.IsDead) orbEnemy.Respawn(orb.transform.position);
            else orb.gameObject.SetActive(true);
        }
    }

    private void ExitLowHealthPhase()
    {
        upgradeActive = false;
        if (shadow != null)
        {
            shadow.gameObject.SetActive(false);
            Destroy(shadow.gameObject);
            shadow = null;
        }

        foreach (Orb orb in OrbPositions)
        {
            if (orb == null || !orb.TryGetComponent(out BaseEnemy orbEnemy)) continue;
            orb.UpgradedOwner = null;
            orbEnemy.TargetPlayer = null;
            if (orbEnemy.IsDead) orbEnemy.Respawn(orb.transform.position);
            orb.gameObject.SetActive(false);
        }
    }

    internal void FireReflectionFollowUp(Orb previousShooter, PlayerController target, float previousSurcharge)
    {
        if (!isActiveAndEnabled || !IsUpgraded || enemy.IsDead ||
            target == null || target.IsDead || enemy.TargetPlayer != target) return;

        int start = Random.Range(0, OrbPositions.Length);
        for (int offset = 0; offset < OrbPositions.Length; offset++)
        {
            Orb candidate = OrbPositions[(start + offset) % OrbPositions.Length];
            if (candidate == null || candidate == previousShooter || !candidate.gameObject.activeInHierarchy)
                continue;
            if (candidate.TryGetComponent(out FireHomingProjectile ability) &&
                ability.TryFireOrbFollowUp(target, previousSurcharge + ReflectionStaminaStep)) return;
        }
    }

    private void Update()
    {
        if (enemy.IsDead) return;
        if (upgradeActive && !IsAtOrBelowHalfHealth) ExitLowHealthPhase();
        var target = enemy.TargetPlayer;
        if (!upgradeActive && IsAtOrBelowHalfHealth && target != null && !target.IsDead)
            EnterLowHealthPhase(target);

        if (!IsUpgraded || shadowSword != null || Prefab == null || enemy.TargetPlayer == null || enemy.TargetPlayer.IsDead ||
            Time.time < nextOrbSquareTime) return;

        nextOrbSquareTime = Time.time + OrbSquareInterval;
        foreach (Orb orb in OrbPositions)
        {
            if (!orb.gameObject.activeInHierarchy || !orb.TryGetComponent(out BaseEnemy orbEnemy) || orbEnemy.IsDead)
                continue;

            HitDealer square = Instantiate(Prefab, orb.transform.position, Quaternion.identity);
            square.GetComponent<BeamArmGroup>().ArrangeOrbSquare(orb.transform.position);
            square.Init(orb.gameObject, OrbSquareDamage, orbEnemy.attackHitMask, 1f);
        }
    }
}
