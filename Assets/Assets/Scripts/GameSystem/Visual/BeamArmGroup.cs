using System.Collections;
using UnityEngine;

/// <summary>
/// Gắn lên Spinner (cha của các Arm). Kích hoạt toàn bộ BeamArm, có thể lệch nhịp từng cái.
/// </summary>
public class BeamArmGroup : MonoBehaviour
{
    [SerializeField] private BeamArm[] arms;
    [Tooltip("0 = tất cả cùng lúc; > 0 = lần lượt từng arm, cách nhau chừng này giây")]
    [SerializeField] private float stagger = 0f;
    [Tooltip("Tự chạy khi bật object (tiện để test)")]
    [SerializeField] private bool playOnEnable;

    private void Reset() => arms = GetComponentsInChildren<BeamArm>();

    // Start thay vì OnEnable: lúc này mọi BeamArm con đã chạy Awake xong
    private void Start()
    {
        if (playOnEnable) PlayAll();
    }

    internal void ConfigureCenteredFan(float halfAngle, float widthMultiplier, float lengthMultiplier)
    {
        foreach (BeamArm arm in arms)
        {
            float angle = Mathf.Abs(Mathf.DeltaAngle(0f, arm.transform.localEulerAngles.z));
            if (angle > halfAngle) arm.gameObject.SetActive(false);
            else
            {
                arm.ScaleBeamWidth(widthMultiplier);
                arm.ScaleLength(lengthMultiplier);
            }
        }
    }

    internal void ArrangeRandomLines(Vector2 center, int count, BeamArmGroup template)
    {
        if (count > arms.Length)
        {
            int originalCount = arms.Length;
            System.Array.Resize(ref arms, count);
            for (int i = originalCount; i < count; i++)
                arms[i] = Instantiate(template.arms[i % originalCount], transform, false);
        }

        bool firstHorizontal = Random.value < 0.5f;
        int horizontalCount = firstHorizontal ? (count + 1) / 2 : count / 2;
        int verticalCount = count - horizontalCount;
        for (int i = 0; i < arms.Length; i++)
        {
            if (i >= count)
            {
                arms[i].gameObject.SetActive(false);
                continue;
            }

            bool horizontal = (i % 2 == 0) == firstHorizontal;
            int parallelCount = horizontal ? horizontalCount : verticalCount;
            float spacing = (horizontal ? 8f : 14f) / parallelCount;
            float across = (i / 2 - (parallelCount - 1) * 0.5f + Random.Range(-0.35f, 0.35f)) * spacing;
            Vector2 offset = horizontal ? new Vector2(Random.Range(-7f, 7f), across)
                : new Vector2(across, Random.Range(-4f, 4f));
            arms[i].ArrangeStraightLine(center + offset, horizontal, 38f, 1.65f);
        }
    }

    internal void ArrangeOrbSquare(Vector2 center)
    {
        const float halfSide = 3f;
        const float width = 0.8f;
        const float length = 2f * halfSide + width;
        arms[0].ArrangeStraightLine(center + Vector2.up * halfSide, true, length, width);
        arms[1].ArrangeStraightLine(center + Vector2.down * halfSide, true, length, width);
        arms[2].ArrangeStraightLine(center + Vector2.left * halfSide, false, length, width);
        arms[3].ArrangeStraightLine(center + Vector2.right * halfSide, false, length, width);
    }

    public void PlayAll()
    {
        StopAllCoroutines();
        StartCoroutine(PlayRoutine());
    }

    private IEnumerator PlayRoutine()
    {
        foreach (BeamArm arm in arms)
        {
            if (!arm.isActiveAndEnabled) continue;
            arm.Play();
            if (stagger > 0f) yield return new WaitForSeconds(stagger);
        }
    }
}
