using System;
using System.Collections;
using System.Collections.Generic;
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
    [Header("Die")]
    [Tooltip("Chờ bao lâu (giây) cho animation Die diễn xong rồi mới tắt enemy. 0 = tắt ngay như cũ. ")]
    [SerializeField] private float deathAnimationTime = 0f;

    [SerializeField] private string storySaveId;
    [SerializeField] private string[] legacyStorySaveIds;
    internal string StorySaveId => storySaveId;
    internal string[] LegacyStorySaveIds => legacyStorySaveIds;
    private EnemyChase enemyChase;
    private static readonly int IdleAnimation = Animator.StringToHash("Base Layer.idle");
    private static readonly int CapitalizedIdleAnimation = Animator.StringToHash("Base Layer.Idle");
    private int lastAttackAnimationFrame = -1;
    private float lastAttackAnimationTime = float.NegativeInfinity;

    private Coroutine deathRoutine;
    private bool deathFinished = true;
    private readonly List<Collider2D> disabledColliders = new List<Collider2D>();
    private readonly HashSet<GameObject> spawnedAttacks = new();

    internal void TrackAttack(GameObject attack)
    {
        if (attack == null || attack.transform.IsChildOf(transform)) return;
        spawnedAttacks.RemoveWhere(AttackHasFinished);
        spawnedAttacks.Add(attack);
    }

    internal IEnumerator WaitForAttacksToFinish()
    {
        // Let OnDisable cleanup and Destroy calls from the death frame run first.
        yield return null;
        spawnedAttacks.RemoveWhere(AttackHasFinished);
        while (spawnedAttacks.Count > 0)
        {
            yield return null;
            spawnedAttacks.RemoveWhere(AttackHasFinished);
        }
    }

    private static bool AttackHasFinished(GameObject attack) => attack == null || !attack.activeInHierarchy;

    // ===== IRespawnable =====
    public bool IsDead { get; protected set; }
    public bool UsesCheckpoint => false;       // enemy không bao giờ đổi checkpoint
    public Spawner HomeSpawner => homeSpawner;
    public Vector2 InitialPosition { get; private set; }
    // Experience
    public static event Action<float> GiveWeaponExperience;
    internal event Action DeathFinished;
    protected virtual void Awake()
    {
        InitialPosition = transform.position;
        enemyChase = GetComponent<EnemyChase>();
    }

    public virtual void Die()
    {
        if (IsDead) return;
        IsDead = true;
        if (TryGetComponent(out GuardianVoice guardianVoice)) guardianVoice.PlayDeath();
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

        deathFinished = false;
        if (deathAnimationTime > 0f && gameObject.activeInHierarchy)
        {
            // Trong lúc diễn Die: IsDead = true nên EnemyChase đứng yên, Bite/SlimeAttack không ra đòn.
            // Tắt collider để player không đánh trúng xác, không bị xác chắn đường
            DisableColliders();
            deathRoutine = StartCoroutine(WaitDeathAnimation());
        }
        else
        {
            FinishDeath();
        }
    }

    private IEnumerator WaitDeathAnimation()
    {
        yield return new WaitForSeconds(deathAnimationTime);
        deathRoutine = null;
        FinishDeath();
    }

    /// <summary>
    /// Kết thúc cái chết: hiện xác (nếu có) rồi tắt enemy.
    /// Gọi được từ Animation Event ở frame cuối clip Die. Gọi nhiều lần cũng chỉ chạy 1 lần.
    /// </summary>
    public void FinishDeath()
    {
        if (!IsDead || deathFinished) return;
        deathFinished = true;
        if (deathRoutine != null) { StopCoroutine(deathRoutine); deathRoutine = null; }

        if (TryGetComponent(out EnemyCorpse corpse)) corpse.Show(finalDeath: true);
        gameObject.SetActive(false);
        DeathFinished?.Invoke();
        StoryManager.Instance?.OnBossDeathFinished(this);
    }

    public virtual void Respawn(Vector2 position)
    {
        if (!IsDead) return;
        if (StoryManager.Instance != null && !StoryManager.Instance.AllowSpawn(this)) return;

        // Hồi sinh trong lúc animation Die chưa xong (cooldown hồi sinh ngắn): huỷ việc tắt enemy
        if (deathRoutine != null) { StopCoroutine(deathRoutine); deathRoutine = null; }
        deathFinished = true;
        RestoreColliders();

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

    // Chỉ tắt những collider đang bật, để lúc hồi sinh bật lại đúng những cái đó
    private void DisableColliders()
    {
        disabledColliders.Clear();
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
        {
            if (!col.enabled) continue;
            col.enabled = false;
            disabledColliders.Add(col);
        }
    }

    private void RestoreColliders()
    {
        foreach (Collider2D col in disabledColliders)
            if (col != null) col.enabled = true;
        disabledColliders.Clear();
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
