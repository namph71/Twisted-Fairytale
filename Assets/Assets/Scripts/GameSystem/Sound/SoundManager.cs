using UnityEngine;
using UnityEngine.Audio;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Audio Source (tự gán, mỗi cái 1 Output khác nhau trong mixer)")]
    public AudioSource MusicSource;
    public AudioSource AmbienceSource;
    public AudioSource SFXSource;
    public AudioSource UISource;
    public AudioMixer audioMixer; // asset nên phải kéo thả, không GetComponent được

    // Tên tham số Exposed trong mixer, dùng luôn làm key lưu PlayerPrefs
    private const string MUSIC = "MusicVolume";
    private const string AMBIENCE = "AmbienceVolume";
    private const string SFX = "SoundFXVolume";
    private const string UI = "UIVolume";

    // ===== 1. Music =====
    [Header("Music")]
    public AudioClip MenuMusic;
    public AudioClip DistortedMusic;   // góc nhìn bóp méo
    public AudioClip TrueStoryMusic;   // góc nhìn thật
    public AudioClip BossMusic;

    // ===== 2. Ambience =====
    [Header("Ambience")]
    public AudioClip ForestAmbience;
    public AudioClip TrueForestAmbience;

    // ===== 3. Sound FX =====
    [Header("Sound FX")]
    public AudioClip Dash_Sound;
    public AudioClip Dodge_Sound;
    public AudioClip Footstep_Sound;
    public AudioClip Hit_Sound;
    public AudioClip Lightning_Charge_Sound;
    public AudioClip Lightning_Blast_Sound;
    public AudioClip Block_Sound;
    public AudioClip DamageSound; // nguoi choi dinh hit
    public AudioClip DeathSound; // nguoi choi chet
    public AudioClip RevivalSound; // nguoi choi hoi phuc
    public AudioClip Heal_Sound; // nguoi choi hoi phuc
    public AudioClip UsePotion_Sound;
    public AudioClip MapReveal_Sound;
    public AudioClip TeleportSound;
    // ===== 4. UI =====
    [Header("UI Sounds")]
    // Menu & bảng
    public AudioClip ButtonClick_Sound;      // bấm nút chung (New Game, Play Again, Continue...)
    public AudioClip Slide_Sound;      // 
    public AudioClip PanelOpen_Sound;        // mở Settings, bảng Stats
    public AudioClip PanelClose_Sound;       // đóng bảng, nút X, Exit

    // Banner & thông báo
    public AudioClip Announcement_Sound;     // banner thường bật lên (SpawnAny)
    public AudioClip StarGet_Sound;          // nhận sao từ Guardian/boss
    public AudioClip ObjectiveUpdate_Sound;  // dòng ghim nhiệm vụ đổi số (Free the Guardians 1/3)

    // Tiến trình nhân vật
    public AudioClip LevelUp_Sound;          // mastery vũ khí lên level
    public AudioClip SkillUnlock_Sound;      // mở khoá Heavy (lv5), Ultimate (lv10)
    public AudioClip WeaponSwitch_Sound;     // đổi vũ khí bằng phím 1/2/3

    // Star Exchange
    public AudioClip StarAssign_Sound;       // gắn sao vào chỉ số (nút +)
    public AudioClip StarRemove_Sound;       // rút sao khỏi chỉ số (nút -)
    public AudioClip Denied_Sound;           // thao tác không được (thiếu sao dư, đủ MaxStars...)

    // Puzzle & cốt truyện
    public AudioClip PuzzleProgress_Sound;   // nhặt/chặt được 1 vật trong puzzle
    public AudioClip PuzzleComplete_Sound;   // hoàn thành puzzle, "A new page unlocked"
    public AudioClip StarDropPickup_Sound;   // nhặt lại vệt sáng, "Your lost pages return"
    public AudioClip StartNewGame;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Unity bỏ qua audioMixer.SetFloat gọi trong Awake, nên nạp âm lượng ở Start
    private void Start()
    {
        SetMusicVolume(PlayerPrefs.GetFloat(MUSIC, 0.6f));
        SetAmbienceVolume(PlayerPrefs.GetFloat(AMBIENCE, 0.6f));
        SetSoundEffectsVolume(PlayerPrefs.GetFloat(SFX, 0.8f));
        SetUISoundsVolume(PlayerPrefs.GetFloat(UI, 0.8f));
    }

    // ===== Phát âm thanh =====

    /// <summary>Đổi nhạc nền. Truyền null để tắt. Trùng bài đang phát thì giữ nguyên.</summary>
    public void PlayBGM(AudioClip nextClip) => PlayLoop(MusicSource, nextClip);

    /// <summary>Đổi âm thanh nền. Truyền null để tắt.</summary>
    public void PlayAmbience(AudioClip nextClip) => PlayLoop(AmbienceSource, nextClip);

    /// <summary>Phát 1 lần tiếng chiến đấu, thế giới. Nhiều tiếng chồng lên nhau được.</summary>
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null) SFXSource.PlayOneShot(clip);
    }
    /// <summary>Phát âm đòn đánh của vũ khí player đang cầm.</summary>
    public void PlayWeaponSound(WeaponSound sound)
    {
        PlayerWeaponData weapon = PlayerController.Instance?.Weapon?.CurrentWeaponEquipped?.weaponData;
        if (weapon != null) PlaySFX(weapon.GetSound(sound));
    }
    /// <summary>Phát 1 lần tiếng nút bấm, banner.</summary>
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

    // ===== Âm lượng: gán vào On Value Changed của slider (Dynamic float) =====

    public void SetMusicVolume(float value) => SetVolume(MUSIC, value);
    public void SetAmbienceVolume(float value) => SetVolume(AMBIENCE, value);
    public void SetSoundEffectsVolume(float value) => SetVolume(SFX, value);
    public void SetUISoundsVolume(float value) => SetVolume(UI, value);

    /// <summary>Âm lượng đã lưu (0-1), dùng để đặt slider đúng vị trí khi mở Settings.</summary>
    public float GetMusicVolume() => PlayerPrefs.GetFloat(MUSIC, 0.6f);
    public float GetAmbienceVolume() => PlayerPrefs.GetFloat(AMBIENCE, 0.6f);
    public float GetSoundEffectsVolume() => PlayerPrefs.GetFloat(SFX, 0.8f);
    public float GetUISoundsVolume() => PlayerPrefs.GetFloat(UI, 0.8f);

    private void SetVolume(string param, float value)
    {
        // value từ slider (0-1) chuyển sang dB. 0 thì tắt hẳn (Log10(0) ra âm vô cực)
        audioMixer.SetFloat(param, value > 0.0001f ? Mathf.Log10(value) * 20f : -80f);
        PlayerPrefs.SetFloat(param, value);
    }
}