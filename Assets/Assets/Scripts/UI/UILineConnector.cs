using UnityEngine;

/// <summary>
/// Đường nối UI giữa 2 RectTransform (vòng tròn vũ khí và ô đang rê chuột).
/// Gắn lên 1 Image mỏng, Pivot = (0, 0.5), nằm cùng Canvas với quạt vũ khí.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UILineConnector : MonoBehaviour
{
    [Tooltip("Điểm đầu: vòng tròn vũ khí ở giữa")]
    [SerializeField] private RectTransform from;
    [Tooltip("Độ dày đường nối (pixel UI)")]
    [SerializeField] private float thickness = 4f;

    private RectTransform line;
    private RectTransform target;

    private void Awake()
    {
        line = (RectTransform)transform;
        line.pivot = new Vector2(0f, 0.5f);
        gameObject.SetActive(false);
    }

    /// <summary>Gọi khi chuột rê vào 1 ô.</summary>
    public void SetTarget(RectTransform slot)
    {
        target = slot;
        gameObject.SetActive(slot != null);
        Refresh();
    }

    /// <summary>Gọi khi chuột rời ô.</summary>
    public void Clear() => SetTarget(null);

    // Quạt có hiệu ứng xoè ra nên vị trí ô thay đổi: cập nhật mỗi frame
    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        if (target == null || from == null) return;

        // Quy cả 2 điểm về hệ toạ độ của cha đường nối
        RectTransform parent = (RectTransform)line.parent;
        Vector2 a = parent.InverseTransformPoint(from.position);
        Vector2 b = parent.InverseTransformPoint(target.position);
        Vector2 d = b - a;

        line.anchoredPosition = a;
        line.sizeDelta = new Vector2(d.magnitude, thickness);
        line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }
}