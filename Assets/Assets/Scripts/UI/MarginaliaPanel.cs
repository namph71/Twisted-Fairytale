using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng Marginalia: bốc 3 thẻ CHƯA CÓ, chọn 1 thẻ rồi mua bằng sao dư.
/// Chỉ lưu id thẻ đã mua vào UserData.OwnedCards. Hiệu ứng sẽ do script khác đọc danh sách này.
/// </summary>
public class MarginaliaPanel : MonoBehaviour
{
    [Header("Dữ liệu")]
    [Tooltip("Kéo TẤT CẢ asset CardData vào đây")]
    [SerializeField] private List<CardData> allCards = new List<CardData>();
    [SerializeField] private int handSize = 3;

    [Header("Thẻ đang bốc")]
    [Tooltip("Object chứa các thẻ, có Horizontal Layout Group")]
    [SerializeField] private Transform handContainer;
    [SerializeField] private CardUI cardPrefab;

    [Header("Already have")]
    [Tooltip("Content của Scroll View")]
    [SerializeField] private Transform ownedContainer;
    [SerializeField] private OwnedCardUI ownedPrefab;

    [Header("Nút")]
    [SerializeField] private Button purchaseButton;
    [SerializeField] private Button cantBuyButton;
    [Tooltip("Để trống nếu chưa làm nút Refresh")]
    [SerializeField] private Button refreshButton;
    [Tooltip("Giá làm mới, tính bằng sao")]
    [SerializeField] private int refreshCost = 1;

    [Header("Chữ")]
    [SerializeField] private TMP_Text starLeftText;

    [Header("Ô thông tin khi ấn giữ")]
    [Tooltip("Đặt NGOÀI Scroll View, là con cuối cùng của panel để nằm trên cùng")]
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private TMP_Text tooltipName;
    [SerializeField] private TMP_Text tooltipDescription;
    [Tooltip("Khoảng cách từ mép trái của ô tới bảng thông tin")]
    [SerializeField] private float tooltipGap = 10f;

    private readonly List<CardUI> hand = new List<CardUI>();
    private CardUI selected;
    private bool hasDrawn; // đóng mở bảng không được bốc lại miễn phí

    private static List<string> Owned => SaveManager.Instance.Data.OwnedCards ??= new List<string>();

    private void Awake()
    {
        purchaseButton.onClick.AddListener(Purchase);
        cantBuyButton.onClick.AddListener(DenyPurchase);
        if (refreshButton != null) refreshButton.onClick.AddListener(Refresh);
        tooltip.pivot = new Vector2(1f, 0.5f); // mép phải giữa của bảng thông tin dính vào ô
    }

    private void OnEnable()
    {
        StarManager.StarsChanged += OnStarsChanged;
        if (!hasDrawn)
        {
            DrawHand(Shuffle(Pool()));
            hasDrawn = true;
        }
        BuildOwned();
        Select(null);
        HideTooltip();
        OnStarsChanged();
    }

    private void OnDisable()
    {
        StarManager.StarsChanged -= OnStarsChanged;
        HideTooltip();
    }

    private void OnStarsChanged()
    {
        if (StarManager.Instance != null) starLeftText.text = $"Star left: {StarManager.Instance.StarsLeft:0.#}";
        UpdateBuyButtons();
        UpdateRefreshButton();
    }

    // ===== Bốc thẻ =====

    // Thẻ chưa mua
    private List<CardData> Pool()
    {
        List<CardData> pool = new List<CardData>();
        foreach (CardData c in allCards)
            if (c != null && !Owned.Contains(c.Id) && !pool.Contains(c)) pool.Add(c);
        return pool;
    }

    // Thẻ chưa mua và chưa nằm trên bàn
    private List<CardData> NotShown()
    {
        List<CardData> list = Pool();
        foreach (CardUI c in hand) list.Remove(c.Data);
        return list;
    }

    private void DrawHand(List<CardData> order)
    {
        foreach (CardUI c in hand) Destroy(c.gameObject);
        hand.Clear();
        for (int i = 0; i < order.Count && i < handSize; i++) hand.Add(SpawnCard(order[i]));
        Select(null);
    }

    private CardUI SpawnCard(CardData data)
    {
        CardUI ui = Instantiate(cardPrefab, handContainer);
        ui.Setup(data, OnCardClicked);
        return ui;
    }

    // ===== Chọn / mua =====

    // Bấm thẻ đang chọn lần nữa thì huỷ chọn
    private void OnCardClicked(CardUI card) => Select(card == selected ? null : card);

    private void Select(CardUI card)
    {
        selected = card;
        foreach (CardUI c in hand) c.SetSelected(c == card);
        UpdateBuyButtons();
    }

    private void UpdateBuyButtons()
    {
        bool has = selected != null;
        bool afford = has && StarManager.Instance != null && StarManager.Instance.StarsLeft >= selected.Data.Price;
        purchaseButton.gameObject.SetActive(has && afford);
        cantBuyButton.gameObject.SetActive(has && !afford);
    }

    private void Purchase()
    {
        if (selected == null) return;
        CardData card = selected.Data;
        if (!StarManager.Instance.SpendStarsLeft(card.Price * 2)) { DenyPurchase(); return; }

        Owned.Add(card.Id);
        SaveManager.Instance.WriteToPrefs();
        CardEffectManager.Instance?.Add(card); // hiệu ứng có tác dụng ngay
        SoundManager.Instance.PlayUI(SoundManager.Instance.StarAssign_Sound);
        CardFlyFX.Instance?.Play((RectTransform)selected.transform, PlayerController.Instance.transform, card.Icon);
        // Thẻ vừa mua biến mất, bốc 1 thẻ khác vào đúng chỗ đó. Hết thẻ thì thôi
        int slot = selected.transform.GetSiblingIndex();
        int index = hand.IndexOf(selected);
        hand.RemoveAt(index);
        Destroy(selected.gameObject);
        Select(null);

        List<CardData> fresh = NotShown();
        if (fresh.Count > 0)
        {
            CardUI next = SpawnCard(fresh[Random.Range(0, fresh.Count)]);
            next.transform.SetSiblingIndex(slot);
            hand.Insert(index, next);
        }

        AddOwnedIcon(card);
        UpdateRefreshButton();
    }

    private void DenyPurchase()
    {
        if (selected == null) return;
        Deny($"Cannot buy. [Need {selected.Data.Price} star left, you have {StarManager.Instance.StarsLeft:0.#}]");
    }

    // ===== Làm mới =====

    private void Refresh()
    {
        List<CardData> fresh = NotShown();
        if (fresh.Count == 0) { Deny("Cannot refresh. [No other card to draw]"); return; }
        if (!StarManager.Instance.SpendStarsLeft(refreshCost * 2))
        {
            Deny($"Cannot refresh. [Need {refreshCost} star left, you have {StarManager.Instance.StarsLeft:0.#}]");
            return;
        }
        SaveManager.Instance.WriteToPrefs();

        // Ưu tiên thẻ chưa hiện, thiếu thì lấy lại thẻ cũ cho đủ
        List<CardData> order = Shuffle(fresh);
        List<CardData> old = new List<CardData>();
        foreach (CardUI c in hand) old.Add(c.Data);
        order.AddRange(Shuffle(old));
        DrawHand(order);

        SoundManager.Instance.PlayUI(SoundManager.Instance.ButtonClick_Sound);
        UpdateRefreshButton();
    }

    private void UpdateRefreshButton()
    {
        if (refreshButton != null) refreshButton.interactable = NotShown().Count > 0;
    }

    // ===== Already have =====

    private void BuildOwned()
    {
        foreach (Transform child in ownedContainer) Destroy(child.gameObject);
        foreach (string id in Owned)
        {
            CardData card = allCards.Find(c => c != null && c.Id == id);
            if (card != null) AddOwnedIcon(card);
        }
    }

    private void AddOwnedIcon(CardData card)
    {
        OwnedCardUI ui = Instantiate(ownedPrefab, ownedContainer);
        ui.Setup(card, this);
    }

    public void ShowTooltip(OwnedCardUI owner)
    {
        tooltipName.text = owner.Data.CardName;
        tooltipDescription.text = owner.Data.Description;
        tooltip.gameObject.SetActive(true);

        // Dính vào mép trái của chính ô đang giữ, lùi sang trái thêm tooltipGap
        RectTransform r = (RectTransform)owner.transform;
        tooltip.position = r.TransformPoint(new Vector3(r.rect.xMin, r.rect.center.y, 0f));
        tooltip.anchoredPosition += Vector2.left * tooltipGap;
    }

    public void HideTooltip()
    {
        if (tooltip != null) tooltip.gameObject.SetActive(false);
    }

    // ===== Tiện ích =====

    private static void Deny(string message)
    {
        StarAnnouncement.Instance?.SpawnAny(message);
        SoundManager.Instance.PlayUI(SoundManager.Instance.Denied_Sound);
    }

    private static List<CardData> Shuffle(List<CardData> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}