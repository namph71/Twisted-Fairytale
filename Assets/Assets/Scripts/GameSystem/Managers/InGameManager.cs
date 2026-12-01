using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

public class InGameManager : MonoBehaviour
{
    [SerializeField] private GameObject StatPopup;
    [SerializeField] private GameObject WeaponSwitchPopup;
    [Tooltip("Object chứa các ô vũ khí. Vị trí các ô con đặt trong Scene = vị trí lúc xoè hết")]
    [SerializeField] private RectTransform WeaponBoxes;
    [SerializeField] private GameObject[] WeaponHighlights;

    [Header("Hiệu ứng xoè quạt")]
    [Tooltip("Vòng tròn vũ khí ở giữa HUD: các ô bay ra từ đây và thu về đây")]
    [SerializeField] private RectTransform FanOrigin;
    [SerializeField] private float OpenDuration = 0.35f;
    [SerializeField] private float CloseDuration = 0.2f;

    public static InGameManager Instance;

    private RectTransform[] slots;
    private Vector2[] slotTargets; // vị trí xoè hết của từng ô, lấy từ Scene
    private CanvasGroup[] slotGroups;
    private bool weaponsOpen;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        CacheSlots();
        WeaponSwitchPopup.SetActive(false);
    }

    public void Pause()
    {
        Time.timeScale = 0f;
    }

    public void Continue()
    {
        Time.timeScale = 1f;
    }

    public void Exit()
    {
        Time.timeScale = 1f;
        DOTween.KillAll();
        SceneManager.LoadScene("Menu");
    }

    public void Stat()
    {
        StatPopup.SetActive(!StatPopup.activeInHierarchy);
        SoundManager.Instance.PlayUI(StatPopup.activeInHierarchy ? SoundManager.Instance.PanelOpen_Sound : SoundManager.Instance.PanelClose_Sound);
    }

    public void ShowWeapons()
    {
        if (weaponsOpen) CloseWeapons();
        else OpenWeapons();
    }

    // ===== Quạt vũ khí =====

    private void CacheSlots()
    {
        int n = WeaponBoxes.childCount;
        slots = new RectTransform[n];
        slotTargets = new Vector2[n];
        slotGroups = new CanvasGroup[n];

        for (int i = 0; i < n; i++)
        {
            slots[i] = (RectTransform)WeaponBoxes.GetChild(i);
            slotTargets[i] = slots[i].anchoredPosition;
            slotGroups[i] = slots[i].GetComponent<CanvasGroup>();
            if (slotGroups[i] == null) slotGroups[i] = slots[i].gameObject.AddComponent<CanvasGroup>();
        }
    }

    // Vị trí vòng tròn vũ khí quy về hệ toạ độ của WeaponBoxes
    private Vector2 OriginLocal()
    {
        if (FanOrigin == null) return Vector2.zero;
        return WeaponBoxes.InverseTransformPoint(FanOrigin.position);
    }

    private void OpenWeapons()
    {
        weaponsOpen = true;
        WeaponSwitchPopup.SetActive(true);
        SoundManager.Instance.PlayUI(SoundManager.Instance.PanelOpen_Sound);

        for (int i = 0; i < WeaponHighlights.Length; i++)
            WeaponHighlights[i].SetActive(i == SaveManager.Instance.Data.CurrentWeaponIndex);

        Vector2 origin = OriginLocal();
        for (int i = 0; i < slots.Length; i++)
        {
            RectTransform s = slots[i];
            CanvasGroup g = slotGroups[i];
            s.DOKill(); g.DOKill();

            // Bắt đầu chụm ở vòng tròn, nhỏ và trong suốt
            s.anchoredPosition = origin;
            s.localScale = Vector3.one * 0.3f;
            g.alpha = 0f;
            g.interactable = true;
            g.blocksRaycasts = true;

            // Tất cả cùng bay ra đúng chỗ đặt trong Scene
            s.DOAnchorPos(slotTargets[i], OpenDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            s.DOScale(1f, OpenDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            g.DOFade(1f, OpenDuration * 0.6f).SetUpdate(true);
        }
    }

    private void CloseWeapons()
    {
        weaponsOpen = false;
        SoundManager.Instance.PlayUI(SoundManager.Instance.PanelClose_Sound);

        Vector2 origin = OriginLocal();
        for (int i = 0; i < slots.Length; i++)
        {
            RectTransform s = slots[i];
            CanvasGroup g = slotGroups[i];
            s.DOKill(); g.DOKill();
            g.interactable = false;   // đang thu về thì không bấm được nữa
            g.blocksRaycasts = false;

            // Tất cả cùng thu về vòng tròn
            s.DOAnchorPos(origin, CloseDuration).SetEase(Ease.InCubic).SetUpdate(true);
            s.DOScale(0.3f, CloseDuration).SetEase(Ease.InCubic).SetUpdate(true);
            Tween fade = g.DOFade(0f, CloseDuration).SetUpdate(true);

            // Các ô kết thúc cùng lúc: chỉ cần 1 ô báo xong để tắt popup
            if (i == 0) fade.OnComplete(() => { if (!weaponsOpen) WeaponSwitchPopup.SetActive(false); });
        }
    }
}