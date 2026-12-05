using UnityEngine;

public class GuardianCameraZoom : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private float normalSize = 5f;   // lúc bình thường
    [SerializeField] private float bossSize = 7f;     // lúc gặp boss (lớn hơn = thấy rộng hơn)
    [SerializeField] private float smoothTime = 0.5f; // khoảng thời gian để gần tới đích (giây)
    private BaseEnemy current;
    private float targetSize;
    private float velocity; // SmoothDamp cần biến này để giữ đà

    private void Awake()
    {
        if (cam == null) cam = GetComponent<Camera>();
        targetSize = normalSize;
        RangeDetection.PlayerDetected += OnPlayerDetected;
        RangeDetection.PlayerHidden += OnPlayerHidden;
    }

    private void OnDestroy()
    {
        RangeDetection.PlayerDetected -= OnPlayerDetected;
        RangeDetection.PlayerHidden -= OnPlayerHidden;
    }

    private void OnPlayerDetected(BaseEnemy enemy, string displayName)
    {
        current = enemy;
        targetSize = bossSize;
    }

    private void OnPlayerHidden(BaseEnemy enemy)
    {
        if (enemy != current) return; // Guardian khác thôi nhắm: bỏ qua, giống thanh máu
        current = null;
        targetSize = normalSize;
    }

    private void LateUpdate()
    {
        // Boss chết hoặc bị tắt mà không bắn PlayerHidden: tự về size thường
        if (current != null && !current.gameObject.activeInHierarchy)
        {
            current = null;
            targetSize = normalSize;
        }

        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetSize, ref velocity, smoothTime);
    }
}
