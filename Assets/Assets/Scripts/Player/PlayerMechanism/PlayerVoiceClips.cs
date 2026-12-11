using UnityEngine;

internal sealed class PlayerVoiceClips : ScriptableObject
{
    [SerializeField] internal AudioClip Attack;
    [SerializeField] internal AudioClip Hurt;
    [SerializeField] internal AudioClip Die;
    [SerializeField] internal AudioClip Revive;
    [SerializeField] internal AudioClip GreatswordUltimate;
    [SerializeField] internal AudioClip SpearUltimate;
    [SerializeField] internal AudioClip SwordUltimate;
}

internal sealed class PlayerVoice
{
    private const float MinimumInterval = 10f;
    private const float EventChance = 0.3f;

    private readonly PlayerVoiceClips clips;
    private readonly AudioSource source;
    private float nextAttackTime;
    private float nextHurtTime;

    internal PlayerVoice(GameObject player)
    {
        clips = Resources.Load<PlayerVoiceClips>("PlayerVoiceClips");
        source = player.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }

    internal bool IsPlaying => source.isPlaying;

    internal void TryAttack() => TryRandom(clips?.Attack, ref nextAttackTime);
    internal void TryHurt() => TryRandom(clips?.Hurt, ref nextHurtTime);
    internal bool PlayDeath() => Play(clips?.Die);
    internal void PlayRevive() => Play(clips?.Revive);

    internal void PlayUltimate(WeaponType weapon) => Play(weapon switch
    {
        WeaponType.Greatsword => clips?.GreatswordUltimate,
        WeaponType.Spear => clips?.SpearUltimate,
        WeaponType.Sword => clips?.SwordUltimate,
        _ => null
    });

    private void TryRandom(AudioClip clip, ref float nextTime)
    {
        float now = Time.unscaledTime;
        if (clip == null || now < nextTime || IsPlaying || Random.value >= EventChance) return;
        if (Play(clip)) nextTime = now + MinimumInterval;
    }

    private bool Play(AudioClip clip)
    {
        if (clip == null) return false;
        source.outputAudioMixerGroup = SoundManager.Instance?.SFXSource?.outputAudioMixerGroup;
        source.clip = clip;
        source.Play();
        return true;
    }
}
