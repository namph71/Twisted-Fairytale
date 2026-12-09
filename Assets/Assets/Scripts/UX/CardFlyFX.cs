using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// Hạt bay từ thẻ vừa mua về nhân vật (hoặc về 1 ô UI), kiểu nhặt đồ trong Liên Quân.
/// Cách làm: hạt là các Image nhỏ trên Canvas. Mỗi hạt bung ra quanh thẻ, rồi bay theo đường cong
/// về vị trí trên màn hình của nhân vật (tính lại mỗi frame nên nhân vật di chuyển vẫn bay trúng).
///
/// Gắn lên 1 object RỖNG là con trực tiếp của Canvas, kéo xuống CUỐI Hierarchy để vẽ trên cùng
/// (trên cả panel mua thẻ). Anchor stretch, Left/Right/Top/Bottom = 0.
///
/// Gọi lúc mua thành công:
///   CardFlyFX.Instance?.Play(cardRectTransform, PlayerController.Instance.transform, cardData.Icon);
/// </summary>
public class CardFlyFX : MonoBehaviour
{
    public static CardFlyFX Instance { get; private set; }

    [Header("Hạt")]
    [Tooltip("Hình của hạt. Để trống: dùng icon của thẻ")]
    [SerializeField] private Sprite particleSprite;
    [SerializeField] private Color particleColor = Color.white;
    [SerializeField, Range(1, 30)] private int count = 8;
    [SerializeField] private float size = 40f;

    [Header("Chuyển động (giây thật, chạy cả khi game pause)")]
    [Tooltip("Bung ra quanh thẻ xa cỡ nào trước khi bay")]
    [SerializeField] private float burstRadius = 140f;
    [SerializeField] private float burstDuration = 0.25f;
    [SerializeField] private float flyDuration = 0.55f;
    [Tooltip("Các hạt xuất phát lệch nhau bao lâu")]
    [SerializeField] private float stagger = 0.04f;
    [Tooltip("Đường bay cong cỡ nào")]
    [SerializeField] private float curve = 220f;

    [Header("Khi tới nơi")]
    [Tooltip("Particle thế giới bật lên tại nhân vật khi hạt đầu tiên chạm (tuỳ chọn)")]
    [SerializeField] private GameObject arriveEffect;
    [Tooltip("Hạt đầu tiên chạm: gắn âm thanh, rung nhẹ... trong Inspector")]
    public UnityEvent OnFirstArrive;
    [Tooltip("Hạt cuối cùng chạm")]
    public UnityEvent OnAllArrived;

    private RectTransform area;
    private Canvas canvas;

    private void Awake()
    {
        Instance = this;
        area = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Bay từ 1 UI (thẻ) về 1 vật trong thế giới (nhân vật).</summary>
    public void Play(RectTransform from, Transform worldTarget, Sprite icon = null, Action onDone = null)
    {
        if (from == null || worldTarget == null) return;
        Run(from, () => WorldToLocal(worldTarget.position), icon, onDone, () =>
        {
            if (arriveEffect != null) Instantiate(arriveEffect, worldTarget.position, Quaternion.identity);
        });
    }

    /// <summary>Bay từ 1 UI (thẻ) về 1 UI khác (ô thẻ đã trang bị, thanh HUD...).</summary>
    public void Play(RectTransform from, RectTransform uiTarget, Sprite icon = null, Action onDone = null)
    {
        if (from == null || uiTarget == null) return;
        Run(from, () => UIToLocal(uiTarget), icon, onDone, null);
    }

    private void Run(RectTransform from, Func<Vector2> target, Sprite icon, Action onDone, Action onFirstWorld)
    {
        Vector2 start = UIToLocal(from);
        Sprite sprite = particleSprite != null ? particleSprite : icon;
        int arrived = 0;

        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("FlyParticle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(area, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.localPosition = start;
            rt.localScale = Vector3.zero;

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = particleColor;
            img.preserveAspect = true;
            img.raycastTarget = false;

            Vector2 burst = start + Random.insideUnitCircle * burstRadius;
            float side = Random.value < 0.5f ? -1f : 1f; // hạt cong sang trái hoặc phải

            DOTween.Sequence().SetUpdate(true).SetLink(go)
                .AppendInterval(i * stagger)
                // 1. Bung ra quanh thẻ
                .Append(rt.DOScale(1f, burstDuration * 0.6f).SetEase(Ease.OutBack))
                .Join(rt.DOLocalMove(burst, burstDuration).SetEase(Ease.OutCubic))
                // 2. Bay cong về đích, nhỏ dần, nhanh dần
                .Append(DOVirtual.Float(0f, 1f, flyDuration, t =>
                {
                    Vector2 end = target();
                    Vector2 dir = end - burst;
                    Vector2 control = (burst + end) * 0.5f + new Vector2(-dir.y, dir.x).normalized * (curve * side);
                    rt.localPosition = Bezier(burst, control, end, t);
                    rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, t);
                }).SetEase(Ease.InQuad))
                // 3. Tới nơi
                .OnComplete(() =>
                {
                    Destroy(go);
                    arrived++;
                    if (arrived == 1)
                    {
                        onFirstWorld?.Invoke();
                        OnFirstArrive?.Invoke();
                    }
                    if (arrived == count)
                    {
                        OnAllArrived?.Invoke();
                        onDone?.Invoke();
                    }
                });
        }
    }

    private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    // ===== Đổi toạ độ về hệ của vùng hạt bay =====

    private Camera UICamera => canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

    private Vector2 ScreenToLocal(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, UICamera, out Vector2 local);
        return local;
    }

    private Vector2 UIToLocal(RectTransform rt) =>
        ScreenToLocal(RectTransformUtility.WorldToScreenPoint(UICamera, rt.TransformPoint(rt.rect.center)));

    private Vector2 WorldToLocal(Vector3 world)
    {
        Camera cam = Camera.main;
        return cam != null ? ScreenToLocal(cam.WorldToScreenPoint(world)) : Vector2.zero;
    }
}