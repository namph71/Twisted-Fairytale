using UnityEngine;

/// <summary>Một pha của PhasedHitDealer. Gắn cùng object với Collider2D (Is Trigger) và HitDealer.</summary>
public class Phase : MonoBehaviour
{
    public Collider2D Collider { get; private set; }

    [Tooltip("Giây bắt đầu gây damage, tính từ lúc đòn được sinh ra (không phải từ pha trước)")]
    public float Start;
    [Tooltip("Giây ngừng gây damage, tính từ lúc đòn được sinh ra. Phải lớn hơn Start Time")]
    public float End = 0.2f;

    private void Awake()
    {
        Collider = GetComponent<Collider2D>();
    }
}