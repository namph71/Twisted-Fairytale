using UnityEngine;

public class Milestone : MonoBehaviour
{
    public string id;
    public string displayName;
    public bool unlockedByDefault;
    private void Start()
    {
        if (unlockedByDefault) MilestoneManager.Instance.Unlock(this);
    }
    private void OnTriggerEnter2D(Collider2D col)
    {
        if (!MilestoneManager.Instance.IsUnlocked(this)) return;
        if (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out PlayerController _))
            TeleportPanel.Instance.Open(this);
    }
    private void OnTriggerExit2D(Collider2D col)
    {
        if (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out PlayerController _))
            TeleportPanel.Instance.Close();
    }
}