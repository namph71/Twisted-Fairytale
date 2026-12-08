using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public enum AttackType { Normal, Heavy, Ultimate, Dash, Block }

public class CooldownBar : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    private PlayerWeapon player;
    [SerializeField] private int UnlockLevel;
    [SerializeField] private string UnlockAnnouncement;
    [SerializeField] private AttackType ChosenType;

    private int lastLevel; // level lần trước, để biết vừa vượt qua mốc mở khoá hay chưa

    private bool IsUnlocked => player.CurrentWeaponEquipped.Level >= UnlockLevel;

    private void Awake()
    {
        player = PlayerController.Instance.GetComponent<PlayerWeapon>();
    }

    private IEnumerator Start()
    {
        player.PerformAttack += OnCooldownChanged;
        player.CooldownForced += OnCooldownForced;
        player.CurrentWeaponEquipped.DoLevelUp += OnLevelUp;
        PlayerWeaponInformation.WeaponSwitched += OnWeaponSwitched;

        // Đợi 1 frame: level được nạp từ save trong Start của script khác, có thể chạy sau script này
        yield return null;
        SyncWithWeapon();
    }

    private void OnDestroy()
    {
        PlayerWeaponInformation.WeaponSwitched -= OnWeaponSwitched;
        if (player == null) return;
        player.PerformAttack -= OnCooldownChanged;
        player.CooldownForced -= OnCooldownForced;
        if (player.CurrentWeaponEquipped != null)
            player.CurrentWeaponEquipped.DoLevelUp -= OnLevelUp;
    }

    /// <summary>Chưa mở khoá: che kín (fill = 1). Đã mở: trống (fill = 0). Không phát âm thanh.</summary>
    public void RefreshLock()
    {
        if (fillImage == null) return;
        fillImage.DOKill();
        fillImage.fillAmount = IsUnlocked ? 0f : 1f;
    }

    /// <summary>Lấy lại level của vũ khí đang cầm để lần lên level sau không phát nhầm tiếng mở khoá.</summary>
    public void SyncWithWeapon()
    {
        lastLevel = player.CurrentWeaponEquipped.Level;
        RefreshLock();
    }

    // Đổi vũ khí: vẽ lại khoá theo level của vũ khí mới (hồi chiêu do CooldownForced lo ngay sau đó)
    private void OnWeaponSwitched(PlayerWeaponInformation info) => SyncWithWeapon();

    // Tung chiêu bình thường: chỉ bắt đầu hồi khi đang không hồi dở
    private void OnCooldownChanged(float cooldown, AttackType type)
    {
        if (fillImage == null) return;
        if (type != ChosenType || !IsUnlocked || fillImage.fillAmount != 0) return;
        PlayCooldown(cooldown);
    }

    // Đổi vũ khí: chạy lại từ đầu dù đang hồi dở
    private void OnCooldownForced(float cooldown, AttackType type)
    {
        if (type != ChosenType || !IsUnlocked) return;
        PlayCooldown(cooldown);
    }

    private void PlayCooldown(float cooldown)
    {
        if (fillImage == null) return;
        fillImage.DOKill();
        if (cooldown <= 0f) { fillImage.fillAmount = 0f; return; } // không có cooldown: không cần hiện

        fillImage.fillAmount = 1f;                                  // vừa tung chiêu: đầy ngay
        fillImage.DOFillAmount(0f, cooldown).SetEase(Ease.Linear);  // rút về 0 đúng lúc hồi xong
    }

    private void OnLevelUp(int level)
    {
        // Chỉ phát đúng lần vượt qua mốc: trước đó chưa đủ level, giờ đã đủ
        if (lastLevel < UnlockLevel && level >= UnlockLevel)
        {
            StarAnnouncement.Instance.SpawnAny(UnlockAnnouncement);
            SoundManager.Instance?.PlayUI(SoundManager.Instance.SkillUnlock_Sound);
            RefreshLock();
        }
        lastLevel = level;
    }
}