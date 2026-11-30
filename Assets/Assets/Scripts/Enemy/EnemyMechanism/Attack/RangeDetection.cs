using UnityEngine;

public class RangeDetection : MonoBehaviour
{
    private BaseEnemy enemy;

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

    private void OnTriggerEnter2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponent<PlayerController>();
        if (player != null && !player.IsDead) enemy.TargetPlayer = player;
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponent<PlayerController>();
        if (player != null && enemy.TargetPlayer == player) enemy.TargetPlayer = null;
    }

    // Player chết rồi bị dịch chuyển về điểm hồi sinh: không có Exit, nên tự quên mục tiêu
    private void ForgetTarget()
    {
        if (enemy != null) enemy.TargetPlayer = null;
    }
}