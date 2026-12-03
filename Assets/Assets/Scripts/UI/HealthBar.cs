using DG.Tweening;
using UnityEngine;

/// <summary>
/// Gốc chung của mọi thanh máu: nghe IHealth.HealthChanged, tính tỉ lệ,
/// thanh thật chạy ngay, thanh trắng mất máu thì chờ rồi mới tụt (hồi máu thì nhảy ngay).
/// Lớp con chỉ cần cài Draw: vẽ tỉ lệ lên thanh của mình.
/// </summary>
[DefaultExecutionOrder(100)] // sau PlayerController (-75), EnemyHP...
public abstract class HealthBar : MonoBehaviour
{
    [Header("Tween")]
    [SerializeField] protected float duration = 0.3f;
    [SerializeField] protected Ease ease = Ease.OutQuad;

    [Header("Thanh trắng")]
    [Tooltip("Mất máu xong chờ chừng này giây thanh trắng mới tụt. Trúng đòn liên tiếp thì chờ lại từ đầu")]
    [SerializeField] protected float whiteDelay = 0.15f;
    [SerializeField] protected float whiteDuration = 0.3f;
    [SerializeField] protected Ease whiteEase = Ease.InQuad;

    protected IHealth health;
    private float lastRatio = 1f;

    /// <summary>Lớp con chỉ định đọc máu từ đâu.</summary>
    protected abstract IHealth FindHealth();

    /// <summary>Vẽ tỉ lệ máu. mainTime/whiteTime = 0 là nhảy ngay.</summary>
    protected abstract void Draw(float ratio, float mainTime, float whiteTime, float whiteWait);

    /// <summary>Dừng mọi tween của thanh (khi bị tắt).</summary>
    protected abstract void KillTweens();

    /// <summary>Đọc máu được chưa. Guardian tắt sẵn trong scene thì EnemyHP chưa Awake, đọc sẽ lỗi.</summary>
    protected virtual bool CanRead => true;

    protected virtual void Awake()
    {
        health = FindHealth();
        if (health == null) Debug.LogWarning($"[{GetType().Name}] Không tìm thấy IHealth.", this);
    }

    // Đăng ký khi bật, huỷ khi tắt: thanh gắn trên enemy chết (SetActive false) tự huỷ, hồi sinh tự đăng ký lại
    protected virtual void OnEnable()
    {
        if (health == null) return;
        health.HealthChanged += OnHealthChanged;
        RefreshInstant();
    }

    protected virtual void OnDisable()
    {
        if (health != null) health.HealthChanged -= OnHealthChanged;
        KillTweens();
    }

    /// <summary>Vẽ ngay giá trị hiện tại, không tween.</summary>
    public void RefreshInstant()
    {
        if (health == null || !CanRead) return;
        lastRatio = Ratio(health.CurrentHealth, health.MaxHealth);
        Draw(lastRatio, 0f, 0f, 0f);
    }

    private void OnHealthChanged(float current, float max, bool isPlayer)
    {
        float ratio = Ratio(current, max);
        bool losing = ratio < lastRatio;
        lastRatio = ratio;
        Draw(ratio, duration, losing ? whiteDuration : 0f, losing ? whiteDelay : 0f);
    }

    private static float Ratio(float current, float max) => max > 0f ? Mathf.Clamp01(current / max) : 0f;
}