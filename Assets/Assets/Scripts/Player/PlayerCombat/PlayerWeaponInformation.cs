using System;
using UnityEngine;

[DefaultExecutionOrder(50)]
public class PlayerWeaponInformation : MonoBehaviour
{
    public PlayerWeaponData weaponData;

    /// <summary>(XP hiện tại, XP cần lên cấp, level, tên vũ khí, nhảy ngay không tween)</summary>
    public static event Action<float, float, int, PlayerWeaponData, bool> ChargeExperienceBar;
    /// <summary>Vừa đổi sang vũ khí khác (level đã nạp xong): CooldownBar... cập nhật lại khoá kỹ năng.</summary>
    public static event Action<PlayerWeaponInformation> WeaponSwitched;

    [Header("Experience")]
    [SerializeField] private float currentExperience;
    [SerializeField] private int level = 1;
    [SerializeField] private int maxLevel = 50;

    [Header("Đường cong XP")]
    [SerializeField] private float baseExp = 100f;   // XP cần cho level 1 -> 2
    [SerializeField] private float growth = 40f;     // mỗi level cần thêm bao nhiêu
    [SerializeField] private float exponent = 1f;    // 1 = tăng đều, >1 = càng về sau càng dốc

    private const float DamageGrowthPerLevel = 1.015f;
    public event Action<int> DoLevelUp;
    public int Level => level;
    public float CurrentExperience => currentExperience;
    public bool IsMaxLevel => level >= maxLevel;

    // XP cần để lên từ level hiện tại sang level kế tiếp (chỉ phụ thuộc level)
    public float NextExperience =>
        Mathf.Round(baseExp + growth * Mathf.Pow(level - 1, exponent));

    // Hệ số damage hiển thị ở bảng Stats (Weapon ×1.3...)
    public float DamageMultiplier => Mathf.Pow(DamageGrowthPerLevel, Mathf.Max(0, level - 1));
    /// <summary>
    /// PlayerWeapon gọi khi vào game và mỗi lần đổi vũ khí:
    /// gán vũ khí mới, nạp đúng level/XP của nó từ save, cập nhật thanh XP ngay.
    /// </summary>
    public void SetWeapon(PlayerWeaponData data)
    {
        weaponData = data;
        WeaponLevel saved = SaveManager.Instance != null ? SaveManager.Instance.GetWeapon(data.Type) : null;
        level = saved != null ? saved.Level : 1;
        currentExperience = saved != null ? saved.Experience : 0f;

        RaiseBar(instant: true); // đổi vũ khí: thanh nhảy ngay về XP của vũ khí mới, không tween
        WeaponSwitched?.Invoke(this);
    }

    public void AddExperience(float amount)
    {
        if (IsMaxLevel || weaponData == null) return;

        currentExperience += amount;

        // while để lên nhiều level một lúc nếu nhận lượng XP lớn (boss)
        while (!IsMaxLevel && currentExperience >= NextExperience)
        {
            currentExperience -= NextExperience; // giữ XP dư cho level sau
            level++;
            SaveManager.Instance.SetWeaponProgress(weaponData.Type, level, currentExperience);
            var player = PlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                player.PlayerHP.SetHealth(player.PlayerHP.CurrentHealth + SaveManager.VitalityPerWeaponLevel);
                player.PlayerStamina.SetStamina(player.PlayerStamina.Stamina + SaveManager.VitalityPerWeaponLevel);
            }
            var sound = SoundManager.Instance;
            if (sound != null) sound.PlayUI(sound.LevelUp_Sound);
            DoLevelUp?.Invoke(level);
        }

        if (IsMaxLevel) currentExperience = 0;
        SaveManager.Instance.SetWeaponProgress(weaponData.Type, level, currentExperience);
    }

    private void OnEnable() => BaseEnemy.GiveWeaponExperience += OnExperienceGained;
    private void OnDisable() => BaseEnemy.GiveWeaponExperience -= OnExperienceGained;

    private void OnExperienceGained(float amount)
    {
        AddExperience(amount);
        RaiseBar(instant: false);
    }

    private void RaiseBar(bool instant) =>
        ChargeExperienceBar?.Invoke(currentExperience, NextExperience, level, weaponData, instant);
}
