using UnityEngine;
using UnityEngine.SceneManagement;

public class InGameManager : MonoBehaviour
{
    [SerializeField] private GameObject StatPopup;
    [SerializeField] private GameObject WeaponSwitchPopup;
    public static InGameManager Instance;
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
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
        SceneManager.LoadScene("Menu");
    }
    public void Stat()
    {
        StatPopup.SetActive(!StatPopup.activeInHierarchy);
        SoundManager.Instance.PlayUI(StatPopup.activeInHierarchy ? SoundManager.Instance.PanelOpen_Sound : SoundManager.Instance.PanelClose_Sound);
    }
    public void ShowWeapons()
    {
        WeaponSwitchPopup.SetActive(!WeaponSwitchPopup.activeInHierarchy);
        SoundManager.Instance.PlayUI(WeaponSwitchPopup.activeInHierarchy ? SoundManager.Instance.PanelOpen_Sound : SoundManager.Instance.PanelClose_Sound);
    }
}
