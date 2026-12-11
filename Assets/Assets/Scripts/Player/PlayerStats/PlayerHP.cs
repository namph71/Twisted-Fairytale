using System;
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-80)]
public class PlayerHP : MonoBehaviour, IDamageable, IHealth
{
    private float HP;
    private PlayerInformation info;
    [SerializeField] private GameObject HealEffect;
    public float CurrentHealth => HP;

    // Cộng phần thưởng cấp vũ khí sau khi áp dụng hệ số sao.
    public float MaxHealth =>
        info.playerData.MaxHealth
        * (StarManager.Instance?.GetStarsMultiplier(StatType.Health) ?? 1f)
        + (SaveManager.Instance?.WeaponLevelVitalityBonus ?? 0f);

    [SerializeField] private Color32 HurtColor;
    public bool IsPlayer => true;
    public event Action<float, float, bool> HealthChanged;
    [field: SerializeField] public SpriteRenderer PlayerSpriteRenderer { get; set; }
    private Coroutine hurtRoutine;
    private Coroutine blockFlashRoutine;
    private Color normalColor;
    private bool showingHurtColor;
    private SpriteRenderer blockGlow;
    private static readonly Color BlockSilver = new Color(0.82f, 0.85f, 0.9f);
    private WaitForSeconds hurtWait = new WaitForSeconds(0.15f);

    private void Awake()
    {
        // Lấy trực tiếp trên cùng object, không phụ thuộc PlayerController.Instance đã sẵn sàng hay chưa
        info = GetComponent<PlayerInformation>();
        if (PlayerSpriteRenderer == null) PlayerSpriteRenderer = GetComponent<SpriteRenderer>();
        if (PlayerSpriteRenderer != null) normalColor = PlayerSpriteRenderer.color;
    }

    private void Start()
    {
        Debug.Log($"[HP] base={info.playerData.MaxHealth}, mult={StarManager.Instance.GetStarsMultiplier(StatType.Health)}, max={MaxHealth}");
        // Mặc định: đầy máu. Nếu có save, SaveManager.ApplyToPlayer sẽ ghi đè sau
        SetHealth(MaxHealth);
    }

    /// <summary>Đặt máu về một giá trị cụ thể (load save, mặc định) và cập nhật UI.</summary>
    public void SetHealth(float value)
    {
        HP = Mathf.Clamp(value, 0f, MaxHealth);
        HealthChanged?.Invoke(HP, MaxHealth, true);
    }

    public void TakeDamage(float amount, GameObject source, bool blockable = true)
        => ReceiveHit(amount, source, blockable);

    internal void TakeGroundDamage(float amount, GameObject source)
        => ReceiveHit(amount, source, blockable: false, ignoreInvulnerability: true);

    // Returns true when the hit was blocked inside the counter window.
    internal bool ReceiveHit(float amount, GameObject source, bool blockable = true,
        bool restoreStaminaOnBlock = false, bool ignoreInvulnerability = false, float extraBlockStaminaCost = 0f)
    {
        if (source == this.gameObject) return false;
        var player = PlayerController.Instance;
        if (player.IsDead || (player.IsInvulnerable && !ignoreInvulnerability)) return false;
        // Đang block: đỡ được thì dừng ở đây, không trừ máu. Hết stamina thì TryBlockHit trả false, đòn trúng như thường
        if (blockable && player.Machine.Current == player.BlockState &&
            player.BlockState.TryBlockHit(restoreStaminaOnBlock, extraBlockStaminaCost))
            return true;
        HP -= amount;
        if (HP <= 0f)
        {
            HP = 0f;
            player.Die();
        }
        else if (amount > 0f)
        {
            player.Voice.TryHurt();
        }
        HealthChanged?.Invoke(HP, MaxHealth, true);
        if (hurtRoutine != null) StopCoroutine(hurtRoutine);
        hurtRoutine = StartCoroutine(HurtEffect());
        SoundManager.Instance.PlaySFX(SoundManager.Instance.DamageSound);
        ImpactFeedback.OnPlayerHurt(amount, MaxHealth, HP <= 0f, ignoreInvulnerability);
        return false;
    }

    public void RegainHP(float amount)
    {
        if (PlayerController.Instance.IsDead || PlayerController.Instance.IsInvulnerable) return;
        HP += amount;
        if (HP > MaxHealth) HP = MaxHealth;
        HealthChanged?.Invoke(HP, MaxHealth, true);
        SoundManager.Instance.PlaySFX(SoundManager.Instance.Heal_Sound);
        Destroy(Instantiate(HealEffect, transform), 1f);
    }

    public void UseHealthPotion()
    {
        if (info.CanUseHealthPotion && HP < MaxHealth)
        {
            RegainHP(50);
            info.OnUseHealthPotion();
        }
    }

    private IEnumerator HurtEffect()
    {
        showingHurtColor = true;
        if (blockFlashRoutine == null && PlayerSpriteRenderer != null) PlayerSpriteRenderer.color = HurtColor;
        yield return hurtWait;
        showingHurtColor = false;
        if (blockFlashRoutine == null && PlayerSpriteRenderer != null) PlayerSpriteRenderer.color = normalColor;
        hurtRoutine = null;
    }

    internal void ShowBlockFlash()
    {
        if (PlayerSpriteRenderer == null) return;
        if (blockFlashRoutine != null) StopCoroutine(blockFlashRoutine);
        blockFlashRoutine = StartCoroutine(BlockFlash());
    }

    private IEnumerator BlockFlash()
    {
        PlayerSpriteRenderer.color = new Color(BlockSilver.r, BlockSilver.g, BlockSilver.b, normalColor.a);
        if (blockGlow == null)
        {
            var glow = new GameObject("Block Glow");
            glow.layer = PlayerSpriteRenderer.gameObject.layer;
            glow.transform.SetParent(PlayerSpriteRenderer.transform, false);
            glow.transform.localScale = Vector3.one * 1.075f;
            blockGlow = glow.AddComponent<SpriteRenderer>();
            blockGlow.color = new Color(0.9f, 0.94f, 1f, 0.28f);
            blockGlow.spriteSortPoint = PlayerSpriteRenderer.spriteSortPoint;
            blockGlow.maskInteraction = PlayerSpriteRenderer.maskInteraction;
        }
        blockGlow.enabled = true;
        UpdateBlockGlow();
        yield return new WaitForSeconds(1f);
        blockGlow.enabled = false;
        PlayerSpriteRenderer.color = showingHurtColor ? (Color)HurtColor : normalColor;
        blockFlashRoutine = null;
    }

    private void LateUpdate()
    {
        if (blockGlow != null && blockGlow.enabled) UpdateBlockGlow();
    }

    private void UpdateBlockGlow()
    {
        blockGlow.sprite = PlayerSpriteRenderer.sprite;
        blockGlow.flipX = PlayerSpriteRenderer.flipX;
        blockGlow.flipY = PlayerSpriteRenderer.flipY;
        blockGlow.sortingLayerID = PlayerSpriteRenderer.sortingLayerID;
        blockGlow.sortingOrder = PlayerSpriteRenderer.sortingOrder - 1;
    }

    private void OnDisable()
    {
        if (hurtRoutine != null) StopCoroutine(hurtRoutine);
        if (blockFlashRoutine != null) StopCoroutine(blockFlashRoutine);
        hurtRoutine = null;
        blockFlashRoutine = null;
        showingHurtColor = false;
        if (blockGlow != null) blockGlow.enabled = false;
        if (PlayerSpriteRenderer != null) PlayerSpriteRenderer.color = normalColor;
    }
}
