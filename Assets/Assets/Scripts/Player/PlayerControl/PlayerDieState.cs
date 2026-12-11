using UnityEngine;

/// <summary>
/// Chết: state cuối, không tự chuyển sang state nào khác.
/// Chỉ thoát ra khi gọi PlayerController.Revive().
///
/// Trình tự:
///   Enter        -> dừng lại, tắt va chạm, chơi animation Die, bắn event Died
///   sau lời thoại và khoảng chờ -> bắn event DeathSequenceFinished
/// </summary>
public class PlayerDieState : PlayerState
{
    private bool sequenceFinished;
    private float? voiceEndedAt;
    internal bool HasDeathVoice { get; private set; }
    internal bool WaitingForVoice => HasDeathVoice && !sequenceFinished;

    public PlayerDieState(PlayerController p, PlayerStateMachine m) : base(p, m) { }

    public override void Enter()
    {
        base.Enter();
        sequenceFinished = false;

        player.StopMovement();
        player.IsInvulnerable = true;   // chặn mọi damage tiếp theo
        player.Rb.simulated = false;    // tắt va chạm: enemy đi xuyên qua, không bị đẩy xác

        player.PlayAnimation("Die", restart: true);
        voiceEndedAt = null;
        HasDeathVoice = player.Voice.PlayDeath();
        player.RaiseDied();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (sequenceFinished) return;
        if (HasDeathVoice)
        {
            if (player.Voice.IsPlaying) return;
            voiceEndedAt ??= Time.unscaledTime;
            if (Time.unscaledTime < voiceEndedAt.Value + 1f || Time.timeScale == 0f) return;
        }
        else if (StateTime < player.deathSequenceTime) return;

        sequenceFinished = true;
        player.RaiseDeathSequenceFinished();
    }

    public override void Exit()
    {
        // Chỉ chạy khi Revive()
        player.Rb.simulated = true;
        player.IsInvulnerable = false;
    }
}
