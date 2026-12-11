using UnityEngine;

[RequireComponent(typeof(BaseEnemy), typeof(EnemyHP))]
internal sealed class GuardianVoice : MonoBehaviour
{
    private const float VolumeScale = 1.3f;
    private const float AttackInterval = 10f;

    [SerializeField] private AudioClip opening;
    [SerializeField] private AudioClip attack1;
    [SerializeField] private AudioClip attack2;
    [SerializeField] private AudioClip halfHealth;
    [SerializeField] private AudioClip defeated;

    private BaseEnemy enemy;
    private EnemyHP health;
    private AudioSource source;
    private bool opened;
    private bool halfHealthReached;
    private bool halfHealthPending;
    private float nextAttack1;
    private float nextAttack2;
    internal float DeathVoiceEndsAt { get; private set; }

    private bool CanSpeak => !enemy.IsDead && enemy.TargetPlayer != null && !enemy.TargetPlayer.IsDead &&
        Time.timeScale > 0f && !LoadingScreen.IsVisible && StoryManager.Instance?.BlocksPlayerInput != true;

    private void Awake()
    {
        enemy = GetComponent<BaseEnemy>();
        health = GetComponent<EnemyHP>();
        health.HealthChanged += OnHealthChanged;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }

    private void OnDestroy() => health.HealthChanged -= OnHealthChanged;

    private void OnDisable() => opened = false;

    private void Update()
    {
        if (enemy.IsDead || enemy.TargetPlayer == null || enemy.TargetPlayer.IsDead)
        {
            if (source.isPlaying) source.Stop();
            opened = false;
            return;
        }
        if (!CanSpeak) return;

        if (!opened)
        {
            opened = true;
            nextAttack1 = nextAttack2 = Time.time;
            Play(opening);
        }
        if (halfHealthPending)
        {
            halfHealthPending = false;
            source.Stop();
            Play(halfHealth);
        }
    }

    private void OnHealthChanged(float current, float max, bool silent)
    {
        if (current > max * 0.5f)
        {
            halfHealthReached = false;
            halfHealthPending = false;
        }
        else if (current > 0f && current <= max * 0.5f && !halfHealthReached)
        {
            halfHealthReached = true;
            halfHealthPending = true;
        }
    }

    internal void PlayAttack1() => TryAttack(attack1, ref nextAttack1);
    internal void PlayAttack2() => TryAttack(attack2, ref nextAttack2);

    private void TryAttack(AudioClip clip, ref float nextTime)
    {
        if (!opened || !CanSpeak || halfHealthPending || source.isPlaying || Time.time < nextTime) return;
        Play(clip);
        nextTime = Time.time + AttackInterval;
    }

    internal void PlayDeath()
    {
        source.Stop();
        var sound = SoundManager.Instance;
        if (defeated == null || sound == null) return;
        sound.PlayBossVoice(defeated, VolumeScale);
        DeathVoiceEndsAt = Time.unscaledTime + defeated.length;
    }

    private void Play(AudioClip clip)
    {
        if (clip == null) return;
        source.outputAudioMixerGroup = SoundManager.Instance?.SFXSource?.outputAudioMixerGroup;
        source.PlayOneShot(clip, VolumeScale);
    }
}
