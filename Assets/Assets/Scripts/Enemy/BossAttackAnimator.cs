using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class BossAttackAnimator : MonoBehaviour
{
    [SerializeField] private RuntimeAnimatorController frontAttack;
    [SerializeField] private RuntimeAnimatorController backAttack;

    private Animator animator;
    private RuntimeAnimatorController idleController;
    private int idleState;
    private int startedFrame;
    private bool holdUntilReleased;
    internal bool IsPlaying { get; private set; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        idleController = animator.runtimeAnimatorController;
    }

    internal bool TryPlay(bool back, int returnState = 0, bool hold = false)
    {
        var controller = back ? backAttack : frontAttack;
        if (IsPlaying || !animator.isActiveAndEnabled || controller == null) return false;

        idleState = returnState;
        startedFrame = Time.frameCount;
        holdUntilReleased = hold;
        IsPlaying = true;
        animator.runtimeAnimatorController = controller;
        return true;
    }

    internal bool IsBefore(float progress) =>
        IsPlaying && (Time.frameCount == startedFrame || !animator.isInitialized ||
                      animator.GetCurrentAnimatorStateInfo(0).normalizedTime < progress);

    private void LateUpdate()
    {
        if (IsPlaying && !holdUntilReleased && !IsBefore(1f)) RestoreIdle();
    }

    private void OnDisable() => RestoreIdle();

    internal void RestoreIdle()
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        animator.runtimeAnimatorController = idleController;
        if (idleState != 0 && animator.isActiveAndEnabled)
            animator.Play(idleState, 0, 0f);
    }
}
