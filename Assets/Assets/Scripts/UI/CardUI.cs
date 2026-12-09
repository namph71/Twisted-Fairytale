using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Gắn lên gốc prefab Card. Bấm vào thẻ thì báo cho MarginaliaPanel.</summary>
[RequireComponent(typeof(Button))]
public class CardUI : MonoBehaviour
{
    [SerializeField] private GameObject selectionBox;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text priceText;

    public CardData Data { get; private set; }

    public void Setup(CardData data, Action<CardUI> onClick)
    {
        Data = data;
        icon.sprite = data.Icon;
        nameText.text = data.CardName;
        descriptionText.text = data.Description;
        priceText.text = $"<sprite index=0> {data.Price}";
        GetComponent<Button>().onClick.AddListener(() => onClick(this));
        GetComponent<Button>().onClick.AddListener(() => SoundManager.Instance.PlayUI(SoundManager.Instance.CardClick_Sound));
        SetSelected(false);
    }

    public void SetSelected(bool on) => selectionBox.SetActive(on);
}