using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Viền đỏ quanh màn hình:
///   - Máu dưới ngưỡng: viền hiện dần và đập theo nhịp tim, càng ít máu càng đậm.
///   - Bị đánh: viền loé đỏ một cái rồi tắt (thay cho hit flash).
/// Gắn lên 1 RawImage phủ kín màn hình (Anchor stretch, Left/Right/Top/Bottom = 0), đặt trên HUD.
/// Tự tạo texture viền, không cần sprite. Không chặn chạm.
///
/// Tự nghe PlayerHP.HealthChanged để biết % máu. PlayerHP gọi Hit() khi bị đánh.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class LowHealthVignette : MonoBehaviour
{
    public static LowHealthVignette Instance { get; private set; }

    [SerializeField] private Color color = new Color(0.75f, 0.03f, 0.03f, 1f);

    [Header("Máu thấp")]
    [Tooltip("Dưới bao nhiêu % máu thì bắt đầu hiện viền")]
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.7f;
    [Tooltip("Nhịp đập của viền (lần/giây x 2π)")]
    [SerializeField] private float pulseSpeed = 5f;

    [Header("Bị đánh")]
    [SerializeField, Range(0f, 1f)] private float hitAlpha = 0.5f;
    [SerializeField] private float hitFadeDuration = 0.35f;

    [Header("Hình dáng viền")]
    [Tooltip("Vùng giữa trong suốt lớn cỡ nào. Lớn = viền mỏng sát mép")]
    [SerializeField, Range(0.1f, 0.95f)] private float clearCenter = 0.55f;

    private RawImage image;
    private Texture2D texture;
    private float healthRatio = 1f;
    private float hitFlash;

    private void Awake()
    {
        Instance = this;
        image = GetComponent<RawImage>();
        image.raycastTarget = false;
        texture = BuildTexture(128);
        image.texture = texture;
        image.color = new Color(color.r, color.g, color.b, 0f);
    }

    private PlayerHP playerHP;

    // Start: lúc này Player đã Awake xong
    private void Start()
    {
        playerHP = PlayerController.Instance != null
            ? PlayerController.Instance.GetComponent<PlayerHP>()
            : FindFirstObjectByType<PlayerHP>();
        if (playerHP == null)
        {
            Debug.LogWarning("[LowHealthVignette] Không tìm thấy PlayerHP, viền máu thấp sẽ không hiện", this);
            return;
        }
        playerHP.HealthChanged += OnHealthChanged;
        SetHealth(playerHP.CurrentHealth, playerHP.MaxHealth);
    }

    private void OnHealthChanged(float current, float max, bool _) => SetHealth(current, max);

    private void OnDestroy()
    {
        if (playerHP != null) playerHP.HealthChanged -= OnHealthChanged;
        if (Instance == this) Instance = null;
        if (texture != null) Destroy(texture);
    }

    public void SetHealth(float current, float max)
    {
        healthRatio = max > 0f ? Mathf.Clamp01(current / max) : 1f;
    }

    public void Hit() => hitFlash = 1f;

    private void Update()
    {
        float low = healthRatio < lowThreshold && lowThreshold > 0f ? 1f - healthRatio / lowThreshold : 0f;
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        float alpha = Mathf.Max(low * maxAlpha * pulse, hitFlash * hitAlpha);

        if (hitFlash > 0f) hitFlash = Mathf.Max(0f, hitFlash - Time.unscaledDeltaTime / Mathf.Max(0.01f, hitFadeDuration));
        image.color = new Color(color.r, color.g, color.b, alpha);
    }

    // Giữa trong suốt, ra mép đậm dần (texture trắng, màu lấy từ RawImage.color)
    private Texture2D BuildTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Sqrt(2f); // 0 ở giữa, 1 ở góc
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(clearCenter * 0.75f, 1f, d));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}