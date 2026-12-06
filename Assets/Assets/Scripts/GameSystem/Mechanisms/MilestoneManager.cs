using System.Collections.Generic;
using UnityEngine;

public class MilestoneManager : MonoBehaviour
{
    public static MilestoneManager Instance { get; private set; }
    public List<Milestone> milestones;

    private void Awake()
    {
        Instance = this;
    }

    public bool IsUnlocked(Milestone m) => m.unlockedByDefault || SaveManager.Instance.Data.unlocked.Contains(m.id);

    public void Unlock(Milestone m)
    {
        if (SaveManager.Instance.Data.unlocked.Contains(m.id)) return; // đã mở rồi thì thôi
        SaveManager.Instance.Data.unlocked.Add(m.id);
        SaveManager.Instance.Save();
    }

    public void TeleportTo(Milestone m)
    {
        PlayerController.Instance.GetComponent<PlayerMovement>().Teleport(m.transform.position);
    }
}