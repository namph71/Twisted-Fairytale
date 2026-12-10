using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Input cho PC và mobile.
///   PC: WASD di chuyển | Chuột trái: bấm = đòn thường, giữ = heavy | R: ultimate | C: dash/dodge | F: block
///   Mobile: joystick + nút. Nút đánh dùng AttackHoldButton (cần biết lúc chạm và lúc nhả).
/// Phím và nút đều đi qua CÙNG một hàm, nên hành vi giống hệt nhau.
/// </summary>
[DefaultExecutionOrder(-100)] // chạy trước PlayerController để input luôn là của frame hiện tại
public class PlayerInputReader : MonoBehaviour
{
    [SerializeField] private VariableJoystick Joystick;
    [Tooltip("Bấm sớm trong khoảng này vẫn được tính (vd: bấm dash khi đang attack)")]
    [SerializeField] private float bufferTime = 0.15f;

    [Header("Nút đánh: bấm = đòn thường, giữ đầy vòng = heavy (vũ khí cấp 5)")]
    [Tooltip("Giữ quá mốc này mới bắt đầu hiện vòng sạc (tránh nháy vòng khi chỉ bấm nhanh)")]
    [SerializeField] private float tapMaxTime = 0.2f;
    [Tooltip("Giữ tới mốc này = đầy vòng, tự tung heavy")]
    [SerializeField] private float fullChargeTime = 0.3f;
    [SerializeField] private int heavyUnlockLevel = 5;

    private PlayerWeapon playerWeapon;
    public Vector2 Move { get; private set; }

    private float attackTime = -1f, heavyAttackTime = -1f, evadeTime = -1f, dashTime = -1f, dodgeTime = -1f, blockTime = -1f;

    private float pressTime = -1f;     // -1 = không đang giữ nút đánh
    private bool pressedByMouse;       // để bắt lúc nhả chuột (kể cả lỡ mất sự kiện nhả khi alt-tab)

    /// <summary>Vũ khí đang cầm đã mở khoá heavy chưa.</summary>
    public bool HeavyUnlocked =>
        playerWeapon != null && playerWeapon.CurrentWeaponEquipped != null &&
        playerWeapon.CurrentWeaponEquipped.Level >= heavyUnlockLevel;

    /// <summary>0 = không hiện vòng, 0..1 = đang sạc. UI đọc giá trị này để vẽ YellowRounder.</summary>
    public float HeavyChargeProgress
    {
        get
        {
            if (pressTime < 0f || !HeavyUnlocked) return 0f;
            float held = Time.time - pressTime;
            if (held < tapMaxTime) return 0f;
            return Mathf.Clamp01(held / fullChargeTime);
        }
    }

    public bool IsChargingHeavy => HeavyChargeProgress > 0f;

    private void Awake()
    {
        playerWeapon = GetComponent<PlayerWeapon>();
        if (Joystick == null) Joystick = FindFirstObjectByType<VariableJoystick>();
    }

    private void Update()
    {
        if (LoadingScreen.IsVisible || StoryManager.Instance?.BlocksPlayerInput == true) return;

        ReadMove();
        ReadMouseAttack();

        // Đầy vòng: tự tung heavy, phải nhả ra bấm lại mới sạc tiếp
        if (pressTime >= 0f && Time.time - pressTime >= fullChargeTime)
        {
            pressTime = -1f;
            HeavyAttack();
        }

        var kb = Keyboard.current;
        if (kb == null) return; // mobile không có bàn phím: chỉ joystick + nút trên màn hình

        if (kb.cKey.wasPressedThisFrame) DashOrDodge();
        if (kb.fKey.wasPressedThisFrame) Block();
        if (kb.rKey.wasPressedThisFrame) Ultimate();

        if (kb.digit1Key.wasPressedThisFrame) ChangeWeapon(0);
        if (kb.digit2Key.wasPressedThisFrame) ChangeWeapon(1);
        if (kb.digit3Key.wasPressedThisFrame) ChangeWeapon(2);
        if (kb.digit4Key.wasPressedThisFrame) UseHealthPotion();
        if (kb.digit5Key.wasPressedThisFrame) UseStaminaPotion();
        if (kb.bKey.wasPressedThisFrame) OpenStat();
        if (kb.qKey.wasPressedThisFrame) ShowWeapons();
    }

    /// <summary>Joystick có kéo thì dùng joystick, không thì đọc WASD.</summary>
    private void ReadMove()
    {
        Vector2 dir = Joystick != null ? Joystick.Direction : Vector2.zero;

        var kb = Keyboard.current;
        if (dir.sqrMagnitude < 0.01f && kb != null)
        {
            float x = 0f, y = 0f;
            if (kb.aKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed) x += 1f;
            if (kb.sKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed) y += 1f;
            dir = new Vector2(x, y);
        }
        Move = Vector2.ClampMagnitude(dir, 1f);
    }

    private void ReadMouseAttack()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        // Bấm lên UI (nút, panel) thì không tính là đánh
        if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI())
        {
            pressedByMouse = true;
            AttackPress();
        }
        // !isPressed: bắt cả trường hợp lỡ mất sự kiện nhả (alt-tab giữa chừng)
        if (pressedByMouse && !mouse.leftButton.isPressed)
        {
            pressedByMouse = false;
            AttackRelease();
        }
    }

    private bool IsPointerOverUI() =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    // ================= NÚT ĐÁNH: chuột trái và AttackHoldButton đều gọi vào đây =================

    /// <summary>Chạm/bấm xuống nút đánh.</summary>
    public void AttackPress()
    {
        if (pressTime >= 0f) return;            // đang giữ rồi
        if (!HeavyUnlocked) { Attack(); return; } // chưa mở heavy: ra đòn ngay khi bấm, không sạc
        pressTime = Time.time;                  // bắt đầu sạc
    }

    /// <summary>Nhả nút đánh trước khi đầy vòng = đòn thường, vòng sạc biến mất.</summary>
    public void AttackRelease()
    {
        if (pressTime < 0f) return; // đã tung heavy, hoặc chưa mở heavy (đã đánh lúc bấm)
        pressTime = -1f;
        Attack();
    }

    /// <summary>Huỷ sạc mà không ra đòn (vd: nút bị tắt giữa chừng).</summary>
    public void AttackCancel() => pressTime = -1f;

    // ================= HÀNH ĐỘNG =================

    public void Attack()
    {
        attackTime = Time.time;
        playerWeapon.PerformAttack?.Invoke(playerWeapon.CurrentWeaponEquipped.weaponData.NormalAttack.Duration, AttackType.Normal);
    }

    public void HeavyAttack()
    {
        if (!HeavyUnlocked) return;
        heavyAttackTime = Time.time;
        playerWeapon.PerformAttack?.Invoke(playerWeapon.CurrentWeaponEquipped.weaponData.HeavyAttack.Duration, AttackType.Heavy);
    }

    /// <summary>Phím R / nút Ultimate.</summary>
    public void Ultimate() => playerWeapon.PerformUltimate();

    /// <summary>Phím C / nút Dash. Đang chạy thì dash, đứng yên thì dodge.</summary>
    public void DashOrDodge()
    {
        var pc = PlayerController.Instance;
        if (pc.currentStateName == "PlayerRunState" || pc.currentStateName == "PlayerDashState")
        {
            if (!pc.PlayerStamina.IsTired(10)) dashTime = Time.time;
            SoundManager.Instance.PlaySFX(SoundManager.Instance.Dash_Sound);
        }
        else
        {
            if (!pc.PlayerStamina.IsTired(10)) dodgeTime = Time.time;
            SoundManager.Instance.PlaySFX(SoundManager.Instance.Dodge_Sound);
        }
        playerWeapon.PerformAttack?.Invoke(pc.dashDuration, AttackType.Dash);
    }

    /// <summary>Phím F / nút Block.</summary>
    public void Block() => blockTime = Time.time;

    // ================= NÚT PHỤ =================

    public void ChangeWeapon(int index) { AttackCancel(); playerWeapon.DoChangeWeapon(index); } // đổi vũ khí thì huỷ sạc
    public void UseHealthPotion() => PlayerController.Instance.PlayerHP.UseHealthPotion();
    public void UseStaminaPotion() => PlayerController.Instance.PlayerStamina.UseStaminaPotion();
    public void OpenStat() => InGameManager.Instance.Stat();
    public void ShowWeapons() => InGameManager.Instance.ShowWeapons();

    // ================= PlayerController đọc =================

    // Consume = lấy và xoá, tránh 1 lần bấm kích hoạt 2 lần
    public bool ConsumeAttack() => Consume(ref attackTime);
    public bool ConsumeHeavyAttack() => Consume(ref heavyAttackTime);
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
