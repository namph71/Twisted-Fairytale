using System;
using System.Collections;
using UnityEngine;

public sealed class EarthEye : MonoBehaviour, IDamageable, IHealth
{
    private const float InitialHealth = 20f;
    private const int WarningSegments = 32;
    private const float ChargedRadius = 5f;
    private static readonly Color ChargeRingShadow = new Color(0.012f, 0.022f, 0.065f, 0.7f);
    private static readonly Color ChargeRingHighlight = new Color(0.06f, 0.16f, 0.48f, 1f);
    [SerializeField] private AudioClip zoneExplosionSound;
    private DamagingTileAttack attack;
    private Coroutine chargedImpact;
    private LineRenderer warning;
    internal BaseEnemy Boss => attack != null ? attack.OwningBoss : null;
    internal AudioClip ZoneExplosionSound => zoneExplosionSound;
    public float CurrentHealth { get; private set; } = InitialHealth;
    public float MaxHealth { get; private set; } = InitialHealth;
    public bool IsPlayer => false;
    public event Action<float, float, bool> HealthChanged;

    internal void Init(DamagingTileAttack owner, float health)
    {
        attack = owner;
        CurrentHealth = MaxHealth = health;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth, IsPlayer);
    }

    internal bool TryChargeImpact(Vector3 center, float windup, float damage, GameObject explosion, Vector3 effectScale)
    {
        if (attack == null || !attack.CanChargeEyes || CurrentHealth <= 0f) return false;
        if (chargedImpact == null)
            chargedImpact = StartCoroutine(ChargeImpact(center, windup, damage, explosion, effectScale));
        return true;
    }

    private IEnumerator ChargeImpact(Vector3 center, float windup, float damage, GameObject explosion, Vector3 effectScale)
    {
        ShowChargeWarning(center, attack.ZoneYScale);
        for (float elapsed = 0f; elapsed < windup && attack.CanChargeEyes; elapsed += Time.deltaTime)
        {
            float pulse = Mathf.PingPong(elapsed * 5f, 1f);
            warning.startColor = warning.endColor = Color.Lerp(ChargeRingShadow, ChargeRingHighlight, pulse);
            yield return null;
        }
        warning.gameObject.SetActive(false);
        chargedImpact = null;
        if (!attack.CanChargeEyes) yield break;

        if (explosion != null)
        {
            var effect = Instantiate(explosion, center, Quaternion.identity);
            effect.transform.localScale = effectScale;
            Boss.TrackAttack(effect);
            Destroy(effect, 1f);
        }
        SoundManager.Instance?.PlayBossAbilitySFX(zoneExplosionSound);
        var player = PlayerController.Instance;
        if (player == null || player.IsDead || !attack.IsInArena(player.Rb.position)) yield break;

        Vector2 towardEye = (Vector2)center - player.Rb.position;
        Vector2 offset = new Vector2(towardEye.x, towardEye.y / attack.ZoneYScale);
        if (offset.sqrMagnitude > ChargedRadius * ChargedRadius) yield break;

        float previousHealth = player.PlayerHP.CurrentHealth;
        player.PlayerHP.ReceiveHit(damage, Boss.gameObject, blockable: false);
        if (!player.IsDead && player.PlayerHP.CurrentHealth < previousHealth && towardEye.sqrMagnitude > 0.001f)
            player.Movement.KnockBack(towardEye, 14f, 0.25f);
    }

    private void ShowChargeWarning(Vector3 center, float yScale)
    {
        if (warning == null)
        {
            var visual = new GameObject("Eye Charge Warning");
            visual.transform.SetParent(transform, false);
            warning = visual.AddComponent<LineRenderer>();
            warning.useWorldSpace = true;
            warning.loop = true;
            warning.positionCount = WarningSegments;
            warning.widthMultiplier = 0.2f;
            var eyeSprite = GetComponentInChildren<SpriteRenderer>();
            if (eyeSprite != null) warning.sharedMaterial = eyeSprite.sharedMaterial;
            warning.sortingOrder = 7;
        }

        for (int i = 0; i < WarningSegments; i++)
        {
            float angle = i * (2f * Mathf.PI / WarningSegments);
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * yScale, 0f);
            warning.SetPosition(i, center + offset * ChargedRadius);
        }
        warning.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (chargedImpact == null) return;
        StopCoroutine(chargedImpact);
        chargedImpact = null;
        if (warning != null) warning.gameObject.SetActive(false);
    }

    public void TakeDamage(float amount, GameObject source, bool blockable = true)
    {
        if (attack == null || CurrentHealth <= 0f || amount <= 0f || source == null ||
            source.GetComponentInParent<PlayerController>() == null) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth, IsPlayer);
        if (CurrentHealth == 0f) attack.BreakZone(this, source);
    }
}
