using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gắn lên nút chiêu (vd Key (4) của Ultimate), KHÔNG gắn lên chính Lock vì Lock sẽ bị tắt.
/// Vũ khí đang cầm đủ level thì tắt Lock, chưa đủ thì bật lại.
/// Kiểm mỗi frame nên tự đúng trong mọi trường hợp:
///   - vào game: level nạp từ save (kể cả nạp muộn) -> đủ level thì tắt ngay, không hiệu ứng
///   - lên level giữa trận -> Lock thu nhỏ rồi biến mất
///   - đổi sang vũ khí level thấp hơn -> Lock hiện lại
/// Thông báo + âm thanh mở khoá đã có CooldownBar lo, script này chỉ lo phần Lock.
/// </summary>
public class SkillLockUI : MonoBehaviour
{
    [Tooltip("Đặt trùng UnlockLevel của CooldownBar trên nút này")]
    [SerializeField] private int unlockLevel;
    [Tooltip("Các object chỉ hiện khi CHƯA mở khoá (Lock...)")]
    [SerializeField] private GameObject[] lockedObjects;
    [SerializeField] private float hideDuration = 0.25f;
    [Tooltip("Button bị khoá. Để trống: lấy Button trên chính object này")]
    [SerializeField] private Selectable button;

    private PlayerWeapon player;
    private Vector3[] originalScales;
    private bool checkedOnce;
    private bool unlocked;

    private void Awake()
    {
        if (button == null) button = GetComponent<Selectable>();

        originalScales = new Vector3[lockedObjects.Length];
        for (int i = 0; i < lockedObjects.Length; i++)
            if (lockedObjects[i] != null) originalScales[i] = lockedObjects[i].transform.localScale;
    }

    private void Update()
    {
        if (player == null && PlayerController.Instance != null)
            player = PlayerController.Instance.GetComponent<PlayerWeapon>();
        if (player == null || player.CurrentWeaponEquipped == null) return;

        bool now = player.CurrentWeaponEquipped.Level >= unlockLevel;
        if (checkedOnce && now == unlocked) return;

        // Lần kiểm đầu tiên là đối chiếu với save: đặt thẳng trạng thái, không hiệu ứng
        bool animate = checkedOnce && now;
        checkedOnce = true;
        unlocked = now;

        // Chưa mở khoá: Button không bấm được (ButtonPressFeedback tự lắc thay vì loé sáng)
        if (button != null) button.interactable = now;

        for (int i = 0; i < lockedObjects.Length; i++)
        {
            GameObject go = lockedObjects[i];
            if (go == null) continue;

            Transform t = go.transform;
            t.DOKill();
            t.localScale = originalScales[i];

            if (!now) { go.SetActive(true); continue; }
            if (!animate) { go.SetActive(false); continue; }

            Vector3 scale = originalScales[i];
            t.DOScale(Vector3.zero, hideDuration).SetEase(Ease.InBack).SetUpdate(true).SetLink(go)
             .OnComplete(() => { go.SetActive(false); t.localScale = scale; });
        }
    }
}
