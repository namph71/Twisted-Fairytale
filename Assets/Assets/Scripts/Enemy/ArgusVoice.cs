using UnityEngine;

[RequireComponent(typeof(BaseEnemy))]
internal sealed class ArgusVoice : MonoBehaviour
{
    private const float VoiceVolumeScale = 1.3f;
    [SerializeField] private AudioClip start;
    [SerializeField] private AudioClip attack1;
    [SerializeField] private AudioClip attack2;
    [SerializeField] private AudioClip defend;
    [SerializeField] private AudioClip taunt;
    [SerializeField] private AudioClip funny;

    private BaseEnemy enemy;
    private AudioSource source;
    private bool encounterStarted;
    private AudioClip pendingLine;
    private float nextAttack1;
    private float nextAttack2;
    private float nextDefend;
    private float nextTaunt;

    private bool CanSpeak => !enemy.IsDead && enemy.TargetPlayer != null && !enemy.TargetPlayer.IsDead &&
        Time.timeScale > 0f && !LoadingScreen.IsVisible && StoryManager.Instance?.BlocksPlayerInput != true;

    private void Awake()
    {
        enemy = GetComponent<BaseEnemy>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }

    private void Update()
    {
        if (enemy.IsDead || enemy.TargetPlayer == null || enemy.TargetPlayer.IsDead)
        {
            if (source.isPlaying) source.Stop();
            encounterStarted = false;
            pendingLine = null;
            nextDefend = 0f;
            return;
        }

        if (!CanSpeak || source.isPlaying) return;
        if (!encounterStarted)
        {
            encounterStarted = true;
            float now = Time.time;
            nextAttack1 = nextAttack2 = now;
            nextTaunt = now + 18f;
            Play(start);
        }
        else if (pendingLine != null)
        {
            Play(pendingLine);
            pendingLine = null;
        }
        else if (Time.time >= nextTaunt)
        {
            Play(taunt);
            nextTaunt = Time.time + 18f;
        }
    }

    internal void PlayBeamAttack() => TryAttackLine(attack1, ref nextAttack1);
    internal void PlayRingAttack() => TryAttackLine(attack2, ref nextAttack2);

    internal void OnOrbActivated()
    {
        if (!CanSpeak || pendingLine != null || Time.time < nextDefend) return;
        pendingLine = defend;
        nextDefend = Time.time + 20f;
    }

    internal void OnOrbPhaseUpgraded()
    {
        if (CanSpeak) pendingLine = funny;
    }

    private void TryAttackLine(AudioClip clip, ref float nextTime)
    {
        if (!encounterStarted || !CanSpeak || source.isPlaying || pendingLine != null || Time.time < nextTime) return;
        Play(clip);
        nextTime = Time.time + 10f;
    }

    private void Play(AudioClip clip)
    {
        if (clip == null) return;
        source.outputAudioMixerGroup = SoundManager.Instance?.SFXSource?.outputAudioMixerGroup;
        source.PlayOneShot(clip, VoiceVolumeScale);
    }
}
