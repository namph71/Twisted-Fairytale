using UnityEngine;

/// <summary>
/// Tên parameter dùng chung cho mọi Animator Controller của enemy.
/// Đổi tên parameter trong Controller thì chỉ sửa ở đây.
/// </summary>
public static class AnimParams
{
    public const string Facing = "Facing";
    public const string Attack = "Attack";
    public const string Attack2 = "Attack2";
    public const string Dead = "Dead";

    public static readonly int FacingHash = Animator.StringToHash(Facing);
    public static readonly int AttackHash = Animator.StringToHash(Attack);
    public static readonly int Attack2Hash = Animator.StringToHash(Attack2);
    public static readonly int DeadHash = Animator.StringToHash(Dead);
}

/// <summary>
/// Gắn lên enemy (root, chung chỗ với Animator).
/// Chỉ đẩy parameter cho Animator; chuyển state Move / Attack / Attack2 / Die do Animator Controller lo.
/// Nghe đòn đánh từ BiteRange: Bite (slime thường) hoặc SlimeAttack (BigSlime: cắn = Attack, đẩy = Attack2).
/// Cần: EnemyChase (IsMoving, MoveDirection, ScreenDirTo), BaseEnemy (IsDead).
/// </summary>
[RequireComponent(typeof(Animator))]
public class SmallEnemyAnimator : MonoBehaviour
{
    [Tooltip("Góc của bộ sprite Front trên màn hình. Back = góc này + 180")]
    [SerializeField] private float frontAngle = 45f;

    private Animator anim;
    private EnemyChase chase;
    private BaseEnemy enemy;
    private Bite bite;
    private SlimeAttack slimeAttack;
    private Vector2 frontDir;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        chase = GetComponent<EnemyChase>();
        enemy = GetComponent<BaseEnemy>();
        bite = GetComponentInChildren<Bite>(true);        // nằm trên BiteRange (con)
        slimeAttack = GetComponentInChildren<SlimeAttack>(true); // nằm trên BiteRange (con), chỉ BigSlime có

        float r = frontAngle * Mathf.Deg2Rad;
        frontDir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));

        CheckParam(AnimParams.Facing, AnimatorControllerParameterType.Float);
        CheckParam(AnimParams.Attack, AnimatorControllerParameterType.Trigger);
        CheckParam(AnimParams.Dead, AnimatorControllerParameterType.Bool);
        if (slimeAttack != null) CheckParam(AnimParams.Attack2, AnimatorControllerParameterType.Trigger);
    }

    // Controller thiếu / gõ sai tên / sai kiểu parameter -> báo đỏ trong Console, click vào là ra object
    private void CheckParam(string name, AnimatorControllerParameterType type)
    {
        foreach (var p in anim.parameters)
        {
            if (p.name != name) continue;
            if (p.type != type)
                Debug.LogError($"[{name}] trong Animator của {gameObject.name} phải là {type}, đang là {p.type}", this);
            return;
        }
        Debug.LogError($"Animator của {gameObject.name} thiếu parameter [{name}] ({type}). Kiểm tra lại chính tả trong Controller", this);
    }

    private void OnEnable()
    {
        if (bite != null) bite.OnBiteStart += HandleBiteStart;
        if (slimeAttack != null) slimeAttack.OnAttackStart += HandleSlimeAttackStart;
    }

    private void OnDisable()
    {
        if (bite != null) bite.OnBiteStart -= HandleBiteStart;
        if (slimeAttack != null) slimeAttack.OnAttackStart -= HandleSlimeAttackStart;
    }

    private void Update()
    {
        anim.SetBool(AnimParams.DeadHash, enemy.IsDead);
        // Đứng yên (kể cả lúc DoAttack tạm dừng) thì giữ hướng cũ
        if (chase.IsMoving) Face(chase.MoveDirection);
    }

    // Slime thường cắn
    private void HandleBiteStart(PlayerController player) => PlayAttack(player, AnimParams.AttackHash);

    // BigSlime: cắn -> Attack, đẩy lùi -> Attack2
    private void HandleSlimeAttackStart(PlayerController player, bool push) =>
        PlayAttack(player, push ? AnimParams.Attack2Hash : AnimParams.AttackHash);

    // Quay mặt về player rồi chơi đòn
    private void PlayAttack(PlayerController player, int triggerHash)
    {
        if (player != null) Face(chase.ScreenDirTo(player.Rb.position));
        anim.SetTrigger(triggerHash);
    }

    private void Face(Vector2 screenDir) =>
        anim.SetFloat(AnimParams.FacingHash, Vector2.Dot(screenDir, frontDir) >= 0f ? 1f : 0f);
}