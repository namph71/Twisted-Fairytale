using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// "Context" của FSM: giữ component, thông số, và các hàm dùng chung cho mọi state.
/// Bản thân class này KHÔNG chứa logic chuyển state - việc đó thuộc về từng state.
/// </summary>
[DefaultExecutionOrder(-75)]
public class PlayerController : MonoBehaviour, IRespawnable
{
    // General stats
    [Header("Movement")]
    public float runSpeed = 4f;
    [Header("Footstep")]
    [Tooltip("Khoảng cách giữa 2 tiếng bước chân khi chạy (giây)")]
    public float footstepInterval = 0.3f;
    [Tooltip("Thời gian từ lúc bắt đầu chạy đến tiếng bước đầu tiên")]
    public float firstStepDelay = 0.1f;
    // Dash / Dodge
    [Header("Dash (C khi đang Run)")]
    public float dashSpeed = 9f;
    public float dashDuration = 0.333f;
    [Header("Dodge (C khi Idle/Walk)")]
    public float dodgeSpeed = 6f;
    public float dodgeDuration = 0.3f;
    [Tooltip("Khoảng bất tử tính từ đầu dodge")]
    public float dodgeIFrames = 0.25f;
    [Header("Dash/Dodge chung")]
    [SerializeField] private float evadeCooldown = 0.3f;
    public bool IsInvulnerable { get; set; }
    [Header("Perfect Dodge")]
    public DodgeIFrame dodgeIFramePrefab;
    [SerializeField] private float slowScale = 0.2f;
    [Tooltip("Thời gian chậm, tính bằng giây thật")]
    [SerializeField] private float slowDuration = 0.3f;
    [SerializeField] private GameObject perfectDodgeVFX;

    public DodgeIFrame ActiveIFrame { get; set; }
    public event Action PerfectDodged;

    private float baseFixedDeltaTime;
    private Coroutine slowRoutine;
    public bool CanEvade => Time.time >= evadeReadyTime;
    private float evadeReadyTime;
    // Attack / Parry
    [Header("Attack (chuột trái)")]
    public PlayerAttackData normalAttack;
    public PlayerAttackData heavyAttack;
    [Header("Ultimate (nút R)")]
    public PlayerAttackData ultimateAttack;
    public float attackReach = 0.35f;
    public LayerMask attackHitMask;
    [Header("Block (F)")]
    public float blockDuration = 1f;
    public float blockStartCost = 10f;
    public float blockHitCost = 5f;
    [Tooltip("Object con (đang tắt) có Collider2D, layer nằm trong stopMask của đạn enemy")]
    public GameObject blockShield;
    [Tooltip("VFX hiện quanh player khi đỡ trúng")]
    public GameObject blockHitVFX;
    // Die
    [Header("Die")]
    public float deathSequenceTime = 1.5f;
    public StarDrop StarDropPrefab;
    private StarDrop CurrentStarDrop;
    // Respawn
    [Header("Respawn")]
    [Tooltip("Tắt: chết xong đứng im, chỉ hồi sinh khi gọi Revive (vd: phím K)")]
    [SerializeField] private bool autoRespawn = true;
    [Tooltip("Số giây chờ thêm sau DeathSequenceFinished rồi mới hồi sinh")]
    [SerializeField] private float respawnDelay = 0f;
    // Input
    [Header("Input")]
    [SerializeField] private float inputDeadzone = 0.2f;
    // Animation
    [Header("Animation")]
    [SerializeField] private Animator animator;

    [Header("Debug (read only)")]
    [field: SerializeField] public string currentStateName { get; set; }
    public static PlayerController Instance;
    public PlayerMovement Movement { get; private set; }
    public PlayerAttack Attack { get; private set; }
    public PlayerWeapon Weapon { get; private set; }
    internal PlayerVoice Voice { get; private set; }
    public Rigidbody2D Rb => Movement.Rb;
    public PlayerInputReader Input { get; private set; }
    public Animator Animator => animator;
    public PlayerStateMachine Machine { get; private set; }
    public Dir8 Facing => Movement.Facing;
    public float IsoYScale => Movement.IsoYScale; // projectile dùng để bay đúng tỉ lệ iso với nhân vật

    // ===== States =====
    public PlayerIdleState IdleState { get; private set; }
    public PlayerRunState RunState { get; private set; }
    public PlayerAttackState AttackState { get; private set; }
    public PlayerDashState DashState { get; private set; }
    public PlayerDodgeState DodgeState { get; private set; }
    public PlayerBlockState BlockState { get; private set; }
    public PlayerDieState DieState { get; private set; }
    public PlayerReviveState ReviveState { get; private set; }

    // ===== Stats =====
    public PlayerHP PlayerHP { get; private set; }
    public PlayerStamina PlayerStamina { get; private set; }
    public PlayerInformation PlayerInformation { get; private set; }
    public event Action Died;
    public event Action DeathSequenceFinished;
    public bool IsDead => Machine.Current == DieState;

    // ===== IRespawnable =====
    public bool UsesCheckpoint => true;   // player chạm checkpoint là đổi điểm hồi sinh
    public Spawner HomeSpawner => null;   // player không có spawner riêng, luôn dùng checkpoint
    public Vector2 InitialPosition { get; private set; }
    public void Respawn(Vector2 position) => Revive(position);

    // Tham số blend tree (Float) trong Animator
    private static readonly int FaceXParam = Animator.StringToHash("FaceX");
    private static readonly int FaceYParam = Animator.StringToHash("FaceY");
    private int currentStateHash;

    private Camera cam;
    public Vector2? CameraPreview { get; set; } // có giá trị: camera nhìn vào điểm này thay vì player

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        Movement = GetComponent<PlayerMovement>();
        Attack = GetComponent<PlayerAttack>();
        Weapon = GetComponent<PlayerWeapon>();
        Voice = new PlayerVoice(gameObject);
        Input = GetComponent<PlayerInputReader>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        cam = Camera.main;
        InitialPosition = transform.position;

        Machine = new PlayerStateMachine();
        IdleState = new PlayerIdleState(this, Machine);
        RunState = new PlayerRunState(this, Machine);
        AttackState = new PlayerAttackState(this, Machine);
        DashState = new PlayerDashState(this, Machine);
        DodgeState = new PlayerDodgeState(this, Machine);
        BlockState = new PlayerBlockState(this, Machine);
        DieState = new PlayerDieState(this, Machine);
        ReviveState = new PlayerReviveState(this, Machine);
        PlayerHP = GetComponent<PlayerHP>();
        PlayerStamina = GetComponent<PlayerStamina>();
        PlayerInformation = GetComponent<PlayerInformation>();
        baseFixedDeltaTime = Time.fixedDeltaTime;
    }

    // Start: áp save sau 1 frame, khi mọi component đã khởi tạo xong
    private void Start()
    {
        Machine.Initialize(IdleState);
        DeathSequenceFinished += HandleDeathSequenceFinished;
        StartCoroutine(ApplySaveNextFrame());
    }

    private IEnumerator ApplySaveNextFrame()
    {
        yield return null;
        SaveManager.Instance?.ApplyToPlayer(this);
#if UNITY_EDITOR
        if (!GameManager.ConsumeNewGameStart())
        {
            string testSpawnKey = "TwistedFairytale.TestSpawn." + gameObject.scene.path;
            if (Map2BossTest.TryFindSpawn(gameObject.scene, out Vector2 bossTestPosition))
                Movement.Teleport(bossTestPosition);
            else if (!Map2BossTest.IsRunning && UnityEditor.SessionState.GetBool(testSpawnKey, false))
                Movement.Teleport(UnityEditor.SessionState.GetVector3(testSpawnKey + ".Position", transform.position));
        }
#endif
        if (SaveManager.Instance != null && SaveManager.Instance.Data.HasStarDrop)
        {
            CurrentStarDrop = Instantiate(StarDropPrefab, SaveManager.Instance.Data.StarDropPosition, Quaternion.identity);
            CurrentStarDrop.InitFromSave();
        }
    }

    private void OnDestroy()
    {
        DeathSequenceFinished -= HandleDeathSequenceFinished;
    }

    private void Update()
    {
        if (LoadingScreen.IsVisible || StoryManager.Instance?.BlocksPlayerInput == true) return;

        Machine.Current.LogicUpdate();
        currentStateName = Machine.Current.ToString();
        UpdateAnimatorFacing();
    }

    private void LateUpdate()
    {
        if (cam == null) return;
        Vector3 newPosition = CameraPreview ?? (Vector2)transform.position;
        newPosition.z = -100f;
        cam.transform.position = newPosition;
    }

    private void FixedUpdate()
    {
        Machine.Current.PhysicsUpdate();
        if (!IsDead) Movement.ApplyKnockback();
    }

    // ===== Input helpers =====
    public Vector2 RawMove => Input.Move;
    public bool HasMoveInput => RawMove.sqrMagnitude > inputDeadzone * inputDeadzone;

    /// <summary>State locomotion phù hợp với input hiện tại. Action state (attack/dash) gọi khi kết thúc.</summary>
    public PlayerState GetLocomotionState()
    {
        if (!HasMoveInput) return IdleState;
        return RunState;
    }

    // ===== Facing (chuyển tiếp sang PlayerMovement, các state không phải sửa) =====
    public void UpdateFacingFromInput()
    {
        if (!HasMoveInput) return;
        Movement.UpdateFacing(RawMove);
    }

    /// <summary>Gọi khi dừng lại: nếu vừa thả phím chéo lệch nhịp thì khôi phục hướng chéo.</summary>
    public void ResolveFacingOnStop() => Movement.ResolveFacingOnStop();

    public void SetFacing(Dir8 dir) => Movement.SetFacing(dir);

    // ===== Movement (chuyển tiếp sang PlayerMovement) =====
    public void MoveInFacingOrInput(float speed) => Movement.MoveInFacingOrInput(RawMove, speed);

    /// <summary>Dash/knockback dùng: di chuyển theo 1 hướng màn hình bất kỳ.</summary>
    public void MoveInDirection(Vector2 screenDir, float speed) => Movement.MoveInDirection(screenDir, speed);

    public void SetVelocity(Vector2 v) => Movement.SetVelocity(v);
    public void StopMovement() => Movement.StopMovement();

    // ===== Dash/Dodge =====
    public bool TryEvade()
    {
        if (!CanEvade || !Input.ConsumeEvade()) return false;
        bool running = GetLocomotionState() == RunState;
        Machine.ChangeState(running ? DashState : DodgeState);
        return true;
    }

    public void StartEvadeCooldown() => evadeReadyTime = Time.time + evadeCooldown;
    public void TriggerPerfectDodge()
    {
        PerfectDodged?.Invoke();
        if (perfectDodgeVFX != null) Destroy(Instantiate(perfectDodgeVFX, transform.position, Quaternion.identity), 1f);
        if (slowRoutine != null) StopCoroutine(slowRoutine); // đang chậm mà né chuẩn tiếp: đếm lại từ đầu
        slowRoutine = StartCoroutine(SlowWorld());
    }

    private IEnumerator SlowWorld()
    {
        Time.timeScale = slowScale;
        Time.fixedDeltaTime = baseFixedDeltaTime * slowScale; // vật lý không giật khi chậm
        yield return new WaitForSecondsRealtime(slowDuration); // giây thật, không bị chính hiệu ứng chậm kéo dài
        RestoreTime();
    }

    private void RestoreTime()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baseFixedDeltaTime;
        slowRoutine = null;
    }

    internal void EndPerfectDodgeSlowMotion()
    {
        ImpactFeedback.EndHitStopNow();
        if (slowRoutine == null) return;
        StopCoroutine(slowRoutine);
        RestoreTime();
    }

    // ===== Attack/Parry =====
    public Vector2 FacingScreenDir
        => IsoDirection.ToIso(IsoDirection.ToVector(Facing), IsoYScale);

    public Vector2 AttackHitboxCenter
        => Rb.position + IsoDirection.ToIso(IsoDirection.ToVector(Facing), IsoYScale) * attackReach;

    /// <summary>Đòn ứng với nút vừa bấm (heavy ưu tiên), null nếu không bấm gì.</summary>
    public PlayerAttackData ConsumeAttackInput()
    {
        if (!Weapon.CanAttack) return null; // vừa đổi vũ khí: Normal/Heavy đang hồi chiêu
        if (Input.ConsumeHeavyAttack()) return heavyAttack;
        if (Input.ConsumeAttack()) return normalAttack;
        return null;
    }

    /// <summary>Gọi từ Idle/Walk/Run: có bấm đánh thì vào AttackState với đúng đòn.</summary>
    public bool TryAttack()
    {
        var attack = ConsumeAttackInput();
        if (attack == null) return false;
        AttackState.SetAttack(attack);
        Machine.ChangeState(AttackState);
        return true;
    }

    // ===== Die / Respawn =====
    public void Die()
    {
        if (IsDead) return;
        Machine.ChangeState(DieState);
        if (CurrentStarDrop != null) Destroy(CurrentStarDrop.gameObject);
        CurrentStarDrop = Instantiate(StarDropPrefab, transform.position, Quaternion.identity);
        CurrentStarDrop.Init();
        StarAnnouncement.Instance.SpawnAny("Your pages scatter where you fell. Collect them again.");
        SoundManager.Instance.PlaySFX(SoundManager.Instance.Block_Sound);
    }

    public void Revive(Vector2 position)
    {
        if (!IsDead || DieState.WaitingForVoice) return;
        Movement.Teleport(position);
        Movement.ResetFacing();
        Machine.ChangeState(ReviveState);
        PlayerHP.RegainHP(PlayerHP.MaxHealth);
        PlayerStamina.RegainStamina(PlayerStamina.MaxStamina);
        PlayerInformation.RegainPotions();
        IsInvulnerable = true;
    }

    // Vị trí hồi sinh hiện tại: checkpoint nếu có SpawnerManager, không thì chỗ đứng lúc vào scene
    public Vector2 GetRespawnPosition()
    {
        if (StoryManager.Instance != null && StoryManager.Instance.TryGetSpawnOverride(out Vector2 storySpawn))
            return storySpawn; // đã sang góc nhìn thật: luôn ở cuối map
        return SpawnerManager.Instance != null ? SpawnerManager.Instance.GetSpawnPosition(this) : InitialPosition;
    }

    private void HandleDeathSequenceFinished()
    {
        if (!autoRespawn) return;

        if (SpawnerManager.Instance != null)
            SpawnerManager.Instance.ScheduleRespawn(this, DieState.HasDeathVoice ? 0f : respawnDelay);
        else
            Revive(InitialPosition); // scene không có SpawnerManager: hồi sinh ngay tại chỗ ban đầu
    }

    public void RaiseDied() => Died?.Invoke();
    public void RaiseDeathSequenceFinished() => DeathSequenceFinished?.Invoke();

    // ===== Animation (Blend Tree 8 hướng) =====
    /// <summary>
    /// Chuyển sang blend tree của hành động ("Idle", "Walk", "Run", "Punch"...).
    /// Hướng do blend tree tự chọn qua FaceX/FaceY nên không cần truyền.
    /// Gọi mỗi frame cũng được: state không đổi thì bỏ qua.
    /// </summary>
    public void PlayAnimation(string stateName, bool restart = false)
    {
        int hash = Animator.StringToHash(stateName);
        if (hash == currentStateHash && !restart) return;

        if (!animator.HasState(0, hash))
        {
            Debug.LogWarning($"[PlayerController] Animator chưa có state '{stateName}'", this);
            return;
        }

        UpdateAnimatorFacing(); // set hướng trước khi Play để frame đầu đúng clip
        animator.Play(hash, 0, 0f);
        currentStateHash = hash;
    }

    /// <summary>Cho clip không loop (attack, parry, die...): đã chạy hết chưa.</summary>
    public bool IsAnimationFinished
    {
        get
        {
            var info = animator.GetCurrentAnimatorStateInfo(0);
            return info.shortNameHash == currentStateHash && info.normalizedTime >= 1f;
        }
    }

    /// <summary>Gửi hướng hiện tại cho blend tree.</summary>
    private void UpdateAnimatorFacing()
    {
        Vector2 dir = IsoDirection.ToVector(Facing);
        animator.SetFloat(FaceXParam, dir.x);
        animator.SetFloat(FaceYParam, dir.y);
    }

}
