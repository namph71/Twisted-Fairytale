using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Gắn lên gốc prefab EquippedCard. Ấn giữ thì hiện bảng thông tin cạnh ô, thả ra thì ẩn.</summary>
public class OwnedCardUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Image icon;

    public CardData Data { get; private set; }
    private MarginaliaPanel panel;

    public void Setup(CardData data, MarginaliaPanel owner)
    {
        Data = data;
        panel = owner;
        icon.sprite = data.Icon;
    }

    public void OnPointerDown(PointerEventData e) => panel.ShowTooltip(this);
    public void OnPointerUp(PointerEventData e) => panel.HideTooltip();
}