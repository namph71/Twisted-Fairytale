using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Input cho PC: đọc thẳng phím/chuột.
///   Di chuyển: WASD | Dash: C
///   Chuột trái: bấm nhả nhanh = đòn thường; giữ = heavy
/// </summary>
[DefaultExecutionOrder(-100)] // chạy trước PlayerController để input luôn là của frame hiện tại
public class PlayerInputReader : MonoBehaviour
{
    [Tooltip("Bấm sớm trong khoảng này vẫn được tính (vd: bấm dash khi đang attack)")]
    [SerializeField] private float bufferTime = 0.15f;
    private PlayerWeapon playerWeapon;
    public Vector2 Move { get; private set; }

    private float attackTime = -1f, heavyAttackTime = -1f, evadeTime = -1f, dashTime = -1f, dodgeTime = -1f, blockTime = -1f;

    [Header("Chuột trái: bấm = đòn thường, giữ = heavy")]
    [Tooltip("Thả tay trước mốc này = đòn thường")]
    [SerializeField] private float tapMaxTime = 0.2f;
    [Tooltip("Giữ tới mốc này = lực tối đa (phạm vi lớn nhất)")]
    [SerializeField] private float fullChargeTime = 1.0f;
    [Tooltip("Bật: đạt lực tối đa thì tự tung đòn, không chờ thả tay")]
    [SerializeField] private bool autoReleaseAtFullCharge = true;

    private float lmbPressTime = -1f; // -1 = không đang giữ
    /// <summary>Đã giữ quá mốc bấm nhanh, đang tích lực heavy.</summary>
    public bool IsChargingHeavy => lmbPressTime >= 0f && Time.time - lmbPressTime >= tapMaxTime;
    public bool BlockHeld { get; private set; } // F đang được giữ
    private void Awake()
    {
        playerWeapon = GetComponent<PlayerWeapon>();       
    }

    private void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null) return;
        float x = 0f, y = 0f;
        if (kb.aKey.isPressed) x -= 1f;
        if (kb.dKey.isPressed) x += 1f;
        if (kb.sKey.isPressed) y -= 1f;
        if (kb.wKey.isPressed) y += 1f;
        Vector2 raw = new Vector2(x, y);
        // W = lên-phải, A = lên-trái, S = xuống-trái, D = xuống-phải. ClampMagnitude: bấm 2 phím vẫn dài 1
        Move = Vector2.ClampMagnitude(new Vector2(raw.x + raw.y, raw.y - raw.x) * 0.70710678f, 1f);
        if (kb.cKey.wasPressedThisFrame)
        {
            if (PlayerController.Instance.currentStateName == "PlayerRunState" || PlayerController.Instance.currentStateName == "PlayerDashState")
            {
                if (!PlayerController.Instance.PlayerStamina.IsTired(10)) dashTime = Time.time;
                SoundManager.Instance.PlaySFX(SoundManager.Instance.Dash_Sound);
            }
            else
            {
                if (!PlayerController.Instance.PlayerStamina.IsTired(10)) dodgeTime = Time.time;
                SoundManager.Instance.PlaySFX(SoundManager.Instance.Dodge_Sound);
            }
            playerWeapon.PerformAttack?.Invoke(PlayerController.Instance.dashDuration, AttackType.Dash);
        }
        if (kb.fKey.wasPressedThisFrame) blockTime = Time.time; // giữ nguyên: lúc bấm xuống để vào Block
        BlockHeld = kb.fKey.isPressed;                          // mới: giữ F thì còn block
        if (mouse != null) ReadAttackButton(mouse.leftButton);
        // Nut so 1 2 3
        if (kb.digit1Key.wasPressedThisFrame) playerWeapon.DoChangeWeapon(0);
        if (kb.digit2Key.wasPressedThisFrame) playerWeapon.DoChangeWeapon(1);
        if (kb.digit3Key.wasPressedThisFrame) playerWeapon.DoChangeWeapon(2);
        // Ultimate
        if (kb.rKey.wasPressedThisFrame) playerWeapon.PerformUltimate();
        // Bat stat
        if (kb.bKey.wasPressedThisFrame) InGameManager.Instance.Stat();
        // Bat weapon
        if (kb.qKey.wasPressedThisFrame) InGameManager.Instance.ShowWeapons();
        // Nut 4 5 
        if (kb.digit4Key.wasPressedThisFrame) PlayerController.Instance.PlayerHP.UseHealthPotion();
        if (kb.digit5Key.wasPressedThisFrame) PlayerController.Instance.PlayerStamina.UseStaminaPotion();
    }

    private void ReadAttackButton(ButtonControl lmb)
    {
        if (lmb.wasPressedThisFrame) lmbPressTime = Time.time;
        if (lmbPressTime < 0f) return;
        float held = Time.time - lmbPressTime;
        // !isPressed: chặn trường hợp lỡ mất sự kiện thả (alt-tab giữa chừng)
        bool released = lmb.wasReleasedThisFrame || !lmb.isPressed;

        if (released)
        {
            if (held < tapMaxTime)
            {
                attackTime = Time.time; // bấm nhanh
                playerWeapon.PerformAttack?.Invoke(playerWeapon.CurrentWeaponEquipped.weaponData.NormalAttack.Duration, AttackType.Normal);
            }
            else
            {
                FireHeavy();                // giữ chưa tới max: lực theo thời gian giữ
            }
            lmbPressTime = -1f;
        }
        else if (autoReleaseAtFullCharge && held >= fullChargeTime)
        {
            FireHeavy();       // giữ tới max: tự tung đòn mạnh nhất
            lmbPressTime = -1f;  // phải thả ra rồi bấm lại mới tích tiếp
        }
    }

    private void FireHeavy()
    {
        if (playerWeapon.CurrentWeaponEquipped.Level < 5) return;
        heavyAttackTime = Time.time;
        playerWeapon.PerformAttack?.Invoke(playerWeapon.CurrentWeaponEquipped.weaponData.HeavyAttack.Duration, AttackType.Heavy);
    }
    // Consume = lấy và xoá, tránh 1 lần bấm kích hoạt 2 lần
    public bool ConsumeAttack() => Consume(ref attackTime);
    public bool ConsumeHeavyAttack()
    {
        return Consume(ref heavyAttackTime);
    }
    public bool ConsumeDash() => Consume(ref dashTime);
    public bool ConsumeDodge() => Consume(ref dodgeTime);
    public bool ConsumeEvade() => Consume(ref evadeTime);
    public bool ConsumeBlock() => Consume(ref blockTime);

    private bool Consume(ref float pressedTime)
    {
        if (pressedTime >= 0f && Time.time - pressedTime <= bufferTime)
        {
            pressedTime = -1f;
            return true;
        }
        return false;
    }
}