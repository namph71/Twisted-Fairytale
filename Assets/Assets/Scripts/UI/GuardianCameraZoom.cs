using UnityEngine;

public class GuardianCameraZoom : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private float normalSize = 5f;   // lúc bình thường
    [SerializeField] private float bossSize = 7f;     // lúc gặp boss (lớn hơn = thấy rộng hơn)
    [SerializeField] private float smoothTime = 0.5f; // khoảng thời gian để gần tới đích (giây)
    private BaseEnemy current;
    private Bounds arenaBounds;
    private Vector2[][] arenaPaths;
    private bool hasArena;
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
        var detection = enemy.GetComponentInChildren<RangeDetection>();
        var area = detection != null ? detection.GetComponent<Collider2D>() : null;
        hasArena = area != null;
        arenaPaths = null;
        if (hasArena)
        {
            arenaBounds = area.bounds;
            if (area is PolygonCollider2D polygon)
            {
                arenaPaths = new Vector2[polygon.pathCount][];
                for (int i = 0; i < arenaPaths.Length; i++)
                {
                    Vector2[] path = polygon.GetPath(i);
                    for (int j = 0; j < path.Length; j++)
                        path[j] = polygon.transform.TransformPoint(path[j] + polygon.offset);
                    arenaPaths[i] = path;
                }
            }
        }
        targetSize = bossSize;
    }

    private void OnPlayerHidden(BaseEnemy enemy)
    {
        if (enemy != current || (enemy.IsDead && hasArena)) return;
        ResetZoom();
    }

    private void ResetZoom()
    {
        current = null;
        hasArena = false;
        arenaPaths = null;
        targetSize = normalSize;
    }

    private bool IsPlayerInArena()
    {
        var player = PlayerController.Instance;
        if (!hasArena || player == null) return false;
        Vector2 point = player.Rb.position;
        if (point.x < arenaBounds.min.x || point.x > arenaBounds.max.x ||
            point.y < arenaBounds.min.y || point.y > arenaBounds.max.y)
            return false;
        if (arenaPaths == null) return true;

        bool inside = false;
        foreach (Vector2[] path in arenaPaths)
        {
            for (int i = 0, j = path.Length - 1; i < path.Length; j = i++)
            {
                Vector2 a = path[i], b = path[j];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < a.x + (b.x - a.x) * (point.y - a.y) / (b.y - a.y))
                    inside = !inside;
            }
        }
        return inside;
    }

    private void LateUpdate()
    {
        // Sau khi boss chết, trigger tắt theo boss. Dùng vùng đã lưu để đợi Player đi ra.
        if (targetSize == bossSize)
        {
            if (current == null || (current.IsDead && !IsPlayerInArena()) ||
                (!current.IsDead && !current.gameObject.activeInHierarchy))
                ResetZoom();
        }

        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetSize, ref velocity, smoothTime);
    }
}
