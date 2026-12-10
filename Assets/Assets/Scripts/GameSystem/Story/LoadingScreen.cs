using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Màn hình loading dựng sẵn bằng prefab (Assets/Resources/LoadingScreen.prefab, root có LoadingScreenView).
/// Cách gọi giữ nguyên như cũ: LoadScene(owner, artwork, sceneName) và Run(owner, artwork, transition).
/// Artwork không còn dùng (hình nền nằm trong prefab), giữ lại để code cũ không phải sửa.
/// Không có prefab thì vẫn chuyển scene bình thường, chỉ là không có màn loading.
/// </summary>
internal static class LoadingScreen
{
    [Serializable]
    internal sealed class Artwork
    {
        public Texture2D Background;
        public Texture2D[] ProgressImages;
    }

    private const string PrefabPath = "LoadingScreen"; // Assets/Resources/LoadingScreen.prefab
    private static LoadingScreenView current;
    internal static bool IsVisible => current != null;

    internal static IEnumerator LoadScene(Transform owner, Artwork artwork, string sceneName)
    {
        LoadingScreenView screen = Show();
        if (screen == null)
        {
            yield return SceneManager.LoadSceneAsync(sceneName);
            yield break;
        }

        float shownAt = Time.realtimeSinceStartup;
        yield return null; // cho màn loading kịp vẽ 1 frame trước khi bắt đầu load nặng

        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
        if (load == null)
        {
            screen.Hide();
            yield break;
        }
        load.allowSceneActivation = false;

        // Unity dừng progress ở 0.9 cho tới khi cho phép vào scene: quy 0..0.9 thành 0..1
        while (load.progress < 0.9f || Time.realtimeSinceStartup - shownAt < screen.MinShowTime)
        {
            screen.SetProgress(load.progress / 0.9f);
            yield return null;
        }

        screen.SetProgress(1f);
        while (!screen.BarFull) yield return null; // đợi thanh chạy đầy rồi mới vào

        screen.HideWhenSceneLoaded();
        load.allowSceneActivation = true;
        yield return load;
    }

    /// <summary>Chuyển cảnh trong cùng scene: hiện loading, chạy transition ở giữa, rồi ẩn.</summary>
    internal static IEnumerator Run(Transform owner, Artwork artwork, Action transition)
    {
        LoadingScreenView screen = Show();
        if (screen == null)
        {
            transition();
            yield break;
        }

        screen.SetProgress(0.4f);
        yield return new WaitForSecondsRealtime(screen.MinShowTime * 0.5f);
        transition();
        screen.SetProgress(1f);
        while (!screen.BarFull) yield return null;
        yield return new WaitForSecondsRealtime(screen.MinShowTime * 0.5f);
        screen.Hide();
    }

    private static LoadingScreenView Show()
    {
        if (current != null) return current;

        LoadingScreenView prefab = Resources.Load<LoadingScreenView>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[LoadingScreen] Không thấy prefab Resources/{PrefabPath} (root phải có LoadingScreenView)");
            return null;
        }
        current = UnityEngine.Object.Instantiate(prefab);
        return current;
    }
}