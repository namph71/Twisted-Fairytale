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
    protected bool UsesGuardianHealthPhases => enemy.enemyData.UseGuardianHealthPhases;
    protected bool IsEnraged => health != null && health.IsEnraged;
    protected bool HasEarthUpgrade => enemy.enemyData.UpgradeEarthAttacksBelowHalfHealth &&
        health != null && health.CurrentHealth < health.MaxHealth * 0.5f;
    protected float MinAttackAnimationInterval => UsesGuardianHealthPhases && !IsEnraged ? 5f : 0f;
    private EnemyHP health;

    /// <summary>Kiểm tra giai đoạn câu chuyện và thời gian chờ sau khi phát hiện mục tiêu.</summary>
    protected bool CanUse =>
        enemy.IsAttackDelayComplete &&
        (!RequireAwaken || (StoryManager.Instance != null && StoryManager.Instance.Phase >= StoryPhase.TrueStory));

    protected virtual void Awake()
    {
        enemy = GetComponent<BaseEnemy>();
        animator = GetComponent<Animator>();
        health = GetComponent<EnemyHP>();
    }

    protected bool TryStartStandardAttackAnimation()
    {
        if (animator == null || !animator.isActiveAndEnabled || !animator.HasState(0, StandardAttack))
            return true;

        return enemy.TryPlayAttackAnimation(animator, StandardAttack, MinAttackAnimationInterval);
    }

    protected virtual void OnEnable()
    {
        StartCoroutine(PerformAbility());
    }

    public virtual IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && enemy.TargetPlayer != null)
            {
                HitDealer attackSpawned = Instantiate(Prefab, enemy.TargetPlayer.AttackHitboxCenter, Prefab.transform.rotation);
                attackSpawned.Init(enemy.gameObject, Prefab.damage, enemy.attackHitMask, 1f);
                yield return new WaitForSeconds(Cooldown);
            }
            yield return null;
        }
    }
}
