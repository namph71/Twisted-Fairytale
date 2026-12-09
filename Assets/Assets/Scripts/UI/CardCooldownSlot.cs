using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 1 ô hồi chiêu của thẻ Marginalia. Gắn lên gốc prefab ô.
/// Overlay: Image Type = Filled, Fill Method = Radial 360, màu đen mờ, nằm TRÊN icon.
/// </summary>
public class CardCooldownSlot : MonoBehaviour
{
    [SerializeField] private Image icon;
    [Tooltip("Lớp tối che icon, giảm dần theo hồi chiêu")]
    [SerializeField] private Image overlay;
    [Tooltip("Số giây còn lại, ẩn khi sẵn sàng")]
    [SerializeField] private TMP_Text secondsText;

    private CardEffect effect;
    public CardEffect Effect => effect;

    public void Setup(CardEffect effect)
    {
        this.effect = effect;
        icon.sprite = effect.Card.Icon;
        Refresh();
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        if (effect == null) return;
        float left = effect.TimerRemaining;
        bool cooling = left > 0f;

        overlay.fillAmount = cooling ? left / effect.TimerTotal : 0f;
        secondsText.gameObject.SetActive(cooling);
        if (cooling) secondsText.text = Mathf.CeilToInt(left).ToString();
    }
}