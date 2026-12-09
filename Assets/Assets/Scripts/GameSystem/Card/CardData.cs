using UnityEngine;

/// <summary>
/// 1 thẻ Marginalia. Id dùng để lưu = TÊN FILE ASSET, đã phát hành thì đừng đổi tên file.
/// </summary>
[CreateAssetMenu(fileName = "NewCard", menuName = "Marginalia/Card Data")]
public class CardData : ScriptableObject
{
    public Sprite Icon;
    public string CardName; // không đặt là "name" vì trùng Object.name của Unity
    [TextArea(2, 5)] public string Description;
    [Tooltip("Giá tính bằng sao")]
    [Min(0)] public int Price = 1;
    [Tooltip("Prefab có 1 component kế thừa CardEffect")]
    public CardEffect EffectPrefab;
    public string Id => name;
}