using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class FinalArena : MonoBehaviour
{
    [SerializeField] private BaseEnemy boss;
    [SerializeField] private CanvasGroup fade;

    private void Awake()
    {
        fade.blocksRaycasts = false;
        boss.DeathFinished += OnBossDefeated;
    }

    private void OnDestroy() => boss.DeathFinished -= OnBossDefeated;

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
        Time.timeScale = 0f;
        fade.transform.SetAsLastSibling();
        fade.gameObject.SetActive(true);
        fade.blocksRaycasts = true;
        yield return fade.DOFade(1f, 1f).SetUpdate(true).WaitForCompletion();

        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
}
