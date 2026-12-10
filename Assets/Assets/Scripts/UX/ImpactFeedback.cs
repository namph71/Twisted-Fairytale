using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Gắn lên Main Camera. Rung camera + khựng hình (hit stop), không cần package ngoài.
///
/// Rung kiểu "trauma": mỗi cú đánh cộng thêm trauma (0..1), độ rung = trauma², trauma tự giảm dần.
/// Nhiều cú liên tiếp thì rung dồn lên tự nhiên, cú nhẹ gần như không rung.
/// Độ lệch chỉ được cộng NGAY TRƯỚC khi camera vẽ và gỡ ra NGAY SAU khi vẽ xong,
/// nên script camera follow / Cinemachine không bị ảnh hưởng, camera không bị trôi.
///
/// Gọi: ImpactFeedback.Instance?.Shake(0.3f);  ImpactFeedback.Instance?.HitStop(0.06f);
/// </summary>
[RequireComponent(typeof(Camera))]
public class ImpactFeedback : MonoBehaviour
{
    public static ImpactFeedback Instance { get; private set; }

    /// <summary>Cho Setting "Giảm rung màn hình": 0 = tắt rung, 1 = đầy đủ.</summary>
    public static float ShakeMultiplier = 1f;

    [Header("Camera shake")]
    [Tooltip("Lệch tối đa (unit thế giới) khi trauma = 1")]
    [SerializeField] private float maxOffset = 0.35f;
    [Tooltip("Xoay nghiêng tối đa (độ) khi trauma = 1. 0 = không xoay")]
    [SerializeField] private float maxRoll = 1.5f;
    [Tooltip("Rung nhanh hay chậm")]
    [SerializeField] private float frequency = 25f;
    [Tooltip("Trauma giảm bao nhiêu mỗi giây")]
    [SerializeField] private float decay = 2f;

    [Header("Hit stop")]
    [Tooltip("Tốc độ game trong lúc khựng. Để > 0 (vd 0.02) để không lẫn với lúc pause game")]
    [SerializeField, Range(0.01f, 1f)] private float hitStopTimeScale = 0.02f;

    [Header("Player bị đánh (PlayerHP gọi OnPlayerHurt)")]
    [Tooltip("Khựng bao lâu (giây). Đòn kết liễu khựng gấp đôi")]
    [SerializeField] private float hurtHitStop = 0.08f;
    [Tooltip("Rung ít nhất / nhiều nhất. Mất từ 25% máu trở lên = rung tối đa")]
    [SerializeField] private float hurtShakeMin = 0.3f;
    [SerializeField] private float hurtShakeMax = 0.6f;

    [Header("Player đánh trúng enemy (EnemyHP gọi OnEnemyHit)")]
    [SerializeField] private float hitHitStop = 0.04f;
    [SerializeField] private float hitShake = 0.12f;
    [Tooltip("Đòn hạ gục")]
    [SerializeField] private float killHitStop = 0.08f;
    [SerializeField] private float killShake = 0.25f;

    private static int lastEnemyHitFrame = -1;

    private Camera cam;
    private float trauma;
    private float seed;

    private bool shakeApplied;
    private Vector3 savedLocalPosition;
    private Quaternion savedLocalRotation;

    private bool inHitStop;
    private float hitStopUntil;
    private float savedTimeScale = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        cam = GetComponent<Camera>();
        seed = Random.value * 100f;
    }

    private void OnEnable()
    {
        // URP / HDRP
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        // Built-in render pipeline
        Camera.onPreCull += OnPreCullCamera;
        Camera.onPostRender += OnPostRenderCamera;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        Camera.onPreCull -= OnPreCullCamera;
        Camera.onPostRender -= OnPostRenderCamera;
        RemoveShake();
        EndHitStop();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ===== Gọi từ PlayerHP / EnemyHP =====

    /// <summary>
    /// PlayerHP.ReceiveHit gọi sau khi trừ máu (đòn đỡ được thì không gọi tới đây).
    /// Sát thương mặt đất (tick liên tục) chỉ loé viền đỏ, không rung / khựng để khỏi giật màn hình.
    /// </summary>
    public static void OnPlayerHurt(float amount, float maxHealth, bool died, bool groundDamage)
    {
        LowHealthVignette.Instance?.Hit();
        ImpactFeedback f = Instance;
        if (f == null || groundDamage) return;

        float share = maxHealth > 0f ? Mathf.Clamp01(amount / maxHealth * 4f) : 0f;
        f.Shake(Mathf.Lerp(f.hurtShakeMin, f.hurtShakeMax, share));
        f.HitStop(died ? f.hurtHitStop * 2f : f.hurtHitStop);
    }

    /// <summary>
    /// EnemyHP.TakeDamage gọi sau khi trừ máu. Chỉ chạy khi chính player gây sát thương.
    /// Chém trúng nhiều con trong cùng 1 frame: chỉ rung / khựng 1 lần.
    /// </summary>
    public static void OnEnemyHit(GameObject source, bool killed)
    {
        ImpactFeedback f = Instance;
        if (f == null || lastEnemyHitFrame == Time.frameCount) return;
        if (source == null || source.GetComponentInParent<PlayerController>() == null) return;

        lastEnemyHitFrame = Time.frameCount;
        f.HitStop(killed ? f.killHitStop : f.hitHitStop);
        f.Shake(killed ? f.killShake : f.hitShake);
    }

    // ===== API =====

    /// <summary>Cộng thêm trauma. Gợi ý: đánh trúng 0.1–0.2, bị đánh 0.3–0.4, đòn lớn 0.6+.</summary>
    public void Shake(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    /// <summary>Khựng hình trong bao lâu (giây thật). Gợi ý 0.04–0.1. Gọi chồng thì lấy mốc kết thúc xa nhất.</summary>
    public void HitStop(float duration)
    {
        if (duration <= 0f) return;
        if (!inHitStop)
        {
            if (Time.timeScale == 0f) return; // game đang pause: không khựng
            savedTimeScale = Time.timeScale;
            Time.timeScale = hitStopTimeScale;
            inHitStop = true;
            hitStopUntil = 0f;
        }
        hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + duration);
    }

    // ===== Vòng lặp =====

    private void Update()
    {
        // Dùng giờ thật: trong lúc hit stop / pause trauma vẫn giảm đều
        trauma = Mathf.Max(0f, trauma - decay * Time.unscaledDeltaTime);

        if (inHitStop && Time.unscaledTime >= hitStopUntil) EndHitStop();
    }

    private void EndHitStop()
    {
        if (!inHitStop) return;
        inHitStop = false;
        // Chỉ trả lại tốc độ cũ nếu không có ai khác (pause menu, cutscene) đổi timeScale giữa chừng
        if (Mathf.Approximately(Time.timeScale, hitStopTimeScale)) Time.timeScale = savedTimeScale;
    }

    // ===== Cộng / gỡ độ rung quanh lúc camera vẽ =====

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera c) => ApplyShake(c);
    private void OnEndCameraRendering(ScriptableRenderContext context, Camera c) { if (c == cam) RemoveShake(); }
    private void OnPreCullCamera(Camera c) => ApplyShake(c);
    private void OnPostRenderCamera(Camera c) { if (c == cam) RemoveShake(); }

    private void ApplyShake(Camera c)
    {
        if (c != cam || shakeApplied) return;
        float s = trauma * trauma * Mathf.Clamp01(ShakeMultiplier);
        if (s <= 0f) return;

        float t = Time.unscaledTime * frequency;
        Vector3 offset = new Vector3(
            Mathf.PerlinNoise(seed, t) * 2f - 1f,
            Mathf.PerlinNoise(seed + 1f, t) * 2f - 1f,
            0f) * (maxOffset * s);
        float roll = (Mathf.PerlinNoise(seed + 2f, t) * 2f - 1f) * maxRoll * s;

        savedLocalPosition = transform.localPosition;
        savedLocalRotation = transform.localRotation;
        transform.localPosition += offset;
        transform.localRotation *= Quaternion.Euler(0f, 0f, roll);
        shakeApplied = true;
    }

    private void RemoveShake()
    {
        if (!shakeApplied) return;
        transform.localPosition = savedLocalPosition;
        transform.localRotation = savedLocalRotation;
        shakeApplied = false;
    }
    /// <summary>Kết thúc khựng hình NGAY, trả timeScale về như trước. Gọi trước khi cutscene ghi nhớ timeScale.</summary>
    public static void EndHitStopNow()
    {
        ImpactFeedback f = Instance;
        if (f == null || !f.inHitStop) return;
        f.inHitStop = false;
        Time.timeScale = f.savedTimeScale;
    }
}