using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public struct WeaponIcon
{
    public WeaponType type;
    public GameObject icon;
}

public class ExperienceBar : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private Image whiteImage;
    [SerializeField] private TextMeshProUGUI OldLevel;
    [SerializeField] private TextMeshProUGUI NextLevel;
    [Tooltip("Chữ tên vũ khí (SWORD, GREATSWORD...)")]
    [SerializeField] private TextMeshProUGUI WeaponName;
    [SerializeField] private WeaponIcon[] WeaponIcons;
    [Header("Tween")]
    [SerializeField] private float duration = 0.3f;
    [SerializeField] private Ease ease = Ease.OutQuad;
    [Header("Thanh trắng")]
    [SerializeField] private float whiteDelay = 0.15f;
    [SerializeField] private float whiteDuration = 0.3f;
    [SerializeField] private Ease whiteEase = Ease.InQuad;

    private void OnEnable() => PlayerWeaponInformation.ChargeExperienceBar += OnExperienceChanged;
    private void OnDisable() => PlayerWeaponInformation.ChargeExperienceBar -= OnExperienceChanged;

    private void OnExperienceChanged(float current, float next, int level, PlayerWeaponData weaponData, bool instant)
    {
        float ratio = next > 0f ? Mathf.Clamp01(current / next) : 0f;

        fillImage.DOKill();
        if (whiteImage != null) whiteImage.DOKill();

        if (instant)
        {
            // Đổi vũ khí: nhảy ngay tới XP của vũ khí mới
            fillImage.fillAmount = ratio;
            if (whiteImage != null) whiteImage.fillAmount = ratio;
        }
        else
        {
            fillImage.DOFillAmount(ratio, duration).SetEase(ease);
            if (whiteImage != null)
            {
                if (ratio >= whiteImage.fillAmount) whiteImage.fillAmount = ratio;
                else whiteImage.DOFillAmount(ratio, whiteDuration).SetDelay(whiteDelay).SetEase(whiteEase);
            }
        }

        OldLevel.text = level.ToString();
        NextLevel.text = (level + 1).ToString();
        if (WeaponName != null) WeaponName.text = weaponData.Type.ToString().ToUpper();
        foreach (var weaponIcon in WeaponIcons)
        {
            weaponIcon.icon.SetActive(weaponIcon.type == weaponData.Type);
        }
    }
}