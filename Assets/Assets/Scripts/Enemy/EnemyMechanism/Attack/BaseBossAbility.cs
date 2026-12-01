using System.Collections;
using UnityEngine;

public class BaseBossAbility : MonoBehaviour
{
    [SerializeField] protected HitDealer Prefab;
    [SerializeField] protected float Cooldown;
    [SerializeField] protected bool RequireAwaken;
    protected BaseEnemy enemy;

    /// <summary>Chiêu được phép dùng ở giai đoạn câu chuyện hiện tại không.</summary>
    protected bool CanUse =>
        !RequireAwaken || (StoryManager.Instance != null && StoryManager.Instance.Phase >= StoryPhase.TrueStory);

    protected virtual void Awake()
    {
        enemy = GetComponent<BaseEnemy>();
    }

    protected virtual void OnEnable()
    {
        StartCoroutine(PerformAbility());
    }

    public virtual IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && enemy.TargetPlayer != null)
            {
                HitDealer attackSpawned = Instantiate(Prefab, enemy.TargetPlayer.AttackHitboxCenter, Prefab.transform.rotation);
                attackSpawned.Init(enemy.gameObject, Prefab.damage, enemy.attackHitMask, 1f);
                yield return new WaitForSeconds(Cooldown);
            }
            yield return null;
        }
    }
}