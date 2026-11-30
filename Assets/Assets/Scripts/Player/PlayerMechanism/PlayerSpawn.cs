using UnityEngine;

/// <summary>
/// Gắn lên Player. Vào scene -> đặt player ở điểm spawn.
/// Chết xong (hết animation) -> hồi sinh ở điểm spawn.
/// Góc nhìn thật: cuối map. Các giai đoạn khác: đầu map / checkpoint.
/// </summary>
public class PlayerSpawn : MonoBehaviour
{
    [Tooltip("Đặt player vào điểm spawn khi bắt đầu scene")]
    [SerializeField] private bool spawnAtStart = true;

    // Đăng ký ở Start thay vì OnEnable: lúc OnEnable có thể PlayerController.Instance chưa được gán
    private void Start()
    {
        PlayerController.Instance.DeathSequenceFinished += Respawn;
        if (spawnAtStart) Teleport(GetSpawnPosition());
    }

    private void OnDestroy()
    {
        if (PlayerController.Instance != null) PlayerController.Instance.DeathSequenceFinished -= Respawn;
    }

    public void Respawn()
    {
        // Revive đã tự hồi đầy máu, stamina và bình
        PlayerController.Instance.Revive(GetSpawnPosition());
    }

    private Vector2 GetSpawnPosition()
    {
        // Chỉ ở góc nhìn thật: StoryManager trả về điểm cuối map
        if (StoryManager.Instance != null && StoryManager.Instance.TryGetSpawnOverride(out Vector2 storySpawn))
            return storySpawn;

        Vector2 current = PlayerController.Instance.Rb.position;
        return SpawnerManager.Instance != null ? SpawnerManager.Instance.GetSpawnPosition(current) : current;
    }

    private void Teleport(Vector2 pos)
    {
        PlayerController.Instance.Rb.position = pos;
        transform.position = pos;
        PlayerController.Instance.StopMovement();
    }
}