using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Vòng vàng quanh nút đánh: hiện và đầy dần khi giữ nút, nhả là mất.
/// Chưa mở heavy (vũ khí dưới cấp 5) thì không bao giờ hiện.
/// </summary>
[RequireComponent(typeof(Image))]
public class HeavyChargeRing : MonoBehaviour
{
    [SerializeField] private PlayerInputReader input;
    private Image ring;

    private void Awake()
    {
        ring = GetComponent<Image>();
        if (input == null) input = FindFirstObjectByType<PlayerInputReader>();
        ring.enabled = false;
    }

    private void LateUpdate()
    {
        float p = input != null ? input.HeavyChargeProgress : 0f;
        // Bật/tắt Image, KHÔNG SetActive: tắt GameObject thì LateUpdate ngừng chạy, vòng không hiện lại được
        ring.enabled = p > 0f;
        if (ring.enabled) ring.fillAmount = p;
    }
}