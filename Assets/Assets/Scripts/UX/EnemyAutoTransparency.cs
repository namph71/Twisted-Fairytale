using UnityEngine;

public class EnemyAutoTransparency : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0.6f;
    private SpriteRenderer sprite;
    private int baseOrder;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        baseOrder = sprite.sortingOrder;
    }

    // LateUpdate: chạy sau Animator, không bị Animator ghi đè màu
    private void LateUpdate()
    {
        var player = PlayerController.Instance;
        if (player == null) return;
        SpriteRenderer ps = player.PlayerHP.PlayerSpriteRenderer;

        float playerFeetY = ps.bounds.min.y;   // chân player
        float playerX = ps.bounds.center.x;
        float enemyHeadY = sprite.bounds.max.y; // đầu enemy
        float enemyFeetY = sprite.bounds.min.y; // chân enemy

        bool hide = playerX > sprite.bounds.min.x && playerX < sprite.bounds.max.x
                    && playerFeetY < enemyHeadY    // chân player thấp hơn đầu enemy
                    && playerFeetY > enemyFeetY;   // và đứng sau chân enemy (enemy ở phía trước)

        Color c = sprite.color;
        c.a = hide ? hiddenAlpha : 1f;
        sprite.color = c;
        sprite.sortingOrder = hide ? ps.sortingOrder + 1 : baseOrder;
    }
}