using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Nút đánh trên mobile: báo lúc chạm và lúc nhả cho PlayerInputReader.
/// Gắn lên object có Image nhận chạm (Raycast Target bật) của nút M1.
/// </summary>
public class AttackHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private PlayerInputReader input;

    private void Awake()
    {
        if (input == null) input = FindFirstObjectByType<PlayerInputReader>();
    }

    public void OnPointerDown(PointerEventData e) => input.AttackPress();
    public void OnPointerUp(PointerEventData e) => input.AttackRelease();

    // Nút bị ẩn giữa chừng (mở menu...): huỷ sạc, không ra đòn
    private void OnDisable()
    {
        if (input != null) input.AttackCancel();
    }
}