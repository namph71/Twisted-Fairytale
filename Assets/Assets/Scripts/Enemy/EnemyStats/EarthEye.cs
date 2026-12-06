using System;
using UnityEngine;

public sealed class EarthEye : MonoBehaviour, IDamageable, IHealth
{
    private const float InitialHealth = 20f;
    [SerializeField] private AudioClip zoneExplosionSound;
    private DamagingTileAttack attack;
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

    public void TakeDamage(float amount, GameObject source, bool blockable = true)
    {
        if (attack == null || CurrentHealth <= 0f || amount <= 0f || source == null ||
            source.GetComponentInParent<PlayerController>() == null) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth, IsPlayer);
        if (CurrentHealth == 0f) attack.BreakZone(this, source);
    }
}
