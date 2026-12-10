using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TeleportPanel : MonoBehaviour
{
    public static TeleportPanel Instance { get; private set; }

    public GameObject panel;
    public TextMeshProUGUI nameText;   // chữ của ChosenMilestone
    public GameObject teleportButton;  // kéo nút Teleport vào
    [SerializeField] private LoadingScreen.Artwork loadingArtwork;

    private readonly List<Milestone> available = new();
    private int index;
    private Milestone standingAt;

    private void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    public void Open(Milestone current)
    {
        standingAt = current;

        available.Clear();
        foreach (Milestone m in MilestoneManager.Instance.milestones)
            if (MilestoneManager.Instance.IsUnlocked(m)) available.Add(m);

        index = Mathf.Max(0, available.IndexOf(current));
        panel.SetActive(true);
        Show();
    }

    public void Next()     // gán vào RightMove
    {
        index = (index + 1) % available.Count;
        SoundManager.Instance.PlayUI(SoundManager.Instance.Slide_Sound);
        Show();
    }

    public void Previous() // gán vào LeftMove
    {
        index = (index - 1 + available.Count) % available.Count;
        SoundManager.Instance.PlayUI(SoundManager.Instance.Slide_Sound);
        Show();
    }

    private void Show()
    {
        Milestone m = available[index];
        nameText.text = m.displayName;
        teleportButton.SetActive(m != standingAt); // đang đứng ở cổng này thì ẩn Teleport
        PlayerController.Instance.CameraPreview = m.transform.position;
    }

    public void Teleport()
    {
        if (LoadingScreen.IsVisible || available.Count == 0) return;
        StartCoroutine(TeleportWithLoading(available[index]));
    }

    private IEnumerator TeleportWithLoading(Milestone destination)
    {
        PlayerController.Instance.EndPerfectDodgeSlowMotion();
        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        yield return LoadingScreen.Run(transform, loadingArtwork, () =>
        {
            MilestoneManager.Instance.TeleportTo(destination);
            PlayerController.Instance.CameraPreview = null;
            SoundManager.Instance.PlaySFX(SoundManager.Instance.TeleportSound);
        });

        Time.timeScale = previousTimeScale;
        panel.SetActive(false);
    }

    public void Close()
    {
        PlayerController.Instance.CameraPreview = null;
        SoundManager.Instance.PlayUI(SoundManager.Instance.PanelClose_Sound);
        panel.SetActive(false);
    }
}
