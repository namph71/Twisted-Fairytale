using System;
using UnityEngine;

public class BaseEnemy : MonoBehaviour, IRespawnable
{
    public EnemyData enemyData;
    public PlayerController TargetPlayer
    {
        get => targetPlayer;
        set
        {
            if (targetPlayer == value) return;
            targetPlayer = value;
            targetDetectedAt = Time.time;
        }
    }
    private PlayerController targetPlayer;
    private float targetDetectedAt;
    internal bool IsAttackDelayComplete => enemyData == null || enemyData.AttackDelayOnDetection <= 0f ||
        (targetPlayer != null && Time.time - targetDetectedAt >= enemyData.AttackDelayOnDetection);
    public LayerMask attackHitMask;
    [Header("Respawn")]
    [Tooltip("Spawner riêng của enemy này (bỏ tick isCheckpoint). Trống = hồi sinh tại vị trí đặt ban đầu")]
    [SerializeField] private Spawner homeSpawner;
    private EnemyChase enemyChase;
    private static readonly int IdleAnimation = Animator.StringToHash("Base Layer.idle");
    private static readonly int CapitalizedIdleAnimation = Animator.StringToHash("Base Layer.Idle");
    private int lastAttackAnimationFrame = -1;
    private float lastAttackAnimationTime = float.NegativeInfinity;
    
    // ===== IRespawnable =====
    public bool IsDead { get; protected set; }
    public bool UsesCheckpoint => false;       // enemy không bao giờ đổi checkpoint
    public Spawner HomeSpawner => homeSpawner;
    public Vector2 InitialPosition { get; private set; }
    // Experience
    public static event Action<float> GiveWeaponExperience;
    protected virtual void Awake()
    {
        InitialPosition = transform.position;
        enemyChase = GetComponent<EnemyChase>();
    }

    public virtual void Die()
    {
        if (IsDead) return;
        IsDead = true;
        GiveWeaponExperience?.Invoke(enemyData.WeaponExperience);

        // Guardian ở góc nhìn thật: được giải thoát vĩnh viễn, không hẹn hồi sinh
        bool freed = StoryManager.Instance != null && StoryManager.Instance.TryFreeEnemy(this);

        if (!freed && enemyData.canRespawn)
        {
            if (SpawnerManager.Instance != null)
                SpawnerManager.Instance.ScheduleRespawn(this, enemyData.RespawnCooldown);
            else
                Debug.LogWarning("[BaseEnemy] Scene không có SpawnerManager, enemy sẽ không hồi sinh", this);
        }
        if (TryGetComponent(out EnemyCorpse corpse)) corpse.Show(finalDeath: true);
        gameObject.SetActive(false);
    }

    public virtual void Respawn(Vector2 position)
    {
        if (!IsDead) return;
        if (StoryManager.Instance != null && !StoryManager.Instance.AllowSpawn(this)) return;

        if (TryGetComponent(out EnemyCorpse corpse)) corpse.Hide();
        transform.position = position;
        IsDead = false;
        gameObject.SetActive(true);
        if (TryGetComponent(out EnemyHP hp)) hp.ResetHealth();
    }
    /// <summary>
    /// StoryManager gọi khi sang góc nhìn thật: đưa enemy vào trận dù nó đang tắt sẵn từ đầu scene
    /// (chưa từng chết, IsDead = false) hay đang chờ hồi sinh.
    /// </summary>
    public void ForceSpawn(Vector2 position)
    {
        IsDead = true;      // để Respawn không thoát sớm
        Respawn(position);
    }
    public void StopToAttack()
    {
        if (enemyChase != null)
        {
            enemyChase.StartCoroutine(enemyChase.DoAttack());
        }
    }

    internal bool TryPlayAttackAnimation(Animator animator, int state, float minInterval)
    {
        if (lastAttackAnimationFrame == Time.frameCount || Time.time < lastAttackAnimationTime + minInterval ||
            animator.IsInTransition(0)) return false;
        int currentState = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        if (currentState != 0 && currentState != IdleAnimation && currentState != CapitalizedIdleAnimation) return false;

        lastAttackAnimationFrame = Time.frameCount;
        lastAttackAnimationTime = Time.time;
        animator.Play(state, 0, 0f);
        return true;
    }
}
