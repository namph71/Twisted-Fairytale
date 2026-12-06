using UnityEngine;

/// <summary>
/// Đỡ đòn (F). Đứng yên, tạo collider chặn đạn tối đa 0,5 giây.
/// Mặc định trừ 10 stamina khi ấn F, mỗi đòn đỡ được trừ 5 stamina. Khi hết stamina thì không được đỡ
/// </summary>
public class PlayerBlockState : PlayerState
{
    private const float MaxBlockDuration = 0.5f;
    private float Duration => Mathf.Min(player.blockDuration, MaxBlockDuration);
    private bool WindowExpired => Time.time - blockStartedAt >= Duration;
    private float blockStartedAt;
    private bool restoredStamina;

    public PlayerBlockState(PlayerController p, PlayerStateMachine m) : base(p, m) { }

    // Đủ stamina để bắt đầu đỡ VÀ đỡ được ít nhất 1 đòn. Kiểm tra trước khi ChangeState vào đây
    public bool CanStart => !player.PlayerStamina.IsTired(player.blockStartCost + player.blockHitCost);

    public override void Enter()
    {
        base.Enter();
        blockStartedAt = Time.time;
        restoredStamina = false;
        player.StopMovement();
        player.PlayerStamina.ConsumeStamina(player.blockStartCost);
        if (player.blockShield != null) player.blockShield.SetActive(true); // collider chặn đạn
        player.PlayAnimation("Block", restart: true);
        player.currentStateName = "Block";
        player.Weapon.PerformAttack?.Invoke(Duration, AttackType.Block);
    }

    // PlayerHP gọi khi bị trúng đòn lúc đang đỡ. true = đỡ được, không mất máu
    public bool TryBlockHit(bool restoreStamina, float extraStaminaCost = 0f)
    {
        float staminaCost = player.blockHitCost + extraStaminaCost;
        if (WindowExpired || !player.PlayerStamina.TryConsume(staminaCost))
        {
            machine.ChangeState(player.GetLocomotionState()); // hết sức: vỡ thế, đòn này trúng
            return false;
        }

        if (restoreStamina && !restoredStamina)
        {
            restoredStamina = true;
            player.PlayerStamina.RegainStamina(10f);
        }
        player.PlayerHP.ShowBlockFlash();
        if (player.PlayerHP.CurrentHealth < player.PlayerHP.MaxHealth)
            player.PlayerHP.RegainHP(5f);
        if (player.blockHitVFX != null)
        {
            // đỡ trúng chỉ sinh thêm VFX quanh player
            Object.Destroy(Object.Instantiate(player.blockHitVFX, player.transform.position, Quaternion.identity), 1f);
            SoundManager.Instance.PlaySFX(SoundManager.Instance.Block_Sound);
        }
        return true;
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
        if (WindowExpired)
            machine.ChangeState(player.GetLocomotionState());
    }

    public override void PhysicsUpdate()
    {
        if (WindowExpired)
            machine.ChangeState(player.GetLocomotionState());
        else
            player.StopMovement();
    }

    public override void Exit()
    {
        base.Exit();
        if (player.blockShield != null) player.blockShield.SetActive(false);
        // Đặt ở Exit để mọi đường thoát (thả F, hết giờ, vỡ thế) đều reset thanh Block
        player.Weapon.PerformAttack?.Invoke(0, AttackType.Block);
    }
}
