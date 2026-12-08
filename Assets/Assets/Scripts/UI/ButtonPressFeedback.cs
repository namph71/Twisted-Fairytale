using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Phản hồi khi ấn nút: nút thu nhỏ rồi nảy lại + vòng sáng lan ra theo ĐÚNG hình dáng của nút.
/// Vòng sáng là bản sao của Image hình dáng (cùng sprite, kiểu vẽ, kích thước, góc xoay),
/// đặt NGAY DƯỚI nút trong Hierarchy nên nút che phần giữa, chỉ thấy quầng sáng toả ra từ viền.
///
/// Gắn lên CÙNG object có Button (object nhận chạm).
/// Kích hoạt lúc NGÓN TAY CHẠM (PointerDown), không đợi thả tay.
/// Button tắt Interactable thì nút lắc nhẹ thay vì loé sáng. Script khác gọi PlayDenied() để lắc.
/// </summary>
[DisallowMultipleComponent]
public class ButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Vòng sáng")]
    [Tooltip("Image quyết định hình dáng. Để trống: tự tìm (Image của nút -> Target Graphic -> Image con lớn nhất)")]
    [SerializeField] private Image shapeSource;
    [SerializeField] private Color pulseColor = new Color(1f, 1f, 1f, 0.55f);
    [Tooltip("Phóng to tới bao nhiêu lần kích thước nút")]
    [SerializeField] private float pulseScale = 1.5f;
    [SerializeField] private float pulseDuration = 0.35f;
    [Tooltip("Số vòng mỗi lần ấn, lệch nhịp nhau Pulse Delay giây")]
    [SerializeField, Range(1, 3)] private int pulseCount = 2;
    [SerializeField] private float pulseDelay = 0.06f;

    [Header("Nút nảy")]
    [Tooltip("Object bị thu nhỏ khi ấn. Để trống: chính object này")]
    [SerializeField] private Transform scaleTarget;
    [SerializeField] private float pressedScale = 0.9f;
    [SerializeField] private float pressDuration = 0.08f;
    [SerializeField] private float releaseDuration = 0.25f;

    [Header("Bấm không được")]
    [SerializeField] private float deniedShakeAngle = 10f;
    [SerializeField] private float deniedDuration = 0.3f;

    private Selectable selectable;
    private Vector3 originalScale;
    private Quaternion originalRotation;
    private bool pressed;

    // Pool vòng sáng: tạo 1 lần lúc Awake, spam nút chỉ dùng lại, không Instantiate
    private Image[] pool;
    private Sequence[] poolTweens;
    private int next;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        if (shapeSource == null) shapeSource = FindShape();
        if (scaleTarget == null) scaleTarget = transform;
        originalScale = scaleTarget.localScale;
        originalRotation = scaleTarget.localRotation;

        if (shapeSource == null || transform.parent == null)
        {
            Debug.LogWarning($"[ButtonPressFeedback] {name} không tìm được Image để lấy hình dáng, chỉ chạy hiệu ứng nảy. Kéo Image vào ô Shape Source", this);
            return;
        }

        pool = new Image[pulseCount * 2];
        poolTweens = new Sequence[pool.Length];
        for (int i = 0; i < pool.Length; i++) pool[i] = CreatePulse(i);
    }

    private void OnDisable()
    {
        pressed = false;
        scaleTarget.DOKill();
        scaleTarget.localScale = originalScale;
        scaleTarget.localRotation = originalRotation;
        HidePool();
    }

    private void OnDestroy()
    {
        // Vòng sáng nằm cạnh nút (không phải con) nên phải tự dọn
        if (pool == null) return;
        foreach (Image img in pool)
            if (img != null) Destroy(img.gameObject);
    }

    // ===== Chạm =====

    public void OnPointerDown(PointerEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable())
        {
            PlayDenied();
            return;
        }

        pressed = true;
        PlayPulses();

        scaleTarget.DOKill();
        scaleTarget.localRotation = originalRotation;
        scaleTarget.DOScale(originalScale * pressedScale, pressDuration)
            .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
    }

    public void OnPointerUp(PointerEventData eventData) => Release();

    // Kéo ngón tay ra khỏi nút mà chưa thả: vẫn trả nút về cỡ cũ
    public void OnPointerExit(PointerEventData eventData) => Release();

    private void Release()
    {
        if (!pressed) return;
        pressed = false;
        scaleTarget.DOKill();
        scaleTarget.DOScale(originalScale, releaseDuration)
            .SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
    }

    /// <summary>Lắc nhẹ báo "bấm không ăn" (đang hồi chiêu, chưa mở khoá...).</summary>
    public void PlayDenied()
    {
        scaleTarget.DOKill();
        scaleTarget.localScale = originalScale;
        scaleTarget.localRotation = originalRotation;
        scaleTarget.DOShakeRotation(deniedDuration, new Vector3(0f, 0f, deniedShakeAngle), 20, 0f, true)
            .SetUpdate(true).SetLink(gameObject)
            .OnComplete(() => scaleTarget.localRotation = originalRotation);
    }

    // ===== Vòng sáng =====

    // Tìm Image mang hình dáng nút: Image trên chính object -> Target Graphic của Button -> Image con lớn nhất
    private Image FindShape()
    {
        Image self = GetComponent<Image>();
        if (IsVisibleShape(self)) return self;

        if (selectable != null && selectable.targetGraphic is Image target && IsVisibleShape(target)) return target;

        Image best = null;
        float bestArea = 0f;
        foreach (Image img in GetComponentsInChildren<Image>(true))
        {
            if (!IsVisibleShape(img)) continue;
            Rect r = img.rectTransform.rect;
            float area = Mathf.Abs(r.width * r.height);
            if (area > bestArea) { bestArea = area; best = img; }
        }
        return best != null ? best : self;
    }

    // Image trong suốt hoặc không có sprite (vùng chạm vô hình) thì không phải hình dáng thật của nút
    private static bool IsVisibleShape(Image img) => img != null && img.sprite != null && img.color.a > 0.01f;

    private Image CreatePulse(int index)
    {
        var go = new GameObject($"{name} PressPulse {index}",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(transform.parent, false);      // anh em với nút, để xếp được xuống dưới nút
        go.GetComponent<LayoutElement>().ignoreLayout = true; // nằm trong Layout Group cũng không bị xếp chỗ
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;                            // không chặn chạm
        go.SetActive(false);
        return img;
    }

    private void PlayPulses()
    {
        if (pool == null) return;

        for (int i = 0; i < pulseCount; i++)
        {
            int slot = next;
            next = (next + 1) % pool.Length;

            Image img = pool[slot];
            RectTransform rt = img.rectTransform;
            poolTweens[slot]?.Kill();

            Vector3 baseScale = MatchShape(img);
            Color start = pulseColor;
            Color end = new Color(start.r, start.g, start.b, 0f);

            float delay = i * pulseDelay;
            img.color = delay <= 0f ? start : end; // vòng đầu hiện ngay, vòng sau ẩn tới lượt
            rt.localScale = baseScale;
            img.gameObject.SetActive(true);

            Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(img.gameObject);
            if (delay > 0f) seq.AppendInterval(delay).AppendCallback(() => img.color = start);
            seq.Append(rt.DOScale(baseScale * pulseScale, pulseDuration).SetEase(Ease.OutQuad))
               .Join(img.DOColor(end, pulseDuration).SetEase(Ease.InQuad))
               .OnComplete(() => img.gameObject.SetActive(false));
            poolTweens[slot] = seq;
        }
    }

    /// <summary>
    /// Đặt vòng sáng ngay DƯỚI nút trong Hierarchy (nút vẽ đè lên), trùng khít Shape Source.
    /// Làm lại mỗi lần ấn nên nút đổi sprite, đổi cỡ, bị dời chỗ... vẫn khớp.
    /// Trả về scale gốc để phóng to từ đó.
    /// </summary>
    private Vector3 MatchShape(Image img)
    {
        RectTransform src = shapeSource.rectTransform;
        RectTransform rt = img.rectTransform;
        Transform holder = transform.parent;

        if (rt.parent != holder) rt.SetParent(holder, false);
        img.gameObject.layer = src.gameObject.layer;   // cùng layer để camera UI vẽ được
        rt.SetAsLastSibling();
        rt.SetSiblingIndex(transform.GetSiblingIndex()); // chen ngay trước nút = vẽ dưới nút

        // Khớp theo toạ độ thế giới nên Shape Source nằm sâu mấy tầng con, xoay, scale gì cũng trùng
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = src.rect.size;
        rt.position = src.TransformPoint(src.rect.center);
        rt.rotation = src.rotation;

        Vector3 srcScale = src.lossyScale;
        Vector3 holderScale = holder.lossyScale;
        Vector3 baseScale = new Vector3(
            SafeDivide(srcScale.x, holderScale.x),
            SafeDivide(srcScale.y, holderScale.y),
            SafeDivide(srcScale.z, holderScale.z));

        // Chép cách vẽ: Sliced vẫn Sliced để viền 9-slice giữ nguyên khi phóng to
        img.sprite = shapeSource.sprite;
        img.type = shapeSource.type == Image.Type.Filled ? Image.Type.Simple : shapeSource.type;
        img.preserveAspect = shapeSource.preserveAspect;
        img.fillCenter = shapeSource.fillCenter;
        img.pixelsPerUnitMultiplier = shapeSource.pixelsPerUnitMultiplier;
        img.useSpriteMesh = shapeSource.useSpriteMesh;

        return baseScale;
    }

    private static float SafeDivide(float a, float b) => Mathf.Approximately(b, 0f) ? 1f : a / b;

    private void HidePool()
    {
        if (pool == null) return;
        for (int i = 0; i < pool.Length; i++)
        {
            poolTweens[i]?.Kill();
            if (pool[i] != null) pool[i].gameObject.SetActive(false);
        }
    }
}