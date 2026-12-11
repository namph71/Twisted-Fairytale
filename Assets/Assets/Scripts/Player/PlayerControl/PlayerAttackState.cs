using UnityEngine;

/// <summary>
/// Đòn đánh 1 nhát, chia 3 pha theo thời gian:
///   [0, hitStart)        vung tay, nhích tới nếu đòn có tốc độ lao
///   [hitStart, hitEnd]   hitbox bật - gây damage (mỗi mục tiêu tối đa 1 lần / nhát)
///   (hitEnd, duration)   hồi chiêu  - có thể dash/dodge để ngắt hồi chiêu
/// </summary>
public class PlayerAttackState : PlayerState
{
    private PlayerAttackData current;
    private bool hasSpawnedAttack;
    private bool isUltimate;
    private readonly PlayerWeapon weapon;
    private bool IsHeavy => current == weapon.CurrentWeaponEquipped.weaponData.HeavyAttack;
    private float RawDamage => current.Damage * StarManager.Instance.GetStarsMultiplier(StatType.Damage) *
                               weapon.CurrentWeaponEquipped.DamageMultiplier;
    public PlayerAttackState(PlayerController p, PlayerStateMachine m) : base(p, m)
    {
        weapon = p.GetComponent<PlayerWeapon>();
    }

    // ultimate = true: spawn theo hướng chính xác tới mục tiêu (như PlayerWeapon cũ), không theo 8 hướng
    public void SetAttack(PlayerAttackData data, bool ultimate = false)
    {
        current = data;
        isUltimate = ultimate;
    }

    public override void Enter() => BeginSwing();

    private void BeginSwing()
    {
        base.Enter();
        player.Attack.AimForAttack();
        hasSpawnedAttack = false;
        player.PlayAnimation(current.AnimName, restart: true);
        player.currentStateName = "Attack";
        if (!isUltimate && IsHeavy) SoundManager.Instance?.PlayWeaponSound(WeaponSound.HeavyTransform);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (!hasSpawnedAttack && StateTime >= current.HitStart)
        {
            hasSpawnedAttack = true;

            // Đúng lúc hitbox bật: phát âm theo loại đòn
            WeaponSound hitSound = isUltimate ? WeaponSound.Ultimate
                                 : IsHeavy ? WeaponSound.HeavyAttack
                                 : WeaponSound.NormalAttack;
            SoundManager.Instance?.PlayWeaponSound(hitSound);

            if (isUltimate)
            {
                player.Voice.PlayUltimate(weapon.CurrentWeaponEquipped.weaponData.Type);
                SpawnUltimate();
            }
            else
            {
                player.Voice.TryAttack();
                SpawnNormal();
            }
        }

        if (StateTime >= Mathf.Min(current.HitEnd, current.Duration) && player.TryEvade()) return;
        if (StateTime < current.Duration) return;
        var next = player.ConsumeAttackInput();
        if (next != null)
        {
            SetAttack(next); // nhát thường nối combo: tắt cờ ultimate
            BeginSwing();
            return;
        }
        machine.ChangeState(player.GetLocomotionState());
    }

    // Normal / Heavy: theo hướng người chơi (8 hướng), góc lấy từ PlayerAttackData
    private void SpawnNormal()
    {
        Vector2 forward = IsoDirection.ToIso(IsoDirection.ToVector(player.Facing), player.IsoYScale);
        Vector2 spawnPos = player.AttackHitboxCenter + forward * current.SpawnForward;
        HitDealer spawned = Object.Instantiate(current.Prefab, spawnPos, current.GetRotation(player.Facing), player.transform);
        spawned.InitPlayerAttack(player, RawDamage, current.HitEnd - current.HitStart);
    }

    // Ultimate: hướng chính xác tới mục tiêu, giống đoạn cũ trong PlayerWeapon.PerformUltimate
    private void SpawnUltimate()
    {
        Transform target = player.Attack.CurrentTarget;
        Vector2 worldDir = target != null
            ? (Vector2)target.position - player.Rb.position                                 // có mục tiêu: chĩa thẳng vào nó
            : IsoDirection.ToIso(IsoDirection.ToVector(player.Facing), player.IsoYScale);   // không có: bắn theo hướng đang nhìn

        float angle = Mathf.Atan2(worldDir.y, worldDir.x) * Mathf.Rad2Deg - 90f; // -90 vì beam nằm dọc trục Y
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);

        // Ultimate giữ thời gian tồn tại riêng theo UltimateAOELifespan.
        HitDealer spawned = Object.Instantiate(current.Prefab, player.AttackHitboxCenter, rot);
        spawned.InitPlayerAttack(player, RawDamage, weapon.CurrentWeaponEquipped.weaponData.UltimateAOELifespan);

        if (spawned.TryGetComponent(out MovingProjectile projectile))
        {
            // Launch nhận hướng màn hình: đổi hướng world ngược lại qua isoYScale để bay đúng vào mục tiêu
            Vector2 screenDir = new Vector2(worldDir.x, worldDir.y / player.IsoYScale);
            projectile.Launch(screenDir, player.IsoYScale);
        }
    }

    public override void PhysicsUpdate()
    {
        if (StateTime < current.HitEnd && current.LungeSpeed > 0f && player.Attack.ShouldLunge())
            player.MoveInDirection(IsoDirection.ToVector(player.Facing), current.LungeSpeed);
        else
            player.StopMovement();
    }
}
