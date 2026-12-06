using UnityEngine;

public class GuardianMilestoneUnlock : MonoBehaviour
{
    public BaseEnemy guardian;
    public Milestone milestone;
    private bool done;

    private void Update()
    {
        if (done || guardian == null || !guardian.IsDead) return;
        done = true;
        Debug.Log($"[GuardianMilestoneUnlock] {guardian.name} chết -> mở {milestone.name} (id: {milestone.id})", this);
        MilestoneManager.Instance.Unlock(milestone);
    }
}