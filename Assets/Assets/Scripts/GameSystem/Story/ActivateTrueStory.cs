using UnityEngine;

/// <summary>Mở góc nhìn thật sau khi boss cuối Map 1 kết thúc hoạt ảnh chết.</summary>
public class ActivateTrueStory : MonoBehaviour
{
    private BaseEnemy boss;

    private void Awake()
    {
        boss = GetComponent<BaseEnemy>();
        boss.DeathFinished += OnBossDefeated;
    }

    private void OnDestroy()
    {
        if (boss != null) boss.DeathFinished -= OnBossDefeated;
    }

    private void OnBossDefeated() => StoryManager.Instance?.EnterTrueStory();
}
