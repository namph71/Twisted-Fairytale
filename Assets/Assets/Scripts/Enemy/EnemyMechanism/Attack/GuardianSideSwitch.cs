using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(Rigidbody2D))]
public sealed class GuardianSideSwitch : MonoBehaviour
{
    internal static event System.Action<BaseEnemy, bool> FeignedDeathChanged;
    private const float FeignedDeathThreshold = 0.5f;
    private const float FangWaveInterval = 3f;
    private const int BackSortingOrder = 11;
    private static readonly int IdleFront = Animator.StringToHash("Base Layer.Idle");
    private static readonly int IdleBack = Animator.StringToHash("Base Layer.Idle Back");
    private static readonly int TelepostFront = Animator.StringToHash("Base Layer.Telepost Front");
    private static readonly int TelepostBack = Animator.StringToHash("Base Layer.Telepost Back");
    private static readonly int RecallFront = Animator.StringToHash("Base Layer.Recall Front");
    private static readonly int RecallBack = Animator.StringToHash("Base Layer.Recall Back");
    private static readonly int AttackFront = Animator.StringToHash("Base Layer.Attack Front");
    private static readonly int AttackBack = Animator.StringToHash("Base Layer.Attack Back");

    [SerializeField] private Vector3 backLocalPosition;
    [SerializeField, Range(0f, 1f)] private float switchChance = 0.25f;
    [SerializeField] private AnimationClip telepostFront;
    [SerializeField] private AnimationClip telepostBack;
    [SerializeField] private AnimationClip recallFront;
    [SerializeField] private AnimationClip recallBack;

    private Animator animator;
    private BossAttackAnimator attackAnimator;
    private Rigidbody2D body;
    private Transform detection;
    private Vector3 detectionPosition;
    private Vector3 frontLocalPosition;
    private bool isBack;
    private BaseBossAbility activeAttack;
    private int activeAttackAnimation;
    private BaseEnemy enemy;
    private EnemyCorpse corpse;
    private FeatherFang fang;
    private SpriteRenderer sprite;
    private int frontSortingOrder;
    private bool hasFeignedDeath;
    private Coroutine feignDeathRoutine;
    private bool parried;
    private HitDealer frontWave;
    private HitDealer backWave;
    internal bool IsFeigningDeath { get; private set; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        attackAnimator = GetComponent<BossAttackAnimator>();
        body = GetComponent<Rigidbody2D>();
        enemy = GetComponent<BaseEnemy>();
        corpse = GetComponent<EnemyCorpse>();
        fang = GetComponent<FeatherFang>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) frontSortingOrder = sprite.sortingOrder;
        frontLocalPosition = transform.localPosition;
        var range = GetComponentInChildren<RangeDetection>(true);
        if (range != null)
        {
            detection = range.transform;
            detectionPosition = detection.position;
        }
    }

    private void OnEnable()
    {
        activeAttack = null;
        activeAttackAnimation = 0;
        hasFeignedDeath = false;
        isBack = true;
        MoveTo(backLocalPosition);
        if (animator.isInitialized) animator.Play(IdleBack, 0, 0f);
    }

    private void OnDisable()
    {
        ResetLowHealthPhase();
    }

    internal void ResetLowHealthPhase()
    {
        hasFeignedDeath = false;
        if (feignDeathRoutine != null)
        {
            StopCoroutine(feignDeathRoutine);
            feignDeathRoutine = null;
        }
        if (!IsFeigningDeath) return;
        ClearFangWave();
        corpse.Hide();
        sprite.enabled = true;
        IsFeigningDeath = false;
        if (animator.isActiveAndEnabled && animator.isInitialized)
            animator.Play(isBack ? IdleBack : IdleFront, 0, 0f);
        FeignedDeathChanged?.Invoke(enemy, false);
    }

    internal float LimitHealthAtFeignedDeath(float currentHealth, float remainingHealth, float maxHealth)
    {
        if (!CanFeignDeath)
            return remainingHealth;

        float threshold = maxHealth * FeignedDeathThreshold;
        return currentHealth > threshold && remainingHealth <= threshold ? threshold : remainingHealth;
    }

    internal void CheckFeignedDeath(float health, float maxHealth)
    {
        if (!CanFeignDeath || health != maxHealth * FeignedDeathThreshold)
            return;

        hasFeignedDeath = true;
        IsFeigningDeath = true;
        if (attackAnimator != null) attackAnimator.RestoreIdle();
        fang.CancelNormalFan();
        if (TryGetComponent(out FeatherFall fall)) fall.CancelVolley();
        FeignedDeathChanged?.Invoke(enemy, true);
        feignDeathRoutine = StartCoroutine(FeignDeath());
    }

    private IEnumerator FeignDeath()
    {
        parried = false;
        if (HasLivingTarget)
        {
            corpse.Show();
            sprite.enabled = false;
            while (activeAttack != null && HasLivingTarget) yield return null;

            Vector3 front = ToWorld(frontLocalPosition);
            Vector3 back = ToWorld(backLocalPosition);
            float nextWaveAt = Time.time;
            while (HasLivingTarget && !parried)
            {
                if (Time.time >= nextWaveAt)
                {
                    ClearFangWave();
                    frontWave = fang.SpawnCenteredFan(enemy.TargetPlayer, front, OnWaveParried);
                    backWave = fang.SpawnCenteredFan(enemy.TargetPlayer, back, OnWaveParried);
                    nextWaveAt = Time.time + FangWaveInterval;
                }
                yield return null;
            }
        }

        ClearFangWave();
        corpse.Hide();
        if (parried)
        {
            isBack = !isBack;
            MoveTo(isBack ? backLocalPosition : frontLocalPosition);
            sprite.enabled = true;
            yield return PlayStateUntil(isBack ? RecallBack : RecallFront, 1f);
        }
        else
        {
            sprite.enabled = true;
        }
        animator.Play(isBack ? IdleBack : IdleFront, 0, 0f);
        IsFeigningDeath = false;
        feignDeathRoutine = null;
        FeignedDeathChanged?.Invoke(enemy, false);
    }

    private bool HasLivingTarget => enemy.TargetPlayer != null && !enemy.TargetPlayer.IsDead;

    private bool CanFeignDeath => !hasFeignedDeath && fang != null && corpse != null && sprite != null;

    private Vector3 ToWorld(Vector3 localPosition) =>
        transform.parent != null ? transform.parent.TransformPoint(localPosition) : localPosition;
    internal Vector3 FrontWorldPosition => ToWorld(frontLocalPosition);
    internal Vector3 BackWorldPosition => ToWorld(backLocalPosition);

    private void OnWaveParried(PlayerHP blocker)
    {
        parried = true;
        ClearFangWave();
    }

    private void ClearFangWave()
    {
        RemoveWave(ref frontWave);
        RemoveWave(ref backWave);
    }

    private void RemoveWave(ref HitDealer wave)
    {
        if (wave != null)
        {
            wave.gameObject.SetActive(false);
            Destroy(wave.gameObject);
        }
        wave = null;
    }

    internal bool TryBeginAttack(BaseBossAbility ability)
    {
        if (activeAttack != null || IsFeigningDeath) return false;
        activeAttack = ability;
        return true;
    }

    internal IEnumerator FinishAttack(BaseBossAbility ability)
    {
        if (activeAttack != ability) yield break;

        while (!IsFeigningDeath && (attackAnimator != null ? attackAnimator.IsPlaying :
            activeAttackAnimation != 0 && IsStateBefore(activeAttackAnimation, 1f)))
            yield return null;

        activeAttackAnimation = 0;
        activeAttack = null;
    }

    internal IEnumerator PrepareAttack()
    {
        if (IsFeigningDeath || Random.value >= switchChance) yield break;

        AnimationClip departure = isBack ? telepostBack : telepostFront;
        AnimationClip arrival = isBack ? recallFront : recallBack;
        if (departure == null || arrival == null) yield break;

        yield return PlayStateUntil(isBack ? TelepostBack : TelepostFront, 1f);

        if (IsFeigningDeath) yield break;
        isBack = !isBack;
        MoveTo(isBack ? backLocalPosition : frontLocalPosition);
        yield return PlayStateUntil(isBack ? RecallBack : RecallFront, 1f);
        animator.Play(isBack ? IdleBack : IdleFront, 0, 0f);
    }

    internal IEnumerator PlayAttack()
    {
        if (IsFeigningDeath) yield break;
        float releaseProgress = isBack ? 0.4f : 0.5625f;
        if (attackAnimator != null)
        {
            if (!attackAnimator.TryPlay(isBack, isBack ? IdleBack : IdleFront)) yield break;
            while (attackAnimator.IsBefore(releaseProgress)) yield return null;
            yield break;
        }

        int state = isBack ? AttackBack : AttackFront;
        if (!animator.HasState(0, state)) yield break;

        activeAttackAnimation = state;
        // Front releases on the 0.75s pose; Back releases on the third sprite.
        yield return PlayStateUntil(state, releaseProgress);
    }

    private IEnumerator PlayStateUntil(int state, float progress)
    {
        animator.Play(state, 0, 0f);
        yield return null;
        while (IsStateBefore(state, progress)) yield return null;
    }

    private bool IsStateBefore(int state, float progress)
    {
        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        return current.fullPathHash == state && current.normalizedTime < progress;
    }

    private void MoveTo(Vector3 localPosition)
    {
        transform.localPosition = localPosition;
        body.position = transform.position;
        body.linearVelocity = Vector2.zero;
        if (sprite != null) sprite.sortingOrder = isBack ? BackSortingOrder : frontSortingOrder;
        if (detection != null) detection.position = detectionPosition;
    }
}
