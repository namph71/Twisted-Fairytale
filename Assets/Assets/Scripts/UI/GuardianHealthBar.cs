using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    private GameObject fangHint;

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
        if (fangHint != null) Destroy(fangHint);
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

    private void SetFangHintVisible(bool visible)
    {
        if (visible && fangHint == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>(true);
            if (canvas == null) return;

            fangHint = new GameObject("Feather Fang Hint", typeof(RectTransform), typeof(Image));
            var panel = (RectTransform)fangHint.transform;
            panel.SetParent(canvas.transform, false);
            panel.anchorMin = new Vector2(0.15f, 1f);
            panel.anchorMax = new Vector2(0.85f, 1f);
            panel.pivot = new Vector2(0.5f, 1f);
            panel.anchoredPosition = new Vector2(0f, -48f);
            panel.sizeDelta = new Vector2(0f, 62f);

            var background = fangHint.GetComponent<Image>();
            background.color = new Color(0.06f, 0.05f, 0.09f, 0.9f);
            background.raycastTarget = false;

            var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var text = label.GetComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(panel, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(16f, 4f);
            text.rectTransform.offsetMax = new Vector2(-16f, -4f);
            if (nameText != null) text.font = nameText.font;
            text.text = "Press <color=#FFD36B>F</color> just as Feather Fang hits to wake the Guardian.";
            text.fontSize = 32f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = 32f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
        }

        if (fangHint != null) fangHint.SetActive(visible);
    }
}
