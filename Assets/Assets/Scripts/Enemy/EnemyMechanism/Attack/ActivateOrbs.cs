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
    internal bool IsUpgraded { get; private set; }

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
            if (CanUse && enemy.TargetPlayer != null)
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
    }

    private void OnOrbDefeated(GameObject source)
    {
        if (enemy.IsDead || bossHealth == null) return;
        bossHealth.TakeDamage(DamagePerDefeatedOrb, source, false);
        if (enemy.IsDead || IsUpgraded || !AllFourOrbsDefeated()) return;

        IsUpgraded = true;
        if (shadowSword != null)
        {
            shadow = ShadowSwordsman.Spawn(enemy, PlayerController.Instance, OrbPositions[0].transform.position,
                shadowSword, shadowEffectMaterial);
            return;
        }

        nextOrbSquareTime = Time.time + OrbSquareInterval;
        foreach (Orb orb in OrbPositions)
        {
            orb.UpgradedOwner = this;
            var orbEnemy = orb.GetComponent<BaseEnemy>();
            orbEnemy.TargetPlayer = enemy.TargetPlayer;
            orbEnemy.Respawn(orb.transform.position);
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

    private bool AllFourOrbsDefeated()
    {
        if (OrbPositions.Length != 4) return false;
        foreach (Orb orb in OrbPositions)
            if (orb == null || !orb.TryGetComponent(out BaseEnemy orbEnemy) || !orbEnemy.IsDead) return false;
        return true;
    }

    private void Update()
    {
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
