using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Vòng quanh nút Block: hiện và đầy dần trong lúc player đang đỡ, hết đỡ là mất.
/// Chỉ để hiển thị, không ảnh hưởng gameplay.
/// </summary>
[RequireComponent(typeof(Image))]
public class BlockDurationRing : MonoBehaviour
{
    private Image ring;
    private float startTime = -1f; // -1 = không đang đỡ

    private void Awake()
    {
        ring = GetComponent<Image>();
        ring.enabled = false;
    }

    private void LateUpdate()
    {
        var pc = PlayerController.Instance;
        bool blocking = pc != null && pc.Machine.Current == pc.BlockState;

        if (blocking && startTime < 0f) startTime = Time.time; // vừa vào state block
        if (!blocking) startTime = -1f;                         // ra khỏi state block

        // Bật/tắt Image, KHÔNG SetActive: tắt GameObject thì LateUpdate ngừng chạy
        ring.enabled = blocking;
        if (blocking) ring.fillAmount = Mathf.Clamp01((Time.time - startTime) / pc.blockDuration);
    }
}