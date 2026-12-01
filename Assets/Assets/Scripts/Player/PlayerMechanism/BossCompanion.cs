using UnityEngine;

/// <summary>
/// Boss sau khi được giải thoát: chỉ xuất hiện ở góc nhìn thật (stage 2),
/// bay vòng quanh player và hồi máu định kỳ.
/// Để object BẬT sẵn trong scene: tự tắt khi không phải stage 2, tự bật lại khi vừa chuyển sang stage 2.
/// </summary>
public class BossCompanion : MonoBehaviour
{
    [Header("Hồi máu")]
    [SerializeField] private float healAmount = 30f;
    [SerializeField] private float healInterval = 3f;
    [Tooltip("Hiệu ứng hiện tại player mỗi lần hồi (tuỳ chọn)")]
    [SerializeField] private GameObject healVfx;
    [SerializeField] private float healVfxLifetime = 1f;
    [Tooltip("Id âm thanh trong SoundManager (tuỳ chọn)")]
    [SerializeField] private string healSfx;

    [Header("Bay quanh player")]
    [SerializeField] private float orbitRadius = 1.2f;
    [Tooltip("Độ/giây")]
    [SerializeField] private float orbitSpeed = 90f;
    [Tooltip("Khớp isoYScale của PlayerMovement để vòng bay dẹt theo góc nhìn isometric")]
    [SerializeField] private float isoYScale = 0.5f;
    [Tooltip("Bay cao hơn chân player bao nhiêu")]
    [SerializeField] private float heightOffset = 1f;
    [Tooltip("Độ nhấp nhô lên xuống")]
    [SerializeField] private float bobAmount = 0.15f;
    [SerializeField] private float bobSpeed = 2f;
    [Tooltip("Độ mượt khi bám theo player, càng lớn càng bám sát")]
    [SerializeField] private float followSharpness = 8f;

    private float healTimer;
    private float angle;

    private void Awake()
    {
        // Đăng ký trước khi có thể bị tắt: object tắt vẫn nhận được sự kiện để tự bật lại
        if (StoryManager.Instance != null) StoryManager.Instance.PhaseChanged += OnPhaseChanged;
    }

    private void Start()
    {
        bool trueStory = StoryManager.Instance != null && StoryManager.Instance.Phase == StoryPhase.TrueStory;
        gameObject.SetActive(trueStory);
        SnapToPlayer();
    }

    private void OnDestroy()
    {
        if (StoryManager.Instance != null) StoryManager.Instance.PhaseChanged -= OnPhaseChanged;
    }

    private void OnEnable()
    {
        healTimer = healInterval;
        SnapToPlayer(); // vừa bật lên thì xuất hiện ngay cạnh player, không bay từ chỗ cũ tới
    }

    // Vừa hạ boss (sang stage 2): hiện ra. Xong game (sang Finished): biến mất
    private void OnPhaseChanged(StoryPhase phase)
    {
        gameObject.SetActive(phase == StoryPhase.TrueStory);
    }

    private void Update()
    {
        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        Orbit(player.transform.position);
        TickHeal(player);
    }

    private void Orbit(Vector3 center)
    {
        angle += orbitSpeed * Time.deltaTime;
        transform.position = Vector3.Lerp(transform.position, OrbitTarget(center),
            1f - Mathf.Exp(-followSharpness * Time.deltaTime));
    }

    private Vector3 OrbitTarget(Vector3 center)
    {
        float rad = angle * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Cos(rad) * orbitRadius,
                                     Mathf.Sin(rad) * orbitRadius * isoYScale + heightOffset
                                     + Mathf.Sin(Time.time * bobSpeed) * bobAmount,
                                     0f);
        return center + offset;
    }

    private void TickHeal(PlayerController player)
    {
        healTimer -= Time.deltaTime;
        if (healTimer > 0f) return;
        healTimer = healInterval;

        PlayerHP hp = player.PlayerHP;
        if (player.IsDead || hp.CurrentHealth >= hp.MaxHealth) return; // đầy máu thì không hồi, không hiện hiệu ứng

        hp.RegainHP(healAmount);

        if (healVfx != null) Destroy(Instantiate(healVfx, player.transform.position, Quaternion.identity, player.transform), healVfxLifetime);
        if (!string.IsNullOrEmpty(healSfx)) SoundManager.Instance?.PlaySFX(SoundManager.Instance.Heal_Sound);
    }

    private void SnapToPlayer()
    {
        if (PlayerController.Instance != null) transform.position = OrbitTarget(PlayerController.Instance.transform.position);
    }
}