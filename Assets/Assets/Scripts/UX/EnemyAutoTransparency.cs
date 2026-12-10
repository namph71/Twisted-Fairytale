using UnityEngine;

public class EnemyAutoTransparency : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0.6f;
    [Tooltip("Polygon Collider 2D ĐÃ TẮT, ôm theo hình boss. Trống = dùng khung chữ nhật của sprite")]
    [SerializeField] private PolygonCollider2D shape;
    private SpriteRenderer sprite;
    private int baseOrder;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        baseOrder = sprite.sortingOrder;
    }

    // LateUpdate: chạy sau Animator, không bị Animator ghi đè màu
    private void LateUpdate()
    {
        var player = PlayerController.Instance;
        if (player == null) return;
        SpriteRenderer ps = player.PlayerHP.PlayerSpriteRenderer;
        Vector2 feet = new Vector2(ps.bounds.center.x, ps.bounds.min.y); // chân player

        bool hide = shape != null ? InsideShape(feet) : sprite.bounds.Contains(new Vector3(feet.x, feet.y, sprite.bounds.center.z));

        Color c = sprite.color;
        c.a = hide ? hiddenAlpha : 1f;
        sprite.color = c;
        sprite.sortingOrder = hide ? ps.sortingOrder + 1 : baseOrder;
    }

    // Chân player có nằm trong đường viền polygon không (đọc thẳng các điểm nên collider tắt vẫn dùng được)
    private bool InsideShape(Vector2 world)
    {
        Vector2 p = (Vector2)shape.transform.InverseTransformPoint(world) - shape.offset;
        Vector2[] pts = shape.points;
        bool inside = false;
        for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            if ((pts[i].y > p.y) != (pts[j].y > p.y) &&
                p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                inside = !inside;
        return inside;
    }
}