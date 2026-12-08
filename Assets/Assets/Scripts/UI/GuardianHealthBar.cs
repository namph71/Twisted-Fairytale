using TMPro;
using UnityEngine;

/// <summary>
/// Thanh máu Guardian ở đỉnh HUD, kèm tên. Bật/tắt bằng SetActive để Vertical Layout Group tự dồn chỗ.
/// Guardian nào phát hiện người chơi (RangeDetection tick Do Call Guardian Bar) thì thanh hiện máu của con đó.
/// Để object thanh BẬT sẵn trong scene: nó tự đăng ký sự kiện rồi tự tắt khi vào game.
/// Lúc Guardian giả chết: ẩn thanh máu, ghim gợi ý Feather Fang lên StarAnnouncement cho tới khi đánh thức xong.
/// Thu nhỏ camera khi gặp boss, phóng to camera khi không gặp boss
/// </summary>
public class GuardianHealthBar : UIHealthBar
{
    private const string FangHintKey = "FeatherFangHint";

    [Header("Guardian")]
    [SerializeField] private TextMeshProUGUI nameText;
    [Tooltip("Dòng ghim trên StarAnnouncement trong lúc Guardian giả chết")]
    [TextArea]
    [SerializeField]
    private string fangHintMessage =
        "Press <color=#FFD36B>F</color> just as Feather Fang hits to wake the Guardian.";

    private BaseEnemy target;

    // Chưa có Guardian nào: không đọc máu
    protected override IHealth FindHealth() => null;
    protected override bool CanRead => target != null && target.gameObject.activeInHierarchy;

    protected override void Awake()
    {
        base.Awake();
        // Đăng ký ở Awake/OnDestroy, KHÔNG ở OnEnable/OnDisable: thanh tắt vẫn phải nghe được để bật lại
        RangeDetection.PlayerDetected += OnPlayerDetected;
        RangeDetection.PlayerHidden += OnPlayerHidden;
        GuardianSideSwitch.FeignedDeathChanged += OnFeignedDeathChanged;
    }

    private void Start()
    {
        if (target == null) gameObject.SetActive(false); // vào game chưa đánh ai: ẩn
    }

    private void OnDestroy()
    {
        RangeDetection.PlayerDetected -= OnPlayerDetected;
        RangeDetection.PlayerHidden -= OnPlayerHidden;
        GuardianSideSwitch.FeignedDeathChanged -= OnFeignedDeathChanged;
    }

    private void OnPlayerDetected(BaseEnemy enemy, string displayName)
    {
        if (enemy == target && gameObject.activeSelf) return;

        // Tắt trước (OnDisable huỷ nghe máu Guardian cũ), đổi nguồn máu, rồi bật (OnEnable nghe máu Guardian mới + vẽ ngay)
        gameObject.SetActive(false);
        target = enemy;
        health = enemy != null ? enemy.GetComponent<IHealth>() : null;
        if (nameText != null) nameText.text = displayName;
        bool feigningDeath = enemy != null && enemy.TryGetComponent(out GuardianSideSwitch sideSwitch) &&
            sideSwitch.IsFeigningDeath;
        gameObject.SetActive(!feigningDeath);
        SetFangHintVisible(feigningDeath);
    }

    private void OnFeignedDeathChanged(BaseEnemy enemy, bool feigningDeath)
    {
        if (enemy != target) return;
        bool playerInArena = enemy.TargetPlayer != null;
        gameObject.SetActive(!feigningDeath && playerInArena);
        SetFangHintVisible(feigningDeath && playerInArena);
    }

    private void OnPlayerHidden(BaseEnemy enemy)
    {
        if (enemy != target) return; // Guardian khác thôi nhắm: không liên quan thanh này
        gameObject.SetActive(false);
        SetFangHintVisible(false);
        target = null;
        health = null;
        if (nameText != null) nameText.text = "";
    }

    // Ghim / bỏ ghim gợi ý trên StarAnnouncement (key riêng, không đè dòng tiến độ Guardian)
    private void SetFangHintVisible(bool visible)
    {
        StarAnnouncement announcement = StarAnnouncement.Instance;
        if (announcement == null) return;

        if (visible) announcement.SetPinned(FangHintKey, fangHintMessage);
        else announcement.ClearPinned(FangHintKey);
    }
}