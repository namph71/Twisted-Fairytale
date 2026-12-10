using System;
using System.Collections;
using UnityEngine;

public class RangeDetection : MonoBehaviour
{
    private const float BossRecoveryDelay = 10f;
    [Tooltip("Tick cho Guardian/boss: phát hiện người chơi thì hiện thanh máu ở đỉnh HUD")]
    [SerializeField] private bool DoCallGuardianBar;
    private BaseEnemy enemy;
    private EnemyHP bossHealth;
    private Coroutine recoveryRoutine;
    private PlayerController observedPlayer;

    /// <summary>Guardian phát hiện người chơi: (enemy, tên hiển thị).</summary>
    public static event Action<BaseEnemy, string> PlayerDetected;
    /// <summary>Guardian thôi nhắm người chơi (người chơi rời vùng, chết, hoặc Guardian chết).</summary>
    public static event Action<BaseEnemy> PlayerHidden;

    private void Awake()
    {
        enemy = GetComponentInParent<BaseEnemy>();
        if (DoCallGuardianBar) bossHealth = enemy.GetComponent<EnemyHP>();
    }

    private void Start()
    {
        observedPlayer = PlayerController.Instance;
        if (observedPlayer != null) observedPlayer.Died += OnPlayerDied;
    }

    private void OnDestroy()
    {
        if (observedPlayer != null) observedPlayer.Died -= OnPlayerDied;
    }

    // Guardian chết (bị SetActive false) cũng không có Exit: báo ẩn thanh máu
    private void OnDisable()
    {
        CancelRecovery();
        if (enemy != null && enemy.TargetPlayer != null) ForgetTarget();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponent<PlayerController>();
        if (player != null && !player.IsDead)
        {
            CancelRecovery();
            enemy.TargetPlayer = player;
            if (DoCallGuardianBar) PlayerDetected?.Invoke(enemy, enemy.enemyData.DisplayName);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponent<PlayerController>();
        if (player == null || enemy.TargetPlayer != player) return;

        ForgetTarget();
        if (bossHealth != null && !enemy.IsDead)
            recoveryRoutine = StartCoroutine(RecoverAfterLeaving());
    }

    private IEnumerator RecoverAfterLeaving()
    {
        yield return new WaitForSeconds(BossRecoveryDelay);
        recoveryRoutine = null;
        if (enemy.TargetPlayer == null) RecoverBossHealth();
    }

    private void OnPlayerDied()
    {
        if (!isActiveAndEnabled || enemy == null || enemy.TargetPlayer != observedPlayer) return;

        CancelRecovery();
        ForgetTarget();
        RecoverBossHealth();
    }

    private void CancelRecovery()
    {
        if (recoveryRoutine == null) return;
        StopCoroutine(recoveryRoutine);
        recoveryRoutine = null;
    }

    private void RecoverBossHealth()
    {
        if (bossHealth != null && !enemy.IsDead && bossHealth.CurrentHealth < bossHealth.MaxHealth)
            bossHealth.RegainHP(bossHealth.MaxHealth - bossHealth.CurrentHealth);
    }

    private void ForgetTarget()
    {
        if (enemy == null) return;
        enemy.TargetPlayer = null;
        if (DoCallGuardianBar) PlayerHidden?.Invoke(enemy);
    }
}
