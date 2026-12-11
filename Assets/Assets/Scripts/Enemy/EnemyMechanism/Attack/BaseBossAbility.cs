using System.Collections;
using UnityEngine;

public class BaseBossAbility : MonoBehaviour
{
    private static readonly int StandardAttack = Animator.StringToHash("Base Layer.Attack");
    [SerializeField] protected HitDealer Prefab;
    [SerializeField] protected float Cooldown;
    [SerializeField] protected bool RequireAwaken;
    protected BaseEnemy enemy;
    protected Animator animator;
    private protected ArgusVoice argusVoice;
    private protected GuardianVoice guardianVoice;
    protected GuardianSideSwitch sideSwitch;
    protected bool UsesGuardianHealthPhases => enemy.enemyData.UseGuardianHealthPhases;
    protected bool IsEnraged => health != null && health.IsEnraged;
    protected bool IsAtOrBelowHalfHealth => health != null && health.IsAtOrBelowHalfHealth;
    protected bool HasEarthUpgrade => enemy.enemyData.UpgradeEarthAttacksBelowHalfHealth &&
        IsAtOrBelowHalfHealth;
    protected float AttackCadenceMultiplier => enemy.enemyData.AttackCadenceMultiplier;
    protected float MinAttackAnimationInterval => UsesGuardianHealthPhases && !IsEnraged
        ? enemy.enemyData.GuardianCalmAttackInterval : 0f;
    private EnemyHP health;
    protected BossAttackAnimator attackAnimator;
    private ActivateOrbs orbPhase;
    protected bool IsOrbBoss => orbPhase != null;
    protected bool HasOrbUpgrade => orbPhase != null && orbPhase.IsUpgraded;

    /// <summary>Kiểm tra giai đoạn câu chuyện và thời gian chờ sau khi phát hiện mục tiêu.</summary>
    protected bool CanUse =>
        !enemy.IsDead && enemy.IsAttackDelayComplete &&
        (!RequireAwaken || (StoryManager.Instance != null && StoryManager.Instance.Phase >= StoryPhase.TrueStory));

    protected virtual void Awake()
    {
        enemy = GetComponent<BaseEnemy>();
        animator = GetComponent<Animator>();
        argusVoice = GetComponent<ArgusVoice>();
        guardianVoice = GetComponent<GuardianVoice>();
        sideSwitch = GetComponent<GuardianSideSwitch>();
        health = GetComponent<EnemyHP>();
        attackAnimator = GetComponent<BossAttackAnimator>();
        orbPhase = GetComponent<ActivateOrbs>();
    }

    protected bool TryBeginPositionedAttack() => sideSwitch == null || sideSwitch.TryBeginAttack(this);

    protected bool TryStartStandardAttackAnimation()
    {
        if (attackAnimator != null) return attackAnimator.TryPlay(back: false);
        if (animator == null || !animator.isActiveAndEnabled || !animator.HasState(0, StandardAttack))
            return true;

        return enemy.TryPlayAttackAnimation(animator, StandardAttack, MinAttackAnimationInterval);
    }

    protected virtual void OnEnable()
    {
        StartCoroutine(StartNextFrame());
    }
    private IEnumerator StartNextFrame()
    {
        yield return null; // chờ EnemyHP và các component khác khởi tạo xong
        yield return PerformAbility();
    }
    public virtual IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && enemy.TargetPlayer != null &&
                (sideSwitch == null ? TryStartStandardAttackAnimation() : TryBeginPositionedAttack()))
            {
                if (sideSwitch != null) yield return sideSwitch.PrepareAttack();
                if (sideSwitch != null && enemy.TargetPlayer != null) yield return sideSwitch.PlayAttack();
                var target = enemy.TargetPlayer;
                if (target != null && !target.IsDead)
                {
                    argusVoice?.PlayBeamAttack();
                    guardianVoice?.PlayAttack2();
                    Vector2 center = IsOrbBoss ? target.Rb.position : target.AttackHitboxCenter;
                    HitDealer attackSpawned = Instantiate(Prefab, center, Prefab.transform.rotation);
                    if (IsOrbBoss && attackSpawned.TryGetComponent(out BeamArmGroup beams))
                    {
                        int count = HasOrbUpgrade ? Random.Range(6, 9) : Random.Range(3, 5);
                        beams.ArrangeRandomLines(center, count, Prefab.GetComponent<BeamArmGroup>());
                    }
                    attackSpawned.Init(enemy.gameObject, Prefab.damage, enemy.attackHitMask, 1f);
                    attackSpawned.RestoresStaminaOnBlock = IsOrbBoss;
                }
                if (sideSwitch != null) yield return sideSwitch.FinishAttack(this);
                yield return new WaitForSeconds(Cooldown);
            }
            yield return null;
        }
    }
}
