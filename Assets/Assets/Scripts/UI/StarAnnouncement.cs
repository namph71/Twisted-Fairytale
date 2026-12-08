using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// Hiện banner khi nhận sao
/// cứ mỗi interval bật ra 1 banner, các banner xếp chồng xuống dưới và tự biến mất độc lập.
/// Gắn lên một object trong Canvas, banner được tạo làm con của object này.
/// Có thể ghim NHIỀU dòng cố định ở các ô đầu (SetPinned theo key), các banner khác xếp bên dưới.
/// Mỗi nguồn dùng 1 key riêng nên không đè nhau (vd tiến độ Guardian + gợi ý Feather Fang cùng lúc).
/// </summary>
public class StarAnnouncement : MonoBehaviour
{
    [SerializeField] private GameObject Prefab;
    public static StarAnnouncement Instance;
    [Header("Nội dung")]
    [SerializeField] private string message = "A page of the tale returns to you";
    [Tooltip("Phần trăm mỗi sao, chỉ để hiển thị")]
    [SerializeField] private int percentPerStar = 10;
    [SerializeField] private Color AnnouncementColor;

    [Header("Xếp hàng")]
    [Tooltip("Mỗi bao nhiêu giây bật ra 1 banner")]
    [SerializeField] private float interval = 0.2f;
    [Tooltip("Khoảng cách dọc giữa các banner, pixel UI")]
    [SerializeField] private float spacing = 50f;

    [Header("Hiệu ứng (giây thật, không bị slow-motion hay pause kéo dài)")]
    [Tooltip("Khoảng rơi từ trên xuống, pixel UI")]
    [SerializeField] private float dropDistance = 60f;
    [SerializeField] private float dropDuration = 0.35f;
    [SerializeField] private float holdDuration = 2f;
    [SerializeField] private float fadeOutDuration = 0.35f;
    [Tooltip("Thời gian các banner còn lại trượt lên lấp chỗ trống")]
    [SerializeField] private float reflowDuration = 0.2f;

    private readonly Queue<StatType> queue = new Queue<StatType>();
    private readonly List<RectTransform> active = new List<RectTransform>();
    private Coroutine runner;
    private Vector2 basePos;
    private bool basePosReady;

    // Các dòng ghim cố định ở những ô đầu, xếp theo thứ tự được ghim
    private class Pin
    {
        public string Key;
        public RectTransform Rt;
        public TextMeshProUGUI Text;
    }
    private readonly List<Pin> pins = new List<Pin>();
    private const string DefaultPinKey = "default";

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
    private void OnEnable() => GiveStar.GiveStatStar += Enqueue;

    private void OnDisable()
    {
        GiveStar.GiveStatStar -= Enqueue;
        queue.Clear();
        runner = null;
    }

    private void Enqueue(StatType type)
    {
        queue.Enqueue(type);
        if (runner == null) runner = StartCoroutine(SpawnLoop());
    }

    // Không đợi banner trước biến mất: cứ đúng interval là bật banner tiếp theo
    private IEnumerator SpawnLoop()
    {
        while (queue.Count > 0)
        {
            Spawn(queue.Dequeue());
            if (queue.Count > 0) yield return new WaitForSecondsRealtime(interval);
        }
        runner = null;
    }
    private void Spawn(StatType type)
    {
        SpawnAny($"{message} [{type} +{percentPerStar}%]");
    }
    public void SpawnAny(string Message)
    {
        GameObject go = Instantiate(Prefab, transform);
        RectTransform rt = go.GetComponent<RectTransform>();
        TextMeshProUGUI tmp = go.GetComponentInChildren<TextMeshProUGUI>();
        CanvasGroup cg = GetOrAddCanvasGroup(go);

        // Vị trí đặt trong prefab là vị trí của banner đầu tiên
        EnsureBasePos(rt);

        tmp.text = Message;

        Vector2 target = SlotPosition(active.Count);
        active.Add(rt);

        rt.anchoredPosition = target + Vector2.up * dropDistance;
        cg.alpha = 0f;

        // Di chuyển (target = rt) và mờ (target = cg) tách riêng, để reflow chỉ huỷ phần di chuyển
        rt.DOAnchorPos(target, dropDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(go);

        DOTween.Sequence().SetUpdate(true).SetLink(go)
            .Append(cg.DOFade(1f, dropDuration * 0.6f))
            .AppendInterval(holdDuration)
            .Append(cg.DOFade(0f, fadeOutDuration))
            .OnComplete(() => Remove(rt));
        SoundManager.Instance.PlayUI(SoundManager.Instance.Announcement_Sound);
    }

    // Giữ tương thích code cũ (StoryManager): dùng key mặc định
    public void SetPinned(string Message) => SetPinned(DefaultPinKey, Message);
    public void ClearPinned() => ClearPinned(DefaultPinKey);

    /// <summary>
    /// Ghim 1 dòng cố định, không tự biến mất. Cùng key gọi lại thì đổi nội dung.
    /// Key khác nhau thì thành nhiều dòng ghim xếp chồng.
    /// </summary>
    public void SetPinned(string key, string Message)
    {
        Pin pin = FindPin(key);
        if (pin == null)
        {
            GameObject go = Instantiate(Prefab, transform);
            pin = new Pin
            {
                Key = key,
                Rt = go.GetComponent<RectTransform>(),
                Text = go.GetComponentInChildren<TextMeshProUGUI>()
            };
            CanvasGroup cg = GetOrAddCanvasGroup(go);

            EnsureBasePos(pin.Rt);
            pin.Text.text = Message;
            pins.Add(pin);

            Vector2 target = PinPosition(pins.Count - 1);
            pin.Rt.anchoredPosition = target + Vector2.up * dropDistance;
            cg.alpha = 0f;
            pin.Rt.DOAnchorPos(target, dropDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(go);
            cg.DOFade(1f, dropDuration * 0.6f).SetUpdate(true).SetLink(go);

            Reflow(); // banner đang hiện dịch xuống 1 ô, nhường chỗ cho dòng ghim mới
            return;
        }

        if (pin.Text.text == Message) return;
        pin.Text.text = Message;
        pin.Rt.DOKill(true);
        pin.Rt.localScale = Vector3.one;
        pin.Rt.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6, 0.5f).SetUpdate(true).SetLink(pin.Rt.gameObject);
    }

    /// <summary>Bỏ dòng ghim theo key: mờ dần rồi biến mất, các dòng khác trượt lên.</summary>
    public void ClearPinned(string key)
    {
        Pin pin = FindPin(key);
        if (pin == null) return;
        pins.Remove(pin);

        RectTransform old = pin.Rt;
        old.DOKill();
        CanvasGroup cg = old.GetComponent<CanvasGroup>();
        if (cg != null)
            cg.DOFade(0f, fadeOutDuration).SetUpdate(true).SetLink(old.gameObject)
              .OnComplete(() => Destroy(old.gameObject));
        else
            Destroy(old.gameObject);

        Reflow();
    }

    private Pin FindPin(string key) => pins.Find(p => p.Key == key);

    private static CanvasGroup GetOrAddCanvasGroup(GameObject go)
    {
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();
        return cg;
    }

    private void Remove(RectTransform rt)
    {
        active.Remove(rt);
        Destroy(rt.gameObject);
        Reflow();
    }

    // Dòng ghim hoặc banner biến mất thì những cái bên dưới trượt lên lấp chỗ
    private void Reflow()
    {
        for (int i = 0; i < pins.Count; i++)
        {
            RectTransform rt = pins[i].Rt;
            rt.DOKill(true); // hoàn tất tween đang dở (rơi, nảy) rồi mới trượt về ô mới
            rt.DOAnchorPos(PinPosition(i), reflowDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(rt.gameObject);
        }
        for (int i = 0; i < active.Count; i++)
        {
            RectTransform rt = active[i];
            rt.DOKill(); // huỷ tween di chuyển đang dở (kể cả đang rơi), giữ nguyên tween mờ trên CanvasGroup
            rt.DOAnchorPos(SlotPosition(i), reflowDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(rt.gameObject);
        }
    }

    // Lấy vị trí ô đầu từ prefab, dù cái đầu tiên là dòng ghim hay banner thường
    private void EnsureBasePos(RectTransform rt)
    {
        if (basePosReady) return;
        basePos = rt.anchoredPosition;
        basePosReady = true;
    }

    // Dòng ghim chiếm các ô đầu, theo thứ tự được ghim
    private Vector2 PinPosition(int index) => basePos + Vector2.down * spacing * index;

    // Banner thường bắt đầu ngay dưới dòng ghim cuối cùng
    private Vector2 SlotPosition(int index) =>
        basePos + Vector2.down * spacing * (index + pins.Count);
}