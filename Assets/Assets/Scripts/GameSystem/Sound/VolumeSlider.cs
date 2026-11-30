using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum VolumeChannel { Music, Ambience, SoundFX, UI }

/// <summary>
/// Gắn lên mỗi Slider trong bảng Settings (scene nào cũng được), chọn nhóm âm thanh.
/// Khi hiện ra: đặt slider về mức đã lưu, kéo là đổi âm lượng và lưu luôn.
/// Nhấn chuột vào slider: phát 1 âm mẫu qua đúng kênh đang chỉnh.
/// KHÔNG gán On Value Changed trên Inspector nữa, script này tự nối.
/// </summary>
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private VolumeChannel channel;

    private void Start()
    {
        SoundManager sm = SoundManager.Instance;
        if (sm == null) return;

        Slider slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;

        switch (channel)
        {
            case VolumeChannel.Music:
                slider.SetValueWithoutNotify(sm.GetMusicVolume());
                slider.onValueChanged.AddListener(sm.SetMusicVolume);
                break;
            case VolumeChannel.Ambience:
                slider.SetValueWithoutNotify(sm.GetAmbienceVolume());
                slider.onValueChanged.AddListener(sm.SetAmbienceVolume);
                break;
            case VolumeChannel.SoundFX:
                slider.SetValueWithoutNotify(sm.GetSoundEffectsVolume());
                slider.onValueChanged.AddListener(sm.SetSoundEffectsVolume);
                break;
            case VolumeChannel.UI:
                slider.SetValueWithoutNotify(sm.GetUISoundsVolume());
                slider.onValueChanged.AddListener(sm.SetUISoundsVolume);
                break;
        }
    }

    // Nhấn chuột vào slider (bắt đầu kéo): phát đúng 1 lần
    public void OnPointerDown(PointerEventData eventData)
    {
        SoundManager sm = SoundManager.Instance;
        if (sm == null) return;
        sm.PlayUI(sm.Slide_Sound);
    }
}