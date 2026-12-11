using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Audio Source (mỗi cái 1 Output khác nhau trong mixer)")]
    public AudioSource MusicSource;
    public AudioSource AmbienceSource;
    public AudioSource SFXSource;
    public AudioSource UISource;
    public AudioMixer audioMixer;

    private const string MUSIC = "MusicVolume";
    private const string AMBIENCE = "AmbienceVolume";
    private const string SFX = "SoundFXVolume";
    private const string UI = "UIVolume";
    private const float CutsceneGameVolumeScale = 0.5f;
    private const float CutsceneMusicVolumeScale = 0.25f;
    private const float BossAbilityVolumeScale = 0.25f;
    private int activeCutscenes;

    // ===== 1. Music =====
    [Header("Music")]
    public AudioClip MenuMusic;
    public AudioClip[] DistortedTracks;    // góc nhìn bóp méo
    public AudioClip[] TrueStoryTracks;    // góc nhìn thật
    public AudioClip[] BossTracks;         // gặp Guardian
    public float MinGap = 20f;             // im lặng giữa 2 bài (giây)
    public float MaxGap = 60f;

    // ===== 2. Ambience =====
    [Header("Ambience")]
    public AudioClip[] DistortedAmbience;
    public AudioClip[] TrueStoryAmbience;

    // ===== 3. Sound FX =====
    [Header("Sound FX")]
    public AudioClip Dash_Sound;
    public AudioClip Dodge_Sound;
    public AudioClip Footstep_Sound;
    public AudioClip Hit_Sound;
    public AudioClip Lightning_Charge_Sound;
    public AudioClip Lightning_Blast_Sound;
    public AudioClip Block_Sound;
    public AudioClip DamageSound;
    public AudioClip DeathSound;
    public AudioClip RevivalSound;
    public AudioClip Heal_Sound;
    public AudioClip UsePotion_Sound;
    public AudioClip MapReveal_Sound;
    public AudioClip TeleportSound;

    // ===== 4. UI =====
    [Header("UI Sounds")]
    public AudioClip ButtonClick_Sound;
    public AudioClip Slide_Sound;
    public AudioClip PanelOpen_Sound;
    public AudioClip PanelClose_Sound;
    public AudioClip Announcement_Sound;
    public AudioClip StarGet_Sound;
    public AudioClip ObjectiveUpdate_Sound;
    public AudioClip LevelUp_Sound;
    public AudioClip SkillUnlock_Sound;
    public AudioClip WeaponSwitch_Sound;
    public AudioClip StarAssign_Sound;
    public AudioClip StarRemove_Sound;
    public AudioClip Denied_Sound;
    public AudioClip PuzzleProgress_Sound;
    public AudioClip PuzzleComplete_Sound;
    public AudioClip StarDropPickup_Sound;
    public AudioClip StartNewGame;
    public AudioClip CardClick_Sound;

    private Coroutine exploreRoutine;
    private AudioClip lastExplore;
    private BaseEnemy currentBoss;
    private bool lastTrueStory;

    private bool IsTrueStory =>
        StoryManager.Instance != null && StoryManager.Instance.Phase >= StoryPhase.TrueStory;
    private AudioClip[] CurrentTracks => IsTrueStory ? TrueStoryTracks : DistortedTracks;
    private AudioClip[] CurrentAmbience => IsTrueStory ? TrueStoryAmbience : DistortedAmbience;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        SetMusicVolume(PlayerPrefs.GetFloat(MUSIC, 0.6f));
        SetAmbienceVolume(PlayerPrefs.GetFloat(AMBIENCE, 0.6f));
        SetSoundEffectsVolume(PlayerPrefs.GetFloat(SFX, 0.8f));
        SetUISoundsVolume(PlayerPrefs.GetFloat(UI, 0.8f));

        RangeDetection.PlayerDetected += OnPlayerDetected;
        RangeDetection.PlayerHidden += OnPlayerHidden;

        lastTrueStory = IsTrueStory;
        if (SceneManager.GetActiveScene().name == "Menu")
        {
            PlayAmbience(null);
            PlayBGM(MenuMusic);
        }
        else
        {
            PlayAmbience(PickRandom(CurrentAmbience, null));
            StartRandomMusic();
        }
    }

    private void OnDestroy()
    {
        RangeDetection.PlayerDetected -= OnPlayerDetected;
        RangeDetection.PlayerHidden -= OnPlayerHidden;
    }

    private void LateUpdate()
    {
        // Boss chết hoặc bị tắt mà không báo PlayerHidden: quay về nhạc thường
        if (currentBoss != null && (!currentBoss.gameObject.activeInHierarchy || currentBoss.IsDead))
            OnPlayerHidden(currentBoss);

        // Đổi góc nhìn: đổi ambience và nhạc theo bộ mới
        if (SceneManager.GetActiveScene().name != "Menu" && IsTrueStory != lastTrueStory)
        {
            lastTrueStory = IsTrueStory;
            PlayAmbience(PickRandom(CurrentAmbience, null));
            if (currentBoss == null)
            {
                MusicSource.Stop();
                StartRandomMusic();
            }
        }
    }

    // ===== Nhạc ngẫu nhiên =====

    public void StartRandomMusic()
    {
        StopRandomMusic();
        exploreRoutine = StartCoroutine(ExploreLoop());
    }

    public void StopRandomMusic()
    {
        if (exploreRoutine != null) StopCoroutine(exploreRoutine);
        exploreRoutine = null;
    }

    private IEnumerator ExploreLoop()
    {
        while (true)
        {
            AudioClip clip = PickRandom(CurrentTracks, lastExplore);
            if (clip == null) yield break;
            lastExplore = clip;

            MusicSource.loop = false;
            MusicSource.clip = clip;
            MusicSource.Play();
            yield return new WaitForSeconds(clip.length);
            yield return new WaitForSeconds(Random.Range(MinGap, MaxGap));
        }
    }

    private void OnPlayerDetected(BaseEnemy enemy, string displayName)
    {
        bool alreadyInBoss = currentBoss != null;
        currentBoss = enemy;
        if (alreadyInBoss) return;

        StopRandomMusic();
        PlayLoop(MusicSource, PickRandom(BossTracks, null));
    }

    private void OnPlayerHidden(BaseEnemy enemy)
    {
        if (enemy != currentBoss) return;
        currentBoss = null;
        MusicSource.Stop();
        StartRandomMusic();
    }

    private static AudioClip PickRandom(AudioClip[] list, AudioClip avoid)
    {
        if (list == null || list.Length == 0) return null;
        if (list.Length == 1) return list[0];
        AudioClip pick;
        do pick = list[Random.Range(0, list.Length)];
        while (pick == avoid);
        return pick;
    }

    // ===== Phát âm thanh =====

    /// <summary>Phát 1 bài cố định (vd: MenuMusic), tắt chế độ ngẫu nhiên. null = tắt nhạc.</summary>
    public void PlayBGM(AudioClip nextClip)
    {
        StopRandomMusic();
        PlayLoop(MusicSource, nextClip);
    }

    public void PlayAmbience(AudioClip nextClip) => PlayLoop(AmbienceSource, nextClip);

    public void PlaySFX(AudioClip clip) => PlayScaledSFX(clip, 1f);

    private void PlayScaledSFX(AudioClip clip, float volumeScale)
    {
        if (clip != null) SFXSource.PlayOneShot(clip, volumeScale);
    }

    internal void PlayBossAbilitySFX(AudioClip clip, float volumeScale = 1f)
        => PlayScaledSFX(clip, BossAbilityVolumeScale * volumeScale);

    internal void PlayBossVoice(AudioClip clip, float volumeScale)
        => PlayScaledSFX(clip, volumeScale);

    public void PlayWeaponSound(WeaponSound sound)
    {
        PlayerWeaponData weapon = PlayerController.Instance?.Weapon?.CurrentWeaponEquipped?.weaponData;
        if (weapon != null) PlaySFX(weapon.GetSound(sound));
    }

    public void PlayUI(AudioClip clip)
    {
        if (clip != null) UISource.PlayOneShot(clip);
    }

    public void PauseBGM()
    {
        if (MusicSource.isPlaying) MusicSource.Pause();
    }

    public void ResumeBGM()
    {
        if (!MusicSource.isPlaying) MusicSource.UnPause();
    }

    private static void PlayLoop(AudioSource source, AudioClip nextClip)
    {
        if (nextClip == null)
        {
            source.Stop();
            source.clip = null;
            return;
        }
        if (source.clip == nextClip && source.isPlaying) return;

        source.clip = nextClip;
        source.loop = true;
        source.Play();
    }

    // ===== Âm lượng =====

    public void SetMusicVolume(float value) => SetVolume(MUSIC, value);
    public void SetAmbienceVolume(float value) => SetVolume(AMBIENCE, value);
    public void SetSoundEffectsVolume(float value) => SetVolume(SFX, value);
    public void SetUISoundsVolume(float value) => SetVolume(UI, value);

    public float GetMusicVolume() => PlayerPrefs.GetFloat(MUSIC, 0.6f);
    public float GetAmbienceVolume() => PlayerPrefs.GetFloat(AMBIENCE, 0.6f);
    public float GetSoundEffectsVolume() => PlayerPrefs.GetFloat(SFX, 0.8f);
    public float GetUISoundsVolume() => PlayerPrefs.GetFloat(UI, 0.8f);

    private void SetVolume(string param, float value)
    {
        PlayerPrefs.SetFloat(param, value);
        ApplyVolume(param, value);
    }

    internal void BeginCutsceneAudio()
    {
        activeCutscenes++;
        if (activeCutscenes == 1) ApplyGameVolumes();
    }

    internal void EndCutsceneAudio()
    {
        activeCutscenes--;
        if (activeCutscenes == 0) ApplyGameVolumes();
    }

    private void ApplyGameVolumes()
    {
        ApplyVolume(MUSIC, GetMusicVolume());
        ApplyVolume(AMBIENCE, GetAmbienceVolume());
        ApplyVolume(SFX, GetSoundEffectsVolume());
        ApplyVolume(UI, GetUISoundsVolume());
    }

    private void ApplyVolume(string param, float value)
    {
        if (audioMixer == null) return;
        if (activeCutscenes > 0)
            value *= param == MUSIC ? CutsceneMusicVolumeScale : CutsceneGameVolumeScale;
        audioMixer.SetFloat(param, value > 0.0001f ? Mathf.Log10(value) * 20f : -80f);
    }
}
