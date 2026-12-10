using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class FinalArena : MonoBehaviour
{
    [SerializeField] private BaseEnemy boss;
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private Texture2D[] endingImages;

    internal static bool IsPlayingEnding { get; private set; }

    private void Awake()
    {
        fade.blocksRaycasts = false;
        boss.DeathFinished += OnBossDefeated;
    }

    private void OnDestroy()
    {
        boss.DeathFinished -= OnBossDefeated;
        if (!IsPlayingEnding) return;
        IsPlayingEnding = false;
        Time.timeScale = 1f;
    }

    private void OnBossDefeated()
    {
        var save = SaveManager.Instance;
        if (save == null || !save.Data.ReachedFinalArena || save.Data.StoryPhase != (int)StoryPhase.TrueStory) return;

        save.Data.StoryPhase = (int)StoryPhase.Finished;
        save.Save();
        StartCoroutine(ReturnToMenu());
    }

    private IEnumerator ReturnToMenu()
    {
        yield return new WaitForSecondsRealtime(3f);
        yield return boss.WaitForAttacksToFinish();
        PlayerController.Instance?.EndPerfectDodgeSlowMotion();
        IsPlayingEnding = true;
        Time.timeScale = 0f;
        fade.transform.SetAsLastSibling();
        fade.gameObject.SetActive(true);
        fade.blocksRaycasts = true;
        yield return fade.DOFade(1f, 1f).SetUpdate(true).WaitForCompletion();

        yield return ImageCutscene.Play(transform, endingImages, 3f, keepLastFrameUntilSceneExit: true);

        SaveManager.Instance?.Save();
        SceneManager.LoadScene("Menu");
    }
}
