using System;
using System.Collections.Generic;
using UnityEngine;

// Chạy trước các script khác để dữ liệu có sẵn khi chúng Awake/Start
[DefaultExecutionOrder(-150)]
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }
    // Tăng số này khi đổi cấu trúc UserData mà save cũ không còn dùng được
    private const int CurrentVersion = 1;
    internal const float VitalityPerWeaponLevel = 5f;

    [Tooltip("JSON xuống dòng dễ đọc khi log. Tắt khi build để file gọn hơn")]
    [SerializeField] private bool prettyPrint = true;
    [SerializeField] private bool autoSaveOnQuit = true;
    [SerializeField] private bool persistToDisk = true;

    public UserData Data { get; private set; }

    /// <summary>Gọi sau mỗi lần Load/Reset để UI và các hệ thống cập nhật lại.</summary>
    public event Action<UserData> OnDataLoaded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (persistToDisk)
        {
            if (transform.parent != null) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        Load();

        // Preserve the first-play status when New Game replaces the story save.
#if UNITY_EDITOR
        if (Map2BossTest.IsRunning) return;
#endif
        if (persistToDisk && !PlayerPrefs.HasKey(SaveKeys.ControlsIntroSeen))
        {
            PlayerPrefs.SetInt(SaveKeys.ControlsIntroSeen, HasSave() ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // ===== Save / Load =====

    /// <summary>Lấy trạng thái player hiện tại rồi ghi xuống ổ đĩa.</summary>
    public void Save()
    {
        CaptureFromPlayer();
        WriteToPrefs();
    }

    /// <summary>Đọc lại từ PlayerPrefs. Gọi lại bất cứ lúc nào để reload.</summary>
    public void Load()
    {
#if UNITY_EDITOR
        Data = Map2BossTest.IsRunning
            ? new UserData { StoryPhase = (int)StoryPhase.TrueStory }
            : ReadFromPrefs() ?? new UserData();
#else
        Data = ReadFromPrefs() ?? new UserData();
#endif
        EnsureAllEntries();
        OnDataLoaded?.Invoke(Data);
    }

    /// <summary>Xoá save và bắt đầu lại từ đầu (New Game).</summary>
    public void ResetData()
    {
#if UNITY_EDITOR
        if (Map2BossTest.IsRunning) return;
#endif
        if (persistToDisk)
        {
            PlayerPrefs.DeleteKey(SaveKeys.UserData);
            PlayerPrefs.DeleteKey(SaveKeys.SaveVersion);
        }
        Data = new UserData();
        EnsureAllEntries();
        WriteToPrefs(); // KHÔNG gọi Save(): Save sẽ chép trạng thái player cũ đè lên dữ liệu vừa reset
        OnDataLoaded?.Invoke(Data);
    }

    public bool HasSave() => persistToDisk && PlayerPrefs.HasKey(SaveKeys.UserData);

    // ===== Trạng thái player =====

    // Chép trạng thái player vào Data (chưa ghi xuống ổ đĩa)
    private void CaptureFromPlayer()
    {
        PlayerController p = PlayerController.Instance;
        if (p == null) return;      // scene không có player (menu) hoặc player đã bị huỷ khi thoát game
        if (p.IsDead) return;       // không lưu lúc đang chết, tránh load lên với 0 máu

        Data.CurrentHealth = p.PlayerHP.CurrentHealth;
        Data.CurrentStamina = p.PlayerStamina.Stamina;
        Data.CurrentHealthPotion = p.PlayerInformation.HealthPotionAmount;
        Data.CurrentStaminaPotion = p.PlayerInformation.StaminaPotionAmount;
        Data.HasPlayerState = true;
    }

    /// <summary>
    /// Áp trạng thái đã lưu lên player. Gọi từ PlayerController SAU khi mọi component đã Start.
    /// Vị trí không lưu: luôn đưa về checkpoint.
    /// </summary>
    public void ApplyToPlayer(PlayerController p)
    {
        if (p == null) return;

        p.Movement.Teleport(p.GetRespawnPosition()); // checkpoint, hoặc chỗ đặt trong scene nếu chưa có

        if (!Data.HasPlayerState)
        {
            Debug.Log("[Save] Chưa có trạng thái player đã lưu, dùng mặc định từ PlayerData.");
            return;
        }

        // Máu đã lưu <= 0 là dữ liệu lỗi: cho đầy máu thay vì vào game là chết
        p.PlayerHP.SetHealth(Data.CurrentHealth > 0f ? Data.CurrentHealth : p.PlayerHP.MaxHealth);
        p.PlayerStamina.SetStamina(Data.CurrentStamina);
        p.PlayerInformation.SetPotions(Data.CurrentHealthPotion, Data.CurrentStaminaPotion);

        Debug.Log($"[Save] Đã áp save: HP={p.PlayerHP.CurrentHealth}/{p.PlayerHP.MaxHealth}, " +
                  $"ST={p.PlayerStamina.Stamina}/{p.PlayerStamina.MaxStamina}, " +
                  $"Bình={p.PlayerInformation.HealthPotionAmount}/{p.PlayerInformation.StaminaPotionAmount}");
    }

    // ===== Đọc / ghi PlayerPrefs =====

    public void WriteToPrefs()
    {
        if (!persistToDisk) return;
#if UNITY_EDITOR
        if (Map2BossTest.IsRunning) return;
#endif
        string json = JsonUtility.ToJson(Data, prettyPrint);
        PlayerPrefs.SetString(SaveKeys.UserData, json);
        PlayerPrefs.SetInt(SaveKeys.SaveVersion, CurrentVersion);
        PlayerPrefs.Save();
        Debug.Log($"[Save] Đã lưu:\n{json}");
    }

    public UserData ReadFromPrefs()
    {
        if (!HasSave()) return null;

        int version = PlayerPrefs.GetInt(SaveKeys.SaveVersion, 0);
        if (version != CurrentVersion)
        {
            Debug.LogWarning($"[Save] Save phiên bản {version}, hiện tại {CurrentVersion}. Bỏ save cũ.");
            return null;
        }

        string json = PlayerPrefs.GetString(SaveKeys.UserData);
        try
        {
            UserData loaded = JsonUtility.FromJson<UserData>(json);
            Debug.Log($"[Save] Đã load:\n{json}");
            return loaded;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] Save bị hỏng, tạo dữ liệu mới. Lỗi: {e.Message}");
            return null;
        }
    }

    // Đảm bảo mỗi StatType / WeaponType luôn có đúng 1 phần tử, kể cả save cũ hoặc khi thêm loại mới sau này
    private void EnsureAllEntries()
    {
        if (Data.StarsCollected == null) Data.StarsCollected = new List<Star>();
        if (Data.WeaponLevels == null) Data.WeaponLevels = new List<WeaponLevel>();
        if (Data.DroppedStars == null) Data.DroppedStars = new List<Star>();
        if (Data.FreedGuardians == null) Data.FreedGuardians = new List<string>();
        foreach (StatType type in Enum.GetValues(typeof(StatType)))
        {
            if (Data.StarsCollected.Find(s => s.Type == type) == null)
                Data.StarsCollected.Add(new Star { Type = type, AmountCollected = 0 });
        }

        foreach (WeaponType type in Enum.GetValues(typeof(WeaponType)))
        {
            if (Data.WeaponLevels.Find(w => w.Type == type) == null)
                Data.WeaponLevels.Add(new WeaponLevel { Type = type, Level = 1, Experience = 0f });
        }
    }

    // ===== Tiện ích cho vũ khí =====

    internal float WeaponLevelVitalityBonus
    {
        get
        {
            if (Data?.WeaponLevels == null) return 0f;

            int earnedLevels = 0;
            foreach (WeaponLevel weapon in Data.WeaponLevels)
                earnedLevels += Mathf.Max(0, weapon.Level - 1);
            return earnedLevels * VitalityPerWeaponLevel;
        }
    }

    /// <summary>Trả về đúng object trong save: sửa Level/Experience trên nó là sửa luôn dữ liệu sẽ được lưu.</summary>
    public WeaponLevel GetWeapon(WeaponType type) => Data.WeaponLevels.Find(w => w.Type == type);

    public void SetWeaponProgress(WeaponType type, int level, float experience)
    {
        WeaponLevel w = GetWeapon(type);
        w.Level = level;
        w.Experience = experience;
    }


    // ===== Tự lưu =====
    private void OnApplicationQuit()
    {
        if (autoSaveOnQuit && Instance == this && PlayerController.Instance != null) Save();
    }
    private void OnApplicationPause(bool paused)
    {
        if (paused && autoSaveOnQuit && Instance == this && PlayerController.Instance != null) Save();
    }
}
