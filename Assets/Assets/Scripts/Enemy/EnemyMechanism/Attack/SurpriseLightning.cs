using System.Collections;
using UnityEngine;

/// <summary>
/// 1. Ngắm: LineRenderer nối enemy -> player liên tục, sáng dần lên.
/// 2. Nổ: tia ngắm biến mất, phát âm thanh, sinh lightning blast (particle) dọc từ enemy tới player.
/// Sát thương gọi thẳng PlayerHP.TakeDamage như HomingProjectile (không qua hitbox, không kích hoạt perfect dodge).
/// Giữ F (BlockState) thì đỡ được.
/// </summary>
public class SurpriseLightning : BaseBossAbility
{
    [Header("Tia ngắm")]
    [Tooltip("LineRenderer đặt làm con của enemy")]
    [SerializeField] private LineRenderer aimLine;
    [Tooltip("Điểm bắn ra (tay, mắt...). Để trống thì dùng vị trí enemy")]
    [SerializeField] private Transform firePoint;
    [Tooltip("Ngắm vào thân player thay vì chân (pivot của player đặt ở chân)")]
    [SerializeField] private Vector2 targetOffset = new Vector2(0f, 0.5f);
    [Tooltip("Thời gian ngắm ngắn nhất / dài nhất, chọn ngẫu nhiên để khó đoán")]
    [SerializeField] private float aimDurationMin = 1.2f;
    [SerializeField] private float aimDurationMax = 1.8f;
    [SerializeField] private Color aimColor = new Color(0.6f, 0.9f, 1f, 1f);
    [Tooltip("Độ đậm lúc mới ngắm (0-1), tăng dần lên 1")]
    [SerializeField, Range(0f, 1f)] private float startAlpha = 0.1f;
    [Tooltip("Độ rộng lúc mới ngắm, tính theo tỉ lệ của Width đặt trên Line Renderer (Width trên Line Renderer = độ rộng lúc sắp nổ)")]
    [SerializeField, Range(0f, 1f)] private float startWidthRatio = 0.25f;
    [Tooltip("Nhấp nháy ở phần cuối thời gian ngắm để báo sắp nổ (0 = không nhấp nháy)")]
    [SerializeField, Range(0f, 1f)] private float flickerPortion = 0.2f;

    [Header("Số lượt")]
    [Tooltip("Số lần nhắm bắn trong 1 lượt dùng chiêu")]
    [SerializeField] private int strikeCount = 3;
    [Tooltip("Chờ bao lâu trước mỗi lần bắt đầu nhắm (tính từ lúc lần trước nổ xong)")]
    [SerializeField] private float strikeInterval = 1.2f;

    [Header("Nổ")]
    [Tooltip("Prefab tia sét, sinh ra tại player với hướng mặc định")]
    [SerializeField] private GameObject blastPrefab;
    [SerializeField] private float blastLifetime = 1f;
    [SerializeField] private float damage = 25f;

    [Header("Âm thanh (id trong SoundManager)")]
    [SerializeField] private string chargeSfx;
    [SerializeField] private string blastSfx;

    private float maxWidth; // Width đặt trên Inspector của Line Renderer

    protected override void Awake()
    {
        base.Awake(); // gán enemy
        if (aimLine != null)
        {
            maxWidth = aimLine.widthMultiplier; // nhớ số bạn nhập trước khi script bắt đầu thay đổi nó
            aimLine.useWorldSpace = true;
            aimLine.positionCount = 2;
            aimLine.enabled = false;
        }
    }

    private void OnDisable()
    {
        if (aimLine != null) aimLine.enabled = false; // enemy bị tắt giữa lúc ngắm
    }

    public override IEnumerator PerformAbility()
    {
        while (true)
        {
            if (CanUse && enemy.TargetPlayer != null && TryBeginPositionedAttack())
            {
                if (sideSwitch != null) yield return sideSwitch.PrepareAttack();
                // Chờ -> nhắm -> nổ, lặp lại strikeCount lần
                for (int i = 0; i < strikeCount; i++)
                {
                    yield return new WaitForSeconds(strikeInterval * AttackCadenceMultiplier);
                    if (enemy.TargetPlayer == null || enemy.TargetPlayer.IsDead ||
                        (sideSwitch != null && sideSwitch.IsFeigningDeath)) break;
                    yield return Strike();
                }
                if (sideSwitch != null) yield return sideSwitch.FinishAttack(this);
                yield return new WaitForSeconds(Cooldown * AttackCadenceMultiplier);
            }
            yield return null;
        }
    }

    private IEnumerator Strike()
    {
        PlayerController player = enemy.TargetPlayer;
        float aimTime = Random.Range(aimDurationMin, aimDurationMax);

        // ===== 1. Ngắm: bám theo player, sáng và dày dần =====
        aimLine.enabled = true;
        SoundManager.Instance?.PlayBossAbilitySFX(SoundManager.Instance?.Lightning_Charge_Sound);

        for (float t = 0f; t < aimTime; t += Time.deltaTime)
        {
            if (player == null || player.IsDead || (sideSwitch != null && sideSwitch.IsFeigningDeath))
            {
                aimLine.enabled = false;
                yield break;
            }

            float k = t / aimTime;
            float alpha = Mathf.Lerp(startAlpha, 1f, k);

            // Đoạn cuối nhấp nháy nhanh: tín hiệu "giữ F ngay"
            if (flickerPortion > 0f && k >= 1f - flickerPortion)
                alpha *= Mathf.PingPong(t * 30f, 1f) > 0.5f ? 1f : 0.35f;

            SetLine(Origin, TargetPos(player), alpha, Mathf.Lerp(maxWidth * startWidthRatio, maxWidth, k));
            yield return null;
        }

        // ===== 2. Nổ: tắt tia ngắm, sinh tia sét dài, gây sát thương ngay =====
        if (sideSwitch != null) yield return sideSwitch.PlayAttack();
        else TryStartStandardAttackAnimation();
        aimLine.enabled = false;
        if (player == null || player.IsDead || (sideSwitch != null && sideSwitch.IsFeigningDeath)) yield break;
        Vector2 to = TargetPos(player);

        SoundManager.Instance?.PlayBossAbilitySFX(SoundManager.Instance?.Lightning_Blast_Sound);
        SpawnBlast(to);

        // Gọi thẳng vào máu như HomingProjectile: không qua hitbox nên không có perfect dodge, giữ F thì đỡ được
        player.PlayerHP.TakeDamage(damage, enemy.gameObject);
    }

    private Vector2 Origin => firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;

    private Vector2 TargetPos(PlayerController player) => player.Rb.position + targetOffset;

    private void SetLine(Vector2 a, Vector2 b, float alpha, float width)
    {
        aimLine.SetPosition(0, a);
        aimLine.SetPosition(1, b);
        Color c = aimColor;
        c.a = alpha;
        aimLine.startColor = c;
        aimLine.endColor = c;
        aimLine.widthMultiplier = width;
    }

    // Sinh tia sét ngay tại player, giữ nguyên hướng mặc định
    private void SpawnBlast(Vector2 at)
    {
        if (blastPrefab == null) return;
        GameObject blast = Instantiate(blastPrefab, at, Quaternion.identity);
        enemy.TrackAttack(blast);
        Destroy(blast, blastLifetime);
    }
}
