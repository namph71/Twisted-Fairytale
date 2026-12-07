using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
public sealed class GuardianCorpse : MonoBehaviour
{
    private const float FadeDuration = 0.45f;
    private Vector3 midpoint;
    private Vector2 towardBack;
    private SpriteRenderer corpseSprite;
    private bool atMidpoint;

    internal void Initialize(Vector3 front, Vector3 back)
    {
        midpoint = (front + back) * 0.5f;
        towardBack = (Vector2)(back - front);
    }

    private IEnumerator Start()
    {
        corpseSprite = GetComponent<SpriteRenderer>();
        var animator = GetComponent<Animator>();
        yield return null;
        while (animator.isInitialized && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            yield return null;

        float visibleAlpha = corpseSprite.color.a;
        yield return Fade(visibleAlpha, 0f);
        transform.position = midpoint;
        atMidpoint = true;
        UpdateSortingOrder();
        yield return Fade(0f, visibleAlpha);
        AddCollision();
    }

    private void LateUpdate()
    {
        if (atMidpoint) UpdateSortingOrder();
    }

    private void UpdateSortingOrder()
    {
        var player = PlayerController.Instance;
        if (player != null)
            corpseSprite.sortingOrder = Vector2.Dot(player.Rb.position - (Vector2)midpoint, towardBack) > 0f ? 1 : 11;
    }

    private IEnumerator Fade(float from, float to)
    {
        Color color = corpseSprite.color;
        for (float elapsed = 0f; elapsed < FadeDuration; elapsed += Time.deltaTime)
        {
            color.a = Mathf.Lerp(from, to, elapsed / FadeDuration);
            corpseSprite.color = color;
            yield return null;
        }
        color.a = to;
        corpseSprite.color = color;
    }

    private void AddCollision()
    {
        gameObject.layer = LayerMask.NameToLayer("Obstacle");
        Bounds spriteBounds = corpseSprite.sprite.bounds;
        var collider = gameObject.AddComponent<CapsuleCollider2D>();
        collider.size = new Vector2(spriteBounds.size.x * 0.85f, spriteBounds.size.y * 0.65f);
        collider.offset = (Vector2)spriteBounds.center - Vector2.up * (spriteBounds.size.y * 0.12f);
        collider.direction = collider.size.x > collider.size.y ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
    }
}
