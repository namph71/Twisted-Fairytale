using TMPro;
using UnityEngine;

/// <summary>
/// Thanh máu Guardian ở đỉnh HUD, kèm tên. Bật/tắt bằng SetActive để Vertical Layout Group tự dồn chỗ.
/// Guardian nào phát hiện người chơi (RangeDetection tick Do Call Guardian Bar) thì thanh hiện máu của con đó.
/// Để object thanh BẬT sẵn trong scene: nó tự đăng ký sự kiện rồi tự tắt khi vào game.
/// Thu nhỏ camera khi gặp boss, phóng to camera khi không gặp boss
/// </summary>
public class GuardianHealthBar : UIHealthBar
{
    [Header("Guardian")]
    [SerializeField] private TextMeshProUGUI nameText;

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
    }

    private void Start()
    {
        if (target == null) gameObject.SetActive(false); // vào game chưa đánh ai: ẩn
    }

    private void OnDestroy()
    {
        RangeDetection.PlayerDetected -= OnPlayerDetected;
        RangeDetection.PlayerHidden -= OnPlayerHidden;
    }

    private void OnPlayerDetected(BaseEnemy enemy, string displayName)
    {
        if (enemy == target && gameObject.activeSelf) return;

        // Tắt trước (OnDisable huỷ nghe máu Guardian cũ), đổi nguồn máu, rồi bật (OnEnable nghe máu Guardian mới + vẽ ngay)
        gameObject.SetActive(false);
        target = enemy;
        health = enemy != null ? enemy.GetComponent<IHealth>() : null;
        if (nameText != null) nameText.text = displayName;
        gameObject.SetActive(true);
    }

    private void OnPlayerHidden(BaseEnemy enemy)
    {
        if (enemy != target) return; // Guardian khác thôi nhắm: không liên quan thanh này
        gameObject.SetActive(false);
        target = null;
        health = null;
        if (nameText != null) nameText.text = "";
    }
}