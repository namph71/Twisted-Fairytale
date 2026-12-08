using System.Collections;
using UnityEngine;

public class SpinningLines : BaseBossAbility
{
    [SerializeField] private float spawnInterval = 0.2f;
    [SerializeField] private float angleStep = 30f;
    [SerializeField] private int turns = 4;
    [Tooltip("Mỗi line tồn tại bao lâu")]
    [SerializeField] private float lineLifetime = 1f;

    // 360 / 30 x 4 vòng = 48 line
    private int LineCount => Mathf.RoundToInt(360f / angleStep * turns);

    public override IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && enemy.TargetPlayer != null && TryStartStandardAttackAnimation())
            {
                // Line đầu tiên chĩa về phía player, các line sau xoay thêm angleStep mỗi lần
                Vector2 d = enemy.TargetPlayer.Rb.position - (Vector2)enemy.transform.position;
                float angle = Mathf.Atan2(d.y / enemy.TargetPlayer.IsoYScale, d.x) * Mathf.Rad2Deg + 90f;

                for (int i = 0; i < LineCount; i++)
                {
                    if (enemy.TargetPlayer == null || enemy.TargetPlayer.IsDead) break;

                    HitDealer line = Instantiate(Prefab, enemy.transform.position, Quaternion.Euler(60f, 0f, angle));
                    line.Init(enemy.gameObject, Prefab.damage, enemy.attackHitMask, lineLifetime);

                    // BeamArm tắt sẵn hình ảnh lúc khởi tạo, phải gọi Play mới hiện cảnh báo và bắn beam
                    BeamArm beam = line.GetComponentInChildren<BeamArm>();
                    if (beam != null) beam.Play();

                    angle += angleStep;
                    yield return new WaitForSeconds(spawnInterval * AttackCadenceMultiplier);
                }
                yield return new WaitForSeconds(Cooldown * AttackCadenceMultiplier);
            }
            yield return null;
        }
    }
}
