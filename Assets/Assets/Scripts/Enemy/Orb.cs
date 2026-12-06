using System;
using UnityEngine;

public class Orb : MonoBehaviour
{
    internal event Action<GameObject> Defeated;
    internal ActivateOrbs UpgradedOwner { get; set; }
    internal bool IsUpgraded => UpgradedOwner != null;

    internal void NotifyDefeated(GameObject source) => Defeated?.Invoke(source);
}
