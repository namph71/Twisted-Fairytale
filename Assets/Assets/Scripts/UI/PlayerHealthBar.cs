using UnityEngine;

/// <summary>Thanh máu đỏ của player ở đáy HUD. Không cần kéo Target: tự lấy PlayerHP của Player.</summary>
public class PlayerHealthBar : UIHealthBar
{
    protected override IHealth FindHealth() =>
        PlayerController.Instance != null ? PlayerController.Instance.PlayerHP : FindFirstObjectByType<PlayerHP>();
}