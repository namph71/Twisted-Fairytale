using System;
using UnityEngine;

public class PlayerWeapon : MonoBehaviour
{
    public PlayerWeaponData[] WeaponEquipped;
    public GameObject[] WeaponVisuals;
    [field: SerializeField] public PlayerWeaponInformation CurrentWeaponEquipped { get; private set; }

    [Header("Đổi vũ khí")]
    [Tooltip("Đổi sang vũ khí khác: Normal/Heavy bị khoá bao nhiêu giây. Ultimate hồi lại đủ Ultimate Cooldown của vũ khí mới")]
    [SerializeField] private float switchCooldown = 1f;

    private float ultimateReadyTime = -1f;
    private float attackReadyTime = -1f;
    private int currentIndex = -1;

    /// <summary>Normal/Heavy đã hồi xong sau khi đổi vũ khí chưa. PlayerController kiểm tra trước khi đánh.</summary>
    public bool CanAttack => Time.time >= attackReadyTime;

    // Phát sự kiện cho cooldownbar
    public Action<float, AttackType> PerformAttack;
    /// <summary>Ép thanh hồi chiêu chạy lại từ đầu dù đang hồi dở (đổi vũ khí).</summary>
    public event Action<float, AttackType> CooldownForced;

    private void Start()
    {
        int index = Mathf.Clamp(SaveManager.Instance.Data.CurrentWeaponIndex, 0, WeaponEquipped.Length - 1);
        currentIndex = index;
        for (int i = 0; i < WeaponVisuals.Length; i++)
            WeaponVisuals[i].SetActive(i == index);
        ChangeWeapon(WeaponEquipped[index]); // vào game: không hồi chiêu
    }

    public void ChangeWeapon(PlayerWeaponData weaponData)
    {
        PlayerController.Instance.normalAttack = weaponData.NormalAttack;
        PlayerController.Instance.heavyAttack = weaponData.HeavyAttack;
        PlayerController.Instance.ultimateAttack = weaponData.Ultimate;
        CurrentWeaponEquipped.SetWeapon(weaponData); // nạp đúng level/XP của vũ khí mới + cập nhật thanh XP, tên, khoá kỹ năng
    }

    public void DoChangeWeapon(int index)
    {
        if (WeaponEquipped.Length <= index) return;
        bool switched = index != currentIndex;
        currentIndex = index;

        ChangeWeapon(WeaponEquipped[index]);
        for (int i = 0; i < WeaponVisuals.Length; i++)
            WeaponVisuals[i].SetActive(i == index);

        if (switched) StartSwitchCooldown();

        SaveManager.Instance.Data.CurrentWeaponIndex = index;
        SaveManager.Instance.Save();
        InGameManager.Instance.ShowWeapons();
    }

    // Đổi vũ khí: mọi kỹ năng của vũ khí vào hồi chiêu ngay
    private void StartSwitchCooldown()
    {
        float ultiCd = CurrentWeaponEquipped.weaponData.UltimateCooldown;
        attackReadyTime = Time.time + switchCooldown;
        ultimateReadyTime = Time.time + ultiCd;

        CooldownForced?.Invoke(switchCooldown, AttackType.Normal);
        CooldownForced?.Invoke(switchCooldown, AttackType.Heavy);
        CooldownForced?.Invoke(ultiCd, AttackType.Ultimate);
    }

    public void PerformUltimate()
    {
        if (Time.time < ultimateReadyTime || PlayerController.Instance.ultimateAttack == null || CurrentWeaponEquipped.Level < 10) return;

        // Chỉ tung ultimate khi đang đứng hoặc chạy: không cắt ngang dash, dodge, lúc chết...
        var cur = PlayerController.Instance.Machine.Current;
        if (cur != PlayerController.Instance.IdleState && cur != PlayerController.Instance.RunState) return;

        ultimateReadyTime = Time.time + CurrentWeaponEquipped.weaponData.UltimateCooldown;
        PlayerController.Instance.AttackState.SetAttack(PlayerController.Instance.ultimateAttack, ultimate: true);
        PlayerController.Instance.Machine.ChangeState(PlayerController.Instance.AttackState);
        PerformAttack?.Invoke(CurrentWeaponEquipped.weaponData.UltimateCooldown, AttackType.Ultimate);
    }
}