using UnityEngine;

public sealed class EnemyCorpse : MonoBehaviour
{
    [SerializeField] private GameObject visualTemplate;
    private GameObject corpse;

    public void Show(bool finalDeath = false)
    {
        if (visualTemplate == null || corpse != null) return;

        corpse = Instantiate(visualTemplate, transform.parent, false);
        corpse.name = gameObject.name + " Corpse";
        corpse.transform.SetLocalPositionAndRotation(transform.localPosition, transform.localRotation);
        corpse.transform.localScale = transform.localScale;
        if (TryGetComponent(out GuardianSideSwitch sides))
        {
            if (TryGetComponent(out SpriteRenderer ownerSprite) && corpse.TryGetComponent(out SpriteRenderer corpseSprite))
                corpseSprite.sortingOrder = ownerSprite.sortingOrder;
            if (finalDeath)
                corpse.AddComponent<GuardianCorpse>().Initialize(sides.FrontWorldPosition, sides.BackWorldPosition);
        }
        corpse.SetActive(true);
    }

    public void Hide()
    {
        if (corpse == null) return;
        corpse.SetActive(false);
        Destroy(corpse);
        corpse = null;
    }

    private void OnDestroy() => Hide();
}
