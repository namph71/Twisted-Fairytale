using UnityEngine;

/// <summary>
/// Tên parameter dùng chung cho mọi Animator Controller của enemy.
/// Đổi tên parameter trong Controller thì chỉ sửa ở đây.
/// </summary>
public static class AnimParams
{
    public const string Facing = "Facing";
    public const string Attack = "Attack";
    public const string Dead = "Dead";

    public static readonly int FacingHash = Animator.StringToHash(Facing);
    public static readonly int AttackHash = Animator.StringToHash(Attack);
    public static readonly int DeadHash = Animator.StringToHash(Dead);
}

/// <summary>
/// Gắn lên SmallEnemy (root, chung chỗ với Animator).
/// Chỉ đẩy parameter cho Animator; chuyển state Move / Attack / Die do Animator Controller lo.
/// 4 con khác animation dùng chung script này, mỗi con 1 Animator Override Controller.
/// Cần: EnemyChase (IsMoving, MoveDirection, ScreenDirTo), Bite (OnBiteStart) trên BiteRange, BaseEnemy (IsDead).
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
    private Vector2 frontDir;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        chase = GetComponent<EnemyChase>();
        enemy = GetComponent<BaseEnemy>();
        bite = GetComponentInChildren<Bite>(true); // Bite nằm trên BiteRange (con)

        float r = frontAngle * Mathf.Deg2Rad;
        frontDir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));

        CheckParam(AnimParams.Facing, AnimatorControllerParameterType.Float);
        CheckParam(AnimParams.Attack, AnimatorControllerParameterType.Trigger);
        CheckParam(AnimParams.Dead, AnimatorControllerParameterType.Bool);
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

    private void OnEnable() { if (bite != null) bite.OnBiteStart += HandleBiteStart; }
    private void OnDisable() { if (bite != null) bite.OnBiteStart -= HandleBiteStart; }

    private void Update()
    {
        anim.SetBool(AnimParams.DeadHash, enemy.IsDead);
        // Đứng yên (kể cả lúc DoAttack tạm dừng) thì giữ hướng cũ
        if (chase.IsMoving) Face(chase.MoveDirection);
    }

    // Bite bắt đầu lượt cắn: quay mặt về player rồi chơi Attack
    private void HandleBiteStart(PlayerController player)
    {
        Face(chase.ScreenDirTo(player.Rb.position));
        anim.SetTrigger(AnimParams.AttackHash);
    }

    private void Face(Vector2 screenDir) =>
        anim.SetFloat(AnimParams.FacingHash, Vector2.Dot(screenDir, frontDir) >= 0f ? 1f : 0f);
}