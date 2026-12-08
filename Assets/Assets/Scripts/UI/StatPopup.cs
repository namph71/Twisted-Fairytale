using TMPro;
using UnityEngine;

public class StatPopup : MonoBehaviour
{
    [SerializeField] private PlayerWeaponInformation playerWeaponInformation;
    [SerializeField] private TextMeshProUGUI HealthStar;
    [SerializeField] private TextMeshProUGUI StaminaStar;
    [SerializeField] private TextMeshProUGUI DamageStar;
    [SerializeField] private TextMeshProUGUI WeaponLevel;
    [SerializeField] private TextMeshProUGUI CurrentHealth;
    [SerializeField] private TextMeshProUGUI CurrentStamina;
    [SerializeField] private TextMeshProUGUI DamageMultiplier;
    [SerializeField] private TextMeshProUGUI WeaponDamageMultiplier;
    [SerializeField] private TextMeshProUGUI StarLeft;
    [SerializeField] private TextMeshProUGUI MasteryLevel;
    [SerializeField] private TextMeshProUGUI MasteryBonus;

    private void OnEnable()
    {
        StarManager.StarsChanged += OnStarChanged;
        playerWeaponInformation.DoLevelUp += OnWeaponLevelUp;
        PlayerWeaponInformation.WeaponSwitched += OnWeaponSwitched;
        OnStarChanged();
        RefreshWeaponStats();
    }

    private void OnDisable()
    {
        StarManager.StarsChanged -= OnStarChanged;
        playerWeaponInformation.DoLevelUp -= OnWeaponLevelUp;
        PlayerWeaponInformation.WeaponSwitched -= OnWeaponSwitched;
    }

    // Lên cấp: hệ số vũ khí, tổng cấp và máu/stamina tối đa đều đổi
    private void OnWeaponLevelUp(int level)
    {
        RefreshWeaponStats();
        OnStarChanged();
    }

    private void OnWeaponSwitched(PlayerWeaponInformation weapon)
    {
        if (weapon == playerWeaponInformation) RefreshWeaponStats();
    }

    private void RefreshWeaponStats()
    {
        WeaponLevel.text = $"Level: {playerWeaponInformation.Level}";
        float multiplier = playerWeaponInformation.DamageMultiplier;
        WeaponDamageMultiplier.text = $"(+{multiplier - 1f:0.##}) x{multiplier:0.##}";
    }

    private void OnStarChanged()
    {
        StarManager stars = StarManager.Instance;
        PlayerController p = PlayerController.Instance;

        HealthStar.text = $"<sprite index=0> {stars.GetStars(StatType.Health)}";
        StaminaStar.text = $"<sprite index=0> {stars.GetStars(StatType.Stamina)}";
        DamageStar.text = $"<sprite index=0> {stars.GetStars(StatType.Damage)}";

        // Phần trăm từ sao. Số cuối là máu/stamina tối đa thật (đã gồm cả thưởng Mastery)
        CurrentHealth.text = $"(+{(stars.GetStarsMultiplier(StatType.Health) - 1) * 100:0}%) {p.PlayerHP.MaxHealth:0}";
        CurrentStamina.text = $"(+{(stars.GetStarsMultiplier(StatType.Stamina) - 1) * 100:0}%) {p.PlayerStamina.MaxStamina:0}";

        float dmg = stars.GetStarsMultiplier(StatType.Damage);
        DamageMultiplier.text = $"(+{dmg - 1:0.##}) x{dmg:0.##}";

        RefreshMastery();

        float left = stars.StarsLeft;
        StarLeft.gameObject.SetActive(left > 0f); // hết sao dư thì ẩn hẳn dòng chữ
        StarLeft.text = $"Star left: {left:0.#}";
    }

    // Tổng cấp đã lên của mọi vũ khí và phần máu/stamina cộng thêm từ đó
    private void RefreshMastery()
    {
        if (SaveManager.Instance == null) return;
        float bonus = SaveManager.Instance.WeaponLevelVitalityBonus;
        int earned = SaveManager.VitalityPerWeaponLevel > 0f
            ? Mathf.RoundToInt(bonus / SaveManager.VitalityPerWeaponLevel)
            : 0;

        if (MasteryLevel != null) MasteryLevel.text = $"Total level: {earned}";
        if (MasteryBonus != null) MasteryBonus.text = $"+ {bonus:0} HP & Stamina";
    }
}