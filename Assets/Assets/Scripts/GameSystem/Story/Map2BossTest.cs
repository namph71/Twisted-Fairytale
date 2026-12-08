#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class Map2BossTest
{
    private const string ScenePath = "Assets/Assets/Scenes/GameScene.unity";
    private const string SessionKey = "TwistedFairytale.Map2BossTest";
    private const string PendingFile = "Library/TwistedFairytale.Map2BossTest";

    static Map2BossTest()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    internal static bool IsRunning => SessionState.GetBool(SessionKey, false);

    [MenuItem("Tools/Boss Tests/Stymphalian Bird (Map 2)")]
    private static void StartTest()
    {
        File.WriteAllText(PendingFile, "");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Tools/Boss Tests/Stymphalian Bird (Map 2)", true)]
    private static bool CanStartTest() =>
        !EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().path == ScenePath;

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredEditMode)
            SessionState.EraseBool(SessionKey);
        if (change != PlayModeStateChange.ExitingEditMode) return;

        bool start = SceneManager.GetActiveScene().path == ScenePath && File.Exists(PendingFile);
        SessionState.SetBool(SessionKey, start);
        if (start) File.Delete(PendingFile);
    }

    internal static bool TryFindSpawn(Scene scene, out Vector2 position)
    {
        position = default;
        if (!IsRunning) return false;

        var boss = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<BaseEnemy>(true))
            .FirstOrDefault(enemy => enemy.StorySaveId == "map2.guardian.2");
        if (boss == null || !boss.gameObject.activeInHierarchy) return false;
        var detection = boss.GetComponentInChildren<RangeDetection>();
        var arena = detection != null ? detection.GetComponent<Collider2D>() : null;
        if (arena == null) return false;

        Physics2D.SyncTransforms();
        int obstacleMask = LayerMask.GetMask("Obstacle", "GuardianBody");
        Vector2 center = boss.transform.position;
        foreach (float distance in new[] { 12f, 16f, 20f, 24f })
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = -Mathf.PI * 0.5f + i * Mathf.PI * 0.25f;
                var candidate = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if (!arena.OverlapPoint(candidate) || Physics2D.OverlapCircle(candidate, 0.35f, obstacleMask) != null)
                    continue;

                position = candidate;
                return true;
            }
        }
        Debug.LogWarning("Map 2 boss test could not find a clear spawn inside Stymphalian Bird's arena.");
        return false;
    }
}
#endif
