using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Thanh máu trên HUD: Image Filled (Horizontal) + chữ "hiện tại / tối đa".</summary>
public abstract class UIHealthBar : HealthBar
{
    [Header("UI")]
    [Tooltip("Image Type = Filled, Fill Method = Horizontal")]
    [SerializeField] protected Image fillImage;
    [Tooltip("Thanh trắng, đặt NGAY TRƯỚC fillImage trong Hierarchy để vẽ phía sau. Cũng Filled, Horizontal")]
    [SerializeField] protected Image whiteImage;
    [SerializeField] protected TextMeshProUGUI hpText;

    protected override void Draw(float ratio, float mainTime, float whiteTime, float whiteWait)
    {
        TweenFill(fillImage, ratio, mainTime, 0f, ease);
        TweenFill(whiteImage, ratio, whiteTime, whiteWait, whiteEase);
        if (hpText != null) hpText.text = $"{health.CurrentHealth:0} / {health.MaxHealth:0}";
    }

    protected override void KillTweens()
    {
        if (fillImage != null) fillImage.DOKill();
        if (whiteImage != null) whiteImage.DOKill();
    }

    // DOKill trước: trúng nhiều đòn liên tiếp thì chạy từ chỗ đang dở tới giá trị mới,
    // thanh trắng cũng đếm lại thời gian chờ nên đứng yên suốt chuỗi combo
    private static void TweenFill(Image img, float value, float time, float delay, Ease e)
    {
        if (img == null) return;
        img.DOKill();
        if (time <= 0f) { img.fillAmount = value; return; }
        img.DOFillAmount(value, time).SetDelay(delay).SetEase(e).SetUpdate(true);
    }
}