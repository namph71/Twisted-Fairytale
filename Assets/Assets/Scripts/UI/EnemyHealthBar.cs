using DG.Tweening;
using UnityEngine;

/// <summary>
/// Thanh máu nhỏ dưới chân enemy thường, đặt làm CON của enemy (tự tìm EnemyHP ở object cha).
/// Dùng SpriteRenderer, co scale X: pivot của sprite đặt ở mép TRÁI để mất máu thì co về bên trái.
/// </summary>
public class EnemyHealthBar : HealthBar
{
    [Header("Thanh trong scene")]
    [SerializeField] private Transform fillObject;
    [Tooltip("Thanh trắng, pivot mép TRÁI, Order in Layer thấp hơn fillObject để vẽ phía sau")]
    [SerializeField] private Transform whiteObject;
    [SerializeField] private Transform barMask;
    [SerializeField] private Transform frame;
    [Tooltip("Ẩn thanh khi enemy đầy máu, đỡ rối màn hình khi đông quái")]
    [SerializeField] private bool hideWhenFull = false;

    private float fullScaleX = 1f;      // cỡ lúc đầy máu, lấy theo scale đã chỉnh trong scene
    private float whiteFullScaleX = 1f;

    protected override IHealth FindHealth() => GetComponentInParent<IHealth>(true);

    protected override void Awake()
    {
        if (fillObject != null) fullScaleX = fillObject.localScale.x;
        if (whiteObject != null) whiteFullScaleX = whiteObject.localScale.x;
        base.Awake();
    }

    protected override void Draw(float ratio, float mainTime, float whiteTime, float whiteWait)
    {
        TweenScaleX(fillObject, fullScaleX * ratio, mainTime, 0f, ease);
        TweenScaleX(whiteObject, whiteFullScaleX * ratio, whiteTime, whiteWait, whiteEase);

        if (hideWhenFull)
        {
            bool visible = ratio < 0.999f;
            if (fillObject != null) fillObject.gameObject.SetActive(visible);
            if (whiteObject != null) whiteObject.gameObject.SetActive(visible);
            if (barMask != null) barMask.gameObject.SetActive(visible);
            if (frame != null) frame.gameObject.SetActive(visible);
        }
    }

    protected override void KillTweens()
    {
        if (fillObject != null) fillObject.DOKill();
        if (whiteObject != null) whiteObject.DOKill();
    }

    private static void TweenScaleX(Transform t, float x, float time, float delay, Ease e)
    {
        if (t == null) return;
        t.DOKill();
        if (time <= 0f)
        {
            Vector3 s = t.localScale;
            s.x = x;
            t.localScale = s;
            return;
        }
        t.DOScaleX(x, time).SetDelay(delay).SetEase(e);
    }
}