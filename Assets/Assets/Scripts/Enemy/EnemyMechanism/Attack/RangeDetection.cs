using System;
using UnityEngine;

public class RangeDetection : MonoBehaviour
{
    [Tooltip("Tick cho Guardian/boss: phát hiện người chơi thì hiện thanh máu ở đỉnh HUD")]
    [SerializeField] private bool DoCallGuardianBar;
    private BaseEnemy enemy;

    /// <summary>Guardian phát hiện người chơi: (enemy, tên hiển thị).</summary>
    public static event Action<BaseEnemy, string> PlayerDetected;
    /// <summary>Guardian thôi nhắm người chơi (người chơi rời vùng, chết, hoặc Guardian chết).</summary>
    public static event Action<BaseEnemy> PlayerHidden;

    private void Awake()
    {
        enemy = GetComponentInParent<BaseEnemy>();
    }

    private void Start()
    {
        if (PlayerController.Instance != null) PlayerController.Instance.Died += ForgetTarget;
    }

    private void OnDestroy()
    {
        if (PlayerController.Instance != null) PlayerController.Instance.Died -= ForgetTarget;
    }

    // Guardian chết (bị SetActive false) cũng không có Exit: báo ẩn thanh máu
    private void OnDisable()
    {
        if (enemy != null && enemy.TargetPlayer != null) ForgetTarget();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponent<PlayerController>();
        if (player != null && !player.IsDead)
        {
            enemy.TargetPlayer = player;
            if (DoCallGuardianBar) PlayerDetected?.Invoke(enemy, enemy.enemyData.DisplayName);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponent<PlayerController>();
        if (player != null && enemy.TargetPlayer == player) ForgetTarget();
    }

    // Player chết rồi bị dịch chuyển về điểm hồi sinh: không có Exit, nên tự quên mục tiêu
    private void ForgetTarget()
    {
        if (enemy == null) return;
        enemy.TargetPlayer = null;
        if (DoCallGuardianBar) PlayerHidden?.Invoke(enemy);
    }
}