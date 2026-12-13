using UnityEngine;

public sealed class ShadowSwordsman : MonoBehaviour
{
    private static readonly int FaceX = Animator.StringToHash("FaceX");
    private static readonly int FaceY = Animator.StringToHash("FaceY");
    private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
    private static readonly Color ShadowColor = new(0.045f, 0.042f, 0.058f);
    private const float NormalRange = 2.1f;
    private const float HeavyRange = 3.2f;
    private const float UltimateRange = 8f;
    private const float DashCost = 10f;

    private BaseEnemy boss;
    private BaseEnemy enemy;
    private PlayerMovement movement;
    private Animator animator;
    private PlayerWeaponData sword;
    private Material effectMaterial;
    private HitDealer ultimateEffect;
    private PlayerAttackData attack;
    private bool releasedAttack;
    private float attackStarted;
    private float nextHeavy;
    private float nextUltimate;
    private float nextDash;
    private float dashUntil;
    private float maxStamina;
    private float stamina;
    private float damageMultiplier;
    private float runSpeed;
    private float dashSpeed;
    private float dashDuration;
    private float attackReach;
    private int animationState;

    internal static ShadowSwordsman Spawn(BaseEnemy boss, PlayerController player, Vector2 position,
        PlayerWeaponData sword, Material effectMaterial)
    {
        var root = new GameObject("Shadow Swordsman");
        root.SetActive(false);
        root.layer = LayerMask.NameToLayer("Enemy");
        root.transform.SetParent(boss.transform.parent, false);
        root.transform.SetPositionAndRotation(position, Quaternion.identity);
        root.transform.localScale = player.transform.lossyScale;
        root.AddComponent<Rigidbody2D>().interpolation = player.Rb.interpolation;

        var hitbox = root.AddComponent<CapsuleCollider2D>();
        var playerHitbox = player.GetComponent<CapsuleCollider2D>();
        hitbox.isTrigger = true;
        hitbox.size = playerHitbox.size;
        hitbox.offset = playerHitbox.offset;
        hitbox.direction = playerHitbox.direction;

        var shadow = root.AddComponent<ShadowSwordsman>();
        shadow.enemy = root.AddComponent<BaseEnemy>();
        var stats = ScriptableObject.CreateInstance<EnemyData>();
        stats.DisplayName = root.name;
        stats.MaxHP = stats.AwakenMaxHP = player.PlayerHP.MaxHealth;
        stats.MoveSpeed = player.runSpeed;
        stats.canRespawn = false;
        shadow.enemy.enemyData = stats;
        shadow.enemy.attackHitMask = LayerMask.GetMask("Player");

        shadow.movement = root.AddComponent<PlayerMovement>();
        shadow.movement.CopyMotionSettings(player.Movement);
        shadow.animator = Instantiate(player.Animator, root.transform, false);
        shadow.animator.fireEvents = false;
        shadow.animator.applyRootMotion = false;
        shadow.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        for (int i = 0; i < player.Weapon.WeaponVisuals.Length; i++)
        {
            var weaponVisual = player.Weapon.WeaponVisuals[i];
            if (weaponVisual == null) continue;
            var copy = shadow.animator.transform.Find(weaponVisual.name);
            if (copy != null) copy.gameObject.SetActive(player.Weapon.WeaponEquipped[i] == sword);
        }

        foreach (var sprite in shadow.animator.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sprite.color = Blacken(sprite.color);
            // Slash phải trống từ đầu, chỉ hiện khi clip chém ghi đè
            if (sprite.name.StartsWith("Slash", System.StringComparison.OrdinalIgnoreCase)) sprite.sprite = null;
        }

        root.AddComponent<EnemyHP>();
        shadow.boss = boss;
        shadow.sword = sword;
        shadow.effectMaterial = effectMaterial;
        shadow.runSpeed = player.runSpeed;
        shadow.dashSpeed = player.dashSpeed;
        shadow.dashDuration = player.dashDuration;
        shadow.attackReach = player.attackReach;
        shadow.stamina = shadow.maxStamina = player.PlayerStamina.MaxStamina;
        shadow.damageMultiplier = StarManager.Instance.GetStarsMultiplier(StatType.Damage) *
            player.Weapon.CurrentWeaponEquipped.DamageMultiplier;
        shadow.nextUltimate = Time.time + 1.5f;
        root.SetActive(true);
        return shadow;
    }

    private void FixedUpdate()
    {
        var target = boss.TargetPlayer;
        if (target == null || target.IsDead)
        {
            attack = null;
            dashUntil = 0f;
            movement.StopMovement();
            Play("Idle");
            return;
        }

        stamina = Mathf.Min(maxStamina, stamina + maxStamina * 0.1f * Time.fixedDeltaTime);
        Vector2 delta = target.Rb.position - movement.Rb.position;
        Vector2 direction = new(delta.x, delta.y / movement.IsoYScale);
        float distance = direction.magnitude;
        float now = Time.time;

        if (attack != null)
        {
            float elapsed = now - attackStarted;
            if (!releasedAttack && elapsed >= attack.HitStart)
            {
                releasedAttack = true;
                SpawnHit(direction);
            }
            float speed = elapsed < attack.HitEnd && distance > 0.85f ? attack.LungeSpeed : 0f;
            movement.MoveInDirection(IsoDirection.ToVector(movement.Facing), speed);
            if (elapsed >= attack.Duration) attack = null;
            return;
        }

        if (now < dashUntil)
        {
            movement.MoveInDirection(IsoDirection.ToVector(movement.Facing), dashSpeed);
            return;
        }

        movement.SetFacing(IsoDirection.FromVector(direction));
        if (distance <= UltimateRange && now >= nextUltimate)
        {
            nextUltimate = now + sword.UltimateCooldown;
            BeginAttack(sword.Ultimate);
        }
        else if (distance <= HeavyRange && now >= nextHeavy)
        {
            nextHeavy = now + 2.5f;
            BeginAttack(sword.HeavyAttack);
        }
        else if (distance <= NormalRange)
        {
            BeginAttack(sword.NormalAttack);
        }
        else if (distance > 5f && now >= nextDash && stamina >= DashCost)
        {
            stamina -= DashCost;
            dashUntil = now + dashDuration;
            nextDash = now + 2f;
            Play("Dash", restart: true);
        }
        else
        {
            movement.MoveInDirection(direction, runSpeed);
            Play("Run");
        }
    }

    private void BeginAttack(PlayerAttackData data)
    {
        attack = data;
        attackStarted = Time.time;
        releasedAttack = false;
        movement.StopMovement();
        Play(data.AnimName, restart: true);
    }

    private void Play(string state, bool restart = false)
    {
        Vector2 facing = IsoDirection.ToVector(movement.Facing);
        animator.SetFloat(FaceX, facing.x);
        animator.SetFloat(FaceY, facing.y);
        int hash = Animator.StringToHash(state);
        if (!restart && animationState == hash) return;
        animator.Play(hash, 0, 0f);
        animationState = hash;
    }

    private void SpawnHit(Vector2 aimedDirection)
    {
        bool ultimate = attack == sword.Ultimate;
        Vector2 direction = IsoDirection.ToIso(
            ultimate && aimedDirection.sqrMagnitude > 0f ? aimedDirection.normalized : IsoDirection.ToVector(movement.Facing),
            movement.IsoYScale);
        Vector2 position = movement.Rb.position + direction * (attackReach + (ultimate ? 0f : attack.SpawnForward));
        Quaternion rotation = ultimate
            ? Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f)
            : attack.GetRotation(movement.Facing);
        HitDealer hit = Instantiate(attack.Prefab, position, rotation, ultimate ? null : transform);
        hit.name = "Shadow " + attack.name;
        hit.Init(gameObject, attack.Damage * damageMultiplier, enemy.attackHitMask,
            ultimate ? sword.UltimateAOELifespan : attack.HitEnd - attack.HitStart);
        TintAttack(hit.gameObject);

        if (!ultimate) return;
        boss.TrackAttack(hit.gameObject);
        ultimateEffect = hit;
        if (hit.TryGetComponent(out MovingProjectile projectile))
            projectile.Launch(aimedDirection, movement.IsoYScale);
    }

    private void TintAttack(GameObject effect)
    {
        BossAttackTint.Apply(effect, Color.black, ShadowColor);
        var properties = new MaterialPropertyBlock();
        foreach (var renderer in effect.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is SpriteRenderer sprite)
            {
                sprite.color = Blacken(sprite.color);
                continue;
            }

            if (effectMaterial == null) continue;
            Texture texture = renderer.sharedMaterial?.mainTexture;
            renderer.sharedMaterial = effectMaterial;
            if (texture != null)
            {
                renderer.GetPropertyBlock(properties);
                properties.SetTexture(MainTexture, texture);
                renderer.SetPropertyBlock(properties);
            }
        }
    }

    private static Color Blacken(Color original) =>
        new(ShadowColor.r, ShadowColor.g, ShadowColor.b, original.a);

    private void OnDisable()
    {
        if (ultimateEffect != null)
        {
            ultimateEffect.gameObject.SetActive(false);
            Destroy(ultimateEffect.gameObject);
        }
    }

    private void OnDestroy() => Destroy(enemy.enemyData);
}
