using System.Collections;
using UnityEngine;

public class FiveFireBullets : BaseBossAbility
{
    [SerializeField] private HomingProjectile HomingPrefab;
    [SerializeField] private float Interval;
    [SerializeField] private int BulletNumbers = 5;

    public override IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && HasTarget && TryStartStandardAttackAnimation())
            {
                guardianVoice?.PlayAttack2();
                for (int i = 0; i < BulletNumbers; i++)
                {
                    if (!HasTarget || !enemy.IsAttackDelayComplete) break;

                    HomingProjectile bullet = Instantiate(HomingPrefab, enemy.transform.position, HomingPrefab.transform.rotation);
                    bullet.Init(enemy.gameObject, enemy.TargetPlayer.GetComponent<IDamageable>());
                    yield return new WaitForSeconds(Interval);
                }
                yield return new WaitForSeconds(Cooldown);
            }
            yield return null;
        }
    }

    private bool HasTarget => enemy.TargetPlayer != null && !enemy.TargetPlayer.IsDead;
}
